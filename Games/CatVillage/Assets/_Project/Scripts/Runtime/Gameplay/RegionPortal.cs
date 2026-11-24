using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>다른 지역으로 이어지는 칸. 고양이가 이 칸에 도착하면 대상 지역으로 넘어간다.</summary>
    public sealed class RegionPortal : MonoBehaviour
    {
        [SerializeField] private string _targetRegionId;
        [SerializeField] private string _targetSpawnId;

        public string TargetRegionId => _targetRegionId;

        public string TargetSpawnId => _targetSpawnId;
    }
}
