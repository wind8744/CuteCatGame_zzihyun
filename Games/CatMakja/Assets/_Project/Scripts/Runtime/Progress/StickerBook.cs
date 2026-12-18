using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Stickers;
using CatGames.Core.Save;

namespace CatGames.CatMakja.Progress
{
    /// <summary>
    /// 저장 섹션 `stickers`: 얻은 스티커와 그것을 세는 값, 엔딩 뒤에 열린 것을 알렸는지 (허브 §11.2).
    /// 스티커와 소품은 이름으로 적고, 이 빌드가 모르는 이름도 그대로 다시 적는다.
    /// </summary>
    public sealed class StickerBook : ISaveable
    {
        public const string SectionId = "stickers";
        public const int Version = 1;

        private readonly SaveSystem _saves;
        private readonly List<string> _ids = new List<string>();
        private readonly List<string> _items = new List<string>();

        /// <summary>saves 에 자신을 등록한다. 등록이 저장된 값을 복원한다.</summary>
        public StickerBook(SaveSystem saves)
        {
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _saves.Register(this);
        }

        /// <summary>얻은 스티커들 (이 빌드가 아는 것).</summary>
        public StickerSet Owned { get; private set; }

        /// <summary>엔딩 뒤에 무엇이 열렸는지 보여 주었는가.</summary>
        public bool IsOpeningShown { get; private set; }

        /// <summary>소품 다섯을 하나씩 들고 다 이겨 봤는가.</summary>
        public bool HasWonWithEveryItem
        {
            get
            {
                foreach (ItemKind kind in Enum.GetValues(typeof(ItemKind)))
                {
                    if (kind != ItemKind.None && !HasWonWith(kind)) return false;
                }

                return true;
            }
        }

        public string SaveId => SectionId;
        public int SaveVersion => Version;

        public bool HasWonWith(ItemKind item)
        {
            return _items.Contains(item.ToString());
        }

        /// <summary>스티커를 붙인다. 돌려주는 것은 처음 얻은 것들이다 (저장은 부르는 쪽이 한다).</summary>
        public StickerSet Add(StickerSet earned)
        {
            StickerSet fresh = earned.Except(Owned);
            for (int i = 0; i < StickerSet.StickerCount; i++)
            {
                var id = (StickerId)i;
                if (fresh.Has(id)) _ids.Add(id.ToString());
            }

            Owned = Owned.Union(fresh);
            return fresh;
        }

        /// <summary>그 소품을 들고 이겼다 (저장은 부르는 쪽이 한다).</summary>
        public void NoteWin(ItemKind item)
        {
            if (item != ItemKind.None && !HasWonWith(item)) _items.Add(item.ToString());
        }

        public void FinishOpening()
        {
            if (IsOpeningShown) return;
            IsOpeningShown = true;
            _saves.Save();
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(new Data(_ids, _items, SaveFlag.Write(IsOpeningShown)));
        }

        // 다 읽고 확인한 뒤에만 옮긴다
        public void RestoreState(int version, string json)
        {
            Data data = JsonUtility.FromJson<Data>(json);
            if (data == null) throw new FormatException("stickers 섹션이 비어 있다");
            CheckNames(data.Ids, "_ids");
            CheckNames(data.Items, "_items");
            bool isOpeningShown = SaveFlag.Read(data.Opening, "_opening");

            _ids.Clear();
            _ids.AddRange(data.Ids);
            _items.Clear();
            _items.AddRange(data.Items);
            IsOpeningShown = isOpeningShown;
            Owned = default;
            for (int i = 0; i < StickerSet.StickerCount; i++)
            {
                var id = (StickerId)i;
                if (_ids.Contains(id.ToString())) Owned = Owned.With(id);
            }
        }

        private static void CheckNames(List<string> names, string field)
        {
            if (names == null) throw new FormatException("stickers 섹션에 목록이 없다: " + field);
            for (int i = 0; i < names.Count; i++)
            {
                if (string.IsNullOrEmpty(names[i])) throw new FormatException("이름이 비어 있다: " + field);
                if (names.IndexOf(names[i]) != i) throw new FormatException("같은 이름이 두 번 있다: " + field + " " + names[i]);
            }
        }

        // 필드 이름이 저장 파일의 키다. 바꾸지 않는다. 처음 값은 키가 빠진 글을 알아보게 한다.
        // JsonUtility 는 빠진 목록을 빈 목록으로 채운다. 쓸 수 없는 항목 하나를 처음 값으로 두면 키가 빠졌을 때 그것이 남아 걸린다.
        [Serializable]
        private sealed class Data
        {
            [SerializeField] private List<string> _ids = new List<string> { string.Empty };
            [SerializeField] private List<string> _items = new List<string> { string.Empty };
            [SerializeField] private int _opening = SaveFlag.Missing;

            public Data()
            {
            }

            public Data(List<string> ids, List<string> items, int opening)
            {
                _ids = ids;
                _items = items;
                _opening = opening;
            }

            public List<string> Ids => _ids;
            public List<string> Items => _items;
            public int Opening => _opening;
        }
    }
}
