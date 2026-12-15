using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>월드를 이루는 지역 목록과 시작 위치, 자고 일어나는 위치.</summary>
    [CreateAssetMenu(fileName = "SO_World_New", menuName = "CatGames/CatVillage/World Definition")]
    public sealed class WorldDefinition : ScriptableObject
    {
        [SerializeField] private RegionDefinition[] _regions;
        [SerializeField] private RegionDefinition _startRegion;
        [SerializeField] private string _startSpawnId;
        [SerializeField] private RegionDefinition _homeRegion;
        [SerializeField] private string _wakeSpawnId;

        public RegionDefinition StartRegion => _startRegion;

        public string StartSpawnId => _startSpawnId;

        /// <summary>자고 일어나는 지역 (집).</summary>
        public RegionDefinition HomeRegion => _homeRegion;

        /// <summary>집 지역에서 깨어나는 스폰 지점 (침대 옆).</summary>
        public string WakeSpawnId => _wakeSpawnId;

        public int RegionCount => _regions.Length;

        /// <summary>index 번째 지역. 순서는 월드 정의의 지역 순서다. 범위 밖이면 IndexOutOfRangeException.</summary>
        public RegionDefinition GetRegion(int index)
        {
            return _regions[index];
        }

        public bool TryGetRegion(string id, out RegionDefinition region)
        {
            for (int i = 0; i < _regions.Length; i++)
            {
                if (_regions[i] != null && _regions[i].Id == id)
                {
                    region = _regions[i];
                    return true;
                }
            }

            region = null;
            return false;
        }

        /// <summary>밭을 끝까지 넓혔을 때의 단계 (모든 지역에서 가장 높은 것). 넓어지는 흙이 없으면 0.</summary>
        public int MaxSoilLevel
        {
            get
            {
                int max = 0;
                for (int i = 0; i < _regions.Length; i++)
                {
                    if (_regions[i] != null)
                    {
                        max = Mathf.Max(max, _regions[i].MaxSoilLevel);
                    }
                }

                return max;
            }
        }

        /// <summary>밭이 그 단계일 때 모든 지역의 흙 칸의 수.</summary>
        public int GetSoilCellCount(int level)
        {
            int count = 0;
            for (int i = 0; i < _regions.Length; i++)
            {
                if (_regions[i] != null)
                {
                    count += _regions[i].GetSoilCellCount(level);
                }
            }

            return count;
        }

        /// <summary>
        /// 그 지역의 그 칸이 흙으로 열리는 밭의 단계 (RegionDefinition.GetSoilLevel). 어느 단계에도 흙이 아니거나 월드에 없는 지역이면 RegionDefinition.NotSoil.
        /// 밭의 모델이 프레임마다 묻는다. 할당이 없다.
        /// </summary>
        public int GetSoilLevel(string regionId, Vector2Int cell)
        {
            return TryGetRegion(regionId, out RegionDefinition region) ? region.GetSoilLevel(cell) : RegionDefinition.NotSoil;
        }

        /// <summary>밭이 그 단계일 때 그 지역의 그 칸이 농사를 지을 수 있는 흙이면 true. 월드에 없는 지역이면 false.</summary>
        public bool IsSoil(string regionId, Vector2Int cell, int level)
        {
            return TryGetRegion(regionId, out RegionDefinition region) && region.IsSoil(cell, level);
        }

        /// <summary>그 지역의 예전 지도의 흙 칸이 지금 옮겨 간 칸. 옮겨진 칸이 아니거나 월드에 없는 지역이면 false (RegionDefinition.TryGetMovedSoil).</summary>
        public bool TryGetMovedSoil(string regionId, Vector2Int previousCell, out Vector2Int cell)
        {
            if (TryGetRegion(regionId, out RegionDefinition region))
            {
                return region.TryGetMovedSoil(previousCell, out cell);
            }

            cell = previousCell;
            return false;
        }

        /// <summary>그 지역의 그 칸이 낚시할 수 있는 물이면 true. 월드에 없는 지역이면 false.</summary>
        public bool IsWater(string regionId, Vector2Int cell)
        {
            return TryGetRegion(regionId, out RegionDefinition region) && region.IsWater(cell);
        }
    }
}
