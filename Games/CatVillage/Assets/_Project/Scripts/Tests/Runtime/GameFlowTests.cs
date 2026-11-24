using System.Collections;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CatGames.CatVillage.Tests
{
    public sealed class GameFlowTests
    {
        [UnityTest]
        public IEnumerator Boot_WhenLoaded_MovesToTitle()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Boot, LoadSceneMode.Single);

            yield return PlayModeTestHelpers.WaitForActiveScene(SceneNames.Title);

            Assert.AreEqual(SceneNames.Title, SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator Title_WhenStartButtonClicked_MovesToGame()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Title, LoadSceneMode.Single);
            yield return null;

            Button startButton = Object.FindAnyObjectByType<Button>();
            Assert.IsNotNull(startButton, "타이틀 씬에 시작 버튼이 없다");

            startButton.onClick.Invoke();
            yield return PlayModeTestHelpers.WaitForActiveScene(SceneNames.Game);

            Assert.AreEqual(SceneNames.Game, SceneManager.GetActiveScene().name);
            Assert.IsNotNull(Object.FindAnyObjectByType<WorldController>(), "게임 씬에 WorldController 가 없다");
        }
    }
}
