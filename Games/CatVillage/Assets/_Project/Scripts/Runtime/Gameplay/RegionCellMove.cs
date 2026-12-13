using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>예전 지도의 칸(흙, 채집 자리)이 지금 지도의 어느 칸으로 옮겨졌는지 묻는다. 옮겨진 칸이 아니면 false.</summary>
    public delegate bool RegionCellMove(string regionId, Vector2Int previousCell, out Vector2Int cell);
}
