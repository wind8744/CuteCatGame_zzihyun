using System;
using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>계절 하나의 축제: 이름, 출품 목록, 경쟁자의 범위, 가게의 가구와 값.</summary>
    [Serializable]
    public sealed class FestivalDefinition
    {
        [SerializeField] private string _title;
        [Tooltip("Entry cells in window order. The score of an entry is its sell price.")]
        [SerializeField] private ItemDefinition[] _entries = new ItemDefinition[0];
        [Tooltip("Lowest score of each rival, in resident order.")]
        [SerializeField] private int[] _rivalMin = new int[0];
        [Tooltip("Highest score of each rival, in resident order.")]
        [SerializeField] private int[] _rivalMax = new int[0];
        [Tooltip("Furniture sold at the festival shop, in row order.")]
        [SerializeField] private ItemDefinition[] _prizes = new ItemDefinition[0];
        [Tooltip("Tickets for each prize, same index as the prizes.")]
        [SerializeField] private int[] _prizeCosts = new int[0];

        /// <summary>창에 적히는 축제의 이름.</summary>
        public string Title => _title;

        /// <summary>출품 목록의 칸의 수.</summary>
        public int EntryCount => _entries.Length;

        /// <summary>가게의 줄의 수 (가구와 값 가운데 짧은 쪽의 길이).</summary>
        public int PrizeCount => Mathf.Min(_prizes.Length, _prizeCosts.Length);

        /// <summary>index 번째 출품 칸의 아이템. 범위 밖이면 null.</summary>
        public ItemDefinition GetEntry(int index)
        {
            return index < 0 || index >= _entries.Length ? null : _entries[index];
        }

        /// <summary>rival 번째 경쟁자의 가장 낮은 점수. 범위 밖이면 0.</summary>
        public int GetRivalMin(int rival)
        {
            return rival < 0 || rival >= _rivalMin.Length ? 0 : _rivalMin[rival];
        }

        /// <summary>rival 번째 경쟁자의 가장 높은 점수. 범위 밖이면 0.</summary>
        public int GetRivalMax(int rival)
        {
            return rival < 0 || rival >= _rivalMax.Length ? 0 : _rivalMax[rival];
        }

        /// <summary>row 번째 줄의 가구. 범위 밖이면 null.</summary>
        public ItemDefinition GetPrize(int row)
        {
            return row < 0 || row >= PrizeCount ? null : _prizes[row];
        }

        /// <summary>row 번째 줄의 값 (표). 범위 밖이면 0.</summary>
        public int GetPrizeCost(int row)
        {
            return row < 0 || row >= PrizeCount ? 0 : _prizeCosts[row];
        }
    }
}
