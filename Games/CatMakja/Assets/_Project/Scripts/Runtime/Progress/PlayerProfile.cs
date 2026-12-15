using System;
using UnityEngine;
using CatGames.Core.Save;

namespace CatGames.CatMakja.Progress
{
    /// <summary>저장 섹션 `profile`: 고른 털과 연습을 끝냈는지 (허브 §14.2). 값이 바뀌면 곧바로 저장한다.</summary>
    public sealed class PlayerProfile : ISaveable
    {
        public const string SectionId = "profile";
        public const int Version = 1;

        private readonly SaveSystem _saves;

        /// <summary>saves 에 자신을 등록한다. 등록이 저장된 값을 복원한다.</summary>
        public PlayerProfile(SaveSystem saves)
        {
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _saves.Register(this);
        }

        /// <summary>고른 털의 이름. 고르기 전에는 빈 글자다.</summary>
        public string Fur { get; private set; } = string.Empty;

        public bool HasFur => Fur.Length > 0;

        /// <summary>연습을 끝냈거나 건너뛰었다. 처음의 길에서 다시 묻지 않는다.</summary>
        public bool IsPracticeDone { get; private set; }

        public string SaveId => SectionId;
        public int SaveVersion => Version;

        public void ChooseFur(string fur)
        {
            if (string.IsNullOrEmpty(fur)) throw new ArgumentException("털의 이름이 비어 있다", nameof(fur));
            if (fur == Fur) return;
            Fur = fur;
            _saves.Save();
        }

        public void FinishPractice()
        {
            if (IsPracticeDone) return;
            IsPracticeDone = true;
            _saves.Save();
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(new Data(Fur, SaveFlag.Write(IsPracticeDone)));
        }

        // 모르는 털은 그대로 들고 있는다 (더 새 버전이 더한 것일 수 있다). 그리는 쪽이 기본 털로 보인다.
        public void RestoreState(int version, string json)
        {
            Data data = JsonUtility.FromJson<Data>(json) ?? throw new FormatException("profile 섹션이 비어 있다");
            bool isPracticeDone = SaveFlag.Read(data.Practice, "_practice");
            Fur = data.Fur ?? string.Empty;
            IsPracticeDone = isPracticeDone;
        }

        // 필드 이름이 저장 파일의 키다. 바꾸지 않는다. 처음 값은 키가 빠진 글을 알아보게 한다 (쓸 수 없는 값이라 던진다).
        [Serializable]
        private sealed class Data
        {
            [SerializeField] private string _fur;
            [SerializeField] private int _practice = SaveFlag.Missing;

            public Data()
            {
            }

            public Data(string fur, int practice)
            {
                _fur = fur;
                _practice = practice;
            }

            public string Fur => _fur;
            public int Practice => _practice;
        }
    }
}
