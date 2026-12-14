using System;
using UnityEngine;
using CatGames.Core;
using CatGames.Core.Save;

namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 기기 설정: 고른 언어와 좌우 반전 (왼손 조작, M10d R2. 조이스틱 구역과 조작 뭉치를 좌우로 바꾼다). 게임 저장과 다른 파일에 둔다: 타이틀 화면이 세이브를 읽기 전에 필요하고,
    /// 새 게임을 시작해도 남아야 하고, 설정만 있는 파일이 Continue 를 켜면 안 된다.
    /// 고르기 전에는 저장하지 않는다 (그때까지는 매번 기기 언어를 따른다).
    /// </summary>
    public sealed class DeviceSettings : ISaveable
    {
        /// <summary>저장 파일 안의 섹션 id.</summary>
        public const string SectionId = "settings";

        /// <summary>섹션 형식의 지금 버전. 2 에서 좌우 반전이 더해졌다 (1 의 섹션은 오른손 조작으로 읽는다).</summary>
        public const int Version = 2;

        private readonly SaveSystem _store;

        private string _languageCode;
        private bool _isLeftHanded;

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

        /// <summary>왼손 조작(조이스틱 오른쪽, 조작 뭉치 왼쪽)이면 true. 기본은 오른손 조작이다.</summary>
        public bool IsLeftHanded => _isLeftHanded;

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

        /// <summary>현재 상태를 JSON 으로 돌려준다 (ISaveable). 고른 적이 없으면 빈 글자를 담는다.</summary>
        public string CaptureState()
        {
            return JsonUtility.ToJson(new Data(_languageCode ?? string.Empty, _isLeftHanded));
        }

        /// <summary>
        /// 저장된 JSON 으로 되돌린다 (ISaveable). 읽을 수 없는 글자면 "고른 적 없음"으로 두고
        /// 던지지 않는다 (설정 하나 때문에 저장 파일이 손상으로 표시되지 않게).
        /// 더 새 버전의 섹션은 SaveSystem 이 여기까지 넘기지 않고 파일을 보존한다 (그래서 version 은 Version 이하만 온다).
        /// </summary>
        public void RestoreState(int version, string json)
        {
            _languageCode = null;
            _isLeftHanded = false;
            Data data;
            try
            {
                data = JsonUtility.FromJson<Data>(json);
            }
            catch (ArgumentException exception)
            {
                // 깨진 글자는 복구할 값이 없으므로 기록만 남기고 기기 언어를 따른다.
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

            // 버전 1 에는 이 값이 없다 (JsonUtility 가 기본값 false 로 둔다).
            _isLeftHanded = version >= 2 && data.LeftHanded;
        }

        [Serializable]
        private sealed class Data
        {
            [SerializeField] private string _language;
            [SerializeField] private bool _leftHanded;

            public Data()
            {
            }

            public Data(string language, bool leftHanded)
            {
                _language = language;
                _leftHanded = leftHanded;
            }

            public string Language => _language;

            public bool LeftHanded => _leftHanded;
        }
    }
}
