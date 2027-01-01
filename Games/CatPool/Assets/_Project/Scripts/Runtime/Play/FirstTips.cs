using System;
using UnityEngine;
using CatGames.Core.Save;

namespace CatGames.CatPool.Play
{
    /// <summary>
    /// 저장 섹션 `tips`: 처음 한 번만 하는 말을 이미 했는가. 화면에 띄운 것(Say)은 아직 한 것이 아니다: 자리를 정하는 순간(Settle)에야 한 말이 되어 판과 함께 적힌다.
    /// 그 앞에서 앱이 꺼지거나 판을 떠나면 다 못 읽은 것이니 다시 말한다.
    /// </summary>
    public sealed class FirstTips : ISaveable
    {
        public const string SectionId = "tips";
        public const int Version = 1;

        private int _told;
        private int _saying;

        /// <summary>saves 에 자신을 등록한다. 등록이 저장된 값을 되찾는다.</summary>
        public FirstTips(SaveSystem saves)
        {
            if (saves == null) throw new ArgumentNullException(nameof(saves));
            saves.Register(this);
        }

        public string SaveId => SectionId;
        public int SaveVersion => Version;

        public bool IsTold(FirstTip tip) => (_told & (1 << (int)tip)) != 0;

        /// <summary>지금 화면에 띄웠다. 저장에는 아직 들지 않는다.</summary>
        public void Say(FirstTip tip)
        {
            _saying |= 1 << (int)tip;
        }

        /// <summary>띄운 말을 읽고 움직였다. 이제 한 말이다.</summary>
        public void Settle()
        {
            _told |= _saying;
            _saying = 0;
        }

        /// <summary>띄운 말을 거뒀다. 하지 않은 말로 남는다.</summary>
        public void Withdraw()
        {
            _saying = 0;
        }

        /// <summary>띄운 말 하나가 다 읽히기 전에 다른 말에 밀렸다.</summary>
        public void Withdraw(FirstTip tip)
        {
            _saying &= ~(1 << (int)tip);
        }

        public void Tell(FirstTip tip)
        {
            _told |= 1 << (int)tip;
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(new Data(_told));
        }

        public void RestoreState(int version, string json)
        {
            var data = JsonUtility.FromJson<Data>(json);
            if (data == null || data.Told < 0) throw new FormatException("tips 섹션에 한 말이 없다");
            _told = data.Told;
            _saying = 0;
        }

        // 필드 이름이 저장 파일의 키다. 비트의 자리는 FirstTip 의 번호다.
        [Serializable]
        private sealed class Data
        {
            [SerializeField] private int _told = SaveFlag.Missing;

            public Data()
            {
            }

            public Data(int told)
            {
                _told = told;
            }

            public int Told => _told;
        }
    }
}
