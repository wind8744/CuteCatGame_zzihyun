using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.Cats;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 두 엄지 조작의 값싼 반응 (M10d R2, PlayerCues): 밭일 칸마다 튀는 흙·물 조각 그림 둘(SPR_WorkBit_Soil.png, SPR_WorkBit_Water.png)을 코드로 그리고,
    /// Game 씬의 World 아래에 PlayerCues 와 조각 렌더러 몇 개(풀), 가구 위에서 쉬기(PlayerRest, M10h)를 놓는다. 같은 입력이면 같은 바이트를 쓴다.
    /// </summary>
    internal static class PlaceholderPlayerCues
    {
        internal const string SoilBitPath = PlaceholderStickPaw.SpritesFolder + "/SPR_WorkBit_Soil.png";
        internal const string WaterBitPath = PlaceholderStickPaw.SpritesFolder + "/SPR_WorkBit_Water.png";

        // Game 씬의 오브젝트 이름. 시험이 이 이름으로 찾는다.
        internal const string CuesObjectName = "PlayerCues";
        private const string RestObjectName = "PlayerRest";

        private const string AnyPressActionPath = "Gameplay/AnyPress";

        // 조각 렌더러의 수. 빠른 걸음(6 칸/초) × 0.2 초보다 넉넉하다.
        private const int BitCount = 6;

        // 그림의 한 변 (px, 100 px = 1 칸). 조각 셋이 칸의 반쯤에 흩어진다.
        private const int CanvasSize = 48;
        private const int Supersample = 4;
        private const float OutlineWidth = 2.5f;

        // 물방울 꼭지의 높이 (동그라미 반지름에 대한 비율).
        private const float DropTipRatio = 1.6f;

        // 서 있는 것(9) 위. 0.2 초 동안 칸 가운데에서 조금 떠오를 뿐이라 얼굴에 닿지 않는다.
        private const int BitSortingOrder = PaintedArtRules.CharacterSortingOrder + 1;

        // 조각 셋의 중심과 반지름 (px). 흙은 덩이, 물은 방울이다.
        private static readonly Vector3[] s_clods =
        {
            new Vector3(14f, 18f, 7f), new Vector3(30f, 26f, 8f), new Vector3(24f, 10f, 5.5f),
        };

        private static readonly Vector3[] s_drops =
        {
            new Vector3(13f, 20f, 6f), new Vector3(33f, 24f, 6.5f), new Vector3(23f, 34f, 5f),
        };

        private static readonly Color32 s_soil = new Color32(176, 122, 82, 255);
        private static readonly Color32 s_water = new Color32(150, 210, 240, 255);
        private static readonly Color32 s_outline = new Color32(110, 74, 50, 255);

        /// <summary>조각 그림 둘을 쓰고 임포트한다.</summary>
        internal static void BuildArt()
        {
            EnsureFolder(PlaceholderStickPaw.SpritesFolder);
            Write(SoilBitPath, Paint(CanvasSize, s_clods, s_soil, s_outline, false), CanvasSize);
            // 물방울도 흙 조각·꺾쇠와 같은 갈색 겉선이다 (M10d R3: 파란 겉선은 젖은 흙 위에서 묻히고 HUD·꺾쇠의 갈색 문법과 따로 놀았다).
            Write(WaterBitPath, Paint(CanvasSize, s_drops, s_water, s_outline, true), CanvasSize);
        }

        /// <summary>Game 씬의 parent 아래에 PlayerCues 와 조각 풀을 놓는다.</summary>
        internal static PlayerCues CreateCues(Transform parent, PlayerController player, ControlSettings controls)
        {
            var cuesObject = new GameObject(CuesObjectName);
            cuesObject.transform.SetParent(parent, false);
            var cues = cuesObject.AddComponent<PlayerCues>();
            var bits = new List<Object>();
            for (int i = 0; i < BitCount; i++)
            {
                var bitObject = new GameObject("Bit" + i);
                bitObject.transform.SetParent(cuesObject.transform, false);
                var renderer = bitObject.AddComponent<SpriteRenderer>();
                renderer.sortingOrder = BitSortingOrder;
                renderer.enabled = false;
                bits.Add(renderer);
            }

            CatAnimator animator = player.GetComponent<CatAnimator>();
            if (animator == null)
            {
                throw new InvalidOperationException("플레이어에 CatAnimator 가 없다");
            }

            SetObject(cues, "_player", player);
            SetObject(cues, "_animator", animator);
            SetObject(cues, "_settings", controls);
            SetObjectArray(cues, "_bits", bits);
            SetObject(cues, "_soilBit", LoadRequiredAsset<Sprite>(SoilBitPath));
            SetObject(cues, "_waterBit", LoadRequiredAsset<Sprite>(WaterBitPath));
            return cues;
        }

        /// <summary>Game 씬의 parent 아래에 가구 위에서 쉬기 (PlayerRest) 를 놓는다.</summary>
        internal static PlayerRest CreateRest(
            Transform parent, PlayerController player, WorldController world, DecorController decor, ControlSettings controls)
        {
            var restObject = new GameObject(RestObjectName);
            restObject.transform.SetParent(parent, false);
            var rest = restObject.AddComponent<PlayerRest>();
            SetObject(rest, "_player", player);
            SetObject(rest, "_mover", player.GetComponent<CatMover>());
            SetObject(rest, "_cat", player.GetComponent<CatStateDriver>());
            SetObject(rest, "_world", world);
            SetObject(rest, "_decor", decor);
            SetObject(rest, "_settings", controls);
            SetObject(rest, "_anyPressAction", PlaceholderWorldBuilder.LoadActionReference(AnyPressActionPath));
            return rest;
        }

        /// <summary>한 변이 size px 인 그림을 쓰고 스프라이트로 임포트한다 (피벗 가운데, 압축 없음).</summary>
        internal static void Write(string path, Color32[] pixels, int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PaintedArtRules.PixelsPerUnit;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        /// <summary>동그라미(방울이면 위가 뾰족한 물방울) 몇을 한 변이 size px 인 그림에 그린다. 겉선 안에 속. blobs 는 중심과 반지름 (px).</summary>
        internal static Color32[] Paint(int size, Vector3[] blobs, Color32 fill, Color32 outline, bool isDrop)
        {
            var pixels = new Color32[size * size];
            int samples = Supersample * Supersample;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int fillHits = 0;
                    int lineHits = 0;
                    for (int sy = 0; sy < Supersample; sy++)
                    {
                        for (int sx = 0; sx < Supersample; sx++)
                        {
                            var p = new Vector2(x + (sx + 0.5f) / Supersample, y + (sy + 0.5f) / Supersample);
                            float d = float.MaxValue;
                            for (int i = 0; i < blobs.Length; i++)
                            {
                                d = Mathf.Min(d, BlobDistance(p, blobs[i], isDrop));
                            }

                            if (d <= -OutlineWidth)
                            {
                                fillHits++;
                            }
                            else if (d <= 0f)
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

                    pixels[y * size + x] = new Color32(
                        (byte)((fill.r * fillHits + outline.r * lineHits) / hits),
                        (byte)((fill.g * fillHits + outline.g * lineHits) / hits),
                        (byte)((fill.b * fillHits + outline.b * lineHits) / hits),
                        (byte)(hits * byte.MaxValue / samples));
                }
            }

            return pixels;
        }

        // 방울은 동그라미와 그 위의 둥근 끝 꼭지(DropTipRatio 높이)를 합친 것이다.
        private static float BlobDistance(Vector2 p, Vector3 blob, bool isDrop)
        {
            var center = new Vector2(blob.x, blob.y);
            float circle = Vector2.Distance(p, center) - blob.z;
            if (!isDrop || p.y <= center.y)
            {
                return circle;
            }

            float height = blob.z * DropTipRatio;
            float t = Mathf.Clamp01((p.y - center.y) / height);
            float halfWidth = blob.z * (1f - t);
            return Mathf.Max(Mathf.Abs(p.x - center.x) - halfWidth, p.y - center.y - height);
        }
    }
}
