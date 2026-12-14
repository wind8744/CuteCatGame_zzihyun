using UnityEngine;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 조이스틱 원판이 월드의 한 점(고양이 몸의 가운데)을 덮는지 (M10d R3). 화면 조이스틱과 첫 만남의 쉬는 자리 원판이 같이 쓴다.
    /// 게임플레이를 모른다: 지켜볼 Transform 과 월드 카메라만 받는다. 할당하지 않는다.
    /// </summary>
    internal static class StickCover
    {
        /// <summary>캔버스의 화면 좌표를 잴 카메라 (Overlay 면 null). 그리는 방식이 바뀔 수 있어(시험의 폰 화면) 부를 때마다 본다.</summary>
        internal static Camera EventCamera(Canvas canvas)
        {
            return canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        }

        /// <summary>
        /// disc(동그란 원판, 캔버스 안)가 watched 의 발에서 height 위의 점을 덮으면 true. 지켜볼 것이나 카메라가 없으면 false.
        /// 원판의 중심에서 그 점까지가 원판의 반지름 이하이면 덮었다고 본다.
        /// </summary>
        internal static bool Covers(RectTransform disc, Camera canvasCamera, Transform watched, Camera worldCamera, float height)
        {
            if (watched == null || worldCamera == null)
            {
                return false;
            }

            Vector3 screen = worldCamera.WorldToScreenPoint(watched.position + Vector3.up * height);
            if (screen.z < 0f
                || !RectTransformUtility.ScreenPointToLocalPointInRectangle(disc, screen, canvasCamera, out Vector2 local))
            {
                return false;
            }

            Rect rect = disc.rect;
            return (local - rect.center).sqrMagnitude <= rect.width * rect.width * 0.25f;
        }
    }
}
