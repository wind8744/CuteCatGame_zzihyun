using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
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
        private const string NameLabel = TitleCanvas + "/NameLabel";
        private const string KoreanFont = "FNT_Jua_SDF";
        private const string EnglishFont = "FNT_LiberationSans_SDF";

        [UnityTest]
        public IEnumerator Flow_OnKoreanDevice_TouchStartPlaysMatchAndReturnsToTitle()
        {
            ColdStart(SystemLanguage.Korean);
            yield return BootToTitle();
            AssertTitle(Korean, "뚫냥막냥", "시작", KoreanFont);

            yield return PlayOneMatchByTouch("다시 하기", "타이틀로");

            AssertTitle(Korean, "뚫냥막냥", "시작", KoreanFont);
        }

        [UnityTest]
        public IEnumerator Flow_OnEnglishDevice_TouchStartPlaysMatchAndReturnsToTitle()
        {
            ColdStart(SystemLanguage.English);
            yield return BootToTitle();
            AssertTitle(English, "Makja Cats", "Start", EnglishFont);

            yield return PlayOneMatchByTouch("Play Again", "Back to Title");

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

            yield return Tap(LanguageButtonPrefix + Korean);
            AssertTitle(Korean, "뚫냥막냥", "시작", KoreanFont);
            Assert.IsTrue(File.Exists(settingsFile), "고른 언어가 저장되지 않았다");

            yield return Relaunch(SystemLanguage.English);
            yield return BootToTitle();
            AssertTitle(Korean, "뚫냥막냥", "시작", KoreanFont);

            yield return Tap(LanguageButtonPrefix + English);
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

            Assert.AreEqual(MatchStage.Prep, Director.Stage);
            Assert.AreEqual(0, Director.Half);
            Assert.AreEqual(SceneNames.Game, Services.Get<ISceneFlow>().CurrentScene);
            Assert.IsNull(GameObject.Find(RematchButton), "새 경기가 시작하면 결과 단추가 사라진다");
        }

        [UnityTest]
        public IEnumerator Result_ShoveButtonStillTapped_DoesNotPressResultButtons()
        {
            // 화면의 밀치기 단추는 가상 게임패드의 아래 버튼이고, 패키지의 기본 UI 액션에서는 그것이 확인이기도 하다 (IA_UI 에는 없다).
            // 다시 하기를 손으로 눌러 골라진 채인 다음 판의 끝에 밀치기를 두드려도 결과 단추가 눌리면 안 된다.
            yield return BootToTitle();
            yield return TouchStart();
            yield return PlayToResult();
            yield return Tap(RematchButton);
            yield return PlayToResult();

            for (int i = 0; i < 3; i++)
            {
                Touch(1, TouchPhase.Began, CenterOf(ShoveButton));
                yield return null;
                yield return null;
                Assert.IsTrue(Gamepad.current.buttonSouth.isPressed, "전제: 밀치기 단추가 가상 게임패드의 아래 버튼을 누른다");
                Touch(1, TouchPhase.Ended, CenterOf(ShoveButton));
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
            Assert.IsNull(GameObject.Find(RematchButton), "경기 중에는 결과 단추가 없다");

            // 왼손으로 스틱을 위로 밀고 오른손으로 밀치기를 누른 채 달린다
            float startY = Director.World.Runner.Y;
            Vector2 stick = CenterOf(StickKnob);
            Vector2 up = stick + Vector2.up * Screen.height * 0.1f;
            Touch(1, TouchPhase.Began, stick);
            yield return null;
            Touch(1, TouchPhase.Moved, up);
            Touch(2, TouchPhase.Began, CenterOf(ShoveButton));
            Time.timeScale = FastTimeScale;
            yield return WaitUntil(() => Director.Stage == MatchStage.Run && Director.World.Runner.Y > startY + 1f, "스틱으로 달리기");
            Touch(1, TouchPhase.Ended, up);
            Touch(2, TouchPhase.Ended, CenterOf(ShoveButton));

            yield return PlayToResult();
            Assert.AreEqual(rematchText, LabelOf(RematchButton).text);
            Assert.AreEqual(toTitleText, LabelOf(ToTitleButton).text);

            yield return Tap(ToTitleButton);
            yield return WaitForScene(SceneNames.Title);
        }

        private static void AssertTitle(string locale, string name, string start, string font)
        {
            Assert.AreEqual(locale, LocaleCode);
            TMP_Text nameLabel = Find(NameLabel).GetComponent<TMP_Text>();
            Assert.AreEqual(name, nameLabel.text);
            Assert.AreEqual(font, nameLabel.font.name);
            Assert.AreEqual(start, LabelOf(StartButton).text);

            // 언어 단추는 어느 언어에서나 자기 언어의 이름과 글꼴이다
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
