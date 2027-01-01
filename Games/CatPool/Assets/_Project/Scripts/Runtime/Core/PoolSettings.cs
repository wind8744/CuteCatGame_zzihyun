using System;
using UnityEngine;
using CatGames.Core;
using CatGames.Core.Save;

namespace CatGames.CatPool.Core
{
    /// <summary>
    /// 기기 설정 파일의 섹션 `pool`: 이 게임에만 있는 설정 둘 (허브 §16). 나머지는 공통 DeviceSettings 에 있고, 두 섹션이 한 파일에 나란히 산다.
    /// 값이 바뀌면 곧바로 저장한다.
    /// </summary>
    public sealed class PoolSettings : ISaveable
    {
        public const string SectionId = "pool";
        public const int Version = 1;

        private const bool DefaultFineAim = false;
        private const bool DefaultAlwaysFast = false;
        private const int Off = 0;
        private const int On = 1;

        private readonly SaveSystem _store;

        /// <summary>기기 설정의 store 에 자신을 등록한다 (등록이 저장된 값을 되찾는다). null 이면 파일 없이 메모리에만 둔다.</summary>
        public PoolSettings(SaveSystem store)
        {
            _store = store;
            _store?.Register(this);
        }

        /// <summary>겨눔을 더 곱게: 손가락이 돈 각도의 절반이 아니라 4분의 1만 선이 돈다.</summary>
        public bool IsFineAimOn { get; private set; } = DefaultFineAim;

        /// <summary>빨리 감기를 늘 켠다: 누르고 있지 않아도 구르는 동안과 상대 차례가 빠르다.</summary>
        public bool IsAlwaysFast { get; private set; } = DefaultAlwaysFast;

        public string SaveId => SectionId;
        public int SaveVersion => Version;

        public void SetFineAim(bool isOn)
        {
            IsFineAimOn = isOn;
            _store?.Save();
        }

        public void SetAlwaysFast(bool isOn)
        {
            IsAlwaysFast = isOn;
            _store?.Save();
        }

        /// <summary>설정 파일을 쓰지 못하고 있나. 그러면 한 번 더 써 보고 답한다. 공통 설정도 같은 파일이라 여기서 함께 안다.</summary>
        public bool CannotSave()
        {
            if (_store == null) return false;
            if (_store.IsFailing) _store.Save();
            return _store.IsFailing;
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(new Data(IsFineAimOn, IsAlwaysFast));
        }

        // 읽을 수 없는 값은 던지지 않고 기본값이다: 취향 하나 때문에 기기 설정 파일이 손상으로 다뤄지지 않게 (DeviceSettings 와 같다)
        public void RestoreState(int version, string json)
        {
            var data = new Data();
            try
            {
                data = JsonUtility.FromJson<Data>(json) ?? data;
            }
            catch (ArgumentException exception)
            {
                CatLog.Warn("[PoolSettings] BrokenJson: 설정을 읽을 수 없어 기본값을 쓴다: " + exception.Message);
            }

            IsFineAimOn = Read(data.FineAim, DefaultFineAim);
            IsAlwaysFast = Read(data.AlwaysFast, DefaultAlwaysFast);
        }

        private static bool Read(int value, bool fallback)
        {
            return value == On || (value != Off && fallback);
        }

        // 필드 이름이 저장 파일의 키다. 바꾸지 않는다. 처음 값은 0 도 1 도 아니어서, 키가 빠지면 그 설정의 기본값이 된다.
        [Serializable]
        private sealed class Data
        {
            private const int Missing = -1;

            [SerializeField] private int _fineAim = Missing;
            [SerializeField] private int _alwaysFast = Missing;

            public Data()
            {
            }

            public Data(bool isFineAimOn, bool isAlwaysFast)
            {
                _fineAim = isFineAimOn ? On : Off;
                _alwaysFast = isAlwaysFast ? On : Off;
            }

            public int FineAim => _fineAim;
            public int AlwaysFast => _alwaysFast;
        }
    }
}
