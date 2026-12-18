using UnityEngine;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 생선 시장(`SO_Map_Market`)의 그림과 장식. 장화가 들어오는 줄(코스 A·B 를 합쳐 13.6, 25.6, 34.4, 46.4, 58.4)의 양옆은 비운다: 종과 그림자가 가려지지 않게 한다.
    /// </summary>
    internal static class MarketMapBuilder
    {
        private const string Concrete = "SPR_MarketGround_A";
        private const string Tile = "SPR_MarketGround_B";
        private static readonly Color32 Outside = new Color32(198, 164, 122, 255);

        public static void Build()
        {
            var map = new MapWriter(MapKind.Market, "Market", Outside);
            map.Ground(null, (Concrete, 0f), (Tile, 24f), (Concrete, 48f));
            map.Sprites("_sides", "SPR_MarketSide_A", "SPR_MarketSide_B", "SPR_MarketSide_C");
            map.Sprites("_walls", "SPR_MarketChoke_Stall");
            map.Sprite("_endWall", "SPR_MarketChoke_Stall");
            map.Sprite("_wetFloor", "SPR_MarketWet_Floor");
            map.Sprite("_wetShine", "SPR_MarketWet_Shine");
            map.Sprite("_stall", "SPR_Market_FishBox");
            map.Sprite("_boot", "SPR_Boot_Stand");
            map.Sprite("_bootShadow", "SPR_Boot_Shadow");
            map.Sprite("_bell", "SPR_Market_Bell");

            foreach (float y in new[] { 4.2f, 21.6f, 33f, 57f }) map.Floor("SPR_AlleyDecal_ChalkArrow", 0f, y);
            map.Floor("SPR_AlleyDecal_Drain", -2.3f, 7.4f);
            map.Floor("SPR_AlleyDecal_PawPrints", 2.3f, 17f);
            map.Floor("SPR_AlleyDecal_Drain", -2.2f, 41f);
            map.Floor("SPR_AlleyDecal_PawPrints", -2.3f, 54f);
            map.Floor("SPR_AlleyDecal_ChalkFish", 1.6f, 66f);

            (string Sprite, float X, float Y)[] standing =
            {
                ("Crate", -2.6f, -1.8f), ("IcePile", 2.6f, -1.7f), ("Basin", 3.75f, -5f),
                ("Basin", -3.75f, 4.6f), ("Crate", 3.75f, 6.6f), ("Scale", -3.75f, 9.4f),
                ("IcePile", 3.75f, 17.4f), ("Crate", -3.75f, 19.6f), ("Basin", 3.75f, 21.8f),
                ("Scale", 3.75f, 29.4f), ("Crate", -3.75f, 30.6f), ("IcePile", -3.75f, 38.6f), ("Basin", -3.75f, 42.4f), ("Crate", 3.75f, 41.8f),
                ("IcePile", 3.75f, 51.4f), ("Scale", -3.75f, 53.2f), ("Crate", 3.75f, 55f),
                ("Basin", 3.75f, 63f), ("IcePile", -3.75f, 65f), ("Crate", -3.75f, 69f), ("Scale", 3.75f, 68.6f), ("Crate", 3.75f, 79f),
            };
            foreach ((string sprite, float x, float y) in standing) map.Stand("SPR_Market_" + sprite, x, y);

            // 파라솔은 담 너머에서 끝만 걸친다. 전구 줄은 판의 앞뒤에만 건다: 경기하는 고양이의 얼굴을 가리지 않는다.
            (float X, float Y)[] parasols = { (-4.9f, 2f), (4.9f, 11f), (-4.9f, 23f), (4.9f, 38.6f), (-4.9f, 48.4f), (4.9f, 60.4f), (-4.9f, 71f) };
            foreach ((float x, float y) in parasols) map.Hang("SPR_Market_Parasol", x, y, y - 1.2f);
            foreach (float x in new[] { -2.4f, 0f, 2.4f }) map.Hang("SPR_Market_Bulbs", x, 77f, 74f);
            map.Save();
        }
    }
}
