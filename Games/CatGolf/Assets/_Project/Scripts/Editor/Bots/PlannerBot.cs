using System;
using System.Collections.Generic;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Bots
{
    /// <summary>
    /// 계획하는 봇과 되는 대로 쓰는 봇 (M1 §7.1 의 봇 1, 2). 방의 모든 자리에서 "여기서 몇 타 남았나" 를 되풀이해 셈하고,
    /// 톡과 덮치기를 함께 고른다. 이미 다 아는 사람이다.
    /// </summary>
    public sealed class PlannerBot
    {
        private const int MaxStrokes = 9;
        private const int EpisodeSeed = 1000;

        // 두 타에 잡으면 0.08 타쯤의 이득은 오차 속이다
        private const double LeastGain = 0.08;
        private const double SameValue = 0.2;
        private const double MissCost = 1.25;
        private const double TableCost = 0.05;

        // 표가 고른 덮치기를 실제 공으로 몇 번 쳐 보나: 톡을 고르는 동안과, 정말 덮칠 때의 후보마다
        private const int QuickTries = 2;
        private const int CarefulTries = 16;
        private const int TriedChoices = 12;
        private const double LongestStraight = 6.0;

        private readonly Field _field;
        private readonly WalkMap _map;
        private readonly HoleData _hole;
        private readonly PlanPolicy _policy;
        private readonly BotNoise _noise;
        private readonly StrokeValue _value;
        private readonly BatTable _table;
        private readonly int _leap;

        public PlannerBot(Field field, WalkMap map, PlanPolicy policy, BotNoise noise)
        {
            _field = field;
            _map = map;
            _hole = field.Hole;
            _policy = policy;
            _noise = noise;
            _value = new StrokeValue(field, map);
            _table = new BatTable(field, map, _value);
            _leap = SimClock.ToTicks(field.Tuning.PounceLeapTime);
        }

        private bool Chooses => _policy == PlanPolicy.Full || _policy == PlanPolicy.CatchOnly;

        /// <summary>칸마다의 값을 passes 번 고친다. 많을수록 먼 앞까지 안다.</summary>
        public void Learn(int passes)
        {
            for (int pass = 0; pass < passes; pass++)
            {
                _table.Refresh();
                var next = (double[])_value.Values.Clone();
                int seed = pass * 31;
                BotDesk.ForEach(next.Length, _field, _map, (cell, desk) =>
                {
                    if (!_value.IsPlace[cell]) return;
                    var random = new BotRandom(cell * 7919 + seed);
                    next[cell] = FindShot(_value.X(cell), _value.Y(cell), desk, random, Effort.Quick, out _, out _);
                });
                _value.Values = next;
            }

            _table.Refresh();
        }

        /// <summary>티에서부터 episodes 판을 친다.</summary>
        public PlanResult Play(int episodes)
        {
            FindShot(_hole.TeeX, _hole.TeeY, new BotDesk(_field, _map), new BotRandom(5), Effort.Tee, out double angle, out double range);
            var played = new Episode[episodes];
            BotDesk.ForEach(episodes, _field, _map, (i, desk) => played[i] = PlayOne(EpisodeSeed + i, desk, angle, range));

            var result = new PlanResult();
            double strokes = 0.0;
            double window = 0.0;
            int windows = 0;
            int one = 0;
            int two = 0;
            foreach (Episode episode in played)
            {
                strokes += episode.Strokes;
                window += episode.Window;
                windows += episode.Windows;
                if (episode.Strokes == 1) one++;
                if (episode.Strokes <= 2) two++;
                if (episode.Strokes > MaxStrokes) result.Unfinished++;
            }

            result.TwoStrokeBounces = Median(Array.ConvertAll(Array.FindAll(played, episode => episode.Strokes == 2), episode => (double)episode.MostBounces));
            result.LaterSeconds = Median(Array.ConvertAll(Array.FindAll(played, episode => episode.Strokes > 1 && episode.Strokes <= MaxStrokes), episode => episode.LaterSeconds));

            result.AverageStrokes = strokes / episodes;
            result.OneStrokeShare = one / (double)episodes;
            result.TwoStrokeShare = two / (double)episodes;
            result.PounceWindow = windows > 0 ? window / windows : 0.0;
            return result;
        }

        /// <summary>한 타로 못 넣는 홀의 그림: 가장 적게 치고 끝낸 판의 타마다의 자취.</summary>
        public List<AceTrace> TraceShortest(int episodes)
        {
            var desk = new BotDesk(_field, _map);
            FindShot(_hole.TeeX, _hole.TeeY, desk, new BotRandom(5), Effort.Tee, out double angle, out double range);
            List<AceTrace> shortest = null;
            for (int i = 0; i < episodes; i++)
            {
                var traces = new List<AceTrace>();
                Episode episode = PlayOne(EpisodeSeed + i, desk, angle, range, traces);
                if (episode.Strokes <= MaxStrokes && (shortest == null || traces.Count < shortest.Count)) shortest = traces;
            }

            return shortest ?? new List<AceTrace>();
        }

        private static double Median(double[] values)
        {
            Array.Sort(values);
            return values.Length > 0 ? values[values.Length / 2] : double.NaN;
        }

        private Episode PlayOne(int seed, BotDesk desk, double teeAngle, double teeRange, List<AceTrace> traces = null)
        {
            var random = new BotRandom(seed);
            var noise = new BounceNoise(_noise.Bounce).With(random);
            var episode = new Episode();
            double x = _hole.TeeX;
            double y = _hole.TeeY;
            for (int stroke = 1; stroke <= MaxStrokes; stroke++)
            {
                double angle = teeAngle;
                double range = teeRange;
                if (stroke > 1) FindShot(x, y, desk, random, Effort.Quick, out angle, out range);
                Roll(desk, x, y, angle + random.Gauss() * _noise.Aim, range * (1.0 + random.Gauss() * _noise.Power), noise, _policy != PlanPolicy.NoPounce);
                episode.Strokes = stroke;
                if (Finish(desk, random, noise, traces, ref episode, ref x, ref y)) return episode;
            }

            episode.Strokes = MaxStrokes + 1;
            return episode;
        }

        // 구르는 공을 덮치거나 두고, 다음 자리를 정한다. 들어갔으면 true.
        private bool Finish(BotDesk desk, BotRandom random, BounceNoise noise, List<AceTrace> traces, ref Episode episode, ref double x, ref double y)
        {
            Stroke stroke = desk.Stroke;
            Choice choice = Choice.Nothing;
            if (Chooses)
            {
                choice = ChooseTried(desk, random, noise, out double tried);
                if (tried > LeaveValue(stroke) - LeastGain) choice = Choice.Nothing;
                else Measure(stroke, choice, ref episode);
            }
            else if (_policy != PlanPolicy.NoPounce)
            {
                choice = ChooseReckless(stroke);
            }

            int hit = 0;
            BallTrack track = choice.Tick >= 0 && Pounce(desk, choice, random, noise, out hit) ? desk.After : null;
            BallState rolled = stroke.BallAt(track != null ? hit : stroke.LastTick);
            int ticks = track != null ? hit + track.LastTick : stroke.LastTick;
            episode.MostBounces = Math.Max(episode.MostBounces, rolled.Bounces + (track != null ? track[track.LastTick].Bounces : 0));
            if (traces != null)
            {
                var trace = new AceTrace();
                trace.Copy(stroke, track != null ? hit : stroke.LastTick);
                if (track != null) trace.CopyAfter(track, hit);
                traces.Add(trace);
            }

            if (episode.Strokes > 1) episode.LaterSeconds += ticks * SimClock.Dt;
            BallEnd end = track != null ? track.End : stroke.Outcome;
            if (end == BallEnd.Holed) return true;
            if (end == BallEnd.Water) return false;
            BallState last = track != null ? track[track.LastTick] : stroke.BallAt(stroke.LastTick);
            x = last.X;
            y = last.Y;
            return false;
        }

        // 고른 덮치기를 사람의 오차로 한다. 때를 놓치면 false. 친 공은 desk.After 에 남는다.
        private bool Pounce(BotDesk desk, Choice choice, BotRandom random, BounceNoise noise, out int hit)
        {
            Stroke stroke = desk.Stroke;
            int tick = NearestPounce.Find(stroke, choice.Tick + (int)Math.Round(random.Gauss() * _noise.Time * SimClock.TicksPerSecond), 12);
            hit = tick + _leap;
            if (tick < 0) return false;
            PounceInput input = choice.IsCatch ? PounceInput.Catch : PounceInput.BatAtAngle(choice.Angle + random.Gauss() * _noise.PounceAim);
            Stroke.Resolve(_field, stroke.BallAt(hit), input, desk.After, 0, choice.IsCatch ? null : noise);
            return true;
        }

        private void Roll(BotDesk desk, double x, double y, double angle, double range, IRollDisturbance noise, bool withCat)
        {
            desk.Stroke.Begin(x, y, ShotInput.FromAngle(angle, range, _field.Tuning), noise);
            if (withCat) desk.Stroke.RunTo(desk.Stroke.LastTick);
        }

        // 톡 고르기: 온 방향과 세기를 훑고, 나은 것들을 오차를 넣어 다시 보고, 가장 나은 것을 다듬는다
        private double FindShot(double x, double y, BotDesk desk, BotRandom random, Effort effort, out double angle, out double range)
        {
            const int NearCup = 3;
            int count = (effort.Angles + NearCup) * effort.Ranges;
            var values = new double[count];
            var angles = new double[count];
            var ranges = new double[count];
            var order = new int[count];
            double toCup = Math.Atan2(_hole.CupY - y, _hole.CupX - x);
            for (int i = 0; i < count; i++)
            {
                int a = i / effort.Ranges;
                angles[i] = a < effort.Angles ? a * 2.0 * Math.PI / effort.Angles : toCup + (a - effort.Angles - 1) * 0.02;
                ranges[i] = AimGrid.RangeFromPull((i % effort.Ranges + 1) / (double)effort.Ranges, _field.Tuning);
                order[i] = i;
                Roll(desk, x, y, angles[i], ranges[i], null, Chooses);
                values[i] = Evaluate(desk.Stroke);
            }

            Array.Sort((double[])values.Clone(), order);
            double best = double.MaxValue;
            angle = 0.0;
            range = 1.0;
            for (int i = 0; i < effort.Finalists; i++)
            {
                double value = Rehearse(x, y, angles[order[i]], ranges[order[i]], desk, random, effort.Rehearsals);
                if (value >= best) continue;
                best = value;
                angle = angles[order[i]];
                range = ranges[order[i]];
            }

            for (int pass = 0; pass < 2; pass++)
            {
                double da = pass == 0 ? 0.03 : 0.012;
                double dr = pass == 0 ? 0.12 : 0.06;
                double centerAngle = angle;
                double centerRange = range;
                for (int side = 0; side < 4; side++)
                {
                    double a = centerAngle + (side == 0 ? da : side == 1 ? -da : 0.0);
                    double r = centerRange * (1.0 + (side == 2 ? dr : side == 3 ? -dr : 0.0));
                    r = Math.Min(_field.Tuning.MaxRange, Math.Max(_field.Tuning.MinRange, r));
                    double value = Rehearse(x, y, a, r, desk, random, effort.Rehearsals);
                    if (value >= best - 0.01) continue;
                    best = value;
                    angle = a;
                    range = r;
                }
            }

            return best;
        }

        private double Rehearse(double x, double y, double angle, double range, BotDesk desk, BotRandom random, int times)
        {
            var noise = new BounceNoise(_noise.Bounce).With(random);
            double sum = 0.0;
            for (int i = 0; i < times; i++)
            {
                Roll(desk, x, y, angle + random.Gauss() * _noise.Aim, range * (1.0 + random.Gauss() * _noise.Power), noise, Chooses);
                sum += Chooses ? EvaluateTried(desk, random, noise) : LeaveValue(desk.Stroke);
            }

            return sum / times;
        }

        private double Evaluate(Stroke stroke)
        {
            double leave = LeaveValue(stroke);
            return Chooses ? Math.Min(leave, Choose(stroke, 8).Value) : leave;
        }

        // 표가 고른 덮치기를 실제 공으로 쳐 보고 셈한다
        private double EvaluateTried(BotDesk desk, BotRandom random, BounceNoise noise)
        {
            double leave = LeaveValue(desk.Stroke);
            Choice choice = Choose(desk.Stroke, 8);
            if (choice.Value > leave - LeastGain) return leave;
            return Math.Min(leave, Try(desk, choice, random, noise, QuickTries));
        }

        // 표로 후보를 고르고, 실제 공으로 쳐 본 값으로 정한다. 표는 칸 한가운데에서 10도마다 잰 것이라, 거기서 가장 좋은 것만 고르면
        // 늘 실제보다 좋게 본다: 벙커와 개울에서 1.72타라던 덮치기가 2.28타였고 열에 여섯은 물에 빠졌다.
        private Choice ChooseTried(BotDesk desk, BotRandom random, BounceNoise noise, out double value)
        {
            Stroke stroke = desk.Stroke;
            var choices = new List<Choice>();
            for (int tick = 0; tick + _leap < stroke.LastTick; tick += 3)
            {
                if (stroke.CanPounceAt(tick)) choices.Add(ChooseAt(stroke, tick));
            }

            choices.Sort((a, b) => a.Value != b.Value ? a.Value.CompareTo(b.Value) : a.Tick.CompareTo(b.Tick));
            Choice best = Choice.Nothing;
            value = double.MaxValue;
            for (int i = 0; i < Math.Min(TriedChoices, choices.Count); i++)
            {
                double tried = Try(desk, choices[i], random, noise, CarefulTries);
                if (tried >= value) continue;
                value = tried;
                best = choices[i];
            }

            return best;
        }

        private double Try(BotDesk desk, Choice choice, BotRandom random, BounceNoise noise, int times)
        {
            double sum = 0.0;
            for (int i = 0; i < times; i++)
            {
                sum += Pounce(desk, choice, random, noise, out _) ? AfterValue(desk) : LeaveValue(desk.Stroke);
            }

            return sum / times;
        }

        // 덮친 공이 멈춘 뒤. 물에 빠졌으면 톡을 친 자리로 돌아간다.
        private double AfterValue(BotDesk desk)
        {
            if (desk.After.End == BallEnd.Holed) return 1.0;
            ref readonly BallState rest = ref desk.After[desk.After.LastTick];
            if (desk.After.End == BallEnd.Water) rest = ref desk.Stroke.BallAt(0);
            return 1.0 + _value.At(rest.X, rest.Y);
        }

        // 그냥 두면
        private double LeaveValue(Stroke stroke)
        {
            if (stroke.Outcome == BallEnd.Holed) return 1.0;
            ref readonly BallState rest = ref stroke.BallAt(stroke.Outcome == BallEnd.Water ? 0 : stroke.LastTick);
            return 1.0 + _value.At(rest.X, rest.Y);
        }

        private Choice Choose(Stroke stroke, int stride)
        {
            Choice best = Choice.Nothing;
            for (int tick = 0; tick + _leap < stroke.LastTick; tick += stride)
            {
                if (!stroke.CanPounceAt(tick)) continue;
                Choice choice = ChooseAt(stroke, tick);
                if (choice.Value < best.Value) best = choice;
            }

            return best;
        }

        private Choice ChooseAt(Stroke stroke, int tick)
        {
            ref readonly BallState ball = ref stroke.BallAt(tick + _leap);
            var best = new Choice(tick, true, 0.0, 1.0 + _value.At(ball.X, ball.Y));
            if (_policy != PlanPolicy.Full) return best;

            double speed = _field.BatSpeed(BotMath.Speed(ball));
            double hx = _hole.CupX - ball.X;
            double hy = _hole.CupY - ball.Y;
            double distance = Math.Sqrt(hx * hx + hy * hy);
            if (distance < LongestStraight && BotMath.ArrivesAtCup(_field, speed, distance) && BotMath.HasClearRoll(_field, ball.X, ball.Y, _hole.CupX, _hole.CupY))
            {
                double value = 1.0 + (1.0 - BotMath.CupChance(_field, distance, _noise.PounceAim, 0.05)) * MissCost;
                if (value < best.Value) best = new Choice(tick, false, Math.Atan2(hy, hx), value);
            }

            int cell = _value.CellNear(ball.X, ball.Y);
            if (cell < 0) return best;
            ref readonly BallState start = ref stroke.BallAt(0);
            double fromStart = _value.At(start.X, start.Y);
            for (int d = 0; d < BatTable.Directions; d++)
            {
                double left = 0.5 * _table.Look(cell, d, speed, fromStart) + 0.25 * _table.Look(cell, d - 1, speed, fromStart) + 0.25 * _table.Look(cell, d + 1, speed, fromStart);
                double value = 1.0 + left + TableCost;
                if (value < best.Value) best = new Choice(tick, false, d * 2.0 * Math.PI / BatTable.Directions, value);
            }

            return best;
        }

        private Choice ChooseReckless(Stroke stroke)
        {
            for (int tick = 0; tick + _leap < stroke.LastTick; tick++)
            {
                if (!stroke.CanPounceAt(tick)) continue;
                ref readonly BallState ball = ref stroke.BallAt(tick + _leap);
                return new Choice(tick, _policy == PlanPolicy.RecklessCatch, Math.Atan2(_hole.CupY - ball.Y, _hole.CupX - ball.X), 0.0);
            }

            return Choice.Nothing;
        }

        // 고른 순간의 앞뒤 1 s 에서 값이 거의 같은 순간을 센다
        private void Measure(Stroke stroke, Choice choice, ref Episode episode)
        {
            const int Around = SimClock.TicksPerSecond;
            const int Stride = 2;
            int count = 0;
            int last = Math.Min(stroke.LastTick - _leap - 1, choice.Tick + Around);
            for (int tick = Math.Max(0, choice.Tick - Around); tick <= last; tick += Stride)
            {
                if (stroke.CanPounceAt(tick) && ChooseAt(stroke, tick).Value < choice.Value + SameValue) count += Stride;
            }

            episode.Window += count * SimClock.Dt;
            episode.Windows++;
        }

        private readonly struct Choice
        {
            public Choice(int tick, bool isCatch, double angle, double value)
            {
                Tick = tick;
                IsCatch = isCatch;
                Angle = angle;
                Value = value;
            }

            public static Choice Nothing => new Choice(-1, false, 0.0, double.MaxValue);
            public int Tick { get; }
            public bool IsCatch { get; }
            public double Angle { get; }
            public double Value { get; }
        }

        private struct Episode
        {
            public int Strokes { get; set; }
            public double Window { get; set; }
            public int Windows { get; set; }

            /// <summary>한 타에 튕긴 수 가운데 가장 많은 것.</summary>
            public int MostBounces { get; set; }

            /// <summary>두 번째 톡부터 공이 구른 시간의 합.</summary>
            public double LaterSeconds { get; set; }
        }

        // 톡 하나를 고르는 데 들이는 품
        private readonly struct Effort
        {
            private Effort(int angles, int ranges, int finalists, int rehearsals)
            {
                Angles = angles;
                Ranges = ranges;
                Finalists = finalists;
                Rehearsals = rehearsals;
            }

            public static Effort Quick => new Effort(72, 8, 14, 8);
            public static Effort Tee => new Effort(180, 12, 40, 24);
            public int Angles { get; }
            public int Ranges { get; }
            public int Finalists { get; }
            public int Rehearsals { get; }
        }
    }
}
