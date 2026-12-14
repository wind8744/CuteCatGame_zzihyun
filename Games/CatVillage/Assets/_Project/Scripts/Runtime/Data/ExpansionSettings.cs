using System;
using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>
    /// 넓히기의 수치. 밭의 줄: 한 단계씩 넓히는 값의 목록이고, 그 길이가 밭의 끝 단계다 (어느 칸이 어느 단계에 열리는지는 지역 정의가 갖는다).
    /// 축사의 줄도 같다: 값의 목록의 길이가 축사의 끝 단계다 (어느 동물이 어느 단계에 오는지는 RanchSettings 가 갖는다).
    /// 값은 재화다. 사는 곳은 그 자리의 표지판이고, 그 표지판이 서는 지역과 칸도 여기 있다 (축사의 표지판의 지역은 목장이다). 읽기만 하고 아무것도 바꾸지 않는다.
    /// 넓어지는 순간의 느낌의 수치도 여기 있다 (M11 S8): 덮개가 걷히는 연출 (ExpansionCues) 과 새 동물의 등장 (Animal.Arrive).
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
        [Tooltip("Seconds one weed cover takes to lift off and fade once its turn comes.")]
        [SerializeField, Min(0.01f)] private float _revealSeconds = 0.32f;
        [Tooltip("Seconds of delay per cell of distance from the sign. The covers lift in a wave that starts at the sign.")]
        [SerializeField, Min(0f)] private float _revealStagger = 0.045f;
        [Tooltip("Longest delay any cover waits, in seconds. Caps the wave on long rows.")]
        [SerializeField, Min(0f)] private float _revealSpread = 0.4f;
        [Tooltip("World units a lifting cover rises while it fades.")]
        [SerializeField, Min(0f)] private float _revealRise = 0.16f;
        [Tooltip("Seconds a newly arrived animal takes to pop in.")]
        [SerializeField, Min(0.01f)] private float _arriveSeconds = 0.42f;
        [Tooltip("World units a newly arrived animal hops while it pops in.")]
        [SerializeField, Min(0f)] private float _arriveHop = 0.35f;
        [Tooltip("Seconds between the arrivals when several animals come at once.")]
        [SerializeField, Min(0f)] private float _arriveStagger = 0.14f;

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

        /// <summary>덮개 하나가 제 차례에 떠오르며 사라지는 데 걸리는 시간 (초).</summary>
        public float RevealSeconds => _revealSeconds;

        /// <summary>표지판에서 한 칸 멀어질 때마다 덮개가 늦게 걷히는 시간 (초). 표지판에서 시작하는 물결이 된다.</summary>
        public float RevealStagger => _revealStagger;

        /// <summary>덮개가 기다리는 가장 긴 시간 (초). 긴 줄에서도 물결이 이 안에 끝난다.</summary>
        public float RevealSpread => _revealSpread;

        /// <summary>걷히는 덮개가 사라지며 떠오르는 높이 (월드 단위).</summary>
        public float RevealRise => _revealRise;

        /// <summary>새로 온 동물이 통 튀며 나타나는 데 걸리는 시간 (초).</summary>
        public float ArriveSeconds => _arriveSeconds;

        /// <summary>새로 온 동물이 나타나며 뛰는 높이 (월드 단위).</summary>
        public float ArriveHop => _arriveHop;

        /// <summary>여럿이 함께 올 때 한 마리와 다음 한 마리 사이의 시간 (초).</summary>
        public float ArriveStagger => _arriveStagger;
    }
}
