using UnityEngine;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Editor
{
    /// <summary>거실(`SO_Map_Living`)의 그림과 장식. 길목마다 다른 가구가 벽이 된다. 순찰 청소기의 길은 코스 데이터를 따라 CourseView 가 그린다.</summary>
    internal static class LivingMapBuilder
    {
        private const string Wood = "SPR_LivingGround_A";
        private const string Mat = "SPR_LivingGround_B";
        private static readonly Color32 Outside = new Color32(226, 206, 178, 255);

        public static void Build()
        {
            var map = new MapWriter(MapKind.Living, "Living", Outside);
            map.Ground(null, (Wood, 0f), (Mat, 36f), (Wood, 48f));
            map.Sprites("_sides", "SPR_LivingSide_A", "SPR_LivingSide_B", "SPR_LivingSide_C");
            map.Sprites("_walls", "SPR_LivingChoke_Sofa", "SPR_LivingChoke_Shelf", "SPR_LivingChoke_Table", "SPR_LivingChoke_Shelf", "SPR_LivingChoke_Sofa");
            map.Sprite("_endWall", "SPR_LivingChoke_Shelf");
            map.Sprite("_trail", "SPR_Living_DustTrail");
            map.Sprite("_patrol", "SPR_Vacuum_Patrol");
            map.Sprite("_dock", "SPR_Vacuum_Dock");

            map.Floor("SPR_Living_WindowLight", -0.8f, 5f);
            map.Floor("SPR_Living_Rug", 0f, 18f);
            map.Floor("SPR_Living_WindowLight", 1f, 31f);
            map.Floor("SPR_Living_Rug", 0f, 54f);
            map.Floor("SPR_Living_WindowLight", -1f, 66.4f);

            (string Sprite, float X, float Y)[] standing =
            {
                ("Cushion", -2.6f, -1.8f), ("YarnBasket", 2.6f, -1.8f), ("Plant", 3.8f, -5f),
                ("Plant", -3.8f, 4f), ("CatTower", 4f, 6.4f), ("YarnBasket", -3.75f, 9f), ("ToyMouse", 3.7f, 14.4f), ("Cushion", -3.75f, 15.6f),
                ("Plant", 3.8f, 20.4f), ("CatTower", -4f, 20.8f), ("ToyMouse", -3.7f, 30f), ("YarnBasket", 3.75f, 29f), ("Plant", -3.8f, 40f),
                ("Cushion", 3.75f, 42.6f), ("CatTower", 4f, 50f), ("YarnBasket", -3.75f, 52f), ("ToyMouse", 3.7f, 56.4f), ("Plant", -3.8f, 57f),
                ("Plant", 3.8f, 63f), ("CatTower", -4f, 64.4f), ("Cushion", 3.75f, 68f), ("Plant", -3.8f, 79f), ("CatTower", 4f, 80f),
            };
            foreach ((string sprite, float x, float y) in standing) map.Stand("SPR_Living_" + sprite, x, y);
            map.Save();
        }
    }
}
