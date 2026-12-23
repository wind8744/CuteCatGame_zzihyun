using UnityEngine;

namespace CatGames.CatGolf.Play
{
    /// <summary>화면의 픽셀을 손의 거리(mm)로 바꾼다. 당기는 거리는 화면 크기가 아니라 mm 로 잰다 (허브 §11).</summary>
    public static class ScreenRuler
    {
        private const float MillimetersPerInch = 25.4f;

        // 기기가 모른다고 하면 (0) 가장 흔한 아이폰의 촘촘함으로 본다
        private const float LeastDpi = 50f;
        private const float UsualDpi = 460f;

        /// <summary>1 mm 의 픽셀 수.</summary>
        public static float PixelsPerMillimeter => (Screen.dpi >= LeastDpi ? Screen.dpi : UsualDpi) / MillimetersPerInch;
    }
}
