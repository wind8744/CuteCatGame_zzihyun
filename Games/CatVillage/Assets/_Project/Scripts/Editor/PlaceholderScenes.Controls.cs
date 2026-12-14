using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.UI;
using static CatGames.CatVillage.Editor.EditorAssetUtil;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 두 엄지 조작의 시안 (M10d S0): 조작 수치 에셋(SO_ControlSettings_Main), HUD 의 떠 있는 조이스틱 구역과 동작 버튼.
    /// 탭 길과 함께 있다. 자리와 그림은 S6a 에서 고른 시안대로 다시 놓는다.
    /// </summary>
    internal static partial class PlaceholderScenes
    {
        internal const string ControlSettingsAssetPath = PlaceholderWorldBuilder.DataFolder + "/SO_ControlSettings_Main.asset";

        /// <summary>조이스틱 구역과 동작 버튼의 이름 (테스트가 이 이름으로 찾는다).</summary>
        internal const string StickZoneName = "UI_Stick";
        internal const string ActionButtonName = "UI_ActionButton";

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

        // 동작 버튼은 핫바·지도 버튼 줄 위다. 그림의 오른쪽 변이 핫바와 같은 여백에 오고, 누르는 영역은 그림 둘레로 고르게 넓다.
        private const float ActionButtonGap = 24f;

        // 손잡이는 원판 반지름의 이 비율이 지름이다. 발바닥은 손잡이 그림의 이 비율이다. 동작 버튼의 아이콘은 버튼 그림의 이 비율이다.
        private const float StickKnobRatio = 0.9f;
        private const float PawRatio = 0.55f;
        private const float ActionIconRatio = 0.62f;

        // 할 일이 없을 때 아이콘(발바닥)의 비침. 숨기지 않고 흐리게 둔다 (엄지의 기준점).
        private const float ActionEmptyAlpha = 0.3f;

        // 원판과 손잡이의 크림색과 비침. 동작 버튼의 발바닥은 글자색(갈색)이다.
        private static readonly Color StickBaseColor = new Color(1f, 0.97f, 0.9f, 0.35f);
        private static readonly Color StickKnobColor = new Color(1f, 0.97f, 0.9f, 0.9f);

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

            Image knob = CreateImage(rect, "Knob", StickKnobColor);
            knob.sprite = disc;
            knob.raycastTarget = false;
            float knobSize = settings.StickRadius * StickKnobRatio;
            PlaceAt(knob.rectTransform, Vector2.zero, Vector2.zero, Vector2.one * knobSize);
            knob.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            AddPaw(knob.rectTransform, knobSize, UiStyle.Current.Text);

            var stick = zone.gameObject.AddComponent<FloatingStick>();
            SetObject(stick, "_settings", settings);
            SetObject(stick, "_base", stickBase.rectTransform);
            SetObject(stick, "_knob", knob.rectTransform);
            return stick;
        }

        // 동작 버튼: 오른쪽, 핫바·지도 줄 위. 투명한 누르는 영역(지름 ActionButtonHitSize) 안에 크림 원판과 할 일의 아이콘이 있다.
        // 아이콘은 ActionKind 마다 하나 (UiKit.KindIcon 의 표). 할 일이 없으면 흐린 발바닥이다.
        private static ActionPadButton CreateActionButton(Transform parent, ControlSettings settings)
        {
            Image hit = CreateImage(parent, ActionButtonName, new Color(1f, 1f, 1f, 0f));
            hit.raycastTarget = true;
            float hitSize = settings.ActionButtonHitSize;
            float bottom = HotbarEdgeMargin + HotbarToggleHeight + ActionButtonGap;
            PlaceAt(hit.rectTransform, new Vector2(1f, 0f),
                new Vector2(-(HotbarEdgeMargin + settings.ActionButtonSize * 0.5f) + hitSize * 0.5f, bottom), Vector2.one * hitSize);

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
            return button;
        }

        private static void AddPaw(RectTransform parent, float size, Color color)
        {
            Image paw = CreateImage(parent, "Paw", color);
            paw.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderFarmMarks.PawSpritePath);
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
