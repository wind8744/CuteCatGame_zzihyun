using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 밭의 둥근 테두리 (M10g S3, 설계 §2 의 4) 를 실제 프리팹과 그림으로 본다: 밭의 단계마다 한 층이 그 단계에 열린 흙의 바깥 줄에만 조각을 두는가,
    /// 층의 순서가 갈린 흙의 덧그림과 덮개 사이인가, 지역이 받은 단계의 층만 그리는가, 계절의 풀 바꾸기가 보이지 않는 층의 조각까지 바꾸는가,
    /// 조각의 색이 그 계절 풀의 바탕색이고 띠가 이름대로의 변에 있는가, 조각이 없는 모양의 밭을 빌더가 막는가.
    /// 여기가 깨지면 에셋이 아니라 빌더 (PaintedRegions) 나 그림 (Art/Pipeline 의 soil_rim) 을 고치고 다시 만든다.
    /// </summary>
    public sealed class SoilRimAssetTests
    {
        private const string PrefabFolder = "Assets/_Project/Prefabs/Environment/";
        private const string VillageFolder = "Assets/_Project/Art/Painted/Village/";
        private const string PlaceholderTilesFolder = "Assets/_Project/Art/Tiles/";
        private const string GridPath = "Grid/";
        private const string FarmPrefab = "P_Region_Farm";
        private const string VillagePrefab = "P_Region_Village";
        private const string MarksLayerName = "PaintedMarks";
        private const string DecorLayerName = "Decor";
        private const string CropsLayerName = "FarmCrops";
        private const string RimTilePrefix = "TILE_SoilRim";
        private const string RimSpritePrefix = "Edges/SPR_Tile_SoilRim";
        private const string GrassSpritePrefix = "SPR_Tile_Grass";
        private const string PngExtension = ".png";
        private const string FarmId = "Farm";
        private const char GrassSymbol = 'g';
        private const char SoilSymbol = 's';

        // 조각의 이름 (열린 흙인 이웃의 마스크, 세 자리): 바깥 모서리 넷과 변 넷. 북쪽이 y + 1 이다.
        private const string TopLeft = "028";
        private const string Top = "124";
        private const string TopRight = "112";
        private const string Left = "031";
        private const string Right = "241";
        private const string BottomLeft = "007";
        private const string Bottom = "199";
        private const string BottomRight = "193";

        // 마스크의 비트 가운데 직교 이웃 넷 (그쪽 이웃이 열린 흙이면 그 변에는 띠가 없다).
        private const int NorthBit = 1;
        private const int EastBit = 4;
        private const int SouthBit = 16;
        private const int WestBit = 64;

        private const int TilePixels = 100;
        private const byte Opaque = 255;

        // 끝 단계보다 높은 단계 (ShowSoilRim 이 끝 단계의 층으로 답한다).
        private const int BeyondLastLevel = 7;

        // 단계마다 열린 흙: 농장은 6 × 3 → 10 × 3 → 10 × 4, 마을은 넓어지지 않는 4 × 2.
        private static readonly RectInt[] s_farmOpen = { new RectInt(5, 10, 6, 3), new RectInt(5, 10, 10, 3), new RectInt(5, 9, 10, 4) };
        private static readonly RectInt[] s_villageOpen = { new RectInt(16, 4, 4, 2) };
        private static readonly string[] s_fieldPrefabs = { FarmPrefab, VillagePrefab };
        private static readonly string[] s_noFieldPrefabs = { "P_Region_Ranch", "P_Region_Home", "P_Region_HomeLarge" };
        private static readonly string[] s_pieces = { TopLeft, Top, TopRight, Left, Right, BottomLeft, Bottom, BottomRight };
        private static readonly Season[] s_seasons = { Season.Spring, Season.Summer, Season.Autumn, Season.Winter };

        [Test]
        public void FieldRegions_RimLayers_RingTheOpenSoilOfEachLevel([ValueSource(nameof(s_fieldPrefabs))] string prefabName)
        {
            Region region = LoadPrefab(prefabName);
            RectInt[] open = OpenOf(prefabName);
            for (int level = 0; level < open.Length; level++)
            {
                AssertRing(Layer(region, PaintedRegions.SoilRimLayerName(level)), open[level], Season.Spring, prefabName + " " + level + " 단계");
            }

            Assert.IsNull(
                region.transform.Find(GridPath + PaintedRegions.SoilRimLayerName(open.Length)), prefabName + " 에 끝 단계 다음의 테두리 층이 있다");
        }

        [Test]
        public void FieldRegions_RimLayers_DrawOverSoilStateAndUnderCoversAndCrops([ValueSource(nameof(s_fieldPrefabs))] string prefabName)
        {
            Region region = LoadPrefab(prefabName);
            int marks = Renderer(region, MarksLayerName).sortingOrder;
            int decor = Renderer(region, DecorLayerName).sortingOrder;
            int crops = Renderer(region, CropsLayerName).sortingOrder;
            for (int level = 0; level < OpenOf(prefabName).Length; level++)
            {
                TilemapRenderer rim = Renderer(region, PaintedRegions.SoilRimLayerName(level));
                Assert.AreEqual(PaintedRegions.SoilRimOrder, rim.sortingOrder, "테두리 층의 순서 " + level);
                Assert.Greater(rim.sortingOrder, marks, "갈린 흙·젖은 흙의 덧그림보다 위여야 함께 깎인다");
                Assert.Less(rim.sortingOrder, decor, "잠긴 칸의 덮개보다 아래여야 한다");
                Assert.Less(rim.sortingOrder, crops, "작물보다 아래여야 한다");
                Assert.AreEqual(Renderer(region, MarksLayerName).sortingLayerID, rim.sortingLayerID, "정렬 층이 다르면 순서가 뜻이 없다");

                // 프리팹은 처음의 밭의 둘레만 그린다. 지금 단계의 층은 지역에 들어설 때 고른다.
                Assert.AreEqual(level == 0, rim.enabled, "프리팹에서 그리는 테두리 층 " + level);
            }
        }

        [Test]
        public void Regions_WithoutAField_HaveNoRimLayer([ValueSource(nameof(s_noFieldPrefabs))] string prefabName)
        {
            Region prefab = LoadPrefab(prefabName);
            Assert.IsNull(prefab.transform.Find(GridPath + PaintedRegions.SoilRimLayerName(0)), prefabName + " 에 테두리 층이 있다");

            Region region = Object.Instantiate(prefab);
            try
            {
                Assert.DoesNotThrow(() => region.ShowSoilRim(1), "밭이 없는 지역은 아무 일도 없다");
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        [Test]
        public void ShowSoilRim_Level_DrawsOnlyThatLayerAndStopsAtTheLastOne()
        {
            Region farm = Object.Instantiate(LoadPrefab(FarmPrefab));
            Region village = Object.Instantiate(LoadPrefab(VillagePrefab));
            try
            {
                int last = s_farmOpen.Length - 1;
                foreach (int level in new[] { 1, last, 0, BeyondLastLevel })
                {
                    farm.ShowSoilRim(level);
                    AssertShown(farm, s_farmOpen.Length, Mathf.Min(level, last));
                }

                // 마을의 밭은 넓어지지 않는다: 농장의 단계가 몇이든 하나뿐인 층이 그대로 보인다.
                village.ShowSoilRim(last);
                AssertShown(village, s_villageOpen.Length, 0);
            }
            finally
            {
                Object.DestroyImmediate(farm.gameObject);
                Object.DestroyImmediate(village.gameObject);
            }
        }

        [Test]
        public void SwapTerrainTile_Season_SwapsTheRimOnEveryLevelLayer()
        {
            Region region = Object.Instantiate(LoadPrefab(FarmPrefab));
            try
            {
                // 계절은 어느 계절에서 어느 계절로든 건너뛴다. 보이지 않는 단계의 층도 함께 바뀌어야 넓힌 순간에 그 계절의 둘레가 나온다.
                region.SwapTerrainTile(PlaceholderTile("TILE_Grass"), PlaceholderTile("TILE_GrassWinter"));
                AssertEveryLevel(region, Season.Winter);

                region.SwapTerrainTile(PlaceholderTile("TILE_GrassWinter"), PlaceholderTile("TILE_GrassSummer"));
                AssertEveryLevel(region, Season.Summer);

                region.ShowSoilRim(1);
                region.SwapTerrainTile(PlaceholderTile("TILE_GrassSummer"), PlaceholderTile("TILE_GrassAutumn"));
                AssertEveryLevel(region, Season.Autumn);
                AssertShown(region, s_farmOpen.Length, 1);
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        [Test]
        public void RimSprites_EverySeason_AreThatSeasonsGrassOnTheOpenSides()
        {
            foreach (Season season in s_seasons)
            {
                Color32 grass = MostCommonColor(ReadPng(VillageFolder + GrassSpritePrefix + season + PngExtension));
                foreach (string piece in s_pieces)
                {
                    string path = VillageFolder + RimSpritePrefix + season + "_" + piece + PngExtension;
                    Color32[] pixels = ReadPng(path);
                    Assert.AreEqual(TilePixels * TilePixels, pixels.Length, path + " 의 크기");

                    // 불투명한 곳은 모두 그 계절 풀의 바탕색이다 (옆 칸의 풀과 이어진다). 반투명한 곳은 풀과 흙 사이의 금과 가장자리의 번짐뿐이다.
                    int opaque = 0;
                    int offColor = 0;
                    foreach (Color32 pixel in pixels)
                    {
                        if (pixel.a == Opaque)
                        {
                            opaque++;
                            offColor += pixel.r == grass.r && pixel.g == grass.g && pixel.b == grass.b ? 0 : 1;
                        }
                    }

                    Assert.Greater(opaque, 0, path + " 에 풀색의 띠가 없다");
                    Assert.AreEqual(0, offColor, path + " 의 불투명한 곳에 풀의 바탕색 " + grass + " 이 아닌 색이 있다");

                    // 띠는 열린 흙이 아닌 이웃 쪽의 변에만 있다: 그 변의 가운데는 풀이고, 열린 흙 쪽의 변과 칸의 가운데는 비어 흙이 보인다.
                    int mask = int.Parse(piece, CultureInfo.InvariantCulture);
                    int middle = TilePixels / 2;
                    int far = TilePixels - 1;
                    AssertSide(pixels, middle, far, (mask & NorthBit) == 0, path + " 의 위 변");
                    AssertSide(pixels, far, middle, (mask & EastBit) == 0, path + " 의 오른쪽 변");
                    AssertSide(pixels, middle, 0, (mask & SouthBit) == 0, path + " 의 아래 변");
                    AssertSide(pixels, 0, middle, (mask & WestBit) == 0, path + " 의 왼쪽 변");
                    AssertSide(pixels, middle, middle, false, path + " 의 가운데");
                }
            }
        }

        [TestCase("LShape")]
        [TestCase("LoneCell")]
        public void Builder_FieldShapeWithoutRimPieces_IsRejected(string kind)
        {
            PlaceholderRegions.RegionSpec[] specs = PlaceholderRegions.CreateSpecs();
            PlaceholderRegions.RegionSpec farm = FindSpec(specs, FarmId);
            Assert.DoesNotThrow(() => PlaceholderRegions.Validate(specs), "준비: 지금의 지도는 맞는 표다");
            switch (kind)
            {
                case "LShape":
                    // 2 단계의 줄을 왼쪽 여섯 칸으로 줄인다 (나머지는 풀): 다 넓힌 밭이 ㄴ 자라 안쪽 모서리의 조각이 필요하다.
                    farm.ExpansionSoil = new[] { farm.ExpansionSoil[0], new RectInt(5, 9, 6, 1) };
                    Repaint(farm, new RectInt(11, 9, 4, 1), GrassSymbol);
                    break;
                case "LoneCell":
                    // 밭에서 한 칸 떨어진 풀 한 칸이 3 단계에 열린다: 한 칸짜리 밭에는 얹을 조각이 없다.
                    var lone = new RectInt(16, 11, 1, 1);
                    farm.ExpansionSoil = new[] { farm.ExpansionSoil[0], farm.ExpansionSoil[1], lone };
                    Repaint(farm, lone, SoilSymbol);
                    break;
                default:
                    throw new ArgumentException("모르는 종류: " + kind, nameof(kind));
            }

            var rejected = Assert.Throws<InvalidOperationException>(() => PlaceholderRegions.Validate(specs));
            StringAssert.Contains("테두리 조각이 없다", rejected.Message, "다른 까닭으로 막혔다");
        }

        private static RectInt[] OpenOf(string prefabName)
        {
            return prefabName == FarmPrefab ? s_farmOpen : s_villageOpen;
        }

        private static void AssertEveryLevel(Region region, Season season)
        {
            for (int level = 0; level < s_farmOpen.Length; level++)
            {
                AssertRing(Layer(region, PaintedRegions.SoilRimLayerName(level)), s_farmOpen[level], season, season + " " + level + " 단계");
            }
        }

        // 그 층에 놓인 타일이 그 사각형의 바깥 줄의 조각 그대로인지: 바깥 줄의 칸마다 자리에 맞는 그 계절의 조각, 안쪽 칸과 사각형 밖에는 없다.
        private static void AssertRing(Tilemap layer, RectInt open, Season season, string where)
        {
            int expected = 0;
            foreach (Vector2Int cell in open.allPositionsWithin)
            {
                string piece = PieceAt(open, cell);
                TileBase tile = layer.GetTile(new Vector3Int(cell.x, cell.y, 0));
                if (piece == null)
                {
                    Assert.IsNull(tile, where + ": 안쪽 칸에 테두리가 있다 " + cell);
                    continue;
                }

                expected++;
                Assert.AreEqual(RimTilePrefix + season + "_" + piece, tile != null ? tile.name : null, where + ": 바깥 줄의 칸 " + cell);
            }

            // 프리팹 에셋의 층일 수 있어 상자를 줄이지 않는다 (CompressBounds 는 에셋을 고친다). 넓은 상자를 그대로 돈다.
            int placed = 0;
            foreach (Vector3Int cell in layer.cellBounds.allPositionsWithin)
            {
                placed += layer.HasTile(cell) ? 1 : 0;
            }

            Assert.AreEqual(expected, placed, where + ": 열린 흙의 바깥 줄 밖에 테두리가 있다");
        }

        // 사각형 안의 칸에 얹는 조각. 안쪽 칸이면 null.
        private static string PieceAt(RectInt open, Vector2Int cell)
        {
            bool isLeft = cell.x == open.xMin;
            bool isRight = cell.x == open.xMax - 1;
            bool isBottom = cell.y == open.yMin;
            bool isTop = cell.y == open.yMax - 1;
            if (isTop)
            {
                return isLeft ? TopLeft : isRight ? TopRight : Top;
            }

            if (isBottom)
            {
                return isLeft ? BottomLeft : isRight ? BottomRight : Bottom;
            }

            return isLeft ? Left : isRight ? Right : null;
        }

        private static void AssertShown(Region region, int layerCount, int shown)
        {
            for (int level = 0; level < layerCount; level++)
            {
                Assert.AreEqual(
                    level == shown, Renderer(region, PaintedRegions.SoilRimLayerName(level)).enabled, region.name + " 의 테두리 층 " + level + " (보일 층 " + shown + ")");
            }
        }

        // x 는 왼쪽부터, y 는 아래부터 (GetPixels32 의 순서).
        private static void AssertSide(Color32[] pixels, int x, int y, bool isGrass, string where)
        {
            byte alpha = pixels[y * TilePixels + x].a;
            if (isGrass)
            {
                Assert.AreEqual(Opaque, alpha, where + " 이 풀로 덮이지 않았다");
            }
            else
            {
                Assert.AreEqual(0, alpha, where + " 이 비어 있지 않다");
            }
        }

        // 풀 타일의 바탕색: 가장 많이 쓰인 색 (풀포기와 점은 그 위의 작은 무늬다).
        private static Color32 MostCommonColor(Color32[] pixels)
        {
            var counts = new Dictionary<int, int>();
            Color32 best = default;
            int bestCount = 0;
            foreach (Color32 pixel in pixels)
            {
                int key = (pixel.r << 16) | (pixel.g << 8) | pixel.b;
                counts.TryGetValue(key, out int count);
                counts[key] = count + 1;
                if (count + 1 > bestCount)
                {
                    bestCount = count + 1;
                    best = pixel;
                }
            }

            return best;
        }

        // 압축되기 전의 원본 (에셋이 아니라 파일) 을 읽는다.
        private static Color32[] ReadPng(string assetPath)
        {
            Assert.IsTrue(File.Exists(assetPath), "그림이 없다: " + assetPath);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(assetPath)), "그림을 풀 수 없다: " + assetPath);
                return texture.GetPixels32();
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        private static PlaceholderRegions.RegionSpec FindSpec(PlaceholderRegions.RegionSpec[] specs, string regionId)
        {
            foreach (PlaceholderRegions.RegionSpec spec in specs)
            {
                if (spec.Id == regionId)
                {
                    return spec;
                }
            }

            Assert.Fail("지역의 지도가 없다: " + regionId);
            return null;
        }

        // 지도의 그 사각형을 한 글자로 다시 칠한다 (지도의 첫 줄이 맨 위다).
        private static void Repaint(PlaceholderRegions.RegionSpec spec, RectInt rect, char symbol)
        {
            foreach (Vector2Int cell in rect.allPositionsWithin)
            {
                int row = spec.Rows.Length - 1 - cell.y;
                char[] line = spec.Rows[row].ToCharArray();
                line[cell.x] = symbol;
                spec.Rows[row] = new string(line);
            }
        }

        private static Region LoadPrefab(string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + name + ".prefab");
            Assert.IsNotNull(prefab, "프리팹이 없다: " + name);
            return prefab.GetComponent<Region>();
        }

        private static Tilemap Layer(Region region, string name)
        {
            Transform layer = region.transform.Find(GridPath + name);
            Assert.IsNotNull(layer, region.name + " 에 층이 없다: " + name);
            return layer.GetComponent<Tilemap>();
        }

        private static TilemapRenderer Renderer(Region region, string name)
        {
            return Layer(region, name).GetComponent<TilemapRenderer>();
        }

        private static TileBase PlaceholderTile(string name)
        {
            var tile = AssetDatabase.LoadAssetAtPath<TileBase>(PlaceholderTilesFolder + name + ".asset");
            Assert.IsNotNull(tile, name);
            return tile;
        }
    }
}
