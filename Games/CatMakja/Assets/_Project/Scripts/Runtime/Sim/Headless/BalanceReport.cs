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
        private const int HumanSeatIndex = 1;
        private const int PartnerSeatIndex = 2;
        private const uint PairSeedStride = 100003u;

        private readonly ItemKind[] _itemKinds = { ItemKind.Yarn, ItemKind.Box, ItemKind.Spring, ItemKind.Cucumber, ItemKind.Vacuum };

        // 대회의 세 판: 내 짝꿍, 상대의 달리는 쪽, 상대의 다른 쪽 (허브 §11.1)
        private readonly string[][] _ties =
        {
            new[] { Kkami, Nabi, Mochi },
            new[] { Mochi, Kkami, Nabi },
            new[] { Nabi, Mochi, Kkami },
        };

        private SimConfig _config;
        private BatchRunner _batch;
        private int _turns;
        private uint _seed;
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
            _config = config;
            _batch = new BatchRunner(config);
            _turns = turns;
            _seed = seed;
            Line("# CatMakja balance report");
            Line("turns per pairing: " + turns.ToString(CultureInfo.InvariantCulture) + ", seed: " + seed.ToString(CultureInfo.InvariantCulture));
            Line(string.Empty);

            // 소품 없는 판
            var bare = new[] { new Loadout(string.Empty, ItemKind.None, false) };
            Pairings(bare);
            HumanSeat(bare);
            RunningTurn(bare);
            EvenMatch(bare);

            // 넷이 다 소품을 든 판: 플레이어 자리만 다섯 가지로 바꾸고 나머지는 대표 소품이다
            var items = new Loadout[_itemKinds.Length];
            for (int i = 0; i < items.Length; i++)
            {
                items[i] = new Loadout("[" + _itemKinds[i] + "] ", _itemKinds[i], true);
            }

            Pairings(items);
            HumanSeat(items);
            RunningTurn(items);
            EvenMatch(items);
            ItemLift();

            Line("## Checks");
            Line("| check | value | target | |");
            Line("|---|---|---|---|");
            foreach (ReportCheck c in _checks)
            {
                string target = c.Max >= Inf ? ">= " + F1(c.Min) : (c.Min <= -Inf ? "<= " + F1(c.Max) : F1(c.Min) + " .. " + F1(c.Max));
                Line("| " + c.Name + " | " + F2(c.Value) + " | " + target + " | " + (c.Pass ? "ok" : "OUT") + " |");
            }

            Line(string.Empty);
            Line("failed: " + FailedCount.ToString(CultureInfo.InvariantCulture) + " of " + _checks.Count.ToString(CultureInfo.InvariantCulture));
        }

        // 1. 난이도마다 여섯 짝
        private void Pairings(Loadout[] loadouts)
        {
            string set = loadouts[0].Player == ItemKind.None ? string.Empty : "items: ";
            var medians = new Dictionary<string, float>();
            foreach (string levelName in new[] { Easy, Normal, Hard })
            {
                AiLevel level = _config.Level(levelName);
                var all = new BatchResult();
                Line("## " + set + levelName + ": six pairings (1 runner vs 2 blockers)");
                Line("| runner | blockers | finish % | median s | p10-p90 s | stops/choke | stops/turn | whiff/turn | clash/turn | success % | engage gap med/p90 s | stall>=8s % | max stall s | watchdog % | runner hits/turn | bowls/turn | own goals/turn | charged hits/turn | boxes/turn | item uses/stops/blocks/returns/own |");
                Line("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
                foreach (Loadout loadout in loadouts)
                {
                    for (int i = 0; i < 6; i++)
                    {
                        GetPairing(i, out string runner, out string a, out string b);
                        BatchResult r = _batch.Turns(Sit(runner, level, loadout), Sit(a, level, loadout), Sit(b, level, loadout), _turns, _seed + PairSeedStride * (uint)i);
                        all.Merge(r);
                        Row(loadout.Label + runner, a + "+" + b, r);
                        if (levelName != Normal) continue;
                        string id = loadout.Label + runner + " vs " + a + "+" + b;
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
                    Check(set + "normal: finish %", all.FinishRate * 100f, 95f, 100f);
                    Check(set + "normal: median s", all.MedianFinish, 24f, 32f);
                    Check(set + "normal: p90 s", all.P90Finish, 0f, 40f);
                    Check(set + "normal: stops per choke", all.StopsPerChoke, 0.8f, 1.5f);
                    Check(set + "normal: stall>=8s %", all.StallRate * 100f, 0f, 5f);
                    Check(set + "normal: max stall s", all.MaxStall, 0f, 12f);
                    Check(set + "normal: watchdog %", all.WatchdogRate * 100f, 0f, 1f);
                    Check(set + "normal: engage gap median s", all.EngageGapMedian, 1.5f, 3f);
                    Check(set + "normal: engage gap p90 s", all.EngageGapP90, 0f, 6f);
                    Check(set + "normal: blocker success %", all.SuccessRate * 100f, 30f, 50f);
                }
                else if (levelName == Hard)
                {
                    Check(set + "hard: finish %", all.FinishRate * 100f, 90f, 100f);
                }
            }

            Check(set + "easy is shorter than normal by s", medians[Normal] - medians[Easy], 2f, 5f);
            Check(set + "hard is longer than normal by s", medians[Hard] - medians[Normal], 3f, 6f);
        }

        // 2. 사람 자리: 사람 흉내 두뇌가 짝꿍과 막는 턴
        private void HumanSeat(Loadout[] loadouts)
        {
            AiLevel normal = _config.Level(Normal);
            Line("## Human seat (human-like brain blocks with partner, Normal)");
            Line("| runner | partner | pair record med s | finish % | human gap med/p90 s | human share % | human stops/turn | partner stops/turn | partner stop turns % | partner gap p90 s | human alone s | partner alone s | idle human + partner s | pair - best single s | skill (pair - idle) s |");
            Line("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            foreach (Loadout loadout in loadouts)
            {
                Seat human = Sit(Human, null, loadout);
                var idle = new Seat(_config.Persona(Human), null, true);
                for (int i = 0; i < _ties.Length; i++)
                {
                    string partnerName = _ties[i][0];
                    string runnerName = _ties[i][1];
                    Seat runner = Sit(runnerName, normal, loadout);
                    Seat partner = Sit(partnerName, normal, loadout);
                    uint s = _seed + PairSeedStride * (uint)(10 + i);
                    BatchResult pair = _batch.Turns(runner, human, partner, _turns, s);
                    BatchResult humanAlone = _batch.Turns(runner, human, null, _turns, s);
                    BatchResult partnerAlone = _batch.Turns(runner, partner, null, _turns, s);
                    BatchResult withIdle = _batch.Turns(runner, idle, partner, _turns, s);
                    float bestSingle = humanAlone.MedianAll > partnerAlone.MedianAll ? humanAlone.MedianAll : partnerAlone.MedianAll;
                    float skill = pair.MedianAll - withIdle.MedianAll;
                    Line("| " + loadout.Label + runnerName + " | " + partnerName + " | " + F1(pair.MedianAll) + " | " + F1(pair.FinishRate * 100f)
                        + " | " + F2(pair.ActionGapMedian(HumanSeatIndex)) + " / " + F2(pair.ActionGapP90(HumanSeatIndex))
                        + " | " + F1(pair.StopShare(HumanSeatIndex) * 100f) + " | " + F2(pair.StopsPerTurnBy(HumanSeatIndex))
                        + " | " + F2(pair.StopsPerTurnBy(PartnerSeatIndex)) + " | " + F1(pair.TurnsWithStopBy(PartnerSeatIndex) * 100f)
                        + " | " + F2(pair.ActionGapP90(PartnerSeatIndex))
                        + " | " + F1(humanAlone.MedianAll) + " | " + F1(partnerAlone.MedianAll) + " | " + F1(withIdle.MedianAll)
                        + " | " + F1(pair.MedianAll - bestSingle) + " | " + F1(skill) + " |");
                    string id = loadout.Label + "human seat with " + partnerName + ": ";
                    Check(id + "own action gap median s", pair.ActionGapMedian(HumanSeatIndex), 1.5f, 3f);
                    Check(id + "own action gap p90 s", pair.ActionGapP90(HumanSeatIndex), 0f, 6f);
                    Check(id + "own share of stops %", pair.StopShare(HumanSeatIndex) * 100f, 35f, 75f);
                    Check(id + "partner stops per turn", pair.StopsPerTurnBy(PartnerSeatIndex), 1f, Inf);
                    Check(id + "pair minus best single s", pair.MedianAll - bestSingle, 0f, Inf);
                    Check(id + "skill sensitivity s", skill, 3f, Inf);
                }
            }

            Line(string.Empty);
        }

        // 3. 달리는 턴: 사람 흉내 두뇌와 가만히 있는 두뇌
        private void RunningTurn(Loadout[] loadouts)
        {
            AiLevel normal = _config.Level(Normal);
            Line("## Running turn (Normal opponents)");
            Line("| runner | blockers | finish % | median s | p90 s |");
            Line("|---|---|---|---|---|");
            foreach (Loadout loadout in loadouts)
            {
                Seat human = Sit(Human, null, loadout);
                var idle = new Seat(_config.Persona(Human), null, true);
                for (int i = 0; i < _ties.Length; i++)
                {
                    Seat a = Sit(_ties[i][1], normal, loadout);
                    Seat b = Sit(_ties[i][2], normal, loadout);
                    uint s = _seed + PairSeedStride * (uint)(20 + i);
                    BatchResult run = _batch.Turns(human, a, b, _turns, s);
                    BatchResult still = _batch.Turns(idle, a, b, _turns / 10 + 1, s);
                    string blockers = _ties[i][1] + "+" + _ties[i][2];
                    Line("| " + loadout.Label + "human-like | " + blockers + " | " + F1(run.FinishRate * 100f) + " | " + F1(run.MedianFinish) + " | " + F1(run.P90Finish) + " |");
                    Line("| " + loadout.Label + "idle | " + blockers + " | " + F1(still.FinishRate * 100f) + " | - | - |");
                    Check(loadout.Label + "human-like runner vs " + blockers + ": finish %", run.FinishRate * 100f, 70f, 95f);
                    Check(loadout.Label + "idle runner vs " + blockers + ": finish %", still.FinishRate * 100f, 0f, 0f);
                }
            }

            Line(string.Empty);
        }

        // 4. 같은 실력 두 팀의 승률과 순서의 유불리
        private void EvenMatch(Loadout[] loadouts)
        {
            Line("## Even match win rate (AI Hero + partner vs opponents, Normal)");
            Line("| player team | opponent team | player wins % (runs first) | player wins % (runs second) | average % | order gap %p |");
            Line("|---|---|---|---|---|---|");
            foreach (Loadout loadout in loadouts)
            {
                for (int i = 0; i < _ties.Length; i++)
                {
                    WinRates(i, loadout, out float first, out float second);
                    float average = (first + second) * 0.5f;
                    float gap = first > second ? first - second : second - first;
                    string mine = loadout.Label + Hero + "+" + _ties[i][0];
                    string theirs = _ties[i][1] + "+" + _ties[i][2];
                    Line("| " + mine + " | " + theirs + " | " + F1(first) + " | " + F1(second) + " | " + F1(average) + " | " + F1(gap) + " |");
                    Check(mine + " vs " + theirs + ": win %", average, 40f, 60f);
                    Check(mine + " vs " + theirs + ": order gap %p", gap, 0f, 8f);
                }
            }

            Line(string.Empty);
        }

        // 5. 소품 하나가 올리는 승률: 주인공 혼자 들었을 때와 아무도 안 들었을 때의 차이
        private void ItemLift()
        {
            Line("## Item lift (only the Hero brings the item, Normal)");
            Line("| item | player team | opponent team | win % without | win % with | lift %p |");
            Line("|---|---|---|---|---|---|");
            foreach (ItemKind kind in _itemKinds)
            {
                for (int i = 0; i < _ties.Length; i++)
                {
                    WinRates(i, new Loadout(string.Empty, ItemKind.None, false), out float first, out float second);
                    float without = (first + second) * 0.5f;
                    WinRates(i, new Loadout(string.Empty, kind, false), out first, out second);
                    float with = (first + second) * 0.5f;
                    string mine = Hero + "+" + _ties[i][0];
                    string theirs = _ties[i][1] + "+" + _ties[i][2];
                    Line("| " + kind + " | " + mine + " | " + theirs + " | " + F1(without) + " | " + F1(with) + " | " + F1(with - without) + " |");
                    Check("lift of " + kind + ", " + mine + " vs " + theirs + " %p", with - without, -Inf, 12f);
                }
            }

            Line(string.Empty);
        }

        private void WinRates(int tie, Loadout loadout, out float first, out float second)
        {
            AiLevel normal = _config.Level(Normal);
            Seat hero = Sit(Hero, normal, loadout);
            Seat partner = Sit(_ties[tie][0], normal, loadout);
            Seat oppRunner = Sit(_ties[tie][1], normal, loadout);
            Seat oppMate = Sit(_ties[tie][2], normal, loadout);
            uint s = _seed + PairSeedStride * (uint)(30 + tie);
            first = _batch.Matches(hero, partner, oppRunner, oppMate, true, _turns, s) * 100f;
            second = (1f - _batch.Matches(oppRunner, oppMate, hero, partner, false, _turns, s + PairSeedStride / 2u)) * 100f;
        }

        private Seat Sit(string name, AiLevel level, Loadout loadout)
        {
            AiPersona persona = _config.Persona(name);
            return new Seat(persona, level, false, loadout.For(persona));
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
                + " | " + F2(r.BoxCollapsesPerTurn) + " | " + F2(r.ItemUsesPerTurn) + " / " + F2(r.ItemStopsPerTurn)
                + " / " + F2(r.ItemBlocksPerTurn) + " / " + F2(r.YarnReturnsPerTurn) + " / " + F2(r.OwnItemHitsPerTurn) + " |");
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
