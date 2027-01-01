using System;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Bots
{
    /// <summary>차례가 끝난 뒤 앉을 자리를 버릇대로 고른다 (허브 §8.1, M1 §7.1).</summary>
    internal sealed class SeatMind
    {
        // 값이 같으면 가만히 있는다
        private const double StayBonus = 0.02;
        private const double ReplyForesight = 0.5;

        private readonly MatchSetup _setup;
        private readonly Sight _sight;
        private readonly PlanMind _plan;
        private readonly PoolMatch _trial;
        private readonly BotStyle _reply = new BotStyle { IsPlanner = true, Foresight = ReplyForesight };

        public SeatMind(MatchSetup setup, Sight sight, PlanMind plan)
        {
            _setup = setup;
            _sight = sight;
            _plan = plan;
            _trial = new PoolMatch(setup);
        }

        /// <summary>Shooter 가 앉을 구멍. 자리를 고르는 때에만 부른다.</summary>
        public int Choose(PoolMatch match, BotStyle style, Hand hand, ref PoolRandom random)
        {
            int seat = match.SeatOf(match.Shooter);
            int near;
            switch (style.Seat)
            {
                case SeatHabit.Stay:
                    return seat;
                case SeatHabit.Clockwise:
                    int next = (seat + 1) % _setup.Table.PocketCount;
                    return match.CanSit(next) ? next : (next + 1) % _setup.Table.PocketCount;
                case SeatHabit.Random:
                    return PickAny(match, random.Next(_setup.Table.PocketCount - 1));
                case SeatHabit.Block:
                    return FindBlock(match, hand);
                case SeatHabit.ReachOnly:
                    near = FindNear(match);
                    return near != PoolMatch.NoSeat ? near : seat;
                case SeatHabit.LookAhead:
                    return LookAhead(match, style, hand, false, ref random);
                case SeatHabit.SecondBest:
                    return LookAhead(match, style, hand, true, ref random);
                default:
                    near = FindNear(match);
                    return near != PoolMatch.NoSeat ? near : FindBlock(match, hand);
            }
        }

        private int PickAny(PoolMatch match, int skip)
        {
            int pocket = 0;
            while (!match.CanSit(pocket) || skip-- > 0) pocket++;
            return pocket;
        }

        // 앞발에 색 공이 가장 가까이 닿는 구멍. 흰 공이 더 가까운 구멍은 뺀다.
        private int FindNear(PoolMatch match)
        {
            int best = PoolMatch.NoSeat;
            double least = double.PositiveInfinity;
            for (int pocket = 0; pocket < _setup.Table.PocketCount; pocket++)
            {
                if (!match.CanSit(pocket)) continue;
                int ball = match.InReachFrom(match.Shooter, pocket);
                if (ball <= BallSet.Cue) continue;
                ref readonly Pocket hole = ref _setup.Table.PocketAt(pocket);
                double dx = match.Balls.X(ball) - hole.X;
                double dy = match.Balls.Y(ball) - hole.Y;
                double squared = dx * dx + dy * dy;
                if (squared >= least) continue;
                least = squared;
                best = pocket;
            }

            return best;
        }

        // 다음에 칠 쪽이 가장 넣기 쉬운 구멍. 넣을 데가 하나도 없으면 지금 자리다.
        private int FindBlock(PoolMatch match, Hand hand)
        {
            BallSet balls = match.Balls;
            int best = match.SeatOf(match.Shooter);
            double most = 0.0;
            for (int pocket = 0; pocket < _setup.Table.PocketCount; pocket++)
            {
                if (!match.CanSit(pocket)) continue;
                for (int ball = 1; ball < balls.Count; ball++)
                {
                    if (!balls.IsOn(ball) || !_sight.TryAim(balls, ball, pocket, out AimLine line)) continue;
                    double chance = _sight.PotChance(balls, ball, pocket, line, hand);
                    if (chance <= most) continue;
                    most = chance;
                    best = pocket;
                }
            }

            return best;
        }

        // 자리마다 거기 앉은 뒤 상대의 가장 좋은 샷을 작게 셈하고, 그것이 가장 작은 곳에 앉는다
        private int LookAhead(PoolMatch match, BotStyle style, Hand hand, bool isSecond, ref PoolRandom random)
        {
            int seat = match.SeatOf(match.Shooter);
            int best = seat;
            int second = seat;
            double bestValue = double.NegativeInfinity;
            double secondValue = double.NegativeInfinity;
            for (int pocket = 0; pocket < _setup.Table.PocketCount; pocket++)
            {
                if (!match.CanSit(pocket)) continue;
                _trial.CopyFrom(match);
                _trial.Sit(pocket);
                double value = style.Foresight > 0.0
                    ? -_plan.Think(_trial, _reply, hand, PlanDepth.Reply, ref random).Value
                    : _plan.Estimate(_trial, match.Shooter, hand);
                if (pocket == seat) value += StayBonus;
                if (value > bestValue)
                {
                    second = best;
                    secondValue = bestValue;
                    best = pocket;
                    bestValue = value;
                }
                else if (value > secondValue)
                {
                    second = pocket;
                    secondValue = value;
                }
            }

            return isSecond ? second : best;
        }
    }
}
