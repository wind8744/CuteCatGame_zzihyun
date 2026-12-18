using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.Core;
using CatGames.Core.Settings;
using CatGames.Haptics;
using CatGames.UI;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 설정 화면 (M1 S5). 타이틀과 일시정지가 같은 것을 쓴다. 값은 기기 설정(DeviceSettings)이 바로 저장하고, 언어는 LanguagePicker 가 맡는다.
    /// 연습 다시 보기, 털 바꾸기, 크레딧은 타이틀에서만 보인다: 하던 경기를 버리게 된다.
    /// 진동이 없는 기기에서는 진동의 줄이 없다 (IHaptics.IsSupported).
    /// </summary>
    public sealed class SettingsPanel : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private SettingVolume _music;
        [SerializeField] private SettingVolume _sfx;
        [SerializeField] private SettingToggle _leftHanded;
        [SerializeField] private SettingToggle _vibration;
        [SerializeField] private SettingToggle _reduceShake;
        [SerializeField] private SettingToggle _aimAssist;
        [SerializeField] private Button _closeButton;

        // 진동이 없는 기기(iPad)에서는 진동의 줄을 빼고 카드를 그만큼 줄인다: 그 줄보다 위의 것과 아래의 것, 한 줄의 높이
        [SerializeField] private SafeAreaFitter _fitter;
        [SerializeField] private RectTransform _card;
        [SerializeField] private RectTransform[] _aboveVibration = Array.Empty<RectTransform>();
        [SerializeField] private RectTransform[] _belowVibration = Array.Empty<RectTransform>();
        [SerializeField] private float _rowStep = 158f;

        // 타이틀의 씬에만 있다
        [SerializeField] private Button _practiceButton;
        [SerializeField] private Button _furButton;
        [SerializeField] private Button _creditsButton;

        private DeviceSettings _settings;
        private Action _onRebasing;
        private bool _isVibrationHidden;
        private float _shift;

        public event Action Closed;
        public event Action PracticeRequested;
        public event Action FurRequested;
        public event Action CreditsRequested;

        public bool IsOpen => _content.activeSelf;

        private void Awake()
        {
            _settings = Services.Get<DeviceSettings>();
        }

        private void OnEnable()
        {
            _music.Changed += OnMusicChanged;
            _sfx.Changed += OnSfxChanged;
            _leftHanded.Changed += OnLeftHandedChanged;
            _vibration.Changed += OnVibrationChanged;
            _reduceShake.Changed += OnReduceShakeChanged;
            _aimAssist.Changed += OnAimAssistChanged;
            _closeButton.onClick.AddListener(Close);
            if (_practiceButton != null) _practiceButton.onClick.AddListener(OnPracticeButtonClicked);
            if (_furButton != null) _furButton.onClick.AddListener(OnFurButtonClicked);
            if (_creditsButton != null) _creditsButton.onClick.AddListener(OnCreditsButtonClicked);
        }

        private void OnDisable()
        {
            _music.Changed -= OnMusicChanged;
            _sfx.Changed -= OnSfxChanged;
            _leftHanded.Changed -= OnLeftHandedChanged;
            _vibration.Changed -= OnVibrationChanged;
            _reduceShake.Changed -= OnReduceShakeChanged;
            _aimAssist.Changed -= OnAimAssistChanged;
            _closeButton.onClick.RemoveListener(Close);
            if (_practiceButton != null) _practiceButton.onClick.RemoveListener(OnPracticeButtonClicked);
            if (_furButton != null) _furButton.onClick.RemoveListener(OnFurButtonClicked);
            if (_creditsButton != null) _creditsButton.onClick.RemoveListener(OnCreditsButtonClicked);
        }

        public void Open()
        {
            FitHaptics();
            _content.SetActive(true);
            _music.Show(_settings.MusicVolume);
            _sfx.Show(_settings.SfxVolume);
            _leftHanded.Show(_settings.IsLeftHanded);
            _vibration.Show(_settings.IsVibrationOn);
            _reduceShake.Show(_settings.IsReduceShakeOn);
            _aimAssist.Show(_settings.IsAimAssistOn);
        }

        /// <summary>닫는다. 이미 닫혀 있으면 아무 일도 없다.</summary>
        public void Close()
        {
            if (!IsOpen) return;
            _content.SetActive(false);
            Closed?.Invoke();
        }

        // 켜도 아무 일이 없는 단추를 두지 않는다. 열 때마다 본다: 진동의 구현은 실행 중에 바뀌지 않지만, 한 번 읽어 두는 것보다 틀릴 일이 없다.
        private void FitHaptics()
        {
            bool isHidden = !Services.Get<IHaptics>().IsSupported;
            if (isHidden == _isVibrationHidden) return;
            _isVibrationHidden = isHidden;
            _vibration.gameObject.SetActive(!isHidden);
            _shift = (isHidden ? 0.5f : -0.5f) * _rowStep;
            _fitter.Rebase(_onRebasing ??= OnRebasing);
        }

        // 카드는 가운데를 두고 줄어든다: 위의 것은 반 줄 내려오고 아래의 것은 반 줄 올라간다
        private void OnRebasing()
        {
            var shift = new Vector2(0f, _shift);
            _card.sizeDelta -= shift * 2f;
            foreach (RectTransform above in _aboveVibration) above.anchoredPosition -= shift;
            foreach (RectTransform below in _belowVibration) below.anchoredPosition += shift;
        }

        private void OnMusicChanged(float volume)
        {
            _settings.SetMusicVolume(volume);
        }

        private void OnSfxChanged(float volume)
        {
            _settings.SetSfxVolume(volume);
        }

        private void OnLeftHandedChanged(bool isOn)
        {
            _settings.SetLeftHanded(isOn);
        }

        // 켜는 순간 한 번 울려 어떤 것인지 알린다
        private void OnVibrationChanged(bool isOn)
        {
            _settings.SetVibration(isOn);
            if (isOn) Services.Get<IHaptics>().Play(HapticKind.Medium);
        }

        private void OnReduceShakeChanged(bool isOn)
        {
            _settings.SetReduceShake(isOn);
        }

        private void OnAimAssistChanged(bool isOn)
        {
            _settings.SetAimAssist(isOn);
        }

        private void OnPracticeButtonClicked()
        {
            PracticeRequested?.Invoke();
        }

        private void OnFurButtonClicked()
        {
            FurRequested?.Invoke();
        }

        private void OnCreditsButtonClicked()
        {
            CreditsRequested?.Invoke();
        }
    }
}
