using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using CatGames.CatMakja.Sim.Ai;

namespace CatGames.CatMakja.Sim.Headless
{
    /// <summary>
    /// 맵과 대회의 헤드리스 보고 (허브 §9, §11.1, §14.4). 코스마다 여섯 짝과 장치가 낀 비율, 맵마다 소품의 이득,
    /// 그리고 대회의 실제 대진을 사람 흉내 두뇌가 치렀을 때의 승률을 잰다. 뒷골목 한 맵의 365 항목은 BalanceReport 가 맡는다.
    /// </summary>
    public sealed class MapReport
    {
        private const float Inf = 1e9f;
        private const float Percent = 100f;
        private const float MaxLift = 12f;
        private const float MinLift = -5f;
        private const int PairingCount = 6;
        private const uint SeedStride = 100003u;
        private const uint MapSeed = 7000001u;
        private const uint TournamentSeed = 9000001u;

        // 결승의 상대는 버릇 실수가 절반이다 (허브 §11.1)
        private const float FinalHabitScale = 0.5f;

        private readonly string[][] _ties =
        {
            new[] { BalanceReport.Kkami, BalanceReport.Nabi, BalanceReport.Mochi },
            new[] { BalanceReport.Mochi, BalanceReport.Kkami, BalanceReport.Nabi },
            new[] { BalanceReport.Nabi, BalanceReport.Mochi, BalanceReport.Kkami },
        };

        private readonly ItemKind[] _items = { ItemKind.Yarn, ItemKind.Box, ItemKind.Spring, ItemKind.Cucumber, ItemKind.Vacuum };
        private readonly List<ReportCheck> _checks = new List<ReportCheck>();
        private readonly StringBuilder _text = new StringBuilder();
        private readonly SimConfig _config;
        private readonly int _turns;
        private readonly uint _seed;

        private MapReport(SimConfig config, int turns, uint seed)
        {
            _config = config;
            _turns = turns;
            _seed = seed;
        }

        public IReadOnlyList<ReportCheck> Checks => _checks;
        public string Text => _text.ToString();

        public int FailedCount
        {
            get
            {
                int failed = 0;
                foreach (ReportCheck c in _checks)
                {
                    if (!c.Pass) failed++;
                }

                return failed;
            }
        }

        public static MapReport Run(SimConfig config, int turns, uint seed)
        {
            var report = new MapReport(config, turns, seed);
            report.Line("# CatMakja map and tournament report");
            report.Line("turns per pairing: " + turns.ToString(CultureInfo.InvariantCulture) + ", seed: " + seed.ToString(CultureInfo.InvariantCulture));
            report.Line(string.Empty);
            report.Courses();
            report.Mutators();
            report.Lifts();
            report.Tournament();
            report.Finish();
            return report;
        }

