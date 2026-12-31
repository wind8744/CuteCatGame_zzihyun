using System;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Bots
{
    /// <summary>천을 눈으로 본다: 곧은 길이 비었나, 이 손으로 넣거나 받을 확률이 얼마나 되나, 얼마나 세게 쳐야 하나 (M1 §7.1).</summary>
    internal sealed class Sight
    {
        // 구멍의 테에 걸친 공은 잘 안 들어간다고 본다
        private const double PocketMargin = 0.95;

        // 이보다 비스듬한 공은 난간 한가운데 구멍에 안 들어간다
        private const double LeastFrontal = 0.35;
        private const double LeastCut = 0.2;

        // 길의 폭 (공 지름의 배). 고양이 앞에 세울 공은 조금 스쳐도 된다
        private const double PathWidth = 0.98;
        private const double CatchPathWidth = 0.95;
        private const double Sqrt2 = 1.4142135623730951;
        private const double Tiny = 1e-6;

        private readonly PoolTuning _tuning;
        private readonly PoolTable _table;

        public Sight(MatchSetup setup)
        {
            _tuning = setup.Tuning;
            _table = setup.Table;
        }

        private double Diameter => 2.0 * _tuning.BallRadius;

        /// <summary>공을 구멍 쪽으로 보내는 겨눔. 흰 공의 뒤쪽이라 어떻게 쳐도 못 보내거나 유령 공 자리에 이미 흰 공이 있으면 없다.</summary>
        public bool TryAim(BallSet balls, int ball, int pocket, out AimLine line)
        {
            ref readonly Pocket hole = ref _table.PocketAt(pocket);
            double toX = hole.X - balls.X(ball);
            double toY = hole.Y - balls.Y(ball);

            // 이러면 자른 각이 90도를 넘는다. 짝의 절반이 제곱근 없이 걸러진다.
            if ((balls.X(ball) - balls.X(BallSet.Cue)) * toX + (balls.Y(ball) - balls.Y(BallSet.Cue)) * toY <= 0.0)
            {
                line = default;
                return false;
            }

            double ballDistance = Math.Sqrt(toX * toX + toY * toY);
            toX /= ballDistance;
            toY /= ballDistance;
            double ghostX = balls.X(ball) - toX * Diameter;
            double ghostY = balls.Y(ball) - toY * Diameter;
            double aimX = ghostX - balls.X(BallSet.Cue);
            double aimY = ghostY - balls.Y(BallSet.Cue);
            double cueDistance = Math.Sqrt(aimX * aimX + aimY * aimY);
            if (cueDistance < Tiny)
            {
                line = default;
                return false;
            }

            line = new AimLine(aimX / cueDistance, aimY / cueDistance, toX, toY, ghostX, ghostY, cueDistance, ballDistance);
            return true;
        }

        /// <summary>열린 구멍에 바로 넣을 확률. 길이 없거나 enough 를 못 넘으면 0 이다.</summary>
        public double PotChance(BallSet balls, int ball, int pocket, in AimLine line, Hand hand, double enough = 0.0)
        {
            ref readonly Pocket hole = ref _table.PocketAt(pocket);
            double frontal = hole.Frontal(line.ToX, line.ToY);
            if (line.Cut < LeastCut || frontal < LeastFrontal || !CanStandAt(line.GhostX, line.GhostY)) return 0.0;

            // 길을 살피는 것이 확률의 식보다 훨씬 오래 걸린다
            double chance = Within(hole.Radius * frontal * PocketMargin, line, hand);
            if (chance <= enough) return 0.0;
            if (!IsClear(balls, balls.X(ball), balls.Y(ball), hole.X, hole.Y, ball, BallSet.None)) return 0.0;
            if (!IsClear(balls, balls.X(BallSet.Cue), balls.Y(BallSet.Cue), line.GhostX, line.GhostY, BallSet.Cue, ball)) return 0.0;
            return chance;
        }

        /// <summary>그 구멍에 앉은 고양이의 앞에 세울 확률. 길이 없으면 0 이다.</summary>
        public double CatchChance(BallSet balls, int ball, int pocket, in AimLine line, Hand hand, double reach)
        {
            const double HalfWay = 0.5;
            ref readonly Pocket hole = ref _table.PocketAt(pocket);
            if (line.Cut < LeastCut) return 0.0;
            if (!IsClear(balls, balls.X(BallSet.Cue), balls.Y(BallSet.Cue), line.GhostX, line.GhostY, BallSet.Cue, ball)) return 0.0;

            // 앞발의 절반 앞까지만 비면 된다
            double endX = hole.X - line.ToX * reach * HalfWay;
            double endY = hole.Y - line.ToY * reach * HalfWay;
            if (!IsClear(balls, balls.X(ball), balls.Y(ball), endX, endY, ball, BallSet.Cue, CatchPathWidth)) return 0.0;
            return Within(_tuning.CatRadius + _tuning.BallRadius, line, hand);
        }

        /// <summary>맞은 공을 travel 만큼 굴려 보낼 빠르기.</summary>
        public double SpeedToSend(in AimLine line, double travel)
        {
            double passed = line.Cut * (1.0 + _tuning.BallBounce) * 0.5;
            double squared = 2.0 * _tuning.RollDecel * travel / (passed * passed) + 2.0 * _tuning.RollDecel * line.CueDistance;
            return Math.Max(_tuning.MinSpeed, Math.Min(_tuning.MaxSpeed, Math.Sqrt(squared)));
        }

        /// <summary>두 점 사이가 공 하나 지나갈 만큼 비었나. 두 공까지 없는 셈 친다. 앉은 고양이는 보지 않는다.</summary>
        public bool IsClear(BallSet balls, double ax, double ay, double bx, double by, int ignored, int alsoIgnored, double share = PathWidth)
        {
            double width = Diameter * share;
            for (int i = 0; i < _table.SleeperCount; i++)
            {
                ref readonly SoftBody sleeper = ref _table.SleeperAt(i);
                if (IsNearPath(sleeper.X, sleeper.Y, ax, ay, bx, by, sleeper.Radius + width * 0.5)) return false;
            }

            for (int i = 0; i < balls.Count; i++)
            {
                if (!balls.IsOn(i) || i == ignored || i == alsoIgnored) continue;
                if (IsNearPath(balls.X(i), balls.Y(i), ax, ay, bx, by, width)) return false;
            }

            return true;
        }

        /// <summary>공의 중심이 다닐 수 있는 곳인가.</summary>
        public bool CanStandAt(double x, double y)
        {
            double radius = _tuning.BallRadius;
            return x >= radius && x <= _table.Width - radius && y >= radius && y <= _table.Length - radius;
        }

        // 겨눔의 오차가 자른 각만큼 커져서 맞은 공의 방향이 되고, 그것이 거리 끝에서 half 안에 들 확률
        private double Within(double half, in AimLine line, Hand hand)
        {
            double spread = hand.AimError(line.CueDistance, _tuning.BallRadius) * Math.Max(line.CueDistance, Diameter) / (Diameter * line.Cut);
            return Erf(half / line.BallDistance / (Sqrt2 * spread));
        }

        private static bool IsNearPath(double x, double y, double ax, double ay, double bx, double by, double distance)
        {
            double dx = bx - ax;
            double dy = by - ay;
            double px = x - ax;
            double py = y - ay;
            double squared = dx * dx + dy * dy;
            double along = squared > 0.0 ? Math.Max(0.0, Math.Min(1.0, (px * dx + py * dy) / squared)) : 0.0;
            px -= along * dx;
            py -= along * dy;
            return px * px + py * py < distance * distance;
        }

        /// <summary>
        /// 0 이상에서의 오차 함수. Abramowitz-Stegun 7.1.28 (오차 3e-7 아래) 은 사칙만 쓴다: 지수 함수는 기기마다 마지막 자리가 다르다.
        /// </summary>
        internal static double Erf(double x)
        {
            double sum = 1.0 + x * (0.0705230784 + x * (0.0422820123 + x * (0.0092705272 + x * (0.0001520143 + x * (0.0002765672 + x * 0.0000430638)))));
            double squared = sum * sum;
            double fourth = squared * squared;
            double eighth = fourth * fourth;
            return 1.0 - 1.0 / (eighth * eighth);
        }
    }
}
