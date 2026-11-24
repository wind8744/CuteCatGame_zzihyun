using System;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Scenes;
using UnityEngine;
using UnityEngine.UI;

namespace CatGames.CatVillage.UI
{
    /// <summary>타이틀 화면. 화면을 탭하면 게임 씬으로 넘어간다.</summary>
    public sealed class TitleScreen : MonoBehaviour
    {
        [SerializeField] private Button _startButton;

        private bool _isStarting;

        private void Awake()
        {
            GameServices.EnsureRegistered();
        }

        private void OnEnable()
        {
            _startButton.onClick.AddListener(OnStartButtonClicked);
        }

        private void OnDisable()
        {
            _startButton.onClick.RemoveListener(OnStartButtonClicked);
        }

        private async void OnStartButtonClicked()
        {
            if (_isStarting)
            {
                return;
            }

            _isStarting = true;
            try
            {
                await Services.Get<ISceneFlow>().LoadAsync(SceneNames.Game);
            }
            catch (Exception exception)
            {
                _isStarting = false;
                CatLog.Exception(exception, this);
            }
        }
    }
}
