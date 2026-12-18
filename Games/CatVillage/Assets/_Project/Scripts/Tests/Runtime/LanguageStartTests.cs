using System.Collections;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.Core.Settings;
using CatGames.Core;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using NUnit.Framework;
using TMPro;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 앱을 켤 때의 시작 언어: 저장된 언어, 기기 언어, 영어의 순서. 기기 언어는 가짜로 바꿔 끼운다 (이 개발 머신의 실제 언어에 기대지 않는다).
    /// 화면의 글자는 한국어 literal 로 단언한다.
    /// </summary>
    public sealed class LanguageStartTests : SceneTestBase
    {
        private const string TitleCanvasName = "UI_TitleScreen";
        private const string TitleLabelName = "Title";
        private const string StartLabelPath = "NewGameButton/Label";
        private const string KoreanCode = "ko";
        private const string EnglishCode = "en";
        private const string UnknownCode = "xx";
        private const string KoreanTitle = "고양이 마을";
        private const string KoreanStart = "시작";
        private const string EnglishTitle = "Cat Village";
        private const string EnglishStart = "Start";
        private const string JuaFontName = "FNT_Jua_SDF";
        private const string BrokenSettingsText = "not json";
        private const string FirstClockText = "봄 1일  06:00";

        [UnityTest]
        public IEnumerator Title_OnKoreanDevice_StartsInKorean()
        {
            UseDeviceLanguage(SystemLanguage.Korean);

            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);

            Assert.AreEqual(KoreanCode, CurrentCode());
            Assert.AreEqual(KoreanTitle, TitleLabel().text);
            Assert.AreEqual(KoreanStart, StartLabel().text);
            PlayModeTestHelpers.AssertNoLatinLetters("Title");
        }

        [UnityTest]
        public IEnumerator Title_OnEnglishDevice_StartsInEnglish()
        {
            UseDeviceLanguage(SystemLanguage.English);

            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);

            Assert.AreEqual(EnglishCode, CurrentCode());
            Assert.AreEqual(EnglishTitle, TitleLabel().text);
            Assert.AreEqual(EnglishStart, StartLabel().text);
            PlayModeTestHelpers.AssertNoHangul("Title");
        }

        [UnityTest]
        public IEnumerator Title_OnJapaneseDevice_FallsBackToEnglish()
        {
            UseDeviceLanguage(SystemLanguage.Japanese);

            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);

            Assert.AreEqual(EnglishCode, CurrentCode());
            Assert.AreEqual(EnglishTitle, TitleLabel().text);
        }

        [UnityTest]
        public IEnumerator Title_WithSavedKoreanOnEnglishDevice_StartsInKorean()
        {
            Services.Get<DeviceSettings>().SetLanguageCode(KoreanCode);
            UseDeviceLanguage(SystemLanguage.English);

            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);

            Assert.AreEqual(KoreanCode, CurrentCode());
            Assert.AreEqual(KoreanTitle, TitleLabel().text);
        }

        [UnityTest]
        public IEnumerator Title_WithSavedEnglishOnKoreanDevice_StartsInEnglish()
        {
            Services.Get<DeviceSettings>().SetLanguageCode(EnglishCode);
            UseDeviceLanguage(SystemLanguage.Korean);

            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);

            Assert.AreEqual(EnglishCode, CurrentCode());
            Assert.AreEqual(EnglishTitle, TitleLabel().text);
        }

        [UnityTest]
        public IEnumerator Title_WithUnknownSavedCode_FollowsDevice()
        {
            Services.Get<DeviceSettings>().SetLanguageCode(UnknownCode);
            UseDeviceLanguage(SystemLanguage.Korean);

            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);

            Assert.AreEqual(KoreanCode, CurrentCode());
        }

        [UnityTest]
        public IEnumerator Title_WithBrokenSettingsFile_FollowsDevice()
        {
            string settingsDirectory = Path.Combine(SaveDirectory, GameServices.SettingsFolderName);
            PlayModeTestHelpers.WriteRawSave(settingsDirectory, BrokenSettingsText);
            LogAssert.Expect(LogType.Error, new Regex(@"\[SaveSystem\] Corrupt:"));
            RestartSaveSystem();
            UseDeviceLanguage(SystemLanguage.Korean);

            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);

            Assert.AreEqual(KoreanCode, CurrentCode());
            Assert.AreEqual(KoreanTitle, TitleLabel().text);
        }

        [UnityTest]
        public IEnumerator Boot_ColdStartOnKoreanDevice_ReachesKoreanTitle()
        {
            UseDeviceLanguage(SystemLanguage.Korean);

            yield return SceneManager.LoadSceneAsync(SceneNames.Boot, LoadSceneMode.Single);
            yield return PlayModeTestHelpers.WaitForActiveScene(SceneNames.Title);

            Assert.AreEqual(KoreanCode, CurrentCode());
            Assert.AreEqual(KoreanTitle, TitleLabel().text);
        }

        [UnityTest]
        public IEnumerator Game_OnKoreanDevice_FirstFrameLabelsAreKorean()
        {
            UseDeviceLanguage(SystemLanguage.Korean);

            yield return LoadGameFrozen();

            Assert.AreEqual(KoreanCode, CurrentCode());
            Assert.AreEqual(FirstClockText, ClockDisplay.Text);
            PlayModeTestHelpers.AssertNoLatinLetters("Game");
        }

        [UnityTest]
        public IEnumerator Game_OnKoreanDevice_DoesNotWriteSettingsFile()
        {
            // 기기 언어를 따라 정한 언어는 사람이 고른 것이 아니라 저장하지 않는다.
            UseDeviceLanguage(SystemLanguage.Korean);

            yield return LoadGameFrozen();

            string settingsFile = Path.Combine(SaveDirectory, GameServices.SettingsFolderName, SaveSystem.FileName);
            Assert.IsFalse(File.Exists(settingsFile), "고르지 않았는데 설정 파일이 생겼다: " + settingsFile);
        }

        [UnityTest]
        public IEnumerator Game_OnKoreanDevice_EveryLabelUsesItsLanguageFont()
        {
            UseDeviceLanguage(SystemLanguage.Korean);

            yield return LoadGameFrozen();

            foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>())
            {
                if (PlayModeTestHelpers.IsLanguageButton(text))
                {
                    continue;
                }

                Assert.AreEqual(
                    JuaFontName, text.font.name, PlayModeTestHelpers.PathOf(text.transform) + " 의 글꼴이 한국어 글꼴이 아니다");
            }
        }

        private static string CurrentCode()
        {
            return LocalizationSettings.SelectedLocale.Identifier.Code;
        }

        private static TMP_Text TitleLabel()
        {
            return Canvas().Find(TitleLabelName).GetComponent<TMP_Text>();
        }

        private static TMP_Text StartLabel()
        {
            return Canvas().Find(StartLabelPath).GetComponent<TMP_Text>();
        }

        private static Transform Canvas()
        {
            GameObject canvas = GameObject.Find(TitleCanvasName);
            Assert.IsNotNull(canvas, "타이틀 캔버스가 없다: " + TitleCanvasName);
            return canvas.transform;
        }
    }
}
