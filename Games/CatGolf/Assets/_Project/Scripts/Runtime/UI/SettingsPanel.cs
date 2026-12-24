using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using CatGames.CatGolf.Audio;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Settings;
using CatGames.Haptics;

namespace CatGames.CatGolf.UI
{
    /// <summary>설정 창 (허브 §11). 타이틀과 일시정지가 같은 것을 쓴다. 바꾸면 곧바로 먹고, 소리와 진동은 그 자리에서 한 번 들려 준다.</summary>
    public sealed class SettingsPanel : MonoBehaviour
    {
        private const string Korean = "ko";
        private const string English = "en";

        [SerializeField] private WindowMotion _window;
        [SerializeField] private Button _close;
        [SerializeField] private SoundSetAsset _sounds;

        [Header("Rows")]
        [SerializeField] private ChoiceButton _korean;
        [SerializeField] private ChoiceButton _english;
        [SerializeField] private Slider _music;
        [SerializeField] private Slider _effects;
        [SerializeField] private SettingSwitch _vibration;
        [SerializeField] private SettingSwitch _calm;
        [SerializeField] private SettingSwitch _leftHand;
        [SerializeField] private SettingSwitch _pullForward;
        [SerializeField] private SettingSwitch _autoSlow;
        [SerializeField] private SettingSwitch _slower;
        [SerializeField] private SettingSwitch _ghost;

        private DeviceSettings _device;
        private GolfSettings _golf;

        /// <summary>닫기를 눌렀다.</summary>
        public event Action Closed;

        public WindowMotion Window => _window;

        private void OnEnable()
        {
            _device = Services.Get<DeviceSettings>();
            _golf = Services.Get<GolfSettings>();
            ShowValues();
            _close.onClick.AddListener(OnCloseClicked);
            _korean.Pressed += OnLanguagePressed;
            _english.Pressed += OnLanguagePressed;
            _music.onValueChanged.AddListener(OnMusicChanged);
            _effects.onValueChanged.AddListener(OnEffectsChanged);
            _vibration.Changed += OnVibrationChanged;
            _calm.Changed += _device.SetReduceShake;
            _leftHand.Changed += _device.SetLeftHanded;
            _pullForward.Changed += _golf.SetPullForward;
            _autoSlow.Changed += _golf.SetAutoSlow;
            _slower.Changed += _golf.SetSlower;
            _ghost.Changed += _golf.SetGhost;
        }

        private void OnDisable()
        {
            _close.onClick.RemoveListener(OnCloseClicked);
            _korean.Pressed -= OnLanguagePressed;
            _english.Pressed -= OnLanguagePressed;
            _music.onValueChanged.RemoveListener(OnMusicChanged);
            _effects.onValueChanged.RemoveListener(OnEffectsChanged);
            _vibration.Changed -= OnVibrationChanged;
            _calm.Changed -= _device.SetReduceShake;
            _leftHand.Changed -= _device.SetLeftHanded;
            _pullForward.Changed -= _golf.SetPullForward;
            _autoSlow.Changed -= _golf.SetAutoSlow;
            _slower.Changed -= _golf.SetSlower;
            _ghost.Changed -= _golf.SetGhost;
        }

        private void ShowValues()
        {
            ShowLanguage(LocalizationSettings.SelectedLocale);
            _music.SetValueWithoutNotify(Mathf.Round(_device.MusicVolume * _music.maxValue));
            _effects.SetValueWithoutNotify(Mathf.Round(_device.SfxVolume * _effects.maxValue));
            _vibration.Show(_device.IsVibrationOn);
            _calm.Show(_device.IsReduceShakeOn);
            _leftHand.Show(_device.IsLeftHanded);
            _pullForward.Show(_golf.IsPullForward);
            _autoSlow.Show(_golf.IsAutoSlowOn);
            _slower.Show(_golf.IsSlowerOn);
            _ghost.Show(_golf.IsGhostOn);
        }

        private void ShowLanguage(Locale locale)
        {
            bool isKorean = locale.Identifier.Code == Korean;
            _korean.SetChosen(isKorean);
            _english.SetChosen(!isKorean);
        }

        private void OnLanguagePressed(ChoiceButton button)
        {
            string code = button == _korean ? Korean : English;
            Locale locale = LocalizationSettings.AvailableLocales.GetLocale(code);
            LocalizationSettings.SelectedLocale = locale;
            _device.SetLanguageCode(code);
            ShowLanguage(locale);
        }

        // 손잡이는 열 칸이라 칸을 넘을 때만 저장한다. 음악은 나고 있는 곡이 바로 달라진다.
        private void OnMusicChanged(float step)
        {
            _device.SetMusicVolume(step / _music.maxValue);
        }

        private void OnEffectsChanged(float step)
        {
            _device.SetSfxVolume(step / _effects.maxValue);
            Services.Get<SoundPlayer>().Play(_sounds.Get(GolfSoundId.TapMid));
        }

        private void OnVibrationChanged(bool isOn)
        {
            _device.SetVibration(isOn);
            if (isOn) Services.Get<IHaptics>().Play(HapticKind.Medium);
        }

        private void OnCloseClicked()
        {
            Closed?.Invoke();
        }
    }
}
