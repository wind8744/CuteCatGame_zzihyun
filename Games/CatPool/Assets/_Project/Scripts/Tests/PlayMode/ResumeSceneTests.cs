#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.Core;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>진짜 씬에서 껐다 켜기와 판 갈아타기 (M1 S5a). 끄는 것은 서비스를 버리고 같은 폴더로 다시 켜는 것이다: 따로 저장할 틈을 주지 않는다.</summary>
    public sealed class ResumeSceneTests : MatchTestBase
    {
        /// <summary>때마다 처음 만난 자리에서 끄고 켜며 끝까지 친 판이, 끄지 않고 친 판과 샷과 자리마다 같다.</summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Killed_InEveryStage_GoesOnAsTheSameMatch([Values(9, 3, 6)] int hour)
        {
            const ulong Seed = 5;
            var whole = new List<ulong>();
            yield return OpenMatch(hour, Seed);
            yield return PlayOn(whole, () => false);

            FreshStart(SystemLanguage.English);
            yield return OpenMatch(hour, Seed);
            var states = new List<ulong>();
            var killed = new HashSet<PlayStage>();
            while (true)
            {
                // 연출의 가운데에서 끈다
                yield return PlayOn(states, () => !killed.Contains(Play.Stage) && (Play.StageTime > 0.15 || Play.Stage == PlayStage.RivalThink));
                if (!killed.Add(Play.Stage)) break;
                ulong before = Play.Match.Fingerprint();
                int[] scores = { Play.Match.ScoreOf(0), Play.Match.ScoreOf(1) };
                PlayStage stage = Play.Stage;
                ColdStart(SystemLanguage.English);
                yield return OpenGame();
                Assert.IsNotNull(Play, stage + " 에서 끈 판이 저절로 이어지지 않는다");
                Assert.IsNull(GameObject.Find("ResumeButton"), "판 고르기가 가린다");
                Assert.AreEqual(hour, Table.Hour);

                // 씬이 열리는 몇 프레임 사이에 상대가 벌써 앉았을 수 있다. 그것도 끄지 않은 판의 바로 다음 자리여야 한다.
                int at = whole.IndexOf(before);
                ulong now = Play.Match.Fingerprint();
                Assert.IsTrue(now == before || (at >= 0 && at + 1 < whole.Count && now == whole[at + 1]), stage + " 에서 끈 판이 다른 판이 되었다");
                for (int side = 0; side < PoolMatch.Sides; side++) Assert.AreEqual(scores[side], Play.ScoreOf(side), "보이는 점수");
                AgreeOnTheTable();
                if (stage == PlayStage.Over) break;
            }

            CollectionAssert.AreEqual(whole, states);
            CollectionAssert.IsSupersetOf(killed, new[] { PlayStage.Aim, PlayStage.Roll, PlayStage.Hush, PlayStage.Seat, PlayStage.RivalAim, PlayStage.Over });
            TestContext.WriteLine(hour + "시, 끈 때: " + string.Join(", ", killed));
        }

        /// <summary>쥐구멍 대의 판을 치다 말고 9시를 연 화면이, 처음 까는 앱에서 9시를 연 화면과 픽셀까지 같다 (공, 점수, 눈길, 발자국, 칠판).</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Switching_InTheMiddle_LooksLikeAFirstMatch([Values(PlayStage.Aim, PlayStage.Roll, PlayStage.Seat, PlayStage.RivalAim)] PlayStage stage)
        {
            const ulong Seed = 21;
            yield return OpenMatch(9, Seed);
            yield return WaitForStage(PlayStage.Aim);
            for (int i = 0; i < 90; i++) yield return null;
            byte[] clean = Phone.Picture();
            string cleanSave = Services.Get<MatchBook>().CaptureState();
            ulong cleanMatch = Play.Match.Fingerprint();

            FreshStart(SystemLanguage.English);
            yield return OpenMatch(3, 8);
            yield return PlayOn(new List<ulong>(), () => Play.Match.ShotCount >= 4 && Play.Stage == stage && Play.StageTime > 0.1);
            Assert.AreEqual(stage, Play.Stage, "전제");
            if (stage == PlayStage.Seat) Play.HoldSeat(Enumerable.Range(0, Play.Setup.Table.PocketCount).First(seat => Play.Match.CanSit(seat)));
            yield return TapButton("MenuButton");
            yield return null;
            Assert.IsNull(Play);
            Assert.IsTrue(Hours.Open(9, Seed));
            yield return null;
            yield return WaitForStage(PlayStage.Aim);
            for (int i = 0; i < 90; i++) yield return null;
            Assert.AreEqual(cleanMatch, Play.Match.Fingerprint());
            Assert.AreEqual(cleanSave, Services.Get<MatchBook>().CaptureState(), "저장에 앞의 판이 남았다");
            Assert.AreEqual(0, Services.Get<MatchBook>().Prints.Count);
            byte[] mixed = Phone.Picture();
            string folder = Environment.GetEnvironmentVariable(MatchCaptureTests.DirVariable);
            if (!string.IsNullOrEmpty(folder))
            {
                File.WriteAllBytes(Path.Combine(folder, "Switch_clean.png"), clean);
                File.WriteAllBytes(Path.Combine(folder, "Switch_" + stage + ".png"), mixed);
            }

            Assert.IsTrue(clean.SequenceEqual(mixed), "앞의 판이 화면에 남았다");
        }

        // 빈 파일, 잘린 파일, 엉뚱한 글은 바로 앞의 저장에서 잇는다. 더 새 버전은 처음부터고 그 파일은 남는다. 어느 쪽이든 게임은 열리고 칠 수 있다.
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator BrokenSave_InTheRealScene_StillOpensAndPlays([Values("empty", "cut", "garbage", "newer")] string kind)
        {
            yield return OpenMatch(10, 5);
            yield return PlayOn(new List<ulong>(), () => Play.Match.ShotCount >= 2 && Play.Stage == PlayStage.Roll);
            string whole = File.ReadAllText(SaveFile);
            string broken = kind == "empty" ? string.Empty
                : kind == "cut" ? whole.Substring(0, whole.Length / 2)
                : kind == "garbage" ? "고양이가 키보드를 밟았다"
                : "{\"_formatVersion\":99,\"_savedAtUnix\":1,\"_sections\":[]}";
            File.WriteAllText(SaveFile, broken);
            LogAssert.ignoreFailingMessages = true;
            ColdStart(SystemLanguage.English);
            yield return OpenGame();
            Assert.AreEqual(kind != "newer", Play != null, "백업의 판");
            if (Play == null) Assert.IsTrue(Hours.Open(10, 5));
            yield return PlayOn(new List<ulong>(), () => false);
            Assert.AreEqual(PlayStage.Over, Play.Stage);
            Assert.IsTrue(Directory.GetFiles(Path.GetDirectoryName(SaveFile)).Any(file => File.ReadAllText(file) == broken), "읽지 못한 원본이 사라졌다");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Menu_ThenResume_IsTheSameMatch()
        {
            yield return OpenMatch(11, 4);
            yield return PlayOn(new List<ulong>(), () => Play.Match.ShotCount >= 2 && Play.Stage == PlayStage.Aim);
            ulong left = Play.Match.Fingerprint();
            yield return TapButton("MenuButton");
            yield return null;
            Assert.IsNull(Play);
            yield return TapButton("ResumeButton");
            yield return null;
            Assert.AreEqual(11, Table.Hour);
            Assert.AreEqual(left, Play.Match.Fingerprint());
        }

        [UnityTest]
        public IEnumerator Skip_IsOfferedOnlyAfterThreeLosses_AndIsSaved()
        {
            var night = Services.Get<NightBook>();
            for (int i = 0; i < NightBook.LossesToSkip - 1; i++) night.Finish(9, false, Array.Empty<Footprint>());
            yield return OpenGame();
            Assert.IsNull(GameObject.Find("SkipButton"));
            Assert.IsNull(GameObject.Find("ResumeButton"), "하던 판이 없다");
            night.Finish(9, false, Array.Empty<Footprint>());
            yield return OpenGame();
            yield return TapButton("SkipButton");
            yield return null;
            Assert.IsNull(GameObject.Find("SkipButton"));
            ColdStart(SystemLanguage.English);
            Assert.AreEqual(10, Services.Get<NightBook>().Now);
            Assert.IsTrue(Services.Get<NightBook>().MarkOf(9).IsSkipped);
        }

        [UnityTest]
        public IEnumerator Panel_HoldsTenHoursAndBothButtons_OnEveryScreen(
            [ValueSource(typeof(PhoneScreen), nameof(PhoneScreen.Sizes))] Vector2Int size, [Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language)
        {
            ColdStart(language);
            var night = Services.Get<NightBook>();
            night.Finish(9, true, Array.Empty<Footprint>());
            for (int i = 0; i < NightBook.LossesToSkip; i++) night.Finish(10, false, Array.Empty<Footprint>());
            yield return OpenGame(size.x, size.y);
            Assert.IsTrue(Hours.Open(4, 1));

            // 막 켜진 단추는 한 번 그려진 뒤에야 눌린다
            for (int i = 0; i < 3; i++) yield return null;
            yield return TapButton("MenuButton");
            yield return null;
            Canvas.ForceUpdateCanvases();
            string folder = Environment.GetEnvironmentVariable(MatchCaptureTests.DirVariable);
            if (!string.IsNullOrEmpty(folder)) Phone.SavePng(Path.Combine(folder, "Panel_" + size.x + "x" + size.y + "_" + language + ".png"));

            Button[] buttons = Object.FindObjectsByType<Button>();
            foreach (string name in Enumerable.Range(0, NightHours.Count).Select(i => "Hour" + NightHours.At(i)).Concat(new[] { "ResumeButton", "SkipButton" }))
            {
                Assert.IsTrue(buttons.Any(button => button.name == name), name);
            }

            for (int i = 0; i < buttons.Length; i++)
            {
                Rect rect = RectOf(buttons[i]);
                Rect safe = Phone.SafeArea;
                Assert.IsTrue(rect.xMin >= safe.xMin && rect.xMax <= safe.xMax && rect.yMin >= safe.yMin && rect.yMax <= safe.yMax, buttons[i].name + " 이 안전 영역 밖이다");
                for (int k = 0; k < i; k++) Assert.IsFalse(rect.Overlaps(RectOf(buttons[k])), buttons[i].name + " 과 " + buttons[k].name + " 이 겹친다");
            }

            foreach (string name in new[] { "ResumeButton", "SkipButton" })
            {
                TMP_Text text = GameObject.Find(name).GetComponentInChildren<TMP_Text>();
                text.ForceMeshUpdate();
                Assert.IsFalse(text.isTextOverflowing, text.text);
                Assert.AreEqual(1, text.textInfo.lineCount, text.text);
            }
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Prints_KeptForTheEnding_AreTheOnesThatWereDrawn()
        {
            yield return OpenMatch(6, 12);
            var kept = new List<Footprint>();
            int drawn = 0;
            Table.Happened += moment =>
            {
                if (moment.Kind != PlayMomentKind.Struck || moment.Side != MatchPlay.Me) return;
                drawn += DrawnPrints();
                Assert.AreEqual(drawn, Services.Get<MatchBook>().Prints.Count, "그려진 발자국의 수");
                kept = Services.Get<MatchBook>().Prints.ToList();
            };
            yield return PlayOn(new List<ulong>(), () => false);
            Assert.Greater(kept.Count, 0);
            CollectionAssert.AreEqual(kept, Services.Get<NightBook>().Prints);
            Footprint last = kept[kept.Count - 1];
            TestContext.WriteLine($"6시 한 판의 발자국 {kept.Count}개, 마지막 {last.X} {last.Y} {last.Degrees}");
        }

        private static int DrawnPrints()
        {
            return Object.FindObjectsByType<SpriteRenderer>().Count(print => print.enabled && print.gameObject.activeInHierarchy && print.name.StartsWith("Print" + MatchPlay.Me + "_", StringComparison.Ordinal));
        }

        private Rect RectOf(Button button)
        {
            var corners = new Vector3[4];
            ((RectTransform)button.transform).GetWorldCorners(corners);
            Vector2 low = RectTransformUtility.WorldToScreenPoint(Phone.Camera, corners[0]);
            Vector2 high = RectTransformUtility.WorldToScreenPoint(Phone.Camera, corners[2]);
            return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
        }

        // 저장에서 살린 공과 고양이가 정말 그 자리에 보인다
        private void AgreeOnTheTable()
        {
            Assert.AreEqual(Play.Match.Balls.Count, Enumerable.Range(0, Play.Match.Balls.Count).Count(ball => Play.IsBallShown(ball) == Play.Match.Balls.IsOn(ball)));
            for (int side = 0; side < PoolMatch.Sides; side++) Assert.AreEqual(Play.Match.SeatOf(side), Play.SeatOf(side));
        }

        // 봇이 내 대신 정하며, 멈출 때가 되거나 판이 끝날 때까지 친다. 판이 바뀔 때마다 지문을 적는다
        private IEnumerator PlayOn(List<ulong> states, Func<bool> isEnough)
        {
            PoolBot mind = MindOf(Play);
            while (true)
            {
                ulong now = Play.Match.Fingerprint();
                if (states.Count == 0 || states[states.Count - 1] != now) states.Add(now);
                if (isEnough() || Play.Stage == PlayStage.Over) yield break;
                if (Play.Stage == PlayStage.Seat && Play.StageTime > 0.2)
                {
                    Play.Sit(mind.ChooseSeat(Play.Match));
                    continue;
                }

                if (Play.Stage == PlayStage.Aim && Play.StageTime > 0.2)
                {
                    Shot shot = mind.Tremble(Play.Match, mind.ChooseShot(Play.Match));
                    Play.Aim(shot.DirectionX, shot.DirectionY);
                    Play.Shoot(shot.Speed / Play.Setup.Tuning.MaxSpeed);
                    continue;
                }

                yield return null;
            }
        }
    }
}
#endif
