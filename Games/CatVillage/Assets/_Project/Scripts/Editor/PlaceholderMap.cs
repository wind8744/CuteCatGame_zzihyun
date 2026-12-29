using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 지도(M10c S6)의 데이터와 카드 그림. 지역마다 지도 칸, 이름 키, 도착 스폰을 지역 정의에 쓰고, 카드 그림 SPR_Map_&lt;Id&gt;.png 를 그린다.
    /// 카드 그림(M10c R2)은 지역마다 상징 장면 하나다: 마을은 분홍 지붕 집과 씨앗 좌판과 나무, 농장은 갈린 흙밭과 울타리, 목장은 축사, 집은 농장에 선 하늘색 지붕의 내 집 (M10g).
    /// 월드의 그린 소품(Art/Painted 의 PNG)을 줄여 얹고 둘레에 진한 외곽선을 둘러 작게 줄여도 월드처럼 굵은 선으로 보이게 한다. 축사처럼 그린 소품이 없는 것은
    /// 같은 선·납작한 색으로 코드가 그린다. 잠길 수 있는 지역(목장)은 채도를 뺀 그림 SPR_Map_&lt;Id&gt;_Locked.png 도 그린다.
    /// 실제 지역을 렌더해 찍지 않는다: GPU 와 계절에 따라 바이트가 달라지고(두 컴퓨터), 배치 모드에 그래픽이 필요하다. 줄이기와 합성은 C# 로 하므로 두 번 돌려도 같다.
    /// 카드 사이의 길은 지역의 포털(문, 막힌 길 포함)로 정한다.
    /// </summary>
    internal static class PlaceholderMap
    {
        internal const string PicturesFolder = PlaceholderWorldBuilder.ProjectRoot + "/Art/UI/Map";

        /// <summary>카드 그림의 크기 (캔버스 단위). 카드 위쪽의 그림 칸과 같다 (PlaceholderScenes.Map 이 이 값으로 놓는다).</summary>
        internal const float PictureCanvasWidth = 420f;
        internal const float PictureCanvasHeight = 146f;

        // 그림의 픽셀 수는 캔버스 단위의 1.5 배다. 가장 넓은 폰 캔버스(1 단위 = 약 1.2 기기 픽셀)에서도 늘려 그리지 않는다.
        private const float PixelsPerCanvasUnit = 1.5f;
        private const int PictureWidth = (int)(PictureCanvasWidth * PixelsPerCanvasUnit);
        private const int PictureHeight = (int)(PictureCanvasHeight * PixelsPerCanvasUnit);

        private const string PicturePrefix = "/SPR_Map_";
        private const string LockedSuffix = "_Locked";
        private const string PictureExtension = ".png";

        // 한 픽셀을 이 수 × 이 수의 점으로 재어 가장자리를 부드럽게 한다.
        private const int Samples = 4;

        // 소품 둘레의 진한 외곽선 굵기 (그림 픽셀). 줄인 소품의 제 선(원래 4 px 쯤이 반 아래로 준다)에 더해 월드에서처럼 굵게 보이게 한다.
        private const float StampOutline = 2.5f;

        // 소품의 그림 안 내용을 재는 알파 문턱 (0..255).
        private const byte ContentAlpha = 16;

        // 흙밭의 타일 한 변 (그림 픽셀)과 밭 둘레의 선.
        private const float SoilTileSize = 64f;
        private const float SoilEdge = 4f;

        // 축사를 그리는 선 굵기 (그림 픽셀). 소품의 겉선과 같은 굵기다.
        private const float BarnLine = 5f;

        // 잠긴 그림: 회색으로 바꾼 뒤 크림색 쪽으로 이만큼 밝힌다 (아직 닿지 않은 곳).
        private const float LockedFade = 0.4f;

        // 색. 풀·길·흙은 월드 타일의 가운데 색, 선은 그린 소품의 겉선 색이다.
        private static readonly Color32 s_grass = new Color32(170, 216, 146, 255);
        private static readonly Color32 s_path = new Color32(234, 214, 174, 255);
        private static readonly Color32 s_soilEdge = new Color32(112, 76, 54, 255);
        private static readonly Color32 s_outline = new Color32(44, 34, 30, 255);
        private static readonly Color32 s_barnWall = new Color32(240, 150, 138, 255);
        private static readonly Color32 s_barnRoof = new Color32(198, 104, 100, 255);
        private static readonly Color32 s_barnTrim = new Color32(255, 244, 226, 255);
        private static readonly Color32 s_barnDoor = new Color32(214, 118, 108, 255);
        private static readonly Color32 s_lockedTint = new Color32(255, 246, 228, 255);

        // 쓰는 그린 소품 (Art/Painted/Village 의 파일 이름). 계절이 있는 것은 봄 그림이다 (지도는 계절을 타지 않는다).
        private const string HouseArt = "SPR_House_Pink";
        private const string HomeArt = "SPR_House_Home";
        private const string StallArt = "SPR_ShopStall_Seeds";
        private const string TreeArt = "SPR_Tree_Spring";
        private const string BushArt = "SPR_Bush_Spring";
        private const string FlowerBushArt = "SPR_FlowerBush_Spring";
        private const string BenchArt = "SPR_Bench";
        private const string BinArt = "SPR_ShippingBin_Closed";
        private const string LampArt = "SPR_Lamp";
        private const string SoilArt = "SPR_Tile_SoilTilled";
        private const string FenceArt = "SPR_Fence_EW";

        /// <summary>지도 카드 넷: 마을·농장·목장이 윗줄(왼쪽부터), 집은 농장 아래. 도착 스폰은 그 지역의 입구다. 잠길 수 있는 것은 목장뿐이다 (MapController).</summary>
        internal static MapSpec[] CreateSpecs()
        {
            return new[]
            {
                new MapSpec(PlaceholderRegions.VillageId, TextKeys.RegionVillage, new Vector2Int(0, 1), PlaceholderRegions.StartSpawnId, false),
                new MapSpec(PlaceholderRegions.FarmId, TextKeys.RegionFarm, new Vector2Int(1, 1), PlaceholderRegions.FromVillageSpawnId, false),
                new MapSpec(PlaceholderRegions.RanchId, TextKeys.RegionRanch, new Vector2Int(2, 1), PlaceholderRegions.FromFarmSpawnId, true),
                new MapSpec(PlaceholderRegions.HomeId, TextKeys.RegionHome, new Vector2Int(1, 0), PlaceholderRegions.FromFarmSpawnId, false),
            };
        }

        /// <summary>지도의 표가 지역의 표와 맞는지 본다: 지역마다 카드가 하나, 칸이 겹치지 않음, 도착 스폰이 그 지역에 있음.</summary>
        internal static void Validate(PlaceholderRegions.RegionSpec[] regions)
        {
            MapSpec[] specs = CreateSpecs();
            if (specs.Length != regions.Length)
            {
                throw new InvalidOperationException("[Map] 지도 카드의 수가 지역의 수와 다르다: " + specs.Length + " != " + regions.Length);
            }

            var ids = new HashSet<string>();
            var cells = new HashSet<Vector2Int>();
            for (int i = 0; i < specs.Length; i++)
            {
                MapSpec spec = specs[i];
                PlaceholderRegions.RegionSpec region = FindRegion(regions, spec.Id);
                if (!ids.Add(spec.Id) || !cells.Add(spec.Cell))
                {
                    throw new InvalidOperationException("[Map] 지역이나 지도 칸이 겹친다: " + spec.Id);
                }

                if (!HasSpawn(region, spec.SpawnId))
                {
                    throw new InvalidOperationException("[Map] 도착 스폰이 그 지역에 없다: " + spec.Id + "/" + spec.SpawnId);
                }
            }
        }

        /// <summary>지역마다 카드 그림을 그리고 지역 정의에 지도 값(이름 키, 칸, 그림, 도착 스폰)을 쓴다.</summary>
        internal static void BuildDataAssets(PlaceholderRegions.RegionSpec[] regions, List<RegionDefinition> definitions)
        {
            EnsureFolder(PicturesFolder);
            s_sources.Clear();
            MapSpec[] specs = CreateSpecs();
            for (int i = 0; i < specs.Length; i++)
            {
                MapSpec spec = specs[i];
                FindRegion(regions, spec.Id);
                Sprite picture = BuildPicture(spec);
                RegionDefinition definition = FindDefinition(definitions, spec.Id);
                SetString(definition, "_nameKey", spec.NameKey);
                SetVector2Int(definition, "_mapCell", spec.Cell);
                SetObject(definition, "_mapPicture", picture);
                SetString(definition, "_mapSpawnId", spec.SpawnId);
            }
        }

        /// <summary>포털로 이어진 지역의 쌍. 한 쌍은 한 번만 (먼저 나온 지역이 앞이다).</summary>
        internal static List<KeyValuePair<string, string>> FindLinks(PlaceholderRegions.RegionSpec[] regions)
        {
            var links = new List<KeyValuePair<string, string>>();
            for (int i = 0; i < regions.Length; i++)
            {
                foreach (PlaceholderRegions.MarkerSpec marker in regions[i].Markers)
                {
                    if (marker.Kind != PlaceholderRegions.MarkerKind.Portal && marker.Kind != PlaceholderRegions.MarkerKind.Gate)
                    {
                        continue;
                    }

                    string a = regions[i].Id;
                    string b = marker.TargetRegionId;
                    if (!links.Contains(new KeyValuePair<string, string>(a, b)) && !links.Contains(new KeyValuePair<string, string>(b, a)))
                    {
                        links.Add(new KeyValuePair<string, string>(a, b));
                    }
                }
            }

            return links;
        }

        internal static string PicturePath(string regionId)
        {
            return PicturesFolder + PicturePrefix + regionId + PictureExtension;
        }

        /// <summary>잠긴 카드의 그림(채도를 뺀 것)의 경로. 잠길 수 없는 지역은 이 파일이 없다.</summary>
        internal static string LockedPicturePath(string regionId)
        {
            return PicturesFolder + PicturePrefix + regionId + LockedSuffix + PictureExtension;
        }

        // ------------------------------------------------------------------ 그림

        private static Sprite BuildPicture(MapSpec spec)
        {
            var canvas = new Picture(PictureWidth, PictureHeight);
            switch (spec.Id)
            {
                case PlaceholderRegions.VillageId:
                    PaintVillage(canvas);
                    break;
                case PlaceholderRegions.FarmId:
                    PaintFarm(canvas);
                    break;
                case PlaceholderRegions.RanchId:
                    PaintRanch(canvas);
                    break;
                case PlaceholderRegions.HomeId:
                    PaintHome(canvas);
                    break;
                default:
                    throw new InvalidOperationException("[Map] 그림이 정해지지 않은 지역이다: " + spec.Id);
            }

            string path = PicturePath(spec.Id);
            WritePngIfChanged(path, canvas.ToTexturePixels(), PictureWidth, PictureHeight);
            if (spec.CanLock)
            {
                string lockedPath = LockedPicturePath(spec.Id);
                canvas.FadeToGray(s_lockedTint, LockedFade);
                WritePngIfChanged(lockedPath, canvas.ToTexturePixels(), PictureWidth, PictureHeight);
                Import(lockedPath);
            }

            return Import(path);
        }

        // 마을: 아래를 가로지르는 길, 가운데의 분홍 지붕 집, 그 오른쪽의 가로등과 씨앗 좌판, 양옆의 나무와 덤불.
        // 왼쪽 위는 카드의 "여기" 알약이 덮는 자리라 나무와 덤불만 둔다 (집과 좌판이 가려지지 않는다).
        private static void PaintVillage(Picture canvas)
        {
            canvas.Fill(0f, 0f, PictureWidth, PictureHeight, s_grass);
            canvas.Fill(0f, 170f, PictureWidth, 208f, s_path);
            canvas.Stamp(Art(TreeArt), 40f, 150f, 150f);
            canvas.Stamp(Art(BushArt), 160f, 168f, 44f);
            canvas.Stamp(Art(HouseArt), 340f, 166f, 160f);
            canvas.Stamp(Art(LampArt), 462f, 172f, 74f);
            canvas.Stamp(Art(StallArt), 548f, 168f, 118f);
            canvas.Stamp(Art(TreeArt), 640f, 160f, 160f);
        }

        // 농장: 갈린 흙밭(줄진 흙 타일)과 그 앞의 울타리, 오른쪽의 출하 상자와 나무.
        private static void PaintFarm(Picture canvas)
        {
            canvas.Fill(0f, 0f, PictureWidth, PictureHeight, s_grass);
            canvas.Fill(0f, 204f, PictureWidth, PictureHeight, s_path);
            canvas.Tile(Art(SoilArt), 70f, 26f, 470f, 166f, SoilTileSize, s_soilEdge, SoilEdge);
            canvas.StampRow(Art(FenceArt), 0f, 520f, SoilTileSize, 196f, 44f);

            canvas.Stamp(Art(BinArt), 548f, 170f, 64f);
            canvas.Stamp(Art(TreeArt), 30f, 120f, 140f);
            canvas.Stamp(Art(TreeArt), 612f, 100f, 140f);
            canvas.Stamp(Art(BushArt), 586f, 214f, 46f);
        }

        // 목장: 가운데의 축사(코드가 그린다), 그 앞을 가로지르는 울타리, 벤치와 나무.
        private static void PaintRanch(Picture canvas)
        {
            canvas.Fill(0f, 0f, PictureWidth, PictureHeight, s_grass);
            canvas.Stamp(Art(TreeArt), 40f, 140f, 150f);
            canvas.Stamp(Art(TreeArt), 600f, 120f, 150f);
            PaintBarn(canvas, 315f, 186f);
            canvas.StampRow(Art(FenceArt), -SoilTileSize * 0.5f, PictureWidth + SoilTileSize, SoilTileSize, 214f, 40f);

            canvas.Stamp(Art(BenchArt), 500f, 196f, 48f);
            canvas.Stamp(Art(BushArt), 130f, 200f, 50f);
        }

        // 집: 가운데의 내 집 (농장에 선 그 그림, 하늘색 지붕) 과 문 앞의 길, 양옆의 꽃덤불과 나무. 마을의 카드는 분홍 지붕의 이웃집 그대로다.
        private static void PaintHome(Picture canvas)
        {
            canvas.Fill(0f, 0f, PictureWidth, PictureHeight, s_grass);
            canvas.Fill(292f, 170f, 338f, PictureHeight, s_path);
            canvas.Stamp(Art(TreeArt), 40f, 150f, 160f);
            canvas.Stamp(Art(TreeArt), 598f, 140f, 160f);
            canvas.Stamp(Art(HomeArt), 315f, 182f, 178f);
            canvas.Stamp(Art(FlowerBushArt), 150f, 200f, 60f);
            canvas.Stamp(Art(FlowerBushArt), 476f, 204f, 60f);
        }

        // 축사: 박공지붕(겉선, 처마의 크림 띠), 벽, 가운데의 큰 문(엑스 자 버팀), 박공의 둥근 창. 모든 면에 BarnLine 의 진한 겉선이 있다.
        // 가운데 아래 (cx, bottom) 에서 위로 그린다. 크기는 그림 픽셀이다.
        private static void PaintBarn(Picture canvas, float cx, float bottom)
        {
            const float wallHalf = 104f;
            const float wallHeight = 92f;
            const float roofOverhang = 16f;
            const float roofHeight = 78f;
            const float doorHalf = 38f;
            const float doorHeight = 70f;
            const float windowRadius = 15f;

            float wallTop = bottom - wallHeight;
            canvas.Polygon(new[]
            {
                new Vector2(cx - wallHalf, bottom), new Vector2(cx + wallHalf, bottom),
                new Vector2(cx + wallHalf, wallTop), new Vector2(cx - wallHalf, wallTop),
            }, s_barnWall, s_outline, BarnLine);
            canvas.Polygon(new[]
            {
                new Vector2(cx - wallHalf - roofOverhang, wallTop + BarnLine), new Vector2(cx + wallHalf + roofOverhang, wallTop + BarnLine),
                new Vector2(cx, wallTop - roofHeight),
            }, s_barnRoof, s_outline, BarnLine);
            canvas.Disc(new Vector2(cx, wallTop - roofHeight * 0.4f), windowRadius, s_barnTrim, s_outline, BarnLine);

            float doorTop = bottom - doorHeight;
            canvas.Polygon(new[]
            {
                new Vector2(cx - doorHalf, bottom), new Vector2(cx + doorHalf, bottom),
                new Vector2(cx + doorHalf, doorTop), new Vector2(cx - doorHalf, doorTop),
            }, s_barnDoor, s_outline, BarnLine);
            canvas.Line(new Vector2(cx - doorHalf, doorTop), new Vector2(cx + doorHalf, bottom), BarnLine, s_barnTrim);
            canvas.Line(new Vector2(cx + doorHalf, doorTop), new Vector2(cx - doorHalf, bottom), BarnLine, s_barnTrim);
            canvas.Line(new Vector2(cx, doorTop), new Vector2(cx, bottom), BarnLine, s_outline);
            canvas.Polygon(new[]
            {
                new Vector2(cx - doorHalf, bottom), new Vector2(cx + doorHalf, bottom),
                new Vector2(cx + doorHalf, doorTop), new Vector2(cx - doorHalf, doorTop),
            }, new Color32(0, 0, 0, 0), s_outline, BarnLine);
        }

        // 그린 소품 하나를 읽는다 (PNG 를 그대로 풀어 바이트가 같으면 같은 픽셀이다). 한 번 읽은 것은 빌드 동안 다시 쓴다.
        private static Source Art(string name)
        {
            string path = PaintedRegions.VillageFolder + "/" + name + PictureExtension;
            if (s_sources.TryGetValue(path, out Source cached))
            {
                return cached;
            }

            if (!File.Exists(path))
            {
                throw new InvalidOperationException("[Map] 그린 소품이 없다: " + path);
            }

            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!texture.LoadImage(File.ReadAllBytes(path)))
                {
                    throw new InvalidOperationException("[Map] 그린 소품을 풀 수 없다: " + path);
                }

                var source = new Source(texture.width, texture.height, texture.GetPixels32());
                s_sources[path] = source;
                return source;
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        // 빌드 한 번 동안 읽은 소품 (에디터 전용, 결과에 영향이 없는 캐시).
        private static readonly Dictionary<string, Source> s_sources = new Dictionary<string, Source>();

        private static void WritePngIfChanged(string path, Color32[] pixels, int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                texture.SetPixels32(pixels);
                texture.Apply();
                byte[] bytes = texture.EncodeToPNG();
                if (File.Exists(path) && SameBytes(File.ReadAllBytes(path), bytes))
                {
                    return;
                }

                File.WriteAllBytes(path, bytes);
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        private static bool SameBytes(byte[] a, byte[] b)
        {
            if (a.Length != b.Length)
            {
                return false;
            }

            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i])
                {
                    return false;
                }
            }

            return true;
        }

        // 카드에서 줄여 보이므로 부드럽게 거르고, 선이 번지지 않게 압축하지 않는다 (630 × 219, 다섯 장을 합쳐 약 0.7 MP).
        private static Sprite Import(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PaintedArtRules.PixelsPerUnit;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = false;
            importer.isReadable = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                throw new InvalidOperationException("[Map] 지도 그림을 불러올 수 없다: " + path);
            }

            return sprite;
        }

        private static bool HasSpawn(PlaceholderRegions.RegionSpec region, string spawnId)
        {
            foreach (PlaceholderRegions.MarkerSpec marker in region.Markers)
            {
                if (marker.Kind == PlaceholderRegions.MarkerKind.Spawn && marker.SpawnId == spawnId)
                {
                    return true;
                }
            }

            return false;
        }

        private static PlaceholderRegions.RegionSpec FindRegion(PlaceholderRegions.RegionSpec[] regions, string id)
        {
            for (int i = 0; i < regions.Length; i++)
            {
                if (regions[i].Id == id)
                {
                    return regions[i];
                }
            }

            throw new InvalidOperationException("[Map] 지역이 없다: " + id);
        }

        private static RegionDefinition FindDefinition(List<RegionDefinition> definitions, string id)
        {
            for (int i = 0; i < definitions.Count; i++)
            {
                if (definitions[i].Id == id)
                {
                    return definitions[i];
                }
            }

            throw new InvalidOperationException("[Map] 지역 정의가 없다: " + id);
        }

        /// <summary>지도 카드 하나의 값.</summary>
        internal sealed class MapSpec
        {
            internal MapSpec(string id, string nameKey, Vector2Int cell, string spawnId, bool canLock)
            {
                Id = id;
                NameKey = nameKey;
                Cell = cell;
                SpawnId = spawnId;
                CanLock = canLock;
            }

            /// <summary>잠길 수 있으면 채도를 뺀 그림도 그린다.</summary>
            internal bool CanLock { get; }

            internal string Id { get; }
            internal string NameKey { get; }
            internal Vector2Int Cell { get; }
            internal string SpawnId { get; }
        }

        /// <summary>읽은 PNG 하나: 픽셀(위가 0 인 줄 순서)과 알파가 있는 내용의 사각형.</summary>
        private sealed class Source
        {
            internal Source(int width, int height, Color32[] bottomUp)
            {
                Width = width;
                Height = height;
                Pixels = new Color32[width * height];
                int minX = width;
                int minY = height;
                int maxX = -1;
                int maxY = -1;
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        Color32 c = bottomUp[(height - 1 - y) * width + x];
                        Pixels[y * width + x] = c;
                        if (c.a >= ContentAlpha)
                        {
                            minX = Math.Min(minX, x);
                            minY = Math.Min(minY, y);
                            maxX = Math.Max(maxX, x);
                            maxY = Math.Max(maxY, y);
                        }
                    }
                }

                Content = maxX < 0 ? new RectInt(0, 0, width, height) : new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
            }

            internal int Width { get; }
            internal int Height { get; }
            internal Color32[] Pixels { get; }
            internal RectInt Content { get; }

            // (u, v) 픽셀 좌표(위가 0)의 가장 가까운 픽셀. 밖이면 투명.
            internal Color32 Sample(float u, float v)
            {
                int x = Mathf.FloorToInt(u);
                int y = Mathf.FloorToInt(v);
                if (x < 0 || y < 0 || x >= Width || y >= Height)
                {
                    return default;
                }

                return Pixels[y * Width + x];
            }
        }

        /// <summary>
        /// 카드 그림 한 장 (위가 0 인 줄 순서, 알파를 곱한 float 색). 칠하기·소품 얹기·다각형은 픽셀마다 Samples × Samples 점으로 재어 겹친다.
        /// 모든 계산이 C# 의 float 라 같은 입력이면 같은 바이트가 나온다.
        /// </summary>
        private sealed class Picture
        {
            private readonly int _width;
            private readonly int _height;
            private readonly Color[] _pixels;

            // 칠한 픽셀을 둘러싼 사각형 (층을 얹을 때 이 안만 본다).
            private int _dirtyMinX;
            private int _dirtyMinY;
            private int _dirtyMaxX;
            private int _dirtyMaxY;

            internal Picture(int width, int height)
            {
                _width = width;
                _height = height;
                _pixels = new Color[width * height];
                _dirtyMinX = width;
                _dirtyMinY = height;
                _dirtyMaxX = -1;
                _dirtyMaxY = -1;
            }

            internal void Fill(float x0, float y0, float x1, float y1, Color32 color)
            {
                Paint(x0, y0, x1, y1, (x, y) => Inside(x, y, x0, y0, x1, y1) ? color : default);
            }

            // 사각형을 타일 그림으로 채우고 안쪽 둘레에 edge 굵기의 선을 긋는다.
            internal void Tile(Source tile, float x0, float y0, float x1, float y1, float tileSize, Color32 edge, float edgeWidth)
            {
                float scale = tile.Width / tileSize;
                Paint(x0, y0, x1, y1, (x, y) =>
                {
                    if (!Inside(x, y, x0, y0, x1, y1))
                    {
                        return default;
                    }

                    if (x - x0 < edgeWidth || x1 - x < edgeWidth || y - y0 < edgeWidth || y1 - y < edgeWidth)
                    {
                        return edge;
                    }

                    return tile.Sample(Mathf.Repeat(x - x0, tileSize) * scale, Mathf.Repeat(y - y0, tileSize) * scale);
                });
            }

            // 소품 하나: 내용의 아래 가운데를 (cx, bottom) 에 두고 내용의 높이를 height 로 줄인다. 둘레에 진한 외곽선을 두른다.
            internal void Stamp(Source source, float cx, float bottom, float height)
            {
                var layer = new Picture(_width, _height);
                float scale = height / source.Content.height;
                layer.Draw(source, cx, bottom, scale, scale);
                Composite(layer, StampOutline);
            }

            // 같은 소품을 x0 부터 x1 까지 step 마다 이어 놓는다 (울타리). 하나의 덩어리로 외곽선을 둘러 이음매에 선이 생기지 않는다.
            internal void StampRow(Source source, float x0, float x1, float step, float bottom, float height)
            {
                var layer = new Picture(_width, _height);
                float scaleX = step / source.Content.width;
                float scaleY = height / source.Content.height;
                for (float x = x0; x < x1; x += step)
                {
                    layer.Draw(source, x + step * 0.5f, bottom, scaleX, scaleY);
                }

                Composite(layer, StampOutline);
            }

            // 볼록 다각형 (점은 위가 0 인 그림 좌표). 안쪽으로 lineWidth 만큼 선을 긋는다. 바탕이 투명하면 선만이다.
            internal void Polygon(Vector2[] points, Color32 fill, Color32 line, float lineWidth)
            {
                Bounds(points, out float x0, out float y0, out float x1, out float y1);
                float winding = Mathf.Sign(SignedArea(points));
                Paint(x0, y0, x1, y1, (x, y) =>
                {
                    float inside = float.MaxValue;
                    for (int i = 0; i < points.Length; i++)
                    {
                        inside = Mathf.Min(inside, winding * EdgeCross(new Vector2(x, y), points[i], points[(i + 1) % points.Length]));
                    }

                    if (inside < 0f)
                    {
                        return default;
                    }

                    return inside < lineWidth ? line : fill;
                });
            }

            internal void Disc(Vector2 center, float radius, Color32 fill, Color32 line, float lineWidth)
            {
                Paint(center.x - radius, center.y - radius, center.x + radius, center.y + radius, (x, y) =>
                {
                    float d = Vector2.Distance(new Vector2(x, y), center);
                    if (d > radius)
                    {
                        return default;
                    }

                    return d > radius - lineWidth ? line : fill;
                });
            }

            internal void Line(Vector2 a, Vector2 b, float width, Color32 color)
            {
                float half = width * 0.5f;
                Paint(Mathf.Min(a.x, b.x) - half, Mathf.Min(a.y, b.y) - half, Mathf.Max(a.x, b.x) + half, Mathf.Max(a.y, b.y) + half, (x, y) =>
                {
                    Vector2 ab = b - a;
                    var p = new Vector2(x, y);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                    return Vector2.Distance(p, a + ab * t) <= half ? color : default;
                });
            }

            // 회색으로 바꾸고 tint 쪽으로 amount 만큼 섞는다 (잠긴 카드).
            internal void FadeToGray(Color32 tint, float amount)
            {
                Color target = tint;
                for (int i = 0; i < _pixels.Length; i++)
                {
                    Color c = _pixels[i];
                    if (c.a <= 0f)
                    {
                        continue;
                    }

                    float gray = (c.r * 0.3f + c.g * 0.59f + c.b * 0.11f) / c.a;
                    var straight = new Color(gray, gray, gray, 1f);
                    Color mixed = Color.Lerp(straight, target, amount);
                    _pixels[i] = new Color(mixed.r * c.a, mixed.g * c.a, mixed.b * c.a, c.a);
                }
            }

            // 텍스처의 줄 순서(아래가 0)로 바꾼 불투명 색.
            internal Color32[] ToTexturePixels()
            {
                var result = new Color32[_pixels.Length];
                for (int y = 0; y < _height; y++)
                {
                    for (int x = 0; x < _width; x++)
                    {
                        Color c = _pixels[y * _width + x];
                        float a = c.a;
                        result[(_height - 1 - y) * _width + x] = a <= 0f
                            ? new Color32(0, 0, 0, 0)
                            : new Color32(ToByte(c.r / a), ToByte(c.g / a), ToByte(c.b / a), ToByte(a));
                    }
                }

                return result;
            }

            // 소품을 이 층에 그린다 (겹치기만, 외곽선 없음). 그림 픽셀마다 Samples × Samples 점을 원본에서 가장 가까운 픽셀로 읽어 평균한다.
            private void Draw(Source source, float cx, float bottom, float scaleX, float scaleY)
            {
                RectInt content = source.Content;
                float left = cx - content.width * scaleX * 0.5f;
                float top = bottom - content.height * scaleY;
                Paint(left, top, left + content.width * scaleX, bottom, (x, y) =>
                    source.Sample(content.x + (x - left) / scaleX, content.y + (y - top) / scaleY));
            }

            // 층을 이 그림 위에 얹는다. 먼저 층의 알파를 outline 만큼 넓힌 자리를 진한 선 색으로 칠한다 (소품 둘레의 외곽선).
            private void Composite(Picture layer, float outline)
            {
                int reach = Mathf.CeilToInt(outline);
                int minX = Mathf.Max(0, layer._dirtyMinX - reach);
                int minY = Mathf.Max(0, layer._dirtyMinY - reach);
                int maxX = Mathf.Min(_width - 1, layer._dirtyMaxX + reach);
                int maxY = Mathf.Min(_height - 1, layer._dirtyMaxY + reach);
                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        float cover = 0f;
                        for (int dy = -reach; dy <= reach && cover < 1f; dy++)
                        {
                            for (int dx = -reach; dx <= reach; dx++)
                            {
                                int sx = x + dx;
                                int sy = y + dy;
                                if (sx < 0 || sy < 0 || sx >= _width || sy >= _height || dx * dx + dy * dy > outline * outline)
                                {
                                    continue;
                                }

                                cover = Mathf.Max(cover, layer._pixels[sy * _width + sx].a);
                            }
                        }

                        if (cover > 0f)
                        {
                            Color32 line = s_outline;
                            Over(x, y, new Color(line.r / 255f * cover, line.g / 255f * cover, line.b / 255f * cover, cover));
                        }

                        Color top = layer._pixels[y * _width + x];
                        if (top.a > 0f)
                        {
                            Over(x, y, top);
                        }
                    }
                }
            }

            // (x0, y0)–(x1, y1) 의 픽셀마다 sample 을 Samples × Samples 점에서 읽어 평균한 색을 위에 겹친다.
            private void Paint(float x0, float y0, float x1, float y1, Func<float, float, Color32> sample)
            {
                int minX = Mathf.Max(0, Mathf.FloorToInt(x0));
                int minY = Mathf.Max(0, Mathf.FloorToInt(y0));
                int maxX = Mathf.Min(_width, Mathf.CeilToInt(x1));
                int maxY = Mathf.Min(_height, Mathf.CeilToInt(y1));
                float count = Samples * Samples;
                for (int y = minY; y < maxY; y++)
                {
                    for (int x = minX; x < maxX; x++)
                    {
                        float r = 0f;
                        float g = 0f;
                        float b = 0f;
                        float a = 0f;
                        for (int sy = 0; sy < Samples; sy++)
                        {
                            for (int sx = 0; sx < Samples; sx++)
                            {
                                Color32 c = sample(x + (sx + 0.5f) / Samples, y + (sy + 0.5f) / Samples);
                                float weight = c.a / 255f;
                                r += c.r / 255f * weight;
                                g += c.g / 255f * weight;
                                b += c.b / 255f * weight;
                                a += weight;
                            }
                        }

                        if (a > 0f)
                        {
                            Over(x, y, new Color(r / count, g / count, b / count, a / count));
                        }
                    }
                }
            }

            // 알파를 곱한 색 top 을 (x, y) 위에 겹친다.
            private void Over(int x, int y, Color top)
            {
                int i = y * _width + x;
                _dirtyMinX = Math.Min(_dirtyMinX, x);
                _dirtyMinY = Math.Min(_dirtyMinY, y);
                _dirtyMaxX = Math.Max(_dirtyMaxX, x);
                _dirtyMaxY = Math.Max(_dirtyMaxY, y);
                Color bottom = _pixels[i];
                float keep = 1f - top.a;
                _pixels[i] = new Color(top.r + bottom.r * keep, top.g + bottom.g * keep, top.b + bottom.b * keep, top.a + bottom.a * keep);
            }

            private static bool Inside(float x, float y, float x0, float y0, float x1, float y1)
            {
                return x >= x0 && x < x1 && y >= y0 && y < y1;
            }

            // 변 ab 의 왼쪽으로의 거리 (오른쪽이면 음수). 다각형의 넓이의 부호를 곱하면 감는 방향과 무관하게 안쪽이 양수다.
            private static float EdgeCross(Vector2 p, Vector2 a, Vector2 b)
            {
                Vector2 edge = (b - a).normalized;
                Vector2 offset = p - a;
                return edge.x * offset.y - edge.y * offset.x;
            }

            private static float SignedArea(Vector2[] points)
            {
                float sum = 0f;
                for (int i = 0; i < points.Length; i++)
                {
                    Vector2 a = points[i];
                    Vector2 b = points[(i + 1) % points.Length];
                    sum += a.x * b.y - b.x * a.y;
                }

                return sum * 0.5f;
            }

            private static void Bounds(Vector2[] points, out float x0, out float y0, out float x1, out float y1)
            {
                x0 = float.MaxValue;
                y0 = float.MaxValue;
                x1 = float.MinValue;
                y1 = float.MinValue;
                foreach (Vector2 p in points)
                {
                    x0 = Mathf.Min(x0, p.x);
                    y0 = Mathf.Min(y0, p.y);
                    x1 = Mathf.Max(x1, p.x);
                    y1 = Mathf.Max(y1, p.y);
                }
            }

            private static byte ToByte(float value)
            {
                return (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * byte.MaxValue);
            }
        }
    }
}
