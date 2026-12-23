using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 동작 버튼의 아이콘 (M10d S2, 설계 2.6 의 첫 판 열한 가지 + 입질 당기기). 할 일의 그림을 코드로 그려 한 장(ATL_ActionIcons.png)에 붙인다.
    /// 추상 기호(A/X)는 쓰지 않는다. 겉선은 HUD 의 갈색 테와 같고 속은 파스텔이다. 같은 스타일이면 같은 바이트다 (두 번 돌려도 같다).
    /// 그림 하나가 여러 종류를 맡는다 (KindIcon 의 표). 할 일이 없을 때(None)는 따뜻한 베이지 발바닥이고, 출하는 상자와 화살표다 (M10d R2).
    /// 열기(시설)는 돋보기, 내려놓기는 아래 화살표, 거두기는 위 화살표다 (M10d R3: 문은 "나가기"로, 두 화살표는 어느 쪽인지 안 읽혔다).
    /// 애완동물의 하트가 집에 두기면 하트가 든 집, 데려가기면 발바닥과 앞으로 가는 화살표다 (M11b S18: 누르기 전에 무슨 일인지 갈린다).
    /// 공방의 설비에 넣기는 둥근 단지와 그 안으로 들어가는 화살표다 (M11b: 출하의 네모 상자와 실루엣이 다르다. 무엇을 넣는지는 설비가 보인다).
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
        internal const string ActionArrowDown = "SPR_Action_ArrowDown";
        internal const string ActionArrowUp = "SPR_Action_ArrowUp";
        internal const string ActionPawEmpty = "SPR_Action_PawEmpty";
        internal const string ActionShip = "SPR_Action_Ship";
        internal const string ActionLook = "SPR_Action_Look";
        internal const string ActionPot = "SPR_Action_Pot";
        internal const string ActionHome = "SPR_Action_Home";
        internal const string ActionFollow = "SPR_Action_Follow";
        internal const string ActionBowl = "SPR_Action_Bowl";

        /// <summary>아이콘 그림의 한 변 (px). 버튼에서 줄여 쓴다 (가장 큰 폰 3배 화면에서도 늘리지 않는 크기).</summary>
        internal const int ActionIconSize = 120;

        // 겉선의 굵기 (px).
        private const float IconOutline = 6f;

        // 호미 날의 기울기 (도, 시계 방향): 가방 그림처럼 거의 곧게 늘어지되 끝이 조금 바깥을 본다.
        private const float HoeBladeTiltDegrees = 14f;

        // 초승달을 이루는 동그라미들: 원호 위의 수, 원호의 시작·끝 각(도, 왼쪽으로 열린 C 를 오른쪽으로 돌린 모양), 끝과 가운데의 반지름 (px).
        private const int MoonSamples = 64;
        private const float MoonStartDegrees = 60f;
        private const float MoonEndDegrees = 290f;
        private const float MoonTipRadius = 6f;
        private const float MoonMiddleRadius = 21f;

        // 파스텔 속 색들.
        private static readonly Color32 s_bubble = new Color32(255, 252, 244, 255);
        private static readonly Color32 s_wood = new Color32(214, 160, 104, 255);
        private static readonly Color32 s_metal = new Color32(176, 192, 204, 255);
        private static readonly Color32 s_leaf = new Color32(140, 204, 120, 255);
        private static readonly Color32 s_soil = new Color32(196, 146, 104, 255);
        // 물뿌리개는 파스텔 하늘색 (M10d R3: 짙은 청록 둥근 몸은 플라스크로 읽혔다).
        private static readonly Color32 s_waterCan = new Color32(168, 214, 240, 255);
        private static readonly Color32 s_waterDrop = new Color32(112, 178, 224, 255);

        // 할 일이 없을 때의 발바닥: 따뜻한 베이지 (회색으로 보이지 않게, M10d R2).
        private static readonly Color32 s_pawEmpty = new Color32(226, 204, 172, 255);
        private static readonly Color32 s_wicker = new Color32(236, 190, 124, 255);
        private static readonly Color32 s_fruit = new Color32(240, 124, 112, 255);
        // 찌와 입질 느낌표의 빨강. 다른 파스텔과 맞게 채도를 조금 낮췄다 (M10d R3).
        private static readonly Color32 s_bobberRed = new Color32(226, 128, 120, 255);
        private static readonly Color32 s_glass = new Color32(214, 238, 248, 255);
        private static readonly Color32 s_moon = new Color32(255, 222, 128, 255);
        private static readonly Color32 s_heart = new Color32(246, 150, 172, 255);
        private static readonly Color32 s_bowl = new Color32(150, 198, 236, 255);
        private static readonly Color32 s_bowlShade = new Color32(112, 164, 212, 255);
        private static readonly Color32 s_bowlInside = new Color32(236, 246, 252, 255);
        private static readonly Color32 s_bun = new Color32(250, 216, 156, 255);
        private static readonly Color32 s_mint = new Color32(160, 222, 196, 255);
        private static readonly Color32 s_clay = new Color32(232, 168, 140, 255);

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
                case ActionKind.PickSeed:
                    // 씨앗 고르기는 버튼이 그 씨앗의 그림으로 바꿔 그린다. 이것은 무슨 씨앗인지 모를 때의 그림이다 (고르면 심기다).
                    return ActionSprout;
                case ActionKind.Water:
                    return ActionWater;
                case ActionKind.Cast:
                case ActionKind.Reel:
                case ActionKind.HoldRod:
                    // 낚싯대 들기는 버튼이 가방의 낚싯대 그림으로 바꿔 그린다.
                    return ActionRod;
                case ActionKind.ReelBite:
                    return ActionRodBite;
                case ActionKind.Eat:
                    return ActionBite;
                case ActionKind.Ship:
                    return ActionShip;
                case ActionKind.Open:
                    return ActionLook;
                case ActionKind.None:
                    return ActionPawEmpty;
                case ActionKind.Place:
                    return ActionArrowDown;
                case ActionKind.Take:
                    return ActionArrowUp;
                case ActionKind.Load:
                case ActionKind.Turn:
                    // 돌아서기는 넣기의 그림을 옅게 쓴다 (돌아서면 넣기다).
                    return ActionPot;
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
                Icon(ActionArrowDown, p => ArrowIcon(p, line, false)),
                Icon(ActionArrowUp, p => ArrowIcon(p, line, true)),
                Icon(ActionPawEmpty, p => PawIcon(p, s_pawEmpty)),
                Icon(ActionShip, p => ShipIcon(p, line)),
                Icon(ActionLook, p => LookIcon(p, line)),
                Icon(ActionPot, p => PotIcon(p, line)),
                Icon(ActionHome, p => HomeIcon(p, line)),
                Icon(ActionFollow, p => FollowIcon(p, line)),
                Icon(ActionBowl, p => BowlIcon(p, line)),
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
            float tail = RoundTriangle(p, new Vector2(26f, 14f), new Vector2(58f, 40f), new Vector2(34f, 44f), 3f);
            Color32 color = Layer(default, SmoothMin(bubble, tail, 6f), s_bubble, line);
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
            // 가방의 호미 그림과 같은 실루엣 (M10d R3): 나무 자루가 왼쪽 아래에서 오른쪽 위로 뻗고, 자루 끝의 쇠 고리에서 넓적한 날이
            // 거의 곧게 아래로 늘어진다 (자루와 직각이 아니다). 날의 끝은 둥글다.
            var foot = new Vector2(20f, 12f);
            var top = new Vector2(64f, 100f);
            Color32 color = Layer(default, Capsule(p, foot, top, 8f), s_wood, line);
            var bladeCenter = new Vector2(80f, 76f);
            float blade = RoundedBoxDistance(Rotate(p - bladeCenter, HoeBladeTiltDegrees), new Vector2(14f, 24f), 6f);
            color = Layer(color, blade, s_metal, line);
            return Layer(color, Vector2.Distance(p, top) - 11f, s_metal, line);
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
            // 가방의 물뿌리개 그림과 같은 실루엣 (M10d R3): 옆으로 누운 넓은 몸통, 위에 걸친 손잡이 고리, 몸통 왼쪽에서 왼쪽 위로 뻗은 주둥이와
            // 그 끝의 넓은 살수구, 떨어지는 방울 둘. 모든 겉선이 갈색이다.
            var handleCenter = new Vector2(83f, 66f);
            float handle = Mathf.Abs(Vector2.Distance(p, handleCenter) - 20f) - 8f;
            Color32 color = p.y >= handleCenter.y ? Layer(default, handle, s_waterCan, line) : default;
            float body = RoundedBoxDistance(p - new Vector2(81f, 38f), new Vector2(30f, 28f), 14f);
            var spoutFoot = new Vector2(57f, 34f);
            var spoutTip = new Vector2(29f, 74f);
            float spout = Capsule(p, spoutFoot, spoutTip, 9f);
            color = Layer(color, SmoothMin(body, spout, 5f), s_waterCan, line);
            Vector2 along = (spoutTip - spoutFoot).normalized;
            float roseDegrees = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
            float rose = RoundedBoxDistance(Rotate(p - (spoutTip + along * 6f), -roseDegrees), new Vector2(10f, 20f), 6f);
            color = Layer(color, rose, s_waterCan, line);
            // 물방울은 겉선 없이 칠한다. 겉선(IconOutline)이 안쪽으로 그려져 반지름 6 이하의 방울은 갈색 점(씨앗)으로 읽힌다.
            float drops = Mathf.Min(Vector2.Distance(p, new Vector2(14f, 46f)) - 7f, Vector2.Distance(p, new Vector2(30f, 38f)) - 6f);
            return Layer(color, drops, s_waterDrop, s_waterDrop);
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
            // 왼쪽 아래에서 오른쪽 위로 뻗은 낚싯대와 감개. 입질이면 찌 대신 빨간 느낌표 (겉선 안에 속이 보이게 굵다).
            Color32 color = Layer(default, Capsule(p, new Vector2(16f, 16f), new Vector2(76f, 104f), 9f), s_wood, line);
            color = Layer(color, Vector2.Distance(p, new Vector2(32f, 34f)) - 10f, s_metal, line);
            if (isBiting)
            {
                float bar = Capsule(p, new Vector2(100f, 100f), new Vector2(100f, 62f), 12f);
                float dot = Vector2.Distance(p, new Vector2(100f, 32f)) - 12f;
                return Layer(color, Mathf.Min(bar, dot), s_bobberRed, line);
            }

            // 줄은 겉선색으로 3 px 넘게 (작은 버튼에서도 끊기지 않는다).
            if (Capsule(p, new Vector2(76f, 104f), new Vector2(98f, 58f), 2f) <= 0f)
            {
                return line;
            }

            float bobber = Vector2.Distance(p, new Vector2(98f, 44f)) - 13f;
            return Layer(color, bobber, p.y >= 44f ? s_bobberRed : s_bubble, line);
        }

        private static Color32 MoonIcon(Vector2 p, Color32 line)
        {
            // 초승달: 둥근 원호를 따라 늘어놓은 동그라미들의 합. 가운데가 굵고 두 끝이 둥글게 가늘어진다 (뾰족한 끝이 없다).
            float moon = float.MaxValue;
            var center = new Vector2(62f, 60f);
            for (int i = 0; i <= MoonSamples; i++)
            {
                float u = i / (float)MoonSamples;
                float angle = Mathf.Lerp(MoonStartDegrees, MoonEndDegrees, u) * Mathf.Deg2Rad;
                var point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 30f;
                float radius = Mathf.Lerp(MoonTipRadius, MoonMiddleRadius, Mathf.Sin(u * Mathf.PI));
                moon = Mathf.Min(moon, Vector2.Distance(p, point) - radius);
            }

            return Layer(default, moon, s_moon, line);
        }

        private static Color32 HeartIcon(Vector2 p, Color32 line)
        {
            // 두 동그라미와 둥근 끝의 아래 꼭지를 부드럽게 합친다 (골에 이음새 선이 생기지 않는다).
            float lobes = SmoothMin(
                Vector2.Distance(p, new Vector2(40f, 76f)) - 26f, Vector2.Distance(p, new Vector2(80f, 76f)) - 26f, 8f);
            float point = RoundTriangle(p, new Vector2(60f, 14f), new Vector2(102f, 72f), new Vector2(18f, 72f), 6f);
            return Layer(default, SmoothMin(lobes, point, 6f), s_heart, line);
        }

        private static Color32 BowlIcon(Vector2 p, Color32 line)
        {
            // 빈 밥그릇 (M11c S22b): 삐친 애완동물의 머리 위 표시 (make_creatures.py 의 mark_sulk) 와 같은 그릇. 비스듬히 내려다본 밝은 속이 비어 있다.
            float cup = Mathf.Max(Ellipse(p, new Vector2(60f, 72f), 48f, 52f, 0f), p.y - 72f);
            float foot = RoundedBoxDistance(p - new Vector2(60f, 22f), new Vector2(24f, 9f), 4f);
            Color32 color = Layer(default, Mathf.Min(cup, foot), p.y < 44f ? s_bowlShade : s_bowl, line);
            return Layer(color, Ellipse(p, new Vector2(60f, 74f), 52f, 18f, 0f), s_bowlInside, line);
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

        private static Color32 ArrowIcon(Vector2 p, Color32 line, bool isUp)
        {
            // 내려놓기는 땅(흙 띠)으로 내려가는 화살표, 거두기는 땅에서 올라오는 화살표 (M10d R3: 두 화살표를 한 그림에 두면 어느 쪽인지 안 읽혔다).
            // 화살촉 끝이 둥글다.
            Color32 color = Layer(default, RoundedBoxDistance(p - new Vector2(60f, 13f), new Vector2(42f, 10f), 7f), s_soil, line);
            float arrow = isUp
                ? SmoothMin(
                    Capsule(p, new Vector2(60f, 30f), new Vector2(60f, 76f), 12f),
                    RoundTriangle(p, new Vector2(60f, 112f), new Vector2(28f, 72f), new Vector2(92f, 72f), 5f), 3f)
                : SmoothMin(
                    Capsule(p, new Vector2(60f, 104f), new Vector2(60f, 66f), 12f),
                    RoundTriangle(p, new Vector2(60f, 28f), new Vector2(92f, 68f), new Vector2(28f, 68f), 5f), 3f);
            return Layer(color, arrow, s_mint, line);
        }

        private static Color32 ShipIcon(Vector2 p, Color32 line)
        {
            // 출하: 나무 상자에 위에서 들어가는 화살표 (M10d R2, 출하 전용). 상자는 뚜껑 선과 판자 선 하나.
            float box = RoundedBoxDistance(p - new Vector2(60f, 34f), new Vector2(46f, 28f), 10f);
            Color32 color = Layer(default, box, s_wicker, line);
            if (box <= -IconOutline && (Mathf.Abs(p.y - 46f) <= IconOutline * 0.5f || Mathf.Abs(p.x - 60f) <= IconOutline * 0.5f && p.y < 46f))
            {
                color = line;
            }

            float arrow = SmoothMin(
                Capsule(p, new Vector2(60f, 106f), new Vector2(60f, 80f), 10f),
                RoundTriangle(p, new Vector2(60f, 52f), new Vector2(84f, 84f), new Vector2(36f, 84f), 5f), 3f);
            return Layer(color, arrow, s_mint, line);
        }

        private static Color32 LookIcon(Vector2 p, Color32 line)
        {
            // 열기(시설): 돋보기 (M10d R3: 문은 "나가기"로 읽혔다). 나무 자루가 오른쪽 아래로, 굵은 테 안에 옅은 유리.
            var lens = new Vector2(50f, 70f);
            Color32 color = Layer(default, Capsule(p, new Vector2(76f, 44f), new Vector2(104f, 14f), 10f), s_wood, line);
            color = Layer(color, Vector2.Distance(p, lens) - 38f, s_wicker, line);
            return Layer(color, Vector2.Distance(p, lens) - 26f, s_glass, line);
        }

        private static Color32 PotIcon(Vector2 p, Color32 line)
        {
            // 넣기: 양옆에 귀가 달린 둥근 단지에 위에서 들어가는 화살표 (M11b). 몸통은 둥글어 출하의 네모 상자와 다르게 읽힌다.
            // 아가리는 위에서 본 짙은 구멍이고 화살표의 끝이 그 안에 있다 (S16: 테 앞에 겹친 화살표는 단지 앞을 지나가는 것으로 읽혔다).
            Color32 color = Layer(default, Vector2.Distance(p, new Vector2(17f, 38f)) - 12f, s_clay, line);
            color = Layer(color, Vector2.Distance(p, new Vector2(103f, 38f)) - 12f, s_clay, line);
            color = Layer(color, Ellipse(p, new Vector2(60f, 32f), 43f, 30f, 0f), s_clay, line);
            var mouth = new Vector2(60f, 53f);
            color = Layer(color, Ellipse(p, mouth, 44f, 17f, 0f), s_clay, line);
            if (Ellipse(p, mouth, 31f, 8f, 0f) <= 0f)
            {
                color = line;
            }

            float arrow = SmoothMin(
                Capsule(p, new Vector2(60f, 110f), new Vector2(60f, 84f), 10f),
                RoundTriangle(p, new Vector2(60f, 48f), new Vector2(84f, 84f), new Vector2(36f, 84f), 5f), 3f);
            return Layer(color, arrow, s_mint, line);
        }

        private static Color32 HomeIcon(Vector2 p, Color32 line)
        {
            // 집에 두기: 세모 지붕의 작은 집과 그 안의 하트 (애완동물이 집에 머문다).
            Color32 color = Layer(default, RoundedBoxDistance(p - new Vector2(60f, 38f), new Vector2(38f, 32f), 8f), s_bubble, line);
            color = Layer(color, RoundTriangle(p, new Vector2(60f, 116f), new Vector2(112f, 60f), new Vector2(8f, 60f), 7f), s_clay, line);
            float lobes = SmoothMin(
                Vector2.Distance(p, new Vector2(49f, 42f)) - 12f, Vector2.Distance(p, new Vector2(71f, 42f)) - 12f, 4f);
            float point = RoundTriangle(p, new Vector2(60f, 14f), new Vector2(82f, 40f), new Vector2(38f, 40f), 3f);
            return SmoothMin(lobes, point, 3f) <= 0f ? s_heart : color;
        }

        private static Color32 FollowIcon(Vector2 p, Color32 line)
        {
            // 데려가기: 발바닥과 오른쪽 위로 가는 화살표 (같이 나선다). 발바닥은 하트와 같은 분홍이다.
            float paw = Ellipse(p, new Vector2(46f, 36f), 30f, 25f, 0f);
            paw = Mathf.Min(paw, Ellipse(p, new Vector2(13f, 66f), 12f, 15f, 0f));
            paw = Mathf.Min(paw, Ellipse(p, new Vector2(33f, 84f), 12f, 15f, 0f));
            paw = Mathf.Min(paw, Ellipse(p, new Vector2(59f, 84f), 12f, 15f, 0f));
            Color32 color = Layer(default, paw, s_heart, line);
            float arrow = SmoothMin(
                Capsule(p, new Vector2(72f, 62f), new Vector2(90f, 80f), 10f),
                RoundTriangle(p, new Vector2(114f, 104f), new Vector2(74f, 96f), new Vector2(106f, 64f), 5f), 3f);
            return Layer(color, arrow, s_mint, line);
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

        // 두 거리의 부드러운 합 (k 픽셀에 걸쳐 섞는다). 두 모양이 만나는 골에 겉선이 남지 않는다.
        private static float SmoothMin(float a, float b, float k)
        {
            float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
            return Mathf.Lerp(b, a, h) - k * h * (1f - h);
        }

        // 꼭짓점이 둥근 삼각형 (반지름 radius): 무게중심 쪽으로 radius 만큼 줄인 삼각형까지의 정확한 거리에서 radius 를 뺀다.
        private static float RoundTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c, float radius)
        {
            Vector2 centroid = (a + b + c) / 3f;
            a += (centroid - a).normalized * radius * 2f;
            b += (centroid - b).normalized * radius * 2f;
            c += (centroid - c).normalized * radius * 2f;
            float inside = Mathf.Min(Mathf.Min(EdgeDistance(p, a, b), EdgeDistance(p, b, c)), EdgeDistance(p, c, a));
            float distance = inside >= 0f
                ? -inside
                : Mathf.Min(Mathf.Min(SegmentDistance(p, a, b), SegmentDistance(p, b, c)), SegmentDistance(p, c, a));
            return distance - radius;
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

        private static Vector2 Rotate(Vector2 v, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
        }
    }
}
