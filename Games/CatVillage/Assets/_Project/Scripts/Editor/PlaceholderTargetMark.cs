using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 동작 버튼의 대상 표시 (M10d S2, 사용자 결정 §9 168 의 A: 크림 모서리 꺾쇠). 왼쪽 아래 모서리 꺾쇠 그림(SPR_TargetMark_Corner.png)을 코드로 그리고,
    /// Game 씬의 World 아래에 ActionTargetMark 와 꺾쇠 넷을 놓는다. 같은 입력이면 같은 바이트를 쓴다 (빌더를 두 번 돌려도 같다).
    /// </summary>
    internal static class PlaceholderTargetMark
    {
        internal const string CornerSpritePath = PlaceholderStickPaw.SpritesFolder + "/SPR_TargetMark_Corner.png";

        // Game 씬의 오브젝트 이름. 테스트가 이 이름으로 찾는다.
        internal const string MarkObjectName = "ActionTargetMark";

        private static readonly string[] s_cornerNames = { "BottomLeft", "BottomRight", "TopLeft", "TopRight" };

        // 그림의 한 변 (px, 100 px = 1 칸). 꺾쇠의 팔은 칸의 약 3 분의 1 이다.
        private const int CanvasSize = 40;

        // 팔의 굵기(크림 속)와 갈색 겉선의 굵기 (px). 풀밭·흙·바닥 어디서나 읽히게 겉선을 두른다.
        // 겉선은 3.5 (M10d R3: 2.5 는 크림 벽·마루의 실내에서 꺾쇠가 바닥에 묻혔다).
        private const float ArmWidth = 7f;
        private const float OutlineWidth = 3.5f;

        // 꺾인 점(그림의 피벗)과 팔의 끝 (px, 왼쪽 아래가 원점). 팔은 오른쪽과 위로 뻗는다.
        private const float CornerAt = 7f;
        private const float ArmEnd = 33f;
        private const int Supersample = 4;

        // 서 있는 것(고양이·작물·시설, 9)과 한 순서다 (M10f 고침 6). 아래 둘과 위 둘을 따로 묶어 ActionTargetMark 가 묶음의 y 로 앞뒤를 정한다:
        // 한 층 아래에 두면 옆 칸의 큰 작물과 대상 뒤의 집이 꺾쇠를 덮고, 한 층 위에 두면 꺾쇠가 고양이의 얼굴을 덮는다.
        internal const int MarkSortingOrder = PaintedArtRules.CharacterSortingOrder;
        private static readonly string[] s_rowNames = { "Bottom", "Top" };

        // 크림 속과 갈색 겉선 (UI 키트의 크림·테와 같은 계열).
        private static readonly Color32 s_fill = new Color32(255, 247, 226, 255);
        private static readonly Color32 s_outline = new Color32(110, 74, 50, 255);

        /// <summary>꺾쇠 그림을 쓰고 임포트한다. 이미 있으면 같은 바이트로 덮어쓴다.</summary>
        internal static Sprite BuildArt()
        {
            EnsureFolder(PlaceholderStickPaw.SpritesFolder);
            var texture = new Texture2D(CanvasSize, CanvasSize, TextureFormat.RGBA32, false);
            texture.SetPixels32(PaintCorner());
            texture.Apply();
            File.WriteAllBytes(CornerSpritePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(CornerSpritePath, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(CornerSpritePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PaintedArtRules.PixelsPerUnit;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;

            // 피벗은 꺾인 점이다: 꺾쇠를 감쌀 사각형의 모서리에 놓고, 다른 모서리는 피벗을 축으로 뒤집는다.
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.spritePivot = new Vector2(CornerAt / CanvasSize, CornerAt / CanvasSize);
            importer.SaveAndReimport();

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CornerSpritePath);
            if (sprite == null)
            {
                throw new InvalidOperationException("스프라이트를 불러올 수 없다: " + CornerSpritePath);
            }

            return sprite;
        }

        /// <summary>Game 씬의 parent 아래에 대상 표시를 놓고 돌려준다. 꺾쇠는 꺼진 채로 저장하고 ActionTargetMark 가 켠다.</summary>
        internal static ActionTargetMark CreateMark(
            Transform parent, PlayerController player, WorldController world, PetController pets, ControlSettings controls)
        {
            Sprite corner = LoadRequiredAsset<Sprite>(CornerSpritePath);
            var markObject = new GameObject(MarkObjectName);
            markObject.transform.SetParent(parent, false);
            var mark = markObject.AddComponent<ActionTargetMark>();

            var rows = new List<Object>();
            for (int i = 0; i < s_rowNames.Length; i++)
            {
                var rowObject = new GameObject(s_rowNames[i]);
                rowObject.transform.SetParent(markObject.transform, false);
                rowObject.AddComponent<SortingGroup>().sortingOrder = MarkSortingOrder;
                rows.Add(rowObject.transform);
            }

            // 꺾쇠의 차례는 왼쪽 아래, 오른쪽 아래, 왼쪽 위, 오른쪽 위다: 앞의 둘이 아래 줄이다.
            int columns = s_cornerNames.Length / s_rowNames.Length;
            var corners = new List<Object>();
            for (int i = 0; i < s_cornerNames.Length; i++)
            {
                var cornerObject = new GameObject(s_cornerNames[i]);
                cornerObject.transform.SetParent((Transform)rows[i / columns], false);
                var renderer = cornerObject.AddComponent<SpriteRenderer>();
                renderer.sprite = corner;
                renderer.sortingOrder = MarkSortingOrder;
                renderer.enabled = false;
                corners.Add(renderer);
            }

            SetObject(mark, "_player", player);
            SetObject(mark, "_world", world);
            SetObject(mark, "_pets", pets);
            SetObject(mark, "_settings", controls);
            SetObjectArray(mark, "_corners", corners);
            SetObjectArray(mark, "_rows", rows);
            return mark;
        }

        // 왼쪽 아래 모서리 꺾쇠: 꺾인 점에서 오른쪽·위로 뻗은 둥근 끝의 두 팔. 갈색 겉선 안에 크림 속.
        private static Color32[] PaintCorner()
        {
            var pixels = new Color32[CanvasSize * CanvasSize];
            var corner = new Vector2(CornerAt, CornerAt);
            var right = new Vector2(ArmEnd, CornerAt);
            var up = new Vector2(CornerAt, ArmEnd);
            float outer = ArmWidth * 0.5f + OutlineWidth;
            float inner = ArmWidth * 0.5f;
            int samples = Supersample * Supersample;
            for (int y = 0; y < CanvasSize; y++)
            {
                for (int x = 0; x < CanvasSize; x++)
                {
                    int fillHits = 0;
                    int lineHits = 0;
                    for (int sy = 0; sy < Supersample; sy++)
                    {
                        for (int sx = 0; sx < Supersample; sx++)
                        {
                            var p = new Vector2(x + (sx + 0.5f) / Supersample, y + (sy + 0.5f) / Supersample);
                            float d = Mathf.Min(SegmentDistance(p, corner, right), SegmentDistance(p, corner, up));
                            if (d <= inner)
                            {
                                fillHits++;
                            }
                            else if (d <= outer)
                            {
                                lineHits++;
                            }
                        }
                    }

                    int hits = fillHits + lineHits;
                    if (hits == 0)
                    {
                        continue;
                    }

                    // 속과 겉선을 표본 수로 섞는다 (가장자리가 부드럽다).
                    pixels[y * CanvasSize + x] = new Color32(
                        (byte)((s_fill.r * fillHits + s_outline.r * lineHits) / hits),
                        (byte)((s_fill.g * fillHits + s_outline.g * lineHits) / hits),
                        (byte)((s_fill.b * fillHits + s_outline.b * lineHits) / hits),
                        (byte)(hits * byte.MaxValue / samples));
                }
            }

            return pixels;
        }

        private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }
    }
}
