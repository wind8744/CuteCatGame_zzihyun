using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEngine.TestTools.Constraints;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Editor;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>중계 자막 (허브 §12.1): 글의 수와 꼴, 주머니, 차례, 그리고 진짜 경기 100판에서 얼마나 자주 말하는지.</summary>
    public sealed class CommentaryTests
    {
        private const int Matches = 100;
        private const float Frame = StagedMatch.Frame;
        private const int FewestLines = 3;
        private const float LongestSilence = 12f;

        private CommentarySetAsset _set;
        private SimConfig _config;
        private FeelSettingsAsset _feel;

        [SetUp]
        public void SetUp()
        {
            _set = AssetDatabase.LoadAssetAtPath<CommentarySetAsset>(MakjaPaths.CommentarySet);
            _feel = AssetDatabase.LoadAssetAtPath<FeelSettingsAsset>(MakjaPaths.FeelSettings);
            _config = MakjaDataBuilder.ReadStartValues();
        }

        [TestCase(CommentaryTone.Solemn)]
        [TestCase(CommentaryTone.Excited)]
        public void Lines_EveryKind_FillTheirCountInBothLanguages_AndNoneRepeats(CommentaryTone tone)
        {
            foreach (string code in MakjaStrings.LocaleCodes())
            {
                StringTable table = Table(code);
                var seen = new HashSet<string>();
                foreach (CommentaryKind kind in Enum.GetValues(typeof(CommentaryKind)))
                {
                    CommentaryRule rule = _set.GetRule(kind);
                    Assert.AreEqual(kind, rule.Kind, "규칙의 순서");
                    Assert.GreaterOrEqual(rule.LineCount, FewestLines, kind + " 의 글이 모자란다");
                    for (int i = 0; i < rule.LineCount; i++)
                    {
                        string text = table.GetEntry(CommentarySetAsset.KeyOf(kind, i, tone))?.Value;
                        Assert.IsFalse(string.IsNullOrWhiteSpace(text), code + " 에 없다: " + kind + " " + i);
                        Assert.IsTrue(seen.Add(text), "같은 글이 두 번 있다: " + text);
                        Assert.DoesNotThrow(() => string.Format(text, "치즈", "1.23"), text);
                    }

                    Assert.IsNull(table.GetEntry(CommentarySetAsset.KeyOf(kind, rule.LineCount, tone)), kind + ": 규칙이 모르는 글이 표에 있다");
                }
            }
        }

        [Test]
        public void Lines_OfTheTwoTones_AreDifferentTexts()
        {
            foreach (string code in MakjaStrings.LocaleCodes())
            {
                foreach (CommentaryKind kind in Enum.GetValues(typeof(CommentaryKind)))
                {
                    for (int i = 0; i < _set.GetRule(kind).LineCount; i++)
                    {
                        StringTable table = Table(code);
                        Assert.AreNotEqual(
                            table.GetEntry(CommentarySetAsset.KeyOf(kind, i, CommentaryTone.Solemn)).Value,
                            table.GetEntry(CommentarySetAsset.KeyOf(kind, i, CommentaryTone.Excited)).Value, code + " " + kind + " " + i);
                    }
                }
            }
        }

        [TestCase(CommentaryTone.Solemn)]
        [TestCase(CommentaryTone.Excited)]
        public void Lines_NamesAndNumbers_AreTheSameInBothLanguages_AndKoreanNeverPutsAParticleOnAName(CommentaryTone tone)
        {
            foreach (CommentaryKind kind in Enum.GetValues(typeof(CommentaryKind)))
            {
                for (int i = 0; i < _set.GetRule(kind).LineCount; i++)
                {
                    string key = CommentarySetAsset.KeyOf(kind, i, tone);
                    string korean = Table(MakjaStrings.KoreanCode).GetEntry(key).Value;
                    string english = Table(MakjaStrings.EnglishCode).GetEntry(key).Value;
                    Assert.AreEqual(korean.Contains("{0}"), english.Contains("{0}"), key + " 의 이름");
                    Assert.AreEqual(korean.Contains("{1}"), english.Contains("{1}"), key + " 의 초");
                    for (int at = korean.IndexOf("{0}", StringComparison.Ordinal); at >= 0; at = korean.IndexOf("{0}", at + 1, StringComparison.Ordinal))
                    {
                        StringAssert.StartsWith("{0} 선수", korean.Substring(at), "이름 뒤의 조사는 받침에 따라 어긋난다");
                    }

                    if (korean.Contains("{1}"))
                    {
                        bool knowsTime = kind == CommentaryKind.Finish || kind == CommentaryKind.CloseCall
                            || kind == CommentaryKind.Overtake || kind == CommentaryKind.Overtaken;
                        Assert.IsTrue(knowsTime, key + ": 이 사건은 초를 모른다");
                    }
                }
            }
        }

        // "전원이 문 / 앞에 서서" 처럼 말 덩어리의 가운데에서 끊기지 않는다: 두 줄이면 문장 사이이거나 글쓴이가 적은 자리다
        [TestCase(CommentaryTone.Solemn)]
        [TestCase(CommentaryTone.Excited)]
        public void Lines_InTwoRows_BreakBetweenSentencesOrWhereWritten(CommentaryTone tone)
        {
            foreach (string code in MakjaStrings.LocaleCodes())
            {
                foreach (string cat in new[] { BalanceReport.Hero, BalanceReport.Kkami, BalanceReport.Nabi, BalanceReport.Mochi })
                {
                    string name = Table(code).GetEntry(MakjaStrings.CatPrefix + cat).Value;
                    foreach (CommentaryKind kind in Enum.GetValues(typeof(CommentaryKind)))
                    {
                        for (int i = 0; i < _set.GetRule(kind).LineCount; i++)
                        {
                            string written = string.Format(Table(code).GetEntry(CommentarySetAsset.KeyOf(kind, i, tone)).Value, name, "37.50");
                            string[] rows = CommentaryTexts.BreakRows(written).Split('\n');
                            string where = code + " " + kind + " " + (i + 1) + ": " + string.Join(" / ", rows);
                            Assert.LessOrEqual(rows.Length, 2, where);
                            if (rows.Length == 1 || written.Contains("\n")) continue;
                            char last = rows[0][rows[0].Length - 1];
                            Assert.IsTrue(last == '.' || last == '!' || last == '?', where + " — 줄 바꿀 자리를 글에 적는다");
                        }
                    }
                }
            }
        }

        [Test]
        public void Bags_DrawEveryLineBeforeRepeating_AndNeverTheSameTwiceInARow()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var bags = new CommentaryBags(seed);
                int last = -1;
                for (int round = 0; round < 10; round++)
                {
                    var drawn = new HashSet<int>();
                    for (int i = 0; i < 5; i++)
                    {
                        int line = bags.Draw(CommentaryKind.Block, 5);
                        Assert.AreNotEqual(last, line, "바로 앞의 줄이 다시 나왔다");
                        Assert.IsTrue(drawn.Add(line), "주머니를 다 쓰기 전에 되풀이했다");
                        last = line;
                    }
                }
            }
        }

        [Test]
        public void Desk_BiggerLinePushesSmallerOut_ButOnlyAfterItWasReadable()
        {
            var shown = new List<CommentaryKind>();
            CommentaryDesk desk = NewDesk(shown, 2.5f);
            desk.Offer(CommentaryKind.Block, 0);
            desk.Offer(CommentaryKind.Fall, 0);
            CollectionAssert.AreEqual(new[] { CommentaryKind.Block }, shown, "막 뜬 줄은 밀려나지 않는다");

            // 기다려 주는 시간보다 조금 앞서 온 큰 사건이다
            Pass(desk, _set.MinShowSeconds - Frame * 2f);
            desk.Offer(CommentaryKind.Fall, 0);
            Assert.AreEqual(1, shown.Count);
            Pass(desk, Frame * 4f);
            CollectionAssert.AreEqual(new[] { CommentaryKind.Block, CommentaryKind.Fall }, shown, "기다리던 큰 사건이 밀어낸다");

            desk.Offer(CommentaryKind.Hazard, 0);
            Pass(desk, 2f);
            Assert.AreEqual(2, shown.Count, "작은 사건은 큰 줄을 밀어내지도 기다리지도 않는다");
        }

        [Test]
        public void Desk_EndOfTheTurn_IsToldAtOnce()
        {
            var shown = new List<CommentaryKind>();
            CommentaryDesk desk = NewDesk(shown, 2f);
            desk.Offer(CommentaryKind.OwnCucumber, 0);
            Pass(desk, 2f + Frame);
            desk.Offer(CommentaryKind.Finish, 0);
            CollectionAssert.AreEqual(new[] { CommentaryKind.OwnCucumber, CommentaryKind.Finish }, shown, "줄 사이의 틈을 기다리지 않는다");

            desk.Offer(CommentaryKind.Held, 0);
            Pass(desk, 1f);
            Assert.AreEqual(2, shown.Count, "끝은 하나만 말한다");
        }

        [Test]
        public void Commentator_EveryEvent_IsToldAsItsKind()
        {
            foreach ((CommentaryKind kind, SimEvent e) in Events())
            {
                var match = new StagedMatch(_config, _feel, 0);
                match.Begin();
                while (match.Director.Stage != MatchStage.Run)
                {
                    match.Director.Skip();
                    match.Step(Frame);
                }

                var shown = new List<CommentaryKind>();
                new Commentator(match.Director, _set, NewDesk(shown, 2f), _feel.RushSeconds).OnSimEvent(e);
                CollectionAssert.AreEqual(new[] { kind }, shown, e.Type + " " + e.Flags);
            }
        }

        [Test]
        public void Desk_AfterALine_RestsBeforeTheNext_AndTheSameKindRestsLonger()
        {
            var shown = new List<CommentaryKind>();
            CommentaryDesk desk = NewDesk(shown, 2f);
            int cleared = 0;
            desk.Cleared += () => cleared++;
            desk.Offer(CommentaryKind.Whiff, 0);
            Pass(desk, 2f + Frame);
            Assert.AreEqual(1, cleared);
            Assert.IsFalse(desk.IsShown);
            desk.Offer(CommentaryKind.Quiet, 0);
            Assert.AreEqual(1, shown.Count, "줄 사이를 띈다");

            Pass(desk, _set.GapSeconds);
            desk.Offer(CommentaryKind.Whiff, 0);
            Assert.AreEqual(1, shown.Count, "같은 사건은 쉰다");
            desk.Offer(CommentaryKind.Quiet, 0);
            Assert.AreEqual(2, shown.Count);

            desk.Clear();
            Assert.AreEqual(2, cleared);
            Assert.IsFalse(desk.IsShown);
        }

        [Test]
        public void Desk_CatBehindTheStrip_HoldsNewLines_AndLetsTheShownOneGoOnceRead()
        {
            var shown = new List<CommentaryKind>();
            CommentaryDesk desk = NewDesk(shown, 2.5f);
            desk.IsCrowded = true;
            desk.Offer(CommentaryKind.Hazard, 0);
            Assert.AreEqual(0, shown.Count, "고양이가 자막의 자리에 있으면 새 줄을 띄우지 않는다");

            desk.IsCrowded = false;
            desk.Offer(CommentaryKind.Block, 0);
            CollectionAssert.AreEqual(new[] { CommentaryKind.Block }, shown, "비키면 다시 말한다");

            Pass(desk, _set.MinShowSeconds - Frame * 2f);
            desk.IsCrowded = true;
            desk.Tick(Frame);
            Assert.IsTrue(desk.IsShown, "읽을 만큼은 보인다");
            Pass(desk, Frame * 4f);
            Assert.IsFalse(desk.IsShown, "그 뒤에는 고양이를 가리지 않게 내린다");
        }

        [Test]
        public void Desk_CatBehindTheStrip_TheEndOfTheTurnIsStillTold()
        {
            var shown = new List<CommentaryKind>();
            CommentaryDesk desk = NewDesk(shown, 2.5f);
            desk.IsCrowded = true;
            desk.Offer(CommentaryKind.Finish, 0);
            CollectionAssert.AreEqual(new[] { CommentaryKind.Finish }, shown, "턴의 끝은 미루지 않는다");
            Pass(desk, _set.MinShowSeconds + Frame * 4f);
            Assert.IsTrue(desk.IsShown, "일찍 내리지도 않는다");
        }

        [Test]
        public void Desk_Recall_ComesRightAfterTheShownLine_AndIsDroppedWhenACardCovers()
        {
            var shown = new List<CommentaryKind>();
            CommentaryDesk desk = NewDesk(shown, 2f);
            desk.Offer(CommentaryKind.Finish, 0);
            desk.Recall(new CommentaryLine(CommentaryKind.Fall, 0, 1, 0));
            Assert.AreEqual(1, shown.Count, "떠 있는 줄을 밀어내지 않는다");
            Pass(desk, 2f + Frame);
            CollectionAssert.AreEqual(new[] { CommentaryKind.Finish, CommentaryKind.Fall }, shown, "내려가는 대로 틈 없이 다시 말한다");

            desk.Recall(new CommentaryLine(CommentaryKind.Block, 0, 1, 0));
            desk.Clear();
            Pass(desk, 3f);
            Assert.AreEqual(2, shown.Count, "카드가 덮으면 버린다");

            desk.Recall(new CommentaryLine(CommentaryKind.Block, 0, 1, 0));
            Assert.AreEqual(3, shown.Count, "떠 있는 줄이 없으면 쉬는 시간과 상관없이 바로다");
        }

        [Test]
        public void Desk_OfferingAndTicking_DoesNotAllocate()
        {
            var bags = new CommentaryBags(1);
            foreach (CommentaryKind kind in Enum.GetValues(typeof(CommentaryKind))) bags.Draw(kind, _set.GetRule(kind).LineCount);
            var desk = new CommentaryDesk(_set, bags, line => 2f);
            var kinds = (CommentaryKind[])Enum.GetValues(typeof(CommentaryKind));
            Assert.That(
                () =>
                {
                    for (int i = 0; i < 2000; i++)
                    {
                        desk.Offer(kinds[i % kinds.Length], 0);
                        desk.Tick(Frame);
                    }
                },
                Is.Not.AllocatingGCMemory());
        }

        [TestCase(CommentaryTone.Solemn)]
        [TestCase(CommentaryTone.Excited)]
        public void HundredMatches_LinesNeverOverlapOrRepeat_AndTheAlleyIsNeitherNoisyNorSilent(CommentaryTone tone)
        {
            var counts = new int[Enum.GetValues(typeof(CommentaryKind)).Length];
            var matchesWith = new int[counts.Length];
            var perMatch = new List<int>();
            var silences = new List<float>();
            var bagSeen = new Dictionary<CommentaryKind, HashSet<int>>();
            var bags = new CommentaryBags(7);
            float runSeconds = 0f;
            int pushed = 0;
            for (int m = 0; m < Matches; m++)
            {
                var match = new StagedMatch(_config, _feel, m);
                MatchDirector director = match.Director;
                int lines = 0;
                bool isShown = false;
                float silence = 0f;
                float worst = 0f;
                float age = 0f;
                var inThis = new HashSet<CommentaryKind>();
                var desk = new CommentaryDesk(_set, bags, line =>
                {
                    if (isShown)
                    {
                        pushed++;
                        Assert.GreaterOrEqual(age, _set.ShowSecondsBefore(_set.GetRule(line.Kind)) - Frame, "읽기 전에 밀려났다");
                    }

                    if (!bagSeen.TryGetValue(line.Kind, out HashSet<int> seen)) bagSeen[line.Kind] = seen = new HashSet<int>();
                    if (seen.Count == _set.GetRule(line.Kind).LineCount) seen.Clear();
                    Assert.IsTrue(seen.Add(line.Variant), "주머니를 다 쓰기 전에 되풀이했다: " + line.Kind);
                    counts[(int)line.Kind]++;
                    inThis.Add(line.Kind);
                    lines++;
                    isShown = true;
                    age = 0f;
                    return _set.SecondsFor(TextOf(line, tone));
                });
                desk.Cleared += () =>
                {
                    Assert.IsTrue(isShown, "없는 줄을 내렸다");
                    isShown = false;
                };
                var commentator = new Commentator(director, _set, desk, _feel.RushSeconds);
                director.StageChanged += commentator.OnStageChanged;
                director.SimEventRaised += commentator.OnSimEvent;
                match.Begin();
                match.Play(() =>
                {
                    commentator.Tick(Frame);
                    age += Frame;
                    Assert.AreEqual(isShown, desk.IsShown);
                    if (director.Stage == MatchStage.Result || director.Stage == MatchStage.Swap) Assert.IsFalse(isShown, "카드 위에 자막이 남았다");
                    if (director.Stage != MatchStage.Run) return;
                    runSeconds += Frame;
                    silence = isShown ? 0f : silence + Frame;
                    worst = Mathf.Max(worst, silence);
                });
                perMatch.Add(lines);
                silences.Add(worst);
                foreach (CommentaryKind kind in inThis) matchesWith[(int)kind]++;
            }

            perMatch.Sort();
            silences.Sort();
            var report = new StringBuilder();
            report.AppendLine("한 판의 줄: 중앙 " + perMatch[Matches / 2] + ", 가장 적은 " + perMatch[0] + ", 가장 많은 " + perMatch[Matches - 1] + ", 경기 시간 평균 " + (runSeconds / Matches).ToString("0.0") + " s");
            report.AppendLine("달리는 동안 가장 긴 침묵: 중앙 " + silences[Matches / 2].ToString("0.0") + " s, 최악 " + silences[Matches - 1].ToString("0.0") + " s. 밀어낸 줄 " + pushed);
            foreach (CommentaryKind kind in Enum.GetValues(typeof(CommentaryKind))) report.AppendLine(kind + "\t" + counts[(int)kind] + "\t" + matchesWith[(int)kind] + "판");
            TestContext.WriteLine(report);

            Assert.That(perMatch[Matches / 2], Is.InRange(8, 15), report.ToString());
            Assert.Less(silences[Matches - 1], LongestSilence, report.ToString());
        }

        private static IEnumerable<(CommentaryKind Kind, SimEvent Event)> Events()
        {
            yield return (CommentaryKind.Block, Event(SimEventType.Hit, 1, World.RunnerIndex));
            yield return (CommentaryKind.Shove, Event(SimEventType.Hit, World.RunnerIndex, 1));
            yield return (CommentaryKind.Charged, Event(SimEventType.Hit, World.RunnerIndex, 1, SimEvent.FlagCharged));
            yield return (CommentaryKind.OwnGoal, Event(SimEventType.Hit, 1, World.RunnerIndex, SimEvent.FlagCharged | SimEvent.FlagOwnGoal));
            yield return (CommentaryKind.Whiff, Event(SimEventType.Whiff, 1, -1));
            yield return (CommentaryKind.Clash, Event(SimEventType.Clash, 1, World.RunnerIndex));
            yield return (CommentaryKind.Bowl, Event(SimEventType.Bowl, 1, 2));
            yield return (CommentaryKind.Grit, Event(SimEventType.ArmorOn, World.RunnerIndex, -1));
            yield return (CommentaryKind.Cucumber, Event(SimEventType.CucumberScare, -1, 1));
            yield return (CommentaryKind.OwnCucumber, Event(SimEventType.CucumberScare, 1, 1, SimEvent.FlagOwnItem));
            yield return (CommentaryKind.BoxCollapse, Event(SimEventType.BoxCollapse, World.RunnerIndex, 0));
            yield return (CommentaryKind.Fall, Event(SimEventType.Fall, 1, -1));
            yield return (CommentaryKind.Vacuum, Event(SimEventType.ItemUsed, 1, -1, 0, (int)ItemKind.Vacuum));
            yield return (CommentaryKind.Spring, Event(SimEventType.SpringLaunch, 1, World.RunnerIndex));
            yield return (CommentaryKind.Yarn, Event(SimEventType.YarnHit, 1, World.RunnerIndex));
            yield return (CommentaryKind.Hazard, Event(SimEventType.HazardBump, -1, 2));
        }

        private static SimEvent Event(SimEventType type, int actor, int target, int flags = 0, float value = 1f)
        {
            return new SimEvent { Type = type, Actor = actor, Target = target, Flags = flags, Value = value };
        }

        private CommentaryDesk NewDesk(List<CommentaryKind> shown, float seconds)
        {
            return new CommentaryDesk(_set, new CommentaryBags(3), line =>
            {
                shown.Add(line.Kind);
                return seconds;
            });
        }

        private static void Pass(CommentaryDesk desk, float seconds)
        {
            for (float t = 0f; t < seconds; t += Frame) desk.Tick(Frame);
        }

        private static string TextOf(CommentaryLine line, CommentaryTone tone)
        {
            return string.Format(Table(MakjaStrings.KoreanCode).GetEntry(CommentarySetAsset.KeyOf(line.Kind, line.Variant, tone)).Value, "치즈", NumberTextOf(line.Hundredths));
        }

        private static string NumberTextOf(int hundredths)
        {
            return (hundredths / 100f).ToString("0.00");
        }

        private static StringTable Table(string code)
        {
            return (StringTable)LocalizationEditorSettings.GetStringTableCollection(GameText.TableName).GetTable(new LocaleIdentifier(code));
        }
    }
}
