using System;
using System.Threading;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.Core.Settings;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Haptics;
using CatGames.UI;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 설정 창. 언어 버튼 둘, 조작 손 버튼 둘(오른손·왼손, M10d R2 좌우 반전), 음악과 효과음의 음량 줄(M10e S4), 진동 줄(M10e S8), Close 다. Game 의 창에는 맨 아래에 안내 스위치 (M10f S7) 와 "타이틀로" 버튼이 더 있다 (M10d R4).
    /// 타이틀로는 확인 창으로 한 번 묻고, 예면 창을 닫으며 ShowAsync 가 true 를 돌려준다. 저장과 씬 전환은 창을 띄운 쪽(DayCycle)이 한다. 아니오면 창은 그대로 떠 있다.
    /// 조작 손 버튼은 기기 설정에 저장하고 버스에 HandednessChanged 를 낸다 (Game 의 HUD 가 그 자리에서 배치를 바꾼다). 고른 칸은 기기 설정에서 읽어 칠한다. 언어 버튼은 먼저 기기 설정에 고른 언어를 저장하고, 그다음 패키지의 SelectedLocale 에 대입한다
    /// (런타임에서 그 대입은 이 파일 하나다). 화면은 같은 프레임에 새 언어로 바뀌고 창은 열린 채다.
    /// 음량은 한 칸 바뀔 때마다 기기 설정에 저장하고 버스에 VolumeChanged 를 낸다. 소리 재생기가 매 프레임 그 값을 따르고, 고른 크기는 소리 쪽이 들려준다 (여기서 재생기를 부르지 않는다).
    /// 진동을 못 내는 기기(iPad)에서는 진동 줄이 없다 (IHaptics.IsSupported): 두 열 사이의 선이 그 줄만큼 짧아지고 Title 의 창은 그 줄만큼 낮아진다. Game 의 창은 왼쪽의 안내와 타이틀로가 그 줄에 남아 높이도 자리도 그대로다.
    /// 안내 스위치만은 기기가 아니라 저장마다의 값이다: 누르면 버스로 청하고 (GuideSwitchRequested), 켜졌는지는 주인이 알려 준 대로 (GuideSwitched) 보인다.
    /// 고른 칸은 SelectedLocale 에서 읽어 칠한다 (이 컴포넌트는 언어를 따로 기억하지 않는다).
    /// Game 에서는 DayCycle 이 ShowAsync 로 띄우고 (시계가 멈춘 독점 흐름), Title 에서는 TitleScreen 이 Open 으로 연다.
    /// </summary>
    public sealed class SettingsPanel : MonoBehaviour
    {
        // 조작 손 버튼의 순서: 0 오른손, 1 왼손.
        private const int LeftHandIndex = 1;

        [SerializeField] private GameObject _content;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Button[] _languageButtons;
        [SerializeField] private string[] _localeCodes;
        [SerializeField] private Image[] _languageMarks;
        [Tooltip("Right-handed then left-handed.")]
        [SerializeField] private Button[] _handButtons = new Button[0];
        [SerializeField] private Image[] _handMarks = new Image[0];
        [SerializeField] private SettingVolume _music;
        [SerializeField] private SettingVolume _sfx;
        [SerializeField] private SettingToggle _vibration;
        [Tooltip("Optional. Game only: turns the guide of this save on and off.")]
        [SerializeField] private SettingToggle _guide;

        [Header("Devices without vibration")]
        [Tooltip("They lose this much height with the row: the divider between the columns, and in Title also the window and its shadow. All hang from the top.")]
        [SerializeField] private RectTransform[] _vibrationFrames = new RectTransform[0];
        [SerializeField] private float _vibrationRowHeight;
        [SerializeField] private SafeAreaFitter _fitter;

        [Header("Back to title")]
        [Tooltip("Optional. Game only: asks once, then closes the window and makes ShowAsync return true.")]
        [SerializeField] private Button _titleButton;
        [SerializeField] private ModalPanel _titleConfirm;
        [SerializeField] private Color _plateColor = new Color32(255, 250, 240, 255);
        [SerializeField] private Color _pickedColor = new Color32(184, 230, 196, 255);

        private EventBus _bus;
        private UnityAction[] _languageActions;
        private UnityAction[] _handActions;
        private bool _isOpen;
        private bool _isTitleRequested;
        private bool _leavesToTitle;
        private bool _isVibrationHidden;

        /// <summary>창이 떠 있으면 true.</summary>
        public bool IsOpen => _isOpen;

        private void Awake()
        {
            int count = _languageButtons.Length;
            _languageActions = new UnityAction[count];
            for (int i = 0; i < count; i++)
            {
                // 핸들러는 여기서 한 번만 만든다. 람다가 루프 변수가 아니라 이 버튼의 번호를 잡게 지역 변수에 담는다.
                int index = i;
                _languageActions[i] = () => OnLanguageButtonClicked(index);
            }

            _handActions = new UnityAction[_handButtons.Length];
            for (int i = 0; i < _handButtons.Length; i++)
            {
                bool isLeft = i == LeftHandIndex;
                _handActions[i] = () => OnHandButtonClicked(isLeft);
            }

            // Title 의 창에는 안내가 없고, 게임의 버스가 있어야 할 까닭도 없다.
            if (_guide != null)
            {
                _bus = Services.Get<EventBus>();
            }
        }

        private void OnEnable()
        {
            _closeButton.onClick.AddListener(OnCloseButtonClicked);
            for (int i = 0; i < _languageButtons.Length; i++)
            {
                _languageButtons[i].onClick.AddListener(_languageActions[i]);
            }

            for (int i = 0; i < _handButtons.Length; i++)
            {
                _handButtons[i].onClick.AddListener(_handActions[i]);
            }

            _music.Changed += OnMusicVolumeChanged;
            _sfx.Changed += OnSfxVolumeChanged;
            _vibration.Changed += OnVibrationChanged;
            if (_guide != null)
            {
                _guide.Changed += OnGuideChanged;
                _bus.Subscribe<GuideSwitched>(OnGuideSwitched);
            }

            if (_titleButton != null)
            {
                _titleButton.onClick.AddListener(OnTitleButtonClicked);
            }

            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        }

        private void OnDisable()
        {
            _closeButton.onClick.RemoveListener(OnCloseButtonClicked);
            for (int i = 0; i < _languageButtons.Length; i++)
            {
                _languageButtons[i].onClick.RemoveListener(_languageActions[i]);
            }

            for (int i = 0; i < _handButtons.Length; i++)
            {
                _handButtons[i].onClick.RemoveListener(_handActions[i]);
            }

            _music.Changed -= OnMusicVolumeChanged;
            _sfx.Changed -= OnSfxVolumeChanged;
            _vibration.Changed -= OnVibrationChanged;
            if (_guide != null)
            {
                _guide.Changed -= OnGuideChanged;
                _bus.Unsubscribe<GuideSwitched>(OnGuideSwitched);
            }

            if (_titleButton != null)
            {
                _titleButton.onClick.RemoveListener(OnTitleButtonClicked);
            }

            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        /// <summary>창을 켜고 지금 언어의 칸을 칠한다. 이미 떠 있으면 아무것도 하지 않는다.</summary>
        public void Open()
        {
            if (_isOpen)
            {
                return;
            }

            _isOpen = true;
            _leavesToTitle = false;
            _isTitleRequested = false;
            FitVibrationRow();
            _content.SetActive(true);
            WindowAnnouncer.Opened();
            RefreshMarks();
            ShowFeedback();
        }

        /// <summary>창을 끈다. 떠 있지 않으면 아무것도 하지 않는다.</summary>
        public void Close()
        {
            if (!_isOpen)
            {
                return;
            }

            _isOpen = false;
            _content.SetActive(false);
            WindowAnnouncer.Closed();
        }

        /// <summary>
        /// 창을 띄우고 닫힐 때까지 기다린다. 타이틀로를 확인하고 닫혔으면 true, Close 로 닫혔으면 false.
        /// 타이틀로를 누르면 이 흐름 안에서 확인 창을 띄워 기다린다 (창은 그동안 그 밑에 떠 있다).
        /// 이미 떠 있으면 InvalidOperationException, 취소되면 OperationCanceledException 이다. 어느 경우든 끝나면 창을 끈다.
        /// </summary>
        public async Awaitable<bool> ShowAsync(CancellationToken cancellationToken)
        {
            if (_isOpen)
            {
                throw new InvalidOperationException("설정 창이 이미 떠 있다: " + name);
            }

            Open();
            try
            {
                while (_isOpen)
                {
                    if (_isTitleRequested)
                    {
                        _isTitleRequested = false;
                        if (await _titleConfirm.ShowAsync(cancellationToken) && _isOpen)
                        {
                            _leavesToTitle = true;
                            Close();
                        }

                        continue;
                    }

                    await Awaitable.NextFrameAsync(cancellationToken);
                }

                return _leavesToTitle;
            }
            finally
            {
                if (this != null)
                {
                    Close();
                }
            }
        }

        // 지금 언어의 칸만 고른 색이다. 코드가 같으면 같은 칸이다.
        private void RefreshMarks()
        {
            Locale selected = LocalizationSettings.SelectedLocale;
            string code = selected != null ? selected.Identifier.Code : string.Empty;
            for (int i = 0; i < _languageMarks.Length; i++)
            {
                _languageMarks[i].color = _localeCodes[i] == code ? _pickedColor : _plateColor;
            }

            bool isLeftHanded = Services.TryGet(out DeviceSettings settings) && settings.IsLeftHanded;
            for (int i = 0; i < _handMarks.Length; i++)
            {
                _handMarks[i].color = (i == LeftHandIndex) == isLeftHanded ? _pickedColor : _plateColor;
            }
        }

        private void ShowFeedback()
        {
            if (Services.TryGet(out DeviceSettings settings))
            {
                _music.Show(settings.MusicVolume);
                _sfx.Show(settings.SfxVolume);
                _vibration.Show(settings.IsVibrationOn);
            }
        }

        // 눌러도 아무 일이 없는 줄을 두지 않는다 (냥막자와 같다). 열 때마다 보고, 바뀐 때만 고친다.
        private void FitVibrationRow()
        {
            bool isHidden = !Services.Get<IHaptics>().IsSupported;
            if (isHidden == _isVibrationHidden)
            {
                return;
            }

            _isVibrationHidden = isHidden;
            _vibration.gameObject.SetActive(!isHidden);
            if (_vibrationFrames.Length > 0)
            {
                _fitter.Rebase(ResizeFrames);
            }
        }

        private void ResizeFrames()
        {
            var change = new Vector2(0f, _isVibrationHidden ? -_vibrationRowHeight : _vibrationRowHeight);
            for (int i = 0; i < _vibrationFrames.Length; i++)
            {
                _vibrationFrames[i].sizeDelta += change;
            }
        }

        private void OnMusicVolumeChanged(float volume)
        {
            Services.Get<DeviceSettings>().SetMusicVolume(volume);
            PublishVolume(VolumeKind.Music, volume);
        }

        private void OnSfxVolumeChanged(float volume)
        {
            Services.Get<DeviceSettings>().SetSfxVolume(volume);
            PublishVolume(VolumeKind.Sfx, volume);
        }

        private static void PublishVolume(VolumeKind kind, float volume)
        {
            if (Services.TryGet(out EventBus bus))
            {
                bus.Publish(new VolumeChanged(kind, volume));
            }
        }

        // 켜는 순간 한 번 울려 어떤 것인지 알린다. 이 게임이 좋은 일에 실제로 쓰는 진동이다 (냥막자의 것은 여기서 나지 않는 세기다)
        private void OnVibrationChanged(bool isOn)
        {
            Services.Get<DeviceSettings>().SetVibration(isOn);
            if (isOn)
            {
                Services.Get<IHaptics>().Play(HapticKind.Success);
            }
        }

        private void OnGuideChanged(bool isOn)
        {
            _bus.Publish(new GuideSwitchRequested(isOn));
        }

        private void OnGuideSwitched(GuideSwitched message)
        {
            _guide.Show(message.IsOn);
        }

        // 저장이 먼저다 (언어와 같은 까닭). 그다음 HUD 에 알린다.
        private void OnHandButtonClicked(bool isLeftHanded)
        {
            if (!_isOpen)
            {
                return;
            }

            Services.Get<DeviceSettings>().SetLeftHanded(isLeftHanded);
            if (Services.TryGet(out EventBus bus))
            {
                bus.Publish(new HandednessChanged(isLeftHanded));
            }

            RefreshMarks();
        }

        private void OnLocaleChanged(Locale locale)
        {
            RefreshMarks();
        }

        // 저장이 먼저다: 대입하면 화면이 바뀌는 그 자리에서 구독자들이 돌고, 그 사이에 문제가 생겨도 고른 언어는 남아야 한다.
        // 같은 언어를 다시 눌러도 저장한다 ("이 언어로 고정"). 패키지는 같은 언어의 대입을 무시한다.
        private void OnLanguageButtonClicked(int index)
        {
            if (!_isOpen)
            {
                return;
            }

            string code = _localeCodes[index];
            Locale locale = LocalizationSettings.AvailableLocales.GetLocale(code);
            if (locale == null)
            {
                CatLog.Error("[Settings] LocaleMissing: 그 언어의 Locale 이 없다: " + code, this);
                return;
            }

            Services.Get<DeviceSettings>().SetLanguageCode(code);
            LocalizationSettings.SelectedLocale = locale;
        }

        private void OnCloseButtonClicked()
        {
            Close();
        }

        // 확인은 ShowAsync 의 흐름이 묻는다 (확인 창은 이 창 위에 떠 그 막이 이 창의 버튼을 가린다). 아니오면 이 창으로 돌아온다.
        // ShowAsync 로 띄운 창(Game)에만 이 버튼이 있다.
        private void OnTitleButtonClicked()
        {
            if (!_isOpen)
            {
                return;
            }

            _isTitleRequested = true;
        }
    }
}
