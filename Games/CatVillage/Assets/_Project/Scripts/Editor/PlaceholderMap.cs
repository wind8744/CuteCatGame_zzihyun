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
    /// 지도(M10c S6)의 데이터와 카드 그림. 지역마다 지도 칸, 이름 키, 도착 스폰을 지역 정의에 쓰고,
    /// 지역의 지도 글자(RegionSpec.Rows)로 작은 그림 SPR_Map_&lt;Id&gt;.png 를 그린다 (칸마다 색 블록, 나무·집·물 같은 것은 모양 하나).
    /// 실제 지역을 렌더해 찍지 않는다: GPU 와 계절에 따라 바이트가 달라지고(두 컴퓨터), 배치 모드에 그래픽이 필요하다. 이 그림은 두 번 돌려도 같다.
    /// 카드 사이의 길은 지역의 포털(문, 막힌 길 포함)로 정한다.
    /// </summary>
    internal static class PlaceholderMap
    {
        internal const string PicturesFolder = PlaceholderWorldBuilder.ProjectRoot + "/Art/UI/Map";

        // 지도 칸 하나가 그림에서 차지하는 픽셀. 가장 큰 마을(40 × 22)이 400 × 220 이고 카드의 그림 칸(약 380 × 170)과 비슷하다.
        private const int PixelsPerCell = 10;
        private const string PicturePrefix = "/SPR_Map_";
        private const string PictureExtension = ".png";

        // 칸 안의 둥근 모양(나무, 덤불, 돌, 가로등)의 반지름과 겉선 굵기 (칸에 대한 비율).
        private const float TreeRadius = 0.62f;
        private const float BushRadius = 0.42f;
        private const float RockRadius = 0.34f;
        private const float LampRadius = 0.18f;
        private const float OutlineWidth = 0.12f;

        // 울타리의 굵기, 바닥 판자의 줄 간격, 들꽃 점의 크기 (칸에 대한 비율).
        private const float FenceWidth = 0.22f;
        private const float PlankPitch = 0.5f;
        private const float DotRadius = 0.14f;

        // 대상(가게, 게시판, 침대…)의 표시: 칸 가운데의 둥근 사각형 (칸에 대한 비율).
        private const float MarkHalf = 0.36f;

        // 지형의 색. 화풍 가이드의 파스텔을 따른다.
        private static readonly Color32 s_grass = new Color32(176, 218, 146, 255);
        private static readonly Color32 s_grassAlt = new Color32(168, 211, 139, 255);
        private static readonly Color32 s_path = new Color32(236, 214, 170, 255);
        private static readonly Color32 s_soil = new Color32(182, 136, 98, 255);
        private static readonly Color32 s_soilLine = new Color32(160, 116, 82, 255);
        private static readonly Color32 s_water = new Color32(146, 202, 234, 255);
        private static readonly Color32 s_waterLight = new Color32(196, 228, 246, 255);
        private static readonly Color32 s_tree = new Color32(104, 168, 112, 255);
        private static readonly Color32 s_treeLine = new Color32(70, 120, 82, 255);
        private static readonly Color32 s_bush = new Color32(132, 190, 128, 255);
        private static readonly Color32 s_flower = new Color32(246, 168, 184, 255);
        private static readonly Color32 s_flowerAlt = new Color32(250, 226, 128, 255);
        private static readonly Color32 s_rock = new Color32(190, 190, 196, 255);
        private static readonly Color32 s_lamp = new Color32(110, 96, 90, 255);
        private static readonly Color32 s_roof = new Color32(238, 160, 160, 255);
        private static readonly Color32 s_roofLine = new Color32(196, 112, 116, 255);
        private static readonly Color32 s_fence = new Color32(176, 132, 96, 255);
        private static readonly Color32 s_floor = new Color32(228, 190, 146, 255);
        private static readonly Color32 s_floorLine = new Color32(206, 166, 124, 255);
        private static readonly Color32 s_innerWall = new Color32(164, 118, 90, 255);
        private static readonly Color32 s_door = new Color32(196, 146, 104, 255);
        private static readonly Color32 s_mark = new Color32(246, 186, 120, 255);
        private static readonly Color32 s_markLine = new Color32(150, 108, 78, 255);

        /// <summary>지도 카드 넷: 마을·농장·목장이 윗줄(왼쪽부터), 집은 농장 아래. 도착 스폰은 그 지역의 입구다.</summary>
        internal static MapSpec[] CreateSpecs()
        {
            return new[]
            {
                new MapSpec(PlaceholderRegions.VillageId, TextKeys.RegionVillage, new Vector2Int(0, 1), PlaceholderRegions.StartSpawnId),
                new MapSpec(PlaceholderRegions.FarmId, TextKeys.RegionFarm, new Vector2Int(1, 1), PlaceholderRegions.FromVillageSpawnId),
                new MapSpec(PlaceholderRegions.RanchId, TextKeys.RegionRanch, new Vector2Int(2, 1), PlaceholderRegions.FromFarmSpawnId),
                new MapSpec(PlaceholderRegions.HomeId, TextKeys.RegionHome, new Vector2Int(1, 0), PlaceholderRegions.FromFarmSpawnId),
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
            MapSpec[] specs = CreateSpecs();
            for (int i = 0; i < specs.Length; i++)
            {
                MapSpec spec = specs[i];
                Sprite picture = BuildPicture(FindRegion(regions, spec.Id));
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

        // ------------------------------------------------------------------ 그림

        private static Sprite BuildPicture(PlaceholderRegions.RegionSpec region)
        {
            int columns = region.Rows[0].Length;
            int rows = region.Rows.Length;
            int width = columns * PixelsPerCell;
            int height = rows * PixelsPerCell;
            var pixels = new Color32[width * height];

            // 땅을 먼저 다 칠하고, 위에 올라가는 모양(나무, 덤불…)은 둘째 바퀴에 그린다. 옆 칸으로 넘친 나무가 땅에 덮이지 않는다.
            for (int pass = 0; pass < 2; pass++)
            {
                for (int row = 0; row < rows; row++)
                {
                    for (int x = 0; x < columns; x++)
                    {
                        char symbol = SymbolAt(region, x, row, out bool isMark);
                        if (pass == 0)
                        {
                            PaintGround(pixels, width, region, x, row, symbol);
                        }
                        else
                        {
                            PaintTop(pixels, width, height, region, x, row, symbol, isMark);
                        }
                    }
                }
            }

            string path = PicturePath(region.Id);
            WritePngIfChanged(path, pixels, width, height);
            return Import(path);
        }

        // 지도의 글자. 마커면 그 바닥의 지형 글자를 돌려주고, 놓이는 것이 대상(스폰·포털이 아닌 것)인지 알린다.
        private static char SymbolAt(PlaceholderRegions.RegionSpec region, int x, int row, out bool isMark)
        {
            char symbol = region.Rows[row][x];
            isMark = false;
            foreach (PlaceholderRegions.MarkerSpec marker in region.Markers)
            {
                if (marker.Symbol == symbol)
                {
                    isMark = marker.Kind != PlaceholderRegions.MarkerKind.Spawn
                        && marker.Kind != PlaceholderRegions.MarkerKind.Portal
                        && marker.Kind != PlaceholderRegions.MarkerKind.Gate;
                    return marker.Ground;
                }
            }

            return symbol;
        }

        private static void PaintGround(Color32[] pixels, int width, PlaceholderRegions.RegionSpec region, int x, int row, char symbol)
        {
            int rows = region.Rows.Length;
            for (int py = 0; py < PixelsPerCell; py++)
            {
                for (int px = 0; px < PixelsPerCell; px++)
                {
                    float u = (px + 0.5f) / PixelsPerCell;
                    float v = (py + 0.5f) / PixelsPerCell;
                    Color32 color = GroundColor(symbol, x, row, u, v);
                    int ix = x * PixelsPerCell + px;

                    // 글자의 첫 줄이 그림의 위다.
                    int iy = (rows - 1 - row) * PixelsPerCell + (PixelsPerCell - 1 - py);
                    pixels[iy * width + ix] = color;
                }
            }
        }

        // u, v 는 칸 안의 자리 (0..1, v 는 위에서 아래로).
        private static Color32 GroundColor(char symbol, int x, int row, float u, float v)
        {
            switch (symbol)
            {
                case 'p':
                case 'P':
                    return s_path;
                case 's':
                    return Mathf.Repeat(v, PlankPitch) < OutlineWidth ? s_soilLine : s_soil;
                case 'w':
                    return Mathf.Abs(v - u * PlankPitch) < OutlineWidth * PlankPitch ? s_waterLight : s_water;
                case 'H':
                    return s_roof;
                case 'o':
                    return Mathf.Repeat(v, PlankPitch) < OutlineWidth ? s_floorLine : s_floor;
                case 'W':
                    return s_innerWall;
                case 'D':
                    return s_door;
                default:
                    // 풀밭과 그 위의 것 (나무, 덤불, 돌, 가로등, 벤치, 울타리, 들꽃). 칸마다 번갈아 아주 조금 다른 풀색이다.
                    return (x + row) % 2 == 0 ? s_grass : s_grassAlt;
            }
        }

        private static void PaintTop(
            Color32[] pixels, int width, int height, PlaceholderRegions.RegionSpec region, int x, int row, char symbol, bool isMark)
        {
            var center = new Vector2(x + 0.5f, row + 0.5f);
            switch (symbol)
            {
                case 'T':
                    Disc(pixels, width, height, center, TreeRadius, s_tree, s_treeLine);
                    break;
                case 'F':
                    Disc(pixels, width, height, center, BushRadius, s_bush, s_treeLine);
                    Disc(pixels, width, height, center + new Vector2(-DotRadius, -DotRadius), DotRadius, s_flower, s_flower);
                    Disc(pixels, width, height, center + new Vector2(DotRadius, DotRadius), DotRadius, s_flower, s_flower);
                    break;
                case 'R':
                    Disc(pixels, width, height, center, RockRadius, s_rock, s_lamp);
                    break;
                case 'L':
                    Disc(pixels, width, height, center, LampRadius, s_lamp, s_lamp);
                    break;
                case 'N':
                    Box(pixels, width, height, center, new Vector2(MarkHalf, LampRadius), s_fence, s_lamp);
                    break;
                case '*':
                    Disc(pixels, width, height, center + new Vector2(-DotRadius * 2f, 0f), DotRadius, s_flower, s_flower);
                    Disc(pixels, width, height, center + new Vector2(DotRadius * 2f, DotRadius), DotRadius, s_flowerAlt, s_flowerAlt);
                    break;
                case 'H':
                    // 지붕의 겉선: 이웃이 지붕이 아닌 변에만 선을 긋는다. 여러 칸의 집이 한 지붕으로 보인다.
                    RoofEdges(pixels, width, height, region, x, row);
                    break;
                case 'f':
                    Fence(pixels, width, height, region, x, row);
                    break;
            }

            if (isMark)
            {
                Box(pixels, width, height, center, new Vector2(MarkHalf, MarkHalf), s_mark, s_markLine);
            }
        }

        private static void RoofEdges(Color32[] pixels, int width, int height, PlaceholderRegions.RegionSpec region, int x, int row)
        {
            float line = OutlineWidth;
            if (!Is(region, x - 1, row, 'H'))
            {
                Fill(pixels, width, height, new Rect(x, row, line, 1f), s_roofLine);
            }

            if (!Is(region, x + 1, row, 'H'))
            {
                Fill(pixels, width, height, new Rect(x + 1f - line, row, line, 1f), s_roofLine);
            }

            if (!Is(region, x, row - 1, 'H'))
            {
                Fill(pixels, width, height, new Rect(x, row, 1f, line), s_roofLine);
            }

            if (!Is(region, x, row + 1, 'H'))
            {
                Fill(pixels, width, height, new Rect(x, row + 1f - line, 1f, line * 2f), s_roofLine);
            }
        }

        // 이웃 울타리 쪽으로 막대를 잇는다. 이웃이 없으면 기둥 하나다.
        private static void Fence(Color32[] pixels, int width, int height, PlaceholderRegions.RegionSpec region, int x, int row)
        {
            float half = FenceWidth * 0.5f;
            float middle = 0.5f - half;
            bool left = Is(region, x - 1, row, 'f');
            bool right = Is(region, x + 1, row, 'f');
            bool up = Is(region, x, row - 1, 'f');
            bool down = Is(region, x, row + 1, 'f');
            float from = left ? 0f : middle;
            float to = right ? 1f : middle + FenceWidth;
            Fill(pixels, width, height, new Rect(x + from, row + middle, to - from, FenceWidth), s_fence);
            if (up || down)
            {
                float top = up ? 0f : middle;
                float bottom = down ? 1f : middle + FenceWidth;
                Fill(pixels, width, height, new Rect(x + middle, row + top, FenceWidth, bottom - top), s_fence);
            }
        }

        private static bool Is(PlaceholderRegions.RegionSpec region, int x, int row, char symbol)
        {
            return row >= 0 && row < region.Rows.Length && x >= 0 && x < region.Rows[row].Length && region.Rows[row][x] == symbol;
        }

        // 지도 좌표(칸 단위, 위에서 아래로)의 원. 겉선은 바깥 OutlineWidth 만큼이다. 픽셀 가운데로 재어 안팎을 정한다.
        private static void Disc(Color32[] pixels, int width, int height, Vector2 center, float radius, Color32 fill, Color32 line)
        {
            int minX = Mathf.FloorToInt((center.x - radius) * PixelsPerCell);
            int maxX = Mathf.CeilToInt((center.x + radius) * PixelsPerCell);
            int minY = Mathf.FloorToInt((center.y - radius) * PixelsPerCell);
            int maxY = Mathf.CeilToInt((center.y + radius) * PixelsPerCell);
            for (int py = minY; py < maxY; py++)
            {
                for (int px = minX; px < maxX; px++)
                {
                    var p = new Vector2((px + 0.5f) / PixelsPerCell, (py + 0.5f) / PixelsPerCell);
                    float distance = Vector2.Distance(p, center);
                    if (distance <= radius)
                    {
                        Set(pixels, width, height, px, py, distance > radius - OutlineWidth ? line : fill);
                    }
                }
            }
        }

        private static void Box(Color32[] pixels, int width, int height, Vector2 center, Vector2 half, Color32 fill, Color32 line)
        {
            Fill(pixels, width, height, new Rect(center - half, half * 2f), line);
            var inner = new Vector2(OutlineWidth, OutlineWidth);
            Fill(pixels, width, height, new Rect(center - half + inner, (half - inner) * 2f), fill);
        }

        // 지도 좌표의 사각형(위에서 아래로)을 칠한다.
        private static void Fill(Color32[] pixels, int width, int height, Rect area, Color32 color)
        {
            int minX = Mathf.RoundToInt(area.xMin * PixelsPerCell);
            int maxX = Mathf.RoundToInt(area.xMax * PixelsPerCell);
            int minY = Mathf.RoundToInt(area.yMin * PixelsPerCell);
            int maxY = Mathf.RoundToInt(area.yMax * PixelsPerCell);
            for (int py = minY; py < maxY; py++)
            {
                for (int px = minX; px < maxX; px++)
                {
                    Set(pixels, width, height, px, py, color);
                }
            }
        }

        // py 는 위에서 센 픽셀 줄이다. 텍스처는 아래가 0 이다.
        private static void Set(Color32[] pixels, int width, int height, int px, int py, Color32 color)
        {
            if (px < 0 || px >= width || py < 0 || py >= height)
            {
                return;
            }

            pixels[(height - 1 - py) * width + px] = color;
        }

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

        // 카드에서 조금 줄여 보이므로 부드럽게 거르고, 칸의 경계가 번지지 않게 압축하지 않는다 (넷을 합쳐 약 0.3 MP).
        private static Sprite Import(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerCell;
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
            internal MapSpec(string id, string nameKey, Vector2Int cell, string spawnId)
            {
                Id = id;
                NameKey = nameKey;
                Cell = cell;
                SpawnId = spawnId;
            }

            internal string Id { get; }
            internal string NameKey { get; }
            internal Vector2Int Cell { get; }
            internal string SpawnId { get; }
        }
    }
}
