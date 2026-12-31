using System;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Bots
{
    /// <summary>
    /// 내다보는 봇의 샷 (M1 §7.1): 후보를 떨린 손으로 두 번씩 굴려 보고, 나은 것만 더 굴려 평균이 가장 큰 것을 고른다.
    /// 값은 내 점수 − 상대 점수 ± 다음 차례의 어림이다. 본게임과 같은 PoolMatch 로 굴린다. 만든 뒤에는 할당하지 않는다.
    /// </summary>
    internal sealed class PlanMind
    {
        private const int Room = 512;
        private const int FirstTimes = 2;
        private const double WinValue = 4.0;

        // 무작위 후보
        private const double LooseShare = 0.12;
        private const double LooseOffset = 0.97;
        private const double LooseLeastSpeed = 0.15;

        // 다음 차례의 어림
        private const double SecondBallShare = 0.5;
        private const double HeldValue = 0.9;
        private const double SureCatch = 0.3;
        private const double WeakCatchGain = 1.9;
        private const double CatchMiss = 0.45;
        private const double CatchShare = 0.95;

        private readonly MatchSetup _setup;
        private readonly Sight _sight;
        private readonly PoolMatch _trial;
        private readonly BotShot[] _shots = new BotShot[Room];
        private readonly double[] _sums = new double[Room];
        private readonly int[] _times = new int[Room];
        private readonly bool[] _kept = new bool[Room];
        private readonly int[] _order = new int[Room];
        private int _count;

        public PlanMind(MatchSetup setup, Sight sight)
        {
            _setup = setup;
            _sight = sight;
            _trial = new PoolMatch(setup);
        }

        /// <summary>Shooter 가 칠 샷과 그 값.</summary>
        public BotShot Think(PoolMatch match, BotStyle style, Hand hand, PlanDepth depth, ref PoolRandom random)
        {
            _count = 0;
            AddAimed(match, style);
            AddLoose(match, depth.Randoms, ref random);
            for (int i = 0; i < _count; i++) Sample(i, match, style, hand, FirstTimes, ref random);
            Deepen(match, style, hand, depth.WiderKept, depth.WiderTimes, ref random);
            Deepen(match, style, hand, depth.FinalKept, depth.FinalTimes, ref random);

            // 많이 굴려 본 것 가운데서만 고른다. 두 번 굴린 평균은 운이다.
            int best = 0;
            double value = double.NegativeInfinity;
            for (int i = 0; i < _count; i++)
            {
                if (_times[i] < FirstTimes + depth.WiderTimes || _sums[i] / _times[i] <= value) continue;
                best = i;
                value = _sums[i] / _times[i];
            }

            ref readonly BotShot shot = ref _shots[best];
            return new BotShot(shot.Kind, shot.Shot, shot.Ball, shot.Pocket, shot.CueDistance, value);
        }

        /// <summary>그 편이 이 판에서 다음 샷에 얻을 점수의 어림 (눈으로 보이는 확률로).</summary>
        public double Estimate(PoolMatch match, int side, Hand hand, bool canFollow = true)
        {
            BallSet balls = match.Balls;
            int seat = match.SeatOf(side);
            int rivalSeat = match.SeatOf(1 - side);
            int held = match.InReachOf(side);
            bool isHeld = held > BallSet.Cue;
            double best = 0.0;
            double second = 0.0;
            double caught = 0.0;
            for (int ball = 1; ball < balls.Count; ball++)
            {
                if (!balls.IsOn(ball) || ball == held) continue;
                double chance = 0.0;
                for (int pocket = 0; pocket < _setup.Table.PocketCount; pocket++)
                {
                    if (pocket == rivalSeat || !_sight.TryAim(balls, ball, pocket, out AimLine line)) continue;
                    if (pocket == seat) caught = Math.Max(caught, _sight.PotChance(balls, ball, pocket, line, hand, caught));
                    else chance = Math.Max(chance, _sight.PotChance(balls, ball, pocket, line, hand, Math.Max(chance, second)));
                }

                if (chance > best)
                {
                    second = best;
                    best = chance;
                }
                else
                {
                    second = Math.Max(second, chance);
                }
            }

            // 이어 칠 수 없으면 둘째로 좋은 공은 다음 차례의 것이다
            double value = canFollow ? best * (1.0 + SecondBallShare * second) : best;
            if (isHeld) return value + HeldValue;

            // 앞에 세우기는 넣기보다 쉽다
            double catching = caught < SureCatch ? caught * WeakCatchGain : 1.0 - (1.0 - caught) * CatchMiss;
            return Math.Max(value, catching * CatchShare);
        }

        // 공과 구멍의 짝마다 바로 넣기 넷과 살살 세우기 셋
        private void AddAimed(PoolMatch match, BotStyle style)
        {
            BallSet balls = match.Balls;
            int seat = match.SeatOf(match.Shooter);
            int rivalSeat = style.IgnoresRivalCat ? PoolMatch.NoSeat : match.SeatOf(1 - match.Shooter);
            double reach = _setup.ReachOf(match.Shooter);
            for (int ball = 1; ball < balls.Count; ball++)
            {
                if (!balls.IsOn(ball)) continue;
                for (int pocket = 0; pocket < _setup.Table.PocketCount; pocket++)
                {
                    if (!_sight.TryAim(balls, ball, pocket, out AimLine line)) continue;
                    if (!CanReach(balls, ball, line)) continue;
                    ref readonly Pocket hole = ref _setup.Table.PocketAt(pocket);
                    if (style.Shots != ShotHabit.CatchOnly && pocket != seat && pocket != rivalSeat
                        && _sight.IsClear(balls, balls.X(ball), balls.Y(ball), hole.X, hole.Y, ball, BallSet.Cue))
                    {
                        Add(ShotKind.Direct, line, ball, pocket, _sight.SpeedToSend(line, line.BallDistance * 1.15));
                        Add(ShotKind.Direct, line, ball, pocket, _sight.SpeedToSend(line, line.BallDistance * 1.7));
                        Add(ShotKind.Direct, line, ball, pocket, _sight.SpeedToSend(line, line.BallDistance * 3.0));
                        Add(ShotKind.Direct, line, ball, pocket, _setup.Tuning.MaxSpeed);
                    }

                    if (style.Shots == ShotHabit.DirectOnly || !_setup.HasCats) continue;
                    AddSoft(line, ball, pocket, line.BallDistance - reach * 0.4);
                    AddSoft(line, ball, pocket, line.BallDistance - reach * 0.65);
                    AddSoft(line, ball, pocket, line.BallDistance - reach * 0.9);
                }
            }
        }

        private void AddSoft(in AimLine line, int ball, int pocket, double travel)
        {
            const double LeastTravel = 0.03;
            if (travel > LeastTravel) Add(ShotKind.Catch, line, ball, pocket, _sight.SpeedToSend(line, travel));
        }

        // 흰 공이 유령 공까지 갈 수 있고, 너무 얇지 않나
        private bool CanReach(BallSet balls, int ball, in AimLine line)
        {
            const double LeastCut = 0.15;
            return line.Cut >= LeastCut && _sight.CanStandAt(line.GhostX, line.GhostY)
                && _sight.IsClear(balls, balls.X(BallSet.Cue), balls.Y(BallSet.Cue), line.GhostX, line.GhostY, BallSet.Cue, ball);
        }

        private void Add(ShotKind kind, in AimLine line, int ball, int pocket, double speed)
        {
            Add(new BotShot(kind, Shot.Toward(line.AimX, line.AimY, speed), ball, pocket, line.CueDistance, 0.0));
        }

        private void Add(in BotShot shot)
        {
            if (_count >= Room) return;
            _shots[_count] = shot;
            _sums[_count] = 0.0;
            _times[_count] = 0;
            _count++;
        }

        // 아무 공이나 아무 데를 치는 후보. 쿠션이나 뭉친 공처럼 곧은 길로는 안 보이는 샷이 여기서 나온다.
        private void AddLoose(PoolMatch match, int count, ref PoolRandom random)
        {
            BallSet balls = match.Balls;
            int colours = 0;
            for (int ball = 1; ball < balls.Count; ball++) colours += balls.IsOn(ball) ? 1 : 0;
            for (int i = 0; i < count; i++)
            {
                int ball = PickColour(balls, random.Next(colours));
                double x = balls.X(ball) - balls.X(BallSet.Cue);
                double y = balls.Y(ball) - balls.Y(BallSet.Cue);
                double distance = Math.Sqrt(x * x + y * y);
                x /= distance;
                y /= distance;
                if (random.Next() < LooseShare)
                {
                    PickDirection(ref random, out x, out y);
                }
                else
                {
                    // 공의 폭 안 아무 데나 스치게: 옆으로 벗어난 만큼이 각의 사인이다
                    double sin = Math.Min(1.0, random.NextSigned() * 2.0 * _setup.Tuning.BallRadius * LooseOffset / distance);
                    double cos = Math.Sqrt(1.0 - sin * sin);
                    double turned = x * cos - y * sin;
                    y = y * cos + x * sin;
                    x = turned;
                }

                double speed = _setup.Tuning.MaxSpeed * (LooseLeastSpeed + (1.0 - LooseLeastSpeed) * random.Next());
                Add(new BotShot(ShotKind.Loose, Shot.Toward(x, y, speed), ball, BallSet.None, distance, 0.0));
            }
        }

        private static int PickColour(BallSet balls, int skip)
        {
            int ball = 1;
            while (!balls.IsOn(ball) || skip-- > 0) ball++;
            return ball;
        }

        // 원 안의 고른 점으로 고른 방향을 만든다 (삼각함수 없이)
        private static void PickDirection(ref PoolRandom random, out double x, out double y)
        {
            const double Least = 0.01;
            double squared;
            do
            {
                x = random.NextSigned();
                y = random.NextSigned();
                squared = x * x + y * y;
            }
            while (squared > 1.0 || squared < Least);
        }

        // 지금까지의 평균이 큰 것부터 kept 개를 times 번씩 더 굴린다. 같으면 앞 번호가 먼저다 (정렬 함수는 환경마다 다르게 섞는다).
        private void Deepen(PoolMatch match, BotStyle style, Hand hand, int kept, int times, ref PoolRandom random)
        {
            int count = Math.Min(kept, _count);
            Array.Clear(_kept, 0, _count);
            for (int n = 0; n < count; n++)
            {
                int best = -1;
                double value = double.NegativeInfinity;
                for (int i = 0; i < _count; i++)
                {
                    if (_kept[i] || _sums[i] / _times[i] <= value) continue;
                    best = i;
                    value = _sums[i] / _times[i];
                }

                _kept[best] = true;
                _order[n] = best;
            }

            for (int n = 0; n < count; n++) Sample(_order[n], match, style, hand, times, ref random);
        }

        private void Sample(int index, PoolMatch match, BotStyle style, Hand hand, int times, ref PoolRandom random)
        {
            ref readonly BotShot shot = ref _shots[index];
            double aim = hand.AimError(shot.CueDistance, _setup.Tuning.BallRadius);
            for (int i = 0; i < times; i++)
            {
                if (style.IgnoresRivalCat) _trial.CopyWithoutCat(match, 1 - match.Shooter);
                else _trial.CopyFrom(match);
                double sideways = aim * random.NextGauss();
                _trial.Shoot(shot.Shot.Trembled(sideways, hand.Power * random.NextGauss(), _setup.Tuning));
                _sums[index] += ValueOf(_trial, match.Shooter, style, hand);
            }

            _times[index] += times;
        }

        private double ValueOf(PoolMatch after, int me, BotStyle style, Hand hand)
        {
            ShotOutcome outcome = after.LastShot;
            double value = outcome.OwnPoints - outcome.RivalPoints;
            if (after.Phase == MatchPhase.Over) return value + (after.Winner == me ? WinValue : -WinValue);
            if (style.Foresight <= 0.0) return value;
            return outcome.IsAgain
                ? value + style.Foresight * Estimate(after, me, hand, !after.IsLastOfTurn)
                : value - style.Foresight * Estimate(after, 1 - me, hand);
        }
    }
}
