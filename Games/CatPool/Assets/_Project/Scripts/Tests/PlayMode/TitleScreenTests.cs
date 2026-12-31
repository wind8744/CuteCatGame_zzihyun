#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.UI;
using CatGames.CatPool.View;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using CatGames.Core.Settings;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>타이틀에서 들어가는 것들 (허브 §10.3, §12, §16): 설정과 꾸미기를 손가락으로 바꾸고, 껐다 켜고, 판에서 정말 그런지 본다.</summary>
    public sealed class TitleScreenTests : MatchTestBase
    {
        private static readonly string[] Toggles = { "VibrationRow", "CalmRow", "LeftHandRow", "FineAimRow", "AlwaysFastRow" };

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Settings_ChangedOnTheTitle_AreThereAfterARestart()
        {
            PassTheFirstRun();
            yield return OpenTitle();
            Assert.AreEqual("Start", LabelOf("StartButtonText"));
            yield return Press("SettingsButton");
            Assert.IsNull(GameObject.Find("StartButton"), "설정 뒤에 타이틀이 남았다");
            yield return Press("KoreanButton");
            Assert.AreEqual("흔들림 줄이기", LabelOf("CalmLabel"), "말이 그 자리에서 바뀌지 않는다");
            yield return Press("MusicLessButton");
            yield return Press("EffectsLessButton");
            yield return Press("EffectsLessButton");
            foreach (string toggle in Toggles) yield return Press(toggle);

            ColdStart(SystemLanguage.English);
            var device = Services.Get<DeviceSettings>();
            Assert.AreEqual("ko", device.LanguageCode);
            Assert.AreEqual(0.8f, device.MusicVolume, 0.001f);
            Assert.AreEqual(0.6f, device.SfxVolume, 0.001f);
            Assert.IsFalse(device.IsVibrationOn);
            Assert.IsTrue(device.IsReduceShakeOn && device.IsLeftHanded);
            Assert.IsTrue(Services.Get<PoolSettings>().IsFineAimOn && Services.Get<PoolSettings>().IsAlwaysFast);

            yield return OpenTitle();
            Assert.AreEqual("시작", LabelOf("StartButtonText"));
            yield return Press("SettingsButton");
            CollectionAssert.AreEqual(new[] { false, true, true, true, true }, Toggles.Select(name => GameObject.Find(name).GetComponent<CatGames.UI.SettingToggle>().IsOn));
            Assert.IsTrue(GameObject.Find("KoreanButton").GetComponent<ChoiceButton>().IsChosen);
            Assert.IsNull(GameObject.Find("Unsaved"));

            // 되돌리는 길도 같다
            foreach (string toggle in Toggles) yield return Press(toggle);
            yield return Press("SettingsBackButton");
            Assert.IsNotNull(GameObject.Find("StartButton"));
            ColdStart(SystemLanguage.English);
            Assert.IsTrue(Services.Get<DeviceSettings>().IsVibrationOn);
            Assert.IsFalse(Services.Get<DeviceSettings>().IsLeftHanded || Services.Get<PoolSettings>().IsFineAimOn);
        }

        [UnityTest]
        public IEnumerator Volume_Changed_IsHeardAtOnce_AndSilenceIsSilent()
        {
            yield return OpenTitle();
            yield return Press("SettingsButton");
            int heard = 0;
            var player = Services.Get<SoundPlayer>();
            player.Played += (cue, clip, volume, pitch) => heard++;
            yield return Press("EffectsLessButton");
            Assert.AreEqual(1, heard, "고른 크기를 들려주지 않는다");
            for (int i = 0; i < 4; i++) yield return Press("EffectsLessButton");
            Assert.AreEqual(0f, Services.Get<DeviceSettings>().SfxVolume);
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Settings_ThatCannotBeWritten_SaySo()
        {
            yield return OpenTitle();
            yield return Press("SettingsButton");
            Assert.IsNull(GameObject.Find("Unsaved"));

            // 설정 폴더의 자리에 파일이 있으면 쓸 수 없다
            string folder = Path.GetDirectoryName(Services.Get<DeviceSettings>().FilePath);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.CreateDirectory(Path.GetDirectoryName(folder));
            File.WriteAllText(folder, "길이 막혔다");
            LogAssert.ignoreFailingMessages = true;
            yield return Press("CalmRow");
            Assert.IsNotNull(GameObject.Find("Unsaved"), "저장하지 못한 것을 말하지 않는다");
            Assert.IsTrue(Services.Get<DeviceSettings>().IsReduceShakeOn, "저장하지 못해도 지금은 먹는다");
            File.Delete(folder);
            yield return Press("VibrationRow");
            Assert.IsNull(GameObject.Find("Unsaved"));
        }

        /// <summary>하던 판을 두고 타이틀로 나와 꾸미기를 바꾸고 다시 들어가면, 같은 판이 새 꾸미기로 이어진다. 껐다 켜도 그렇다.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Looks_ChangedInTheMiddleOfAMatch_AreWornWhenItGoesOn()
        {
            EarnEverything();
            yield return OpenMatch(12, 5);
            yield return PlayOn(new List<ulong>(), () => Play.Match.ShotCount >= 2 && Play.Stage == PlayStage.Aim);
            Assert.AreEqual(PlayStage.Aim, Play.Stage, "전제");
            ulong left = Play.Match.Fingerprint();
            int[] scores = { Play.ScoreOf(0), Play.ScoreOf(1) };
            Sprite table = SpriteOf("Table");
            Sprite cat = SpriteOf("Cat0");
            Sprite knob = SpriteOf("BandKnob");
            Sprite chalk = SpriteOf("SillChalk");
            Color mark = Find("BandChalk").color;
            yield return Press("MenuButton");
            yield return Press("BackButton");
            yield return WaitForScene(SceneNames.Title);
            yield return TakePhone();
            Assert.IsNull(GameObject.Find("StartButtonText"));
            Assert.AreEqual("Continue", LabelOf("ResumeText"));
            Assert.AreEqual("12:00 game  " + scores[0] + " : " + scores[1], LabelOf("GoingLine"));

            yield return Press("LooksButton");
            yield return Press("Fur1");
            yield return Press("ChalkColour3");
            yield return Press("Cloth1");
            Assert.AreEqual("Tuxedo", LabelOf("FurLine"));
            Assert.AreEqual("Yellow", LabelOf("ChalkColourLine"));
            Assert.AreEqual("Navy", LabelOf("ClothLine"));
            yield return Press("LooksBackButton");
            yield return Press("StartButton");
            yield return WaitForScene(SceneNames.Game);
            yield return TakePhone();
            AgreeOnNewLooks();

            ColdStart(SystemLanguage.English);
            yield return OpenGame();
            AgreeOnNewLooks();

            void AgreeOnNewLooks()
            {
                Assert.IsNotNull(Play, "하던 판이 이어지지 않는다");
                Assert.AreEqual(left, Play.Match.Fingerprint(), "꾸미기가 판을 바꿨다");
                StringAssert.EndsWith("Navy", SpriteOf("Table").name);
                Assert.AreNotEqual(table, SpriteOf("Table"));
                Assert.AreNotEqual(cat, SpriteOf("Cat0"));
                Assert.AreNotEqual(knob, SpriteOf("BandKnob"));
                Assert.AreNotEqual(chalk, SpriteOf("SillChalk"));
                Assert.AreNotEqual(mark, Find("BandChalk").color);
            }
        }

        [UnityTest]
        public IEnumerator LockedLooks_SayHowToEarnThem_AndAreNotWorn()
        {
            PassTheFirstRun();
            yield return OpenTitle();
            yield return Press("LooksButton");
            foreach ((string button, string row, string line) in new[]
            {
                ("ChalkColour1", "ChalkColourLine", "Win the 1:00 game."), ("ChalkColour4", "ChalkColourLine", "Win the 6:00 game."),
                ("Cloth1", "ClothLine", "Make it to 7:00."), ("Cloth2", "ClothLine", "Solve 18 shots. 1 so far."), ("Cloth3", "ClothLine", "Solve 36 shots. 1 so far."),
            })
            {
                yield return Press(button);
                Assert.AreEqual(line, LabelOf(row));
                var choice = GameObject.Find(button).GetComponent<ChoiceButton>();
                Assert.IsTrue(choice.IsLocked && !choice.IsChosen, button);
            }

            Assert.AreEqual((ChalkChoice.Blue, ClothChoice.Green), (Services.Get<LooksChoice>().Chalk, Services.Get<LooksChoice>().Cloth));
        }

        /// <summary>고른 것이 한 수, 첫 장면, 엔딩에도 보인다. 창 속 고양이는 내 털을 따라온다.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Looks_AreWornInEveryScene()
        {
            EarnEverything();
            var looks = Services.Get<LooksChoice>();
            (looks.Fur, looks.Chalk, looks.Cloth) = (FurChoice.Grey, ChalkChoice.Pink, ClothChoice.DawnViolet);
            yield return OpenMatch(6);
            StringAssert.EndsWith("Grey", SpriteOf("Leg1").name, "창 속 고양이는 내 털이다");
            Assert.AreNotEqual(Color.white, Find("Cat1").color);
            AgreeOn("6시 판");
            Table.Close();
            Table.Pose(1);
            yield return null;
            AgreeOn("한 수");
            Table.PlayArrival();
            yield return null;
            AgreeOn("첫 장면");
            Table.PlayEnding(new[] { new Footprint(500, 400, 90) });
            yield return null;
            AgreeOn("엔딩");
            Color print = Object.FindObjectsByType<SpriteRenderer>().First(x => x.name == EndingScene.PrintName).color;
            print.a = 1f;
            Assert.AreEqual(PoolPalette.ChalkOf(ChalkChoice.Pink), print);

            void AgreeOn(string where)
            {
                StringAssert.EndsWith("DawnViolet", SpriteOf("Table").name, where);
                StringAssert.EndsWith("Pink", SpriteOf("SillChalk").name, where);
            }
        }

        /// <summary>천마다 겨누는 판을 그린다. 그림은 CATPOOL_CAPTURE_DIR 에 남고, 색이 갈리는지는 LooksTests 가 잰다.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Cloths_InARealMatch_AreTheChosenOnes([Values] ClothChoice cloth, [Values(3, 12)] int hour)
        {
            EarnEverything();
            Services.Get<LooksChoice>().Cloth = cloth;
            yield return OpenMatch(hour, 5);
            yield return PlayOn(new List<ulong>(), () => Play.Match.ShotCount >= 2 && Play.Stage == PlayStage.Aim);
            for (int i = 0; i < 30; i++) yield return null;
            string suffix = cloth == ClothChoice.Green ? "" : cloth.ToString();
            Assert.AreEqual("SPR_Table_Plain" + suffix, SpriteOf("Table").name);
            if (hour == 3) Assert.AreEqual("SPR_Table_MouseHole" + suffix, SpriteOf("MouseHole").name);
            string folder = Environment.GetEnvironmentVariable(MatchCaptureTests.DirVariable);
            if (!string.IsNullOrEmpty(folder)) Phone.SavePng(Path.Combine(folder, "S7_Cloth_" + cloth + "_" + hour + ".png"));
        }

        /// <summary>천마다 타이틀과, 엔딩에서 사장님의 손이 줄을 당기고 쓰는 때를 그린다. 소매가 천에 묻히지 않는지는 그림으로 본다.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator TitleAndEnding_OnEveryCloth_AreDrawn([Values] ClothChoice cloth)
        {
            string folder = Environment.GetEnvironmentVariable(MatchCaptureTests.DirVariable);
            if (string.IsNullOrEmpty(folder)) Assert.Ignore(MatchCaptureTests.DirVariable + " 이 없다");
            EarnEverything();
            Services.Get<LooksChoice>().Cloth = cloth;
            yield return OpenGame();
            yield return Press("Hour7");
            foreach (float time in new[] { EndingBeats.Grip + 0.1f, EndingBeats.First + 0.6f, EndingBeats.Gone - 1f })
            {
                yield return WaitUntil(() => Table.SceneTime >= time, "엔딩");
                yield return null;
                Phone.SavePng(Path.Combine(folder, "S9_Hand_" + cloth + "_" + time.ToString("00.0", System.Globalization.CultureInfo.InvariantCulture) + ".png"));
            }

            yield return OpenTitle();
            for (int i = 0; i < 30; i++) yield return null;
            Phone.SavePng(Path.Combine(folder, "S9_Hand_" + cloth + "_title.png"));
        }

        /// <summary>왼손의 띠는 오른쪽 끝에서 왼쪽으로 당긴다. 오른쪽으로 밀면 아무 일도 없다.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator LeftHand_PullsTheOtherWay()
        {
            Services.Get<DeviceSettings>().SetLeftHanded(true);
            yield return OpenMatch(9);
            yield return WaitForStage(PlayStage.Aim);
            Assert.Greater(KnobPixel().x, Layout.Band.center.x);
            Assert.AreEqual(Layout.ToTable(KnobPixel()).x, Find("BandKnob").transform.localPosition.x, 0.002f);
            Vector2 wrong = KnobPixel() + Vector2.left * 200f;
            yield return Touch(UnityEngine.InputSystem.TouchPhase.Began, wrong);
            yield return Touch(UnityEngine.InputSystem.TouchPhase.Moved, wrong + Vector2.right * 150f);
            Assert.AreEqual(0.0, Table.Hand.Power);
            yield return Touch(UnityEngine.InputSystem.TouchPhase.Ended, wrong + Vector2.right * 150f);
            Assert.AreEqual(PlayStage.Aim, Play.Stage);
            yield return Pull(0.6);
            Assert.AreEqual(0.6, Table.Hand.Power, 0.01);
            Assert.Less(Find("BandKnob").transform.localPosition.x, Layout.ToTable(KnobPixel()).x);
            yield return LetGo(0.6);
            Assert.AreEqual(1, Play.Match.ShotCount);
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator FineAim_TurnsAQuarterOfTheFinger()
        {
            yield return OpenMatch(9);
            double normal = Table.Hand.ShareAt(200.0);
            Services.Get<PoolSettings>().SetFineAim(true);
            yield return OpenMatch(9);
            Assert.AreEqual(0.5, normal, 1e-6);
            Assert.AreEqual(0.25, Table.Hand.ShareAt(200.0), 1e-6);
            yield return WaitForStage(PlayStage.Aim);
            yield return AimTo(0.3, 1.0, 0.05);
            Assert.Less(Math.Abs(DegreesTo(0.3, 1.0)), 0.05);
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator AlwaysFast_HurriesWithoutATouch_AndTheMatchIsTheSame()
        {
            var ends = new List<ulong>();
            var seconds = new List<float>();
            foreach (bool isFast in new[] { false, true })
            {
                FreshStart(SystemLanguage.English);
                Services.Get<PoolSettings>().SetAlwaysFast(isFast);
                yield return OpenMatch(9, 5);
                float from = Time.time;
                yield return PlayOn(new List<ulong>(), () => Play.Match.ShotCount >= 4);
                ends.Add(Play.Match.Fingerprint());
                seconds.Add(Time.time - from);
            }

            Assert.AreEqual(ends[0], ends[1]);
            Assert.Less(seconds[1], seconds[0] * 0.8f, "빨라지지 않는다: " + seconds[0] + " → " + seconds[1]);
        }

        /// <summary>흔들림 줄이기: 가장 센 샷에도 당구대가 가만히 있고, 초크 가루가 없고, 2시의 비가 멎는다. 끄면 모두 있다.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator ReduceShake_StillsTheTableTheDustAndTheRain([Values] bool isCalm)
        {
            Services.Get<DeviceSettings>().SetReduceShake(isCalm);
            yield return OpenMatch(2);
            Assert.AreEqual(isCalm ? "SPR_Sky_RainStill" : "SPR_Sky_Rain", SpriteOf("Sky").name);
            yield return WaitForStage(PlayStage.Aim);
            Play.Aim(Play.Match.Balls.X(1) - Play.Match.Balls.X(0), Play.Match.Balls.Y(1) - Play.Match.Balls.Y(0));
            Table.Shoot(1.0);
            Transform root = Find("Hole0").transform.parent;
            bool hasDust = false;
            float most = 0f;
            for (int i = 0; i < 90; i++)
            {
                yield return null;
                hasDust |= Object.FindObjectsByType<SpriteRenderer>().Any(x => x.enabled && x.name.StartsWith("Dust", StringComparison.Ordinal));
                most = Mathf.Max(most, root.localPosition.magnitude);
            }

            Assert.AreEqual(!isCalm, hasDust, "초크 가루");
            Assert.AreEqual(!isCalm, most > 0f, "흔들림 " + most);
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Credits_TurnThroughEveryLicense_AndComeBack()
        {
            yield return OpenTitle();
            yield return Press("SettingsButton");
            yield return Press("CreditsButton");
            var pages = Object.FindAnyObjectByType<CreditsPages>();
            Assert.Greater(pages.PageCount, 12);
            Assert.IsNotNull(GameObject.Find("CreditsBody"));
            Assert.IsNull(GameObject.Find("PreviousPageButton"));
            for (int page = 1; page < pages.PageCount; page++)
            {
                yield return Press("NextPageButton");
                Assert.AreEqual(page, pages.Page);
                var text = GameObject.Find("LicenseText").GetComponent<TMP_Text>();
                text.ForceMeshUpdate();
                Assert.IsFalse(text.isTextTruncated);
                Assert.Greater(text.rectTransform.rect.height, 100f);
            }

            Assert.IsNull(GameObject.Find("NextPageButton"), "마지막 장이다");
            yield return Press("CreditsBackButton");
            Assert.IsNotNull(GameObject.Find("CalmRow"));
        }

        /// <summary>창밖은 지금 시각의 하늘이고, 엔딩을 본 뒤로는 창이 조금 열려 있다.</summary>
        [UnityTest]
        public IEnumerator Window_ShowsTheHour_AndStaysOpenAfterTheEnding()
        {
            PassTheFirstRun();
            yield return OpenTitle();
            var room = Object.FindAnyObjectByType<TitleRoom>();
            float shut = GameObject.Find("SashLower").transform.localPosition.y;
            Assert.IsFalse(room.IsOpen);
            Assert.AreEqual(90f, GameObject.Find("ClockHand").transform.localEulerAngles.z, 0.1f, "9시");
            StringAssert.EndsWith("Dusk", ImageOf("Sky").name);
            WinUntil(2);
            yield return OpenTitle();
            StringAssert.EndsWith("Rain", ImageOf("Sky").name);
            Assert.AreEqual(300f, GameObject.Find("ClockHand").transform.localEulerAngles.z, 0.1f, "2시");
            WinUntil(NightHours.None);
            Services.Get<NightBook>().SeeEnding();
            Services.Get<SaveSystem>().Save();
            ColdStart(SystemLanguage.English);
            yield return OpenTitle();
            Assert.IsTrue(Object.FindAnyObjectByType<TitleRoom>().IsOpen);
            StringAssert.EndsWith("Dawn", ImageOf("Sky").name);
            Assert.Greater(GameObject.Find("SashLower").transform.localPosition.y, shut + 10f);
            Assert.AreEqual(150f, GameObject.Find("ClockHand").transform.localEulerAngles.z, 0.1f, "7시");
        }

        private static void EarnEverything()
        {
            PassTheFirstRun();
            for (int i = 1; i <= OneShotBook.ProblemCount; i++) Services.Get<OneShotBook>().Solve(i);
            WinUntil(NightHours.None);
            Services.Get<NightBook>().SeeEnding();
        }

        private IEnumerator OpenTitle()
        {
            yield return OpenScene(SceneNames.Title);
            yield return TakePhone();
        }

        private static SpriteRenderer Find(string name) => Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include).First(x => x.name == name);

        private static Sprite SpriteOf(string name) => Find(name).sprite;

        private static Sprite ImageOf(string name) => GameObject.Find(name).GetComponent<UnityEngine.UI.Image>().sprite;

        private static string LabelOf(string name)
        {
            GameObject found = GameObject.Find(name);
            Assert.IsNotNull(found, name);
            return found.GetComponent<TMP_Text>().text;
        }
    }
}
#endif
