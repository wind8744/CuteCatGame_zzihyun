using System;
using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>
    /// 넓히기의 수치. 밭의 줄: 한 단계씩 넓히는 값의 목록이고, 그 길이가 밭의 끝 단계다 (어느 칸이 어느 단계에 열리는지는 지역 정의가 갖는다).
    /// 축사의 줄도 같다: 값의 목록의 길이가 축사의 끝 단계다 (어느 동물이 어느 단계에 오는지는 RanchSettings 가 갖는다).
    /// 공방의 줄도 같다 (M11b): 값의 목록의 길이가 공방의 끝 단계다. 이 줄만 처음 (0 단계) 이 "없음"이라 첫 값이 짓는 값이다 (어느 설비가 몇 칸인지는 StationDefinition 이 갖는다).
    /// 값은 재화다. 사는 곳은 그 자리의 표지판이고, 그 표지판이 서는 지역과 칸도 여기 있다 (축사의 표지판의 지역은 목장이다). 읽기만 하고 아무것도 바꾸지 않는다.
    /// 넓어지는 순간의 느낌의 수치도 여기 있다 (M11 S8, R1): 덮개가 걷히는 연출과 새 동물이 축사 문에서 제 자리까지 뛰어가는 등장 (ExpansionCues),
    /// 새로 선 공방의 오두막과 설비가 땅에서 솟는 모습 (M11b), 다 넓힌 표지판의 퇴장, 살 수 있을 때 표지판의 딱지가 튀는 모습 (ExpansionSign).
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
        [Tooltip("Cell of the barn door in the ranch region. Newly arrived animals pop out here and hop to their own cells.")]
        [SerializeField] private Vector2Int _ranchDoorCell;
        [Tooltip("Coins to build the workshop (level 1) and to expand it to level 2, ... in this order. The number of entries is the last workshop level.")]
        [SerializeField] private int[] _atelierPrices = new int[0];
        [Tooltip("Cell of the workshop's sign in the workshop's region. The cell is blocked while the sign stands.")]
        [SerializeField] private Vector2Int _atelierSignCell;
        [Tooltip("Seconds the weeds of one cover take to lift off and fade once its turn comes. Its dust cloud fades over the same time.")]
        [SerializeField, Min(0.01f)] private float _revealSeconds = 0.32f;
        [Tooltip("Seconds the grassy ground of one cover takes to fade into the soil, in place, under its dust cloud.")]
        [SerializeField, Min(0.01f)] private float _revealSwapSeconds = 0.08f;
        [Tooltip("Seconds of delay per cell of distance from the sign. The covers lift in a wave that starts at the sign.")]
        [SerializeField, Min(0f)] private float _revealStagger = 0.045f;
        [Tooltip("Longest delay any cover waits, in seconds. Caps the wave on long rows.")]
        [SerializeField, Min(0f)] private float _revealSpread = 0.4f;
        [Tooltip("World units the lifted weeds rise while they fade.")]
        [SerializeField, Min(0f)] private float _revealRise = 0.3f;
        [Tooltip("Seconds after the purchase by which the last trailing sparkle has faded. Nothing is blocked meanwhile.")]
        [SerializeField, Min(0f)] private float _sparkleTailSeconds = 1.2f;
        [Tooltip("Seconds a newly arrived animal takes to pop out of the barn door and step down in front of it.")]
        [SerializeField, Min(0.01f)] private float _arriveSeconds = 0.22f;
        [Tooltip("World units a newly arrived animal rises on each hop.")]
        [SerializeField, Min(0f)] private float _arriveHop = 0.3f;
        [Tooltip("World units a newly arrived animal covers per hop on its way to its cell.")]
        [SerializeField, Min(0.1f)] private float _arriveHopLength = 1.5f;
        [Tooltip("Seconds one hop takes.")]
        [SerializeField, Min(0.01f)] private float _arriveHopSeconds = 0.18f;
        [Tooltip("Seconds between the arrivals when several animals come at once.")]
        [SerializeField, Min(0f)] private float _arriveStagger = 0.16f;
        [Tooltip("Seconds a newly built hut or station takes to rise from the ground to its full size.")]
        [SerializeField, Min(0.01f)] private float _raiseSeconds = 0.3f;
        [Tooltip("Seconds between the things that rise when several are built at once.")]
        [SerializeField, Min(0f)] private float _raiseStagger = 0.12f;
        [Tooltip("Seconds the sign takes to shrink away once the last level is bought.")]
        [SerializeField, Min(0.01f)] private float _signExitSeconds = 0.2f;
        [Tooltip("World units the sign's plus badge hops while the next level is affordable.")]
        [SerializeField, Min(0f)] private float _badgeHopHeight = 0.07f;
        [Tooltip("Seconds one hop of the badge takes.")]
        [SerializeField, Min(0.01f)] private float _badgeHopSeconds = 0.32f;
        [Tooltip("Seconds from one hop of the badge to the next. The badge rests in between.")]
        [SerializeField, Min(0.02f)] private float _badgeHopPeriod = 1.3f;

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

        /// <summary>축사의 문의 칸 (목장 지역의 칸). 새로 온 동물이 여기서 튀어나와 제 자리로 뛰어간다.</summary>
        public Vector2Int RanchDoorCell => _ranchDoorCell;

        /// <summary>공방을 짓고 넓힐 수 있는 횟수. 공방의 끝 단계와 같다 (처음은 0 단계 = 아직 없음).</summary>
        public int AtelierLevelCount => _atelierPrices.Length;

        /// <summary>공방을 그 단계(1 이상, AtelierLevelCount 이하)로 올리는 값. 1 단계의 값이 짓는 값이다. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetAtelierPrice(int level)
        {
            if (level <= BaseLevel || level > _atelierPrices.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(level));
            }

            return _atelierPrices[level - 1];
        }

        /// <summary>공방의 표지판이 서는 칸 (공방이 서는 지역의 칸). 서 있는 동안 지나갈 수 없다.</summary>
        public Vector2Int AtelierSignCell => _atelierSignCell;

        /// <summary>새로 선 오두막이나 설비 하나가 땅에서 제 크기로 솟는 데 걸리는 시간 (초).</summary>
        public float RaiseSeconds => _raiseSeconds;

        /// <summary>여럿이 한꺼번에 설 때 하나와 다음 것 사이의 시간 (초).</summary>
        public float RaiseStagger => _raiseStagger;

        /// <summary>덮개 하나의 풀이 제 차례에 떠오르며 사라지는 데 걸리는 시간 (초). 그 칸의 먼지도 같은 시간에 걷힌다.</summary>
        public float RevealSeconds => _revealSeconds;

        /// <summary>덮개의 풀밭 바탕이 제자리에서 흙으로 바뀌는 데 걸리는 시간 (초). 먼지에 가린 동안이다.</summary>
        public float RevealSwapSeconds => _revealSwapSeconds;

        /// <summary>표지판에서 한 칸 멀어질 때마다 덮개가 늦게 걷히는 시간 (초). 표지판에서 시작하는 물결이 된다.</summary>
        public float RevealStagger => _revealStagger;

        /// <summary>덮개가 기다리는 가장 긴 시간 (초). 긴 줄에서도 물결이 이 안에 끝난다.</summary>
        public float RevealSpread => _revealSpread;

        /// <summary>걷히는 풀이 사라지며 떠오르는 높이 (월드 단위).</summary>
        public float RevealRise => _revealRise;

        /// <summary>산 뒤 마지막 반짝임이 사라지기까지의 시간 (초). 여운이고 그동안 아무것도 막지 않는다.</summary>
        public float SparkleTailSeconds => _sparkleTailSeconds;

        /// <summary>새로 온 동물이 문에서 튀어나와 문 앞에 내려서는 데 걸리는 시간 (초).</summary>
        public float ArriveSeconds => _arriveSeconds;

        /// <summary>새로 온 동물이 한 번 뛸 때 뜨는 높이 (월드 단위).</summary>
        public float ArriveHop => _arriveHop;

        /// <summary>새로 온 동물이 제 자리로 가며 한 번 뛸 때 가는 거리 (월드 단위).</summary>
        public float ArriveHopLength => _arriveHopLength;

        /// <summary>한 번 뛰는 데 걸리는 시간 (초).</summary>
        public float ArriveHopSeconds => _arriveHopSeconds;

        /// <summary>여럿이 함께 올 때 한 마리와 다음 한 마리 사이의 시간 (초).</summary>
        public float ArriveStagger => _arriveStagger;

        /// <summary>다 넓힌 표지판이 줄어들며 사라지는 데 걸리는 시간 (초).</summary>
        public float SignExitSeconds => _signExitSeconds;

        /// <summary>살 수 있을 때 표지판의 딱지가 뛰는 높이 (월드 단위).</summary>
        public float BadgeHopHeight => _badgeHopHeight;

        /// <summary>딱지가 한 번 뛰는 데 걸리는 시간 (초).</summary>
        public float BadgeHopSeconds => _badgeHopSeconds;

        /// <summary>딱지가 한 번 뛰고 다음에 뛰기까지의 시간 (초). 그 사이에는 가만히 있다.</summary>
        public float BadgeHopPeriod => _badgeHopPeriod;
    }
}
