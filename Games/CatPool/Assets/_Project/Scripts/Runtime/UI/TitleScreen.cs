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
    /// <summary>Title 씬의 진입점. 시작 단추가 Game 을 연다.</summary>
    public sealed class TitleScreen : MonoBehaviour
    {
        [SerializeField] private Button _start;
        [SerializeField] private SaveNotice _notice;

        private ISceneFlow _sceneFlow;

        private void Awake()
        {
            GameServices.EnsureRegistered();
            GameServices.EnsureLanguage();
            GameAudio.EnsureStarted();
            _sceneFlow = Services.Get<ISceneFlow>();
        }

        private void Start()
        {
            _notice.Refresh();
        }

        private void OnEnable()
        {
            _start.onClick.AddListener(OnStartClicked);
        }

        private void OnDisable()
        {
            _start.onClick.RemoveListener(OnStartClicked);
        }

        // iOS 는 뒤로 물러난 앱을 알리지 않고 끝낸다. 물러날 때 저장한다.
        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused) Services.Get<SaveSystem>().Save();
            else _notice.Refresh();
        }

        private async void OnStartClicked()
        {
            // 두 손가락으로 두드려도 한 번이다
            if (_sceneFlow.IsLoading) return;
            try
            {
                await _sceneFlow.LoadAsync(SceneNames.Game);
            }
            catch (Exception exception)
            {
                CatLog.Exception(exception);
            }
        }
    }
}
