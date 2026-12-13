using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 길찾기에 덧씌우는 막힌 칸 (걸을 수 있는 칸 판정은 그대로다). 구조체로 구현해 제네릭 인자로 넘기면 박싱이 없다.
    /// </summary>
    public interface IBlockedCells
    {
        /// <summary>그 칸을 지나지 않아야 하면 true.</summary>
        bool IsBlocked(Vector2Int cell);
    }
}
