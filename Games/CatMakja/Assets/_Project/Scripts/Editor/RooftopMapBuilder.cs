using UnityEngine;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 옥상(`SO_Map_Rooftop`)의 그림과 장식. 길목이 빈 곳이라 지붕마다 바닥을 바꿔 여섯 채로 보이게 한다.
    /// 난간 없는 가장자리(코스 A·B 를 합쳐 18–24, 30–36, 42–48, 54–60)에는 서 있는 장식을 두지 않는다: 떨어지는 곳이 막힌 곳으로 보인다.
    /// </summary>
    internal static class RooftopMapBuilder
    {
        private const string Green = "SPR_RooftopGround_A";
        private const string Tile = "SPR_RooftopGround_B";

        // 아래로 보이는 골목의 밤빛
        private static readonly Color32 Outside = new Color32(104, 114, 146, 255);

        public static void Build()
        {
            var map = new MapWriter(MapKind.Rooftop, "Rooftop", Outside);
            map.Ground(null, (Green, 0f), (Tile, 12f), (Green, 24f), (Tile, 36f), (Green, 48f), (Tile, 60f));
            map.Sprites("_sides", "SPR_RooftopSide_Rail", "SPR_RooftopSide_Rail", "SPR_RooftopSide_Wall");
            map.Sprite("_openSide", "SPR_RooftopSide_Open");
            map.Sprite("_endWall", "SPR_RooftopRail_Front");
            map.Sprite("_gapVoid", "SPR_RooftopGap_Void");
            map.Sprite("_bridge", "SPR_RooftopBridge_Plank");
            map.Sprite("_acUnit", "SPR_Rooftop_AcUnit");
            map.Sprite("_acFan", "SPR_Rooftop_AcFan");
            map.Sprite("_wind", "SPR_Rooftop_Wind");
            map.Sprite("_laundryPole", "SPR_Rooftop_LaundryPole");
            map.Sprites("_laundry", "SPR_Rooftop_Laundry_Still", "SPR_Rooftop_Laundry_Flutter", "SPR_Rooftop_Laundry_Flap");

            foreach (float y in new[] { 4.2f, 21f, 45f, 57f }) map.Floor("SPR_AlleyDecal_ChalkArrow", 0f, y);
            map.Floor("SPR_AlleyDecal_PawPrints", -2.3f, 8f);
            map.Floor("SPR_AlleyDecal_Puddle", 1.8f, 27.2f);
            map.Floor("SPR_AlleyDecal_PawPrints", 2.4f, 40f);
            map.Floor("SPR_AlleyDecal_ChalkFish", -1.6f, 65f);

            (string Sprite, float X, float Y)[] standing =
            {
                ("Dish", -2.6f, -1.6f), ("PepperPot", 2.7f, -1.6f), ("WaterTank", 4.1f, -6f),
                ("PepperPot", 3.75f, 3.4f), ("WaterTank", -4.1f, 5.4f), ("Dish", 3.8f, 9f), ("PepperPot", -3.75f, 14.4f), ("Dish", -3.8f, 16.6f),
                ("WaterTank", 4.1f, 25.4f), ("PepperPot", -3.75f, 26.6f), ("Dish", 3.8f, 38f), ("WaterTank", -4.1f, 38.6f),
                ("PepperPot", 3.75f, 50.2f), ("Dish", -3.8f, 50.6f), ("WaterTank", 4.1f, 62.4f), ("PepperPot", -3.75f, 65f), ("Dish", 3.8f, 69f),
                ("WaterTank", -4.1f, 78f), ("PepperPot", 3.75f, 80f),
            };
            foreach ((string sprite, float x, float y) in standing) map.Stand("SPR_Rooftop_" + sprite, x, y);
            map.Save();
        }
    }
}
