using System.Linq;
using UnityEditor;
using UnityEngine;
using CatGames.CatPool.Progress;
using CatGames.CatPool.View;
using CatGames.Cats;
using CatGames.UI.SceneBuilding;
using Object = UnityEngine.Object;

namespace CatGames.CatPool.Editor
{
    /// <summary>표시의 도형, 당구장의 그림, 고양이의 모습을 에셋으로 묶는다. 두 번 돌려도 같다. 아래의 표가 윗몸의 자리의 원본이다 (그림의 픽셀, 왼아래에서). 윗몸을 자르는 Art/Pipeline/pool/pool_bust.py 도 이 표를 읽는다: 표를 바꾸면 그림도 다시 만든다.</summary>
    internal static class PoolLooksBuilder
    {
        private const string HeroPrefix = "Hero";

        // 몸 뒤에서 올라오는 꼬리가 따로 있으니 그림 속의 꼬리는 외곽에서 뺀다
        // 잘리는 줄은 구멍의 앞 테에 가리고, 턱과 가슴이 테 위로 나온다
        private static readonly Head HeroCalm = new Head(131f, 40f, 62f, 163f, 88f, 24f, 162f, 24f, 163f, 48f, 169f, 54f, 175f, 70f, 183f, 84f, 184f, 87f, 194f, 88f, 194f, 170f, 66f, 170f, 66f, 60f, 82f, 52f, 88f, 40f);
        private static readonly Head HeroGlad = new Head(117f, 50f, 67f, 203f, 90f, 36f, 146f, 36f, 150f, 70f, 176f, 82f, 190f, 100f, 184f, 206f, 50f, 206f, 50f, 72f, 78f, 64f);
        private static readonly Head Mochi = new Head(139f, 46f, 76f, 163f, 66f, 26f, 216f, 26f, 216f, 170f, 60f, 170f, 60f, 70f, 66f, 60f);
        private static readonly Head Nabi = new Head(136f, 31f, 89f, 163f, 88f, 16f, 180f, 16f, 182f, 44f, 230f, 50f, 230f, 170f, 44f, 170f, 44f, 50f, 84f, 44f);
        private static readonly Head Kkami = new Head(139f, 46f, 61f, 163f, 98f, 28f, 178f, 28f, 180f, 50f, 200f, 62f, 200f, 170f, 78f, 170f, 78f, 76f, 98f, 64f);
        private static readonly Cue HeroCue = new Cue(new Vector2(228f, 186f), new Vector2(206f, 52f), new Vector2(154f, 52f), new Head(130f, 57f, 62f, 163f, 70f, 170f, 70f, 110f, 73f, 92f, 76f, 80f, 83f, 69.5f, 92f, 62.5f, 103f, 58f, 114f, 55.5f, 130f, 55f, 146f, 55f, 158f, 58f, 169f, 64f, 178f, 71.5f, 187f, 83f, 191f, 96f, 192f, 110f, 200f, 170f));
        private static readonly Cue MochiCue = new Cue(new Vector2(224f, 200f), new Vector2(194f, 56f), new Vector2(166f, 58f), new Head(139f, 64f, 76f, 163f, 60f, 170f, 63f, 104f, 68f, 90f, 79f, 79f, 97f, 70f, 118f, 66f, 139f, 64f, 160f, 66f, 181f, 70f, 199f, 79f, 210f, 90f, 215f, 104f, 215f, 170f));
        private static readonly Cue NabiCue = new Cue(new Vector2(228f, 203f), new Vector2(212f, 54f), new Vector2(158f, 38f), new Head(136f, 40f, 89f, 163f, 40f, 170f, 40f, 60f, 72f, 57f, 82f, 49f, 93f, 43.5f, 130f, 41f, 167f, 41f, 178f, 43.5f, 187f, 49.5f, 196f, 57.5f, 204f, 68f, 230f, 68f, 230f, 170f));
        private static readonly Cue KkamiCue = new Cue(new Vector2(230f, 193f), new Vector2(206f, 52f), new Vector2(158f, 56f), new Head(139f, 63f, 61f, 163f, 70f, 170f, 70f, 90f, 94f, 78f, 110f, 68f, 140f, 63f, 166f, 68f, 180f, 78f, 200f, 90f, 200f, 170f));

