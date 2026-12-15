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
        private const uint LeagueSeed = 11000001u;

        // 판마다 사람 흉내 두뇌가 가장 나은 소품으로 이기는 비율의 목표 (%, 허브 §11.1 과 M1 S5)
        private readonly float[,] _targets = { { 85f, 95f }, { 70f, 85f }, { 60f, 75f }, { 45f, 60f } };

        // 매운맛 리그는 엔딩을 본 사람이 덤으로 도전하는 판이다 (M1 S5): 결승(45–60)에서 이어져 뒤로 갈수록 내려가고,
        // 가장 매운 판도 나은 소품이면 세 번에 한 번은 이긴다. 순한 맛으로 다시가 없으므로 그 아래로는 내리지 않는다.
        private readonly float[,] _leagueTargets = { { 45f, 58f }, { 42f, 55f }, { 33f, 45f }, { 33f, 45f } };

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
            report.League();
            report.Finish();
            return report;
        }

        /// <summary>대회와 매운맛 리그의 승률만 잰다. 난이도를 맞출 때 쓴다.</summary>
        public static MapReport RunTournament(SimConfig config, int matches, uint seed)
        {
            var report = new MapReport(config, matches, seed);
            report.Line("# CatMakja tournament report");
            report.Line("matches per row: " + matches.ToString(CultureInfo.InvariantCulture) + ", seed: " + seed.ToString(CultureInfo.InvariantCulture));
            report.Line(string.Empty);
            report.Tournament();
            report.League();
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
        // 조건은 게임이 쓰는 것과 같은 데이터(config.Rounds)에서 온다. 목표 범위는 여기에만 있다.
        private void Tournament()
        {
            Line("## Tournament (human-like player, real rounds)");
            Line("| round | item | win % | player runs: finish % | median s | opponents run: finish % | median s |");
            Line("|---|---|---|---|---|---|---|");
            for (int i = 0; i < _config.Rounds.Length; i++)
            {
                CupRoundData round = _config.Rounds[i];
                ItemKind[] kinds = _items.AsSpan(0, i + 1).ToArray();
                uint seed = TournamentSeed + SeedStride * (uint)(i * 10);
                Round(round, kinds, seed, round.Level, "tournament " + (i + 1) + " " + round.Name, _targets[i, 0], _targets[i, 1]);

                // "순한 맛으로 다시" 는 정규보다 쉬워야 뜻이 있다
                Round(round, kinds, seed, round.GentleLevel, "tournament " + (i + 1) + " " + round.Name + " gentle", _targets[i, 0], Percent);
            }

            Line(string.Empty);
        }

        // 5. 매운맛 리그의 실제 대진 (허브 §11.2): 소품은 다 열렸고 판마다 변형 규칙이 걸린다
        private void League()
        {
            Line("## Spicy league (human-like player, real rounds with their mutators)");
            Line("| round | item | win % | player runs: finish % | median s | opponents run: finish % | median s |");
            Line("|---|---|---|---|---|---|---|");
            for (int i = 0; i < _config.League.Length; i++)
            {
                CupRoundData round = _config.League[i];
                string id = "league " + (i + 1) + " " + round.Name + " (" + round.Mutator + ")";
                Round(round, _items, LeagueSeed + SeedStride * (uint)(i * 10), round.Level, id, _leagueTargets[i, 0], _leagueTargets[i, 1]);
            }

            Line(string.Empty);
        }

        private void Round(CupRoundData round, ItemKind[] kinds, uint seed, string enemyLevel, string id, float min, float max)
        {
            int count = round.Games;
            var games = new float[kinds.Length * count];
            var runs = new BatchResult[games.Length];
            var blocks = new BatchResult[games.Length];
            Parallel.For(0, games.Length, j =>
            {
                games[j] = PlayerWins(round, j % count, enemyLevel, kinds[j / count], seed + SeedStride * (uint)(j % count), out runs[j], out blocks[j]);
            });

            float best = 0f;
            for (int i = 0; i < kinds.Length; i++)
            {
                int first = i * count;
                float win = games[first];
                string each = string.Empty;
                if (count > 1)
                {
                    float a = games[first];
                    float b = games[first + 1];
                    float c = games[first + 2];
                    win = a * b + a * (1f - b) * c + (1f - a) * b * c;
                    each = " (" + F1(a * Percent) + " / " + F1(b * Percent) + " / " + F1(c * Percent) + ")";
                    for (int k = 1; k < count; k++)
                    {
                        runs[first].Merge(runs[first + k]);
                        blocks[first].Merge(blocks[first + k]);
                    }
                }

                if (win > best) best = win;
                RoundRow(id + each, kinds[i], win, runs[first], blocks[first]);
            }

            Check(id + ": best item win %", best * Percent, min, max);
        }

        private void RoundRow(string id, ItemKind item, float win, BatchResult run, BatchResult block)
        {
            Line("| " + id + " | " + item + " | " + F1(win * Percent) + " | " + F1(run.FinishRate * Percent) + " | " + F1(run.MedianFinish)
                + " | " + F1(block.FinishRate * Percent) + " | " + F1(block.MedianFinish) + " |");
        }

        // 그 판의 승률. 상대의 달리는 쪽과 순서는 게임(MatchRunner)과 같은 규칙으로 정한다.
        private float PlayerWins(CupRoundData round, int game, string enemyLevel, ItemKind item, uint seed, out BatchResult runs, out BatchResult blocks)
        {
            SimConfig config = _config.With(round.Course, round.Mutator);
            var batch = new BatchRunner(config);
            var human = new Seat(config.Persona(BalanceReport.Human), null, false, item);
            AiPersona partner = config.Persona(round.Partner);
            var friend = new Seat(partner, config.Level(round.Level), false, partner.Item);
            bool swaps = CupRoundData.SwapsEnemiesIn(game);
            Seat a = Foe(config, round, enemyLevel, swaps ? round.EnemyMate : round.EnemyRunner);
            Seat b = Foe(config, round, enemyLevel, swaps ? round.EnemyRunner : round.EnemyMate);
            runs = batch.Turns(human, a, b, _turns, _seed + seed);
            blocks = batch.Turns(a, human, friend, _turns, _seed + seed + SeedStride / 2u);
            return round.RunsFirstIn(game)
                ? batch.Matches(human, friend, a, b, true, _turns, _seed + seed)
                : 1f - batch.Matches(a, b, human, friend, false, _turns, _seed + seed);
        }

        private static Seat Foe(SimConfig config, CupRoundData round, string level, string name)
        {
            AiPersona persona = config.Persona(name);
            return new Seat(persona, config.Level(level), false, round.EnemiesBringItems ? persona.Item : ItemKind.None, round.EnemyItemUses);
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
