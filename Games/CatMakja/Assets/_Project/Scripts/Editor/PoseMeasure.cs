using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using CatGames.CatMakja.Data;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Editor
{
    /// <summary>고양이 자세 그림의 픽셀에서 정수리와 몸의 가운데를 잰다. 그림을 새로 뽑아도 깃발이 머리를 따라간다.</summary>
    internal static class PoseMeasure
    {
        // 이보다 옅은 픽셀은 가장자리의 번짐이라 재지 않는다
        private const byte SolidAlpha = 128;

        // 맨 위에서 이만큼을 머리로 본다 (귀 둘이 다 들고 몸통과 꼬리는 들지 않는 높이)
        private const int HeadRows = 60;

        public static PoseAnchor Measure(Sprite sprite)
        {
            return Measure(sprite, out _);
        }

        /// <summary>reach 는 발바닥 가운데에서 옆으로 가장 멀리 나간 거리다 (u).</summary>
        public static PoseAnchor Measure(Sprite sprite, out float reach)
        {
            return Measure(sprite, out reach, out _);
        }

        /// <summary>reach 는 발바닥 가운데에서 옆으로 가장 멀리 나간 거리, left 는 그림의 왼쪽(오른쪽을 보는 옆모습의 꼬리 쪽)으로 나간 거리다 (u).</summary>
        public static PoseAnchor Measure(Sprite sprite, out float reach, out float left)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                string path = AssetDatabase.GetAssetPath(sprite);
                if (!texture.LoadImage(File.ReadAllBytes(FileUtil.GetPhysicalPath(path)))) throw new InvalidOperationException("PNG 로 읽을 수 없다: " + path);
                Color32[] pixels = texture.GetPixels32();
                RectInt body = Bounds(pixels, texture.width, 0, texture.height);
                RectInt head = Bounds(pixels, texture.width, body.yMax - HeadRows, body.yMax);
                Vector2 pivot = sprite.pivot;
                float scale = 1f / sprite.pixelsPerUnit;
                reach = Mathf.Max(pivot.x - body.xMin, body.xMax - pivot.x) * scale;
                left = (pivot.x - body.xMin) * scale;
                return new PoseAnchor(
                    new Vector2(head.center.x - pivot.x, body.yMax - pivot.y) * scale,
                    (body.center - pivot) * scale);
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        private static RectInt Bounds(Color32[] pixels, int width, int fromRow, int toRow)
        {
            int left = width, right = -1, bottom = toRow, top = -1;
            for (int y = Mathf.Max(0, fromRow); y < toRow; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (pixels[y * width + x].a < SolidAlpha) continue;
                    left = Mathf.Min(left, x);
                    right = Mathf.Max(right, x);
                    bottom = Mathf.Min(bottom, y);
                    top = Mathf.Max(top, y);
                }
            }

            if (right < 0) throw new InvalidOperationException("빈 그림이다");
            return new RectInt(left, bottom, right - left + 1, top - bottom + 1);
        }
    }
}
