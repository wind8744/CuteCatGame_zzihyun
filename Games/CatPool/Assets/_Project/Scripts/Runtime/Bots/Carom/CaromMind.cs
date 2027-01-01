using System;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Bots
{
    /// <summary>
    /// 옆 당구대의 샷 찾기 (M2 §8 S1): 공마다 비껴 맞히는 겨눔과 둘레의 방향에 세기와 당점을 하나씩 얹어 굴려 보고, 되는 것 가운데 몇을 제 손의 떨림으로 여러 번 쳐서 가장 잘 되는 것을 고른다.
    /// 만든 뒤에는 할당하지 않는다.
    /// </summary>
    internal sealed class CaromMind
    {
        // 겨눔마다 세기 셋과 당점 하나씩
        private const int PowersPerAim = 3;
        private const int PowerCount = 5;
        private const int PowerStride = 2;
        private const int TipCount = 9;

        // 비낌은 공의 가장자리 조금 안까지
        private const double WidestCut = 0.98;
        private const double ThreeAround = 2.5;
        private const int AroundRoom = 64;

        // 그 쪽에 공이 없을 때 겨눔의 오차를 셈할 거리
        private const double EmptyDistance = 0.8;

        // 되는 길이 없을 때
        private const double BlindPower = 0.5;
        private const double BlindSpread = 0.05;

        // 보이지 않는 데의 어림: 쿠션마다 남는 힘, 어림할 곧은 길의 수, 이보다 느리면 못 간다
        private const double GuessKept = 0.75;
        private const int GuessLegs = 9;
        private const double GuessLeastSpeed = 0.02;

        // 45도의 사인과, 22.5도의 탄젠트
        private const double Diagonal = 0.70710678118654752;
        private const double HalfOctant = 0.41421356237309505;
        private const int Octants = 8;

        private readonly CaromSetup _setup;
        private readonly CaromTrial _trial;
        private readonly double _diameter;
        private readonly double[] _powers;
        private readonly double[] _tipXs = { 0.0, 0.6, -0.6, 0.0, 0.0, 0.45, -0.45, 0.45, -0.45 };
        private readonly double[] _tipYs = { 0.0, 0.0, 0.0, 0.6, -0.6, 0.45, 0.45, -0.45, -0.45 };
        private readonly CaromShot[] _found;
        private readonly double[] _distances;
        private int _count;

        public CaromMind(CaromSetup setup)
        {
            _setup = setup;
            _trial = new CaromTrial(setup);
            _diameter = 2.0 * setup.Tuning.BallRadius;
            _powers = setup.Game == CaromGame.Four ? new[] { 0.22, 0.34, 0.48, 0.64, 0.85 } : new[] { 0.5, 0.62, 0.74, 0.87, 1.0 };
            int room = (CaromDepth.Full.Cuts * (setup.BallCount - 1) + AroundRoom) * PowersPerAim;
            _found = new CaromShot[room];
            _distances = new double[room];
        }

        /// <summary>Shooter 가 칠 샷. 되는 길이 없으면 가장 가까운 공을 반의 세기로 친다 (Chance 0).</summary>
        public CaromBotShot Think(CaromMatch match, CaromStyle style, CaromHand hand, CaromDepth depth, ref PoolRandom random)
        {
            _count = 0;
            AddCuts(match, style, depth.Cuts, ref random);
            AddAround(match, style, depth.Around, ref random);
            int tests = Math.Min(depth.Tests, _count);
            int best = -1;
            int most = 0;
            for (int i = 0; i < tests; i++)
            {
                // 아직 안 본 것 가운데 아무거나 앞으로 데려온다
                int pick = i + random.Next(_count - i);
                CaromShot shot = _found[pick];
                double distance = _distances[pick];
                _found[pick] = _found[i];
                _distances[pick] = _distances[i];
                _found[i] = shot;
                _distances[i] = distance;
                int made = 0;
                for (int draw = 0; draw < depth.Draws; draw++)
                {
                    if (Works(match, hand.Tremble(shot, distance, _setup.Tuning, ref random), style.Sees)) made++;
                }

                if (made <= most) continue;
                most = made;
                best = i;
            }

            // 떨리면 한 번도 안 되는 길이라도 없는 것보다 낫다
            if (best < 0 && _count > 0) best = 0;
            return best >= 0 ? new CaromBotShot(_found[best], _distances[best], (double)most / depth.Draws) : Blind(match, ref random);
        }

        /// <summary>그 샷이 떨지 않고 나갈 때 맞히는 두 공을 적는다.</summary>
        public CaromBotShot NameBalls(CaromMatch match, in CaromBotShot chosen)
        {
            _trial.Scores(match, chosen.Shot);
            return new CaromBotShot(chosen.Shot, chosen.Distance, chosen.Chance, _trial.First, _trial.Second);
        }

        // 닮은 삼각형: 공의 중심에서 지름의 u 배 벗어난 선은 중심까지의 거리로 나눈 만큼 꺾인 쪽이다
        private void AddCuts(CaromMatch match, CaromStyle style, int cuts, ref PoolRandom random)
        {
            CaromBalls balls = match.Balls;
            int cue = CaromBalls.OwnOf(match.Shooter);
            for (int ball = 0; ball < balls.Count; ball++)
            {
                if (!IsAim(match, ball)) continue;
                double x = balls.X(ball) - balls.X(cue);
                double y = balls.Y(ball) - balls.Y(cue);
                double distance = Math.Sqrt(x * x + y * y);
                x /= distance;
                y /= distance;
                for (int i = 0; i < cuts; i++)
                {
                    double sine = ((i + random.Next()) / cuts * 2.0 - 1.0) * WidestCut * Math.Min(1.0, _diameter / distance);
                    double cosine = Math.Sqrt(1.0 - sine * sine);
                    TryAim(match, style, x * cosine - y * sine, y * cosine + x * sine, ref random);
                }
            }
        }

        private void AddAround(CaromMatch match, CaromStyle style, int around, ref PoolRandom random)
        {
            int count = Math.Min(AroundRoom, _setup.Game == CaromGame.Three ? (int)(around * ThreeAround) : around);
            for (int i = 0; i < count; i++)
            {
                // 둘레를 여덟으로 나누고 그 안은 반각의 탄젠트로 잡는다: ((1−t²)/(1+t²), 2t/(1+t²))
                double turn = (i + random.Next()) / count * Octants;
                int octant = Math.Min(Octants - 1, (int)turn);
                double t = (turn - octant) * HalfOctant;
                double x = (1.0 - t * t) / (1.0 + t * t);
                double y = 2.0 * t / (1.0 + t * t);
                if (octant % 2 == 1)
                {
                    double turned = (x - y) * Diagonal;
                    y = (x + y) * Diagonal;
                    x = turned;
                }

                for (int quarter = octant / 2; quarter > 0; quarter--)
                {
                    double turned = -y;
                    y = x;
                    x = turned;
                }

                TryAim(match, style, x, y, ref random);
            }
        }

        private void TryAim(CaromMatch match, CaromStyle style, double x, double y, ref PoolRandom random)
        {
            double distance = -1.0;
            for (int i = 0; i < PowersPerAim; i++)
            {
                double power = _powers[(i * PowerStride + random.Next(PowerStride)) % PowerCount];
                int tip = style.UsesTip ? random.Next(TipCount) : 0;
                CaromShot shot = CaromShot.Toward(x, y, power, _tipXs[tip], _tipYs[tip]);
                if (!Works(match, shot, style.Sees)) continue;
                if (distance < 0.0) distance = DistanceToBall(match, x, y);
                _found[_count] = shot;
                _distances[_count] = distance;
                _count++;
            }
        }

        private bool Works(CaromMatch match, in CaromShot shot, double sees)
        {
            if (double.IsInfinity(sees)) return _trial.Scores(match, shot);
            CaromSight sight = _trial.Look(match, shot, sees);
            return sight == CaromSight.Beyond ? Guess(match) : sight == CaromSight.Made;
        }

        // 보이는 데부터는 곧은 길과 거울 반사다. 맞은 공이 어디로 갔는지는 셈에 넣지 않는다.
        private bool Guess(CaromMatch match)
        {
            double speed = Math.Sqrt(_trial.VelocityX * _trial.VelocityX + _trial.VelocityY * _trial.VelocityY);
            if (speed < GuessLeastSpeed || _trial.First == CaromBalls.None) return false;
            CaromTuning tuning = _setup.Tuning;
            double x = _trial.X;
            double y = _trial.Y;
            double wayX = _trial.VelocityX / speed;
            double wayY = _trial.VelocityY / speed;
            double left = speed * speed / (2.0 * tuning.RollFriction * tuning.Gravity);
            int cushions = _trial.Cushions;
            int cue = CaromBalls.OwnOf(match.Shooter);
            for (int leg = 0; leg < GuessLegs; leg++)
            {
                double toSide = ToWall(x, wayX, tuning.BallRadius, _setup.Table.Width);
                double toEnd = ToWall(y, wayY, tuning.BallRadius, _setup.Table.Length);
                double run = Math.Min(left, Math.Max(0.0, Math.Min(toSide, toEnd)));
                int hit = CaromBalls.None;
                for (int ball = 0; ball < match.Balls.Count; ball++)
                {
                    if (ball == cue || ball == _trial.First) continue;
                    double dx = match.Balls.X(ball) - x;
                    double dy = match.Balls.Y(ball) - y;
                    double along = dx * wayX + dy * wayY;
                    double off = Math.Abs(dx * wayY - dy * wayX);
                    if (along <= 0.0 || off >= _diameter) continue;
                    double at = along - Math.Sqrt(_diameter * _diameter - off * off);
                    if (at <= 0.0 || at >= run) continue;
                    run = at;
                    hit = ball;
                }

                if (hit != CaromBalls.None) return IsAim(match, hit) && hit != match.HeldBy(1 - match.Shooter) && cushions >= _setup.Cushions;
                left -= run;
                if (left <= 0.0) return false;
                x += wayX * run;
                y += wayY * run;
                bool isSide = toSide < toEnd;
                cushions += match.CushionWorthAt(x, y, isSide);
                left *= GuessKept;
                if (isSide) wayX = -wayX;
                else wayY = -wayY;
            }

            return false;
        }

        // 그 쪽으로 곧게 갈 때의 첫 공까지
        private double DistanceToBall(CaromMatch match, double x, double y)
        {
            CaromBalls balls = match.Balls;
            int cue = CaromBalls.OwnOf(match.Shooter);
            double nearest = EmptyDistance;
            for (int ball = 0; ball < balls.Count; ball++)
            {
                if (ball == cue) continue;
                double dx = balls.X(ball) - balls.X(cue);
                double dy = balls.Y(ball) - balls.Y(cue);
                double along = dx * x + dy * y;
                if (along > 0.0 && along < nearest && Math.Abs(dx * y - dy * x) < _diameter) nearest = along;
            }

            return nearest;
        }

        private CaromBotShot Blind(CaromMatch match, ref PoolRandom random)
        {
            CaromBalls balls = match.Balls;
            int cue = CaromBalls.OwnOf(match.Shooter);
            double x = 0.0;
            double y = 0.0;
            double nearest = double.PositiveInfinity;
            for (int ball = 0; ball < balls.Count; ball++)
            {
                if (!IsAim(match, ball)) continue;
                double dx = balls.X(ball) - balls.X(cue);
                double dy = balls.Y(ball) - balls.Y(cue);
                double distance = Math.Sqrt(dx * dx + dy * dy);
                if (distance >= nearest) continue;
                nearest = distance;
                x = dx;
                y = dy;
            }

            double aside = random.NextSigned() * BlindSpread;
            CaromShot shot = CaromShot.Toward(x - y * aside, y + x * aside, BlindPower);
            return new CaromBotShot(shot, DistanceToBall(match, shot.DirectionX, shot.DirectionY), 0.0);
        }

        // 맞히러 갈 공인가. 사구의 상대 공은 아니다
        private bool IsAim(CaromMatch match, int ball)
        {
            return ball != CaromBalls.OwnOf(match.Shooter) && (_setup.Game == CaromGame.Three || CaromBalls.IsRed(ball));
        }

        private static double ToWall(double at, double way, double radius, double length)
        {
            if (way == 0.0) return double.PositiveInfinity;
            return ((way > 0.0 ? length - radius : radius) - at) / way;
        }
    }
}
