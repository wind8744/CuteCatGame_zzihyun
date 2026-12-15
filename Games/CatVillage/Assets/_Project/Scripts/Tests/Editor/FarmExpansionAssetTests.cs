using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 밭 넓히기의 데이터를 에셋에서 확인한다 (M11 S2): 처음의 흙 26 칸이 M10d 그대로인가, 단계마다의 칸 수 (26 → 38 → 48),
    /// 넓히면 열리는 칸의 자리와 순서, 그 칸이 지도와 프리팹에서 처음부터 흙인가 (잠긴 동안은 덮개가 가린다, M11 S3), 넓히는 값,
    /// 넓히기를 사는 표지판의 자리와 잠긴 칸의 덮개 그림. 빌더의 검증이 틀린 표를 막는지도 본다.
    /// </summary>
    public sealed class FarmExpansionAssetTests
    {
        private const string DataFolder = "Assets/_Project/Data";
        private const string WorldAssetPath = DataFolder + "/SO_World_Main.asset";
        private const string SettingsAssetPath = DataFolder + "/SO_ExpansionSettings_Main.asset";
        private const string GroundPath = "Grid/Ground";
        private const string ObstaclesPath = "Grid/Obstacles";
        private const string PaintedGroundPath = "Grid/PaintedGround";
        private const string DecorPath = "Grid/Decor";
        private const string GrassTileName = "TILE_Grass";
        private const string SoilTileName = "TILE_Soil";

        // 잠긴 칸의 덮개와 표지판의 그림 (그림 들이기가 만든 에셋).
        private const string VillageArtFolder = "Assets/_Project/Art/Painted/Village/";
        private const string WeedTilePrefix = "TILE_Weeds_";
        private const string WeedSpritePrefix = "SPR_Tile_Weeds_";
        private const string WeedTuftTilePrefix = "TILE_WeedTufts_";
        private const string WeedTuftSpritePrefix = "SPR_Tile_WeedTufts_";
        private const string FarmSignSpritePath = VillageArtFolder + "SPR_ExpansionSign_Farm.png";
        private const string RanchSignSpritePath = VillageArtFolder + "SPR_ExpansionSign_Ranch.png";
        private const string BadgeOnSpritePath = VillageArtFolder + "SPR_ExpansionBadge_On.png";
        private const string BadgeOffSpritePath = VillageArtFolder + "SPR_ExpansionBadge_Off.png";
        private const string PngExtension = ".png";

        // "풀만" 그림 (R1): 바탕이 빠져 그림의 대부분이 투명하다 (실측 84–89 %). 풀이 조금은 남아 있다 (불투명 3–6 %).
        private const float MinClearRatio = 0.7f;
        private const float MinOpaqueRatio = 0.02f;

        // 딱지의 초록과 회색을 가르는 채도 (가장 큰 색 성분과 가장 작은 색 성분의 차, 0–255). 실측: 초록 딱지는 74, 회색은 16 까지다.
        private const int GreyChromaLimit = 30;
        private const string AssetExtension = ".asset";
        private const int WeedVariantCount = 5;
        private const int SeasonCount = 4;
        private const int PixelsPerUnit = 100;
        private const int TilePixels = 100;
        private const float PivotTolerance = 0.001f;

        // 키 큰 소품의 발: 보이는 맨 아랫줄이 캔버스 아래에서 이만큼(픽셀) 위다 (PaintedArtRules 의 규칙과 같은 값).
        private const int FeetMarginPixels = 4;

        private const string VillageId = "Village";
        private const string FarmId = "Farm";
        private const string HomeId = "Home";
        private const string RanchId = "Ranch";

        private const int BaseLevel = 0;
        private const int FirstLevel = 1;
        private const int SecondLevel = 2;

        // 단계마다 모든 지역의 흙 칸의 수 (설계 §1-3).
        private const int BaseSoilCount = 26;
        private const int FirstLevelSoilCount = 38;
        private const int SecondLevelSoilCount = 48;

        // 지역마다: Farm 18 → 30 → 40, Village 는 언제나 8.
        private const int FarmBaseSoilCount = 18;
        private const int FarmFirstLevelSoilCount = 30;
        private const int FarmSecondLevelSoilCount = 40;
        private const int VillageSoilCount = 8;

        // 밭을 넓히는 값 (사용자 결정 §9 174, 2 단계는 175 에서 6,000 → 5,000).
        private const int FirstLevelPrice = 2000;
        private const int SecondLevelPrice = 5000;

        // 지도의 빈 풀, 흙, 길, 들꽃의 글자.
        private const char GrassSymbol = 'g';
        private const char SoilSymbol = 's';
        private const char PathSymbol = 'p';
        private const char FlowerSymbol = '*';
        private const char TreeSymbol = 'T';

        // M10d 의 흙: Farm 6 × 3 (x 5–10, y 10–12), Village 4 × 2 (x 16–19, y 4–5).
        private static readonly RectInt s_farmBase = new RectInt(5, 10, 6, 3);
        private static readonly RectInt s_villageBase = new RectInt(16, 4, 4, 2);

        // 넓히면 열리는 흙 (설계 §2.3): 1 단계는 오른쪽 4 × 3, 2 단계는 아래 한 줄 10 × 1.
        private static readonly RectInt s_farmFirst = new RectInt(11, 10, 4, 3);
        private static readonly RectInt s_farmSecond = new RectInt(5, 9, 10, 1);

        // 1 단계의 자리에 있던 들꽃이 옮겨 간 칸. 표지판 (15, 9) 의 곁(여덟 칸)을 비우려고 한 칸 더 뗐다 (R1).
        private static readonly Vector2Int s_movedFlower = new Vector2Int(17, 10);

        // 밭의 표지판이 서는 칸: 1 단계의 덩어리와 2 단계의 줄이 만나는 모서리의 옆, 큰길 (15, 8) 의 바로 위.
        private static readonly Vector2Int s_farmSign = new Vector2Int(15, 9);
        private static readonly Vector2Int s_belowFarmSign = new Vector2Int(15, 8);

        [Test]
        public void Regions_BaseSoilCells_AreTheM10dTwentySixInTheSameOrder()
        {
            WorldDefinition world = LoadWorld();

            // 넓히기가 생겨도 처음의 흙은 칸도 순서도 그대로다 (y 오름차순, 같은 y 안에서는 x 오름차순).
            CollectionAssert.AreEqual(CellsOf(s_farmBase), OpenCells(RequireRegion(world, FarmId), BaseLevel), "Farm 의 처음의 흙");
            CollectionAssert.AreEqual(
                CellsOf(s_villageBase), OpenCells(RequireRegion(world, VillageId), BaseLevel), "Village 의 처음의 흙");
            Assert.AreEqual(BaseSoilCount, world.GetSoilCellCount(BaseLevel));
        }

        [Test]
        public void World_SoilCellCount_GrowsByLevel()
        {
            WorldDefinition world = LoadWorld();
            RegionDefinition farm = RequireRegion(world, FarmId);
            RegionDefinition village = RequireRegion(world, VillageId);

            Assert.AreEqual(SecondLevel, world.MaxSoilLevel, "밭의 끝 단계");
            Assert.AreEqual(BaseSoilCount, world.GetSoilCellCount(BaseLevel));
            Assert.AreEqual(FirstLevelSoilCount, world.GetSoilCellCount(FirstLevel));
            Assert.AreEqual(SecondLevelSoilCount, world.GetSoilCellCount(SecondLevel));

            Assert.AreEqual(FarmBaseSoilCount, farm.GetSoilCellCount(BaseLevel));
            Assert.AreEqual(FarmFirstLevelSoilCount, farm.GetSoilCellCount(FirstLevel));
            Assert.AreEqual(FarmSecondLevelSoilCount, farm.GetSoilCellCount(SecondLevel));

            // 끝 단계를 넘겨 물어도 모든 단계의 칸에서 멈춘다. 음수는 처음의 흙만이다.
            Assert.AreEqual(FarmSecondLevelSoilCount, farm.GetSoilCellCount(int.MaxValue));
            Assert.AreEqual(FarmBaseSoilCount, farm.GetSoilCellCount(-1));

            // Village 의 밭은 넓어지지 않는다. 실내와 목장에는 어느 단계에도 흙이 없다.
            Assert.AreEqual(BaseLevel, village.MaxSoilLevel);
            Assert.AreEqual(VillageSoilCount, village.GetSoilCellCount(SecondLevel));
            Assert.AreEqual(0, RequireRegion(world, HomeId).GetSoilCellCount(SecondLevel));
            Assert.AreEqual(0, RequireRegion(world, RanchId).GetSoilCellCount(SecondLevel));
        }

        [Test]
        public void Farm_ExpansionSoil_IsRightBlockThenBottomRow()
        {
            RegionDefinition farm = RequireRegion(LoadWorld(), FarmId);

            var expected = new List<Vector2Int>(CellsOf(s_farmBase));
            expected.AddRange(CellsOf(s_farmFirst));
            CollectionAssert.AreEqual(expected, OpenCells(farm, FirstLevel), "1 단계까지 열린 칸과 그 순서");

            expected.AddRange(CellsOf(s_farmSecond));
            List<Vector2Int> all = OpenCells(farm, SecondLevel);
            CollectionAssert.AreEqual(expected, all, "2 단계까지 열린 칸과 그 순서");
            CollectionAssert.AllItemsAreUnique(all, "한 칸이 두 번 들어 있다");

            // 다 넓히면 10 × 4 한 덩어리다 (x 5–14, y 9–12).
            CollectionAssert.AreEquivalent(CellsOf(new RectInt(5, 9, 10, 4)), all);
        }

        [Test]
        public void Farm_SoilLevel_AnswersTheOpeningLevelOfEachCell()
        {
            WorldDefinition world = LoadWorld();
            RegionDefinition farm = RequireRegion(world, FarmId);

            AssertLevel(farm, s_farmBase, BaseLevel);
            AssertLevel(farm, s_farmFirst, FirstLevel);
            AssertLevel(farm, s_farmSecond, SecondLevel);

            // 덩어리 바로 밖은 어느 단계에도 흙이 아니다.
            var outside = new[] { new Vector2Int(4, 9), new Vector2Int(15, 12), new Vector2Int(5, 8), new Vector2Int(11, 13) };
            foreach (Vector2Int cell in outside)
            {
                Assert.AreEqual(RegionDefinition.NotSoil, farm.GetSoilLevel(cell), "밭 밖의 칸: " + cell);
                Assert.IsFalse(farm.IsSoil(cell, SecondLevel), "밭 밖의 칸: " + cell);
            }

            // 월드의 답은 지역의 답과 같고, 같은 좌표라도 다른 지역이면 다르다.
            var firstStageCell = new Vector2Int(11, 10);
            Assert.AreEqual(FirstLevel, world.GetSoilLevel(FarmId, firstStageCell));
            Assert.AreEqual(RegionDefinition.NotSoil, world.GetSoilLevel(VillageId, firstStageCell));
            Assert.AreEqual(RegionDefinition.NotSoil, world.GetSoilLevel("Moon", firstStageCell), "월드에 없는 지역");
            Assert.IsFalse(world.IsSoil(FarmId, firstStageCell, BaseLevel), "잠긴 칸이 0 단계에서 흙이다");
            Assert.IsTrue(world.IsSoil(FarmId, firstStageCell, FirstLevel));
            Assert.IsFalse(world.IsSoil(FarmId, new Vector2Int(5, 9), FirstLevel), "2 단계의 칸이 1 단계에서 흙이다");
            Assert.IsTrue(world.IsSoil(FarmId, new Vector2Int(5, 9), SecondLevel));
        }

        [Test]
        public void Farm_ExpansionCells_AreBareSoilOnTheMapAndInThePrefab()
        {
            RegionDefinition farm = RequireRegion(LoadWorld(), FarmId);
            PlaceholderRegions.RegionSpec spec = FindSpec(PlaceholderRegions.CreateSpecs(), FarmId);
            var expansion = new List<Vector2Int>(CellsOf(s_farmFirst));
            expansion.AddRange(CellsOf(s_farmSecond));

            Region region = Object.Instantiate(farm.Prefab);
            try
            {
                Tilemap ground = RequireTilemap(region, GroundPath);
                Tilemap obstacles = RequireTilemap(region, ObstaclesPath);
                Tilemap painted = RequireTilemap(region, PaintedGroundPath);
                Tilemap decor = RequireTilemap(region, DecorPath);
                foreach (Vector2Int cell in expansion)
                {
                    // 넓히면 열리는 칸은 처음부터 흙이다: 지도의 글자, 숨긴 바닥 층, 보이는 그림 층이 모두 흙이라 덮개를 걷으면 그 자리에서 밭이 드러난다.
                    Assert.AreEqual(SoilSymbol, SymbolAt(spec, cell), "지도의 글자: " + cell);
                    var position = new Vector3Int(cell.x, cell.y, 0);
                    TileBase tile = ground.GetTile(position);
                    Assert.IsTrue(tile != null && tile.name == SoilTileName, "바닥이 흙이 아니다: " + cell);
                    TileBase picture = painted.GetTile(position);
                    Assert.IsTrue(picture != null && picture.name == SoilTileName, "그림 바닥이 흙이 아니다: " + cell);

                    // 덮개는 프리팹의 것이 아니다 (플레이 중에 단계와 계절을 보고 놓는다). 잠긴 동안에도 걷는 칸이고 소품·시설·포털·물이 없다.
                    Assert.IsTrue(decor.GetTile(position) == null, "프리팹의 꾸미기 층에 타일이 있다: " + cell);
                    Assert.IsTrue(obstacles.GetTile(position) == null, "장애물이 있다: " + cell);
                    Assert.IsTrue(region.WalkGrid.IsWalkable(cell), "걸을 수 없다: " + cell);
                    Assert.IsFalse(region.TryGetInteractableAt(cell, out _), "상호작용 대상이 있다: " + cell);
                    Assert.IsFalse(farm.IsWater(cell), "물이다: " + cell);
                }
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }

            // 1 단계의 자리에 있던 들꽃 하나는 밭 밖으로 옮겼다.
            Assert.AreEqual(FlowerSymbol, SymbolAt(spec, s_movedFlower), "옮긴 들꽃");
            Assert.AreEqual(RegionDefinition.NotSoil, farm.GetSoilLevel(s_movedFlower), "옮긴 들꽃이 밭 안이다");
        }

        [Test]
        public void Regions_SoilSymbolsOnTheMap_AreExactlyTheSoilOfEveryLevel()
        {
            WorldDefinition world = LoadWorld();
            foreach (PlaceholderRegions.RegionSpec spec in PlaceholderRegions.CreateSpecs())
            {
                RegionDefinition definition = RequireRegion(world, spec.Id);

                // 지도에 흙 글자를 더하고 넓어지는 흙의 목록에 넣지 않으면 그 칸은 값 없이 처음부터 열린 밭이 된다.
                // 처음의 흙의 수는 Regions_BaseSoilCells 가 묶어 두고, 여기서는 지도의 흙 글자가 전부 어느 단계의 흙인지 본다.
                var symbols = new List<Vector2Int>();
                for (int y = 0; y < spec.Rows.Length; y++)
                {
                    for (int x = 0; x < spec.Rows[0].Length; x++)
                    {
                        var cell = new Vector2Int(x, y);
                        if (SymbolAt(spec, cell) == SoilSymbol)
                        {
                            symbols.Add(cell);
                        }
                    }
                }

                CollectionAssert.AreEquivalent(
                    OpenCells(definition, definition.MaxSoilLevel), symbols, spec.Id + " 의 지도의 흙 글자와 모든 단계의 흙");
            }
        }

        [Test]
        public void ExpansionSettings_FarmSign_StandsOnEmptyGrassBesideBothLockedStages()
        {
            var settings = AssetDatabase.LoadAssetAtPath<ExpansionSettings>(SettingsAssetPath);
            Assert.IsTrue(settings != null, "에셋이 없다: " + SettingsAssetPath);
            Assert.AreEqual(FarmId, settings.FarmSignRegionId);
            Assert.AreEqual(s_farmSign, settings.FarmSignCell);

            RegionDefinition farm = RequireRegion(LoadWorld(), FarmId);
            PlaceholderRegions.RegionSpec spec = FindSpec(PlaceholderRegions.CreateSpecs(), FarmId);
            Vector2Int sign = settings.FarmSignCell;
            Assert.AreEqual(GrassSymbol, SymbolAt(spec, sign), "표지판의 칸의 글자");
            Assert.AreEqual(PathSymbol, SymbolAt(spec, s_belowFarmSign), "표지판 아래는 큰길이다 (거기 서서 위를 보고 쓴다)");
            Assert.AreEqual(RegionDefinition.NotSoil, farm.GetSoilLevel(sign), "표지판이 밭 안이다");

            // 두 단계의 잠긴 땅이 모두 표지판의 곁(여덟 방향)이다: 무엇을 넓히는 표지판인지 자리로 읽힌다.
            Assert.IsTrue(IsBeside(sign, CellsOf(s_farmFirst)), "표지판이 1 단계의 칸의 곁이 아니다");
            Assert.IsTrue(IsBeside(sign, CellsOf(s_farmSecond)), "표지판이 2 단계의 칸의 곁이 아니다");

            Region region = Object.Instantiate(farm.Prefab);
            try
            {
                // 프리팹에서는 걷는 빈 풀이다. 표지판은 Game 씬의 것이고, 서 있는 동안만 그 칸을 막는다.
                var position = new Vector3Int(sign.x, sign.y, 0);
                TileBase tile = RequireTilemap(region, GroundPath).GetTile(position);
                Assert.IsTrue(tile != null && tile.name == GrassTileName, "표지판의 칸의 바닥이 풀이 아니다");
                Assert.IsTrue(RequireTilemap(region, ObstaclesPath).GetTile(position) == null, "표지판의 칸에 장애물이 있다");
                Assert.IsTrue(region.WalkGrid.IsWalkable(sign), "표지판의 칸을 걸을 수 없다 (다 넓힌 뒤에는 걷는 풀이다)");
                Assert.IsFalse(region.TryGetInteractableAt(sign, out _), "표지판의 칸에 프리팹의 상호작용 대상이 있다");
                Assert.IsTrue(region.WalkGrid.IsWalkable(s_belowFarmSign), "표지판 아래에 설 수 없다");
                Assert.IsFalse(region.TryGetPortalAt(s_belowFarmSign, out _), "표지판 아래가 포털이다");
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        [Test]
        public void WeedCoverTiles_EverySeasonAndVariant_AreFullCellTiles()
        {
            string[] suffixes = { string.Empty, "_B", "_C", "_D", "_E" };
            Assert.AreEqual(WeedVariantCount, suffixes.Length);
            var seen = new List<Sprite>();
            foreach (Season season in Enum.GetValues(typeof(Season)))
            {
                foreach (string suffix in suffixes)
                {
                    string name = season + suffix;
                    var tile = AssetDatabase.LoadAssetAtPath<Tile>(VillageArtFolder + WeedTilePrefix + name + AssetExtension);
                    Assert.IsTrue(tile != null, "덮개 타일이 없다: " + WeedTilePrefix + name);
                    Sprite sprite = tile.sprite;
                    Assert.IsTrue(sprite != null, "덮개 타일에 그림이 없다: " + name);
                    Assert.AreEqual(WeedSpritePrefix + name, sprite.name);

                    // 한 칸을 빈틈없이 덮는다: 100 × 100 픽셀, 칸 가운데가 피벗이다. 아래의 흙 그림이 비치지 않는다.
                    Assert.AreEqual(TilePixels, Mathf.RoundToInt(sprite.rect.width), name + " 의 폭");
                    Assert.AreEqual(TilePixels, Mathf.RoundToInt(sprite.rect.height), name + " 의 높이");
                    Assert.AreEqual(PixelsPerUnit, Mathf.RoundToInt(sprite.pixelsPerUnit), name + " 의 PPU");
                    Assert.AreEqual(Tile.ColliderType.None, tile.colliderType, name + " 에 충돌체가 있다");
                    CollectionAssert.DoesNotContain(seen, sprite, "같은 그림이 두 번 쓰였다: " + name);
                    seen.Add(sprite);
                }
            }

            Assert.AreEqual(SeasonCount * WeedVariantCount, seen.Count);
        }

        [Test]
        public void WeedTufts_EverySeasonAndVariant_AreTheCoverWithoutItsGround()
        {
            // 걷힐 때 떠오르는 그림 (R1): 덮개와 같은 크기의 타일 그림인데 바탕이 투명하다. 바탕까지 든 네모를 띄우면 초록 카드로 보였다.
            string[] suffixes = { string.Empty, "_B", "_C", "_D", "_E" };
            foreach (Season season in Enum.GetValues(typeof(Season)))
            {
                foreach (string suffix in suffixes)
                {
                    string name = season + suffix;
                    var tile = AssetDatabase.LoadAssetAtPath<Tile>(VillageArtFolder + WeedTuftTilePrefix + name + AssetExtension);
                    Assert.IsTrue(tile != null && tile.sprite != null, "풀만 그림의 타일이 없다: " + name);
                    Assert.AreEqual(WeedTuftSpritePrefix + name, tile.sprite.name);
                    Assert.AreEqual(TilePixels, Mathf.RoundToInt(tile.sprite.rect.width), name + " 의 폭");
                    Assert.AreEqual(TilePixels, Mathf.RoundToInt(tile.sprite.rect.height), name + " 의 높이");
                    Assert.AreEqual(PixelsPerUnit, Mathf.RoundToInt(tile.sprite.pixelsPerUnit), name + " 의 PPU");

                    Color32[] tufts = ReadPng(VillageArtFolder + WeedTuftSpritePrefix + name + PngExtension);
                    Color32[] cover = ReadPng(VillageArtFolder + WeedSpritePrefix + name + PngExtension);
                    Assert.AreEqual(cover.Length, tufts.Length, name + " 의 크기가 덮개와 다르다");
                    int clear = 0;
                    int opaque = 0;
                    for (int i = 0; i < tufts.Length; i++)
                    {
                        Assert.AreEqual(byte.MaxValue, cover[i].a, name + " 의 덮개에 빈 곳이 있다");
                        clear += tufts[i].a == 0 ? 1 : 0;
                        opaque += tufts[i].a == byte.MaxValue ? 1 : 0;
                    }

                    Assert.Greater(clear, tufts.Length * MinClearRatio, name + " 의 바탕이 투명하지 않다");
                    Assert.Greater(opaque, tufts.Length * MinOpaqueRatio, name + " 에 풀이 없다");

                    // 네 모서리는 바탕이다. 하나라도 차 있으면 네모가 보인다.
                    Assert.AreEqual(0, tufts[0].a + tufts[TilePixels - 1].a + tufts[tufts.Length - TilePixels].a + tufts[tufts.Length - 1].a,
                        name + " 의 모서리가 투명하지 않다");
                }
            }
        }

        [Test]
        public void ExpansionBadge_Sprites_AreTheSameShapeInGreenAndGrey()
        {
            // 표지판의 구석에 얹는 딱지 (R1): 살 수 있을 때의 초록과 모자랄 때의 회색. 모양이 같아야 바뀔 때 자리가 튀지 않는다.
            var on = AssetDatabase.LoadAssetAtPath<Sprite>(BadgeOnSpritePath);
            var off = AssetDatabase.LoadAssetAtPath<Sprite>(BadgeOffSpritePath);
            Assert.IsTrue(on != null && off != null, "딱지의 그림이 없다");
            Assert.AreEqual(on.rect.size, off.rect.size);
            foreach (Sprite sprite in new[] { on, off })
            {
                Assert.AreEqual(PixelsPerUnit, Mathf.RoundToInt(sprite.pixelsPerUnit));
                Assert.AreEqual(sprite.rect.width * 0.5f, sprite.pivot.x, PivotTolerance, "피벗의 x");
                Assert.AreEqual(FeetMarginPixels, sprite.pivot.y, PivotTolerance, "피벗의 y");
            }

            Color32[] green = ReadPng(BadgeOnSpritePath);
            Color32[] grey = ReadPng(BadgeOffSpritePath);
            Assert.AreEqual(green.Length, grey.Length);
            int greenChroma = 0;
            int greyChroma = 0;
            for (int i = 0; i < green.Length; i++)
            {
                Assert.AreEqual(green[i].a, grey[i].a, "딱지 둘의 모양이 다르다: 픽셀 " + i);
                if (green[i].a == byte.MaxValue)
                {
                    greenChroma = Mathf.Max(greenChroma, Chroma(green[i]));
                    greyChroma = Mathf.Max(greyChroma, Chroma(grey[i]));
                }
            }

            Assert.Greater(greenChroma, GreyChromaLimit, "살 수 있을 때의 딱지가 초록이 아니다");
            Assert.Less(greyChroma, GreyChromaLimit, "모자랄 때의 딱지가 회색이 아니다");
        }

        [Test]
        public void ExpansionSign_Sprite_StandsOnItsFeet([Values(FarmSignSpritePath, RanchSignSpritePath)] string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            Assert.IsTrue(sprite != null, "표지판의 그림이 없다: " + path);

            // 키 큰 소품의 규칙: 피벗이 발(가로 가운데, 아래에서 4 픽셀)이라 칸 가운데에 놓으면 발이 칸에 서고, 고양이와 y 로 앞뒤가 갈린다.
            Assert.AreEqual(PixelsPerUnit, Mathf.RoundToInt(sprite.pixelsPerUnit));
            Assert.AreEqual(sprite.rect.width * 0.5f, sprite.pivot.x, PivotTolerance, "피벗의 x");
            Assert.AreEqual(FeetMarginPixels, sprite.pivot.y, PivotTolerance, "피벗의 y");
        }

        [Test]
        public void ExpansionSettings_FarmPrices_MatchDecisionAndMapLevels()
        {
            var settings = AssetDatabase.LoadAssetAtPath<ExpansionSettings>(SettingsAssetPath);
            Assert.IsTrue(settings != null, "에셋이 없다: " + SettingsAssetPath);

            // 값의 수가 밭의 끝 단계다. 지도의 단계의 수와 같아야 값을 치른 만큼 칸이 열린다.
            Assert.AreEqual(LoadWorld().MaxSoilLevel, settings.FarmLevelCount);
            Assert.AreEqual(FirstLevelPrice, settings.GetFarmPrice(FirstLevel));
            Assert.AreEqual(SecondLevelPrice, settings.GetFarmPrice(SecondLevel));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetFarmPrice(BaseLevel), "처음의 단계에는 값이 없다");
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetFarmPrice(SecondLevel + 1));
        }

        [Test]
        public void Builder_CurrentTables_PassValidation()
        {
            PlaceholderRegions.RegionSpec[] specs = PlaceholderRegions.CreateSpecs();

            Assert.DoesNotThrow(() => PlaceholderRegions.Validate(specs));
            Assert.DoesNotThrow(() => PlaceholderExpansion.Validate(specs));
            Assert.AreEqual(SecondLevel, PlaceholderRegions.FindMaxSoilLevel(specs));
            CollectionAssert.AreEqual(
                new[] { FirstLevelPrice, SecondLevelPrice }, PlaceholderExpansion.CreateFarmPrices(), "밭을 넓히는 값의 표");
        }

        [TestCase("OnBaseSoil")]
        [TestCase("OnRoad")]
        [TestCase("OnFlower")]
        [TestCase("OnTree")]
        [TestCase("OutsideMap")]
        [TestCase("Overlapping")]
        [TestCase("EmptyRect")]
        [TestCase("Indoor")]
        public void Builder_BadExpansionSoil_IsRejected(string kind)
        {
            PlaceholderRegions.RegionSpec[] specs = PlaceholderRegions.CreateSpecs();
            PlaceholderRegions.RegionSpec farm = FindSpec(specs, FarmId);
            switch (kind)
            {
                case "OnBaseSoil":
                    farm.ExpansionSoil = new[] { new RectInt(10, 10, 2, 1), s_farmSecond };
                    break;
                case "OnRoad":
                    farm.ExpansionSoil = new[] { s_farmFirst, new RectInt(5, 8, 10, 1) };
                    break;
                case "OnFlower":
                    farm.ExpansionSoil = new[] { s_farmFirst, new RectInt(16, 10, 1, 1) };
                    break;
                case "OnTree":
                    farm.ExpansionSoil = new[] { new RectInt(11, 10, 4, 4), s_farmSecond };
                    break;
                case "OutsideMap":
                    farm.ExpansionSoil = new[] { s_farmFirst, new RectInt(30, 9, 2, 1) };
                    break;
                case "Overlapping":
                    farm.ExpansionSoil = new[] { s_farmFirst, new RectInt(11, 9, 4, 2) };
                    break;
                case "EmptyRect":
                    farm.ExpansionSoil = new[] { s_farmFirst, new RectInt(5, 9, 0, 1) };
                    break;
                case "Indoor":
                    FindSpec(specs, HomeId).ExpansionSoil = new[] { new RectInt(3, 3, 1, 1) };
                    break;
                default:
                    throw new ArgumentException("모르는 종류: " + kind, nameof(kind));
            }

            Assert.Throws<InvalidOperationException>(() => PlaceholderRegions.Validate(specs));
        }

        [Test]
        public void Builder_PriceCountDifferentFromMapLevels_IsRejected()
        {
            PlaceholderRegions.RegionSpec[] specs = PlaceholderRegions.CreateSpecs();

            // 지도에서 2 단계를 빼면 (그 칸은 풀로 돌아간다) 값은 둘인데 열리는 단계는 하나다.
            PlaceholderRegions.RegionSpec farm = FindSpec(specs, FarmId);
            farm.ExpansionSoil = new[] { s_farmFirst };
            Repaint(farm, s_farmSecond, GrassSymbol);

            Assert.DoesNotThrow(() => PlaceholderRegions.Validate(specs), "준비: 지도만으로는 맞는 표다");
            Assert.Throws<InvalidOperationException>(() => PlaceholderExpansion.Validate(specs));
        }

        [Test]
        public void Builder_SoilSymbolOutsideEveryStage_BecomesBaseSoilAndBreaksMovedSoil()
        {
            PlaceholderRegions.RegionSpec[] specs = PlaceholderRegions.CreateSpecs();

            // 목록에서만 2 단계를 빼고 지도의 흙 글자를 두면 그 줄은 처음부터 열린 흙이 된다.
            // 그 줄의 왼쪽 네 칸은 예전 지도의 흙이라, 예전 저장의 칸을 옮겨 읽을 수 없게 된다 (그래서 빌더가 막는다).
            FindSpec(specs, FarmId).ExpansionSoil = new[] { s_farmFirst };

            Assert.Throws<InvalidOperationException>(() => PlaceholderRegions.Validate(specs));
        }

        [TestCase("OnSoil")]
        [TestCase("OnRoad")]
        [TestCase("OnFlower")]
        [TestCase("FarFromLockedSoil")]
        [TestCase("Boxed")]
        [TestCase("StandCutOff")]
        [TestCase("OutsideMap")]
        public void Builder_BadFarmSign_IsRejected(string kind)
        {
            PlaceholderRegions.RegionSpec[] specs = PlaceholderRegions.CreateSpecs();
            PlaceholderRegions.RegionSpec farm = FindSpec(specs, FarmId);
            Assert.DoesNotThrow(() => PlaceholderExpansion.ValidateFarmSign(specs, s_farmSign), "준비: 고치기 전의 표는 맞다");
            Vector2Int cell = s_farmSign;
            switch (kind)
            {
                case "OnSoil":
                    cell = new Vector2Int(14, 9);
                    break;
                case "OnRoad":
                    cell = s_belowFarmSign;
                    break;
                case "OnFlower":
                    Repaint(farm, new RectInt(s_farmSign.x, s_farmSign.y, 1, 1), FlowerSymbol);
                    break;
                case "FarFromLockedSoil":
                    cell = new Vector2Int(16, 9);
                    break;
                case "Boxed":
                    // 네 옆이 흙이거나 들꽃이면 서서 쓸 자리가 없다 (왼쪽은 이미 흙이다).
                    Repaint(farm, new RectInt(s_farmSign.x, s_farmSign.y + 1, 1, 1), FlowerSymbol);
                    Repaint(farm, new RectInt(s_farmSign.x + 1, s_farmSign.y, 1, 1), FlowerSymbol);
                    Repaint(farm, new RectInt(s_farmSign.x, s_farmSign.y - 1, 1, 1), FlowerSymbol);
                    break;
                case "StandCutOff":
                    // 서는 칸 (아래의 큰길) 은 있지만 그 둘레가 나무라 기본 스폰에서 닿지 못한다 (위와 오른쪽은 나무라 서는 칸이 아니다).
                    Repaint(farm, new RectInt(s_farmSign.x, s_farmSign.y + 1, 1, 1), TreeSymbol);
                    Repaint(farm, new RectInt(s_farmSign.x + 1, s_farmSign.y, 1, 1), TreeSymbol);
                    Repaint(farm, new RectInt(s_belowFarmSign.x - 1, s_belowFarmSign.y, 1, 1), TreeSymbol);
                    Repaint(farm, new RectInt(s_belowFarmSign.x + 1, s_belowFarmSign.y, 1, 1), TreeSymbol);
                    Repaint(farm, new RectInt(s_belowFarmSign.x, s_belowFarmSign.y - 1, 1, 1), TreeSymbol);
                    Assert.AreEqual(PathSymbol, SymbolAt(farm, s_belowFarmSign), "준비: 표지판 아래는 그대로 큰길이다 (서는 칸은 있다)");
                    break;
                case "OutsideMap":
                    cell = new Vector2Int(-1, 9);
                    break;
                default:
                    throw new ArgumentException("모르는 종류: " + kind, nameof(kind));
            }

            Assert.Throws<InvalidOperationException>(() => PlaceholderExpansion.ValidateFarmSign(specs, cell));
        }

        private static WorldDefinition LoadWorld()
        {
            var world = AssetDatabase.LoadAssetAtPath<WorldDefinition>(WorldAssetPath);
            Assert.IsTrue(world != null, "에셋이 없다: " + WorldAssetPath);
            return world;
        }

        private static RegionDefinition RequireRegion(WorldDefinition world, string regionId)
        {
            Assert.IsTrue(world.TryGetRegion(regionId, out RegionDefinition definition), "월드에 없는 지역이다: " + regionId);
            Assert.IsTrue(definition.Prefab != null, "지역의 프리팹이 비어 있다: " + regionId);
            return definition;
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

            Assert.Fail("지도가 없다: " + regionId);
            return null;
        }

        // 밭이 그 단계일 때 열려 있는 칸. 지역 정의의 순서 그대로다.
        private static List<Vector2Int> OpenCells(RegionDefinition definition, int level)
        {
            var cells = new List<Vector2Int>();
            int count = definition.GetSoilCellCount(level);
            for (int i = 0; i < count; i++)
            {
                cells.Add(definition.GetSoilCell(i));
            }

            return cells;
        }

        // 사각형의 칸. y 오름차순, 같은 y 안에서는 x 오름차순이다 (빌더가 지도를 훑는 순서).
        private static List<Vector2Int> CellsOf(RectInt rect)
        {
            var cells = new List<Vector2Int>();
            for (int y = rect.yMin; y < rect.yMax; y++)
            {
                for (int x = rect.xMin; x < rect.xMax; x++)
                {
                    cells.Add(new Vector2Int(x, y));
                }
            }

            return cells;
        }

        private static void AssertLevel(RegionDefinition definition, RectInt rect, int level)
        {
            foreach (Vector2Int cell in CellsOf(rect))
            {
                Assert.AreEqual(level, definition.GetSoilLevel(cell), "칸이 열리는 단계: " + cell);
                Assert.IsFalse(definition.IsSoil(cell, level - 1), "그 앞 단계에서는 잠겨 있어야 한다: " + cell);
                Assert.IsTrue(definition.IsSoil(cell, level), "그 단계에서 흙이어야 한다: " + cell);
                Assert.IsTrue(definition.IsSoil(cell, SecondLevel), "끝 단계에서 흙이어야 한다: " + cell);
            }
        }

        // 지도의 글자. 맨 윗줄이 북쪽이고 칸 좌표는 왼쪽 아래가 (0, 0) 이다.
        private static char SymbolAt(PlaceholderRegions.RegionSpec spec, Vector2Int cell)
        {
            return spec.Rows[spec.Rows.Length - 1 - cell.y][cell.x];
        }

        // 그 표의 지도에서 사각형의 칸의 글자를 바꾼다 (에셋은 건드리지 않는다. CreateSpecs 가 부를 때마다 새 표다).
        private static void Repaint(PlaceholderRegions.RegionSpec spec, RectInt rect, char symbol)
        {
            foreach (Vector2Int cell in CellsOf(rect))
            {
                int row = spec.Rows.Length - 1 - cell.y;
                char[] symbols = spec.Rows[row].ToCharArray();
                symbols[cell.x] = symbol;
                spec.Rows[row] = new string(symbols);
            }
        }

        // 그 칸이 칸들 가운데 하나의 곁(여덟 방향, 같은 칸은 아니다)인가.
        private static bool IsBeside(Vector2Int cell, List<Vector2Int> cells)
        {
            foreach (Vector2Int other in cells)
            {
                if (Mathf.Max(Mathf.Abs(cell.x - other.x), Mathf.Abs(cell.y - other.y)) == 1)
                {
                    return true;
                }
            }

            return false;
        }

        private static Tilemap RequireTilemap(Region region, string path)
        {
            Transform child = region.transform.Find(path);
            Assert.IsTrue(child != null, region.Id + " 의 프리팹에 오브젝트가 없다: " + path);
            Tilemap tilemap = child.GetComponent<Tilemap>();
            Assert.IsTrue(tilemap != null, region.Id + " 의 " + path + " 에 Tilemap 이 없다");
            return tilemap;
        }

        // 그림 파일의 픽셀 (들여온 텍스처는 시트에 실려 읽을 수 없으므로 파일을 직접 읽는다).
        private static Color32[] ReadPng(string assetPath)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(assetPath)), "그림을 읽지 못했다: " + assetPath);
                return texture.GetPixels32();
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        private static int Chroma(Color32 color)
        {
            return Mathf.Max(color.r, Mathf.Max(color.g, color.b)) - Mathf.Min(color.r, Mathf.Min(color.g, color.b));
        }
    }
}
