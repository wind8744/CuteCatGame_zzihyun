using System;
using System.Collections.Generic;
using System.Threading;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Bots
{
    /// <summary>
    /// 한 수 찾기 (M1 §7.1 의 봇 3): 티에서 방향 360 × 세기 18 을 훑고, 될 만한 길마다 오차를 넣어 쳐서 들어가는 비율을 잰다.
    /// 티에서만 치므로 "이 홀을 한 타로 끝낼 수 있나, 얼마나 어렵나" 의 답이다.
    /// </summary>
    public sealed class AceSearch
    {
        private const int Angles = 360;
        private const int Ranges = 18;
        private const double WeakestRange = 1.0;
        private const double GoodNominal = 0.5;

        // 표와 어림으로 고른 덮치기에 매기는 확률
        private const double DunkChance = 0.6;
        private const double LetGoChance = 0.7;
        private const double TableTrust = 0.9;
        private const double LeastTableChance = 0.15;
        private const double PounceShareOfNoPounce = 0.98;

        private const int MeasureTries = 400;
        private const int LocalTries = 30;
        private const int LeastMeasured = 3;
        private const int FamilyLimit = 14;
        private const int FamilySize = 30;
        private const double FamilyWidth = 0.12;
        private const int MeasureSeed = 90000;

        private readonly Field _field;
        private readonly WalkMap _map;
        private readonly HoleData _hole;
        private readonly BotNoise _noise;
        private readonly bool _usesPounce;
        private readonly bool _isCatEverywhere;
        private readonly bool _canLetGo;
        private readonly int _leap;
        private readonly int _ready;
        private readonly DropTable _drops;

        /// <param name="drops">같은 홀의 표. 덮치기를 안 쓰면 null 이다. 오차가 달라도 같은 표를 함께 쓴다.</param>
        /// <param name="isCatEverywhere">고양이가 어디에나 있다고 친다: 고양이의 길이 하는 일을 재는 시험.</param>
        public AceSearch(Field field, WalkMap map, BotNoise noise, DropTable drops, bool isCatEverywhere = false)
        {
            _field = field;
            _map = map;
            _hole = field.Hole;
            _noise = noise;
            _usesPounce = drops != null;
            _drops = drops;
            _isCatEverywhere = isCatEverywhere;
            _canLetGo = _hole.Kkamis.Length > 0 || Array.Exists(_hole.Zones, zone => zone.Kind == ZoneKind.Slope);
            _leap = SimClock.ToTicks(field.Tuning.PounceLeapTime);
            _ready = SimClock.ToTicks(field.Tuning.PounceReadyTime);
        }

        private double StrongestRange => _field.Tuning.MaxRange;

        /// <summary>가장 나은 길부터 routes 개. 없으면 빈 목록이다.</summary>
        public List<AceRoute> FindRoutes(int routes)
        {
            double[] map = BuildMap();
            var order = new List<int>();
            for (int i = 0; i < map.Length; i++)
            {
                if (map[i] > 0.1) order.Add(i);
            }

            var smooth = new double[map.Length];
            foreach (int i in order) smooth[i] = Smooth(map, i);
            order.Sort((a, b) => smooth[a] != smooth[b] ? smooth[b].CompareTo(smooth[a]) : a.CompareTo(b));

            var best = new List<AceRoute>();
            foreach (List<int> family in GroupByAngle(order))
            {
                var polished = new AceRoute[family.Count];
                BotDesk.ForEach(family.Count, _field, _map, (i, desk) =>
                {
                    polished[i] = Polish(AngleOf(family[i]), RangeOf(family[i]), desk, new BotRandom(family[i]));
                });
                best.Add(Best(polished));
            }

            // 서른 번 쳐 본 확률은 거칠다. 앞의 몇을 제대로 재고 나서 고른다.
            SortByChance(best);
            int measured = Math.Max(routes, LeastMeasured);
            if (best.Count > measured) best.RemoveRange(measured, best.Count - measured);
            for (int i = 0; i < best.Count; i++) best[i] = Measure(best[i]);
            SortByChance(best);
            if (best.Count > routes) best.RemoveRange(routes, best.Count - routes);
            return best;
        }

        /// <summary>다른 판에서 찾은 길을 이 판에서 친다. 조금씩 다시 겨눠 가장 나은 것으로 재므로, 확률이 크게 다르면 그 길이 생기거나 사라진 것이다.</summary>
        public AceRoute Reaim(AceRoute route)
        {
            const int AngleSteps = 9;
            const int RangeSteps = 3;
            const double AngleStep = 0.02;
            const double RangeStep = 0.5;
            var tries = new AceRoute[AngleSteps * RangeSteps];
            BotDesk.ForEach(tries.Length, _field, _map, (i, desk) =>
            {
                double angle = route.Angle + (i / RangeSteps - AngleSteps / 2) * AngleStep;
                double range = Math.Min(StrongestRange, route.Range + (i % RangeSteps - RangeSteps / 2) * RangeStep);
                tries[i] = Polish(angle, range, desk, new BotRandom(i));
            });
            return Measure(Best(tries));
        }

        /// <summary>그 길을 손의 오차 없이 칠 때의 톡과 덮치기.</summary>
        public AceAnswer AnswerOf(AceRoute route)
        {
            var desk = new BotDesk(_field, _map);
            Roll(desk, route.Angle, route.Range, null);
            Option best = ChooseOption(desk, desk.Stroke.Outcome == BallEnd.Holed, null);
            return new AceAnswer(route.Angle, route.Range, best.Tick, best.IsCatch, best.Angle);
        }

        /// <summary>외운 답을 그대로 친다: 톡도, 덮치는 때와 방향도 다시 고르지 않는다. 손의 오차만 넣어 들어간 비율(0–1)을 준다.</summary>
        public double Replay(AceAnswer answer)
        {
            int holed = 0;
            var remembered = new Option(answer.PounceTick, answer.IsCatch, answer.PounceAngle, 1.0);
            BotDesk.ForEach(MeasureTries, _field, _map, (i, desk) =>
            {
                if (Try(answer.Angle, answer.Range, desk, new BotRandom(MeasureSeed + i), out _, out _, null, remembered)) Interlocked.Increment(ref holed);
            });
            return holed / (double)MeasureTries;
        }

        /// <summary>외운 첫 톡을 그대로 치고, 덮치는 때와 방향만 이 판을 보고 새로 고른다. 손의 오차를 넣어 들어간 비율(0–1)을 준다.</summary>
        public double Retap(AceAnswer answer)
        {
            return Measure(new AceRoute(answer.Angle, answer.Range, 0.0, 0.0, 0.0)).Chance;
        }

        /// <summary>티에서 어디로 어떻게 쳐도 고양이가 공까지 갈 수 없는 데서 끝나는 톡의 수 (은박지 위는 발끝으로 들어가므로 뺀다). 0 이어야 한다.</summary>
        public int CountStranded()
        {
            const double Close = 0.6;
            int stranded = 0;
            BotDesk.ForEach(Angles * Ranges, _field, _map, (i, desk) =>
            {
                desk.Stroke.Begin(_hole.TeeX, _hole.TeeY, ShotInput.FromAngle(AngleOf(i), RangeOf(i), _field.Tuning));
                if (desk.Stroke.Outcome != BallEnd.Stopped) return;
                ref readonly BallState rest = ref desk.Stroke.BallAt(desk.Stroke.LastTick);
                if (_field.IsForbiddenToCat(rest.X, rest.Y)) return;
                int cell = _map.CellNear(rest.X, rest.Y);
                if (Geometry.Distance(rest.X, rest.Y, _map.CellX(cell), _map.CellY(cell)) > Close) Interlocked.Increment(ref stranded);
            });
            return stranded;
        }

        /// <summary>이 톡이 절반 넘게 들어갈 만한가를 방향과 세기마다 적는다.</summary>
        public bool[] FindGoodShots()
        {
            double[] map = BuildMap();
            return Array.ConvertAll(map, chance => chance >= GoodNominal);
        }

        /// <summary>그 길로 쳐서 들어간 판을 count 개까지 남긴다 (그림용).</summary>
        public List<AceTrace> TraceRoute(AceRoute route, int count)
        {
            var traces = new List<AceTrace>();
            var desk = new BotDesk(_field, _map);
            for (int i = 0; i < MeasureTries && traces.Count < count; i++)
            {
                var trace = new AceTrace();
                if (Try(route.Angle, route.Range, desk, new BotRandom(MeasureSeed + i), out _, out _, trace)) traces.Add(trace);
            }

            return traces;
        }

        private double[] BuildMap()
        {
            var map = new double[Angles * Ranges];
            BotDesk.ForEach(Angles, _field, _map, (a, desk) =>
            {
                for (int r = 0; r < Ranges; r++)
                {
                    int i = a * Ranges + r;
                    Roll(desk, AngleOf(i), RangeOf(i), null);
                    map[i] = Nominal(desk);
                }
            });
            return map;
        }

        private static double AngleOf(int index)
        {
            return index / Ranges * 2.0 * Math.PI / Angles;
        }

        private double RangeOf(int index)
        {
            return WeakestRange + (StrongestRange - WeakestRange) * (index % Ranges + 1) / Ranges;
        }

        private void Roll(BotDesk desk, double angle, double range, IRollDisturbance noise)
        {
            desk.Stroke.Begin(_hole.TeeX, _hole.TeeY, ShotInput.FromAngle(angle, range, _field.Tuning), noise);
            if (_usesPounce && !_isCatEverywhere) desk.Stroke.RunTo(desk.Stroke.LastTick);
        }

        private bool CanPounceAt(Stroke stroke, int tick)
        {
            if (!_isCatEverywhere) return stroke.CanPounceAt(tick);
            ref readonly BallState ball = ref stroke.BallAt(tick + _leap);
            return tick >= _ready && !_field.IsOn(ZoneKind.Water, ball.X, ball.Y);
        }

        // 오차 없이 본 가망
        private double Nominal(BotDesk desk)
        {
            double chance = desk.Stroke.Outcome == BallEnd.Holed ? 1.0 : 0.0;
            if (!_usesPounce) return chance;
            List<Option> options = FindOptions(desk, 6, 1);
            return options.Count > 0 ? Math.Max(chance * PounceShareOfNoPounce, options[0].Chance) : chance;
        }

        private List<Option> FindOptions(BotDesk desk, int stride, int top)
        {
            var options = new List<Option>();
            Stroke stroke = desk.Stroke;
            for (int tick = 0; tick + _leap < stroke.LastTick; tick += stride)
            {
                if (!CanPounceAt(stroke, tick)) continue;
                ref readonly BallState ball = ref stroke.BallAt(tick + _leap);
                double hx = _hole.CupX - ball.X;
                double hy = _hole.CupY - ball.Y;
                double distance = Math.Sqrt(hx * hx + hy * hy);
                if (_field.IsOverCup(ball.X, ball.Y)) options.Add(new Option(tick, true, 0.0, DunkChance));
                if (_canLetGo)
                {
                    Stroke.Resolve(_field, ball, PounceInput.Catch, desk.Trial, 0);
                    if (desk.Trial.End == BallEnd.Holed) options.Add(new Option(tick, true, 0.0, LetGoChance));
                }

                double speed = _field.BatSpeed(BotMath.Speed(ball));
                if (BotMath.ArrivesAtCup(_field, speed, distance) && BotMath.HasClearRoll(_field, ball.X, ball.Y, _hole.CupX, _hole.CupY))
                {
                    options.Add(new Option(tick, false, Math.Atan2(hy, hx), BotMath.CupChance(_field, distance, _noise.PounceAim, 0.05)));
                }

                AddFromTable(options, tick, ball, speed);
            }

            options.Sort((a, b) => a.Chance != b.Chance ? b.Chance.CompareTo(a.Chance) : a.Tick.CompareTo(b.Tick));
            if (options.Count > top) options.RemoveRange(top, options.Count - top);
            return options;
        }

        private void AddFromTable(List<Option> options, int tick, in BallState ball, double speed)
        {
            int cell = _drops.CellOf(ball.X, ball.Y);
            if (cell < 0) return;
            int s = DropTable.SpeedOf(speed);
            double best = 0.0;
            int bestDirection = 0;
            for (int d = 0; d < DropTable.Directions; d++)
            {
                double chance = TableChance(cell, d, s) * TableTrust;
                if (chance <= best) continue;
                best = chance;
                bestDirection = d;
            }

            if (best > LeastTableChance) options.Add(new Option(tick, false, DropTable.AngleOf(bestDirection), best));
        }

        // 방향 오차만큼 이웃한 방향을 섞는다
        private double TableChance(int cell, int direction, int speed)
        {
            const int Spread = 3;
            double sigma = Math.Max(_noise.PounceAim, 0.02) / DropTable.AngleOf(1);
            double sum = 0.0;
            double weights = 0.0;
            for (int k = -Spread; k <= Spread; k++)
            {
                double weight = Math.Exp(-0.5 * k * k / (sigma * sigma + 0.3));
                if (_drops.Drops(cell, direction + k, speed)) sum += weight;
                weights += weight;
            }

            return sum / weights;
        }

        // 오차를 넣어 정말로 쳐 본다
        private bool Try(double angle, double range, BotDesk desk, BotRandom random, out bool hasPounced, out int bounces, AceTrace trace = null, Option? remembered = null)
        {
            hasPounced = false;
            var noise = new BounceNoise(_noise.Bounce).With(random);
            Stroke stroke = desk.Stroke;
            double aimed = angle + random.Gauss() * _noise.Aim;
            Roll(desk, aimed, range * (1.0 + random.Gauss() * _noise.Power), noise);
            bool isIn = stroke.Outcome == BallEnd.Holed;
            if (remembered.HasValue) stroke.RunTo(stroke.LastTick);
            Option best = remembered ?? ChooseOption(desk, isIn, noise);
            int tick = best.Tick < 0 ? -1 : Shift(stroke, best.Tick + (int)Math.Round(random.Gauss() * _noise.Time * SimClock.TicksPerSecond));
            if (tick < 0)
            {
                trace?.Copy(stroke, stroke.LastTick);
                bounces = stroke.BallAt(stroke.LastTick).Bounces;
                return isIn;
            }

            hasPounced = true;
            int contact = tick + _leap;
            PounceInput input = best.IsCatch ? PounceInput.Catch : PounceInput.BatAtAngle(best.Angle + random.Gauss() * _noise.PounceAim);
            Stroke.Resolve(_field, stroke.BallAt(contact), input, desk.After, 0, best.IsCatch ? null : noise);
            if (trace != null)
            {
                trace.Copy(stroke, contact);
                trace.CopyAfter(desk.After, contact);
            }

            bounces = stroke.BallAt(contact).Bounces + desk.After[desk.After.LastTick].Bounces;
            return desk.After.End == BallEnd.Holed;
        }

        // 가망이 큰 것부터 방향을 조금씩 틀어 일곱 번 쳐 보고 고른다
        private Option ChooseOption(BotDesk desk, bool isIn, BounceNoise noise)
        {
            const int Tries = 7;
            const double Fan = 0.45;
            var best = new Option(-1, false, 0.0, isIn ? PounceShareOfNoPounce : 0.0);
            if (!_usesPounce) return best;
            foreach (Option option in FindOptions(desk, 3, 14))
            {
                if (option.Chance <= best.Chance && option.Chance < 0.3) break;
                double chance = DunkChance;
                if (!option.IsCatch)
                {
                    int holed = 0;
                    for (int k = 0; k < Tries; k++)
                    {
                        double angle = option.Angle + (k - Tries / 2) * Fan * _noise.PounceAim;
                        Stroke.Resolve(_field, desk.Stroke.BallAt(option.Tick + _leap), PounceInput.BatAtAngle(angle), desk.Trial, 0, noise);
                        if (desk.Trial.End == BallEnd.Holed) holed++;
                    }

                    chance = holed / (double)Tries;
                }

                if (chance > best.Chance) best = new Option(option.Tick, option.IsCatch, option.Angle, chance);
            }

            return best;
        }

        // 손이 어긋난 틱에 못 덮치면 가까운 되는 틱으로 옮긴다. 없으면 -1.
        private static int Shift(Stroke stroke, int tick)
        {
            return NearestPounce.Find(stroke, tick, 8);
        }

        private AceRoute Polish(double angle, double range, BotDesk desk, BotRandom random)
        {
            double chance = Rate(angle, range, desk, random);
            for (int pass = 0; pass < 2; pass++)
            {
                double da = pass == 0 ? 0.012 : 0.006;
                double dr = pass == 0 ? 0.35 : 0.18;
                double centerAngle = angle;
                double centerRange = range;
                for (int side = 0; side < 4; side++)
                {
                    double a = centerAngle + (side == 0 ? da : side == 1 ? -da : 0.0);
                    double r = Math.Min(StrongestRange, centerRange + (side == 2 ? dr : side == 3 ? -dr : 0.0));
                    double rate = Rate(a, r, desk, random);
                    if (rate <= chance) continue;
                    chance = rate;
                    angle = a;
                    range = r;
                }
            }

            return new AceRoute(angle, range, chance, 0.0, 0.0);
        }

        private double Rate(double angle, double range, BotDesk desk, BotRandom random)
        {
            int holed = 0;
            for (int i = 0; i < LocalTries; i++)
            {
                if (Try(angle, range, desk, random, out _, out _)) holed++;
            }

            return holed / (double)LocalTries;
        }

        private AceRoute Measure(AceRoute route)
        {
            const int Missed = -1;
            int pounced = 0;
            var bounces = new int[MeasureTries];
            BotDesk.ForEach(MeasureTries, _field, _map, (i, desk) =>
            {
                bool isIn = Try(route.Angle, route.Range, desk, new BotRandom(MeasureSeed + i), out bool hasPounced, out int count);
                bounces[i] = isIn ? count : Missed;
                if (isIn && hasPounced) Interlocked.Increment(ref pounced);
            });
            int[] kept = Array.FindAll(bounces, count => count != Missed);
            Array.Sort(kept);
            double chance = kept.Length / (double)MeasureTries;
            return new AceRoute(route.Angle, route.Range, chance, kept.Length > 0 ? pounced / (double)kept.Length : 0.0, kept.Length > 0 ? kept[kept.Length / 2] : 0.0);
        }

        private static double Smooth(double[] map, int index)
        {
            int r = index % Ranges;
            int row = index - r;
            double sum = 2.0 * map[index] + map[(row + Ranges) % map.Length + r] + map[(row + map.Length - Ranges) % map.Length + r];
            if (r > 0) sum += map[index - 1];
            if (r < Ranges - 1) sum += map[index + 1];
            return sum;
        }

        // 방향이 비슷한 톡끼리 한 갈래로 묶는다
        private static List<List<int>> GroupByAngle(List<int> order)
        {
            var families = new List<List<int>>();
            foreach (int index in order)
            {
                List<int> home = families.Find(family => Math.Abs(BotMath.WrapAngle(AngleOf(family[0]) - AngleOf(index))) < FamilyWidth);
                if (home != null)
                {
                    if (home.Count < FamilySize) home.Add(index);
                }
                else if (families.Count < FamilyLimit)
                {
                    families.Add(new List<int> { index });
                }
            }

            return families;
        }

        private static AceRoute Best(AceRoute[] routes)
        {
            AceRoute best = routes[0];
            foreach (AceRoute route in routes)
            {
                if (route.Chance > best.Chance) best = route;
            }

            return best;
        }

        // 같은 확률이면 앞의 것이 앞에 남는다: 갈래는 둘레의 톡까지 좋은 차례로 와서, 앞의 것이 덜 예민하다
        private static void SortByChance(List<AceRoute> routes)
        {
            for (int i = 1; i < routes.Count; i++)
            {
                AceRoute route = routes[i];
                int at = i;
                for (; at > 0 && routes[at - 1].Chance < route.Chance; at--) routes[at] = routes[at - 1];
                routes[at] = route;
            }
        }

        private readonly struct Option
        {
            public Option(int tick, bool isCatch, double angle, double chance)
            {
                Tick = tick;
                IsCatch = isCatch;
                Angle = angle;
                Chance = chance;
            }

            public int Tick { get; }
            public bool IsCatch { get; }
            public double Angle { get; }
            public double Chance { get; }
        }
    }
}
