using System;
using System.Collections.Generic;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>배치 하나를 무작위로 놓고, 답을 고르고, 기준에 건다 (허브 §9 의 만드는 법). 씨앗과 번호가 같으면 늘 같다.</summary>
    internal sealed class OneShotMaker
    {
        private const ulong KindStream = 7001;
        private const double CueAtSpot = 0.4;
        private const double WallGap = 0.012;
        private const double BallGap = 0.03;
        private const int Tries = 400;
        private const int AnswersTried = 48;
        private const int RoughDraws = 120;

        // 꺾임 하나는 알고 치는 확률이 이만큼 모자란 것과 같게 본다. 흰 공이 먼저 꺾이는 것이 더 안 보인다.
        private const double BallCushionCost = 8.0;
        private const double CueCushionCost = 20.0;

        private readonly OneShotBed _bed;
        private readonly OneShotKind _kind;
        private readonly OneShotHost[] _hosts;
        private readonly ulong _seed;
        private readonly bool _isFirst;

        /// <param name="isFirst">묶음의 첫 문제의 기준으로 건다 (수업).</param>
        public OneShotMaker(OneShotBed bed, OneShotKind kind, OneShotHost[] hosts, ulong seed, bool isFirst)
        {
            _isFirst = isFirst;
            _bed = bed;
            _kind = kind;
            _hosts = hosts;
            _seed = seed;
        }

        /// <summary>index 번째 배치. 떨어지면 null 이고 fault 가 처음 걸린 기준이다.</summary>
        public OneShotCandidate Make(int index, out string fault)
        {
            PoolRandom random = PoolRandom.Of(_seed * KindStream + (ulong)_kind, (ulong)index);
            OneShot laid = Lay(ref random);
            if (laid == null)
            {
                fault = "공을 놓을 데가 없다";
                return null;
            }

            // 드문 묶음이라 싼 것부터 본다: 어느 자리에서도 흰 공이 안 끌려가면 지도를 만들 것도 없다
            if (_kind == OneShotKind.CueBall && !CanDrag(laid))
            {
                fault = "흰 공이 끌려가지 않는다";
                return null;
            }

            var survey = new OneShotSurvey(_bed, _kind, laid);
            bool isMapped = survey.MapAll();
            int seats = survey.CountSeats();
            fault = !isMapped ? (laid.AsksSeat && seats > OneShotLimits.MostSeats ? "자리가 셋 넘게 된다" : "아무렇게나 쳐도 된다") : survey.Robust.Count == 0 ? "손으로 되는 답이 없다" : null;
            if (fault != null) return null;

            OneShotSurvey best = null;
            OneShot answered = null;
            double most = double.NegativeInfinity;
            int seat = laid.AsksSeat ? StartSeat(laid, survey, ref random) : laid.Seat;
            if (seat == PoolMatch.NoSeat)
            {
                fault = "흰 공이 끌려가지 않는다";
                return null;
            }

            // 답은 여럿이다. 묶음의 것을 쓰고 눈으로 따라갈 수 있는 것 가운데 손으로 가장 잘 되는 것을 적는다.
            int step = Math.Max(1, survey.Robust.Count / AnswersTried);
            for (int i = 0; i < survey.Robust.Count; i += step)
            {
                OneShot tried = Answer(laid, seat, survey.Robust[i]);
                OneShotSurvey surveyed = survey.With(tried);
                if (!surveyed.UsesKind(tried.AnswerSeat, tried.ToAnswer(_bed.Tuning))) continue;
                OneShotMeasure path = surveyed.ReadAnswer();
                if (path.Knocks > OneShotLimits.MostKnocks || path.Seconds > OneShotLimits.MostSeconds) continue;
                double worth = new OneShotCheck(tried, _bed.Tuning, _bed.Table(tried.Table)).HandRate(RoughDraws) - BallCushionCost * path.BallCushions - CueCushionCost * path.CueCushions;
                if (worth <= most) continue;
                most = worth;
                best = surveyed;
                answered = tried;
            }

            if (best == null)
            {
                fault = "묶음의 것을 쓰는 답이 없다";
                return null;
            }

            OneShotMeasure measured = best.Measure();
            List<string> faults = OneShotLimits.FindFaults(_kind, _isFirst, measured);
            if (faults.Count == 0) return new OneShotCandidate(index, answered, measured);
            fault = faults[0].Substring(0, faults[0].LastIndexOf(' '));
            return null;
        }

        // 옮겨 앉아야 풀리도록, 처음에는 답이 없는 자리에 앉아 있다. "흰 공도 공이다" 는 거기서 보이는 대로 넣으면 흰 공이 끌려가는 자리여야 한다.
        private int StartSeat(OneShot laid, OneShotSurvey survey, ref PoolRandom random)
        {
            var free = new List<int>();
            for (int seat = 0; seat < _bed.Table(laid.Table).PocketCount; seat++)
            {
                if (seat != laid.RivalSeat && !survey.Robust.Exists(found => found.Seat == seat)) free.Add(seat);
            }

            while (free.Count > 0)
            {
                int pick = random.Next(free.Count);
                int seat = free[pick];
                free.RemoveAt(pick);
                if (_kind != OneShotKind.CueBall || new OneShotSurvey(_bed, _kind, Seated(laid, seat)).DragsCue()) return seat;
            }

            return PoolMatch.NoSeat;
        }

        private bool CanDrag(OneShot laid)
        {
            for (int seat = 0; seat < _bed.Table(laid.Table).PocketCount; seat++)
            {
                if (seat != laid.RivalSeat && new OneShotSurvey(_bed, _kind, Seated(laid, seat)).DragsCue()) return true;
            }

            return false;
        }

        private static OneShot Seated(OneShot laid, int seat) => Copy(laid, seat, laid.AnswerSeat, laid.AnswerX, laid.AnswerY, laid.AnswerPower);

        private static OneShot Answer(OneShot laid, int seat, in OneShotRobust found)
        {
            return Copy(laid, seat, found.Seat, OneShotMap.DirectionX(found.Turn), OneShotMap.DirectionY(found.Turn), OneShotMap.Power(found.Push));
        }

        private static OneShot Copy(OneShot laid, int seat, int answerSeat, double answerX, double answerY, double power)
        {
            var x = new List<double>();
            var y = new List<double>();
            for (int ball = 0; ball <= laid.ColourCount; ball++)
            {
                x.Add(laid.X(ball));
                y.Add(laid.Y(ball));
            }

            return new OneShot(laid.Number, laid.Hour, laid.Cat, laid.Reach, laid.Table, seat, laid.AsksSeat, laid.RivalSeat, x, y, answerSeat, answerX, answerY, power);
        }

        // 앞서 놓은 공이 자리를 다 막아 더 놓을 데가 없으면 null
        private OneShot Lay(ref PoolRandom random)
        {
            OneShotHost host = _hosts[random.Next(_hosts.Length)];
            PoolTable table = _bed.Table(host.Table);
            int rival = random.Next(table.PocketCount);
            int seat = (rival + 1 + random.Next(table.PocketCount - 1)) % table.PocketCount;
            var x = new List<double>();
            var y = new List<double>();
            if (random.Next() < CueAtSpot) Add(x, y, table.CueX, table.CueY);
            else if (!TryPut(x, y, table, table.PocketAt(rival), 0.0, ref random)) return null;
            int colours = _kind == OneShotKind.Two || _kind == OneShotKind.MouseHole ? 2 : 1;
            double within = _kind == OneShotKind.Steal ? host.Reach : 0.0;
            for (int i = 0; i < colours; i++) if (!TryPut(x, y, table, table.PocketAt(rival), within, ref random)) return null;
            return new OneShot(1, host.Hour, host.Cat, host.Reach, host.Table, seat, OneShotLimits.AsksSeat(_kind), rival, x, y, seat, 1.0, 0.0, 1.0);
        }

        // within 이 0 이 아니면 그 구멍에서 그 거리 안에만 놓는다
        private bool TryPut(List<double> x, List<double> y, PoolTable table, Pocket near, double within, ref PoolRandom random)
        {
            double edge = _bed.Tuning.BallRadius + WallGap;
            for (int i = 0; i < Tries; i++)
            {
                double atX = Math.Round(within > 0.0 ? near.X + random.NextSigned() * within : edge + random.Next() * (table.Width - 2.0 * edge), 3);
                double atY = Math.Round(within > 0.0 ? near.Y + random.NextSigned() * within : edge + random.Next() * (table.Length - 2.0 * edge), 3);
                if (within > 0.0 && Distance(atX, atY, near.X, near.Y) >= within) continue;
                if (!IsFree(x, y, table, atX, atY, edge)) continue;
                Add(x, y, atX, atY);
                return true;
            }

            return false;
        }

        private bool IsFree(List<double> x, List<double> y, PoolTable table, double atX, double atY, double edge)
        {
            double radius = _bed.Tuning.BallRadius;
            if (atX < edge || atX > table.Width - edge || atY < edge || atY > table.Length - edge) return false;
            for (int i = 0; i < table.PocketCount; i++)
            {
                if (Distance(atX, atY, table.PocketAt(i).X, table.PocketAt(i).Y) < _bed.Tuning.CatRadius + radius + WallGap) return false;
            }

            for (int i = 0; i < table.SleeperCount; i++)
            {
                if (Distance(atX, atY, table.SleeperAt(i).X, table.SleeperAt(i).Y) < table.SleeperAt(i).Radius + radius + WallGap) return false;
            }

            for (int i = 0; i < x.Count; i++) if (Distance(atX, atY, x[i], y[i]) < 2.0 * radius + BallGap) return false;
            return true;
        }

        private static double Distance(double x, double y, double toX, double toY) => Math.Sqrt((x - toX) * (x - toX) + (y - toY) * (y - toY));

        private static void Add(List<double> x, List<double> y, double atX, double atY)
        {
            x.Add(atX);
            y.Add(atY);
        }
    }
}