        public static void Build()
        {
            BuildShapes();
            BuildTableArt();
            BuildLooks();
        }

        private static void BuildShapes()
        {
            SceneFields.Fill(
                PoolDataBuilder.LoadOrCreate<PoolShapesAsset>(PoolPaths.PoolShapes),
                ("_material", PoolArtBuilder.Load<Material>(PoolPaths.UnlitMaterial)),
                ("_square", PoolArtBuilder.Shape("Square")),
                ("_disc", PoolArtBuilder.Shape("Disc")),
                ("_ring", PoolArtBuilder.Shape("Ring")),
                ("_glow", PoolArtBuilder.Shape("Glow")),
                ("_markDisc", PoolArtBuilder.Shape("MarkDisc")),
                ("_markTriangle", PoolArtBuilder.Shape("MarkTriangle")),
                ("_chevron", PoolArtBuilder.Shape("Chevron")),
                ("_arm", PoolArtBuilder.Shape("Arm")),
                ("_pawPrint", PoolArtBuilder.Shape("PawPrint")),
                ("_star", PoolArtBuilder.Shape("Star")),
                ("_plate", PoolArtBuilder.Shape("Plate")),
                ("_ringInk", PoolArtBuilder.Shape("RingInk")),
                ("_ghostRing", PoolArtBuilder.Shape("GhostRing")),
                ("_dashRing", PoolArtBuilder.Shape("DashRing")),
                ("_aimRing", PoolArtBuilder.Shape("AimRing")),
                ("_rays", PoolArtBuilder.Shape("Rays")),
                ("_cross", PoolArtBuilder.Shape("Cross")),
                ("_chalkRing", PoolArtBuilder.Shape("ChalkRing")),
                ("_dust", PoolArtBuilder.Shape("Dust")),
                ("_seatRim", PoolArtBuilder.Shape("SeatRim")),
                ("_seatFront", PoolArtBuilder.Shape("SeatFront")),
                ("_seatWindow", PoolArtBuilder.Shape("SeatWindow")));
        }

