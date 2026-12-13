using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 탭한 점에 걸린 대상들 가운데 화면에서 앞에 보이는 것을 가린다 (M10c R3). 대상은 그 점의 칸에 섰거나, 그 보이는 그림이 그 점을 덮으면 걸린다.
    /// 앞뒤는 렌더러와 같은 순서다: 정렬 층 → 정렬 순서 → 발의 y 가 작은 것. 모두 같으면 탭한 칸에 선 것이 앞이다 (옆 칸의 그림이 살짝 넘어온 곳).
    /// TapRouter 처럼 상태가 없는 순수 로직이라 할당이 없다.
    /// </summary>
    public static class TapPicker
    {
        /// <summary>그 대상이 그 점에 걸리는가: 그 점의 칸에 섰거나 그림이 그 점을 덮는다.</summary>
        public static bool IsHit(in TapPicture picture, bool onTappedCell, Vector2 point)
        {
            return onTappedCell || picture.Covers(point);
        }

        /// <summary>a 가 b 보다 화면에서 앞에 보이면 true. 완전히 같으면 false (먼저 고른 것을 둔다).</summary>
        public static bool IsAhead(in TapPicture a, bool aOnTappedCell, in TapPicture b, bool bOnTappedCell)
        {
            if (a.LayerValue != b.LayerValue) return a.LayerValue > b.LayerValue;
            if (a.Order != b.Order) return a.Order > b.Order;

            // 발의 y 를 정확히 비교한다. 같은 줄의 것은 렌더러도 앞뒤를 정하지 않으므로 탭한 칸의 것을 앞으로 본다.
            if (a.SortY < b.SortY) return true;
            if (a.SortY > b.SortY) return false;
            return aOnTappedCell && !bOnTappedCell;
        }
    }
}
