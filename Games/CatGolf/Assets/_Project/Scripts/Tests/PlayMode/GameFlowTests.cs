#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.Core;
using CatGames.Core.Scenes;
using TMPro;

namespace CatGames.CatGolf.Tests.PlayMode
{
    /// <summary>앱을 켜서 홀에 닿기까지: Boot → Title → Game 이 기기의 언어로 돌고, 홀은 하나씩 읽힌다.</summary>
    public sealed class GameFlowTests : HoleSceneTestBase
    {
        [UnityTest]
        public IEnumerator Boot_ToTitleToGame_ShowsTheDeviceLanguage([Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language)
        {
            bool isKorean = language == SystemLanguage.Korean;
            ColdStart(language);
            yield return SceneManager.LoadSceneAsync(SceneNames.Boot, LoadSceneMode.Single);
            yield return WaitForScene(SceneNames.Title);
            Assert.AreEqual(isKorean ? "SPR_Logo_Ko" : "SPR_Logo_En", GameObject.Find("Logo").GetComponent<Image>().sprite.name);
            AssertLabel("Label", isKorean ? "시작" : "Start", isKorean);

            yield return TapButton("StartButton");
            yield return WaitForScene(SceneNames.Game);
            yield return FindHole();
            Assert.AreEqual(HoleNumbers.First, Game.HoleNumber);
            Assert.AreEqual("1", LabelOf("HoleNumber").text);
            Assert.AreEqual("0", LabelOf("Strokes").text);
            Assert.AreEqual("2", LabelOf("Par").text);
            AssertLabel("HoleName", isKorean ? "첫 톡" : "First Tap", isKorean);

            AssertLabel("Rule", isKorean ? "공은 톡 친다. 세게 치는 법은 나중에 배운다." : "The ball shall be tapped. Hitting comes later.", isKorean);
            Game.Open(2);
            yield return null;
            AssertLabel("HoleName", isKorean ? "한 번 더" : "Once More", isKorean);
            yield return Pull(new Vector2(0f, -10f));
            Assert.AreEqual(1, Play.Session.Strokes, "열린 홀을 바로 할 수 있다");
        }

        [UnityTest]
        public IEnumerator Pause_ToTitle_GoesBackWithTimeRunning()
        {
            yield return LoadHole(2);
            yield return TapButton("PauseButton");
            Assert.IsTrue(Game.IsPaused);
            Assert.AreEqual(0f, Time.timeScale);
            yield return TapButton("TitleButton");
            yield return WaitForScene(SceneNames.Title);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator EveryHole_Opened_HasItsOwnNumberAndName()
        {
            yield return LoadHole(HoleNumbers.First);
            var names = new HashSet<string>();
            for (int number = HoleNumbers.First; number <= HoleNumbers.Last; number++)
            {
                Game.Open(number);
                yield return null;
                yield return null;
                Assert.AreEqual(number, Game.HoleNumber);
                Assert.AreEqual(number.ToString(), LabelOf("HoleNumber").text);
                Assert.IsTrue(names.Add(LabelOf("HoleName").text), "이름이 겹친다: " + LabelOf("HoleName").text);
            }
        }

        private static IEnumerator WaitForScene(string scene)
        {
            var flow = Services.Get<ISceneFlow>();
            yield return WaitUntil(() => flow.CurrentScene == scene && !flow.IsLoading, scene + " 씬");
            yield return null;
            yield return null;
        }

        private static TMP_Text LabelOf(string name)
        {
            GameObject found = GameObject.Find(name);
            Assert.IsNotNull(found, name);
            return found.GetComponent<TMP_Text>();
        }

        private static void AssertLabel(string name, string text, bool isKorean)
        {
            TMP_Text label = LabelOf(name);
            Assert.AreEqual(text, label.text, name);
            Assert.AreEqual(isKorean ? "FNT_Jua_SDF" : "FNT_FredokaOne_SDF", label.font.name, name + " 의 글꼴");
        }
    }
}
#endif
