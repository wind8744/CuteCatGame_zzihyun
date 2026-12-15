using System.Collections.Generic;
using System.Globalization;
using System.Text;
using CatGames.CatMakja.Sim.Ai;

namespace CatGames.CatMakja.Sim.Headless
{
    /// <summary>
    /// 헤드리스 밸런스 보고 (허브 §14.4, M1 §3 S1). 여섯 짝을 난이도마다 돌리고, 사람 자리·둘이 하나보다 낫다·솜씨 민감도를 잰다.
    /// 지표의 이름과 고양이 이름은 데이터의 키이고 화면에 나오지 않는다.
    /// </summary>
    public sealed class BalanceReport
    {
        public const string Hero = "Hero";
        public const string Human = "Human";
        public const string Mochi = "Mochi";
        public const string Nabi = "Nabi";
        public const string Kkami = "Kkami";
        public const string Easy = "Easy";
        public const string Normal = "Normal";
        public const string Hard = "Hard";

        private const float Inf = 1e9f;
        private const int HumanSeat = 1;
        private const int PartnerSeat = 2;
        private const uint PairSeedStride = 100003u;

        // 대회의 세 판: 내 짝꿍, 상대의 달리는 쪽, 상대의 다른 쪽 (허브 §11.1)
        private readonly string[][] _ties =
        {
            new[] { Kkami, Nabi, Mochi },
            new[] { Mochi, Kkami, Nabi },
            new[] { Nabi, Mochi, Kkami },
        };

        private readonly List<ReportCheck> _checks = new List<ReportCheck>();
        private readonly StringBuilder _text = new StringBuilder();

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

        public static BalanceReport Run(SimConfig config, int turns, uint seed)
        {
            var report = new BalanceReport();
            report.Build(config, turns, seed);
            return report;
        }

