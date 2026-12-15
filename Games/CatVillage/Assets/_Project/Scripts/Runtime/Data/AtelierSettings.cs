using System;
using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>
    /// 공방의 표: 설비의 목록과 월드의 자리. 설비의 순서가 번호다 (저장은 번호가 아니라 설비의 id 로 가리킨다).
    /// 공방은 한 지역의 풀밭에 선다: 오두막 (단계마다 그림이 다르고 선 칸들을 막는다) 과 설비마다의 칸 하나.
    /// 공방의 끝 단계, 단계마다의 값, 표지판의 칸은 ExpansionSettings 에 있다. 읽기만 하고 아무것도 바꾸지 않는다.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_AtelierSettings_New", menuName = "CatGames/CatVillage/Atelier Settings")]
    public sealed class AtelierSettings : ScriptableObject
    {
        // 공방을 짓지 않은 단계. 오두막의 그림이 없다.
        private const int BaseLevel = 0;

        [Tooltip("Region the workshop stands in.")]
        [SerializeField] private string _regionId;
        [Tooltip("Stations of the workshop and the cell each one stands on, same index in both arrays. The order is the station index.")]
        [SerializeField] private StationDefinition[] _stations = new StationDefinition[0];
        [SerializeField] private Vector2Int[] _stationCells = new Vector2Int[0];
        [Tooltip("World units the stations' feet stand below the middle of their cell. Keeps their slot dots off the road above. Less than half a cell.")]
        [SerializeField, Range(0f, 0.45f)] private float _stationDrop = 0.25f;
        [Tooltip("Cell the hut's feet stand on (the middle of its front wall).")]
        [SerializeField] private Vector2Int _hutCell;
        [Tooltip("Cells the hut blocks while it stands.")]
        [SerializeField] private Vector2Int[] _hutBlockedCells = new Vector2Int[0];
        [Tooltip("Picture of the hut at workshop level 1, 2, ... in this order. Its feet are the pivot.")]
        [SerializeField] private Sprite[] _hutSprites = new Sprite[0];
        [Tooltip("Station that already holds one ripening product when the workshop is built (the housewarming gift). None means no gift.")]
        [SerializeField] private StationDefinition _housewarmingStation;

        /// <summary>공방이 서는 지역의 id.</summary>
        public string RegionId => _regionId;

        /// <summary>설비의 수 (설비와 칸이 나란히 있는 수).</summary>
        public int StationCount => Mathf.Min(_stations.Length, _stationCells.Length);

        /// <summary>설비의 발이 칸의 가운데보다 아래로 내려서는 거리 (월드 단위, 반 칸보다 작다. 같은 칸 안이다).</summary>
        public float StationDrop => _stationDrop;

        /// <summary>오두막의 발 (앞 벽의 가운데) 이 서는 칸.</summary>
        public Vector2Int HutCell => _hutCell;

        /// <summary>오두막이 서 있는 동안 막는 칸의 수.</summary>
        public int HutBlockedCellCount => _hutBlockedCells.Length;

        /// <summary>그림이 있는 오두막의 단계의 수 (공방의 끝 단계와 같아야 한다. 빌더가 본다).</summary>
        public int HutLevelCount => _hutSprites.Length;

        /// <summary>index 번째 설비. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public StationDefinition GetStation(int index)
        {
            RequireStation(index);
            return _stations[index];
        }

        /// <summary>index 번째 설비가 서는 칸. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public Vector2Int GetStationCell(int index)
        {
            RequireStation(index);
            return _stationCells[index];
        }

        /// <summary>오두막이 막는 칸 하나. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public Vector2Int GetHutBlockedCell(int index)
        {
            if (index < 0 || index >= _hutBlockedCells.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _hutBlockedCells[index];
        }

        /// <summary>공방이 그 단계일 때의 오두막의 그림. 0 단계 이하는 null 이고, 그림이 있는 단계를 넘으면 마지막 그림이다.</summary>
        public Sprite GetHutSprite(int level)
        {
            if (level <= BaseLevel || _hutSprites.Length == 0)
            {
                return null;
            }

            return _hutSprites[Mathf.Min(level, _hutSprites.Length) - 1];
        }

        /// <summary>공방을 지은 날 한 칸이 이미 익고 있는 설비의 번호 (집들이 선물). 없으면 -1.</summary>
        public int HousewarmingStation
        {
            get
            {
                if (_housewarmingStation == null)
                {
                    return -1;
                }

                int count = StationCount;
                for (int i = 0; i < count; i++)
                {
                    if (_stations[i] == _housewarmingStation)
                    {
                        return i;
                    }
                }

                return -1;
            }
        }

        private void RequireStation(int index)
        {
            if (index < 0 || index >= StationCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
        }
    }
}
