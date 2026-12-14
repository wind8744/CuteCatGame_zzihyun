using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 넓히기의 임시 에셋: 수치 SO 하나. 표의 상수가 에셋 값의 원본이다. 반복 실행해도 같은 결과다.
    /// 지금은 밭의 줄만 있다 (M11 S2). 어느 칸이 어느 단계에 열리는지는 지도(PlaceholderRegions 의 ExpansionSoil)가 갖고, 여기는 단계마다의 값과
    /// 사는 곳인 표지판의 자리를 갖는다 (S3). 표지판과 잠긴 칸의 잡초 덮개의 그림은 Art/Pipeline 이 만든 새 그림이다 (임시 그림).
    /// </summary>
    internal static class PlaceholderExpansion
    {
        internal const string SettingsAssetPath = PlaceholderWorldBuilder.DataFolder + "/SO_ExpansionSettings_Main.asset";

        /// <summary>밭의 표지판이 서는 지역.</summary>
        internal const string FarmSignRegionId = PlaceholderRegions.FarmId;

        /// <summary>표지판의 그림 (Art/Pipeline 의 make_village.py 가 그린다).</summary>
        internal const string SignSpritePath = PaintedRegions.VillageFolder + "/SPR_ExpansionSign_Default.png";

        /// <summary>표지판 오브젝트의 이름. 테스트가 이 이름으로 찾는다.</summary>
        internal const string FarmSignName = "FarmExpansionSign";
        internal const string SignSpriteName = "Sprite";

        // 잡초 덮개의 변형 셋과 그 이름 뒤에 붙는 글자 (SPR_Tile_Weeds_<계절>, _B, _C).
        private const string WeedSpritePrefix = "SPR_Tile_Weeds_";

        // 표지판의 칸: 1 단계의 덩어리(x 11–14, y 10–12)와 2 단계의 줄(x 5–14, y 9)이 만나는 모서리의 바로 옆, 큰길 (15, 8) 의 바로 위다.
        // 길에서 위를 보고 쓴다. 두 단계의 잠긴 땅이 모두 표지판 곁에 있다.
        private const int FarmSignCellX = 15;
        private const int FarmSignCellY = 9;

        private const char GrassSymbol = 'g';
        private const char PathSymbol = 'p';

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

        /// <summary>밭의 표지판이 서는 칸 (FarmSignRegionId 지역의 칸).</summary>
        internal static Vector2Int FarmSignCell => new Vector2Int(FarmSignCellX, FarmSignCellY);

        /// <summary>
        /// 잠긴 칸의 잡초 덮개 타일. 계절(봄, 여름, 가을, 겨울)마다 변형 셋이 차례로 온다 (FarmExpansionScenery 의 _weedTiles 와 같은 순서).
        /// 그림 들이기(Build Painted Art)가 먼저 돌아 TILE_ 에셋이 있어야 한다.
        /// </summary>
        internal static List<Object> LoadWeedTiles()
        {
            string[] suffixes = { string.Empty, "_B", "_C" };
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

            for (int i = 0; i < prices.Length; i++)
            {
                if (prices[i] <= 0)
                {
                    throw Invalid("밭 " + (i + 1) + " 단계의 값이 0 이하다: " + prices[i]);
                }

                // 뒤의 단계가 더 비싸다 (사다리).
                if (i > 0 && prices[i] <= prices[i - 1])
                {
                    throw Invalid("밭 " + (i + 1) + " 단계의 값이 앞 단계보다 크지 않다: " + prices[i] + " <= " + prices[i - 1]);
                }
            }

            ValidateFarmSign(specs, FarmSignCell);
        }

        internal static void BuildDataAssets()
        {
            ExpansionSettings settings = LoadOrCreateAsset<ExpansionSettings>(SettingsAssetPath);
            SetIntArray(settings, "_farmPrices", CreateFarmPrices());
            SetString(settings, "_farmSignRegionId", FarmSignRegionId);
            SetVector2Int(settings, "_farmSignCell", FarmSignCell);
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
