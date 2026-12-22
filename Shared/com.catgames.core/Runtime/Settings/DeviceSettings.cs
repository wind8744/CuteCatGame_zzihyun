using System;
using UnityEngine;
using CatGames.Core.Save;

namespace CatGames.Core.Settings
{
    /// <summary>
    /// 기기 설정: 고른 언어, 좌우 반전(왼손 조작), 음악·효과음 음량, 진동, 화면 흔들림 줄이기, 조준 보정. 게임 저장과 다른 파일에 둔다 (ADR 0003):
    /// 타이틀 화면이 세이브를 읽기 전에 필요하고, 새 게임을 시작해도 남아야 하고, 설정만 있는 파일이 이어하기를 켜면 안 된다.
    /// 언어는 고르기 전에는 비어 있다 (그때까지는 매번 기기 언어를 따른다). 어느 값을 바꾸든 곧바로 저장한다.
    /// 모든 게임이 모든 값을 쓰지는 않는다. 쓰지 않는 값은 기본값 그대로 남는다.
    /// </summary>
    public sealed class DeviceSettings : ISaveable
    {
        /// <summary>저장 파일 안의 섹션 id.</summary>
        public const string SectionId = "settings";

        /// <summary>
        /// 섹션 형식의 지금 버전. 2 에서 좌우 반전이, 3 에서 음량 둘·진동·흔들림 줄이기·조준 보정이 더해졌다.
        /// 옛 버전의 섹션은 그 버전에 없던 값을 기본값으로 읽는다.
        /// </summary>
        public const int Version = 3;

        /// <summary>음악·효과음 음량의 기본값 (0..1).</summary>
        public const float DefaultVolume = 1f;

        /// <summary>진동의 기본값.</summary>
        public const bool DefaultVibration = true;

        /// <summary>화면 흔들림 줄이기의 기본값.</summary>
        public const bool DefaultReduceShake = false;

        /// <summary>조준 보정의 기본값.</summary>
        public const bool DefaultAimAssist = true;

        private const int LeftHandedSinceVersion = 2;
        private const int FeelSinceVersion = 3;
        private const float MinVolume = 0f;
        private const float MaxVolume = 1f;

        private readonly SaveSystem _store;

        private string _languageCode;
        private bool _isLeftHanded;
        private float _musicVolume = DefaultVolume;
        private float _sfxVolume = DefaultVolume;
        private bool _isVibrationOn = DefaultVibration;
        private bool _isReduceShakeOn = DefaultReduceShake;
        private bool _isAimAssistOn = DefaultAimAssist;

        /// <summary>store 에 자신을 등록한다. 등록이 저장된 값을 복원한다. store 가 null 이면 ArgumentNullException.</summary>
        public DeviceSettings(SaveSystem store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _store.Register(this);
        }

        private DeviceSettings()
        {
        }

        /// <summary>Locale 의 코드 ("ko", "en"). 고른 적이 없으면 null.</summary>
        public string LanguageCode => _languageCode;

        /// <summary>왼손 조작(조작 뭉치를 좌우로 바꿈)이면 true. 기본은 오른손 조작이다.</summary>
        public bool IsLeftHanded => _isLeftHanded;

        /// <summary>음악 음량 (0..1). 기본 DefaultVolume.</summary>
        public float MusicVolume => _musicVolume;

        /// <summary>효과음 음량 (0..1). 기본 DefaultVolume.</summary>
        public float SfxVolume => _sfxVolume;

        /// <summary>진동(햅틱)을 쓰면 true. 기본 DefaultVibration.</summary>
        public bool IsVibrationOn => _isVibrationOn;

        /// <summary>화면 흔들림을 줄이면 true. 기본 DefaultReduceShake.</summary>
        public bool IsReduceShakeOn => _isReduceShakeOn;

        /// <summary>조준 보정을 쓰면 true. 기본 DefaultAimAssist.</summary>
        public bool IsAimAssistOn => _isAimAssistOn;

        /// <summary>저장 파일의 전체 경로. 파일 없이 메모리에만 있으면 null.</summary>
        public string FilePath => _store?.FilePath;

        /// <summary>섹션 id (ISaveable).</summary>
        public string SaveId => SectionId;

        /// <summary>섹션 버전 (ISaveable).</summary>
        public int SaveVersion => Version;

        /// <summary>파일 없이 메모리에만 두는 설정을 만든다 (데이터 루트가 없을 때). 값은 앱이 꺼지면 사라진다.</summary>
        public static DeviceSettings CreateVolatile()
        {
            return new DeviceSettings();
        }

        /// <summary>언어를 정하고 곧바로 저장한다. null 이나 빈 글자면 ArgumentException.</summary>
        public void SetLanguageCode(string languageCode)
        {
            if (string.IsNullOrEmpty(languageCode))
            {
                throw new ArgumentException("언어 코드가 비어 있다", nameof(languageCode));
            }

            _languageCode = languageCode;
            _store?.Save();
        }

        /// <summary>좌우 반전을 정하고 곧바로 저장한다. 같은 값이어도 저장한다.</summary>
        public void SetLeftHanded(bool isLeftHanded)
        {
            _isLeftHanded = isLeftHanded;
            _store?.Save();
        }

        /// <summary>
        /// 음악 음량을 정하고 곧바로 저장한다. 0..1 밖은 죄고, 숫자가 아니면(NaN) ArgumentException.
        /// 끌어서 바꾸는 매끄러운 막대는 끄는 동안 부르지 않고 손을 뗐을 때 한 번 부른다 (부를 때마다 파일을 쓴다). 단계가 몇 개뿐인 줄은 단계가 바뀔 때 부른다.
        /// </summary>
        public void SetMusicVolume(float volume)
        {
            _musicVolume = ClampVolume(volume);
            _store?.Save();
        }