        private static void BuildTableArt()
        {
            var asset = PoolDataBuilder.LoadOrCreate<TableArtAsset>(PoolPaths.TableArt);
            SceneFields.Fill(
                asset,
                ("_mat", PoolArtBuilder.Art("Table", "Table_Mat")),
                ("_mullion", PoolArtBuilder.Art("Room", "Room_Mullion")),
                ("_sill", PoolArtBuilder.Art("Room", "Room_Sill")),
                ("_floor", PoolArtBuilder.Art("Room", "Room_Floor")),
                ("_stillRain", PoolArtBuilder.Art("Sky", "Sky_RainStill")),
                ("_board", PoolArtBuilder.Art("Room", "Room_Board")),
                ("_band", PoolArtBuilder.Art("Room", "Room_Band")));
            var art = new SerializedObject(asset);
            string[] balls = { "Cue", "Dots", "Stripes", "Star", "Bone", "Waves", "Checks", "Ring", "Moon", "Heart" };
            Fill(SceneFields.Find(art, "_balls"), balls.Select(name => PoolArtBuilder.Art("Balls", "Ball_" + name)).ToArray());

            // 처음 것 (초록 천, 파란 초크) 의 그림에는 색의 이름이 붙지 않는다
            string[] cloths = System.Enum.GetNames(typeof(ClothChoice));
            Fill(SceneFields.Find(art, "_tables"), cloths.Select(name => Cloth("Table_Plain", name)).ToArray());
            Fill(SceneFields.Find(art, "_mouseHoles"), cloths.Select(name => Cloth("Table_MouseHole", name)).ToArray());
            string[] chalks = System.Enum.GetNames(typeof(ChalkChoice));
            Fill(SceneFields.Find(art, "_chalks"), chalks.Select(name => PoolArtBuilder.Art("Room", "Room_Chalk" + (name == nameof(ChalkChoice.Blue) ? string.Empty : name))).ToArray());
            string[] skies = System.Enum.GetNames(typeof(Data.NightSky));
            Fill(SceneFields.Find(art, "_skies"), skies.Select(name => PoolArtBuilder.Art("Sky", "Sky_" + name)).ToArray());
            Fill(SceneFields.Find(art, "_moons"), skies.Select(name => name == nameof(Data.NightSky.Rain) ? null : PoolArtBuilder.Art("Sky", "Moon_" + name)).ToArray());
            art.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Object Cloth(string picture, string cloth)
        {
            return cloth == nameof(ClothChoice.Green) ? PoolArtBuilder.Art("Table", picture) : PoolArtBuilder.Art("Cloth" + cloth, picture + cloth);
        }

        // 앉은 배율은 수염까지의 폭이 가운데 구멍의 자리에 들게, 뛰는 배율은 머리가 앉아 있을 때와 같은 크기로 보이게 정했다
        private static void BuildLooks()
        {
            var looks = new SerializedObject(PoolDataBuilder.LoadOrCreate<CatLooksAsset>(PoolPaths.CatLooks));
            SerializedProperty list = SceneFields.Find(looks, "_looks");
            list.arraySize = 9;
            Color glass = new Color32(0x9C, 0xBC, 0xF5, 0xFF);
            SetHero(list, 0, CatLooksAsset.Me, "CheeseTabby", "Cheese", Color.white, false);
            Set(list, 1, "Mochi", "Mochi", "Mochi", Mochi, Mochi, MochiCue, 0.00109f, 0.00118f);
            Set(list, 2, "Nabi", "Nabi", "Nabi", Nabi, Nabi, NabiCue, 0.00094f, 0.00112f);
            Set(list, 3, "Kkami", "Kkami", "Kkami", Kkami, Kkami, KkamiCue, 0.00136f, 0.00131f);

            // 창에 비친 나: 뒤집히고 푸르다. 내 털을 따라온다.
            SetHero(list, 4, CatLooksAsset.Reflection, "CheeseTabby", "Cheese", glass, true);
            SetHero(list, 7, CatLooksAsset.NameOf(CatLooksAsset.Reflection, FurChoice.Tuxedo), "Tuxedo", "Tuxedo", glass, true);
            SetHero(list, 8, CatLooksAsset.NameOf(CatLooksAsset.Reflection, FurChoice.Grey), "GreyTabby", "Grey", glass, true);

            // 내 털의 나머지 둘
            SetHero(list, 5, CatLooksAsset.NameOf(CatLooksAsset.Me, FurChoice.Tuxedo), "Tuxedo", "Tuxedo", Color.white, false);
            SetHero(list, 6, CatLooksAsset.NameOf(CatLooksAsset.Me, FurChoice.Grey), "GreyTabby", "Grey", Color.white, false);
            looks.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetHero(SerializedProperty list, int index, string cat, string fur, string paw, Color tint, bool isFlipped)
        {
            Set(list, index, cat, HeroPrefix + fur, paw, HeroCalm, HeroGlad, HeroCue, 0.00124f, 0.00124f);
            SerializedProperty look = list.GetArrayElementAtIndex(index);
            look.FindPropertyRelative("_tint").colorValue = tint;
            look.FindPropertyRelative("_isFlipped").boolValue = isFlipped;
        }

        private static void Set(SerializedProperty list, int index, string cat, string poses, string paw, Head calm, Head glad, Cue cue, float seatScale, float runScale)
        {
            SerializedProperty look = list.GetArrayElementAtIndex(index);
            look.FindPropertyRelative("_cat").stringValue = cat;
            look.FindPropertyRelative("_poses").objectReferenceValue = PoolArtBuilder.Load<CatPoseSet>(PoolPaths.CatPoses + poses + ".asset");
            look.FindPropertyRelative("_runBack").objectReferenceValue = PoolArtBuilder.Load<CatRunBackSet>(PoolPaths.CatRunBacks + poses + ".asset");
            look.FindPropertyRelative("_actions").objectReferenceValue = PoolArtBuilder.Load<CatActionSet>(PoolPaths.CatActions + poses + ".asset");
            look.FindPropertyRelative("_leg").objectReferenceValue = PoolArtBuilder.Art("Paws", "Paw_Leg" + paw);
            look.FindPropertyRelative("_palm").objectReferenceValue = PoolArtBuilder.Art("Paws", "Paw_Palm" + paw);
            look.FindPropertyRelative("_tail").objectReferenceValue = PoolArtBuilder.Art("Paws", "Paw_Tail" + paw);
            look.FindPropertyRelative("_reach").objectReferenceValue = PoolArtBuilder.Art("Paws", "Paw_Reach" + paw);
            look.FindPropertyRelative("_push").objectReferenceValue = PoolArtBuilder.Art("Paws", "Paw_Push" + paw);
            look.FindPropertyRelative("_bust").objectReferenceValue = PoolArtBuilder.Art(PoolArtBuilder.BustGroup, "Bust_" + paw);
            look.FindPropertyRelative("_gladBust").objectReferenceValue = PoolArtBuilder.Art(PoolArtBuilder.BustGroup, "Bust_" + paw + "Glad");
            look.FindPropertyRelative("_tint").colorValue = Color.white;
            look.FindPropertyRelative("_isFlipped").boolValue = false;
            look.FindPropertyRelative("_seatScale").floatValue = seatScale;
            look.FindPropertyRelative("_runScale").floatValue = runScale;
            cue.Write(look);
            calm.Write(look.FindPropertyRelative("_calm"));
            glad.Write(look.FindPropertyRelative("_glad"));
        }

        private static void Fill(SerializedProperty list, Object[] items)
        {
            list.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        /// <summary>치는 자세 한 줄: ShoveBack 과 ShoveSide 의 앞발의 한가운데, Stand 의 오른쪽 어깨, 턱까지의 고개.</summary>
        private sealed class Cue
        {
            private readonly Vector2 _back;
            private readonly Vector2 _side;
            private readonly Vector2 _shoulder;
            private readonly Head _chin;

            public Cue(Vector2 back, Vector2 side, Vector2 shoulder, Head chin)
            {
                _back = back;
                _side = side;
                _shoulder = shoulder;
                _chin = chin;
            }

            public void Write(SerializedProperty look)
            {
                look.FindPropertyRelative("_backPaw").vector2Value = _back;
                look.FindPropertyRelative("_sidePaw").vector2Value = _side;
                look.FindPropertyRelative("_shoulder").vector2Value = _shoulder;
                _chin.Write(look.FindPropertyRelative("_chin"));
            }
        }

        /// <summary>윗몸의 자리 한 줄: 한가운데, 잘리는 줄, 보이는 폭의 반, 귀 끝, 외곽의 점들 (x, y 를 번갈아).</summary>
        private sealed class Head
        {
            private readonly float _middle;
            private readonly float _cut;
            private readonly float _half;
            private readonly float _top;
            private readonly float[] _outline;

            public Head(float middle, float cut, float half, float top, params float[] outline)
            {
                _middle = middle;
                _cut = cut;
                _half = half;
                _top = top;
                _outline = outline;
            }

            public void Write(SerializedProperty head)
            {
                head.FindPropertyRelative("_middle").floatValue = _middle;
                head.FindPropertyRelative("_cut").floatValue = _cut;
                head.FindPropertyRelative("_half").floatValue = _half;
                head.FindPropertyRelative("_top").floatValue = _top;
                SerializedProperty corners = head.FindPropertyRelative("_outline");
                corners.arraySize = _outline.Length / 2;
                for (int i = 0; i < corners.arraySize; i++) corners.GetArrayElementAtIndex(i).vector2Value = new Vector2(_outline[i * 2], _outline[i * 2 + 1]);
            }
        }
    }
}
