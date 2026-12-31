using System;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using CatGames.CatPool.Audio;
using CatGames.CatPool.Core;
using CatGames.Core;
using CatGames.Core.Settings;
using CatGames.Haptics;
using CatGames.UI;

namespace CatGames.CatPool.UI
{
    /// <summary>설정 (허브 §16). 바꾸면 곧바로 먹고 저장된다. 효과음과 진동은 그 자리에서 한 번 들려 준다. 쓰지 못하면 그렇다고 말한다.</summary>
    public sealed class SettingsPanel : MonoBehaviour
    {
        [SerializeField] private Button _back;
        [SerializeField] private Button _credits;
        [SerializeField] private GameObject _unsaved;
        [SerializeField] private SoundSetAsset _sounds;

        [Header("Rows")]
        [SerializeField] private ChoiceButton _korean;
        [SerializeField] private ChoiceButton _english;
        [SerializeField] private SettingVolume _music;
        [SerializeField] private SettingVolume _effects;
        [SerializeField] private SettingToggle _vibration;
        [SerializeField] private SettingToggle _calm;
        [SerializeField] private SettingToggle _leftHand;
        [SerializeField] private SettingToggle _fineAim;
        [SerializeField] private SettingToggle _alwaysFast;

        private DeviceSettings _device;
        private PoolSettings _pool;

        /// <summary>돌아가기를 눌렀다.</summary>
        public event Action Left;

        /// <summary>크레딧과 라이선스를 보겠다.</summary>
        public event Action CreditsAsked;

        private void OnEnable()
        {
            _back.onClick.AddListener(OnBackClicked);
            _credits.onClick.AddListener(OnCreditsClicked);
            _korean.Pressed += OnLanguagePressed;
            _english.Pressed += OnLanguagePressed;
            _music.Changed += OnMusicChanged;
            _effects.Changed += OnEffectsChanged;
            _vibration.Changed += OnVibrationChanged;
            _calm.Changed += OnCalmChanged;
            _leftHand.Changed += OnLeftHandChanged;
            _fineAim.Changed += OnFineAimChanged;
            _alwaysFast.Changed += OnAlwaysFastChanged;
        }

        private void OnDisable()
        {
            _back.onClick.RemoveListener(OnBackClicked);
            _credits.onClick.RemoveListener(OnCreditsClicked);
            _korean.Pressed -= OnLanguagePressed;
            _english.Pressed -= OnLanguagePressed;
            _music.Changed -= OnMusicChanged;
            _effects.Changed -= OnEffectsChanged;
            _vibration.Changed -= OnVibrationChanged;
            _calm.Changed -= OnCalmChanged;
            _leftHand.Changed -= OnLeftHandChanged;
            _fineAim.Changed -= OnFineAimChanged;
            _alwaysFast.Changed -= OnAlwaysFastChanged;
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (!isPaused && _pool != null) _unsaved.SetActive(_pool.CannotSave());
        }

        public void Open()
        {
            _device = Services.Get<DeviceSettings>();
            _pool = Services.Get<PoolSettings>();
            gameObject.SetActive(true);
            ShowLanguage();
            _music.Show(_device.MusicVolume);
            _effects.Show(_device.SfxVolume);
            _vibration.Show(_device.IsVibrationOn);
            _calm.Show(_device.IsReduceShakeOn);
            _leftHand.Show(_device.IsLeftHanded);
            _fineAim.Show(_pool.IsFineAimOn);
            _alwaysFast.Show(_pool.IsAlwaysFast);
            _unsaved.SetActive(_pool.CannotSave());
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        private void Keep(Action change)
        {
            change();
            _unsaved.SetActive(_pool.CannotSave());
        }

        private void ShowLanguage()
        {
            bool isKorean = LocalizationSettings.SelectedLocale.Identifier.Code == GameText.Korean;
            _korean.Show(isKorean);
            _english.Show(!isKorean);
        }

        private void Speak(string code)
        {
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(code);
            Keep(() => _device.SetLanguageCode(code));
            ShowLanguage();
        }

        private void OnBackClicked() => Left?.Invoke();

        private void OnCreditsClicked() => CreditsAsked?.Invoke();

        private void OnLanguagePressed(ChoiceButton language) => Speak(language == _korean ? GameText.Korean : GameText.English);

        private void OnMusicChanged(float volume) => Keep(() => _device.SetMusicVolume(volume));

        private void OnCalmChanged(bool isOn) => Keep(() => _device.SetReduceShake(isOn));

        private void OnLeftHandChanged(bool isOn) => Keep(() => _device.SetLeftHanded(isOn));

        private void OnFineAimChanged(bool isOn) => Keep(() => _pool.SetFineAim(isOn));

        private void OnAlwaysFastChanged(bool isOn) => Keep(() => _pool.SetAlwaysFast(isOn));

        private void OnEffectsChanged(float volume)
        {
            Keep(() => _device.SetSfxVolume(volume));
            _sounds.Play(PoolSoundId.BallMid);
        }

        private void OnVibrationChanged(bool isOn)
        {
            Keep(() => _device.SetVibration(isOn));
            if (isOn) Services.Get<IHaptics>().Play(HapticKind.Medium);
        }
    }
}
