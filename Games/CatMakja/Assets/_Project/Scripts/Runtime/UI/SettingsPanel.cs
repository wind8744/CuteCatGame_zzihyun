using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.Core;
using CatGames.Core.Settings;
using CatGames.Haptics;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 설정 화면 (M1 S5). 타이틀과 일시정지가 같은 것을 쓴다. 값은 기기 설정(DeviceSettings)이 바로 저장하고, 언어는 LanguagePicker 가 맡는다.
    /// 연습 다시 보기, 털 바꾸기, 크레딧은 타이틀에서만 보인다: 하던 경기를 버리게 된다.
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

        // 타이틀의 씬에만 있다
        [SerializeField] private Button _practiceButton;
        [SerializeField] private Button _furButton;
        [SerializeField] private Button _creditsButton;

        private DeviceSettings _settings;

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
