using UnityEditor;
using UnityEngine;
using CatGames.CatMakja.Data;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 뒷골목(`SO_Map_Alley`)의 그림과 장식의 자리. 벽과 틈은 코스 데이터가 정하므로 여기에 없다.
    /// 서 있는 장식에는 충돌이 없다: 담에 바짝 붙여(|x| ≥ 3.6) 통로를 막은 것처럼 보이지 않게 하고, 길목 앞의 것은 벽 앞에만 둔다 (CourseViewTests 가 본다).
    /// </summary>
    internal static class AlleyMapBuilder
    {
        private const string Group = "Alley";
        private const float WallLeft = -3.7f;
        private const float WallRight = 3.7f;

        // 벽 앞면의 가운데 높이 (밑동에서)
        private const float PosterHeight = 0.5f;

        // CourseView 가 세우는 막다른 벽의 밑동: 벽 그림의 윗변이 y = 0 에 온다
        private const float BackWallY = -1.36f;

        // 담 밖 풍경의 잔디와 같은 톤
        private static readonly Color32 Outside = new Color32(163, 173, 152, 255);

        public static void Build()
        {
            var map = new SerializedObject(MakjaDataBuilder.LoadOrCreate<MapAsset>(MakjaPaths.MapAlley));
            SerializedProperty ground = SceneKit.Find(map, "_ground");
            (string Sprite, float FromY)[] bands =
            {
                ("SPR_AlleyGround_A", 0f), ("SPR_AlleyGround_B", 24.5f), ("SPR_AlleyGround_A", 35f),
                ("SPR_AlleyGround_B", 49f), ("SPR_AlleyGround_A", 63f),
            };
            ground.arraySize = bands.Length;
            for (int i = 0; i < bands.Length; i++)
            {
                SerializedProperty band = ground.GetArrayElementAtIndex(i);
                band.FindPropertyRelative("_sprite").objectReferenceValue = Load(bands[i].Sprite);
                band.FindPropertyRelative("_fromY").floatValue = bands[i].FromY;
            }

            SceneKit.SetObject(map, "_groundSeam", Load("SPR_AlleyGround_Seam"));
            SceneKit.SetObjects(map, "_sides", new Object[] { Load("SPR_AlleySide_A"), Load("SPR_AlleySide_B"), Load("SPR_AlleySide_C") });
            SceneKit.Find(map, "_outsideColor").colorValue = Outside;
            SceneKit.SetObject(map, "_wall", Load("SPR_AlleyChoke_Wall"));
            SceneKit.SetObjects(map, "_boxStages", new Object[] { Load("SPR_AlleyBoxPile_1"), Load("SPR_AlleyBoxPile_2"), Load("SPR_AlleyBoxPile_3") });
            SceneKit.SetObject(map, "_startLine", Load("SPR_Alley_StartLine"));
            SceneKit.SetObject(map, "_finishLine", Load("SPR_Alley_FinishLine"));
            WritePlacements(map);
            map.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WritePlacements(SerializedObject map)
        {
            (string Sprite, float X, float Y)[] decals =
            {
                ("Puddle", -1.7f, -3.6f), ("CrackA", 1.9f, -4.6f),
                ("ChalkArrow", 0f, 4.2f), ("PawPrints", -2.4f, 7.6f), ("CrackA", 1.9f, 8.8f),
                ("Manhole", 1.7f, 15f), ("ChalkFish", -1.6f, 18.4f), ("CrackB", 2.3f, 19.4f), ("ChalkArrow", 0f, 21.4f),
                ("Puddle", -1.9f, 27f), ("Drain", 2.5f, 29.4f), ("PawPrints", -2.4f, 32f),
                ("ChalkArrow", 0f, 33.2f), ("Patch", -1.9f, 39.2f), ("CrackB", 1.5f, 41f), ("ChalkFish", 1.6f, 44.4f),
                ("Drain", -2.5f, 51.4f), ("Manhole", -0.8f, 54.4f), ("PawPrints", 2.4f, 55.8f), ("ChalkArrow", 0f, 57.2f),
                ("Puddle", 1.8f, 64.4f), ("ChalkArrow", 0f, 66f), ("CrackA", -2f, 69f),
                ("Patch", 1.6f, 78.4f),
            };

            (string Sprite, float X, float Y)[] standing =
            {
                // 출발선 뒤의 막다른 벽과 그 아래
                ("TrashCan", -2.7f, -1.5f), ("TrashBag", -1.8f, -1.6f), ("Pallet", 2.6f, -1.5f), ("FlowerPot_B", WallLeft, -4.8f), ("TrashBag", WallRight, -5.4f),
                ("FlowerPot_A", WallRight, 4.6f), ("TrashCan", WallLeft, 6.4f), ("TrashBag", WallRight, 9.4f),
                ("FlowerPot_B", WallLeft, 14.6f), ("TrashCan", WallRight, 17.2f), ("FlowerPot_A", WallLeft, 20.8f), ("TrashBag", WallRight, 21.4f),
                ("TrashCan", 3.1f, 23.55f),
                ("FlowerPot_B", WallLeft, 28.6f), ("Pallet", WallRight, 30.6f), ("FlowerPot_A", WallRight, 33f), ("TrashCan", WallLeft, 33.8f),
                ("TrashBag", WallRight, 39.6f), ("FlowerPot_A", WallLeft, 42.4f), ("TrashCan", WallRight, 45.4f),
                ("Pallet", WallLeft, 50.6f), ("FlowerPot_B", WallRight, 53.2f), ("TrashBag", WallLeft, 56.4f),
                ("FlowerPot_A", WallRight, 62.6f), ("TrashCan", WallLeft, 65.2f), ("FlowerPot_B", WallRight, 68.4f),

                // 막다른 끝 벽의 앞과 그 너머
                ("FlowerPot_B", 2.7f, 73.9f), ("TrashCan", -3f, 73.9f), ("Pallet", WallLeft, 79f), ("TrashBag", WallRight, 80.4f),
            };

            // 벽의 밑동 y 와 x
            (string Sprite, float X, float WallY)[] posters =
            {
                ("Poster_B", 0.9f, BackWallY), ("Poster_A", -0.5f, BackWallY), ("Poster_A", 1.82f, 23.6f), ("Poster_A", -0.6f, 74f), ("Poster_B", 0.6f, 74f),
            };

            SerializedProperty array = SceneKit.Find(map, "_placements");
            array.ClearArray();
            map.ApplyModifiedPropertiesWithoutUndo();
            array.arraySize = decals.Length + standing.Length + posters.Length;
            int next = 0;
            foreach ((string sprite, float x, float y) in decals)
            {
                Write(array.GetArrayElementAtIndex(next++), "SPR_AlleyDecal_" + sprite, x, y, PlacementLayer.Ground, 0f);
            }

            foreach ((string sprite, float x, float y) in standing)
            {
                Write(array.GetArrayElementAtIndex(next++), "SPR_Alley_" + sprite, x, y, PlacementLayer.Standing, 0f);
            }

            foreach ((string sprite, float x, float wallY) in posters)
            {
                Write(array.GetArrayElementAtIndex(next++), "SPR_Alley_" + sprite, x, wallY + PosterHeight, PlacementLayer.OnWall, wallY);
            }
        }

        private static void Write(SerializedProperty item, string sprite, float x, float y, PlacementLayer layer, float wallY)
        {
            item.FindPropertyRelative("_sprite").objectReferenceValue = Load(sprite);
            item.FindPropertyRelative("_position").vector2Value = new Vector2(x, y);
            item.FindPropertyRelative("_layer").intValue = (int)layer;
            item.FindPropertyRelative("_wallY").floatValue = wallY;
        }

        private static Sprite Load(string name)
        {
            return MakjaViewBuilder.LoadSprite(Group, name);
        }
    }
}
