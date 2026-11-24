using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>월드를 이루는 지역 목록과 시작 위치.</summary>
    [CreateAssetMenu(fileName = "SO_World_New", menuName = "CatGames/CatVillage/World Definition")]
    public sealed class WorldDefinition : ScriptableObject
    {
        [SerializeField] private RegionDefinition[] _regions;
        [SerializeField] private RegionDefinition _startRegion;
        [SerializeField] private string _startSpawnId;

        public RegionDefinition StartRegion => _startRegion;

        public string StartSpawnId => _startSpawnId;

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
    }
}
