using System;
using UnityEngine;
using CatGames.CatVillage.Gameplay;
using CatGames.Cats;

namespace CatGames.CatVillage.Data
{
    /// <summary>주민 하나의 이 게임 고유 값: 어느 고양이인가, 어느 지역에 나오는가, 하루의 일과, 선물 취향, 대사. id 는 고양이의 코드 이름이다.</summary>
    [CreateAssetMenu(fileName = "SO_Resident_New", menuName = "CatGames/CatVillage/Resident Definition")]
    public sealed class ResidentDefinition : ScriptableObject
    {
        private const int FirstDay = 1;
        private const int NoLine = -1;

        [SerializeField] private CatDefinition _cat;
        [SerializeField] private RegionDefinition _region;
        [Header("Schedule")]
        [Tooltip("Start of each time slot in minutes from midnight, ascending. The three schedule arrays have the same length.")]
        [SerializeField] private int[] _slotStartMinutes = new int[0];
        [SerializeField] private Vector2Int[] _slotCells = new Vector2Int[0];
        [Tooltip("True when the resident is inside its home during the slot: it walks to the cell, then disappears.")]
        [SerializeField] private bool[] _slotIndoors = new bool[0];
        [Header("Gifts")]
        [SerializeField] private ItemDefinition[] _lovedGifts = new ItemDefinition[0];
        [SerializeField] private ItemDefinition[] _likedGifts = new ItemDefinition[0];
        [Header("Dialogue")]
        [SerializeField, Min(1)] private int _linesPerLevel = 1;
        [Tooltip("Lines per friendship level, level 0 first: level * linesPerLevel + n.")]
        [SerializeField] private string[] _lines = new string[0];
        [Tooltip("Reaction to a gift, indexed by GiftTaste (Neutral, Liked, Loved).")]
        [SerializeField] private string[] _giftLines = new string[0];

        public CatDefinition Cat => _cat;

        /// <summary>주민의 id = 고양이의 코드 이름. 저장 파일에 들어간다. 고양이가 비었으면 빈 글자.</summary>
        public string Id => _cat != null ? _cat.Id : string.Empty;

        /// <summary>이 주민이 나오는 지역의 id. 지역이 비었으면 빈 글자.</summary>
        public string RegionId => _region != null ? _region.Id : string.Empty;

        /// <summary>일과의 시간대 수. 세 배열의 길이 가운데 가장 짧은 것이다.</summary>
        public int SlotCount => Mathf.Min(_slotStartMinutes.Length, Mathf.Min(_slotCells.Length, _slotIndoors.Length));

        /// <summary>그 분의 시간대 번호 (ResidentRules.FindSlot). 일과가 비었으면 -1.</summary>
        public int FindSlot(int minuteOfDay)
        {
            // 세 배열의 길이가 어긋난 에셋에서도 GetSlotCell 이 받는 번호만 돌려준다.
            return ResidentRules.FindSlot(_slotStartMinutes, SlotCount, minuteOfDay);
        }

        /// <summary>그 시간대가 시작하는 분 (자정부터). 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetSlotStartMinute(int slot)
        {
            RequireSlot(slot);
            return _slotStartMinutes[slot];
        }

        /// <summary>그 시간대에 서는 칸. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public Vector2Int GetSlotCell(int slot)
        {
            RequireSlot(slot);
            return _slotCells[slot];
        }

        /// <summary>그 시간대에 집 안에 있으면 true (보이지 않는다). 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public bool IsSlotIndoors(int slot)
        {
            RequireSlot(slot);
            return _slotIndoors[slot];
        }

        /// <summary>그 아이템의 취향. 목록에 없거나 id 가 비었으면 보통.</summary>
        public GiftTaste GetTaste(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return GiftTaste.Neutral;
            }

            // 목록은 몇 개뿐이라 선형 탐색으로 충분하다. 할당이 없다.
            if (Contains(_lovedGifts, itemId))
            {
                return GiftTaste.Loved;
            }

            if (Contains(_likedGifts, itemId))
            {
                return GiftTaste.Liked;
            }

            return GiftTaste.Neutral;
        }

        /// <summary>
        /// 그 단계와 날짜의 대사가 대사 목록의 몇 번째인가 (ResidentRules.PickLineIndex). 같은 단계와 날짜면 같은 색인이다.
        /// 대사가 없으면 -1. 표의 대사 키(dialogue.&lt;id&gt;.&lt;색인&gt;)의 색인이 이것이다.
        /// </summary>
        public int GetLineIndex(int level, int day)
        {
            // 에셋을 손으로 고쳐 0 이 들어와도 나누지 않는다.
            if (_linesPerLevel < 1)
            {
                return NoLine;
            }

            int tierCount = _lines.Length / _linesPerLevel;
            if (tierCount == 0)
            {
                return NoLine;
            }

            return ResidentRules.PickLineIndex(level, Mathf.Max(day, FirstDay), tierCount, _linesPerLevel);
        }

        /// <summary>그 단계와 날짜의 대사 (GetLineIndex). 같은 단계와 날짜면 같은 대사다. 대사가 없으면 빈 글자.</summary>
        public string GetLine(int level, int day)
        {
            int index = GetLineIndex(level, day);
            return index == NoLine ? string.Empty : _lines[index] ?? string.Empty;
        }

        /// <summary>그 취향의 선물을 받았을 때의 대사. 없으면 빈 글자.</summary>
        public string GetGiftLine(GiftTaste taste)
        {
            int index = (int)taste;
            if (index < 0 || index >= _giftLines.Length)
            {
                return string.Empty;
            }

            return _giftLines[index] ?? string.Empty;
        }

        private static bool Contains(ItemDefinition[] items, string itemId)
        {
            for (int i = 0; i < items.Length; i++)
            {
                // 지워진 아이템의 자리는 건너뛴다.
                if (items[i] != null && items[i].Id == itemId)
                {
                    return true;
                }
            }

            return false;
        }

        private void RequireSlot(int slot)
        {
            if (slot < 0 || slot >= SlotCount)
            {
                throw new ArgumentOutOfRangeException(nameof(slot));
            }
        }
    }
}
