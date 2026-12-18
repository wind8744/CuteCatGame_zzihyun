using UnityEngine;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 큰 화면에서 두 엄지의 조작을 손의 크기에 맞춘다 (허브 §6.1). 화면의 그림은 캔버스의 단위로 놓여 화면이 크면 함께 커지지만 엄지는 그대로다:
    /// iPad 에서는 스틱을 끝까지 미는 거리가 폰의 두 배를 넘는다. 스틱의 거리를 밀리미터로 재어, 상한을 넘으면 넘는 만큼 줄이는 배율을 낸다.
    /// </summary>
    public static class ControlSize
    {
        private const float MmPerInch = 25.4f;

        // 손에 드는 기기의 화면 대각선 (인치). 기기가 알려 준 DPI 로 잰 대각선이 이 밖이면 그 값을 믿지 않는다.
        private const float MinInches = 3f;
        private const float MaxInches = 15f;

        // DPI 를 모를 때: 짧은 변 ÷ 긴 변이 이보다 크면 태블릿의 화면비로 보고 흔한 태블릿의 값을 쓴다. 폰의 화면비면 줄이지 않는다.
        private const float TabletAspect = 0.62f;
        private const float TabletDpi = 264f;

        /// <summary>
        /// 조작의 그림과 스틱의 거리에 곱할 배율 (minScale..1). radiusUnits 는 스틱을 끝까지 미는 거리(캔버스 단위), pixelsPerUnit 은 캔버스의 배율,
        /// screenPixels 는 화면의 크기, dpi 는 기기가 알려 준 값이다 (0 이거나 터무니없으면 화면비로 짐작한다).
        /// </summary>
        public static float Scale(float radiusUnits, float pixelsPerUnit, Vector2 screenPixels, float dpi, float maxTravelMm, float minScale)
        {
            float trusted = TrustedDpi(dpi, screenPixels);
            if (trusted <= 0f || radiusUnits <= 0f || pixelsPerUnit <= 0f) return 1f;
            float travelMm = radiusUnits * pixelsPerUnit / trusted * MmPerInch;
            return Mathf.Clamp(maxTravelMm / travelMm, minScale, 1f);
        }

        /// <summary>믿을 수 있는 DPI. 알 수 없고 폰의 화면비면 0 이다 (줄이지 않는다).</summary>
        public static float TrustedDpi(float dpi, Vector2 screenPixels)
        {
            float longSide = Mathf.Max(screenPixels.x, screenPixels.y);
            float shortSide = Mathf.Min(screenPixels.x, screenPixels.y);
            if (longSide <= 0f) return 0f;
            if (dpi > 0f && !float.IsInfinity(dpi))
            {
                float inches = screenPixels.magnitude / dpi;
                if (inches >= MinInches && inches <= MaxInches) return dpi;
            }

            return shortSide / longSide >= TabletAspect ? TabletDpi : 0f;
        }
    }
}
