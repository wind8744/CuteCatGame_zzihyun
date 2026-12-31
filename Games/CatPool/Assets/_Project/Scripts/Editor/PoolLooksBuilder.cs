using UnityEditor;
using UnityEngine;
using CatGames.CatPool.View;
using CatGames.Cats;
using CatGames.UI.SceneBuilding;

namespace CatGames.CatPool.Editor
{
    /// <summary>시제품의 도형 묶음과 고양이의 모습을 에셋으로 만든다. 두 번 돌려도 같다.</summary>
    internal static class PoolLooksBuilder
    {
        // 뛰어오르는 그림에서 머리가 선 자세보다 이만큼 높다 (주인공만)
        private const float HeroHappyLift = 0.13f;
        private const string Hero = "HeroCheeseTabby";

        public static void Build()
        {
            SceneFields.Fill(
                PoolDataBuilder.LoadOrCreate<PoolShapesAsset>(PoolPaths.PoolShapes),
                ("_material", PoolArtBuilder.Load<Material>(PoolPaths.UnlitMaterial)),
                ("_square", PoolArtBuilder.Shape("Square")),
                ("_disc", PoolArtBuilder.Shape("Disc")),
                ("_ring", PoolArtBuilder.Shape("Ring")),
                ("_glow", PoolArtBuilder.Shape("Glow")),
                ("_ball", PoolArtBuilder.Shape("Ball")),
                ("_markDisc", PoolArtBuilder.Shape("MarkDisc")),
                ("_markTriangle", PoolArtBuilder.Shape("MarkTriangle")),
                ("_chevron", PoolArtBuilder.Shape("Chevron")),
                ("_paw", PoolArtBuilder.Shape("Paw")),
                ("_arm", PoolArtBuilder.Shape("Arm")),
                ("_pawPrint", PoolArtBuilder.Shape("PawPrint")),
                ("_star", PoolArtBuilder.Shape("Star")),
                ("_panel", PoolArtBuilder.Shape("Panel")),
                ("_plate", PoolArtBuilder.Shape("Plate")),
                ("_ringInk", PoolArtBuilder.Shape("RingInk")),
                ("_dashRing", PoolArtBuilder.Shape("DashRing")),
                ("_aimRing", PoolArtBuilder.Shape("AimRing")),
                ("_rays", PoolArtBuilder.Shape("Rays")),
                ("_cross", PoolArtBuilder.Shape("Cross")),
                ("_foreleg", PoolArtBuilder.Shape("Foreleg")));

            var looks = new SerializedObject(PoolDataBuilder.LoadOrCreate<CatLooksAsset>(PoolPaths.CatLooks));
            SerializedProperty list = SceneFields.Find(looks, "_looks");
            list.arraySize = 5;
            Set(list, 0, "Me", Hero, new Color32(0xFF, 0xD9, 0xA0, 0xFF), Color.white, false, HeroHappyLift);
            Set(list, 1, "Mochi", "Mochi", new Color32(0xFB, 0xFC, 0xF2, 0xFF), Color.white, false, 0f);
            Set(list, 2, "Nabi", "Nabi", new Color32(0xFF, 0xFF, 0xF8, 0xFF), Color.white, false, 0f);
            Set(list, 3, "Kkami", "Kkami", new Color32(0x55, 0x52, 0x60, 0xFF), Color.white, false, 0f);

            // 창에 비친 나: 뒤집히고 푸르다
            Set(list, 4, "Reflection", Hero, new Color32(0xA8, 0xBC, 0xE8, 0xFF), new Color32(0x9C, 0xBC, 0xF5, 0xFF), true, HeroHappyLift);
            looks.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(SerializedProperty list, int index, string cat, string poses, Color paw, Color tint, bool isFlipped, float happyLift)
        {
            SerializedProperty look = list.GetArrayElementAtIndex(index);
            look.FindPropertyRelative("_cat").stringValue = cat;
            look.FindPropertyRelative("_poses").objectReferenceValue = PoolArtBuilder.Load<CatPoseSet>(PoolPaths.CatPoses + poses + ".asset");
            look.FindPropertyRelative("_paw").colorValue = paw;
            look.FindPropertyRelative("_tint").colorValue = tint;
            look.FindPropertyRelative("_isFlipped").boolValue = isFlipped;
            look.FindPropertyRelative("_happyLift").floatValue = happyLift;
        }
    }
}
