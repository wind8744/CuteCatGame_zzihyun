using CatGames.CatVillage.Gameplay;
using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>지역 하나의 정의. 지역의 실제 내용은 프리팹에 있다.</summary>
    [CreateAssetMenu(fileName = "SO_Region_New", menuName = "CatGames/CatVillage/Region Definition")]
    public sealed class RegionDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField] private Region _prefab;

        public string Id => _id;

        public string DisplayName => _displayName;

        public Region Prefab => _prefab;
    }
}
