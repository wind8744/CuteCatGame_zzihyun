using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CatGames.CatGolf.View
{
    /// <summary>덮치는 동안의 어둠: 가운데보다 가장자리가 짙은 네모 한 장. 부드럽게 번지기만 하는 그림이라 파일로 두지 않고 코드로 만든다.</summary>
    internal sealed class Vignette : IDisposable
    {
        private const int Size = 128;
        private const float Half = Size * 0.5f;
        private const float MiddleAlpha = 0.5f;
        private const float InnerRadius = 0.45f;

        private readonly Texture2D _texture;

        public Vignette()
        {
            _texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float radius = new Vector2((x + 0.5f - Half) / Half, (y + 0.5f - Half) / Half).magnitude;
                    float alpha = Mathf.SmoothStep(MiddleAlpha, 1f, (radius - InnerRadius) / (1f - InnerRadius));
                    pixels[y * Size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            _texture.SetPixels32(pixels);
            _texture.Apply(false, true);
            Sprite = Sprite.Create(_texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), Size);
            Sprite.hideFlags = HideFlags.HideAndDontSave;
        }

        /// <summary>한 변이 1 u 인 흰 네모. 색은 쓰는 쪽이 입힌다.</summary>
        public Sprite Sprite { get; }

        public void Dispose()
        {
            Object.Destroy(Sprite);
            Object.Destroy(_texture);
        }
    }
}
