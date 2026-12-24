using System;
using UnityEngine;
using CatGames.Core;
using CatGames.Core.Save;

namespace CatGames.CatGolf.Core
{
    /// <summary>
    /// 기기 설정 파일의 섹션 `golf`: 이 게임에만 있는 설정 넷 (허브 §16.4). 나머지는 공통 DeviceSettings 에 있고, 두 섹션이 한 파일에 나란히 산다.
    /// 값이 바뀌면 곧바로 저장하고 알린다.
    /// </summary>
    public sealed class GolfSettings : ISaveable
    {
        public const string SectionId = "golf";
        public const int Version = 1;

        private const bool DefaultPullForward = false;
        private const bool DefaultAutoSlow = true;
        private const bool DefaultSlower = false;
        private const bool DefaultGhost = true;
        private const int Off = 0;
        private const int On = 1;

        private readonly SaveSystem _store;

        /// <summary>기기 설정의 store 에 자신을 등록한다 (등록이 저장된 값을 복원한다). null 이면 파일 없이 메모리에만 둔다.</summary>
        public GolfSettings(SaveSystem store)
        {
            _store = store;
            _store?.Register(this);
        }

        /// <summary>값이 하나 바뀌었다. 저장한 뒤에 알린다.</summary>
        public event Action Changed;

        /// <summary>당기는 방향: 참이면 당긴 쪽으로 나간다. 기본은 새총처럼 반대쪽이다.</summary>
        public bool IsPullForward { get; private set; } = DefaultPullForward;

        /// <summary>저절로 느려지기 (허브 §6.3 의 7).</summary>
        public bool IsAutoSlowOn { get; private set; } = DefaultAutoSlow;

        /// <summary>더 느리게 (허브 §15): 덮치려고 당기는 동안의 시간이 절반으로 더 느리다 (FeelSettings 의 SlowerPullScale).</summary>
        public bool IsSlowerOn { get; private set; } = DefaultSlower;

        /// <summary>어제의 나를 보인다.</summary>
        public bool IsGhostOn { get; private set; } = DefaultGhost;

        public string SaveId => SectionId;
        public int SaveVersion => Version;

        public void SetPullForward(bool isOn)
        {
            if (isOn == IsPullForward) return;
            IsPullForward = isOn;
            Keep();
        }

        public void SetAutoSlow(bool isOn)
        {
            if (isOn == IsAutoSlowOn) return;
            IsAutoSlowOn = isOn;
            Keep();
        }

        public void SetSlower(bool isOn)
        {
            if (isOn == IsSlowerOn) return;
            IsSlowerOn = isOn;
            Keep();
        }

        public void SetGhost(bool isOn)
        {
            if (isOn == IsGhostOn) return;
            IsGhostOn = isOn;
            Keep();
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(new Data(IsPullForward, IsAutoSlowOn, IsSlowerOn, IsGhostOn));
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
                CatLog.Warn("[GolfSettings] BrokenJson: 설정을 읽을 수 없어 기본값을 쓴다: " + exception.Message);
            }

            IsPullForward = Read(data.Forward, DefaultPullForward);
            IsAutoSlowOn = Read(data.AutoSlow, DefaultAutoSlow);
            IsSlowerOn = Read(data.Slower, DefaultSlower);
            IsGhostOn = Read(data.Ghost, DefaultGhost);
        }

        private static bool Read(int value, bool fallback)
        {
            return value == On || (value != Off && fallback);
        }

        private void Keep()
        {
            _store?.Save();
            Changed?.Invoke();
        }

        // 필드 이름이 저장 파일의 키다. 바꾸지 않는다. 처음 값은 0 도 1 도 아니어서, 키가 빠지면 그 설정의 기본값이 된다.
        [Serializable]
        private sealed class Data
        {
            private const int Missing = -1;

            [SerializeField] private int _forward = Missing;
            [SerializeField] private int _autoSlow = Missing;
            [SerializeField] private int _slower = Missing;
            [SerializeField] private int _ghost = Missing;

            public Data()
            {
            }

            public Data(bool isPullForward, bool isAutoSlowOn, bool isSlowerOn, bool isGhostOn)
            {
                _forward = isPullForward ? On : Off;
                _autoSlow = isAutoSlowOn ? On : Off;
                _slower = isSlowerOn ? On : Off;
                _ghost = isGhostOn ? On : Off;
            }

            public int Forward => _forward;
            public int AutoSlow => _autoSlow;
            public int Slower => _slower;
            public int Ghost => _ghost;
        }
    }
}
