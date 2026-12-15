using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Core;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Scenes;

namespace CatGames.CatMakja.UI
{
    /// <summary>타이틀 화면: 로고(한국어)나 이름(그 밖의 언어), 고양이들, 시작, 언어, 음악. 글자는 씬의 LocalizeStringEvent 가 표에서 채운다.</summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class TitleScreen : MonoBehaviour
    {
        // 라벨과 글꼴 컴포넌트(순서 0)보다 먼저 깨어나 서비스와 언어를 올린다.
        private const int ExecutionOrder = -100;

        [SerializeField] private Button _startButton;
        [SerializeField] private AudioSetAsset _audio;

        // 로고 그림은 한국어 이름이다. 다른 언어는 이름을 글자로 적는다.
        [SerializeField] private GameObject _logo;
        [SerializeField] private GameObject _nameLabel;
        [SerializeField] private string _logoLocaleCode = "ko";

        private ISceneFlow _sceneFlow;
        private ConfirmKey _confirm;
        private bool _isStarting;

        private void Awake()
        {
            GameServices.EnsureRegistered();
            GameServices.EnsureLanguage();
            _sceneFlow = Services.Get<ISceneFlow>();
            _confirm = new ConfirmKey();
        }

        private void OnEnable()
        {
            _startButton.onClick.AddListener(OnStartButtonClicked);
            _confirm.Pressed += OnStartButtonClicked;
            _confirm.Enable();
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            OnLocaleChanged(LocalizationSettings.SelectedLocale);
        }

        private void Start()
        {
            SoundPlayer player = GameAudio.EnsureStarted();
            player.PlayMusic(_audio.TitleMusic, _audio.MusicVolume, true, _audio.MusicFadeSeconds);
        }

        private void OnDisable()
        {
            _startButton.onClick.RemoveListener(OnStartButtonClicked);
            _confirm.Pressed -= OnStartButtonClicked;
            _confirm.Disable();
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        private void OnDestroy()
        {
            _confirm?.Dispose();
        }

        private void OnLocaleChanged(Locale locale)
        {
            bool hasLogo = locale != null && locale.Identifier.Code == _logoLocaleCode;
            _logo.SetActive(hasLogo);
            _nameLabel.SetActive(!hasLogo);
        }

        private async void OnStartButtonClicked()
        {
            if (_isStarting) return;
            _isStarting = true;
            try
            {
                await _sceneFlow.LoadAsync(SceneNames.Game);
            }
            catch (Exception exception)
            {
                _isStarting = false;
                CatLog.Exception(exception);
            }
        }
    }
}
