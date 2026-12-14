using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 동작 버튼의 아이콘 (M10d S2, 설계 2.6 의 첫 판 열한 가지 + 입질 당기기). 할 일의 그림을 코드로 그려 한 장(ATL_ActionIcons.png)에 붙인다.
    /// 추상 기호(A/X)는 쓰지 않는다. 겉선은 HUD 의 갈색 테와 같고 속은 파스텔이다. 같은 스타일이면 같은 바이트다 (두 번 돌려도 같다).
    /// 그림 하나가 여러 종류를 맡는다 (KindIcon 의 표). 할 일이 없을 때(None)는 발바닥을 버튼이 흐리게 칠한다.
    /// </summary>
    internal static partial class UiKit
    {
        internal const string ActionSheetPath = Folder + "/ATL_ActionIcons.png";

        internal const string ActionPaw = "SPR_Action_Paw";
        internal const string ActionTalk = "SPR_Action_Talk";
        internal const string ActionHoe = "SPR_Action_Hoe";
        internal const string ActionSprout = "SPR_Action_Sprout";
        internal const string ActionWater = "SPR_Action_Water";
        internal const string ActionBasket = "SPR_Action_Basket";
        internal const string ActionRod = "SPR_Action_Rod";
        internal const string ActionRodBite = "SPR_Action_RodBite";
        internal const string ActionMoon = "SPR_Action_Moon";
        internal const string ActionHeart = "SPR_Action_Heart";
        internal const string ActionBite = "SPR_Action_Bite";
        internal const string ActionArrows = "SPR_Action_Arrows";

        /// <summary>아이콘 그림의 한 변 (px). 버튼에서 줄여 쓴다 (가장 큰 폰 3배 화면에서도 늘리지 않는 크기).</summary>
        internal const int ActionIconSize = 120;

        // 겉선의 굵기 (px).
        private const float IconOutline = 6f;

        // 파스텔 속 색들.
        private static readonly Color32 s_bubble = new Color32(255, 252, 244, 255);
        private static readonly Color32 s_wood = new Color32(214, 160, 104, 255);
        private static readonly Color32 s_metal = new Color32(176, 192, 204, 255);
        private static readonly Color32 s_leaf = new Color32(140, 204, 120, 255);
        private static readonly Color32 s_soil = new Color32(196, 146, 104, 255);
        private static readonly Color32 s_waterCan = new Color32(150, 202, 240, 255);
        private static readonly Color32 s_wicker = new Color32(236, 190, 124, 255);
        private static readonly Color32 s_fruit = new Color32(240, 124, 112, 255);
        private static readonly Color32 s_bobberRed = new Color32(238, 112, 112, 255);
        private static readonly Color32 s_moon = new Color32(255, 222, 128, 255);
        private static readonly Color32 s_heart = new Color32(246, 150, 172, 255);
        private static readonly Color32 s_bun = new Color32(250, 216, 156, 255);
        private static readonly Color32 s_mint = new Color32(160, 222, 196, 255);

        /// <summary>종류마다의 아이콘 이름 (ActionKind 의 값이 칸 번호). 할 일이 없을 때(None)는 발바닥이다.</summary>
        internal static string KindIcon(ActionKind kind)
        {
            switch (kind)
            {
                case ActionKind.Talk:
                    return ActionTalk;
                case ActionKind.Sleep:
                    return ActionMoon;
                case ActionKind.Animal:
                case ActionKind.Pet:
                    return ActionHeart;
                case ActionKind.Collect:
                case ActionKind.Harvest:
                case ActionKind.Forage:
                    return ActionBasket;
                case ActionKind.Till:
                    return ActionHoe;
                case ActionKind.Plant:
                    return ActionSprout;
                case ActionKind.Water:
                    return ActionWater;
                case ActionKind.Cast:
                case ActionKind.Reel:
                    return ActionRod;
                case ActionKind.ReelBite:
                    return ActionRodBite;
                case ActionKind.Eat:
                    return ActionBite;
                case ActionKind.Place:
                case ActionKind.Take:
                    return ActionArrows;
                default:
                    return ActionPaw;
            }
        }

        /// <summary>아이콘 시트를 그려 들여온다. 씬보다 먼저 부른다.</summary>
        internal static void BuildActionIcons(UiStyle style)
        {
            EnsureFolderForIcons();
            Color32 line = style.Line;
            Color32 paw = style.Text;
            var pieces = new List<Piece>
            {
                Icon(ActionPaw, p => PawIcon(p, paw)),
                Icon(ActionTalk, p => TalkIcon(p, line)),
                Icon(ActionHoe, p => HoeIcon(p, line)),
                Icon(ActionSprout, p => SproutIcon(p, line)),
                Icon(ActionWater, p => WaterIcon(p, line)),
                Icon(ActionBasket, p => BasketIcon(p, line)),
                Icon(ActionRod, p => RodIcon(p, line, false)),
                Icon(ActionRodBite, p => RodIcon(p, line, true)),
                Icon(ActionMoon, p => MoonIcon(p, line)),
                Icon(ActionHeart, p => HeartIcon(p, line)),
                Icon(ActionBite, p => BiteIcon(p, line)),
                Icon(ActionArrows, p => ArrowsIcon(p, line)),
            };
            BuildSheet(ActionSheetPath, pieces);
        }

        /// <summary>아이콘 시트의 스프라이트 하나. 없으면 던진다 (BuildActionIcons 를 먼저 부른다).</summary>
        internal static Sprite LoadActionIcon(string name)
        {
            return LoadFrom(ActionSheetPath, name);
        }

        private static void EnsureFolderForIcons()
        {
            EditorAssetUtil.EnsureFolder(Folder);
        }

        private static Piece Icon(string name, Func<Vector2, Color32> sample)
        {
            return new Piece(name, ActionIconSize, ActionIconSize, Paint(ActionIconSize, ActionIconSize, sample), Vector4.zero);
        }

        // ---- 아이콘마다의 그림. 좌표는 그림의 px (원점 왼쪽 아래, 한 변 ActionIconSize). 뒤에 그린 층이 위다.

        private static Color32 PawIcon(Vector2 p, Color32 fill)
        {
            // 큰 볼록살 하나와 발가락 넷 (밭 발자국과 같은 비율).
            float d = Ellipse(p, new Vector2(60f, 44f), 30f, 25f, 0f);
            d = Mathf.Min(d, Ellipse(p, new Vector2(24f, 76f), 13f, 16f, 0f));
            d = Mathf.Min(d, Ellipse(p, new Vector2(45f, 96f), 13f, 16f, 0f));
            d = Mathf.Min(d, Ellipse(p, new Vector2(75f, 96f), 13f, 16f, 0f));
            d = Mathf.Min(d, Ellipse(p, new Vector2(96f, 76f), 13f, 16f, 0f));
            return d <= 0f ? fill : default;
        }

        private static Color32 TalkIcon(Vector2 p, Color32 line)
        {
            // 둥근 말풍선과 왼쪽 아래 꼬리, 속의 점 셋.
            float bubble = RoundedBoxDistance(p - new Vector2(60f, 68f), new Vector2(48f, 34f), 18f);
            float tail = Triangle(p, new Vector2(26f, 14f), new Vector2(58f, 40f), new Vector2(34f, 44f));
            Color32 color = Layer(default, Mathf.Min(bubble, tail), s_bubble, line);
            for (int i = 0; i < 3; i++)
            {
                if (Vector2.Distance(p, new Vector2(38f + i * 22f, 68f)) <= 7f)
                {
                    return line;
                }
            }

            return color;
        }

        private static Color32 HoeIcon(Vector2 p, Color32 line)
        {
            // 나무 자루가 왼쪽 아래에서 오른쪽 위로, 끝에 쇠 날이 아래로 꺾인다.
            Color32 color = Layer(default, Capsule(p, new Vector2(20f, 16f), new Vector2(74f, 96f), 10f), s_wood, line);
            float blade = RoundedBoxDistance(Rotate(p - new Vector2(92f, 80f), -26.6f), new Vector2(15f, 24f), 6f);
            return Layer(color, blade, s_metal, line);
        }

        private static Color32 SproutIcon(Vector2 p, Color32 line)
        {
            // 흙 둔덕 위의 줄기와 잎 둘.
            Color32 color = Layer(default, Ellipse(p, new Vector2(60f, 18f), 40f, 14f, 0f), s_soil, line);
            color = Layer(color, Capsule(p, new Vector2(60f, 24f), new Vector2(60f, 66f), 9f), s_leaf, line);
            color = Layer(color, Ellipse(p, new Vector2(38f, 74f), 24f, 13f, 30f), s_leaf, line);
            return Layer(color, Ellipse(p, new Vector2(82f, 80f), 26f, 14f, -30f), s_leaf, line);
        }

        private static Color32 WaterIcon(Vector2 p, Color32 line)
        {
            // 손잡이 고리, 몸통, 오른쪽 위로 뻗은 주둥이, 떨어지는 물방울.
            float handle = Mathf.Abs(Vector2.Distance(p, new Vector2(46f, 74f)) - 18f) - 8f;
            Color32 color = p.y >= 66f ? Layer(default, handle, s_waterCan, line) : default;
            float body = RoundedBoxDistance(p - new Vector2(50f, 48f), new Vector2(32f, 28f), 10f);
            float spout = Capsule(p, new Vector2(74f, 56f), new Vector2(100f, 84f), 10f);
            color = Layer(color, Mathf.Min(body, spout), s_waterCan, line);
            float drop = Mathf.Min(
                Vector2.Distance(p, new Vector2(108f, 62f)) - 9f,
                Vector2.Distance(p, new Vector2(100f, 40f)) - 8f);
            return Layer(color, drop, s_waterCan, line);
        }

        private static Color32 BasketIcon(Vector2 p, Color32 line)
        {
            // 손잡이(반원 띠), 바구니에 든 열매, 짠 바구니 몸통과 가운데 줄.
            float handleRing = Mathf.Abs(Vector2.Distance(p, new Vector2(60f, 58f)) - 34f) - 5f;
            Color32 color = p.y >= 58f ? Layer(default, handleRing, s_wicker, line) : default;
            color = Layer(color, Vector2.Distance(p, new Vector2(48f, 66f)) - 17f, s_fruit, line);
            color = Layer(color, Vector2.Distance(p, new Vector2(74f, 64f)) - 14f, s_leaf, line);
            float body = RoundedBoxDistance(p - new Vector2(60f, 38f), new Vector2(46f, 26f), 12f);
            color = Layer(color, body, s_wicker, line);
            if (body <= 0f && Mathf.Abs(p.y - 38f) <= IconOutline * 0.5f)
            {
                return line;
            }

            return color;
        }

        private static Color32 RodIcon(Vector2 p, Color32 line, bool isBiting)
        {
            // 왼쪽 아래에서 오른쪽 위로 뻗은 낚싯대와 감개. 입질이면 찌 대신 빨간 느낌표.
            Color32 color = Layer(default, Capsule(p, new Vector2(16f, 16f), new Vector2(80f, 104f), 9f), s_wood, line);
            color = Layer(color, Vector2.Distance(p, new Vector2(32f, 34f)) - 10f, s_metal, line);
            if (isBiting)
            {
                float bar = Capsule(p, new Vector2(100f, 98f), new Vector2(100f, 58f), 8f);
                float dot = Vector2.Distance(p, new Vector2(100f, 38f)) - 9f;
                return Layer(color, Mathf.Min(bar, dot), s_bobberRed, line);
            }

            if (Capsule(p, new Vector2(80f, 104f), new Vector2(98f, 54f), 1.5f) <= 0f)
            {
                return line;
            }

            float bobber = Vector2.Distance(p, new Vector2(98f, 44f)) - 13f;
            return Layer(color, bobber, p.y >= 44f ? s_bobberRed : s_bubble, line);
        }

        private static Color32 MoonIcon(Vector2 p, Color32 line)
        {
            // 초승달: 큰 동그라미에서 오른쪽 위의 동그라미를 뺀다. 작은 별 하나.
            float moon = Mathf.Max(Vector2.Distance(p, new Vector2(56f, 58f)) - 44f, -(Vector2.Distance(p, new Vector2(84f, 78f)) - 36f));
            return Layer(default, moon, s_moon, line);
        }

        private static Color32 HeartIcon(Vector2 p, Color32 line)
        {
            float lobes = Mathf.Min(Vector2.Distance(p, new Vector2(40f, 78f)) - 26f, Vector2.Distance(p, new Vector2(80f, 78f)) - 26f);
            float point = Triangle(p, new Vector2(60f, 12f), new Vector2(104f, 78f), new Vector2(16f, 78f));
            return Layer(default, Mathf.Min(lobes, point), s_heart, line);
        }

        private static Color32 BiteIcon(Vector2 p, Color32 line)
        {
            // 둥근 빵에서 오른쪽 위를 한 입 베어 낸 자리 (작은 동그라미 셋을 뺀다).
            float bun = Vector2.Distance(p, new Vector2(56f, 54f)) - 44f;
            float bite = Mathf.Min(
                Mathf.Min(Vector2.Distance(p, new Vector2(94f, 88f)) - 16f, Vector2.Distance(p, new Vector2(76f, 102f)) - 14f),
                Vector2.Distance(p, new Vector2(104f, 66f)) - 14f);
            return Layer(default, Mathf.Max(bun, -bite), s_bun, line);
        }

        private static Color32 ArrowsIcon(Vector2 p, Color32 line)
        {
            // 왼쪽은 내려놓기(아래), 오른쪽은 거두기(위).
            float down = Mathf.Min(
                Capsule(p, new Vector2(38f, 104f), new Vector2(38f, 52f), 11f),
                Triangle(p, new Vector2(38f, 14f), new Vector2(62f, 50f), new Vector2(14f, 50f)));
            float up = Mathf.Min(
                Capsule(p, new Vector2(82f, 16f), new Vector2(82f, 68f), 11f),
                Triangle(p, new Vector2(82f, 106f), new Vector2(58f, 70f), new Vector2(106f, 70f)));
            return Layer(default, Mathf.Min(down, up), s_mint, line);
        }

        // ---- 거리 함수 (안이 음수)

        // 아래 층(under) 위에 모양 하나를 얹는다: 안쪽 IconOutline 만큼은 겉선, 그 안은 속 색.
        private static Color32 Layer(Color32 under, float distance, Color32 fill, Color32 line)
        {
            if (distance > 0f)
            {
                return under;
            }

            return distance > -IconOutline ? line : fill;
        }

        private static float Capsule(Vector2 p, Vector2 a, Vector2 b, float radius)
        {
            return SegmentDistance(p, a, b) - radius;
        }

        // 기울인 타원까지의 대략의 거리 (가장자리 근처에서 정확하다).
        private static float Ellipse(Vector2 p, Vector2 center, float radiusX, float radiusY, float degrees)
        {
            Vector2 q = Rotate(p - center, -degrees);
            float k = Mathf.Sqrt(q.x * q.x / (radiusX * radiusX) + q.y * q.y / (radiusY * radiusY));
            return (k - 1f) * Mathf.Min(radiusX, radiusY);
        }

        // 반시계 방향 세 꼭짓점의 삼각형까지의 거리 (안은 정확, 밖은 대략).
        private static float Triangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            return -Mathf.Min(Mathf.Min(EdgeDistance(p, a, b), EdgeDistance(p, b, c)), EdgeDistance(p, c, a));
        }

        private static Vector2 Rotate(Vector2 v, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
        }
    }
}
