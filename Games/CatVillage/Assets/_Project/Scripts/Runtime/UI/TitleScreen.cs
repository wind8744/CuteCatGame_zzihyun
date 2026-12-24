using System;
using System.Threading;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using CatGames.CatVillage.Audio;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using TMPro;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 타이틀 화면. 저장이 있으면 Continue 와 New Game, 없으면 Start 하나를 보여 준다. 톱니를 누르면 설정 창이 뜬다.
    /// 새 게임은 (저장이 있으면 확인한 뒤) 털 고르기를 띄우고, 고른 털을 NewGameChoice 로 Game 에 넘긴다.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class TitleScreen : MonoBehaviour
    {
        // 씬의 다른 컴포넌트(순서 0)보다 먼저 깨어나 서비스와 언어를 올린다. 순서는 서비스 등록에만 쓴다.
        private const int ExecutionOrder = -100;

        [SerializeField] private Button _continueButton;
        [SerializeField] private Button _newGameButton;
        [SerializeField] private TMP_Text _newGameLabel;
        [SerializeField] private ModalPanel _confirm;
        [SerializeField] private FurPickerPanel _furPicker;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private SettingsPanel _settingsPanel;

        private SaveSystem _saves;
        private EventBus _bus;
        private ISceneFlow _sceneFlow;
        private bool _isStarting;

        private void Awake()
        {
            GameServices.EnsureRegistered();
            GameServices.EnsureLanguage();
            GameAudio.EnsureStarted();
            _saves = Services.Get<SaveSystem>();
            _bus = Services.Get<EventBus>();
            _sceneFlow = Services.Get<ISceneFlow>();
        }

        private void OnEnable()
        {
            _continueButton.onClick.AddListener(OnContinueButtonClicked);
            _newGameButton.onClick.AddListener(OnNewGameButtonClicked);
            _settingsButton.onClick.AddListener(OnSettingsButtonClicked);
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        }

        private void Start()
        {
            // 씬에는 저장이 없을 때의 모습(Continue 꺼짐, "Start")으로 저장돼 있다. 저장이 있을 때만 바꾼다.
            _continueButton.gameObject.SetActive(_saves.HasSave);
            RefreshNewGameLabel();
        }

        private void OnDisable()
        {
            _continueButton.onClick.RemoveListener(OnContinueButtonClicked);
            _newGameButton.onClick.RemoveListener(OnNewGameButtonClicked);
            _settingsButton.onClick.RemoveListener(OnSettingsButtonClicked);
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        private void OnLocaleChanged(Locale locale)
        {
            RefreshNewGameLabel();
        }

        // 이 라벨의 주인은 TitleScreen 이다 (씬의 글자는 견본이고 바인딩이 없다). 글자는 표에서 그때그때 꺼내고 담아 두지 않는다.
        private void RefreshNewGameLabel()
        {
            _newGameLabel.text = GameText.Get(GameText.CurrentTable(), _saves.HasSave ? TextKeys.TitleNewGame : TextKeys.TitleStart);
        }

        // 창은 Blocker 로 Continue 와 새 게임 버튼을 가린다. 게임으로 넘어가는 중에는 열지 않는다.
        private void OnSettingsButtonClicked()
        {
            if (_isStarting)
            {
                return;
            }

            _settingsPanel.Open();
        }

        private async void OnContinueButtonClicked()
        {
            if (_isStarting)
            {
                return;
            }

            _isStarting = true;
            try
            {
                _bus.Publish(new GameStarting());
                await _sceneFlow.LoadAsync(SceneNames.Game);
            }
            catch (Exception exception)
            {
                _isStarting = false;
                CatLog.Exception(exception, this);
            }
        }

        private async void OnNewGameButtonClicked()
        {
            if (_isStarting)
            {
                return;
            }

            // 파괴된 뒤에는 읽을 수 없으므로 첫 await 전에 지역 변수에 담는다.
            CancellationToken token = destroyCancellationToken;
            _isStarting = true;
            try
            {
                if (_saves.HasSave && !await _confirm.ShowAsync(token))
                {
                    _isStarting = false;
                    return;
                }

                // Back 이면 아무것도 비우지 않고 타이틀에 남는다.
                string furId = await _furPicker.PickAsync(token);
                if (furId == null)
                {
                    _isStarting = false;
                    return;
                }

                // 메모리의 섹션만 비운다. 디스크의 이전 파일은 새 게임의 첫 저장 때 백업으로 밀린다.
                // 앞 판이 Title 로 오며 남긴 "그동안"의 날은 그 판의 clock 섹션에 들어 있어 여기서 함께 비워진다 (M11).
                _saves.Clear();
                Services.Unregister<NewGameChoice>();
                Services.Register(new NewGameChoice(furId));
                _bus.Publish(new GameStarting());
                await _sceneFlow.LoadAsync(SceneNames.Game);
            }
            catch (OperationCanceledException)
            {
                // 확인을 기다리는 동안 씬이 내려갔다. 할 일이 없다.
            }
            catch (Exception exception)
            {
                // Game 을 열지 못했으면 고른 털을 남기지 않는다. 남으면 다음에 이어하기로 연 게임이 그 털을 새 게임의 고르기로 읽는다.
                Services.Unregister<NewGameChoice>();
                _isStarting = false;
                CatLog.Exception(exception, this);
            }
        }
    }
}
