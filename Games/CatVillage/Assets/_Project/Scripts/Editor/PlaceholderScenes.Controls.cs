using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.UI;
using TMPro;
using static CatGames.CatVillage.Editor.EditorAssetUtil;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 두 엄지 조작 (M10d, S0 에서 시작): 조작 수치 에셋(SO_ControlSettings_Main), HUD 의 떠 있는 조이스틱 구역과 동작 버튼.
    /// 자리와 그림은 S6a 에서 고른 시안(§9 168)대로다. 월드 탭 길은 S5 에서 지웠다.
    /// </summary>
    internal static partial class PlaceholderScenes
    {
        internal const string ControlSettingsAssetPath = PlaceholderWorldBuilder.DataFolder + "/SO_ControlSettings_Main.asset";

        /// <summary>조이스틱 구역과 동작 버튼의 이름 (테스트가 이 이름으로 찾는다).</summary>
        internal const string StickZoneName = "UI_Stick";
        internal const string ActionButtonName = "UI_ActionButton";

        /// <summary>키 표시의 이름 (그 아래 라벨은 Label). 영문자를 써도 되는 라벨의 경로가 이것이다 (PlayModeTestHelpers.LatinAllowedPathPatterns).</summary>
        internal const string KeyHintName = "KeyHint";

        // HUD 단축 액션 (IA_Gameplay, M10d S6b).
        private const string SubmitActionPath = "Gameplay/Submit";
        private const string CancelActionPath = "Gameplay/Cancel";
        private const string GiveActionPath = "Gameplay/Give";
        private const string SlotActionPath = "Gameplay/Slot";
        private const string SlotPreviousActionPath = "Gameplay/SlotPrevious";
        private const string SlotNextActionPath = "Gameplay/SlotNext";
        private const string BagActionPath = "Gameplay/Bag";
        private const string MapActionPath = "Gameplay/Map";

        // 조작의 수치. 빌더를 쓰는 동안은 에셋이 아니라 이 상수가 원본이다 (실측은 마일스톤 파일 M10d S0 의 표).
        // 캔버스 단위는 1920 × 1080 기준이고 가장 작은 폰(667 × 375 pt)에서 1 단위가 약 0.35 pt 다: 170 ≈ 59 pt, 200 ≈ 69 pt, 250 ≈ 87 pt.
        private const float StickZoneWidth = 0.45f;
        private const float StickZoneTopInset = 0.16f;
        private const float StickRadius = 170f;
        private const float StickDeadZone = 0.12f;
        private const float BodyRadius = 0.3f;
        private const float CornerSlip = 0.35f;
        private const float LineAlign = 0.5f;
        private const float FacingHysteresisDegrees = 10f;

        // 걷는 여덟 방향의 히스테리시스 (도). 경계(22.5°)에서 엄지의 떨림(몇 도)보다 크고, 대각선으로 바꾸려는 뜻(45° 돌림)보다 훨씬 작다.
        private const float HeadingHysteresisDegrees = 6f;

        // 동작 버튼이 이웃에서 고른 대상을 붙드는 거리 여유 (칸). 바로 옆(1)과 대각(1.41)의 차보다 작다.
        private const float TargetStickCells = 0.3f;
        private const float PlayerClaimDelaySeconds = 0.3f;
        private const float ReelSteerSeconds = 0.2f;
        // 동작 버튼은 가장 작은 폰(SE 가로)에서 72 pt, 누르는 영역 88 pt (사용자 결정 §9 168). 1 단위 ≈ 0.3473 pt.
        private const float ActionButtonSize = 208f;
        private const float ActionButtonHitSize = 254f;
        private const float ActionPressedScale = 0.9f;

        // 대상 표시(꺾쇠)의 여백·숨쉬기·튐 (칸, 초).
        private const float MarkPadding = 0.04f;
        private const float MarkPulseDistance = 0.03f;
        private const float MarkPulseSeconds = 1.2f;
        private const float MarkPopDistance = 0.12f;
        private const float MarkPopSeconds = 0.18f;

        // 지역 구석에 선 고양이를 조작 뭉치 위로 올릴 때 뭉치의 윗변·왼변에서 둘 여백 (칸). 고양이의 중심과 몸 대부분이 버튼 밖에 온다.
        private const float CameraHudMargin = 0.35f;

        // 조작 뭉치 (사용자 결정 §9 168, 설계 2.8): 아래 한 줄에 오른쪽부터 동작 · 든 것 · 지도. 동작 버튼 그림은 구석에서 가장자리 여백(HotbarEdgeMargin)만큼 안쪽이고,
        // 그 왼쪽으로 든 것 칸(Toggle)과 지도 버튼이 아랫변을 맞춰 놓인다. 그림 사이는 ClusterGap (SE 에서 12.5 pt) 이고 누르는 영역끼리도 겹치지 않는다
        // (동작 버튼의 누르는 영역은 그림보다 사방 23 넓어 든 것 칸과 13 떨어진다).
        private const float ClusterGap = 36f;
        private const float HeldRightOffset = HotbarEdgeMargin + ActionButtonSize + ClusterGap;
        private const float MapRightOffset = HeldRightOffset + HotbarHeldSize + ClusterGap;

        // 펼친 판의 아랫변을 접힌 칸의 윗변에서 올리는 거리: 동작 버튼의 누르는 영역 윗변 + 틈 (화면 아래에서) 에 닿게 한다.
        private const float ActionHitTop = HotbarEdgeMargin + ActionButtonSize + (ActionButtonHitSize - ActionButtonSize) * 0.5f;
        private const float HotbarPanelLift = ActionHitTop + HotbarPanelGap - HotbarEdgeMargin - HotbarToggleHeight;

        // 손잡이는 원판 반지름의 이 비율이 지름이다. 발바닥은 손잡이 그림의 이 비율이다. 동작 버튼의 아이콘은 버튼 그림의 이 비율이다.
        private const float StickKnobRatio = 0.9f;
        private const float PawRatio = 0.55f;
        private const float ActionIconRatio = 0.62f;

        // 할 일이 없을 때 아이콘(발바닥)의 비침. 숨기지 않고 흐리게 둔다 (엄지의 기준점).
        private const float ActionEmptyAlpha = 0.3f;

        // 키 표시: 버튼 그림의 왼쪽 위 모서리에 걸친 작은 크림 알약과 글쇠 이름 (마지막 입력이 키보드일 때만 보인다).
        // 넓은 것은 "Space"·"스페이스", 좁은 것은 글자 하나다. 알약은 모서리에서 KeyHintOverhang 만큼 바깥으로 걸친다.
        private const float KeyHintHeight = 52f;
        private const float KeyHintLetterWidth = 52f;
        private const float KeyHintWideWidth = 150f;
        private const float KeyHintFontSize = 30f;
        private const float KeyHintOverhang = 10f;

        // 원판과 손잡이의 크림색과 비침. 동작 버튼의 발바닥은 글자색(갈색)이다.
        private static readonly Color StickBaseColor = new Color(1f, 0.97f, 0.9f, 0.35f);
        private static readonly Color StickKnobColor = new Color(1f, 1f, 1f, 0.92f);

        /// <summary>조작 수치 에셋을 위의 상수로 다시 쓴다. 플레이어 프리팹과 씬보다 먼저 부른다.</summary>
        internal static void BuildControlSettings()
        {
            var settings = LoadOrCreateAsset<ControlSettings>(ControlSettingsAssetPath);
            SetFloat(settings, "_stickZoneWidth", StickZoneWidth);
            SetFloat(settings, "_stickZoneTopInset", StickZoneTopInset);
            SetFloat(settings, "_stickRadius", StickRadius);
            SetFloat(settings, "_stickDeadZone", StickDeadZone);
            SetFloat(settings, "_bodyRadius", BodyRadius);
            SetFloat(settings, "_cornerSlip", CornerSlip);
            SetFloat(settings, "_lineAlign", LineAlign);
            SetFloat(settings, "_facingHysteresisDegrees", FacingHysteresisDegrees);
            SetFloat(settings, "_headingHysteresisDegrees", HeadingHysteresisDegrees);
            SetFloat(settings, "_targetStickCells", TargetStickCells);
            SetFloat(settings, "_playerClaimDelaySeconds", PlayerClaimDelaySeconds);
            SetFloat(settings, "_reelSteerSeconds", ReelSteerSeconds);
            SetFloat(settings, "_actionButtonSize", ActionButtonSize);
            SetFloat(settings, "_actionButtonHitSize", ActionButtonHitSize);
            SetFloat(settings, "_markPadding", MarkPadding);
            SetFloat(settings, "_markPulseDistance", MarkPulseDistance);
            SetFloat(settings, "_markPulseSeconds", MarkPulseSeconds);
            SetFloat(settings, "_markPopDistance", MarkPopDistance);
            SetFloat(settings, "_markPopSeconds", MarkPopSeconds);
            SetFloat(settings, "_cameraHudMargin", CameraHudMargin);
        }

        // 떠 있는 조이스틱의 구역: 왼쪽 아래 넓게, 위 띠는 뺀다. 그림이 없는 투명한 판이 누름을 받고, 원판과 손잡이는 댄 동안만 보인다.
        // 떨어지는 무늬 다음, 누르는 HUD 의 맨 아래 형제로 만든다: 같은 자리의 다른 UI 가 먼저 맞고, 창의 막(Blocker)이 뜨면 그 위를 덮는다.
        private static FloatingStick CreateStick(Transform parent, ControlSettings settings)
        {
            Image zone = CreateImage(parent, StickZoneName, new Color(1f, 1f, 1f, 0f));
            zone.raycastTarget = true;
            RectTransform rect = zone.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(settings.StickZoneWidth, 1f - settings.StickZoneTopInset);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Sprite disc = UiKit.Load(UiKit.Disc);
            Image stickBase = CreateImage(rect, "Base", StickBaseColor);
            stickBase.sprite = disc;
            stickBase.raycastTarget = false;
            PlaceAt(stickBase.rectTransform, Vector2.zero, Vector2.zero, Vector2.one * settings.StickRadius * 2f);
            stickBase.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            // 손잡이는 동작 버튼과 같은 크림 원판(갈색 테)이다 (SA 시안 A: 풀밭·흙 위에서 테두리로 읽힌다).
            Image knob = CreateImage(rect, "Knob", StickKnobColor);
            knob.sprite = UiKit.Load(UiKit.HudDisc);
            knob.raycastTarget = false;
            float knobSize = settings.StickRadius * StickKnobRatio;
            PlaceAt(knob.rectTransform, Vector2.zero, Vector2.zero, Vector2.one * knobSize);
            knob.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            AddPaw(knob.rectTransform, knobSize, UiStyle.Current.Text);

            var stick = zone.gameObject.AddComponent<FloatingStick>();
            SetObject(stick, "_settings", settings);
            SetObject(stick, "_zoneGraphic", zone);
            SetObject(stick, "_base", stickBase.rectTransform);
            SetObject(stick, "_knob", knob.rectTransform);
            return stick;
        }

        // 동작 버튼: 오른쪽 아래 구석 (조작 뭉치의 맨 오른쪽). 투명한 누르는 영역(지름 ActionButtonHitSize) 안에 크림 원판과 할 일의 아이콘이 있다.
        // 그림의 아랫변·오른변이 가장자리 여백에 온다. 조작이 잠긴 동안 CanvasGroup 으로 숨는다.
        // 아이콘은 ActionKind 마다 하나 (UiKit.KindIcon 의 표). 할 일이 없으면 흐린 발바닥이다.
        private static ActionPadButton CreateActionButton(Transform parent, ControlSettings settings)
        {
            Image hit = CreateImage(parent, ActionButtonName, new Color(1f, 1f, 1f, 0f));
            hit.raycastTarget = true;
            float hitSize = settings.ActionButtonHitSize;
            float spill = (hitSize - settings.ActionButtonSize) * 0.5f;
            PlaceAt(hit.rectTransform, new Vector2(1f, 0f),
                new Vector2(-(HotbarEdgeMargin - spill), HotbarEdgeMargin - spill), Vector2.one * hitSize);
            var group = hit.gameObject.AddComponent<CanvasGroup>();

            Image picture = CreateImage(hit.transform, "Picture", Color.white);
            picture.sprite = UiKit.Load(UiKit.HudDisc);
            picture.raycastTarget = false;
            Place(picture.rectTransform, Vector2.zero, Vector2.one * settings.ActionButtonSize);

            Image icon = CreateImage(picture.transform, "Icon", Color.white);
            icon.sprite = UiKit.LoadActionIcon(UiKit.ActionPaw);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            Place(icon.rectTransform, Vector2.zero, Vector2.one * settings.ActionButtonSize * ActionIconRatio);

            var kinds = (ActionKind[])System.Enum.GetValues(typeof(ActionKind));
            var icons = new List<Object>();
            for (int i = 0; i < kinds.Length; i++)
            {
                if ((int)kinds[i] != i)
                {
                    throw new System.InvalidOperationException("ActionKind 의 값이 칸 번호와 다르다: " + kinds[i]);
                }

                icons.Add(UiKit.LoadActionIcon(UiKit.KindIcon(kinds[i])));
            }

            var button = hit.gameObject.AddComponent<ActionPadButton>();
            SetObject(button, "_picture", picture.rectTransform);
            SetFloat(button, "_pressedScale", ActionPressedScale);
            SetObject(button, "_icon", icon);
            SetObjectArray(button, "_kindIcons", icons);
            SetColor(button, "_iconColor", Color.white);
            SetColor(button, "_emptyColor", new Color(1f, 1f, 1f, ActionEmptyAlpha));
            SetObject(button, "_group", group);
            return button;
        }

        /// <summary>키보드·게임패드 단축에서 창 하나: 떠 있는 동안 켜져 있는 오브젝트와 확인·취소·주기 키가 누르는 버튼 (없으면 null).</summary>
        private readonly struct KeyWindow
        {
            public KeyWindow(GameObject root, Button submit, Button cancel, Button give)
            {
                Root = root;
                Submit = submit;
                Cancel = cancel;
                Give = give;
            }

            public GameObject Root { get; }
            public Button Submit { get; }
            public Button Cancel { get; }
            public Button Give { get; }
        }

        // Close 하나로 닫는 창 (가게, 게시판, 요리, 일꾼, 가구, 도감, 축제, 설정, 지도). 확인 키는 받지 않는다 (으뜸 버튼이 하나로 정해져 있지 않다).
        private static KeyWindow CloseOnlyWindow(Component panel)
        {
            GameObject content = FindContent(panel);
            return new KeyWindow(content, null, FindButton(content.transform, CloseButtonName), null);
        }

        // HUD 의 키보드·게임패드 단축 (HudKeys) 과 키 표시 (KeyHints) 를 HUD 캔버스에 붙인다. windows 는 그리는 순서다 (뒤의 것이 위).
        private static void AddHudKeys(
            GameObject hud, HotbarHud hotbar, GameSettings settings, List<KeyWindow> windows, List<Object> hints)
        {
            var keys = hud.AddComponent<HudKeys>();
            SetObject(keys, "_submitAction", PlaceholderWorldBuilder.LoadActionReference(SubmitActionPath));
            SetObject(keys, "_cancelAction", PlaceholderWorldBuilder.LoadActionReference(CancelActionPath));
            SetObject(keys, "_giveAction", PlaceholderWorldBuilder.LoadActionReference(GiveActionPath));
            SetObject(keys, "_slotAction", PlaceholderWorldBuilder.LoadActionReference(SlotActionPath));
            SetObject(keys, "_slotPreviousAction", PlaceholderWorldBuilder.LoadActionReference(SlotPreviousActionPath));
            SetObject(keys, "_slotNextAction", PlaceholderWorldBuilder.LoadActionReference(SlotNextActionPath));
            SetObject(keys, "_bagAction", PlaceholderWorldBuilder.LoadActionReference(BagActionPath));
            SetObject(keys, "_mapAction", PlaceholderWorldBuilder.LoadActionReference(MapActionPath));
            SetObject(keys, "_hotbar", hotbar);
            SetObject(keys, "_settings", settings);

            var roots = new List<Object>();
            var submits = new List<Object>();
            var cancels = new List<Object>();
            var gives = new List<Object>();
            for (int i = 0; i < windows.Count; i++)
            {
                roots.Add(windows[i].Root);
                submits.Add(windows[i].Submit);
                cancels.Add(windows[i].Cancel);
                gives.Add(windows[i].Give);
            }

            SetObjectArray(keys, "_windows", roots);
            SetObjectArrayWithEmpty(keys, "_submitButtons", submits);
            SetObjectArray(keys, "_cancelButtons", cancels);
            SetObjectArrayWithEmpty(keys, "_giveButtons", gives);

            var keyHints = hud.AddComponent<KeyHints>();
            SetObjectArray(keyHints, "_hints", hints);
        }

        // 조작 뭉치(동작 버튼의 누르는 영역, 든 것 칸과 귀, 지도)가 차지한 사각형을 카메라에 알리는 것 (HudCornerReporter).
        private static void AddHudCornerReporter(GameObject hud, ActionPadButton action, HotbarHud hotbar, Button map)
        {
            var reporter = hud.AddComponent<HudCornerReporter>();
            SetObjectArray(reporter, "_pieces", new List<Object>
            {
                action.transform, hotbar.transform.Find("Toggle"), map.transform,
            });
        }

        // 조작 뭉치의 키 표시 셋: 동작 버튼(스페이스), 든 것 칸(I), 지도(M). 동작 버튼의 것은 그림의 자식이라 버튼과 함께 숨고 눌릴 때 함께 줄어든다.
        private static List<Object> CreateKeyHints(ActionPadButton action, HotbarHud hotbar, Button map)
        {
            return new List<Object>
            {
                CreateKeyHint(action.transform.Find("Picture"), TextKeys.KeyAct, KeyHintWideWidth),
                CreateKeyHint(hotbar.transform.Find("Toggle"), TextKeys.KeyBag, KeyHintLetterWidth),
                CreateKeyHint(map.transform, TextKeys.KeyMap, KeyHintLetterWidth),
            };
        }

        private static GameObject CreateKeyHint(Transform parent, string key, float width)
        {
            if (parent == null)
            {
                throw new System.InvalidOperationException("[Scenes] 키 표시를 붙일 곳이 없다: " + key);
            }

            Image pill = CreatePillImage(parent, KeyHintName);
            pill.raycastTarget = false;
            PlaceAt(pill.rectTransform, new Vector2(0f, 1f), new Vector2(-KeyHintOverhang, KeyHintOverhang), new Vector2(width, KeyHintHeight));
            TextMeshProUGUI label = CreateLocalizedText(
                pill.transform, "Label", key, KeyHintFontSize, UiStyle.Current.Text, Vector2.zero, Vector2.zero);
            Stretch(label.rectTransform);
            pill.gameObject.SetActive(false);
            return pill.gameObject;
        }

        // root 아래에서 이름이 name 인 버튼 하나. 없거나 둘 이상이면 빌드를 멈춘다.
        private static Button FindButton(Transform root, string name)
        {
            Button found = null;
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
            {
                if (button.name != name)
                {
                    continue;
                }

                if (found != null)
                {
                    throw new System.InvalidOperationException("[Scenes] " + root.name + " 아래에 " + name + " 이 둘 이상이다");
                }

                found = button;
            }

            if (found == null)
            {
                throw new System.InvalidOperationException("[Scenes] " + root.name + " 아래에 " + name + " 이 없다");
            }

            return found;
        }

        private static void AddPaw(RectTransform parent, float size, Color color)
        {
            Image paw = CreateImage(parent, "Paw", color);
            paw.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderStickPaw.PawSpritePath);
            paw.preserveAspect = true;
            paw.raycastTarget = false;
            Place(paw.rectTransform, Vector2.zero, Vector2.one * size * PawRatio);
        }

        // 조이스틱과 동작 버튼은 가상 게임패드에 쓴다. UI 모듈이 그 스틱으로 버튼 사이를 옮겨 다니고 동작 버튼(남쪽 버튼)으로 고른 UI 를 누르지 않게
        // Game 씬의 UI 모듈에서 방향·확인·취소 액션을 뗀다. 창 안의 버튼은 포인터로만 누른다 (키보드의 창 조작은 S6b 가 우리 액션으로 한다).
        private static void DetachUiNavigation(InputSystemUIInputModule module)
        {
            module.move = null;
            module.submit = null;
            module.cancel = null;
        }
    }
}
