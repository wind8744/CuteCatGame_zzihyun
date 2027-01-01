using System;
using UnityEngine;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 자세 그림 한 장에서 구멍 밖으로 나오는 윗몸의 자리 (그림의 픽셀, 왼아래에서). 외곽은 그림 속의 꼬리를 뺀다: 꼬리는 따로 그린다.
    /// </summary>
    [Serializable]
    public sealed class CatHead
    {
        [Tooltip("What shows of the picture (pixels). Every corner must be visible from (Middle, Cut + 50).")]
        [SerializeField] private Vector2[] _outline;
        [Tooltip("The picture goes under the rim of the pocket here.")]
        [SerializeField] private float _cut;
        [SerializeField] private float _middle;
        [Tooltip("Half of the width that shows, whiskers and all.")]
        [SerializeField] private float _half;
        [Tooltip("Top of the ears.")]
        [SerializeField] private float _top;

        public float Half => _half;

        /// <summary>자른 그림의 피벗 (픽셀): 잘린 줄의 한가운데.</summary>
        public float Middle => _middle;
        public float Line => _cut;
        public float Height => _top - _cut;

        /// <summary>잘라 낸 그림. 피벗은 잘린 줄의 한가운데고 한 픽셀이 1 이다. 부른 쪽이 치운다.</summary>
        public Sprite Cut(Sprite whole)
        {
            const float Inside = 50f;

            // 아틀라스에 들면 투명한 가장자리가 깎인다. 깎인 만큼 옮겨 읽는다.
            Rect kept = whole.textureRect;
            Vector2 trimmed = whole.textureRectOffset;
            Vector2 low = Vector2.positiveInfinity;
            Vector2 high = Vector2.negativeInfinity;
            foreach (Vector2 corner in _outline)
            {
                low = Vector2.Min(low, corner);
                high = Vector2.Max(high, corner);
            }

            low = Vector2.Max(low, Ceil(trimmed));
            high = Vector2.Min(high, Floor(trimmed + kept.size));
            Vector2 size = high - low;
            var area = new Rect(kept.position + low - trimmed, size);
            var pivot = new Vector2((_middle - low.x) / size.x, (_cut - low.y) / size.y);
            Sprite cut = Sprite.Create(whole.texture, area, pivot, 1f, 0, SpriteMeshType.FullRect);

            var corners = new Vector2[_outline.Length + 1];
            var triangles = new ushort[_outline.Length * 3];
            for (int i = 0; i < _outline.Length; i++)
            {
                corners[i] = Vector2.Min(Vector2.Max(_outline[i], low), high) - low;
                triangles[i * 3] = (ushort)_outline.Length;
                triangles[i * 3 + 1] = (ushort)((i + 1) % _outline.Length);
                triangles[i * 3 + 2] = (ushort)i;
            }

            corners[_outline.Length] = new Vector2(_middle, _cut + Inside) - low;
            cut.OverrideGeometry(corners, triangles);
            return cut;
        }

        private static Vector2 Ceil(Vector2 value) => new Vector2(Mathf.Ceil(value.x), Mathf.Ceil(value.y));

        private static Vector2 Floor(Vector2 value) => new Vector2(Mathf.Floor(value.x), Mathf.Floor(value.y));
    }
}
