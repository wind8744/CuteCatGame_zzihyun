using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 조이스틱 손잡이의 흰 발바닥 그림(SPR_Stick_Paw.png)을 코드로 그린다 (M10d, 사용자 결정 §9 168: 크림 원판 + 발바닥 손잡이).
    /// 그림은 M10c 밭 끌기의 발자국과 같은 모양이다 (그 표시는 M10d S5 에서 지웠다). 색은 이미지의 색으로 입힌다.
    /// 같은 입력이면 같은 바이트를 쓴다 (빌더를 두 번 돌려도 같다).
    /// </summary>
    internal static class PlaceholderStickPaw
    {
        internal const string SpritesFolder = PlaceholderWorldBuilder.ProjectRoot + "/Art/Sprites/Marks";
        internal const string PawSpritePath = SpritesFolder + "/SPR_Stick_Paw.png";

        // 그림의 한 변 (픽셀)과 그 픽셀이 한 칸에 몇 개인가. 새 그림의 규격(PaintedArtRules)과 같은 100 픽셀 = 1 칸이라, 발자국은 칸의 0.64 안에 든다.
        private const int CanvasSize = 64;

        // 발바닥의 크기 (픽셀). 시안(sheet_marks A)의 비율 그대로다: 큰 볼록살과 발가락 넷, 위아래로 캔버스의 약 4/5.
        private const float PawScale = 40f;

        // 가장자리를 부드럽게 하는 한 픽셀 안의 표본 수 (한 변). 4 × 4 = 16 표본.
        private const int Supersample = 4;

        // 발바닥의 타원들: 중심 (x, y) 와 반지름 (rx, ry), PawScale 에 대한 비율이고 y 는 위가 +다 (발가락이 위를 본다).
        // 발가락을 키우고(M10c R2: 0.15 × 0.18 -> 0.19 × 0.22) 서로 닿지 않게 바깥으로 벌려, 작게 보여도 발바닥으로 읽힌다.
        private static readonly float[,] PawEllipses =
        {
            { 0f, -0.28f, 0.42f, 0.34f },
            { -0.5f, 0.18f, 0.19f, 0.22f },
            { -0.21f, 0.48f, 0.19f, 0.22f },
            { 0.21f, 0.48f, 0.19f, 0.22f },
            { 0.5f, 0.18f, 0.19f, 0.22f },
        };

        /// <summary>발바닥 그림을 쓰고 임포트한다. 이미 있으면 같은 바이트로 덮어쓴다.</summary>
        internal static Sprite BuildArt()
        {
            EnsureFolder(SpritesFolder);
            var texture = new Texture2D(CanvasSize, CanvasSize, TextureFormat.RGBA32, false);
            texture.SetPixels32(PaintPaw());
            texture.Apply();
            File.WriteAllBytes(PawSpritePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(PawSpritePath, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(PawSpritePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PaintedArtRules.PixelsPerUnit;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PawSpritePath);
            if (sprite == null)
            {
                throw new InvalidOperationException("스프라이트를 불러올 수 없다: " + PawSpritePath);
            }

            return sprite;
        }

        // 흰 발바닥. 색은 렌더러가 입힌다. 픽셀마다 표본의 몇이 타원 안인가로 알파를 정한다 (가장자리가 부드럽다).
        private static Color32[] PaintPaw()
        {
            var pixels = new Color32[CanvasSize * CanvasSize];
            float center = CanvasSize * 0.5f;
            int samples = Supersample * Supersample;
            for (int y = 0; y < CanvasSize; y++)
            {
                for (int x = 0; x < CanvasSize; x++)
                {
                    int inside = 0;
                    for (int sy = 0; sy < Supersample; sy++)
                    {
                        for (int sx = 0; sx < Supersample; sx++)
                        {
                            float px = (x + (sx + 0.5f) / Supersample - center) / PawScale;
                            float py = (y + (sy + 0.5f) / Supersample - center) / PawScale;
                            if (InsidePaw(px, py))
                            {
                                inside++;
                            }
                        }
                    }

                    byte alpha = (byte)(inside * byte.MaxValue / samples);
                    pixels[y * CanvasSize + x] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, alpha);
                }
            }

            return pixels;
        }

        private static bool InsidePaw(float x, float y)
        {
            for (int i = 0; i < PawEllipses.GetLength(0); i++)
            {
                float dx = (x - PawEllipses[i, 0]) / PawEllipses[i, 2];
                float dy = (y - PawEllipses[i, 1]) / PawEllipses[i, 3];
                if (dx * dx + dy * dy <= 1f)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
