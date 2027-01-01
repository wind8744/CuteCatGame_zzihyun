using UnityEngine;
using UnityEngine.Tilemaps;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 타일맵을 고치지 않고 재는 도우미 (M10h S8). 프리팹 에셋의 타일맵에 Tilemap.CompressBounds 를 부르면 에셋의 m_Origin·m_Size 가 줄어든 채 남아,
    /// 다음 에셋 저장 때 지역 프리팹이 빌더의 결과와 다르게 다시 쓰인다. 에셋을 읽는 시험은 이것으로 잰다.
    /// </summary>
    internal static class TilemapProbe
    {
        /// <summary>타일이 놓인 칸만 감싸는 상자. CompressBounds 뒤의 cellBounds 와 같은 값이다. 타일이 없으면 크기가 0 인 상자.</summary>
        internal static BoundsInt TileBounds(Tilemap tilemap)
        {
            bool hasTile = false;
            Vector3Int min = Vector3Int.zero;
            Vector3Int max = Vector3Int.zero;
            foreach (Vector3Int cell in tilemap.cellBounds.allPositionsWithin)
            {
                if (!tilemap.HasTile(cell))
                {
                    continue;
                }

                min = hasTile ? Vector3Int.Min(min, cell) : cell;
                max = hasTile ? Vector3Int.Max(max, cell) : cell;
                hasTile = true;
            }

            return hasTile ? new BoundsInt(min, max - min + Vector3Int.one) : new BoundsInt(Vector3Int.zero, Vector3Int.zero);
        }
    }
}
