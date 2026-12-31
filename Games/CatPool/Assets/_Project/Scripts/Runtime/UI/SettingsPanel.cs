using System;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using CatGames.CatPool.Audio;
using CatGames.CatPool.Core;
using CatGames.CatPool.Proto;
using CatGames.Core;
using CatGames.Core.Audio;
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
        private SoundPlayer _player;
        private SoundCue _sample;

        /// <summary>돌아가기를 눌렀다.</summary>
        public event Action Left;

        /// <summary>크레딧과 라이선스를 보겠다.</summary>
        public event Action CreditsAsked;

        private void Awake()
        {
            _back.onClick.AddListener(() => Left?.Invoke());
            _credits.onClick.AddListener(() => CreditsAsked?.Invoke());
            _korean.Pressed += () => Speak(GameText.Korean);
            _english.Pressed += () => Speak(GameText.English);
            _music.Changed += volume => Keep(() => _device.SetMusicVolume(volume));
            _effects.Changed += OnEffectsChanged;
            _vibration.Changed += OnVibrationChanged;
            _calm.Changed += isOn => Keep(() => _device.SetReduceShake(isOn));
            _leftHand.Changed += isOn => Keep(() => _device.SetLeftHanded(isOn));
            _fineAim.Changed += isOn => Keep(() => _pool.SetFineAim(isOn));
            _alwaysFast.Changed += isOn => Keep(() => _pool.SetAlwaysFast(isOn));
        }

        private void OnDestroy()
        {
            // 코드로 만든 소리는 씬과 함께 사라지지 않는다
            if (_sample == null) return;
            if (_player != null) _player.StopAllSounds();
            Destroy(_sample.GetClip(0));
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (!isPaused && _pool != null) _unsaved.SetActive(_pool.CannotSave());
        }

        public void Open()
        {
            Prepare();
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

        // 한 번도 열지 않는 사람이 더 많다: 소리는 처음 열 때 만든다
        private void Prepare()
        {
            if (_sample != null) return;
            _device = Services.Get<DeviceSettings>();
            _pool = Services.Get<PoolSettings>();
            _player = GameAudio.EnsureStarted();
            _sample = ToneKit.Ball();
            _player.Prepare(_sample);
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

        private void OnEffectsChanged(float volume)
        {
            Keep(() => _device.SetSfxVolume(volume));
            _player.Play(_sample);
        }

        private void OnVibrationChanged(bool isOn)
        {
            Keep(() => _device.SetVibration(isOn));
            if (isOn) Services.Get<IHaptics>().Play(HapticKind.Medium);
        }
    }
}
