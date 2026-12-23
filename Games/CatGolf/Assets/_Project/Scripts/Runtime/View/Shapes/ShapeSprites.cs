using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CatGames.CatGolf.View
{
    /// <summary>그림 에셋 없이 코드로 그린 흰 스프라이트 몇 장. 색은 쓰는 쪽이 입힌다. 어둠(Vignette)말고는 아직 그리지 않은 홀(ShapeRoom)만 쓴다.</summary>
    public sealed class ShapeSprites : IDisposable
    {
        private const int Size = 128;
        private const float Half = Size * 0.5f;
        private const float EdgeSoftness = 1.5f;
        private const float RingInner = 0.84f;
        private const float VignetteMiddle = 0.5f;
        private const float VignetteInner = 0.45f;
        private const int ShapeCount = 5;

        private readonly Texture2D[] _textures = new Texture2D[ShapeCount];
        private readonly Sprite[] _sprites = new Sprite[ShapeCount];
        private int _count;

        public ShapeSprites()
        {
            Square = Make((x, y) => 1f);
            Disc = Make((x, y) => Edge(1f - Radius(x, y)));
            Ring = Make((x, y) => Edge(1f - Radius(x, y)) * Edge(Radius(x, y) - RingInner));
            Triangle = Make((x, y) => Edge((1f - y) * 0.5f - Mathf.Abs(x)));
            Vignette = Make((x, y) => Mathf.SmoothStep(VignetteMiddle, 1f, (Radius(x, y) - VignetteInner) / (1f - VignetteInner)));
        }

        /// <summary>한 변이 1 인 네모.</summary>
        public Sprite Square { get; }

        /// <summary>지름 1 의 동그라미.</summary>
        public Sprite Disc { get; }
        public Sprite Ring { get; }

        /// <summary>위를 가리키는 세모. 밑변과 높이가 1 이다.</summary>
        public Sprite Triangle { get; }

        /// <summary>가운데보다 가장자리가 짙은 네모. 덮치는 동안의 어둠이다.</summary>
        public Sprite Vignette { get; }

        public void Dispose()
        {
            for (int i = 0; i < _count; i++)
            {
                Object.Destroy(_sprites[i]);
                Object.Destroy(_textures[i]);
            }

            _count = 0;
        }

        private static float Radius(float x, float y)
        {
            return Mathf.Sqrt(x * x + y * y);
        }

        // 가장자리를 한두 픽셀 부드럽게
        private static float Edge(float inside)
        {
            return Mathf.Clamp01(inside * Half / EdgeSoftness);
        }

        private Sprite Make(Func<float, float, float> alpha)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pixels = new Color32[Size * Size];
            for (int py = 0; py < Size; py++)
            {
                for (int px = 0; px < Size; px++)
                {
                    float a = alpha((px + 0.5f - Half) / Half, (py + 0.5f - Half) / Half);
                    pixels[py * Size + px] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), Size);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            _textures[_count] = texture;
            _sprites[_count] = sprite;
            _count++;
            return sprite;
        }
    }
}
