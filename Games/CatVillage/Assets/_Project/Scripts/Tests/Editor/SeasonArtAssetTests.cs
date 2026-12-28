using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 빌더가 만든 계절의 타일과 날씨의 그림이 제품 결정과 맞는지, 그리고 지역의 타일 바꾸기가 풀과 나무만 바꾸는지를
    /// 실제 Village 프리팹으로 확인한다. 그림의 원본은 빌더다. 여기가 깨지면 에셋이 아니라 빌더를 고치고 다시 돌린다.
    /// </summary>
    public sealed class SeasonArtAssetTests
    {
        private const string VillageAssetPath = "Assets/_Project/Data/SO_Region_Village.asset";
        private const string TilesFolder = "Assets/_Project/Art/Tiles";
        private const string WeatherSpritesFolder = "Assets/_Project/Art/Sprites/Weather";
        private const string AssetExtension = ".asset";
        private const string PngExtension = ".png";

        // Application.dataPath 아래의 폴더. PNG 를 임포트를 거치지 않고 파일로 읽는다.
        private const string TileSpriteFilesFolder = "_Project/Art/Sprites/Tiles";
        private const string WeatherSpriteFilesFolder = "_Project/Art/Sprites/Weather";

        // HUD 가 쓰는 새 날씨 그림의 폴더 (M10g S2). 이름은 임시 그림과 같다.
        private const string PaintedIconFilesFolder = "_Project/Art/Painted/Icons";

        private const string TileNamePrefix = "TILE_";
        private const string TileSpriteNamePrefix = "SPR_Tile_";
        private const string GrassName = "Grass";
        private const string GrassSummerName = "GrassSummer";
        private const string GrassAutumnName = "GrassAutumn";
        private const string GrassWinterName = "GrassWinter";
        private const string TreeName = "Tree";
        private const string TreeSummerName = "TreeSummer";
        private const string TreeAutumnName = "TreeAutumn";
        private const string TreeWinterName = "TreeWinter";
        private const string PathTileName = "TILE_Path";
        private const string SoilTileName = "TILE_Soil";
        private const string WallTileName = "TILE_Wall";

        private const string ClearIconName = "SPR_Icon_WeatherClear";
        private const string RainIconName = "SPR_Icon_WeatherRain";
        private const string SnowIconName = "SPR_Icon_WeatherSnow";
        private const string RainOverlayName = "SPR_Weather_Rain";
        private const string SnowOverlayName = "SPR_Weather_Snow";

        private const string GroundLayerPath = "Grid/Ground";
        private const string ObstaclesLayerPath = "Grid/Obstacles";

        private const int OverlaySize = 64;

        // LoadImage 가 PNG 의 크기로 바꾼다. 처음 크기는 의미가 없다.
        private const int ScratchTextureSize = 2;
        private const byte Opaque = 255;

        // 노란 픽셀: 붉은 기와 초록 기가 이 값 이상이고 푸른 기가 YellowMaxBlue 이하다.
        private const byte YellowMinRedGreen = 178;
        private const byte YellowMaxBlue = 128;

        // 파란 픽셀: 푸른 기가 붉은 기보다 이만큼 넘게 크다.
        private const int BlueMargin = 40;

        [Test]
        public void SeasonTiles_GrassAndTree_ExistPerSeasonAndDiffer()
        {
            string[] grassNames = { GrassName, GrassSummerName, GrassAutumnName, GrassWinterName };
            string[] treeNames = { TreeName, TreeSummerName, TreeAutumnName, TreeWinterName };

            foreach (string name in grassNames)
            {
                RequireSeasonTile(name);
            }

            foreach (string name in treeNames)
            {
                RequireSeasonTile(name);
            }

            // 같은 그림이 둘이면 그 두 계절이 화면에서 구분되지 않는다.
            AssertFilesDiffer(ToTileSpriteFiles(grassNames));
            AssertFilesDiffer(ToTileSpriteFiles(treeNames));
        }

        [Test]
        public void SeasonTiles_Colours_FollowTheSeason()
        {
            Color spring = ReadOpaqueAverage(TileSpriteFile(GrassName));
            Color summer = ReadOpaqueAverage(TileSpriteFile(GrassSummerName));
            Color autumn = ReadOpaqueAverage(TileSpriteFile(GrassAutumnName));
            Color winter = ReadOpaqueAverage(TileSpriteFile(GrassWinterName));

            Assert.Greater(Brightness(winter), Brightness(spring), "겨울의 풀이 봄의 풀보다 밝아야 한다 (눈)");
            Assert.Greater(Brightness(spring), Brightness(summer), "여름의 풀이 봄의 풀보다 짙어야 한다");
            Assert.Greater(autumn.r, autumn.g, "가을의 풀은 붉은 기가 초록보다 커야 한다");

            Color springTree = ReadOpaqueAverage(TileSpriteFile(TreeName));
            Color winterTree = ReadOpaqueAverage(TileSpriteFile(TreeWinterName));
            Assert.Greater(Brightness(winterTree), Brightness(springTree), "겨울의 나무가 봄의 나무보다 밝아야 한다");
        }

        [Test]
        public void WeatherArt_IconsAndPatterns_ExistAndDiffer()
        {
            string[] iconNames = { ClearIconName, RainIconName, SnowIconName };
            var iconFiles = new List<string>();
            foreach (string name in iconNames)
            {
                string path = WeatherSpritesFolder + "/" + name + PngExtension;
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                Assert.IsTrue(sprite != null, "날씨의 그림이 없다: " + path);
                iconFiles.Add(WeatherSpriteFile(name));
            }

            AssertFilesDiffer(iconFiles);

            Assert.Greater(
                CountPixels(WeatherSpriteFile(ClearIconName), IsYellow), 0, "맑음의 그림에 노란 픽셀이 없다");
            Assert.Greater(CountPixels(WeatherSpriteFile(RainIconName), IsBlue), 0, "비의 그림에 파란 픽셀이 없다");

            // HUD 에 실제로 보이는 새 그림도 서로 다르고 뜻의 색을 갖는다.
            var paintedFiles = new List<string>();
            foreach (string name in iconNames)
            {
                paintedFiles.Add(PaintedIconFilesFolder + "/" + name + PngExtension);
            }

            AssertFilesDiffer(paintedFiles);
            Assert.Greater(CountPixels(paintedFiles[0], IsYellow), 0, "새 맑음의 그림에 노란 픽셀이 없다");
            Assert.Greater(CountPixels(paintedFiles[1], IsBlue), 0, "새 비의 그림에 파란 픽셀이 없다");

            string[] overlayNames = { RainOverlayName, SnowOverlayName };
            var overlayFiles = new List<string>();
            foreach (string name in overlayNames)
            {
                string path = WeatherSpritesFolder + "/" + name + PngExtension;
                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                Assert.IsTrue(texture != null, "떨어지는 무늬가 없다: " + path);
                Assert.AreEqual(OverlaySize, texture.width, path);
                Assert.AreEqual(OverlaySize, texture.height, path);
                Assert.AreEqual(TextureWrapMode.Repeat, texture.wrapMode, "무늬는 이어 붙여 그린다: " + path);

                // 바탕이 투명해야 월드가 비쳐 보인다.
                string file = WeatherSpriteFile(name);
                int clearCount = CountPixels(file, IsClear);
                Assert.Greater(clearCount * 2, OverlaySize * OverlaySize, "무늬의 투명한 픽셀이 절반을 넘지 않는다: " + path);
                Assert.Less(clearCount, OverlaySize * OverlaySize, "무늬에 그려진 것이 없다: " + path);
                overlayFiles.Add(file);
            }

            AssertFilesDiffer(overlayFiles);
        }

        [Test]
        public void SwapTerrainTile_GrassAndTree_ReplacesOnlyThoseTiles()
        {
            Tile grass = RequireSeasonTile(GrassName);
            Tile grassWinter = RequireSeasonTile(GrassWinterName);
            Tile tree = RequireSeasonTile(TreeName);
            Tile treeWinter = RequireSeasonTile(TreeWinterName);
            Region prefab = LoadVillagePrefab();

            // swapped 는 바꾸고 untouched 는 그대로 둔다.
            Region swapped = Object.Instantiate(prefab);
            Region untouched = Object.Instantiate(prefab);
            try
            {
                // WalkGrid 는 처음 읽을 때 한 번 만들어 담아 둔다. 바꾼 타일맵에서 계산되게, 읽기 전에 바꾼다.
                swapped.SwapTerrainTile(grass, grassWinter);
                swapped.SwapTerrainTile(tree, treeWinter);

                Assert.AreEqual(grassWinter.name, TileNameAt(swapped, GroundLayerPath, GrassCell()));
                Assert.AreEqual(grassWinter.name, TileNameAt(swapped, GroundLayerPath, TreeCell()), "나무 아래의 풀");
                Assert.AreEqual(treeWinter.name, TileNameAt(swapped, ObstaclesLayerPath, TreeCell()));

                Assert.AreEqual(PathTileName, TileNameAt(swapped, GroundLayerPath, PathCell()));
                Assert.AreEqual(SoilTileName, TileNameAt(swapped, GroundLayerPath, SoilCell()));
                Assert.AreEqual(WallTileName, TileNameAt(swapped, ObstaclesLayerPath, WallCell()));

                WalkGrid changed = swapped.WalkGrid;
                WalkGrid expected = untouched.WalkGrid;
                Assert.AreEqual(expected.Origin, changed.Origin);
                Assert.AreEqual(expected.Width, changed.Width);
                Assert.AreEqual(expected.Height, changed.Height);
                for (int y = expected.Origin.y; y < expected.Origin.y + expected.Height; y++)
                {
                    for (int x = expected.Origin.x; x < expected.Origin.x + expected.Width; x++)
                    {
                        var cell = new Vector2Int(x, y);
                        Assert.AreEqual(
                            expected.IsWalkable(cell), changed.IsWalkable(cell), "걸을 수 있는 칸이 다르다: " + cell);
                    }
                }

                Assert.IsTrue(changed.IsWalkable(GrassCell()));
                Assert.IsFalse(changed.IsWalkable(TreeCell()));

                // 프리팹 에셋은 봄의 그림 그대로다.
                Assert.AreEqual(grass.name, TileNameAt(prefab, GroundLayerPath, GrassCell()), "프리팹 에셋이 바뀌었다");
            }
            finally
            {
                Object.DestroyImmediate(swapped.gameObject);
                Object.DestroyImmediate(untouched.gameObject);
            }
        }

        [TestCase(null, GrassWinterName)]
        [TestCase(GrassName, null)]
        [TestCase(GrassName, GrassName)]
        public void SwapTerrainTile_NullOrSameTile_ChangesNothing(string fromName, string toName)
        {
            Tile grass = RequireSeasonTile(GrassName);
            Tile from = fromName == null ? null : RequireSeasonTile(fromName);
            Tile to = toName == null ? null : RequireSeasonTile(toName);

            Region region = Object.Instantiate(LoadVillagePrefab());
            try
            {
                Assert.DoesNotThrow(() => region.SwapTerrainTile(from, to));

                Assert.AreEqual(grass.name, TileNameAt(region, GroundLayerPath, GrassCell()));
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        // 걸을 수 있는 풀 칸.
        private static Vector2Int GrassCell()
        {
            return new Vector2Int(1, 1);
        }

        // 지도 구석의 나무 (바닥은 풀이다).
        private static Vector2Int TreeCell()
        {
            return new Vector2Int(0, 0);
        }

        private static Vector2Int PathCell()
        {
            return new Vector2Int(1, 10);
        }

        // 갈기 전의 맨흙.
        private static Vector2Int SoilCell()
        {
            return new Vector2Int(16, 4);
        }

        private static Vector2Int WallCell()
        {
            return new Vector2Int(5, 18);
        }

        private static Region LoadVillagePrefab()
        {
            RegionDefinition definition = AssetDatabase.LoadAssetAtPath<RegionDefinition>(VillageAssetPath);
            Assert.IsNotNull(definition, "지역 정의가 없다: " + VillageAssetPath);
            Assert.IsNotNull(definition.Prefab, "Village 의 프리팹이 비어 있다");
            return definition.Prefab;
        }

        private static Tile RequireSeasonTile(string name)
        {
            string path = TilesFolder + "/" + TileNamePrefix + name + AssetExtension;
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            Assert.IsTrue(tile != null, "계절의 타일이 없다: " + path);
            Assert.IsTrue(tile.sprite != null, "타일에 스프라이트가 없다: " + path);
            Assert.AreEqual(TileSpriteNamePrefix + name, tile.sprite.name);
            return tile;
        }

        // 그 층의 그 칸에 놓인 타일의 이름. 타일이 없으면 null.
        private static string TileNameAt(Region region, string layerPath, Vector2Int cell)
        {
            Transform layer = region.transform.Find(layerPath);
            Assert.IsNotNull(layer, "지역에 층이 없다: " + layerPath);
            TileBase tile = layer.GetComponent<Tilemap>().GetTile(new Vector3Int(cell.x, cell.y, 0));
            return tile == null ? null : tile.name;
        }

        private static string TileSpriteFile(string tileName)
        {
            return TileSpriteFilesFolder + "/" + TileSpriteNamePrefix + tileName + PngExtension;
        }

        private static List<string> ToTileSpriteFiles(string[] tileNames)
        {
            var files = new List<string>();
            foreach (string name in tileNames)
            {
                files.Add(TileSpriteFile(name));
            }

            return files;
        }

        private static string WeatherSpriteFile(string spriteName)
        {
            return WeatherSpriteFilesFolder + "/" + spriteName + PngExtension;
        }

        private static float Brightness(Color color)
        {
            return color.r + color.g + color.b;
        }

        private static bool IsYellow(Color32 pixel)
        {
            return pixel.a == Opaque && pixel.r >= YellowMinRedGreen && pixel.g >= YellowMinRedGreen
                && pixel.b <= YellowMaxBlue;
        }

        private static bool IsBlue(Color32 pixel)
        {
            return pixel.a == Opaque && pixel.b > pixel.r + BlueMargin;
        }

        private static bool IsClear(Color32 pixel)
        {
            return pixel.a == 0;
        }

        // PNG 파일을 직접 읽는다. 임포트 설정(압축, 색 공간)을 거치지 않은 원본 값이다.
        private static Color32[] ReadPixels(string relativePath)
        {
            string path = Path.Combine(Application.dataPath, relativePath);
            Assert.IsTrue(File.Exists(path), "그림 파일이 없다: " + path);

            var texture = new Texture2D(ScratchTextureSize, ScratchTextureSize);
            try
            {
                Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(path)), "PNG 를 읽지 못했다: " + path);
                Color32[] pixels = texture.GetPixels32();
                Assert.Greater(pixels.Length, 0, "PNG 에 픽셀이 없다: " + path);
                return pixels;
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        // 불투명한 픽셀의 성분별 평균 (0~255).
        private static Color ReadOpaqueAverage(string relativePath)
        {
            Color32[] pixels = ReadPixels(relativePath);
            long red = 0L;
            long green = 0L;
            long blue = 0L;
            int count = 0;
            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].a != Opaque)
                {
                    continue;
                }

                red += pixels[i].r;
                green += pixels[i].g;
                blue += pixels[i].b;
                count++;
            }

            Assert.Greater(count, 0, "불투명한 픽셀이 없다: " + relativePath);
            return new Color(red / (float)count, green / (float)count, blue / (float)count, 1f);
        }

        private static int CountPixels(string relativePath, Func<Color32, bool> matches)
        {
            Color32[] pixels = ReadPixels(relativePath);
            int count = 0;
            for (int i = 0; i < pixels.Length; i++)
            {
                if (matches(pixels[i]))
                {
                    count++;
                }
            }

            return count;
        }

        private static void AssertFilesDiffer(List<string> relativePaths)
        {
            var seen = new Dictionary<string, string>();
            foreach (string relativePath in relativePaths)
            {
                string path = Path.Combine(Application.dataPath, relativePath);
                Assert.IsTrue(File.Exists(path), "그림 파일이 없다: " + path);
                string content = Convert.ToBase64String(File.ReadAllBytes(path));
                if (seen.TryGetValue(content, out string same))
                {
                    Assert.Fail("그림 둘이 같다: " + same + ", " + relativePath);
                }

                seen.Add(content, relativePath);
            }
        }
    }
}
