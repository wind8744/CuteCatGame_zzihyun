#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatPool.Core;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Settings;
using TMPro;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>앱을 켜서 게임에 닿고 돌아오기까지: Boot → Title → Game → Title 이 손가락으로, 기기의 언어로 돈다.</summary>
    public sealed class GameFlowTests : SceneTestBase
    {
        [UnityTest]
        public IEnumerator Boot_ToTitleToGameAndBack_ShowsTheDeviceLanguage([Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language)
        {
            bool isKorean = language == SystemLanguage.Korean;
            ColdStart(language);
            PassTheFirstRun();
            yield return OpenScene(SceneNames.Boot);
            yield return WaitForScene(SceneNames.Title);
            Assert.AreEqual(isKorean ? "SPR_Logo_Ko" : "SPR_Logo_En", GameObject.Find("Logo").GetComponent<Image>().sprite.name);
            AssertLabel("StartButtonText", isKorean ? "시작" : "Start", isKorean);
            Assert.IsTrue(Services.IsRegistered<SoundPlayer>(), "소리 재생기가 없다");

            yield return TapButton("StartButton");
            yield return WaitForScene(SceneNames.Game);
            AssertLabel("PlayButtonText", isKorean ? "친다" : "Play", isKorean);

            yield return TapButton("BackButton");
            yield return WaitForScene(SceneNames.Title);
        }

        [UnityTest]
        public IEnumerator Title_WithSavedLanguage_IgnoresTheDevice()
        {
            Services.Get<DeviceSettings>().SetLanguageCode("ko");
            ColdStart(SystemLanguage.English);
            yield return OpenScene(SceneNames.Title);
            AssertLabel("StartButtonText", "시작", true);
        }

        [UnityTest]
        public IEnumerator Game_OpenedAlone_Works()
        {
            PassTheFirstRun();
            yield return OpenScene(SceneNames.Game);

            // 막 켜진 단추는 한 번 그려진 뒤에야 눌린다
            for (int i = 0; i < 3; i++) yield return null;
            yield return TapButton("BackButton");
            yield return WaitForScene(SceneNames.Title);
        }

        private static void AssertLabel(string name, string text, bool isKorean)
        {
            GameObject found = GameObject.Find(name);
            Assert.IsNotNull(found, name);
            var label = found.GetComponent<TMP_Text>();
            Assert.AreEqual(text, label.text, name);
            Assert.AreEqual(isKorean ? "FNT_Jua_SDF" : "FNT_FredokaOne_SDF", label.font.name, name + " 의 글꼴");
        }
    }
}
#endif
