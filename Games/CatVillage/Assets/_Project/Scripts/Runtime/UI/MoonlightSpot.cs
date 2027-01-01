using UnityEngine;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 정산 때의 밤 (NightBackdrop) 에서 침대 곁의 달빛이 놓일 자리를 셰이더 (SH_NightBackdrop 의 _Moon) 의 값으로 센다 (M10h S8c).
    /// 화면의 자리는 뷰포트의 비율 (왼쪽 아래 0, 오른쪽 위 1) 로 받는다: 화면비와 집의 크기가 달라도 같은 셈이다.
    /// </summary>
    public static class MoonlightSpot
    {
        /// <summary>
        /// bed 는 침대 칸의 가운데, cell 은 한 칸의 가로·세로, frame 은 밤을 그리는 사각형이다 (모두 뷰포트의 비율).
        /// moon 의 xy 는 그 사각형 안에서의 침대의 자리 (0–1), zw 는 그 사각형의 가로·세로 (칸) 다:
        /// 사각형 안의 점 p (0–1) 는 침대에서 (p - xy) * zw 칸 떨어져 있다. 칸이나 사각형에 넓이가 없으면 false 를 돌려준다 (달빛을 두지 않는다).
        /// </summary>
        public static bool TryCompute(Vector2 bed, Vector2 cell, Rect frame, out Vector4 moon)
        {
            if (cell.x <= 0f || cell.y <= 0f || frame.width <= 0f || frame.height <= 0f)
            {
                moon = default;
                return false;
            }

            moon = new Vector4(
                (bed.x - frame.xMin) / frame.width,
                (bed.y - frame.yMin) / frame.height,
                frame.width / cell.x,
                frame.height / cell.y);
            return true;
        }
    }
}
