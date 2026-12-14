using System;
using CatGames.CatVillage.Data;
using static CatGames.CatVillage.Editor.EditorAssetUtil;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 넓히기의 임시 에셋: 수치 SO 하나. 표의 상수가 에셋 값의 원본이다. 반복 실행해도 같은 결과다.
    /// 지금은 밭의 줄만 있다 (M11 S2). 어느 칸이 어느 단계에 열리는지는 지도(PlaceholderRegions 의 ExpansionSoil)가 갖고, 여기는 단계마다의 값을 갖는다.
    /// </summary>
    internal static class PlaceholderExpansion
    {
        internal const string SettingsAssetPath = PlaceholderWorldBuilder.DataFolder + "/SO_ExpansionSettings_Main.asset";

        // 밭을 1 단계, 2 단계로 넓히는 값 (사용자 결정 §9 174, 설계 §2.2).
        private const int FarmFirstPrice = 2000;
        private const int FarmSecondPrice = 6000;

        /// <summary>밭을 한 단계씩 넓히는 값. i 번째가 i + 1 단계로 가는 값이고, 길이가 밭의 끝 단계다.</summary>
        internal static int[] CreateFarmPrices()
        {
            return new[] { FarmFirstPrice, FarmSecondPrice };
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
        }

        internal static void BuildDataAssets()
        {
            ExpansionSettings settings = LoadOrCreateAsset<ExpansionSettings>(SettingsAssetPath);
            SetIntArray(settings, "_farmPrices", CreateFarmPrices());
        }

        private static InvalidOperationException Invalid(string problem)
        {
            return new InvalidOperationException("[PlaceholderExpansion] " + problem);
        }
    }
}
