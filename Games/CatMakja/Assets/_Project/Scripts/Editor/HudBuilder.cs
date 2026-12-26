using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.UI;
using CatGames.UI;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 경기 중의 화면(`UI_Hud`)을 만든다 (허브 §6.3). 길이는 기준 1080×1920 의 단위이고 어느 화면비에서도 다 들어간다.
    /// 누르는 구역은 화면 끝까지이고, 보이는 것은 전부 세이프에어리어 안에 선다.
    /// </summary>
    internal static class HudBuilder
    {
        internal const string CanvasName = "UI_Hud";
        internal const string StickZoneName = "StickZone";
        internal const string ShoveZoneName = "ShoveZone";
        internal const string SkipAreaName = "SkipArea";
        internal const string ItemButtonName = "ItemButton";
        internal const string StickHintName = "StickHint";
        private const string StickBaseName = "Base";
        private const string StickKnobName = "Knob";

        // 스틱을 끝까지 미는 거리. 폰에서 8–9 mm 다. 큰 화면에서는 ControlSizer 가 줄인다.
        private const float StickRadius = 150f;
        internal const string ShoveArtName = "ShoveArt";

        private const float BadgeFont = 52f;
        private const float SmallFont = 42f;
        private const float ClockFont = 84f;
        private const float HundredthFont = 56f;
        private const float BannerFont = 150f;
        private const float HintFont = 54f;
        private const float CalloutFont = 110f;
        private const float CalloutTextHeight = 124f;
        private const float CalloutBehindAlpha = 0.4f;
        private const float VerdictFont = 92f;
        private const float ChaseFont = 76f;
        private const float BurstTextShare = 0.54f;

        // 시계 숫자의 밑줄. 두 크기의 숫자가 같은 줄에 선다.
        private const float ClockBaseline = -24f;
        private const float ClockSplit = 14f;
        private const float NumberBox = 110f;

        private const float ScoreWidth = 284f;

        // 띠의 모서리: 낮은 띠라 패널의 둥근 모서리를 이만큼 줄여 쓴다
        private const float StripCorner = 2f;
        private const float ScoreGap = 10f;
        private const float BarWidth = 44f;
        private const float BarHeight = 790f;
        private const float BarPadding = 10f;
        private const float MarkerAside = 60f;

        // 화면 밖의 깃발 고양이를 가리키는 화살. 위의 것은 기록의 띠 아래, 아래의 것은 두 엄지의 위다.
        private const float PointerTop = -300f;
        private const float PointerBottom = 560f;

        // 중계 자막: 기록의 띠에 붙어 서고, 왼쪽의 막대와 표식을 비켜 선다. 두 줄이 딱 들어가는 높이다: 위에서 들어오는 고양이를 덜 가린다.
        private const float CaptionFont = 42f;
        private const float CaptionMinFont = 40f;
        private static readonly Vector2 CaptionPosition = new Vector2(70f, -272f);
        private static readonly Vector2 CaptionSize = new Vector2(900f, 112f);

        // 쉬는 턴 (M2 S7b): 역할 딱지의 자리의 띠, 화면 아래의 한 줄
        private const float RestNoteY = 330f;
        private static readonly Vector2 RestBadgeSize = new Vector2(240f, 84f);
        private static readonly Vector2 RestNoteSize = new Vector2(820f, 84f);
        private static readonly Vector2 RestPadding = new Vector2(48f, 16f);
        private static readonly Color CaptionFill = new Color32(UiPalette.Ink.r, UiPalette.Ink.g, UiPalette.Ink.b, 214);
        private static readonly Vector2 CaptionPadding = new Vector2(46f, 8f);
        private const float CaptionBehindAlpha = 0.5f;

        // 글자의 짙은 테두리: 같은 글을 여러 쪽으로 이만큼 비켜 깐다
        internal const int CaptionRimSides = 4;
        private const float CaptionRim = 4f;
        private const float ButtonBehindAlpha = 0.4f;
        private const float PointerBaseline = -18f;
        private const float PointerBelowShow = 0.02f;
        private const float PointerBelowHide = 0.06f;

        internal static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        internal static readonly Vector2 Top = new Vector2(0.5f, 1f);
        internal static readonly Vector2 TopRight = new Vector2(1f, 1f);
        private static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

        // 가운데 알림의 자리: 깃발 고양이의 깃발 끝(화면 높이의 53 %)과 막는 턴의 내 고양이의 발(66 %) 사이의 띠다. 딱지는 그 띠에 드는 크기다.
        // 전에는 66 % 에 600×380 이라 막는 턴의 내 고양이를 덮었다.
        private static readonly Vector2 Between = new Vector2(0.5f, 0.595f);
        private static readonly Vector2 CalloutSize = new Vector2(500f, 270f);
        private static readonly Vector2 CountSize = new Vector2(240f, 150f);
        private static readonly Vector2 Lower = new Vector2(0.5f, 0.25f);

        // 허브 §6.1 의 두 구역 (오른손 배치). 왼손 배치는 MatchControls 가 뒤집는다.
        private static readonly Vector2 StickZoneMax = new Vector2(0.55f, 0.45f);
        private static readonly Vector2 ShoveZoneMin = new Vector2(0.55f, 0f);
        private static readonly Vector2 ShoveZoneMax = new Vector2(1f, 0.4f);

        internal static readonly Vector2 StickHintPosition = new Vector2(250f, 280f);
        private static readonly Vector2 StickSize = new Vector2(320f, 320f);
        private static readonly Vector2 KnobSize = new Vector2(150f, 150f);
        internal static readonly Vector2 ShovePosition = new Vector2(-200f, 240f);
        private static readonly Vector2 ShoveSize = new Vector2(256f, 269f);
        private static readonly Vector2 RingSize = new Vector2(320f, 320f);

        // 소품 단추는 밀치기 단추의 왼쪽 아래다 (64 pt): 엄지가 도는 호 위이고, 고양이가 막 들어오는 맨 아래의 띠만 덮는다.
        // 올리면 작은 폰에서 결과 카드의 단추 밑에 깔려, 누르던 엄지가 타이틀로 나간다 (LayoutTests).
        private static readonly Vector2 ItemPosition = new Vector2(-452f, 124f);
        private static readonly Vector2 ItemSize = new Vector2(204f, 216f);
        private static readonly Vector2 ItemIconSize = new Vector2(124f, 124f);
        private static readonly Vector2 DotSize = new Vector2(40f, 40f);

        /// <summary>열린 씬에 HUD 를 놓는다. skipArea 는 카드와 카메라 훑기를 눌러 넘기는 판이다 (조작 구역의 뒤라 미리 얹은 엄지는 막지 않는다).</summary>
        public static RectTransform Build(out Button skipArea)
        {
            RectTransform canvas = SceneKit.CreateCanvas(CanvasName, 0, true);
            skipArea = CreateSkipArea(canvas);
            MatchControls controls = BuildControls(canvas, out Image hint, out RectTransform shoveArt, out TouchButton item);

            var hud = new SerializedObject(canvas.gameObject.AddComponent<MatchHud>());
            SceneKit.SetObject(hud, "_whole", canvas.gameObject.AddComponent<CanvasGroup>());
            CanvasGroup runBadge = Badge(canvas, "RunBadge", "SPR_RoleBadge_Run", MakjaStrings.HudRun);
            CanvasGroup blockBadge = Badge(canvas, "BlockBadge", "SPR_RoleBadge_Block", MakjaStrings.HudBlock);
            CanvasGroup restBadge = Group(RestBadge(canvas), 0f);
            SceneKit.SetObject(hud, "_runBadge", runBadge);
            SceneKit.SetObject(hud, "_blockBadge", blockBadge);
            SceneKit.SetObject(hud, "_restBadge", restBadge);

            Image halfStrip = Strip(canvas, "Half", TopLeft, new Vector2(134f, -178f), new Vector2(200f, 68f));
            SceneKit.SetObject(hud, "_firstHalf", HalfLabel(halfStrip, "First", MakjaStrings.HudFirstHalf));
            SceneKit.SetObject(hud, "_secondHalf", HalfLabel(halfStrip, "Second", MakjaStrings.HudSecondHalf));

            Image clock = BuildClock(canvas, hud);
            RectTransform scores = BuildScores(canvas, hud);
            Button pause = SceneKit.CreateImageButton(
                canvas, "PauseButton", "SPR_PauseButton_Normal", "SPR_PauseButton_Pressed", TopRight, new Vector2(-98f, -88f), new Vector2(150f, 158f));
            SceneKit.AddSound(pause, SoundId.UiTap);
            SceneKit.SetObject(hud, "_pauseButton", pause);

            RectTransform bar = BuildBar(canvas, hud);
            RectTransform above = BuildPointer(canvas, "PointerAbove", true);
            RectTransform below = BuildPointer(canvas, "PointerBelow", false);
            BuildHazardPointer(canvas);
            RectTransform caption = BuildCaption(canvas);
            RectTransform middle = BuildMiddle(canvas, hud);
            RectTransform verdicts = BuildVerdicts(canvas, hud);
            RectTransform restNotes = BuildRestNotes(canvas, hud);
            SceneKit.Find(hud, "_clockColor").colorValue = UiPalette.Ink;
            SceneKit.Find(hud, "_rushColor").colorValue = UiPalette.Rush;
            SceneKit.SetObjects(hud, "_matchOnly", new Object[] { Group(halfStrip), Group(clock), Group(scores), Group(bar) });
            hud.ApplyModifiedPropertiesWithoutUndo();

            SceneKit.Fit(
                canvas, hint, shoveArt, item, runBadge, blockBadge, halfStrip, clock, scores, pause, bar, above, below, caption, middle, verdicts, restBadge, restNotes);
            var fitted = new SerializedObject(controls);
            SceneKit.SetObject(fitted, "_fitter", canvas.GetComponent<SafeAreaFitter>());
            fitted.ApplyModifiedPropertiesWithoutUndo();

            TouchStick stick = canvas.GetComponentInChildren<TouchStick>();
            Transform zone = stick.transform;
            AddSizer(canvas, stick, new Object[] { hint.rectTransform, shoveArt, item.transform }, new Object[] { zone.Find(StickBaseName), zone.Find(StickKnobName) });
            return canvas;
        }

        /// <summary>
        /// 큰 화면에서 조작의 그림을 엄지에 맞게 줄이는 컴포넌트를 붙인다. cornerArt 는 SafeAreaFitter 의 목록에 든, 아래 구석에 붙은 그림들이다.
        /// 스틱이 없는 캔버스(연습의 손가락)는 stick 에 null 을 넣는다: 같은 배율로 줄어 손가락이 단추를 그대로 짚는다.
        /// </summary>
        internal static void AddSizer(RectTransform canvas, TouchStick stick, Object[] cornerArt, Object[] sized)
        {
            var sizer = new SerializedObject(canvas.gameObject.AddComponent<ControlSizer>());
            SceneKit.SetObject(sizer, "_fitter", canvas.GetComponent<SafeAreaFitter>());
            SceneKit.SetObjects(sizer, "_cornerArt", cornerArt);
            SceneKit.SetObjects(sizer, "_sized", sized);
            if (stick != null) SceneKit.SetObject(sizer, "_stick", stick);
            SceneKit.Find(sizer, "_radius").floatValue = StickRadius;
            sizer.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>화면을 덮는 투명한 누름 판.</summary>
        internal static Button CreateSkipArea(Transform parent)
        {
            Image image = TouchPlate(parent, SkipAreaName, Vector2.zero, Vector2.one);
            var button = image.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return button;
        }

        // 보이지 않지만 손가락을 받는 판. 투명한 메시는 그리지 않는다 (CanvasRenderer 가 거른다).
        private static Image TouchPlate(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
        {
            RectTransform rect = SceneKit.CreateRect(parent, name, anchorMin, Vector2.zero, Vector2.zero);
            rect.anchorMax = anchorMax;
            var image = rect.gameObject.AddComponent<Image>();
            image.color = Color.clear;
            image.canvasRenderer.cullTransparentMesh = true;
            return image;
        }

        private static MatchControls BuildControls(RectTransform canvas, out Image hint, out RectTransform shoveArt, out TouchButton item)
        {
            MatchControls controls = canvas.gameObject.AddComponent<MatchControls>();
            var serialized = new SerializedObject(controls);

            Image stickZone = TouchPlate(canvas, StickZoneName, Vector2.zero, StickZoneMax);
            Image stickBase = SceneKit.CreateImage(stickZone.transform, StickBaseName, "SPR_Stick_Base", Vector2.zero, StickHintPosition, StickSize);
            Image knob = SceneKit.CreateImage(stickZone.transform, StickKnobName, "SPR_Stick_Knob", Vector2.zero, StickHintPosition, KnobSize);
            TouchStick stick = stickZone.gameObject.AddComponent<TouchStick>();
            var stickSerialized = new SerializedObject(stick);
            SceneKit.SetObject(stickSerialized, "_base", stickBase.rectTransform);
            SceneKit.SetObject(stickSerialized, "_knob", knob.rectTransform);
            SceneKit.Find(stickSerialized, "_radius").floatValue = StickRadius;
            stickSerialized.ApplyModifiedPropertiesWithoutUndo();

            Image shoveZone = TouchPlate(canvas, ShoveZoneName, ShoveZoneMin, ShoveZoneMax);
            TouchButton shove = shoveZone.gameObject.AddComponent<TouchButton>();

            hint = SceneKit.CreateImage(canvas, StickHintName, "SPR_Stick_Hint", Vector2.zero, StickHintPosition, StickSize);

            shoveArt = SceneKit.CreateRect(canvas, ShoveArtName, new Vector2(1f, 0f), ShovePosition, RingSize);
            RectTransform charge = SceneKit.CreateRect(shoveArt, "Charge", Middle, Vector2.zero, RingSize);
            SceneKit.CreateImage(charge, "Track", "SPR_ShoveButton_ChargeTrack", Middle, Vector2.zero, RingSize);
            Image ring = SceneKit.CreateImage(charge, "Ring", "SPR_ShoveButton_ChargeRing", Middle, Vector2.zero, RingSize);
            Fill(ring, Image.FillMethod.Radial360, (int)Image.Origin360.Top);
            RectTransform face = SceneKit.CreateRect(shoveArt, "Face", Middle, Vector2.zero, ShoveSize);
            SceneKit.CreateImage(face, "Normal", "SPR_ShoveButton_Normal", Middle, Vector2.zero, ShoveSize);
            Image pressed = SceneKit.CreateImage(face, "Pressed", "SPR_ShoveButton_Pressed", Middle, Vector2.zero, ShoveSize);
            Image cooldown = SceneKit.CreateImage(face, "Cooldown", "SPR_ShoveButton_Cooldown", Middle, Vector2.zero, ShoveSize);
            Fill(cooldown, Image.FillMethod.Vertical, (int)Image.OriginVertical.Top);
            cooldown.fillAmount = 0f;

            AddPeek(canvas, face, face.gameObject.AddComponent<CanvasGroup>(), ButtonBehindAlpha);

            item = BuildItemButton(canvas, serialized);
            SceneKit.SetObject(serialized, "_stick", stick);
            SceneKit.SetObject(serialized, "_shove", shove);
            SceneKit.SetObject(serialized, "_hint", Group(hint));
            SceneKit.SetObject(serialized, "_shoveArt", shoveArt);
            SceneKit.SetObject(serialized, "_shoveGroup", Group(shoveArt));
            SceneKit.SetObject(serialized, "_shoveFace", face);
            SceneKit.SetObject(serialized, "_pressed", Group(pressed, 0f));
            SceneKit.SetObject(serialized, "_cooldown", cooldown);
            SceneKit.SetObject(serialized, "_chargeGroup", Group(charge, 0f));
            SceneKit.SetObject(serialized, "_charge", ring);
            SceneKit.Find(serialized, "_chargingColor").colorValue = UiPalette.Charging;
            SceneKit.Find(serialized, "_readyColor").colorValue = Color.white;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return controls;
        }

        private static TouchButton BuildItemButton(RectTransform canvas, SerializedObject controls)
        {
            Image plate = TouchPlate(canvas, ItemButtonName, new Vector2(1f, 0f), new Vector2(1f, 0f));
            plate.rectTransform.anchoredPosition = ItemPosition;
            plate.rectTransform.sizeDelta = ItemSize;
            TouchButton button = plate.gameObject.AddComponent<TouchButton>();
            var serialized = new SerializedObject(button);
            SceneKit.Find(serialized, "_controlPath").stringValue = "<Gamepad>/buttonEast";
            serialized.ApplyModifiedPropertiesWithoutUndo();

            RectTransform face = SceneKit.CreateRect(plate.transform, "Face", Middle, Vector2.zero, ItemSize);
            SceneKit.CreateImage(face, "Normal", "SPR_PropButton_Normal", Middle, Vector2.zero, ItemSize);
            SceneKit.SetObject(controls, "_itemPressed", Group(SceneKit.CreateImage(face, "Pressed", "SPR_PropButton_Pressed", Middle, Vector2.zero, ItemSize), 0f));
            SceneKit.SetObject(controls, "_itemEmpty", Group(SceneKit.CreateImage(face, "Empty", "SPR_PropButton_Empty", Middle, Vector2.zero, ItemSize), 0f));
            Image icon = SceneKit.CreateImage(face, "Icon", ItemIconName(ItemKind.Yarn), Middle, new Vector2(0f, 16f), ItemIconSize);
            SceneKit.SetObject(controls, "_itemIcon", icon);
            SceneKit.SetObject(controls, "_itemIconGroup", Group(icon));
            SceneKit.SetObjects(controls, "_itemIcons", ItemIcons());

            // 청소기는 한 번뿐이다: 빈 점은 그 소품의 횟수만큼만 보인다 (MatchControls)
            int uses = MakjaDataBuilder.LoadRequired<ItemTuningAsset>(MakjaPaths.ItemTuning).ToSim().UsesPerTurn;
            var dots = new Object[uses];
            var plates = new Object[uses];
            for (int i = 0; i < uses; i++)
            {
                var at = new Vector2((i - (uses - 1) * 0.5f) * DotSize.x, -64f);
                plates[i] = Group(SceneKit.CreateImage(face, "DotOff" + i, "SPR_UseDot_Off", Middle, at, DotSize));
                dots[i] = Group(SceneKit.CreateImage(face, "DotOn" + i, "SPR_UseDot_On", Middle, at, DotSize));
            }

            SceneKit.SetObjects(controls, "_itemDots", dots);
            SceneKit.SetObjects(controls, "_itemDotPlates", plates);
            SceneKit.SetObject(controls, "_item", button);
            SceneKit.SetObject(controls, "_itemGroup", plate.gameObject.AddComponent<CanvasGroup>());
            SceneKit.SetObject(controls, "_itemFace", face);
            AddPeek(canvas, face, face.gameObject.AddComponent<CanvasGroup>(), ButtonBehindAlpha);
            return button;
        }

        internal static string ItemIconName(ItemKind kind)
        {
            return "SPR_Icon_" + kind;
        }

        /// <summary>소품의 아이콘들. 자리는 ItemKind 의 번호 − 1 이다.</summary>
        internal static Object[] ItemIcons()
        {
            var icons = new Object[(int)ItemKind.Vacuum];
            for (int i = 0; i < icons.Length; i++) icons[i] = MakjaViewBuilder.LoadSprite("UI", ItemIconName((ItemKind)(i + 1)));
            return icons;
        }

        private static CanvasGroup Badge(Transform parent, string name, string sprite, string key)
        {
            return Group(CreateBadge(parent, name, sprite, key, TopLeft, new Vector2(176f, -72f)), 0f);
        }

        /// <summary>역할 딱지: 그림과 역할의 이름. HUD, 훑기의 알림, 교대 카드가 같은 것을 쓴다.</summary>
        internal static Image CreateBadge(Transform parent, string name, string sprite, string key, Vector2 anchor, Vector2 position)
        {
            Image badge = SceneKit.CreateImage(parent, name, sprite, anchor, position, new Vector2(300f, 108f));
            RectTransform label = SceneKit.CreateRect(badge.transform, "Label", Middle, new Vector2(44f, 0f), new Vector2(160f, 76f));
            SceneKit.AddLabel(label, key, BadgeFont, SmallFont, UiPalette.Ink);
            return badge;
        }

        // 쉬는 턴의 딱지 (M2 S7b): 역할 딱지의 자리에 선다. 그림이 없는 민트빛 판이다: 깃발도 발바닥도 이번 턴의 내 일이 아니다.
        // 수치의 검은 띠 (전반, 진행) 와는 다른 것으로 읽히게 카드의 판을 쓴다.
        private static Image RestBadge(Transform parent)
        {
            Image plate = SceneKit.CreateImage(parent, "RestBadge", CardBuilder.InnerPanel, TopLeft, new Vector2(146f, -72f), RestBadgeSize);
            plate.color = UiPalette.Mint;
            plate.raycastTarget = false;
            RectTransform label = SceneKit.CreateRect(plate.transform, "Label", Middle, Vector2.zero, RestBadgeSize - RestPadding);
            SceneKit.AddLabel(label, MakjaStrings.HudRest, BadgeFont, SmallFont, UiPalette.Ink).raycastTarget = false;
            return plate;
        }

        // 쉬는 턴에 달리는 동안 서는 한 줄: 지금은 응원하고 다음에 언제 뛰는가. 조작의 그림이 없는 화면 아래, 응원 줄 (아래에서 276 까지) 바로 위다.
        private static RectTransform BuildRestNotes(RectTransform canvas, SerializedObject hud)
        {
            RectTransform root = SceneKit.CreateRect(canvas, "RestNote", new Vector2(0.5f, 0f), new Vector2(0f, RestNoteY), RestNoteSize);
            SceneKit.SetObject(hud, "_restThenBlock", RestNote(root, "ThenBlock", MakjaStrings.RestThenBlock));
            SceneKit.SetObject(hud, "_restThenRun", RestNote(root, "ThenRun", MakjaStrings.RestThenRun));
            SceneKit.SetObject(hud, "_restLast", RestNote(root, "Last", MakjaStrings.RestLast));
            return root;
        }

        private static CanvasGroup RestNote(Transform parent, string name, string key)
        {
            Image strip = Strip(parent, name, Middle, Vector2.zero, RestNoteSize);
            strip.raycastTarget = false;
            RectTransform label = SceneKit.CreateRect(strip.transform, "Label", Middle, Vector2.zero, RestNoteSize - RestPadding);
            SceneKit.AddLabel(label, key, SmallFont, SmallFont * 0.96f, Color.white).raycastTarget = false;
            return Group(strip, 0f);
        }

        private static CanvasGroup HalfLabel(Image strip, string name, string key)
        {
            RectTransform label = SceneKit.CreateRect(strip.transform, name, Middle, Vector2.zero, new Vector2(180f, 56f));
            SceneKit.AddLabel(label, key, SmallFont, SmallFont * 0.9f, Color.white);
            return Group(label, 0f);
        }

        private static Image BuildClock(RectTransform canvas, SerializedObject hud)
        {
            Image clock = SceneKit.CreateImage(canvas, "Clock", "SPR_Clock_Plate", Top, new Vector2(10f, -74f), new Vector2(300f, 124f));
            RectTransform seconds = SceneKit.CreateRect(clock.transform, "Seconds", Middle, new Vector2(ClockSplit - 70f, ClockBaseline), new Vector2(140f, NumberBox));
            RectTransform hundredths = SceneKit.CreateRect(clock.transform, "Hundredths", Middle, new Vector2(ClockSplit + 60f, ClockBaseline), new Vector2(120f, NumberBox));
            SceneKit.SetObject(hud, "_clockSeconds", SceneKit.AddNumber(seconds, ClockFont, UiPalette.Ink, TextAlignmentOptions.BaselineRight));
            SceneKit.SetObject(hud, "_clockHundredths", SceneKit.AddNumber(hundredths, HundredthFont, UiPalette.Ink, TextAlignmentOptions.BaselineLeft));
            SceneKit.SetObject(hud, "_clock", clock.transform);
            return clock;
        }

        private static RectTransform BuildScores(RectTransform canvas, SerializedObject hud)
        {
            // 팀마다 띠 하나: 어느 숫자가 누구의 것인지 사이가 가른다
            RectTransform scores = SceneKit.CreateRect(canvas, "Scores", Top, new Vector2(40f, -178f), new Vector2(ScoreWidth * 2f + ScoreGap, 68f));
            float x = (ScoreWidth + ScoreGap) * 0.5f;
            SceneKit.SetObject(hud, "_ours", Score(scores, "Ours", MakjaStrings.HudUs, -x, UiPalette.AllyText));
            SceneKit.SetObject(hud, "_theirs", Score(scores, "Theirs", MakjaStrings.HudThem, x, UiPalette.EnemyText));
            return scores;
        }

        private static ScoreLabel Score(Transform parent, string name, string key, float x, Color color)
        {
            RectTransform root = Strip(parent, name, Middle, new Vector2(x, 0f), new Vector2(ScoreWidth, 68f)).rectTransform;
            RectTransform label = SceneKit.CreateRect(root, "Label", Middle, new Vector2(-72f, 0f), new Vector2(110f, 56f));
            SceneKit.AddLabel(label, key, SmallFont, SmallFont * 0.9f, color);
            RectTransform value = SceneKit.CreateRect(root, "Value", Middle, new Vector2(62f, 0f), new Vector2(136f, 56f));
            return AddScore(root, SceneKit.AddNumber(value, SmallFont, Color.white));
        }

        /// <summary>기록을 적는 컴포넌트를 붙인다.</summary>
        internal static ScoreLabel AddScore(RectTransform root, TMP_Text value)
        {
            ScoreLabel score = root.gameObject.AddComponent<ScoreLabel>();
            var serialized = new SerializedObject(score);
            SceneKit.SetObject(serialized, "_text", value);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return score;
        }

        // 세로 막대: 아래가 출발, 위가 결승이다. 표식은 막대의 오른쪽에 서서 왼쪽을 가리킨다.
        private static RectTransform BuildBar(RectTransform canvas, SerializedObject hud)
        {
            Image frame = SceneKit.CreateImage(canvas, "Progress", "SPR_ProgressBar_Frame", TopLeft, new Vector2(46f, -736f), new Vector2(BarWidth, BarHeight));
            RectTransform bar = SceneKit.CreateRect(frame.transform, "Bar", Middle, Vector2.zero, new Vector2(BarWidth - BarPadding * 2f, BarHeight - BarPadding * 2f));
            Image fill = SceneKit.CreateImage(bar, "Fill", "SPR_ProgressBar_Fill", new Vector2(0.5f, 0f), Vector2.zero, new Vector2(BarWidth - BarPadding * 2f, 100f));
            fill.rectTransform.pivot = new Vector2(0.5f, 0f);
            fill.rectTransform.anchoredPosition = Vector2.zero;

            CourseData course = MakjaDataBuilder.LoadRequired<CourseAsset>(MakjaPaths.Course(MakjaPaths.Courses[0])).ToSim();

            // 길목의 높이는 코스 여덟이 같다 (DataAssetTests)
            foreach (ChokeData choke in course.Chokes)
            {
                SceneKit.CreateImage(bar, "Choke", "SPR_ProgressBar_Tick", new Vector2(0.5f, choke.Y / course.Length), Vector2.zero, new Vector2(40f, 12f));
            }

            SceneKit.CreateImage(bar, "Finish", "SPR_ProgressBar_Finish", new Vector2(0.5f, 1f), new Vector2(0f, 12f), new Vector2(72f, 60f));
            Image record = SceneKit.CreateImage(
                bar, "Record", MakjaViewBuilder.LoadSprite("Fx", "SPR_RecordLine_Idle"), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(80f, 22f));
            record.type = Image.Type.Tiled;
            SceneKit.SetObject(hud, "_recordLine", record.rectTransform);
            SceneKit.SetObject(hud, "_recordGroup", Group(record, 0f));
            RectTransform ghost = Mark(bar, "Ghost", "SPR_ProgressMarker_Ghost");
            SceneKit.SetObject(hud, "_ghostMark", ghost);
            SceneKit.SetObject(hud, "_ghostGroup", Group(ghost, 0f));
            SceneKit.SetObject(hud, "_allyMarkGroup", Marks(bar, "Allies", "SPR_ProgressMarker_Ally", hud, "_allyMarks"));
            SceneKit.SetObject(hud, "_enemyMarkGroup", Marks(bar, "Enemies", "SPR_ProgressMarker_Enemy", hud, "_enemyMarks"));
            SceneKit.SetObject(hud, "_runnerMark", Mark(bar, "Runner", "SPR_ProgressMarker_Runner"));
            SceneKit.SetObject(hud, "_bar", bar);
            SceneKit.SetObject(hud, "_fill", fill.rectTransform);
            return frame.rectTransform;
        }

        private static RectTransform Mark(Transform parent, string name, string sprite)
        {
            return SceneKit.CreateImage(parent, name, sprite, new Vector2(0.5f, 0f), new Vector2(MarkerAside, 0f), new Vector2(84f, 72f)).rectTransform;
        }

        private static CanvasGroup Marks(RectTransform bar, string name, string sprite, SerializedObject hud, string field)
        {
            RectTransform root = SceneKit.CreateRect(bar, name, Vector2.zero, Vector2.zero, Vector2.zero);
            root.anchorMax = Vector2.one;
            SceneKit.SetObjects(hud, field, new Object[] { Mark(root, "A", sprite), Mark(root, "B", sprite) });
            return Group(root, 0f);
        }

        // 가운데 알림: 카메라가 훑는 동안의 역할, 그리고 출발 신호와 이어 하기의 숫자
        private static RectTransform BuildMiddle(RectTransform canvas, SerializedObject hud)
        {
            RectTransform middle = SceneKit.CreateRect(canvas, "Middle", Between, Vector2.zero, Vector2.zero);
            SceneKit.SetObject(hud, "_runBanner", Banner(middle, "RunBanner", "SPR_RoleBadge_Run", MakjaStrings.HudRun, MakjaStrings.BannerRun, MakjaStrings.BannerRunHint));
            SceneKit.SetObject(hud, "_blockBanner", Banner(middle, "BlockBanner", "SPR_RoleBadge_Block", MakjaStrings.HudBlock, MakjaStrings.BannerBlock, MakjaStrings.BannerBlockHint));
            SceneKit.SetObject(hud, "_restBanner", RestBanner(middle));
            SceneKit.SetObject(hud, "_ready", Callout(middle, "Ready", MakjaStrings.BannerReady));
            SceneKit.SetObject(hud, "_go", Callout(middle, "Go", MakjaStrings.BannerGo));

            Image count = CalloutPlate(middle, "Count");
            RectTransform number = SceneKit.CreateRect(count.transform, "Number", Middle, Vector2.zero, CountSize);
            SceneKit.SetObject(hud, "_countText", SceneKit.AddNumber(number, CalloutFont * 1.2f, UiPalette.Ink));
            SceneKit.SetObject(hud, "_count", Group(count, 0f));

            // 딱지가 떠 있는 동안 고양이가 그 뒤로 걸어 들어오면 비친다 (준비 중에도 막는 고양이는 움직인다)
            AddPeek(canvas, count.rectTransform, middle.gameObject.AddComponent<CanvasGroup>(), CalloutBehindAlpha);
            return middle;
        }

        private static CanvasGroup Banner(Transform parent, string name, string badge, string badgeKey, string key, string hintKey)
        {
            Image panel = SceneKit.CreateImage(parent, name, "SPR_Panel_Main", Middle, Vector2.zero, new Vector2(900f, 400f));
            CreateBadge(panel.transform, "Badge", badge, badgeKey, Middle, new Vector2(0f, 195f));
            RectTransform title = SceneKit.CreateRect(panel.transform, "Title", Middle, new Vector2(0f, 45f), new Vector2(800f, 170f));
            SceneKit.AddLabel(title, key, BannerFont, BannerFont * 0.5f, UiPalette.Ink);
            RectTransform hint = SceneKit.CreateRect(panel.transform, "Hint", Middle, new Vector2(0f, -92f), new Vector2(800f, 80f));
            SceneKit.AddLabel(hint, hintKey, HintFont, SmallFont, UiPalette.SoftInk);
            return Group(panel, 0f);
        }

        // 쉬는 턴의 알림: 역할의 알림과 같은 판이고 역할 딱지가 없다
        private static CanvasGroup RestBanner(Transform parent)
        {
            Image panel = SceneKit.CreateImage(parent, "RestBanner", "SPR_Panel_Main", Middle, Vector2.zero, new Vector2(900f, 400f));
            RectTransform title = SceneKit.CreateRect(panel.transform, "Title", Middle, new Vector2(0f, 45f), new Vector2(800f, 170f));
            SceneKit.AddLabel(title, MakjaStrings.BannerRest, BannerFont, BannerFont * 0.5f, UiPalette.Ink);
            RectTransform hint = SceneKit.CreateRect(panel.transform, "Hint", Middle, new Vector2(0f, -92f), new Vector2(800f, 80f));
            SceneKit.AddLabel(hint, MakjaStrings.BannerRestHint, HintFont, SmallFont, UiPalette.SoftInk);
            return Group(panel, 0f);
        }

        private static CanvasGroup Callout(Transform parent, string name, string key)
        {
            Image plate = CalloutPlate(parent, name);
            RectTransform label = SceneKit.CreateRect(plate.transform, "Label", Middle, Vector2.zero, BurstText(plate, CalloutTextHeight));
            SceneKit.AddLabel(label, key, CalloutFont, CalloutFont * 0.5f, UiPalette.Ink);
            return Group(plate, 0f);
        }

        // 승패가 갈린 까닭. 카메라가 비추는 깃발 고양이의 아래에 선다: 선을 넘은 발을 가리지 않는다.
        private static RectTransform BuildVerdicts(RectTransform canvas, SerializedObject hud)
        {
            RectTransform root = SceneKit.CreateRect(canvas, "Verdict", Lower, Vector2.zero, Vector2.zero);
            SceneKit.SetObject(hud, "_recordBroken", Verdict(root, "Broken", MakjaStrings.RecordBroken));
            SceneKit.SetObject(hud, "_recordHeld", Verdict(root, "Held", MakjaStrings.RecordHeld));
            SceneKit.SetObject(hud, "_recordTied", Verdict(root, "Tied", MakjaStrings.RecordTied));
            return root;
        }

        private static CanvasGroup Verdict(Transform parent, string name, string key)
        {
            Image plate = CalloutPlate(parent, name);
            plate.rectTransform.sizeDelta = new Vector2(900f, 340f);
            RectTransform label = SceneKit.CreateRect(plate.transform, "Label", Middle, Vector2.zero, BurstText(plate, 150f));
            SceneKit.AddLabel(label, key, VerdictFont, VerdictFont * 0.5f, UiPalette.Ink);
            return Group(plate, 0f);
        }

        private static Image CalloutPlate(Transform parent, string name)
        {
            return SceneKit.CreateImage(
                parent, name, MakjaViewBuilder.LoadSprite("Fx", "SPR_WordSticker_Burst"), Middle, Vector2.zero, CalloutSize);
        }

        // 숫자와 전·후반의 띠: 작은 글이 바쁜 그림(참새, 번호판, 빨랫줄) 위에서 섞이지 않게 바탕이 비치지 않는다
        internal static Image Strip(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            Image strip = SceneKit.CreateImage(parent, name, CardBuilder.InnerPanel, anchor, position, size);
            strip.color = UiPalette.Ink;
            strip.pixelsPerUnitMultiplier = StripCorner;
            return strip;
        }

        /// <summary>터짐 딱지 안에서 글이 설 수 있는 자리. 그림의 크림색은 가시 사이가 안으로 들어와 있어 너비의 절반 남짓만 비어 있다.</summary>
        internal static Vector2 BurstText(Image plate, float height)
        {
            return new Vector2(plate.rectTransform.sizeDelta.x * BurstTextShare, height);
        }

        // 화살, 그 안쪽에 깃발과 거리, 위의 것에는 "쫓아가라" 가 잠깐 붙는다
        private static RectTransform BuildPointer(RectTransform canvas, string name, bool isAbove)
        {
            float inward = isAbove ? -1f : 1f;
            RectTransform root = SceneKit.CreateRect(canvas, name, isAbove ? Top : new Vector2(0.5f, 0f), new Vector2(0f, isAbove ? PointerTop : PointerBottom), Vector2.zero);
            RectTransform body = SceneKit.CreateRect(root, "Body", Middle, Vector2.zero, Vector2.zero);
            Image arrow = SceneKit.CreateImage(body, "Arrow", MakjaViewBuilder.LoadSprite("Fx", "SPR_EdgeArrow_Idle"), Middle, Vector2.zero, new Vector2(120f, 120f));
            arrow.color = UiPalette.EnemyArrow;
            arrow.transform.localRotation = Quaternion.Euler(0f, 0f, isAbove ? 0f : 180f);
            Image plate = SceneKit.CreateImage(body, "Plate", "SPR_Caption_Strip", Middle, new Vector2(0f, inward * 98f), new Vector2(220f, 76f));
            SceneKit.CreateImage(plate.transform, "Flag", MakjaViewBuilder.LoadSprite("Props", "SPR_FishFlag_A"), Middle, new Vector2(-62f, 4f), new Vector2(62f, 68f)).preserveAspect = true;
            RectTransform number = SceneKit.CreateRect(plate.transform, "Distance", Middle, new Vector2(8f, PointerBaseline), new Vector2(72f, 64f));
            TextMeshProUGUI distance = SceneKit.AddNumber(number, BadgeFont, Color.white, TextAlignmentOptions.BaselineRight);
            RectTransform unit = SceneKit.CreateRect(plate.transform, "Unit", Middle, new Vector2(74f, PointerBaseline), new Vector2(52f, 56f));

            // 숫자와 같은 밑줄에 선다
            SceneKit.AddLabel(unit, MakjaStrings.HudMeters, SmallFont, SmallFont * 0.9f, Color.white).alignment = TextAlignmentOptions.BaselineLeft;

            var pointer = new SerializedObject(canvas.gameObject.AddComponent<EdgePointer>());
            SceneKit.Find(pointer, "_isAbove").boolValue = isAbove;
            SceneKit.SetObject(pointer, "_group", Group(root, 0f));
            SceneKit.SetObject(pointer, "_canvas", canvas);
            SceneKit.SetObject(pointer, "_body", body);
            SceneKit.SetObject(pointer, "_arrow", arrow.rectTransform);
            SceneKit.SetObject(pointer, "_distance", distance);
            if (isAbove)
            {
                Image chase = SceneKit.CreateImage(
                    body, "Chase", MakjaViewBuilder.LoadSprite("Fx", "SPR_WordSticker_Burst"), Middle, new Vector2(0f, inward * 250f), new Vector2(480f, 230f));
                RectTransform label = SceneKit.CreateRect(chase.transform, "Label", Middle, Vector2.zero, BurstText(chase, 110f));
                SceneKit.AddLabel(label, MakjaStrings.HudChase, ChaseFont, ChaseFont * 0.5f, UiPalette.Ink);
                SceneKit.SetObject(pointer, "_chase", Group(chase, 0f));
            }
            else
            {
                SceneKit.Find(pointer, "_showAt").floatValue = PointerBelowShow;
                SceneKit.Find(pointer, "_hideAt").floatValue = PointerBelowHide;
            }

            pointer.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        // 중계 자막의 띠. 세이프에어리어에 맞추는 자리와 들고 나며 움직이는 몸이 따로다. 글은 코드가 쓰므로 글꼴만 언어를 따른다.
        private static RectTransform BuildCaption(RectTransform canvas)
        {
            RectTransform root = SceneKit.CreateRect(canvas, "Commentary", Top, CaptionPosition, CaptionSize);
            RectTransform body = SceneKit.CreateRect(root, "Body", Middle, Vector2.zero, CaptionSize);
            Image plate = SceneKit.CreateImage(body, "Plate", CardBuilder.InnerPanel, Middle, Vector2.zero, CaptionSize);

            // 흰 고양이가 뒤로 지나가도 읽힌다: 숫자의 띠보다 짙다
            plate.color = CaptionFill;
            AddPeek(canvas, plate.rectTransform, plate.gameObject.AddComponent<CanvasGroup>(), CaptionBehindAlpha);
            var rims = new Object[CaptionRimSides];
            for (int i = 0; i < rims.Length; i++)
            {
                rims[i] = CaptionText(body, "Rim" + i, RimOffset(i), UiPalette.Ink);
            }

            TextMeshProUGUI text = CaptionText(body, "Text", Vector2.zero, UiPalette.Cream);
            var strip = new SerializedObject(canvas.gameObject.AddComponent<CommentaryStrip>());
            SceneKit.SetObject(strip, "_group", Group(body, 0f));
            SceneKit.SetObject(strip, "_body", body);
            SceneKit.SetObject(strip, "_plate", plate.rectTransform);
            SceneKit.SetObject(strip, "_text", text);
            SceneKit.SetObjects(strip, "_rims", rims);
            strip.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        /// <summary>옅은 바탕 위의 글이 두르는 짙은 테두리: 같은 글을 이만큼씩 비켜 뒤에 깐다.</summary>
        internal static Vector2 RimOffset(int side)
        {
            float angle = Mathf.PI * 2f * (side + 0.5f) / CaptionRimSides;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * CaptionRim;
        }

        private static TextMeshProUGUI CaptionText(Transform body, string name, Vector2 position, Color color)
        {
            RectTransform label = SceneKit.CreateRect(body, name, Middle, position, CaptionSize - CaptionPadding);
            TextMeshProUGUI text = SceneKit.AddWrittenText(label, CaptionFont, CaptionMinFont, color);
            text.textWrappingMode = TextWrappingModes.Normal;
            return text;
        }

        // 화면 밖에서 다가오는 장치의 느낌표. 자리는 HazardPointer 가 프레임마다 옮긴다.
        private static void BuildHazardPointer(RectTransform canvas)
        {
            Image body = SceneKit.CreateImage(canvas, "HazardPointer", MakjaViewBuilder.LoadSprite("Fx", "SPR_Warning_Idle"), Middle, Vector2.zero, new Vector2(110f, 110f));
            body.preserveAspect = true;
            var pointer = new SerializedObject(canvas.gameObject.AddComponent<HazardPointer>());
            SceneKit.SetObject(pointer, "_group", Group(body, 0f));
            SceneKit.SetObject(pointer, "_canvas", canvas);
            SceneKit.SetObject(pointer, "_body", body.rectTransform);
            pointer.ApplyModifiedPropertiesWithoutUndo();
        }

        // 뒤로 고양이가 들어오면 비친다
        internal static void AddPeek(RectTransform canvas, RectTransform area, CanvasGroup group, float behindAlpha)
        {
            group.blocksRaycasts = false;
            group.interactable = false;
            var peek = new SerializedObject(canvas.gameObject.AddComponent<CatPeek>());
            SceneKit.SetObject(peek, "_canvas", canvas);
            SceneKit.SetObject(peek, "_area", area);
            SceneKit.SetObject(peek, "_group", group);
            SceneKit.Find(peek, "_behindAlpha").floatValue = behindAlpha;
            peek.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Fill(Image image, Image.FillMethod method, int origin)
        {
            image.type = Image.Type.Filled;
            image.fillMethod = method;
            image.fillOrigin = origin;
        }

        internal static CanvasGroup Group(Component target, float alpha = 1f)
        {
            CanvasGroup group = target.gameObject.AddComponent<CanvasGroup>();
            group.alpha = alpha;
            group.blocksRaycasts = false;
            group.interactable = false;
            return group;
        }
    }
}
