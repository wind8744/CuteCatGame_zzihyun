using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 넓히기의 임시 에셋: 수치 SO 하나. 표의 상수가 에셋 값의 원본이다. 반복 실행해도 같은 결과다.
    /// 밭의 줄 (M11 S2): 어느 칸이 어느 단계에 열리는지는 지도(PlaceholderRegions 의 ExpansionSoil)가 갖고, 여기는 단계마다의 값과
    /// 사는 곳인 표지판의 자리를 갖는다 (S3). 표지판과 잠긴 칸의 잡초 덮개의 그림은 Art/Pipeline 의 make_village.py 가 그린다 (S8).
    /// 축사의 줄 (S4): 어느 동물이 어느 단계에 오는지는 PlaceholderRanch 의 자리의 표가 갖고, 여기는 값과 표지판의 칸을 갖는다 (판은 같고 판 위의 그림이 다르다).
    /// 넓어지는 순간 (S8): 느낌의 수치, 먼지·반짝임 그림 둘 (코드로 그린다), Game 씬의 ExpansionCues 와 그 렌더러 풀.
    /// </summary>
    internal static class PlaceholderExpansion
    {
        internal const string SettingsAssetPath = PlaceholderWorldBuilder.DataFolder + "/SO_ExpansionSettings_Main.asset";

        /// <summary>밭의 표지판이 서는 지역.</summary>
        internal const string FarmSignRegionId = PlaceholderRegions.FarmId;

        /// <summary>밭의 표지판의 그림: 판에 새싹 (Art/Pipeline 의 make_village.py 가 그린다).</summary>
        internal const string FarmSignSpritePath = PaintedRegions.VillageFolder + "/SPR_ExpansionSign_Farm.png";

        /// <summary>축사의 표지판의 그림: 판에 병아리.</summary>
        internal const string RanchSignSpritePath = PaintedRegions.VillageFolder + "/SPR_ExpansionSign_Ranch.png";

        /// <summary>넓어지는 순간의 먼지와 반짝임 그림 (여기서 코드로 그린다).</summary>
        internal const string DustSpritePath = PlaceholderStickPaw.SpritesFolder + "/SPR_ExpansionBit_Dust.png";
        internal const string SparkSpritePath = PlaceholderStickPaw.SpritesFolder + "/SPR_ExpansionBit_Spark.png";

        /// <summary>Game 씬의 연출 오브젝트의 이름. 테스트가 이 이름으로 찾는다.</summary>
        internal const string CuesObjectName = "ExpansionCues";

        /// <summary>표지판 오브젝트의 이름. 테스트가 이 이름으로 찾는다.</summary>
        internal const string FarmSignName = "FarmExpansionSign";
        internal const string RanchSignName = "RanchExpansionSign";
        internal const string SignSpriteName = "Sprite";

        // 잡초 덮개의 그림 이름 (SPR_Tile_Weeds_<계절> 과 그 뒤에 붙는 변형의 글자).
        private const string WeedSpritePrefix = "SPR_Tile_Weeds_";

        // 넓어지는 순간의 느낌 (S8). 덮개 하나가 떠오르며 사라지는 시간, 표지판에서 한 칸 멀어질 때마다 늦어지는 시간과 그 상한, 떠오르는 높이.
        // 가장 먼 칸까지 0.4 + 0.32 초 안에 끝난다 (알림 한 줄이 떠 있는 동안이다).
        private const float RevealSeconds = 0.32f;
        private const float RevealStagger = 0.045f;
        private const float RevealSpread = 0.4f;
        private const float RevealRise = 0.16f;

        // 새 동물이 통 튀며 나타나는 시간과 뛰는 높이, 여럿이 올 때의 사이.
        private const float ArriveSeconds = 0.42f;
        private const float ArriveHop = 0.35f;
        private const float ArriveStagger = 0.14f;

        // 먼지와 반짝임 그림의 한 변 (px, 100 px = 1 칸) 과 겉선.
        private const int DustCanvasSize = 64;
        private const int SparkCanvasSize = 40;
        private const int SparkSupersample = 4;
        private const float SparkOutlineWidth = 2.5f;

        // 반짝임: 네 끝이 뾰족한 별 (|x|^p + |y|^p <= r^p, p 가 1 보다 작으면 변이 안으로 휜다).
        private const float SparkRadius = 18f;
        private const float SparkPower = 0.62f;

        // 걷히는 덮개는 꾸미기 층(4) 바로 위, 서 있는 것(9) 아래다. 먼지와 반짝임은 서 있는 것 위 (밭일 조각과 같다).
        private const int LiftedCoverSortingOrder = 5;
        private const int BitSortingOrder = PaintedArtRules.CharacterSortingOrder + 1;

        // 먼지 한 뭉치: 겹친 동그라미 넷 (중심과 반지름, px).
        private static readonly Vector3[] s_dustBlobs =
        {
            new Vector3(22f, 28f, 13f), new Vector3(40f, 30f, 14f), new Vector3(31f, 40f, 12f), new Vector3(30f, 22f, 10f),
        };

        private static readonly Color32 s_dust = new Color32(246, 238, 216, 255);
        private static readonly Color32 s_spark = new Color32(255, 242, 170, 255);
        private static readonly Color32 s_bitOutline = new Color32(110, 74, 50, 255);

        // 표지판의 칸: 1 단계의 덩어리(x 11–14, y 10–12)와 2 단계의 줄(x 5–14, y 9)이 만나는 모서리의 바로 옆, 큰길 (15, 8) 의 바로 위다.
        // 길에서 위를 보고 쓴다. 두 단계의 잠긴 땅이 모두 표지판 곁에 있다.
        private const int FarmSignCellX = 15;
        private const int FarmSignCellY = 9;

        // 축사의 표지판의 칸: 축사 건물(x 12–15, y 11–12)의 아랫줄 바로 왼쪽이다. 길의 끝 (14, 7) 에서 건물로 올라오면 보이고,
        // 닭의 마당(x 5–8)과 소의 풀밭(x 17–20) 어느 쪽의 동물·산출물과도 세 칸 이상 떨어져 있어 한 칸에서 둘이 함께 잡히지 않는다.
        private const int RanchSignCellX = 11;
        private const int RanchSignCellY = 11;

        private const char GrassSymbol = 'g';
        private const char PathSymbol = 'p';
        private const char FlowerPatchSymbol = PlaceholderRegions.FlowerPatchSymbol;
        private const char BarnSymbol = 'H';

        // 축사의 표지판이 동물과 산출물의 칸에서 떨어져 있어야 하는 칸 수 (체비쇼프 거리). 셋이면 어느 칸도 표지판과 동물 둘의 곁이 아니다.
        private const int MinAnimalDistance = 3;

        // 표지판은 포털에서 이만큼(칸, 체비쇼프 거리)은 떨어져 선다. 다가가다 지역이 바뀌지 않는다.
        private const int MinPortalDistance = 2;

        // 밭을 1 단계, 2 단계로 넓히는 값 (사용자 결정 §9 174, 설계 §2.2).
        private const int FarmFirstPrice = 2000;
        private const int FarmSecondPrice = 6000;

        /// <summary>밭을 한 단계씩 넓히는 값. i 번째가 i + 1 단계로 가는 값이고, 길이가 밭의 끝 단계다.</summary>
        internal static int[] CreateFarmPrices()
        {
            return new[] { FarmFirstPrice, FarmSecondPrice };
        }

        // 축사를 1 단계, 2 단계로 넓히는 값 (설계 §2.2).
        private const int RanchFirstPrice = 3000;
        private const int RanchSecondPrice = 9000;

        /// <summary>축사를 한 단계씩 넓히는 값. i 번째가 i + 1 단계로 가는 값이고, 길이가 축사의 끝 단계다.</summary>
        internal static int[] CreateRanchPrices()
        {
            return new[] { RanchFirstPrice, RanchSecondPrice };
        }

        /// <summary>밭의 표지판이 서는 칸 (FarmSignRegionId 지역의 칸).</summary>
        internal static Vector2Int FarmSignCell => new Vector2Int(FarmSignCellX, FarmSignCellY);

        /// <summary>축사의 표지판이 서는 칸 (목장 지역의 칸).</summary>
        internal static Vector2Int RanchSignCell => new Vector2Int(RanchSignCellX, RanchSignCellY);

        /// <summary>
        /// 잠긴 칸의 잡초 덮개 타일. 계절(봄, 여름, 가을, 겨울)마다 변형 셋이 차례로 온다 (FarmExpansionScenery 의 _weedTiles 와 같은 순서).
        /// 그림 들이기(Build Painted Art)가 먼저 돌아 TILE_ 에셋이 있어야 한다.
        /// </summary>
        internal static List<Object> LoadWeedTiles()
        {
            string[] suffixes = { string.Empty, "_B", "_C", "_D", "_E" };
            var tiles = new List<Object>();
            foreach (Season season in Enum.GetValues(typeof(Season)))
            {
                for (int i = 0; i < suffixes.Length; i++)
                {
                    string sprite = PaintedRegions.VillageFolder + "/" + WeedSpritePrefix + season + suffixes[i] + ".png";
                    tiles.Add(LoadRequiredAsset<TileBase>(PaintedArtBuilder.TilePath(sprite)));
                }
            }

            return tiles;
        }

        /// <summary>표가 틀리면 에셋을 건드리기 전에 멈춘다 (InvalidOperationException).</summary>
        internal static void Validate(PlaceholderRegions.RegionSpec[] specs)
        {
            int[] prices = CreateFarmPrices();

            // 값의 수와 지도의 단계의 수가 다르면 값을 치르고도 열리는 칸이 없거나, 값 없이 열리는 칸이 생긴다.
            int mapLevels = PlaceholderRegions.FindMaxSoilLevel(specs);
            if (prices.Length != mapLevels)
            {
                throw Invalid("밭을 넓히는 값의 수가 지도의 단계의 수와 다르다: " + prices.Length + " != " + mapLevels);
            }

            ValidatePrices("밭", prices);
            ValidateFarmSign(specs, FarmSignCell);

            // 축사: 값의 수와 자리의 표의 단계의 수가 다르면 값을 치르고도 오는 동물이 없거나, 어느 값으로도 오지 않는 동물이 생긴다.
            int[] ranchPrices = CreateRanchPrices();
            int ranchLevels = PlaceholderRanch.FindMaxLevel();
            if (ranchPrices.Length != ranchLevels)
            {
                throw Invalid("축사를 넓히는 값의 수가 자리의 표의 단계의 수와 다르다: " + ranchPrices.Length + " != " + ranchLevels);
            }

            ValidatePrices("축사", ranchPrices);
            ValidateRanchSign(specs, RanchSignCell);
        }

        internal static void BuildDataAssets()
        {
            ExpansionSettings settings = LoadOrCreateAsset<ExpansionSettings>(SettingsAssetPath);
            SetIntArray(settings, "_farmPrices", CreateFarmPrices());
            SetString(settings, "_farmSignRegionId", FarmSignRegionId);
            SetVector2Int(settings, "_farmSignCell", FarmSignCell);
            SetIntArray(settings, "_ranchPrices", CreateRanchPrices());
            SetVector2Int(settings, "_ranchSignCell", RanchSignCell);
            SetFloat(settings, "_revealSeconds", RevealSeconds);
            SetFloat(settings, "_revealStagger", RevealStagger);
            SetFloat(settings, "_revealSpread", RevealSpread);
            SetFloat(settings, "_revealRise", RevealRise);
            SetFloat(settings, "_arriveSeconds", ArriveSeconds);
            SetFloat(settings, "_arriveHop", ArriveHop);
            SetFloat(settings, "_arriveStagger", ArriveStagger);
        }

        /// <summary>먼지와 반짝임 그림 둘을 쓰고 임포트한다. 같은 입력이면 같은 바이트다.</summary>
        internal static void BuildArt()
        {
            EnsureFolder(PlaceholderStickPaw.SpritesFolder);
            PlaceholderPlayerCues.Write(
                DustSpritePath, PlaceholderPlayerCues.Paint(DustCanvasSize, s_dustBlobs, s_dust, s_bitOutline, false), DustCanvasSize);
            PlaceholderPlayerCues.Write(SparkSpritePath, PaintSpark(), SparkCanvasSize);
        }

        /// <summary>
        /// Game 씬의 parent 아래에 ExpansionCues 와 렌더러 풀을 놓는다. 걷히는 덮개의 풀은 한 번에 열리는 가장 많은 칸 수만큼,
        /// 먼지·반짝임의 풀은 그 칸마다의 먼지와 몇 칸마다의 반짝임, 그리고 한 번에 오는 동물의 먼지와 반짝임까지 넉넉히 둔다.
        /// 나타나는 동물의 자리는 목장의 동물 수만큼이다 (animalCount).
        /// </summary>
        internal static ExpansionCues CreateCues(
            Transform parent, ExpansionSettings settings, PlaceholderRegions.RegionSpec[] specs, int animalCount)
        {
            int cells = FindMostCellsOpenedAtOnce(specs);
            var cuesObject = new GameObject(CuesObjectName);
            cuesObject.transform.SetParent(parent, false);
            var cues = cuesObject.AddComponent<ExpansionCues>();
            SetObject(cues, "_settings", settings);
            SetObjectArray(cues, "_covers", CreateRenderers(cuesObject.transform, "Cover", cells, LiftedCoverSortingOrder));
            SetObjectArray(cues, "_bits", CreateRenderers(cuesObject.transform, "Bit", cells * 2, BitSortingOrder));
            SetObject(cues, "_dust", LoadRequiredAsset<Sprite>(DustSpritePath));
            SetObject(cues, "_spark", LoadRequiredAsset<Sprite>(SparkSpritePath));
            SetInt(cues, "_arrivalSlots", animalCount);
            return cues;
        }

        // 꺼 둔 렌더러 count 개. 기본 재질이라 낮밤의 조명을 함께 받는다 (덮개 타일, 밭일 조각과 같다).
        private static List<Object> CreateRenderers(Transform parent, string prefix, int count, int sortingOrder)
        {
            var renderers = new List<Object>();
            for (int i = 0; i < count; i++)
            {
                var rendererObject = new GameObject(prefix + i);
                rendererObject.transform.SetParent(parent, false);
                var renderer = rendererObject.AddComponent<SpriteRenderer>();
                renderer.sortingOrder = sortingOrder;
                renderer.enabled = false;
                renderers.Add(renderer);
            }

            return renderers;
        }

        // 한 번의 넓히기에 열리는 칸이 가장 많은 단계의 칸 수 (모든 지역).
        private static int FindMostCellsOpenedAtOnce(PlaceholderRegions.RegionSpec[] specs)
        {
            int most = 0;
            for (int i = 0; i < specs.Length; i++)
            {
                RectInt[] stages = specs[i].ExpansionSoil;
                for (int stage = 0; stage < stages.Length; stage++)
                {
                    most = Mathf.Max(most, stages[stage].width * stages[stage].height);
                }
            }

            return most;
        }

        // 네 끝이 뾰족한 별 하나. 겉선 안에 속 (밭일 조각과 같은 갈색 겉선).
        private static Color32[] PaintSpark()
        {
            var pixels = new Color32[SparkCanvasSize * SparkCanvasSize];
            int samples = SparkSupersample * SparkSupersample;
            float center = SparkCanvasSize * 0.5f;
            float outer = Mathf.Pow(SparkRadius, SparkPower);
            float inner = Mathf.Pow(SparkRadius - SparkOutlineWidth * 2f, SparkPower);
            for (int y = 0; y < SparkCanvasSize; y++)
            {
                for (int x = 0; x < SparkCanvasSize; x++)
                {
                    int fillHits = 0;
                    int lineHits = 0;
                    for (int sy = 0; sy < SparkSupersample; sy++)
                    {
                        for (int sx = 0; sx < SparkSupersample; sx++)
                        {
                            float dx = Mathf.Abs(x + (sx + 0.5f) / SparkSupersample - center);
                            float dy = Mathf.Abs(y + (sy + 0.5f) / SparkSupersample - center);
                            float value = Mathf.Pow(dx, SparkPower) + Mathf.Pow(dy, SparkPower);
                            if (value <= inner)
                            {
                                fillHits++;
                            }
                            else if (value <= outer)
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

                    pixels[y * SparkCanvasSize + x] = new Color32(
                        (byte)((s_spark.r * fillHits + s_bitOutline.r * lineHits) / hits),
                        (byte)((s_spark.g * fillHits + s_bitOutline.g * lineHits) / hits),
                        (byte)((s_spark.b * fillHits + s_bitOutline.b * lineHits) / hits),
                        (byte)(hits * byte.MaxValue / samples));
                }
            }

            return pixels;
        }

        // 값은 0 보다 크고 뒤의 단계가 더 비싸다 (사다리).
        private static void ValidatePrices(string line, int[] prices)
        {
            for (int i = 0; i < prices.Length; i++)
            {
                if (prices[i] <= 0)
                {
                    throw Invalid(line + " " + (i + 1) + " 단계의 값이 0 이하다: " + prices[i]);
                }

                if (i > 0 && prices[i] <= prices[i - 1])
                {
                    throw Invalid(line + " " + (i + 1) + " 단계의 값이 앞 단계보다 크지 않다: " + prices[i] + " <= " + prices[i - 1]);
                }
            }
        }

        // 축사의 표지판도 서 있는 동안 그 칸을 막는다. 아무것도 없는 풀 한 칸이어야 하고 (길, 소품, 마커가 아니다), 축사 건물의 바로 옆(네 방향)이어야 하고,
        // 옆에 서서 쓸 칸이 있어야 하고, 다가가 쓰는 것이라 UI 에 가리지 않는 줄이어야 한다. 포털과 동물·산출물의 칸에서 떨어져 있어야 하고,
        // 그 칸이 막혀도 기본 스폰에서 모든 동물과 산출물의 칸, 그리고 표지판 옆의 서는 칸까지 길이 있어야 한다.
        internal static void ValidateRanchSign(PlaceholderRegions.RegionSpec[] specs, Vector2Int cell)
        {
            PlaceholderRegions.RegionSpec region = Array.Find(specs, spec => spec.Id == PlaceholderRegions.RanchId);
            if (region == null)
            {
                throw Invalid("축사의 표지판이 서는 지역이 없다: " + PlaceholderRegions.RanchId);
            }

            if (SymbolAt(region, cell) != GrassSymbol)
            {
                throw Invalid("축사의 표지판의 칸이 지도의 빈 풀이 아니다: " + cell);
            }

            int maxCellY = region.Rows.Length - 1 - PlaceholderRanch.TopCoveredRows;
            if (cell.y < PlaceholderRanch.MinRanchCellY || cell.y > maxCellY)
            {
                throw Invalid(
                    "축사의 표지판이 UI 에 가리는 줄에 있다 (y 는 " + PlaceholderRanch.MinRanchCellY + " 이상 " + maxCellY + " 이하): " + cell);
            }

            Vector2Int[] sides = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            bool isBesideBarn = false;
            var stands = new List<Vector2Int>();
            for (int i = 0; i < sides.Length; i++)
            {
                char symbol = SymbolAt(region, cell + sides[i]);
                isBesideBarn |= symbol == BarnSymbol;
                if (symbol == GrassSymbol || symbol == PathSymbol || symbol == FlowerPatchSymbol)
                {
                    stands.Add(cell + sides[i]);
                }
            }

            if (!isBesideBarn)
            {
                throw Invalid("축사의 표지판이 축사 건물의 바로 옆이 아니다: " + cell);
            }

            if (stands.Count == 0)
            {
                throw Invalid("축사의 표지판 옆에 서서 쓸 칸이 없다: " + cell);
            }

            List<Vector2Int> portals = PlaceholderRegions.FindMarkerCells(region, PlaceholderRegions.MarkerKind.Portal);
            for (int i = 0; i < portals.Count; i++)
            {
                if (Chebyshev(cell, portals[i]) < MinPortalDistance)
                {
                    throw Invalid("축사의 표지판이 포털 " + portals[i] + " 에 너무 가깝다: " + cell);
                }
            }

            PlaceholderRanch.SpotSpec[] spots = PlaceholderRanch.CreateSpots();
            for (int i = 0; i < spots.Length; i++)
            {
                if (Chebyshev(cell, spots[i].AnimalCell) < MinAnimalDistance
                    || Chebyshev(cell, spots[i].ProductCell) < MinAnimalDistance)
                {
                    throw Invalid("축사의 표지판이 동물의 자리 " + i + " 에 너무 가깝다: " + cell);
                }
            }

            PlaceholderPets.PetSpec[] pets = PlaceholderPets.CreateSpecs();
            for (int i = 0; i < pets.Length; i++)
            {
                if (pets[i].RegionId == region.Id && pets[i].WildCell == cell)
                {
                    throw Invalid("축사의 표지판의 칸이 야생 동물의 자리다: " + pets[i].Id + " " + cell);
                }
            }

            // 표지판이 선 뒤의 길. 서는 칸은 하나만 닿으면 된다.
            WalkGrid grid = PlaceholderRegions.CreateWalkGrid(region);
            grid.SetWalkable(cell, false);
            Vector2Int spawn = PlaceholderRanch.FindDefaultSpawnCell(region);
            var pathfinder = new GridPathfinder();
            var path = new List<Vector2Int>();
            for (int i = 0; i < spots.Length; i++)
            {
                if (!pathfinder.TryFindPath(grid, spawn, spots[i].AnimalCell, path)
                    || !pathfinder.TryFindPath(grid, spawn, spots[i].ProductCell, path))
                {
                    throw Invalid("축사의 표지판이 동물의 자리 " + i + " 로 가는 길을 막는다: " + cell);
                }
            }

            bool hasReachableStand = false;
            for (int i = 0; i < stands.Count && !hasReachableStand; i++)
            {
                hasReachableStand = pathfinder.TryFindPath(grid, spawn, stands[i], path);
            }

            if (!hasReachableStand)
            {
                throw Invalid("축사의 표지판 옆의 서는 칸까지 기본 스폰에서 길이 없다: " + cell);
            }
        }

        // 표지판은 서 있는 동안 그 칸을 막는다. 그래서 아무것도 없는 풀 한 칸이어야 하고 (흙, 길, 소품, 마커, 채집 자리, 야생 동물의 자리가 아니다),
        // 넓히면 열리는 칸의 바로 곁(여덟 방향)이어야 하고, 옆(네 방향)에 서서 쓸 풀이나 길이 있어야 한다.
        internal static void ValidateFarmSign(PlaceholderRegions.RegionSpec[] specs, Vector2Int cell)
        {
            PlaceholderRegions.RegionSpec region = Array.Find(specs, spec => spec.Id == FarmSignRegionId);
            if (region == null)
            {
                throw Invalid("밭의 표지판이 서는 지역이 없다: " + FarmSignRegionId);
            }

            if (SymbolAt(region, cell) != GrassSymbol)
            {
                throw Invalid("밭의 표지판의 칸이 지도의 빈 풀이 아니다: " + cell);
            }

            var expansion = new List<Vector2Int>();
            PlaceholderRegions.FindExpansionSoil(region, expansion, new List<int>());
            bool isBesideLockedSoil = false;
            for (int i = 0; i < expansion.Count && !isBesideLockedSoil; i++)
            {
                isBesideLockedSoil = Chebyshev(cell, expansion[i]) == 1;
            }

            if (!isBesideLockedSoil)
            {
                throw Invalid("밭의 표지판이 넓히면 열리는 칸의 곁이 아니다: " + cell);
            }

            Vector2Int[] sides = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            bool hasStand = false;
            for (int i = 0; i < sides.Length && !hasStand; i++)
            {
                char symbol = SymbolAt(region, cell + sides[i]);
                hasStand = symbol == GrassSymbol || symbol == PathSymbol;
            }

            if (!hasStand)
            {
                throw Invalid("밭의 표지판 옆에 서서 쓸 풀이나 길이 없다: " + cell);
            }

            List<Vector2Int> portals = PlaceholderRegions.FindMarkerCells(region, PlaceholderRegions.MarkerKind.Portal);
            portals.AddRange(PlaceholderRegions.FindMarkerCells(region, PlaceholderRegions.MarkerKind.Gate));
            for (int i = 0; i < portals.Count; i++)
            {
                if (Chebyshev(cell, portals[i]) < MinPortalDistance)
                {
                    throw Invalid("밭의 표지판이 포털 " + portals[i] + " 에 너무 가깝다: " + cell);
                }
            }

            PlaceholderWilds.SpotSpec[] spots = PlaceholderWilds.CreateSpots();
            for (int i = 0; i < spots.Length; i++)
            {
                if (spots[i].RegionId == FarmSignRegionId && spots[i].Cell == cell)
                {
                    throw Invalid("밭의 표지판의 칸이 채집 자리다: " + cell);
                }
            }

            PlaceholderPets.PetSpec[] pets = PlaceholderPets.CreateSpecs();
            for (int i = 0; i < pets.Length; i++)
            {
                if (pets[i].RegionId == FarmSignRegionId && pets[i].WildCell == cell)
                {
                    throw Invalid("밭의 표지판의 칸이 야생 동물의 자리다: " + pets[i].Id + " " + cell);
                }
            }
        }

        // 지도의 그 칸의 글자. 지도 밖이면 '\0'.
        private static char SymbolAt(PlaceholderRegions.RegionSpec region, Vector2Int cell)
        {
            int row = region.Rows.Length - 1 - cell.y;
            if (row < 0 || row >= region.Rows.Length || cell.x < 0 || cell.x >= region.Rows[row].Length)
            {
                return '\0';
            }

            return region.Rows[row][cell.x];
        }

        private static int Chebyshev(Vector2Int a, Vector2Int b)
        {
            return Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
        }

        private static InvalidOperationException Invalid(string problem)
        {
            return new InvalidOperationException("[PlaceholderExpansion] " + problem);
        }
    }
}
