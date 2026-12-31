using UnityEngine;

namespace CatGames.CatPool.Play
{
    /// <summary>화면의 점(pt) 하나가 몇 픽셀인가. 허브 §12 의 크기는 모두 pt 라서 화면 비율이 아니라 이것으로 맞춘다 (누르는 자리 44 pt 가 작은 폰에서 줄지 않게).</summary>
    public static class ScreenPoints
    {
        // 아이폰과 아이패드는 2배나 3배다. 3배 화면만 이보다 촘촘하다.
        private const float DenseDpi = 390f;
        private const float DenseScale = 3f;
        private const float UsualScale = 2f;

        // 맥의 창과 에디터는 보통 아이폰의 화면인 척한다
        private const float PhoneWidth = 390f;
        private const float PhoneHeight = 844f;

        public static float PixelsPerPoint
        {
            get
            {
                if (Application.platform != RuntimePlatform.IPhonePlayer) return Mathf.Min(Screen.width / PhoneWidth, Screen.height / PhoneHeight);
                return Screen.dpi >= DenseDpi ? DenseScale : UsualScale;
            }
        }
    }
}
