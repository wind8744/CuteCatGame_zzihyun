using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Audio;
using CatGames.CatPool.Core;
using CatGames.Core;
using CatGames.Core.Save;
using CatGames.Core.Scenes;

namespace CatGames.CatPool.UI
{
    /// <summary>Game 씬의 진입점. 앱이 뒤로 갈 때 저장하고, 돌아가기 단추로 타이틀에 간다. 밤의 길은 NightScreen 이 맡는다.</summary>
    public sealed class GameScreen : MonoBehaviour
    {
        [SerializeField] private Button _back;

        private ISceneFlow _sceneFlow;

        private void Awake()
        {
            GameServices.EnsureRegistered();
            GameServices.EnsureLanguage();
            GameAudio.EnsureStarted();
            _sceneFlow = Services.Get<ISceneFlow>();
        }

        private void OnEnable()
        {
            _back.onClick.AddListener(OnBackClicked);
        }

        private void OnDisable()
        {
            _back.onClick.RemoveListener(OnBackClicked);
        }

        // iOS 는 뒤로 물러난 앱을 알리지 않고 끝낸다. 물러날 때 저장한다.
        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused) Services.Get<SaveSystem>().Save();
        }

        private async void OnBackClicked()
        {
            // 두 손가락으로 두드려도 한 번이다
            if (_sceneFlow.IsLoading) return;
            try
            {
                await _sceneFlow.LoadAsync(SceneNames.Title);
            }
            catch (Exception exception)
            {
                CatLog.Exception(exception);
            }
        }
    }
}
