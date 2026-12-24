using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatGolf.Audio;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.Core;
using CatGames.Core.Save;
using CatGames.Core.Scenes;

namespace CatGames.CatGolf.UI
{
    /// <summary>Title 씬의 진입점: 로고와 시작 단추. 누르면 저장된 자리에서 잇는다. 코스 고르기와 설정은 S5b 에서 붙는다.</summary>
    public sealed class TitleScreen : MonoBehaviour
    {
        [SerializeField] private Button _start;
        [SerializeField] private SoundSetAsset _sounds;

        private ISceneFlow _sceneFlow;
        private GameFlow _flow;

        private void Awake()
        {
            GameServices.EnsureRegistered();
            GameServices.EnsureLanguage();
            _sceneFlow = Services.Get<ISceneFlow>();
            _flow = Services.Get<GameFlow>();
            HoleAudio.PlayMusic(GameAudio.EnsureStarted(), _sounds);
        }

        private void OnEnable()
        {
            _start.onClick.AddListener(OnStartClicked);
        }

        private void OnDisable()
        {
            _start.onClick.RemoveListener(OnStartClicked);
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused) Services.Get<SaveSystem>().Save();
        }

        private async void OnStartClicked()
        {
            // 두 번 두드려도 씬은 한 번만 부른다
            if (_sceneFlow.IsLoading) return;
            try
            {
                _flow.Continue();
                await _sceneFlow.LoadAsync(SceneNames.Game);
            }
            catch (Exception exception)
            {
                CatLog.Exception(exception);
            }
        }
    }
}