        private void Build(SimConfig config, int turns, uint seed)
        {
            var batch = new BatchRunner(config);
            float limit = config.Tuning.TimeLimit;
            Line("# CatMakja balance report");
            Line("turns per pairing: " + turns.ToString(CultureInfo.InvariantCulture) + ", seed: " + seed.ToString(CultureInfo.InvariantCulture));
            Line(string.Empty);

            // 1. 난이도마다 여섯 짝
            var medians = new Dictionary<string, float>();
            foreach (string levelName in new[] { Easy, Normal, Hard })
            {
                AiLevel level = config.Level(levelName);
                var all = new BatchResult();
                Line("## " + levelName + ": six pairings (1 runner vs 2 blockers)");
                Line("| runner | blockers | finish % | median s | p10-p90 s | stops/choke | stops/turn | whiff/turn | clash/turn | success % | engage gap med/p90 s | stall>=8s % | max stall s | watchdog % | runner hits/turn | bowls/turn | own goals/turn | charged hits/turn | boxes/turn |");
                Line("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
                for (int i = 0; i < 6; i++)
                {
                    GetPairing(i, out string runner, out string a, out string b);
                    BatchResult r = batch.Turns(
                        new Seat(config.Persona(runner), level, false),
                        new Seat(config.Persona(a), level, false),
                        new Seat(config.Persona(b), level, false),
                        turns, seed + PairSeedStride * (uint)i);
                    all.Merge(r);
                    Row(runner, a + "+" + b, r);
                    if (levelName == Normal)
                    {
                        string id = runner + " vs " + a + "+" + b;
                        Check(id + ": finish %", r.FinishRate * 100f, 95f, 100f);
                        Check(id + ": median s", r.MedianFinish, 24f, 32f);
                        Check(id + ": p90 s", r.P90Finish, 0f, 40f);
                        Check(id + ": success %", r.SuccessRate * 100f, 30f, 50f);
                    }
                }

                Row("all", "all", all);
                Line(string.Empty);
                medians[levelName] = all.MedianFinish;
                if (levelName == Normal)
                {
                    Check("normal: finish %", all.FinishRate * 100f, 95f, 100f);
                    Check("normal: median s", all.MedianFinish, 24f, 32f);
                    Check("normal: p90 s", all.P90Finish, 0f, 40f);
                    Check("normal: stops per choke", all.StopsPerChoke, 0.8f, 1.5f);
                    Check("normal: stall>=8s %", all.StallRate * 100f, 0f, 5f);
                    Check("normal: max stall s", all.MaxStall, 0f, 12f);
                    Check("normal: watchdog %", all.WatchdogRate * 100f, 0f, 1f);
                    Check("normal: engage gap median s", all.EngageGapMedian, 1.5f, 3f);
                    Check("normal: engage gap p90 s", all.EngageGapP90, 0f, 6f);
                    Check("normal: blocker success %", all.SuccessRate * 100f, 30f, 50f);
                }
                else if (levelName == Hard)
                {
                    Check("hard: finish %", all.FinishRate * 100f, 90f, 100f);
                }
            }

            Check("easy is shorter than normal by s", medians[Normal] - medians[Easy], 2f, 5f);
            Check("hard is longer than normal by s", medians[Hard] - medians[Normal], 3f, 6f);

            // 2. 사람 자리: 사람 흉내 두뇌가 짝꿍과 막는 턴
            AiLevel normal = config.Level(Normal);
            var human = new Seat(config.Persona(Human), null, false);
            var idle = new Seat(config.Persona(Human), null, true);
            Line("## Human seat (human-like brain blocks with partner, Normal)");
            Line("| runner | partner | pair record med s | finish % | human gap med/p90 s | human share % | human stops/turn | partner stops/turn | partner stop turns % | partner gap p90 s | human alone s | partner alone s | idle human + partner s | pair - best single s | skill (pair - idle) s |");
            Line("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            for (int i = 0; i < _ties.Length; i++)
            {
                string partnerName = _ties[i][0];
                string runnerName = _ties[i][1];
                var runner = new Seat(config.Persona(runnerName), normal, false);
                var partner = new Seat(config.Persona(partnerName), normal, false);
                uint s = seed + PairSeedStride * (uint)(10 + i);
                BatchResult pair = batch.Turns(runner, human, partner, turns, s);
                BatchResult humanAlone = batch.Turns(runner, human, null, turns, s);
                BatchResult partnerAlone = batch.Turns(runner, partner, null, turns, s);
                BatchResult withIdle = batch.Turns(runner, idle, partner, turns, s);
                float bestSingle = humanAlone.MedianAll > partnerAlone.MedianAll ? humanAlone.MedianAll : partnerAlone.MedianAll;
                float skill = pair.MedianAll - withIdle.MedianAll;
                Line("| " + runnerName + " | " + partnerName + " | " + F1(pair.MedianAll) + " | " + F1(pair.FinishRate * 100f)
                    + " | " + F2(pair.ActionGapMedian(HumanSeat)) + " / " + F2(pair.ActionGapP90(HumanSeat))
                    + " | " + F1(pair.StopShare(HumanSeat) * 100f) + " | " + F2(pair.StopsPerTurnBy(HumanSeat))
                    + " | " + F2(pair.StopsPerTurnBy(PartnerSeat)) + " | " + F1(pair.TurnsWithStopBy(PartnerSeat) * 100f)
                    + " | " + F2(pair.ActionGapP90(PartnerSeat))
                    + " | " + F1(humanAlone.MedianAll) + " | " + F1(partnerAlone.MedianAll) + " | " + F1(withIdle.MedianAll)
                    + " | " + F1(pair.MedianAll - bestSingle) + " | " + F1(skill) + " |");
                string id = "human seat with " + partnerName + ": ";
                Check(id + "own action gap median s", pair.ActionGapMedian(HumanSeat), 1.5f, 3f);
                Check(id + "own action gap p90 s", pair.ActionGapP90(HumanSeat), 0f, 6f);
                Check(id + "own share of stops %", pair.StopShare(HumanSeat) * 100f, 35f, 75f);
                Check(id + "partner stops per turn", pair.StopsPerTurnBy(PartnerSeat), 1f, Inf);
                Check(id + "pair minus best single s", pair.MedianAll - bestSingle, 0f, Inf);
                Check(id + "skill sensitivity s", skill, 3f, Inf);
            }

            Line(string.Empty);

            // 3. 달리는 턴: 사람 흉내 두뇌와 가만히 있는 두뇌
            Line("## Running turn (Normal opponents)");
            Line("| runner | blockers | finish % | median s | p90 s |");
            Line("|---|---|---|---|---|");
            for (int i = 0; i < _ties.Length; i++)
            {
                var a = new Seat(config.Persona(_ties[i][1]), normal, false);
                var b = new Seat(config.Persona(_ties[i][2]), normal, false);
                uint s = seed + PairSeedStride * (uint)(20 + i);
                BatchResult run = batch.Turns(human, a, b, turns, s);
                BatchResult still = batch.Turns(idle, a, b, turns / 10 + 1, s);
                string blockers = _ties[i][1] + "+" + _ties[i][2];
                Line("| human-like | " + blockers + " | " + F1(run.FinishRate * 100f) + " | " + F1(run.MedianFinish) + " | " + F1(run.P90Finish) + " |");
                Line("| idle | " + blockers + " | " + F1(still.FinishRate * 100f) + " | - | - |");
                Check("human-like runner vs " + blockers + ": finish %", run.FinishRate * 100f, 70f, 95f);
                Check("idle runner vs " + blockers + ": finish %", still.FinishRate * 100f, 0f, 0f);
            }

            Line(string.Empty);

            // 4. 같은 실력 두 팀의 승률과 순서의 유불리
            Line("## Even match win rate (AI Hero + partner vs opponents, Normal)");
            Line("| player team | opponent team | player wins % (runs first) | player wins % (runs second) | average % | order gap %p |");
            Line("|---|---|---|---|---|---|");
            for (int i = 0; i < _ties.Length; i++)
            {
                var hero = new Seat(config.Persona(Hero), normal, false);
                var partner = new Seat(config.Persona(_ties[i][0]), normal, false);
                var oppRunner = new Seat(config.Persona(_ties[i][1]), normal, false);
                var oppMate = new Seat(config.Persona(_ties[i][2]), normal, false);
                uint s = seed + PairSeedStride * (uint)(30 + i);
                float first = batch.Matches(hero, partner, oppRunner, oppMate, true, turns, s) * 100f;
                float second = (1f - batch.Matches(oppRunner, oppMate, hero, partner, false, turns, s + PairSeedStride / 2u)) * 100f;
                float average = (first + second) * 0.5f;
                float gap = first > second ? first - second : second - first;
                string teams = Hero + "+" + _ties[i][0] + " vs " + _ties[i][1] + "+" + _ties[i][2];
                Line("| " + Hero + "+" + _ties[i][0] + " | " + _ties[i][1] + "+" + _ties[i][2] + " | " + F1(first) + " | " + F1(second) + " | " + F1(average) + " | " + F1(gap) + " |");
                Check(teams + ": win %", average, 40f, 60f);
                Check(teams + ": order gap %p", gap, 0f, 8f);
            }

            Line(string.Empty);
            Line("## Checks");
            Line("| check | value | target | |");
            Line("|---|---|---|---|");
            foreach (ReportCheck c in _checks)
            {
                string target = c.Max >= Inf ? ">= " + F1(c.Min) : F1(c.Min) + " .. " + F1(c.Max);
                Line("| " + c.Name + " | " + F2(c.Value) + " | " + target + " | " + (c.Pass ? "ok" : "OUT") + " |");
            }

            Line(string.Empty);
            Line("failed: " + FailedCount.ToString(CultureInfo.InvariantCulture) + " of " + _checks.Count.ToString(CultureInfo.InvariantCulture));
        }

        // 여섯 짝: 주인공이 상대 둘을 뚫는 셋, 상대가 주인공과 짝꿍을 뚫는 셋
        private void GetPairing(int index, out string runner, out string a, out string b)
        {
            string[] tie = _ties[index % _ties.Length];
            if (index < _ties.Length)
            {
                runner = Hero;
                a = tie[1];
                b = tie[2];
            }
            else
            {
                runner = tie[1];
                a = Hero;
                b = tie[0];
            }
        }

        private static string F1(float value)
        {
            return value.ToString("0.0", CultureInfo.InvariantCulture);
        }

        private static string F2(float value)
        {
            return value.ToString("0.00", CultureInfo.InvariantCulture);
        }

        private void Row(string runner, string blockers, BatchResult r)
        {
            Line("| " + runner + " | " + blockers + " | " + F1(r.FinishRate * 100f) + " | " + F1(r.MedianFinish)
                + " | " + F1(r.P10Finish) + "-" + F1(r.P90Finish) + " | " + F2(r.StopsPerChoke) + " | " + F2(r.StopsPerTurn)
                + " | " + F2(r.WhiffsPerTurn) + " | " + F2(r.ClashesPerTurn) + " | " + F1(r.SuccessRate * 100f)
                + " | " + F2(r.EngageGapMedian) + " / " + F2(r.EngageGapP90) + " | " + F1(r.StallRate * 100f)
                + " | " + F1(r.MaxStall) + " | " + F1(r.WatchdogRate * 100f) + " | " + F2(r.RunnerHitsPerTurn)
                + " | " + F2(r.BowlsPerTurn) + " | " + F2(r.OwnGoalsPerTurn) + " | " + F2(r.ChargedHitsPerTurn)
                + " | " + F2(r.BoxCollapsesPerTurn) + " |");
        }

        private void Check(string name, float value, float min, float max)
        {
            _checks.Add(new ReportCheck(name, value, min, max));
        }

        private void Line(string text)
        {
            _text.Append(text).Append('\n');
        }
    }
}
