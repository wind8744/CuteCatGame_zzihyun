using UnityEngine;

namespace CatGames.Sharing
{
    /// <summary>
    /// 공유 창이 가리킬 화면의 자리: 화면의 폭과 높이를 1 로 본 네모이고 왼쪽 위가 (0, 0) 이다 (UIKit 의 방향). 넓이가 없으면 자리가 없다는 뜻이다 (화면 가운데).
    /// 픽셀이 아니라 비율로 건넨다: 네이티브 쪽의 뷰는 포인트로 재고 렌더 배율이 기기마다 다르다.
    /// </summary>
    public readonly struct ShareAnchor
    {
        private ShareAnchor(float x, float y, float width, float height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        /// <summary>자리가 없다: 창이 화면 가운데에 뜬다.</summary>
        public static ShareAnchor None => default;

        public float X { get; }
        public float Y { get; }
        public float Width { get; }
        public float Height { get; }

        /// <summary>가리킬 자리가 있는가.</summary>
        public bool HasArea => Width > 0f && Height > 0f;

        /// <summary>
        /// Unity 의 화면 픽셀 (왼쪽 아래가 원점) 로 잰 네모를 자리로 바꾼다. 화면 밖으로 나간 부분은 잘라 낸다.
        /// 화면의 크기가 없거나 네모가 화면과 겹치지 않으면 None 이다 (그래도 창은 뜬다).
        /// </summary>
        public static ShareAnchor FromScreen(Rect pixels, float screenWidth, float screenHeight)
        {
            if (!(screenWidth > 0f) || !(screenHeight > 0f)) return None;
            float left = Mathf.Clamp(Mathf.Min(pixels.xMin, pixels.xMax), 0f, screenWidth);
            float right = Mathf.Clamp(Mathf.Max(pixels.xMin, pixels.xMax), 0f, screenWidth);
            float bottom = Mathf.Clamp(Mathf.Min(pixels.yMin, pixels.yMax), 0f, screenHeight);
            float top = Mathf.Clamp(Mathf.Max(pixels.yMin, pixels.yMax), 0f, screenHeight);

            // NaN 은 어느 견줌에서도 거짓이다
            if (!(right > left) || !(top > bottom)) return None;
            return new ShareAnchor(left / screenWidth, (screenHeight - top) / screenHeight, (right - left) / screenWidth, (top - bottom) / screenHeight);
        }
    }
}
