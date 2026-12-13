using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 밭 끌기의 예약 표시 (M10c S3, 사용자 결정: 발자국, R2 에서 색·크기·발가락). 흰 발바닥 그림(SPR_FarmMark_Paw.png)을 코드로 그리고,
    /// Game 씬의 Farming 아래에 FarmQueueMarks 와 그 본 발자국 하나를 놓는다. 색과 진하기는 렌더러의 색으로 입힌다.
    /// 같은 입력이면 같은 바이트를 쓴다 (빌더를 두 번 돌려도 같다).
    /// </summary>
    internal static class PlaceholderFarmMarks
    {
        internal const string SpritesFolder = PlaceholderWorldBuilder.ProjectRoot + "/Art/Sprites/Marks";
        internal const string PawSpritePath = SpritesFolder + "/SPR_FarmMark_Paw.png";

        // Game 씬의 오브젝트 이름. 테스트가 이 이름으로 찾는다.
        internal const string MarksObjectName = "FarmMarks";
        private const string TemplateObjectName = "Paw";

        // 그림의 한 변 (픽셀)과 그 픽셀이 한 칸에 몇 개인가. 새 그림의 규격(PaintedArtRules)과 같은 100 픽셀 = 1 칸이라, 발자국은 칸의 0.64 안에 든다.
        private const int CanvasSize = 64;

        // 발바닥의 크기 (픽셀). 시안(sheet_marks A)의 비율 그대로다: 큰 볼록살과 발가락 넷, 위아래로 캔버스의 약 4/5.
        private const float PawScale = 40f;

        // 가장자리를 부드럽게 하는 한 픽셀 안의 표본 수 (한 변). 4 × 4 = 16 표본.
        private const int Supersample = 4;

        // 밭 그림(흙 2, 작물 3)과 꾸미기(4) 위, 고양이(9) 아래.
        private const int MarkSortingOrder = 5;

        // 옅은 민트 (M10c R2). 길에 찍힌 포털의 발자국 장식(SPR_Tile_PortalPaw, 주황빛 갈색)과 색으로 갈리고, 핫바의 고른 테(민트)처럼 "고른 것" 으로 읽힌다.
        // 다음 차례는 크게(1.15 배) 진하게(0.95), 나머지는 옅게(0.45) 찍어 한눈에 다음 칸이 보인다.
        private static readonly Color MarkColor = new Color(186f / 255f, 238f / 255f, 214f / 255f, 1f);
        private const float NextAlpha = 0.95f;
        private const float RestAlpha = 0.45f;
        private const float NextScale = 1.15f;

        // 발바닥의 타원들: 중심 (x, y) 와 반지름 (rx, ry), PawScale 에 대한 비율이고 y 는 위가 +다 (발가락이 위를 본다).
        // 발가락을 키우고(M10c R2: 0.15 × 0.18 -> 0.19 × 0.22) 서로 닿지 않게 바깥으로 벌려, 작게 보여도 끈 방향이 읽힌다.
        private static readonly float[,] PawEllipses =
        {
            { 0f, -0.28f, 0.42f, 0.34f },
            { -0.5f, 0.18f, 0.19f, 0.22f },
            { -0.21f, 0.48f, 0.19f, 0.22f },
            { 0.21f, 0.48f, 0.19f, 0.22f },
            { 0.5f, 0.18f, 0.19f, 0.22f },
        };

        /// <summary>발자국 그림을 쓰고 임포트한다. 이미 있으면 같은 바이트로 덮어쓴다.</summary>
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

        /// <summary>Game 씬의 parent 아래에 예약 표시를 놓고 돌려준다. 본 발자국 하나는 꺼진 채로 저장하고, 풀은 실행할 때 FarmQueueMarks 가 만든다.</summary>
        internal static FarmQueueMarks CreateMarks(Transform parent, GameSettings settings)
        {
            Sprite paw = LoadRequiredAsset<Sprite>(PawSpritePath);

            var marksObject = new GameObject(MarksObjectName);
            marksObject.transform.SetParent(parent, false);
            var marks = marksObject.AddComponent<FarmQueueMarks>();

            var templateObject = new GameObject(TemplateObjectName);
            templateObject.transform.SetParent(marksObject.transform, false);
            var renderer = templateObject.AddComponent<SpriteRenderer>();
            renderer.sprite = paw;
            renderer.sortingOrder = MarkSortingOrder;
            renderer.enabled = false;

            SetObject(marks, "_template", renderer);
            SetObject(marks, "_settings", settings);
            SetColor(marks, "_color", MarkColor);
            SetFloat(marks, "_nextAlpha", NextAlpha);
            SetFloat(marks, "_restAlpha", RestAlpha);
            SetFloat(marks, "_nextScale", NextScale);
            return marks;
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
