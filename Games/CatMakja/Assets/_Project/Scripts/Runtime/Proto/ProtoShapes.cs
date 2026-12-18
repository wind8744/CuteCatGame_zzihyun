using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Proto
{
    /// <summary>
    /// 임시 판의 도형 (S1): 그림 에셋 없이 코드로 그린 흰 스프라이트 몇 장. 색은 쓰는 쪽이 입힌다.
    /// 정식 그림이 들어온 뒤에는 ProtoMatch 씬과 임시 HUD 만 쓴다.
    /// </summary>
    public sealed class ProtoShapes : IDisposable
    {
        private const int Size = 64;
        private const float Half = Size * 0.5f;
        private const float RingInner = 0.78f;
        private const int Dashes = 8;
        private const int StarPoints = 8;
        private const float StarInner = 0.45f;
        private const float EdgeSoftness = 1.5f;
        private const int ShapeCount = 6;

        private readonly Texture2D[] _textures = new Texture2D[ShapeCount];
        private readonly Sprite[] _sprites = new Sprite[ShapeCount];
        private int _count;

        public ProtoShapes()
        {
            Square = Make((x, y) => 1f);
            Disc = Make((x, y) => Edge(1f - Radius(x, y)));
            Ring = Make((x, y) => Edge(1f - Radius(x, y)) * Edge(Radius(x, y) - RingInner));
            DashedRing = Make((x, y) =>
            {
                float turn = Mathf.Atan2(y, x) / (2f * Mathf.PI) * Dashes;
                bool on = turn - Mathf.Floor(turn) < 0.5f;
                return on ? Edge(1f - Radius(x, y)) * Edge(Radius(x, y) - RingInner) : 0f;
            });
            Triangle = Make((x, y) =>
            {
                // 아래를 가리키는 세모 (화살과 깃발)
                float t = (y + 1f) * 0.5f;
                return Mathf.Abs(x) <= t ? 1f : 0f;
            });
            Star = Make((x, y) =>
            {
                float turn = Mathf.Atan2(y, x) / (2f * Mathf.PI) * StarPoints;
                float spike = Mathf.Abs(turn - Mathf.Floor(turn) - 0.5f) * 2f;
                float reach = Mathf.Lerp(1f, StarInner, spike);
                return Edge(reach - Radius(x, y));
            });
        }

        /// <summary>한 변이 1 u 인 네모.</summary>
        public Sprite Square { get; }

        /// <summary>지름 1 u 의 동그라미.</summary>
        public Sprite Disc { get; }

        /// <summary>이어진 고리 (우리 편).</summary>
        public Sprite Ring { get; }

        /// <summary>끊긴 고리 (상대 편).</summary>
        public Sprite DashedRing { get; }

        public Sprite Triangle { get; }

        /// <summary>맞은 자리의 별.</summary>
        public Sprite Star { get; }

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
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pixels = new Color32[Size * Size];
            for (int py = 0; py < Size; py++)
            {
                for (int px = 0; px < Size; px++)
                {
                    float x = (px + 0.5f - Half) / Half;
                    float y = (py + 0.5f - Half) / Half;
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha(x, y)) * 255f);
                    pixels[py * Size + px] = new Color32(255, 255, 255, a);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), Size);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            _textures[_count] = texture;
            _sprites[_count] = sprite;
            _count++;
            return sprite;
        }
    }
}
