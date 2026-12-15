using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.UI;
using CatGames.Core;
using CatGames.Core.Scenes;
using CatGames.Core.Settings;
using TMPro;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>실제 씬의 흐름: Boot → Title → (터치로 시작) → Game → 판의 끝 → 다시 하기나 타이틀. 시작 언어와 언어 바꾸기 (M1 S2).</summary>
    public sealed class GameFlowTests : GameSceneTestBase
    {
        private const string NameLabel = TitleMenu + "/NameLabel";
        private const string Logo = TitleMenu + "/Logo";
        private const string KoreanFont = "FNT_Jua_SDF";
        private const string EnglishFont = "FNT_LiberationSans_SDF";

        [UnityTest]
        public IEnumerator Flow_OnKoreanDevice_TouchStartPlaysMatchAndReturnsToTitle()
        {
            ColdStart(SystemLanguage.Korean);
            yield return BootToTitle();
            AssertTitle(Korean, "뚫냥막냥", "시작", KoreanFont);

            yield return PlayOneMatchByTouch("다시 하기", "다시 고르기");

            AssertTitle(Korean, "뚫냥막냥", "시작", KoreanFont);
        }

        [UnityTest]
        public IEnumerator Flow_OnEnglishDevice_TouchStartPlaysMatchAndReturnsToTitle()
        {
            ColdStart(SystemLanguage.English);
            yield return BootToTitle();
            AssertTitle(English, "Makja Cats", "Start", EnglishFont);

            yield return PlayOneMatchByTouch("Play Again", "Change Setup");

            AssertTitle(English, "Makja Cats", "Start", EnglishFont);
        }

        [UnityTest]
        public IEnumerator Title_OnUnsupportedDeviceLanguage_StartsInEnglish()
        {
            ColdStart(SystemLanguage.Japanese);
            yield return BootToTitle();
            AssertTitle(English, "Makja Cats", "Start", EnglishFont);
        }

        [UnityTest]
        public IEnumerator Title_LanguageTouched_ChangesAtOnceAndSurvivesRelaunch()
        {
            ColdStart(SystemLanguage.English);
            yield return BootToTitle();
            string settingsFile = Services.Get<DeviceSettings>().FilePath;
            Assert.IsFalse(File.Exists(settingsFile), "고르지 않은 언어는 저장하지 않는다");

            yield return ChangeLanguage(Korean);
            AssertTitle(Korean, "뚫냥막냥", "시작", KoreanFont);
            Assert.IsTrue(File.Exists(settingsFile), "고른 언어가 저장되지 않았다");

            yield return Relaunch(SystemLanguage.English);
            yield return BootToTitle();
            AssertTitle(Korean, "뚫냥막냥", "시작", KoreanFont);

            yield return ChangeLanguage(English);
            yield return Relaunch(SystemLanguage.Korean);
            yield return BootToTitle();
            AssertTitle(English, "Makja Cats", "Start", EnglishFont);
        }

        [UnityTest]
        public IEnumerator Result_RematchTouched_StartsNewMatchWithoutLeavingGame()
        {
            yield return BootToTitle();
            yield return TouchStart();
            yield return PlayToResult();

            yield return Tap(RematchButton);

            Assert.AreEqual(MatchStage.Sweep, Director.Stage, "같은 상대와 다시 하면 대진 카드를 건너뛴다");
            Assert.AreEqual(0, Director.Half);
            Assert.AreEqual(SceneNames.Game, Services.Get<ISceneFlow>().CurrentScene);
            Assert.IsFalse(IsShown(RematchButton), "새 경기가 시작하면 결과 단추가 사라진다");
        }

        [UnityTest]
        public IEnumerator Result_ShoveHeldOrTapped_DoesNotPressResultButtons()
        {
            // 화면의 밀치기 단추는 가상 게임패드의 아래 버튼이고, 패키지의 기본 UI 액션에서는 그것이 확인이기도 하다 (IA_UI 에는 없다).
            // 다시 하기를 손으로 눌러 골라진 채인 다음 판의 끝까지 밀치기를 쥐고 있고, 이어서 그 자리를 두드려도 결과 단추가 눌리면 안 된다.
            yield return BootToTitle();
            yield return TouchStart();
            yield return PlayToResult();
            yield return Tap(RematchButton);
            Vector2 thumb = CenterOf(HudCanvas + "/ShoveArt");
            Touch(1, TouchPhase.Began, thumb);
            yield return PlayToResult();
            Assert.IsTrue(Gamepad.current.buttonSouth.isPressed, "전제: 쥔 밀치기가 가상 게임패드의 아래 버튼을 누르고 있다");
            Touch(1, TouchPhase.Ended, thumb);
            yield return null;

            for (int i = 0; i < 3; i++)
            {
                Touch(1, TouchPhase.Began, thumb);
                yield return null;
                yield return null;
                Touch(1, TouchPhase.Ended, thumb);
                yield return null;
                yield return null;
            }

            Assert.AreEqual(MatchStage.Result, Director.Stage, "밀치기가 다시 하기를 눌렀다");
            Assert.AreEqual(SceneNames.Game, Services.Get<ISceneFlow>().CurrentScene);
            Find(RematchButton);
        }

        private IEnumerator PlayOneMatchByTouch(string rematchText, string toTitleText)
        {
            yield return TouchStart();
            Assert.IsFalse(IsShown(RematchButton), "경기 중에는 결과 단추가 없다");

            yield return WaitUntil(() => Director.CanSkip, "카드를 넘길 수 있게 되기");
            // 화면 한가운데에는 소품을 고르는 줄이 있다. 카드의 나머지 어디를 눌러도 시작한다.
            yield return Tap(CardsCanvas + "/Lineup/Card/Title");
            Assert.AreEqual(MatchStage.Sweep, Director.Stage, "카드를 누르면 넘어간다");

            // 왼손으로 스틱을 위로 밀고 오른손으로 밀치기를 누른 채 달린다
            float startY = Director.World.Runner.Y;
            Vector2 stick = CenterOf(StickZone);
            Vector2 up = stick + Vector2.up * Screen.height * 0.1f;
            Touch(1, TouchPhase.Began, stick);
            yield return null;
            Touch(1, TouchPhase.Moved, up);
            Touch(2, TouchPhase.Began, CenterOf(ShoveButton));
            Time.timeScale = FastTimeScale;
            yield return WaitUntil(() => Director.Stage == MatchStage.Run && Director.World.Runner.Y > startY + 1f, "스틱으로 달리기");
            Touch(1, TouchPhase.Ended, up);
            Touch(2, TouchPhase.Ended, CenterOf(ShoveButton));

            Assert.IsTrue(Director.PlayerRuns, "전반에는 우리가 달린다");
            yield return WaitUntil(() => Director.Stage == MatchStage.Run && Director.Half == 1, "후반");
            Assert.IsFalse(Director.PlayerRuns, "후반에는 우리가 막는다");
            yield return PlayToResult();
            Assert.AreEqual(rematchText, LabelOf(RematchButton).text);
            Assert.AreEqual(toTitleText, LabelOf(ToTitleButton).text);

            // 고른 경기의 "다시 고르기"는 고르던 화면으로 간다. 거기서 뒤로 나오면 메뉴다.
            yield return Tap(ToTitleButton);
            yield return WaitForScene(SceneNames.Title);
            Assert.AreEqual(TitlePage.Free, Object.FindAnyObjectByType<TitleScreen>().Page);
            yield return Tap(FreeCard + "/BackButton");
            Assert.AreEqual(TitlePage.Menu, Object.FindAnyObjectByType<TitleScreen>().Page);
        }

        private static void AssertTitle(string locale, string name, string start, string font)
        {
            Assert.AreEqual(locale, LocaleCode);
            if (locale == Korean)
            {
                // 한국어의 이름은 로고 그림이다
                Assert.IsNotNull(Find(Logo).GetComponent<Image>().sprite, name);
                Assert.IsFalse(IsShown(NameLabel), "로고와 이름이 함께 보인다");
            }
            else
            {
                Assert.IsFalse(IsShown(Logo), "한국어 로고가 다른 언어에서 보인다");
                Assert.AreEqual(name, Find(NameLabel).GetComponent<TMP_Text>().text);
                Assert.AreEqual(font, Find(NameLabel).GetComponent<TMP_Text>().font.name);
            }

            Assert.AreEqual(start, LabelOf(StartButton).text);
            Assert.AreEqual(font, LabelOf(StartButton).font.name);
        }

        [UnityTest]
        public IEnumerator Settings_InEitherLanguage_LanguageButtonsKeepTheirOwnNameAndFont()
        {
            foreach (SystemLanguage language in new[] { SystemLanguage.Korean, SystemLanguage.English })
            {
                yield return Relaunch(language);
                yield return BootToTitle();
                yield return Tap(SettingsButton);
                AssertLanguageButtons();
            }
        }

        private static void AssertLanguageButtons()
        {
            Assert.AreEqual("한국어", LabelOf(LanguageButtonPrefix + Korean).text);
            Assert.AreEqual(KoreanFont, LabelOf(LanguageButtonPrefix + Korean).font.name);
            Assert.AreEqual("English", LabelOf(LanguageButtonPrefix + English).text);
            Assert.AreEqual(EnglishFont, LabelOf(LanguageButtonPrefix + English).font.name);
        }

        private static TMP_Text LabelOf(string button)
        {
            return Find(button).GetComponentInChildren<TMP_Text>();
        }
    }
}
