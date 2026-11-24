using UnityEngine;
using CatGames.CatVillage.Gameplay;

namespace CatGames.CatVillage.Data
{
    /// <summary>지역 하나의 정의. 지역의 실제 내용은 프리팹에 있다.</summary>
    [CreateAssetMenu(fileName = "SO_Region_New", menuName = "CatGames/CatVillage/Region Definition")]
    public sealed class RegionDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField] private Region _prefab;
        [SerializeField] private bool _isIndoor;

        public string Id => _id;

        public string DisplayName => _displayName;

        public Region Prefab => _prefab;

        /// <summary>실내 지역이면 true. 실내는 시간과 무관한 고정 조명을 쓴다.</summary>
        public bool IsIndoor => _isIndoor;
    }
}