        /// <summary>효과음 음량을 정하고 곧바로 저장한다. 규칙은 SetMusicVolume 과 같다.</summary>
        public void SetSfxVolume(float volume)
        {
            _sfxVolume = ClampVolume(volume);
            _store?.Save();
        }

        /// <summary>진동을 켜고 끄고 곧바로 저장한다.</summary>
        public void SetVibration(bool isOn)
        {
            _isVibrationOn = isOn;
            _store?.Save();
        }

        /// <summary>화면 흔들림 줄이기를 켜고 끄고 곧바로 저장한다.</summary>
        public void SetReduceShake(bool isOn)
        {
            _isReduceShakeOn = isOn;
            _store?.Save();
        }

        /// <summary>조준 보정을 켜고 끄고 곧바로 저장한다.</summary>
        public void SetAimAssist(bool isOn)
        {
            _isAimAssistOn = isOn;
            _store?.Save();
        }

        /// <summary>현재 상태를 JSON 으로 돌려준다 (ISaveable). 언어를 고른 적이 없으면 빈 글자를 담는다.</summary>
        public string CaptureState()
        {
            var data = new Data(
                _languageCode ?? string.Empty, _isLeftHanded, _musicVolume, _sfxVolume, _isVibrationOn, _isReduceShakeOn, _isAimAssistOn);
            return JsonUtility.ToJson(data);
        }

        /// <summary>
        /// 저장된 JSON 으로 되돌린다 (ISaveable). 먼저 전부 기본값으로 두고, 그 버전에 있던 값만 읽는다 (옛 섹션의 없는 값은 기본값이다).
        /// 읽을 수 없는 글자면 기본값으로 두고 던지지 않는다 (설정 하나 때문에 저장 파일이 손상으로 표시되지 않게).
        /// 더 새 버전의 섹션은 SaveSystem 이 여기까지 넘기지 않고 파일을 보존한다 (그래서 version 은 Version 이하만 온다).
        /// </summary>
        public void RestoreState(int version, string json)
        {
            ResetToDefaults();
            Data data;
            try
            {
                data = JsonUtility.FromJson<Data>(json);
            }
            catch (ArgumentException exception)
            {
                // 깨진 글자는 복구할 값이 없으므로 기록만 남기고 기본값(기기 언어)을 따른다.
                CatLog.Warn("[DeviceSettings] BrokenJson: 설정을 읽을 수 없다: " + exception.Message);
                return;
            }

            if (data == null)
            {
                return;
            }

            if (!string.IsNullOrEmpty(data.Language))
            {
                _languageCode = data.Language;
            }

            // 그 버전에 없던 값은 글자에 들어 있어도 읽지 않고 기본값으로 둔다.
            if (version >= LeftHandedSinceVersion)
            {
                _isLeftHanded = data.LeftHanded;
            }

            if (version >= FeelSinceVersion)
            {
                _musicVolume = SanitizeStoredVolume(data.MusicVolume);
                _sfxVolume = SanitizeStoredVolume(data.SfxVolume);
                _isVibrationOn = data.Vibration;
                _isReduceShakeOn = data.ReduceShake;
                _isAimAssistOn = data.AimAssist;
            }
        }

        private static float ClampVolume(float volume)
        {
            if (float.IsNaN(volume))
            {
                throw new ArgumentException("음량이 숫자가 아니다", nameof(volume));
            }

            return Mathf.Clamp(volume, MinVolume, MaxVolume);
        }

        // 손으로 고친 파일 같은 이상한 값은 던지지 않고 고친다: 숫자가 아니면 기본값, 범위 밖이면 죈다.
        private static float SanitizeStoredVolume(float volume)
        {
            return float.IsNaN(volume) ? DefaultVolume : Mathf.Clamp(volume, MinVolume, MaxVolume);
        }

        private void ResetToDefaults()
        {
            _languageCode = null;
            _isLeftHanded = false;
            _musicVolume = DefaultVolume;
            _sfxVolume = DefaultVolume;
            _isVibrationOn = DefaultVibration;
            _isReduceShakeOn = DefaultReduceShake;
            _isAimAssistOn = DefaultAimAssist;
        }

        // 필드 이름이 저장 파일의 키다. 바꾸지 않는다. 처음 값은 손으로 고쳐 키가 빠진 파일이 소리 0·진동 꺼짐으로 읽히지 않게 한다.
        [Serializable]
        private sealed class Data
        {
            [SerializeField] private string _language;
            [SerializeField] private bool _leftHanded;
            [SerializeField] private float _musicVolume = DefaultVolume;
            [SerializeField] private float _sfxVolume = DefaultVolume;
            [SerializeField] private bool _vibration = DefaultVibration;
            [SerializeField] private bool _reduceShake = DefaultReduceShake;
            [SerializeField] private bool _aimAssist = DefaultAimAssist;

            public Data()
            {
            }

            public Data(string language, bool leftHanded, float musicVolume, float sfxVolume, bool vibration, bool reduceShake, bool aimAssist)
            {
                _language = language;
                _leftHanded = leftHanded;
                _musicVolume = musicVolume;
                _sfxVolume = sfxVolume;
                _vibration = vibration;
                _reduceShake = reduceShake;
                _aimAssist = aimAssist;
            }

            public string Language => _language;

            public bool LeftHanded => _leftHanded;

            public float MusicVolume => _musicVolume;

            public float SfxVolume => _sfxVolume;

            public bool Vibration => _vibration;

            public bool ReduceShake => _reduceShake;

            public bool AimAssist => _aimAssist;
        }
    }
}
