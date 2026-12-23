using System;
using System.Collections.Generic;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Bots
{
    /// <summary>
    /// 보이는 것만 아는 봇 (M1 §7.1 의 봇 4): 미리보기가 보여 주는 데까지의 공, 덮칠 수 있는 곳, 거기서 컵까지 곧은 길이 보이나,
    /// 그리고 "컵에 가까이" 만 안다. 처음 하는 사람이다.
    /// </summary>
    public sealed class SightBot
    {
        // 게임에는 한도가 없다. 여기까지 못 끝내면 운이 나쁜 것이 아니라 막힌 것이다.
        private const int MaxStrokes = 20;

        // 이보다 많이 치면 오래 걸린 판이다
        private const int ManyStrokes = 9;
        private const int EpisodeSeed = 500;
        private const int Angles = 120;
        private const int Ranges = 10;

        // 컵이 보이면 거리만큼, 안 보이면 굴러가야 할 길만큼 값이 는다
        private const double SeenDistance = 9.0;
        private const double SeenCost = 0.05;
        private const double HiddenShot = 12.0;
        private const double FarthestRoll = 60.0;
        private const double UnknownCost = 0.25;
        private const double WaterCost = 0.3;
        private const double MissCost = 1.2;
        private const double Indifference = 0.03;

        // 물에 빠진 톡과 이만큼 안에서 비슷한 톡은 또 빠질 것으로 본다 (방향은 라디안, 세기는 비율)
        private const double SameAngle = 0.1;
        private const double SameRange = 0.25;

        private const double LeastPounceChance = 0.2;
        private const double BoxCost = 1.0;
        private const double NearestCup = 0.34;
        private const double SteadiestHand = 0.06;

        private readonly Field _field;
        private readonly WalkMap _map;
        private readonly WalkMap _rolls;
        private readonly HoleData _hole;
        private readonly BotNoise _noise;
        private readonly bool _usesPounce;
        private readonly double _pounceAim;
        private readonly int _leap;

        public SightBot(Field field, WalkMap map, BotNoise noise, bool usesPounce)
        {
            _field = field;
            _map = map;
            _hole = field.Hole;
            _noise = noise;
            _usesPounce = usesPounce;
            _pounceAim = Math.Max(noise.PounceAim, SteadiestHand);
            _leap = SimClock.ToTicks(field.Tuning.PounceLeapTime);
            _rolls = new WalkMap(new Field(ForRollingBall(_hole), field.Tuning));
        }

        /// <summary>티에서부터 episodes 판을 친다.</summary>
        public SightResult Play(int episodes)
        {
            var strokes = new int[episodes];
            BotDesk.ForEach(episodes, _field, _map, (i, desk) => strokes[i] = PlayOne(new BotRandom(EpisodeSeed + i), desk));
            var result = new SightResult();
            int sum = 0;
            int one = 0;
            int safe = 0;
            foreach (int count in strokes)
            {
                sum += count;
                if (count == 1) one++;
                if (count <= _hole.Par + 1) safe++;
                if (count > MaxStrokes) result.Unfinished++;
                if (count > ManyStrokes) result.Slow++;
            }

            result.AverageStrokes = sum / (double)episodes;
            result.OneStrokeShare = one / (double)episodes;
            result.SafeShare = safe / (double)episodes;
            return result;
        }

        // 공이 굴러갈 수 있는 길: 낮은 것도 막고 물도 막지만, 은박지는 그냥 지난다.
        // 고양이의 길로 재면 책 더미 앞에서 아홉 타를 헤맨다 (M1 §7.5).
        private static HoleData ForRollingBall(HoleData hole)
        {
            return new HoleData
            {
                Width = hole.Width,
                Height = hole.Height,
                TeeX = hole.TeeX,
                TeeY = hole.TeeY,
                CupX = hole.CupX,
                CupY = hole.CupY,
                Walls = Array.ConvertAll(hole.Walls, wall => new WallSegment(wall.X1, wall.Y1, wall.X2, wall.Y2, true)),
                Zones = Array.FindAll(hole.Zones, zone => zone.Kind == ZoneKind.Water),
                Mochis = hole.Mochis,
                Boxes = hole.Boxes,
            };
        }

        private int PlayOne(BotRandom random, BotDesk desk)
        {
            var noise = new BounceNoise(_noise.Bounce).With(random);
            double x = _hole.TeeX;
            double y = _hole.TeeY;
            Stroke stroke = desk.Stroke;

            // 이 자리에서 물에 빠진 톡들. 화면에 지난번 길이 남으므로 (허브 §6.4) 처음 하는 사람도 같은 톡을 되풀이하지는 않는다.
            var drowned = new List<ShotInput>();
            for (int count = 1; count <= MaxStrokes; count++)
            {
                FindShot(x, y, drowned, desk, random, out double angle, out double range);
                ShotInput shot = ShotInput.FromAngle(angle + random.Gauss() * _noise.Aim, range * (1.0 + random.Gauss() * _noise.Power), _field.Tuning);
                stroke.Begin(x, y, shot, noise);
                BallEnd end = stroke.Outcome;
                BallState last = stroke.BallAt(stroke.LastTick);
                if (_usesPounce && end != BallEnd.Holed)
                {
                    stroke.RunTo(stroke.LastTick);
                    if (Pounce(desk, random, noise))
                    {
                        end = desk.After.End;
                        last = desk.After[desk.After.LastTick];
                    }
                }

                if (end == BallEnd.Holed) return count;
                if (end == BallEnd.Water)
                {
                    drowned.Add(shot);
                    continue;
                }

                drowned.Clear();
                x = last.X;
                y = last.Y;
            }

            return MaxStrokes + 1;
        }

        // 컵이 곧게 보이는 때 가운데 가장 넣기 쉬운 때에 친다. 물에 빠질 공이면 빠지기 전에 잡는다.
        private bool Pounce(BotDesk desk, BotRandom random, BounceNoise noise)
        {
            Stroke stroke = desk.Stroke;
            int best = -1;
            double bestChance = LeastPounceChance;
            for (int tick = 0; tick + _leap < stroke.LastTick; tick += 2)
            {
                if (!stroke.CanPounceAt(tick)) continue;
                double chance = BatChance(stroke.BallAt(tick + _leap));
                if (chance <= bestChance + 0.02) continue;
                bestChance = chance;
                best = tick;
            }

            bool isRescue = false;
            for (int tick = stroke.LastTick - _leap - 1; tick >= 0 && best < 0 && stroke.Outcome == BallEnd.Water; tick--)
            {
                ref readonly BallState ball = ref stroke.BallAt(tick + _leap);
                if (!stroke.CanPounceAt(tick) || _field.IsOn(ZoneKind.Water, ball.X, ball.Y)) continue;
                best = Math.Max(0, tick - 6);
                isRescue = true;
            }

            if (best < 0) return false;
            int at = NearestPounce.Find(stroke, best + (int)Math.Round(random.Gauss() * _noise.Time * SimClock.TicksPerSecond), 10);
            if (at < 0) return false;
            BallState hit = stroke.BallAt(at + _leap);
            PounceInput input = isRescue ? PounceInput.Catch : PounceInput.BatAtAngle(Math.Atan2(_hole.CupY - hit.Y, _hole.CupX - hit.X) + random.Gauss() * _noise.PounceAim);
            Stroke.Resolve(_field, hit, input, desk.After, 0, noise);
            return true;
        }

        private void FindShot(double x, double y, List<ShotInput> drowned, BotDesk desk, BotRandom random, out double angle, out double range)
        {
            double best = double.MaxValue;
            angle = 0.0;
            range = 1.0;
            double offset = random.Next() * 2.0 * Math.PI;
            double toCup = Math.Atan2(_hole.CupY - y, _hole.CupX - x);
            double distance = Geometry.Distance(x, y, _hole.CupX, _hole.CupY);
            for (int a = 0; a <= Angles; a++)
            {
                bool isAtCup = a == Angles;
                double tryAngle = isAtCup ? toCup : offset + a * 2.0 * Math.PI / Angles;
                for (int r = 1; r <= Ranges; r++)
                {
                    double tryRange = isAtCup ? distance + 0.25 * (r - 2) : AimGrid.RangeFromPull(r / (double)Ranges, _field.Tuning);
                    desk.Preview.Compute(x, y, ShotInput.FromAngle(tryAngle, tryRange, _field.Tuning));
                    double value = (IsLikeAny(drowned, tryAngle, tryRange) ? DrownedValue(x, y) : Judge(desk.Preview)) + Indifference * random.Next();
                    if (value >= best) continue;
                    best = value;
                    angle = tryAngle;
                    range = tryRange;
                }
            }
        }

        private double DrownedValue(double x, double y)
        {
            return 1.0 + Look(x, y) + WaterCost;
        }

        private static bool IsLikeAny(List<ShotInput> shots, double angle, double range)
        {
            foreach (ShotInput shot in shots)
            {
                shot.GetDirection(out double dx, out double dy);
                bool isSameWay = Math.Abs(BotMath.WrapAngle(Math.Atan2(dy, dx) - angle)) < SameAngle;
                if (isSameWay && Math.Abs(shot.Range - range) < SameRange * shot.Range) return true;
            }

            return false;
        }

        // 미리보기에 보이는 것만으로 매긴 값 (남은 타수의 어림)
        private double Judge(ShotPreview preview)
        {
            ref readonly BallState seen = ref preview.BallAt(preview.VisibleTicks);
            double value;
            switch (preview.Outcome)
            {
                case BallEnd.Holed:
                    return 1.0;
                case BallEnd.Water:
                    ref readonly BallState start = ref preview.BallAt(0);
                    value = DrownedValue(start.X, start.Y);
                    break;
                case BallEnd.Stopped:
                    value = 1.0 + Look(seen.X, seen.Y);
                    break;
                default:
                    value = 1.0 + UnknownCost + Look(seen.X, seen.Y);
                    break;
            }

            if (!_usesPounce) return value;
            for (int tick = _leap; tick <= preview.VisibleTicks; tick += 4)
            {
                if (!preview.CanContactAt(tick)) continue;

                // 곧은 길이 안 보이면 덮칠 까닭도 없다. 0 을 그대로 셈하면 먼 데서는 어느 톡이나 똑같이 좋아 보인다.
                double chance = BatChance(preview.BallAt(tick));
                if (chance > 0.0) value = Math.Min(value, 1.0 + (1.0 - chance) * MissCost);
            }

            return value;
        }

        // 거기서 컵 쪽으로 덮쳐 치면 들어갈 확률. 곧은 길이 안 보이면 0 이다.
        private double BatChance(in BallState ball)
        {
            if (!BotMath.HasClearBat(_field, ball.X, ball.Y, _field.BatSpeed(BotMath.Speed(ball)))) return 0.0;
            return BotMath.CupChance(_field, Geometry.Distance(ball.X, ball.Y, _hole.CupX, _hole.CupY), _pounceAim, NearestCup);
        }

        private double Look(double x, double y)
        {
            double distance = Geometry.Distance(x, y, _hole.CupX, _hole.CupY);
            if (distance <= SeenDistance && BotMath.HasClearRoll(_field, x, y, _hole.CupX, _hole.CupY)) return 1.0 + SeenCost * distance;
            double roll = _rolls.Distance(x, y, _hole.CupX, _hole.CupY);
            foreach (BoxData box in _hole.Boxes)
            {
                double through = _rolls.Distance(x, y, box.InX, box.InY) + BoxCost + _rolls.Distance(box.CatOutX, box.CatOutY, _hole.CupX, _hole.CupY);
                roll = Math.Min(roll, through);
            }

            return 2.0 + Math.Min(roll, FarthestRoll) / HiddenShot;
        }
    }
}
