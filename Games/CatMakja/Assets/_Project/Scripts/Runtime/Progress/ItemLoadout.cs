using System;
using UnityEngine;
using CatGames.CatMakja.Sim;
using CatGames.Core.Save;

namespace CatGames.CatMakja.Progress
{
    /// <summary>저장 섹션 `loadout`: 마지막에 고른 소품 (허브 §14.2). 값이 바뀌면 곧바로 저장한다.</summary>
    public sealed class ItemLoadout : ISaveable
    {
        public const string SectionId = "loadout";
        public const int Version = 1;

        private readonly SaveSystem _saves;

        // 파일에는 이름으로 적는다: ItemKind 의 순서가 바뀌어도 고른 것이 그대로다
        private string _item = nameof(ItemKind.Yarn);

        /// <summary>saves 에 자신을 등록한다. 등록이 저장된 값을 복원한다.</summary>
        public ItemLoadout(SaveSystem saves)
        {
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _saves.Register(this);
        }

        /// <summary>고른 소품. 이 빌드가 모르는 이름이면 털실이다 (이름은 다시 고를 때까지 남는다).</summary>
        public ItemKind Item
        {
            get
            {
                foreach (ItemKind kind in Enum.GetValues(typeof(ItemKind)))
                {
                    if (kind != ItemKind.None && kind.ToString() == _item) return kind;
                }

                return ItemKind.Yarn;
            }
        }

        public string SaveId => SectionId;
        public int SaveVersion => Version;

        public void Choose(ItemKind item)
        {
            if (item == ItemKind.None) throw new ArgumentException("소품이 없다", nameof(item));
            string name = item.ToString();
            if (name == _item) return;
            _item = name;
            _saves.Save();
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(new Data(_item));
        }

        public void RestoreState(int version, string json)
        {
            Data data = JsonUtility.FromJson<Data>(json);
            if (data == null || string.IsNullOrEmpty(data.Item)) throw new FormatException("loadout 섹션에 소품의 이름이 없다");
            _item = data.Item;
        }

        // 필드 이름이 저장 파일의 키다. 바꾸지 않는다.
        [Serializable]
        private sealed class Data
        {
            [SerializeField] private string _item;

            public Data()
            {
            }

            public Data(string item)
            {
                _item = item;
            }

            public string Item => _item;
        }
    }
}
