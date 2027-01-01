using System;
using UnityEngine;
using CatGames.Core.Save;

namespace CatGames.CatPool.Progress
{
    /// <summary>
    /// 저장 섹션 `looks`: 고른 털과 초크 색, 천 색 (허브 §10.3, §17). 얻은 것은 적지 않는다: 다른 섹션에서 셈한다. 보일 것은 WornLooks 가 고른다.
    /// 저장은 부르는 쪽이 한다.
    /// </summary>
    public sealed class LooksChoice : ISaveable
    {
        public const string SectionId = "looks";
        public const int Version = 1;

        /// <summary>saves 에 자신을 등록한다. 등록이 저장된 값을 되찾는다.</summary>
        public LooksChoice(SaveSystem saves)
        {
            if (saves == null) throw new ArgumentNullException(nameof(saves));
            saves.Register(this);
        }

        public string SaveId => SectionId;
        public int SaveVersion => Version;
        public FurChoice Fur { get; set; }
        public ChalkChoice Chalk { get; set; }
        public ClothChoice Cloth { get; set; }

        public string CaptureState()
        {
            return JsonUtility.ToJson(new Data(Fur, Chalk, Cloth));
        }

        public void RestoreState(int version, string json)
        {
            var data = JsonUtility.FromJson<Data>(json);
            if (data == null) throw new FormatException("looks 섹션이 비었다");
            FurChoice fur = data.Fur;
            ChalkChoice chalk = data.Chalk;
            ClothChoice cloth = data.Cloth;
            if (!Enum.IsDefined(typeof(FurChoice), fur) || !Enum.IsDefined(typeof(ChalkChoice), chalk) || !Enum.IsDefined(typeof(ClothChoice), cloth))
            {
                throw new FormatException("없는 색이다: " + fur + ", " + chalk + ", " + cloth);
            }

            Fur = fur;
            Chalk = chalk;
            Cloth = cloth;
        }

        // 필드 이름이 저장 파일의 키다. 바꾸지 않는다. 처음 값은 빠진 키를 알아보게 한다 (NightBook 과 같다).
        [Serializable]
        private sealed class Data
        {
            [SerializeField] private int _fur = SaveFlag.Missing;
            [SerializeField] private int _chalk = SaveFlag.Missing;
            [SerializeField] private int _cloth = SaveFlag.Missing;

            public Data()
            {
            }

            public Data(FurChoice fur, ChalkChoice chalk, ClothChoice cloth)
            {
                _fur = (int)fur;
                _chalk = (int)chalk;
                _cloth = (int)cloth;
            }

            public FurChoice Fur => (FurChoice)_fur;
            public ChalkChoice Chalk => (ChalkChoice)_chalk;
            public ClothChoice Cloth => (ClothChoice)_cloth;
        }
    }
}
