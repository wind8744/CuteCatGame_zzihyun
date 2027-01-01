using System;
using System.Collections.Generic;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>한 배치를 허브 §9 의 기준마다 잰다. 굽기와 도장이 같은 것을 부른다.</summary>
    internal sealed class OneShotSurvey
    {
        private const int BotDraws = 400;
        private const ulong BotStream = 91;

        // 보이는 대로 넣었을 때 이만큼은 흰 공이 끌려가야 "흰 공도 공이다" 다 (%)
        private const double LeastDrag = 50.0;

        private readonly OneShotBed _bed;
        private readonly OneShotKind _kind;
        private readonly OneShot _problem;
        private readonly PoolTable _table;
        private readonly PoolMatch _match;
        private readonly ShotRecord _record;
        private double _drag = -1.0;

        public OneShotSurvey(OneShotBed bed, OneShotKind kind, OneShot problem)
        {
            _bed = bed;
            _kind = kind;
            _problem = problem;
            _table = bed.Table(problem.Table);
            MatchSetup setup = problem.ToSetup(bed.Tuning, _table);
            _match = new PoolMatch(setup);
            _record = new ShotRecord(setup);
        }

        /// <summary>같은 배치에 답을 적은 문제. 지도는 다시 만들지 않는다.</summary>
        public OneShotSurvey With(OneShot answered)
        {
            var survey = new OneShotSurvey(_bed, _kind, answered);
            survey.Robust.AddRange(Robust);
            return survey;
        }

        /// <summary>손으로 되는 답 모두. 자리를 묻지 않는 문제는 앉은 자리만 본다.</summary>
        public List<OneShotRobust> Robust { get; } = new List<OneShotRobust>();

        /// <summary>답의 지도를 만든다. 벌써 떨어질 것이 뻔하면 (자리가 너무 많거나 아무렇게나 쳐도 된다) 멈추고 false 다. isHasty 를 끄면 끝까지 본다.</summary>
        public bool MapAll(bool isHasty = true)
        {
            const double Doubtful = 1.4;
            var map = new OneShotMap(_problem, _bed.Tuning, _table);
            for (int seat = 0; seat < _table.PocketCount; seat++)
            {
                if (!CanSit(seat)) continue;
                map.Search(seat, Robust);
                if (!isHasty) continue;
                if (_problem.AsksSeat && CountSeats() > OneShotLimits.MostSeats) return false;

                // 아직 안 본 자리에 답이 하나도 없다고 쳐도 넘는다
                if (100.0 * map.Solved / (OneShotMap.Coarse * SeatCount) > OneShotLimits.MostBlindOf(_kind) * Doubtful) return false;
            }

            return true;
        }

        public int CountSeats()
        {
            var seats = new HashSet<int>();
            foreach (OneShotRobust found in Robust) seats.Add(found.Seat);
            return seats.Count;
        }

        /// <summary>적힌 답의 길만 읽는다: 부딪힘, 꺾임, 멎기까지의 초.</summary>
        public OneShotMeasure ReadAnswer()
        {
            var measured = new OneShotMeasure();
            Read(measured);
            return measured;
        }

        /// <summary>적힌 답으로 모두 잰다. MapAll 을 부른 뒤다.</summary>
        public OneShotMeasure Measure()
        {
            var check = new OneShotCheck(_problem, _bed.Tuning, _table);
            var measured = new OneShotMeasure
            {
                IsRobust = check.IsAnswerRobust(),
                Seats = CountSeats(),
                Hand = check.HandRate(),
                Blind = check.BlindRate(),
                Naive = NaiveRate(),
                WithoutCat = CountWithoutCat(),
                UsesKind = UsesKind(_problem.AnswerSeat, _problem.ToAnswer(_bed.Tuning)),
            };
            Read(measured);
            return measured;
        }

        /// <summary>그 샷으로 풀리고, 그 길이 묶음의 것을 쓰고, 눈으로 따라갈 수 있나.</summary>
        public bool UsesKind(int seat, in Shot shot)
        {
            Play(seat, shot);
            ShotOutcome outcome = _match.LastShot;
            if (!_problem.IsSolvedBy(outcome)) return false;
            switch (_kind)
            {
                case OneShotKind.Pot:
                    return outcome.Direct == _problem.ColourCount;
                case OneShotKind.Catch:
                    return outcome.OwnPawBall > BallSet.Cue && !IsHeldByRival();
                case OneShotKind.Steal:
                    return IsHeldByRival();
                case OneShotKind.CueBall:
                    return outcome.Direct == _problem.ColourCount && DragsCue();
                case OneShotKind.Sleeper:
                    return HasBallLeaned() && !IsSolvedOnPlain(seat, shot);
                case OneShotKind.Two:
                    return outcome.Direct == 1 && outcome.OwnPawBall > BallSet.Cue;
                default:
                    return outcome.Direct == 1 && outcome.OwnPawBall > BallSet.Cue && UsesMouseHole(seat);
            }
        }

        /// <summary>첫 자리에 그대로 앉아 보이는 대로 넣으면 거의 공은 내 것이 되는데 흰 공을 잃나.</summary>
        public bool DragsCue()
        {
            if (_drag < 0.0) TryBot(_problem.Seat, out _, out _drag);
            return _drag >= LeastDrag;
        }

        /// <summary>적힌 답에서 흰 공이 내 배에 맞나. 상대의 배에 맞고 산 것은 왜 그 자리인지 그림에 안 보인다.</summary>
        public bool IsCueSavedByMe()
        {
            Play(_problem.AnswerSeat, _problem.ToAnswer(_bed.Tuning));
            for (int i = 0; i < _record.EventCount; i++)
            {
                ref readonly ShotEvent happened = ref _record.EventAt(i);
                if (happened.Kind == ShotEventKind.Cat && happened.Ball == BallSet.Cue && happened.Other == _problem.AnswerSeat) return true;
            }

            return false;
        }

        private int SeatCount => _problem.AsksSeat ? _table.PocketCount - 1 : 1;

        private bool CanSit(int seat) => _problem.AsksSeat ? seat != _problem.RivalSeat : seat == _problem.Seat;

        // 봇도 자리를 골라야 한다: 처음 자리에 그대로 있기와, 봇의 눈에 가장 잘 될 자리에 앉기를 모두 본다
        private double NaiveRate()
        {
            double best = double.NegativeInfinity;
            double rate = 0.0;
            for (int seat = 0; seat < _table.PocketCount; seat++)
            {
                if (!CanSit(seat)) continue;
                double value = TryBot(seat, out double solved, out _);
                if (value <= best) continue;
                best = value;
                rate = solved;
            }

            TryBot(_problem.Seat, out double stayed, out _);
            return Math.Max(rate, stayed);
        }

        private double TryBot(int seat, out double solvedRate, out double draggedRate)
        {
            Hand hand = _bed.NormalHand;
            var bot = new PoolBot(_match.Setup, BotStyle.Sight(), hand);
            _match.TryRestore(_problem.Lay(seat, false));
            BotShot chosen = bot.ChooseShot(_match);
            double spread = hand.AimError(chosen.CueDistance, _bed.Tuning.BallRadius);
            PoolRandom random = PoolRandom.Of((ulong)seat, BotStream);
            int solved = 0;
            int dragged = 0;
            for (int i = 0; i < BotDraws; i++)
            {
                double sideways = spread * random.NextGauss();
                Play(seat, chosen.Shot.Trembled(sideways, hand.Power * random.NextGauss(), _bed.Tuning), false);
                ShotOutcome outcome = _match.LastShot;
                if (_problem.IsSolvedBy(outcome)) solved++;
                else if (outcome.OwnPoints == _problem.ColourCount && outcome.CueLoss != CueLoss.None) dragged++;
            }

            solvedRate = 100.0 * solved / BotDraws;
            draggedRate = 100.0 * dragged / BotDraws;
            return chosen.Value;
        }

        private int CountWithoutCat()
        {
            if (!OneShotLimits.NeedsCat(_kind)) return 0;
            if (_kind == OneShotKind.Catch) return Robust.FindAll(found => found.Outcome.Direct > 0).Count;
            var found = new List<OneShotRobust>();
            new OneShotMap(_problem, _bed.Tuning, _table).Search(PoolMatch.NoSeat, found);
            return found.Count;
        }

        private void Read(OneShotMeasure measured)
        {
            Play(_problem.AnswerSeat, _problem.ToAnswer(_bed.Tuning));
            measured.Seconds = _record.Duration;
            for (int i = 0; i < _record.EventCount; i++)
            {
                ref readonly ShotEvent happened = ref _record.EventAt(i);
                if (happened.Kind == ShotEventKind.Ball) measured.Knocks++;
                if (happened.Kind != ShotEventKind.Cushion) continue;
                if (happened.Ball != BallSet.Cue) measured.BallCushions++;
                else if (measured.Knocks == 0) measured.CueCushions++;
            }
        }

        private void Play(int seat, in Shot shot, bool isRecorded = true)
        {
            if (!_match.TryRestore(_problem.Lay(seat, false))) throw new ArgumentException("놓을 수 없는 문제다: " + _problem.Number);
            _match.Shoot(shot, isRecorded ? _record : null);
        }

        // 색 공이 자는 고양이에 닿았나. 흰 공만 스친 것은 기댄 것이 아니다.
        private bool HasBallLeaned()
        {
            for (int i = 0; i < _record.EventCount; i++)
            {
                ref readonly ShotEvent happened = ref _record.EventAt(i);
                if (happened.Kind == ShotEventKind.Sleeper && happened.Ball != BallSet.Cue) return true;
            }

            return false;
        }

        // 쥐구멍으로 넣거나 쥐구멍에 앉아 받는다
        private bool UsesMouseHole(int seat)
        {
            int hole = MouseHoleOf(_table);
            if (seat == hole) return true;
            for (int i = 0; i < _record.EventCount; i++)
            {
                ref readonly ShotEvent happened = ref _record.EventAt(i);
                if (happened.Kind == ShotEventKind.Pocketed && happened.Other == hole) return true;
            }

            return false;
        }

        /// <summary>먼 난간 한가운데의 구멍.</summary>
        private static int MouseHoleOf(PoolTable table)
        {
            for (int i = 0; i < table.PocketCount; i++) if (table.PocketAt(i).Y >= table.Length) return i;
            return PoolMatch.NoSeat;
        }

        private bool IsHeldByRival()
        {
            var fresh = new PoolMatch(_match.Setup);
            fresh.TryRestore(_problem.Lay(_problem.Seat, false));
            return fresh.InReachOf(1) > BallSet.Cue;
        }

        private bool IsSolvedOnPlain(int seat, in Shot shot)
        {
            var plain = new PoolMatch(_problem.ToSetup(_bed.Tuning, _bed.Table(PoolData.PlainTable)));
            return _problem.IsSolvedBy(plain, _problem.Lay(seat, false), shot);
        }
    }
}
