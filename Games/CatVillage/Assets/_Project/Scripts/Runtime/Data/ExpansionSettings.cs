using System;
using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>
    /// 넓히기의 수치. 밭의 줄: 한 단계씩 넓히는 값의 목록이고, 그 길이가 밭의 끝 단계다 (어느 칸이 어느 단계에 열리는지는 지역 정의가 갖는다).
    /// 축사의 줄도 같다: 값의 목록의 길이가 축사의 끝 단계다 (어느 동물이 어느 단계에 오는지는 RanchSettings 가 갖는다).
    /// 값은 재화다. 사는 곳은 그 자리의 표지판이고, 그 표지판이 서는 지역과 칸도 여기 있다 (축사의 표지판의 지역은 목장이다). 읽기만 하고 아무것도 바꾸지 않는다.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_ExpansionSettings_New", menuName = "CatGames/CatVillage/Expansion Settings")]
    public sealed class ExpansionSettings : ScriptableObject
    {
        // 처음의 단계. 값을 치르지 않는다.
        private const int BaseLevel = 0;

        [Tooltip("Coins to expand the field to level 1, 2, ... in this order. The number of entries is the last field level.")]
        [SerializeField] private int[] _farmPrices = new int[0];
        [Tooltip("Region where the field's expansion sign stands.")]
        [SerializeField] private string _farmSignRegionId = string.Empty;
        [Tooltip("Cell of the field's expansion sign in that region. The cell is blocked while the sign stands.")]
        [SerializeField] private Vector2Int _farmSignCell;
        [Tooltip("Coins to expand the barn to level 1, 2, ... in this order. The number of entries is the last barn level.")]
        [SerializeField] private int[] _ranchPrices = new int[0];
        [Tooltip("Cell of the barn's expansion sign in the ranch region. The cell is blocked while the sign stands.")]
        [SerializeField] private Vector2Int _ranchSignCell;

        /// <summary>밭을 넓힐 수 있는 횟수. 밭의 끝 단계와 같다 (처음은 0 단계).</summary>
        public int FarmLevelCount => _farmPrices.Length;

        /// <summary>밭의 표지판이 서는 지역의 id.</summary>
        public string FarmSignRegionId => _farmSignRegionId;

        /// <summary>밭의 표지판이 서는 칸 (그 지역의 칸). 서 있는 동안 지나갈 수 없다.</summary>
        public Vector2Int FarmSignCell => _farmSignCell;

        /// <summary>밭을 그 단계(1 이상, FarmLevelCount 이하)로 넓히는 값. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetFarmPrice(int level)
        {
            if (level <= BaseLevel || level > _farmPrices.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(level));
            }

            return _farmPrices[level - 1];
        }

        /// <summary>축사를 넓힐 수 있는 횟수. 축사의 끝 단계와 같다 (처음은 0 단계).</summary>
        public int RanchLevelCount => _ranchPrices.Length;

        /// <summary>축사의 표지판이 서는 칸 (목장 지역의 칸). 서 있는 동안 지나갈 수 없다.</summary>
        public Vector2Int RanchSignCell => _ranchSignCell;

        /// <summary>축사를 그 단계(1 이상, RanchLevelCount 이하)로 넓히는 값. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetRanchPrice(int level)
        {
            if (level <= BaseLevel || level > _ranchPrices.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(level));
            }

            return _ranchPrices[level - 1];
        }
    }
}
