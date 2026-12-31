using System;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Bots
{
    /// <summary>보이는 봇 (사람 대역과 상대 고양이들): 곧은 길 가운데 가장 잘 될 것을 친다. 상대와 흰 공의 뒷일은 모른다 (M1 §7.1).</summary>
    internal sealed class SightMind
    {
        // 받기의 값. 차례가 끝나므로 바로 넣기보다 조금 낮게 쳐준다
        private const double CatchWeight = 0.92;

        // 차례의 마지막 샷에는 한 번 더가 없다. 바로 넣기에 얹던 덤을 빼면 받기와 같은 값이다
        private const double LastShotShare = CatchWeight / BotStyle.UsualDirectWeight;

        // 내 앞발에 이미 공이 있으면 그 점수가 얹힌다
        private const double HeldBonus = 0.8;

        // 맞은 공을 거리의 몇 배 갈 만큼 보내나
        private const double DirectTravel = 1.8;
        private const double CatchTravel = 1.25;

        // 가장 큰 확률이 이 아래면 길이 안 보이는 것이다
        private const double LeastChance = 0.02;
        private const double BlindLeastShare = 0.35;
        private const double BlindShareRange = 0.4;

        private readonly MatchSetup _setup;
        private readonly Sight _sight;

        public SightMind(MatchSetup setup, Sight sight)
        {
            _setup = setup;
            _sight = sight;
        }

        /// <summary>Shooter 가 칠 샷. 운은 길이 안 보일 때의 세기에만 쓴다.</summary>
        public BotShot Think(PoolMatch match, BotStyle style, Hand hand, ref PoolRandom random)
        {
            BallSet balls = match.Balls;
            int seat = match.SeatOf(match.Shooter);
            int rivalSeat = match.SeatOf(1 - match.Shooter);
            int held = match.InReachOf(match.Shooter);
            double bonus = held > BallSet.Cue ? HeldBonus : 0.0;
            double directWeight = match.IsLastOfTurn ? style.DirectWeight * LastShotShare : style.DirectWeight;
            double bestChance = 0.0;
            var best = new BotShot(ShotKind.Blind, default, BallSet.None, BallSet.None, 0.0, 0.0);
            for (int ball = 1; ball < balls.Count; ball++)
            {
                if (!balls.IsOn(ball) || ball == held) continue;
                for (int pocket = 0; pocket < _setup.Table.PocketCount; pocket++)
                {
                    if (pocket == rivalSeat || !_sight.TryAim(balls, ball, pocket, out AimLine line)) continue;
                    bool isCatch = pocket == seat;
                    if (style.Shots == (isCatch ? ShotHabit.DirectOnly : ShotHabit.CatchOnly)) continue;
                    double chance = isCatch
                        ? _sight.CatchChance(balls, ball, pocket, line, hand, _setup.ReachOf(match.Shooter))
                        : _sight.PotChance(balls, ball, pocket, line, hand);
                    if (chance <= 0.0 || !_sight.IsFirstHit(balls, ball, line, seat, rivalSeat)) continue;
                    bestChance = Math.Max(bestChance, chance);
                    double value = isCatch ? CatchWeight * chance : directWeight * chance + bonus;
                    if (value <= best.Value) continue;
                    double speed = _sight.SpeedToSend(line, line.BallDistance * (isCatch ? CatchTravel : DirectTravel));
                    best = new BotShot(isCatch ? ShotKind.Catch : ShotKind.Direct, Shot.Toward(line.AimX, line.AimY, speed), ball, pocket, line.CueDistance, value);
                }
            }

            if (bestChance < LeastChance) best = HitNearest(match, held, ref random);
            double slowest = style.SlowestShare * _setup.Tuning.MaxSpeed;
            if (best.Shot.Speed >= slowest) return best;
            return new BotShot(best.Kind, Shot.Toward(best.Shot.DirectionX, best.Shot.DirectionY, slowest), best.Ball, best.Pocket, best.CueDistance, best.Value);
        }

        // 곧게 닿는 공 가운데 가장 가까운 것의 한가운데를 친다. 제 앞발 안의 공은 그것밖에 없을 때만 건드린다.
        private BotShot HitNearest(PoolMatch match, int held, ref PoolRandom random)
        {
            BallSet balls = match.Balls;
            int nearest = FindNearest(match, held, true);
            if (nearest == BallSet.None) nearest = FindNearest(match, held, false);
            if (nearest == BallSet.None) nearest = held;
            double least = SquaredFromCue(balls, nearest);
            double speed = _setup.Tuning.MaxSpeed * (BlindLeastShare + BlindShareRange * random.Next());
            Shot shot = Shot.Toward(balls.X(nearest) - balls.X(BallSet.Cue), balls.Y(nearest) - balls.Y(BallSet.Cue), speed);
            return new BotShot(ShotKind.Blind, shot, nearest, BallSet.None, Math.Sqrt(least), 0.0);
        }

        private int FindNearest(PoolMatch match, int held, bool isClear)
        {
            BallSet balls = match.Balls;
            int nearest = BallSet.None;
            double least = double.PositiveInfinity;
            for (int ball = 1; ball < balls.Count; ball++)
            {
                if (!balls.IsOn(ball) || ball == held) continue;
                double squared = SquaredFromCue(balls, ball);
                if (squared >= least || (isClear && !_sight.IsFirstHit(balls, ball, _sight.AimAtMiddle(balls, ball), match.SeatOf(0), match.SeatOf(1)))) continue;
                least = squared;
                nearest = ball;
            }

            return nearest;
        }

        private static double SquaredFromCue(BallSet balls, int ball)
        {
            double dx = balls.X(ball) - balls.X(BallSet.Cue);
            double dy = balls.Y(ball) - balls.Y(BallSet.Cue);
            return dx * dx + dy * dy;
        }
    }
}