        // 1. 코스마다: 소품 없이, 그리고 대표 소품을 들고 (주인공은 털실)
        private void Courses()
        {
            int count = _config.Courses.Length * 2;
            var all = new BatchResult[count];
            var wins = new float[count][];
            Parallel.For(0, count, j =>
            {
                SimConfig config = _config.With(_config.Courses[j / 2].Name);
                all[j] = Pairings(config, j % 2 == 1);
                wins[j] = Wins(config, j % 2 == 1 ? ItemKind.Yarn : ItemKind.None, j % 2 == 1);
            });

            Line("## Courses (Normal, six pairings merged; win % of AI Hero team per tie)");
            Line("| course | finish % | median s | p90 s | stops/choke | success % | stall>=8s % | max stall s | watchdog % | hazard turns % | hazard bumps/turn (runner) | falls/turn (runner) | win % (order gap) |");
            Line("|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            for (int j = 0; j < count; j++)
            {
                BatchResult r = all[j];
                string id = _config.Courses[j / 2].Name + (j % 2 == 1 ? " items" : string.Empty);
                string win = string.Empty;
                for (int t = 0; t < _ties.Length; t++)
                {
                    float gap = MathF.Abs(wins[j][t * 2] - wins[j][t * 2 + 1]);
                    float average = (wins[j][t * 2] + wins[j][t * 2 + 1]) * 0.5f;
                    win += (t > 0 ? ", " : string.Empty) + F1(average) + " (" + F1(gap) + ")";
                    Check(id + ", Hero+" + _ties[t][0] + ": win %", average, 40f, 60f);
                    Check(id + ", Hero+" + _ties[t][0] + ": order gap %p", gap, 0f, 8f);
                }

                Line("| " + id + " | " + F1(r.FinishRate * Percent) + " | " + F1(r.MedianFinish) + " | " + F1(r.P90Finish) + " | " + F2(r.StopsPerChoke)
                    + " | " + F1(r.SuccessRate * Percent) + " | " + F1(r.StallRate * Percent) + " | " + F1(r.MaxStall) + " | " + F2(r.WatchdogRate * Percent)
                    + " | " + F1(r.HazardRate * Percent) + " | " + F2(r.HazardBumpsPerTurn) + " (" + F2(r.RunnerHazardBumpsPerTurn) + ")"
                    + " | " + F2(r.FallsPerTurn) + " (" + F2(r.RunnerFallsPerTurn) + ") | " + win + " |");
                Check(id + ": finish %", r.FinishRate * Percent, 95f, 100f);
                Check(id + ": median s", r.MedianFinish, 24f, 32f);
                Check(id + ": p90 s", r.P90Finish, 0f, 40f);
                Check(id + ": stops per choke", r.StopsPerChoke, 0.8f, 1.5f);
                Check(id + ": blocker success %", r.SuccessRate * Percent, 30f, 50f);
                Check(id + ": stall>=8s %", r.StallRate * Percent, 0f, 5f);
                Check(id + ": max stall s", r.MaxStall, 0f, 12f);
                Check(id + ": watchdog %", r.WatchdogRate * Percent, 0f, 1f);
            }

            Line(string.Empty);
        }

        // 2. 변형 규칙마다 (뒷골목과 그 밖의 맵 A 코스): 경기가 성립하는가만 본다
        private void Mutators()
        {
            CourseData[] courses = FirstCourses();
            int count = _config.Mutators.Length * courses.Length;
            var all = new BatchResult[count];
            Parallel.For(0, count, j =>
            {
                all[j] = Pairings(_config.With(courses[j % courses.Length].Name, _config.Mutators[j / courses.Length].Name), true);
            });

            Line("## Mutators (Normal, items, six pairings merged)");
            Line("| mutator | course | finish % | median s | p90 s | stops/choke | success % | max stall s | watchdog % | hazard bumps/turn (runner) |");
            Line("|---|---|---|---|---|---|---|---|---|---|");
            for (int j = 0; j < count; j++)
            {
                BatchResult r = all[j];
                string mutator = _config.Mutators[j / courses.Length].Name;
                string course = courses[j % courses.Length].Name;
                Line("| " + mutator + " | " + course + " | " + F1(r.FinishRate * Percent) + " | " + F1(r.MedianFinish) + " | " + F1(r.P90Finish)
                    + " | " + F2(r.StopsPerChoke) + " | " + F1(r.SuccessRate * Percent) + " | " + F1(r.MaxStall) + " | " + F2(r.WatchdogRate * Percent)
                    + " | " + F2(r.HazardBumpsPerTurn) + " (" + F2(r.RunnerHazardBumpsPerTurn) + ") |");
                Check(mutator + " on " + course + ": finish %", r.FinishRate * Percent, 90f, 100f);
            }

            Line(string.Empty);
        }

        // 3. 맵마다 소품 하나의 이득 (주인공만 든다)
        private void Lifts()
        {
            CourseData[] courses = FirstCourses();
            int sets = _items.Length + 1;
            var wins = new float[courses.Length * sets][];
            Parallel.For(0, wins.Length, j =>
            {
                int set = j % sets;
                wins[j] = Wins(_config.With(courses[j / sets].Name), set == 0 ? ItemKind.None : _items[set - 1], false);
            });

            Line("## Item lift per map (%p, only the Hero brings the item, Normal)");
            Line("| course | item | +Kkami vs Nabi+Mochi | +Mochi vs Kkami+Nabi | +Nabi vs Mochi+Kkami |");
            Line("|---|---|---|---|---|");
            for (int c = 0; c < courses.Length; c++)
            {
                float[] bare = wins[c * sets];
                for (int k = 0; k < _items.Length; k++)
                {
                    float[] with = wins[c * sets + k + 1];
                    string row = "| " + courses[c].Name + " | " + _items[k];
                    for (int t = 0; t < _ties.Length; t++)
                    {
                        float lift = (with[t * 2] + with[t * 2 + 1] - bare[t * 2] - bare[t * 2 + 1]) * 0.5f;
                        row += " | " + F1(lift);
                        Check("lift of " + _items[k] + " on " + courses[c].Name + ", Hero+" + _ties[t][0] + " %p", lift, MinLift, MaxLift);
                    }

                    Line(row + " |");
                }
            }

            Line(string.Empty);
        }

        // 4. 대회의 실제 대진 (허브 §11.1). 플레이어 자리는 사람 흉내 두뇌이고, 그때까지 얻은 소품을 하나씩 들려 본다.
        private void Tournament()
        {
            AiLevel easy = _config.Level(BalanceReport.Easy);
            AiLevel normal = _config.Level(BalanceReport.Normal);
            AiLevel final = HalfHabits(normal);
            Line("## Tournament (human-like player, real rounds)");
            Line("| round | item | win % | player runs: finish % | median s | opponents run: finish % | median s |");
            Line("|---|---|---|---|---|---|---|");
            Round("1 AlleyA easy", "AlleyA", easy, 0, _items.AsSpan(0, 1), false, 0, 85f, 95f, true);
            Round("2 RooftopA normal", "RooftopA", normal, 1, _items.AsSpan(0, 2), true, 1, 70f, 85f, false);
            Round("3 MarketA normal", "MarketA", normal, 2, _items.AsSpan(0, 3), true, 0, 60f, 75f, true);
            Final("4 LivingA best of 3", "LivingA", final, _items.AsSpan(0, 4), 45f, 60f);

            // 본선의 다른 안: 상대의 달리는 쪽을 까미에서 나비로 바꾸면 (판정하지 않고 견주기만 한다)
            Round("2b RooftopA normal, Nabi runs", "RooftopA", normal, 1, _items.AsSpan(0, 2), true, 1, 0f, 0f, false, true);
            Round("2c RooftopA easy, Nabi runs", "RooftopA", easy, 1, _items.AsSpan(0, 2), true, 1, 0f, 0f, false, true);
            Line(string.Empty);
        }

        private void Round(string id, string course, AiLevel level, int tie, ReadOnlySpan<ItemKind> items, bool foesBring, int foeUses, float min, float max, bool humanFirst, bool swapFoes = false)
        {
            ItemKind[] kinds = items.ToArray();
            var wins = new float[kinds.Length];
            var runs = new BatchResult[kinds.Length];
            var blocks = new BatchResult[kinds.Length];
            string[] names = _ties[tie];
            Parallel.For(0, kinds.Length, i =>
            {
                wins[i] = PlayerWins(_config.With(course), level, names[0], names[swapFoes ? 2 : 1], names[swapFoes ? 1 : 2], kinds[i], foesBring, foeUses, humanFirst, TournamentSeed + SeedStride * (uint)tie, out runs[i], out blocks[i]);
            });

            float best = 0f;
            for (int i = 0; i < kinds.Length; i++)
            {
                if (wins[i] > best) best = wins[i];
                RoundRow(id, kinds[i], wins[i], runs[i], blocks[i]);
            }

            if (max > 0f) Check("tournament " + id + ": best item win %", best * Percent, min, max);
        }

        // 3판 2선승: 판마다 상대의 달리는 쪽이 바뀌고, 첫 판은 달리고 둘째·셋째 판은 막는다
        private void Final(string id, string course, AiLevel level, ReadOnlySpan<ItemKind> items, float min, float max)
        {
            ItemKind[] kinds = items.ToArray();
            var games = new float[kinds.Length * 3];
            var runs = new BatchResult[games.Length];
            var blocks = new BatchResult[games.Length];
            Parallel.For(0, games.Length, j =>
            {
                int game = j % 3;
                string runner = game == 1 ? BalanceReport.Mochi : BalanceReport.Nabi;
                string mate = game == 1 ? BalanceReport.Nabi : BalanceReport.Mochi;
                games[j] = PlayerWins(_config.With(course), level, BalanceReport.Kkami, runner, mate, kinds[j / 3], true, 0, game == 0, TournamentSeed + SeedStride * (uint)(10 + game), out runs[j], out blocks[j]);
            });

            float best = 0f;
            for (int i = 0; i < kinds.Length; i++)
            {
                float a = games[i * 3];
                float b = games[i * 3 + 1];
                float c = games[i * 3 + 2];
                float win = a * b + a * (1f - b) * c + (1f - a) * b * c;
                if (win > best) best = win;
                BatchResult run = runs[i * 3];
                run.Merge(runs[i * 3 + 1]);
                run.Merge(runs[i * 3 + 2]);
                BatchResult block = blocks[i * 3];
                block.Merge(blocks[i * 3 + 1]);
                block.Merge(blocks[i * 3 + 2]);
                RoundRow(id + " (" + F1(a * Percent) + " / " + F1(b * Percent) + " / " + F1(c * Percent) + ")", kinds[i], win, run, block);
            }

            Check("tournament " + id + ": best item win %", best * Percent, min, max);
        }

        private void RoundRow(string id, ItemKind item, float win, BatchResult run, BatchResult block)
        {
            Line("| " + id + " | " + item + " | " + F1(win * Percent) + " | " + F1(run.FinishRate * Percent) + " | " + F1(run.MedianFinish)
                + " | " + F1(block.FinishRate * Percent) + " | " + F1(block.MedianFinish) + " |");
        }

        private float PlayerWins(SimConfig config, AiLevel level, string mate, string foeRunner, string foeMate, ItemKind item, bool foesBring, int foeUses, bool humanFirst, uint seed, out BatchResult runs, out BatchResult blocks)
        {
            var batch = new BatchRunner(config);
            var human = new Seat(config.Persona(BalanceReport.Human), null, false, item);
            AiPersona partner = config.Persona(mate);
            var friend = new Seat(partner, level, false, partner.Item);
            Seat a = Foe(config, level, foeRunner, foesBring, foeUses);
            Seat b = Foe(config, level, foeMate, foesBring, foeUses);
            runs = batch.Turns(human, a, b, _turns, _seed + seed);
            blocks = batch.Turns(a, human, friend, _turns, _seed + seed + SeedStride / 2u);
            float win = humanFirst
                ? batch.Matches(human, friend, a, b, true, _turns, _seed + seed)
                : 1f - batch.Matches(a, b, human, friend, false, _turns, _seed + seed);
            return win;
        }

        private static Seat Foe(SimConfig config, AiLevel level, string name, bool bring, int uses)
        {
            AiPersona persona = config.Persona(name);
            return new Seat(persona, level, false, bring ? persona.Item : ItemKind.None, uses);
        }

        private static AiLevel HalfHabits(AiLevel level)
        {
            return new AiLevel
            {
                Name = level.Name,
                ReactAdd = level.ReactAdd,
                AimScale = level.AimScale,
                MistakeScale = level.MistakeScale,
                EagerScale = level.EagerScale,
                ItemScale = level.ItemScale,
                HabitScale = level.HabitScale * FinalHabitScale,
                Dozes = false,
            };
        }

        private BatchResult Pairings(SimConfig config, bool items)
        {
            var batch = new BatchRunner(config);
            var all = new BatchResult();
            for (int i = 0; i < PairingCount; i++)
            {
                string[] tie = _ties[i % _ties.Length];
                bool heroRuns = i < _ties.Length;
                Seat runner = Sit(config, heroRuns ? BalanceReport.Hero : tie[1], items);
                Seat a = Sit(config, heroRuns ? tie[1] : BalanceReport.Hero, items);
                Seat b = Sit(config, heroRuns ? tie[2] : tie[0], items);
                all.Merge(batch.Turns(runner, a, b, _turns, _seed + MapSeed + SeedStride * (uint)i));
            }

            return all;
        }

        // 짝마다 [먼저 달릴 때, 나중에 달릴 때] 의 승률 (%)
        private float[] Wins(SimConfig config, ItemKind heroItem, bool othersBring)
        {
            var batch = new BatchRunner(config);
            AiLevel normal = config.Level(BalanceReport.Normal);
            var wins = new float[_ties.Length * 2];
            for (int t = 0; t < _ties.Length; t++)
            {
                var hero = new Seat(config.Persona(BalanceReport.Hero), normal, false, heroItem);
                Seat mate = Sit(config, _ties[t][0], othersBring);
                Seat foe = Sit(config, _ties[t][1], othersBring);
                Seat foeMate = Sit(config, _ties[t][2], othersBring);
                uint s = _seed + MapSeed + SeedStride * (uint)(30 + t);
                wins[t * 2] = batch.Matches(hero, mate, foe, foeMate, true, _turns, s) * Percent;
                wins[t * 2 + 1] = (1f - batch.Matches(foe, foeMate, hero, mate, false, _turns, s + SeedStride / 2u)) * Percent;
            }

            return wins;
        }

        private static Seat Sit(SimConfig config, string name, bool items)
        {
            AiPersona persona = config.Persona(name);
            ItemKind item = !items ? ItemKind.None : (name == BalanceReport.Hero ? ItemKind.Yarn : persona.Item);
            return new Seat(persona, config.Level(BalanceReport.Normal), false, item);
        }

        // 맵마다 첫 코스 (A)
        private CourseData[] FirstCourses()
        {
            var first = new List<CourseData>();
            foreach (CourseData c in _config.Courses)
            {
                bool known = first.Exists(f => f.Map == c.Map);
                if (!known) first.Add(c);
            }

            return first.ToArray();
        }

        private void Finish()
        {
            Line("## Checks");
            Line("| check | value | target | |");
            Line("|---|---|---|---|");
            foreach (ReportCheck c in _checks)
            {
                string target = c.Min <= -Inf ? "<= " + F1(c.Max) : F1(c.Min) + " .. " + F1(c.Max);
                Line("| " + c.Name + " | " + F2(c.Value) + " | " + target + " | " + (c.Pass ? "ok" : "OUT") + " |");
            }

            Line(string.Empty);
            Line("failed: " + FailedCount.ToString(CultureInfo.InvariantCulture) + " of " + _checks.Count.ToString(CultureInfo.InvariantCulture));
        }

        private void Check(string name, float value, float min, float max)
        {
            _checks.Add(new ReportCheck(name, value, min, max));
        }

        private void Line(string text)
        {
            _text.Append(text).Append('\n');
        }

        private static string F1(float value)
        {
            return value.ToString("0.0", CultureInfo.InvariantCulture);
        }

        private static string F2(float value)
        {
            return value.ToString("0.00", CultureInfo.InvariantCulture);
        }
    }
}
