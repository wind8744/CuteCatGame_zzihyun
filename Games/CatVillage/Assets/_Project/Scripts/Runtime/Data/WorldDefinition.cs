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

        /// <summary>그 지역의 그 칸이 농사를 지을 수 있는 흙이면 true. 월드에 없는 지역이면 false.</summary>
        public bool IsSoil(string regionId, Vector2Int cell)
        {
            return TryGetRegion(regionId, out RegionDefinition region) && region.IsSoil(cell);
        }

        /// <summary>그 지역의 그 칸이 낚시할 수 있는 물이면 true. 월드에 없는 지역이면 false.</summary>
        public bool IsWater(string regionId, Vector2Int cell)
        {
            return TryGetRegion(regionId, out RegionDefinition region) && region.IsWater(cell);
        }
    }
}
