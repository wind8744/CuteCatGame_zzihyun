using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.UI;
using CatGames.Core;
using CatGames.Core.Events;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>중계와 다시 보기의 화면 (M1 S6): 자막의 모든 줄, 다시 보기의 틀, 두 기록이 달리는 결과 카드.</summary>
    public sealed partial class LayoutTests
    {
        // 접은 결과 카드의 아래 가장자리와 마지막 줄 사이
        private const float LeastCardMargin = 40f;

        private const string CaptionBody = HudCanvas + "/Commentary/Body";
        private const string ReplayCanvas = "UI_Replay";
        private const int CaptionRows = 2;
        private const float LongestSeconds = 59.99f;

        // 자막이 실제로 얹히는 맵마다 한 줄씩 본다
        private static readonly string[] CaptionCourses = { "AlleyA", "RooftopA", "MarketA", "LivingA" };

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Commentary_EveryLine_FitsTwoRowsInBothLanguages()
        {
            foreach (SystemLanguage language in Languages)
            {
                yield return OpenShow(language);
                TMP_Text text = Find(CaptionBody + "/Text").GetComponent<TMP_Text>();
                TMP_Text[] rims = Array.FindAll(Find(CaptionBody).GetComponentsInChildren<TMP_Text>(), each => each != text);
                Assert.GreaterOrEqual(rims.Length, 4, "글자의 짙은 테두리");
                Assert.AreEqual(0f, Find(CaptionBody).GetComponent<CanvasGroup>().alpha, "말이 없으면 보이지 않는다");
                string longest = "";
                foreach (string line in EveryLine())
                {
                    Services.Get<EventBus>().Publish(new CommentaryShown(line));
                    Assert.AreEqual(line, text.text);
                    foreach (TMP_Text rim in rims) Assert.AreEqual(line, rim.text, "테두리가 다른 말을 한다");
                    text.ForceMeshUpdate();
                    Assert.LessOrEqual(text.textInfo.lineCount, CaptionRows, line);
                    Assert.AreEqual(line.Split('\n').Length, text.textInfo.lineCount, "정한 자리가 아닌 곳에서 줄이 바뀐다: " + line);
                    Assert.IsFalse(text.isTextOverflowing, "넘쳤다: " + line);
                    Vector2 size = text.GetRenderedValues(true);
                    Assert.LessOrEqual(size.x, text.rectTransform.rect.width + EdgeTolerance, line);
                    Assert.LessOrEqual(size.y, text.rectTransform.rect.height + EdgeTolerance, line);
                    if (line.Length > longest.Length) longest = line;
                }

                foreach (string course in CaptionCourses)
                {
                    ChooseCourse(course);
                    while (Director.World.Runner.Y < PictureY || Director.Stage != MatchStage.Run) Step();
                    Services.Get<EventBus>().Publish(new CommentaryShown(longest));
                    yield return Settle();
                    yield return CheckAll("talk_" + course, HudCanvas);
                    AssertCaptionClears(PauseButton);
                    AssertCaptionClears(HudCanvas + "/Clock");
                    AssertCaptionClears(HudCanvas + "/Scores/Ours");
                    AssertCaptionClears(HudCanvas + "/Progress");
                    AssertCaptionClears(ItemButton);
                }
            }
        }

        /// <summary>고양이가 뒤로 들어오면 바탕만 비치고 글자와 그 테두리는 그대로다.</summary>
        [UnityTest]
        public IEnumerator Commentary_CatBehind_FadesOnlyThePlate()
        {
            const float Behind = 0.6f;
            yield return OpenShow(SystemLanguage.Korean);
            Services.Get<EventBus>().Publish(new CommentaryShown("가나다 라마바"));
            yield return Settle();
            var canvas = (RectTransform)Find(HudCanvas).transform;
            Vector2 at = canvas.InverseTransformPoint(Find(CaptionBody).transform.position);
            var view = new Vector2((at.x - canvas.rect.xMin) / canvas.rect.width, (at.y - canvas.rect.yMin) / canvas.rect.height);
            var frame = new MatchFrame { Stage = MatchStage.Run, RunnerView = view, BlockerViewA = MatchFrame.Nowhere, BlockerViewB = MatchFrame.Nowhere };

            // 멈춘 경기의 프레임이 시험의 프레임을 덮지 않게 한다
            Object.FindAnyObjectByType<GameSession>().enabled = false;
            var plate = Find(CaptionBody + "/Plate").GetComponent<CanvasGroup>();
            for (int i = 0; i < 60 && plate.alpha > Behind; i++)
            {
                Services.Get<EventBus>().Publish(frame);
                yield return null;
            }

            Assert.LessOrEqual(plate.alpha, Behind, "고양이가 비친다");
            foreach (TMP_Text text in Find(CaptionBody).GetComponentsInChildren<TMP_Text>())
            {
                Assert.AreEqual(1f, text.alpha);
                Assert.AreEqual(1f, text.GetComponentInParent<CanvasGroup>().alpha, "글자까지 옅어진다");
            }
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator ReplayAndRace_OnEveryDevice_Fit()
        {
            foreach (SystemLanguage language in Languages)
            {
                yield return OpenShow(language);
                ChooseCourse("AlleyA");
                for (int match = 0; Director.Stage != MatchStage.Replay; match++)
                {
                    Assert.Less(match, 8, "전제: 몇 판 안에 다시 볼 장면이 나온다");
                    while (Director.Stage != MatchStage.Replay && Director.Stage != MatchStage.Result) Step();
                    if (Director.Stage == MatchStage.Result) Match.Restart();
                }

                while (Director.StageTime < 1f) Match.Advance(Frame, default);
                yield return Settle();
                yield return CheckAll("replay", ReplayCanvas, HudCanvas);
                Assert.AreEqual(1f, Find(ReplayCanvas + "/Frame").GetComponent<CanvasGroup>().alpha);

                while (Director.Stage != MatchStage.Result) Step();
                yield return Settle();
                yield return CheckRace("race_close", new TeamScore(true, 21.37f, 1f), new TeamScore(true, 21.61f, 1f));
                yield return CheckRace("race_far", new TeamScore(false, LongestSeconds, 0.31f), new TeamScore(true, 24.02f, 1f));
            }
        }

        // 달리는 도중의 모습. 이긴 것은 바로 보이고, 차이는 다 달린 뒤에 나온다.
        private static IEnumerator CheckRace(string screen, TeamScore ours, TeamScore theirs)
        {
            Services.Get<EventBus>().Publish(new MatchEnded(true, false, ours, theirs));
            RecordRace race = Object.FindAnyObjectByType<RecordRace>();
            ResultPanel panel = Object.FindAnyObjectByType<ResultPanel>();
            yield return new WaitForSecondsRealtime(0.9f);
            Assert.IsTrue(race.IsRunning);
            Assert.IsTrue(IsShown(ResultCanvas + "/Content/Card/Win"), "이긴 것을 감추지 않는다");
            Assert.IsFalse(IsShown(ResultCanvas + "/Content/Card/Difference"), "차이는 다 달린 뒤에 나온다");
            Assert.Greater(BottomInCard("Theirs"), BottomInCard("Skin") + LeastCardMargin, "접은 카드의 끝이 기록 줄에 닿는다");
            Time.timeScale = 0f;
            // 판을 먼저 멈춘다. 달리기만 멈추면 다 달린 줄 알고 카드를 편다.
            panel.enabled = false;
            race.enabled = false;
            yield return CheckAll(screen, ResultCanvas, HudCanvas);
            race.enabled = true;
            panel.enabled = true;
            Time.timeScale = 1f;
            Services.Get<EventBus>().Publish(new MatchEnded(true, false, ours, theirs));
            yield return WaitUntil(() => !race.IsRunning, "달리기의 끝");
            Assert.IsTrue(IsShown(ResultCanvas + "/Content/Card/Difference"));
        }

        /// <summary>얼마를 갔든 달리는 고양이가 이름표와 숫자를 가리지 않는다: 달리는 내내, 그리고 0 %·가운데·끝에 선 모습.</summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Race_AnyDistance_CatsStayClearOfNamesAndNumbers()
        {
            var ends = new (string Name, float Ours, float Theirs)[] { ("near", 0.004f, 0.02f), ("half", 0.52f, 0.46f), ("full", 1f, 0.998f) };
            foreach (SystemLanguage language in Languages)
            {
                yield return OpenShow(language);
                while (Director.Stage != MatchStage.Result) Step();
                yield return Settle();
                foreach ((string name, float ours, float theirs) in ends)
                {
                    var us = new TeamScore(ours >= 1f, LongestSeconds, ours);
                    yield return CheckResult("race_" + name, ours > theirs, us, new TeamScore(false, LongestSeconds, theirs));
                    CheckLanesClear(name);

                    Services.Get<EventBus>().Publish(new MatchEnded(ours > theirs, false, us, new TeamScore(false, LongestSeconds, theirs)));
                    RecordRace race = Object.FindAnyObjectByType<RecordRace>();
                    while (race.IsRunning)
                    {
                        CheckLanesClear(name + " 달리는 중");
                        yield return null;
                    }
                }
            }
        }

        private static void CheckLanesClear(string when)
        {
            foreach (string lane in new[] { "Ours", "Theirs" })
            {
                Transform row = Find(ResultCanvas + "/Content/Card/" + lane).transform;
                var runner = (RectTransform)row.Find("Track/Lane/Runner").GetChild(0);
                Rect cat = InRow(row, runner, runner.rect);
                foreach (TMP_Text text in row.GetComponentsInChildren<TMP_Text>())
                {
                    if (!text.enabled || text.text.Length == 0) continue;
                    text.ForceMeshUpdate();
                    Bounds bounds = text.textBounds;
                    Rect letters = InRow(row, text.rectTransform, new Rect(bounds.min, bounds.size));
                    Assert.IsFalse(cat.Overlaps(letters), LocaleCode + " " + when + ": " + lane + " 의 고양이 " + cat + " 가 \"" + text.text + "\" " + letters + " 를 가린다");
                }
            }
        }

        private static Rect InRow(Transform row, RectTransform rect, Rect local)
        {
            Vector2 min = row.InverseTransformPoint(rect.TransformPoint(local.min));
            Vector2 max = row.InverseTransformPoint(rect.TransformPoint(local.max));
            return Rect.MinMaxRect(Mathf.Min(min.x, max.x), Mathf.Min(min.y, max.y), Mathf.Max(min.x, max.x), Mathf.Max(min.y, max.y));
        }

        private static float BottomInCard(string name)
        {
            var rect = (RectTransform)Find(ResultCanvas + "/Content/Card/" + name).transform;
            return rect.localPosition.y + rect.rect.yMin;
        }

        private IEnumerator OpenShow(SystemLanguage language)
        {
            yield return Relaunch(language);
            yield return BootToTitle();
            yield return TouchStart();
            Match.enabled = false;

            // 경기의 중계가 시험의 자막을 바꾸지 않게 한다
            Object.FindAnyObjectByType<MatchCommentary>().enabled = false;
            yield return Settle();
        }

        private static void AssertCaptionClears(string other)
        {
            Canvas.ForceUpdateCanvases();
            Rect caption = PixelRect((RectTransform)Find(CaptionBody).transform, null);
            Assert.IsFalse(caption.Overlaps(PixelRect((RectTransform)Find(other).transform, null)), "자막이 가렸다: " + other);
        }

        // 모든 줄. 이름은 그 언어에서 가장 긴 것이다.
        private static IEnumerable<string> EveryLine()
        {
            CommentarySetAsset set = Resources.FindObjectsOfTypeAll<CommentarySetAsset>()[0];
            string name = "";
            foreach (string cat in new[] { "Hero", "Kkami", "Nabi", "Mochi" })
            {
                string own = LocalizationSettings.StringDatabase.GetLocalizedString(GameText.TableName, "cat." + cat);
                if (own.Length > name.Length) name = own;
            }

            foreach (CommentaryTone tone in Enum.GetValues(typeof(CommentaryTone)))
            {
                foreach (CommentaryKind kind in Enum.GetValues(typeof(CommentaryKind)))
                {
                    for (int i = 0; i < set.GetRule(kind).LineCount; i++)
                    {
                        string line = LocalizationSettings.StringDatabase.GetLocalizedString(GameText.TableName, CommentarySetAsset.KeyOf(kind, i, tone));
                        yield return CommentaryTexts.BreakRows(string.Format(line, name, LongestSeconds.ToString("0.00")));
                    }
                }
            }
        }
    }
}
