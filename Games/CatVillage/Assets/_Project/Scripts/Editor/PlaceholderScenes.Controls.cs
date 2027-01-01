using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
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

        /// <summary>동작 버튼의 원판이 쉬고 있을 때의 자리 (그림이 없는 빈 자리. 눌려도 크기가 그대로다).</summary>
        internal const string ActionFootprintName = "Footprint";

        /// <summary>첫 만남의 쉬는 자리 원판 (조이스틱 구역의 자식).</summary>
        internal const string StickRestHintName = "RestHint";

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
        private const float CompanionOfferSeconds = 0.5f;

        // 공방의 설비 (M11b S18): 넣기를 쥐고 있을 때 이어 넣는 간격, 꺼낸 뒤 손을 떼고 넣기가 뜰 때까지의 틈 (실제 시간, 초),
        // 옅은 제안 (곁의 동반, 곁의 설비로 돌아서기) 의 꺾쇠와 버튼 그림에 곱하는 비침.
        private const float LoadRepeatSeconds = 0.4f;
        private const float LoadAfterCollectSeconds = 0.35f;
        private const float SoftOfferAlpha = 0.55f;
        // 동작 버튼은 가장 작은 폰(SE 가로)에서 72 pt, 누르는 영역 88 pt (사용자 결정 §9 168). 1 단위 ≈ 0.3473 pt.
        private const float ActionButtonSize = 208f;
        private const float ActionButtonHitSize = 254f;
        private const float ActionPressedScale = 0.9f;

        // 첫 누름 전에 안내가 버튼을 튀게 할 때 (M10f S4): 그림의 배율과 두 번 튀는 시간 (실제 시간, 초). 고리(바깥 16)에 닿지 않는다.
        private const float NudgePopScale = 1.14f;
        private const float NudgePopSeconds = 0.6f;

        // 대상 표시(꺾쇠)의 여백·숨쉬기·튐 (칸, 초).
        private const float MarkPadding = 0.04f;
        private const float MarkPulseDistance = 0.03f;
        private const float MarkPulseSeconds = 1.2f;
        private const float MarkPopDistance = 0.12f;
        private const float MarkPopSeconds = 0.18f;

        // 지역 구석에 선 고양이를 조작 뭉치 위로 올릴 때 뭉치의 윗변·왼변에서 둘 여백 (칸). 고양이의 중심과 몸 대부분이 버튼 밖에 온다.
        private const float CameraHudMargin = 0.35f;

        // 뭉치의 안쪽 변에서 이만큼(칸) 바깥부터 카메라가 내려가기 시작한다 (M11 R1). 내려갈 높이가 0.7 칸쯤이라 걸음의 절반보다 느리게 내려간다.
        private const float CameraHudBlend = 1.5f;

        // 고양이 대상의 꺾쇠 여백 (칸, M10d R2): 꺾쇠 팔의 굵기(약 0.06)보다 넉넉해 귀·꼬리에 닿지 않는다.
        private const float MarkPicturePadding = 0.14f;

        // 꺾쇠의 가장 짧은 변 (칸, M11c S22b): 팔 하나가 0.26 칸이라 이보다 작으면 팔끼리 붙어 닫힌 상자로 보인다.
        private const float MarkMinSide = 0.8f;

        // 위 HUD 띠(시계·재화 줄)의 높이 (화면 비율, 판 아래 여유 포함). 집 북쪽 시설의 꺾쇠가 이 밑으로 들어가지 않게 카메라가 오른다 (M10d R2).
        // 0.12 는 SE 에서 꺾쇠 팔이 시계 판에 닿았다 (캡처).
        private const float CameraTopBand = 0.14f;

        // 집의 틀 (M10g, 결정 205): 화면보다 작은 방을 위 띠에 맞추고 조작 뭉치의 반대쪽으로 붙인다. false 면 M10g 전처럼 가운데다.
        private const bool IsRoomFramed = true;

        // 북쪽 줄의 시설 가운데 가장 높은 꺾쇠의 윗변이 격자의 윗변 (y 7) 에서 내려온 거리 (칸). 실측 6.80: 시설 그림의 그물 윗변 6.76 (보이는 75 px 보다 조금 넉넉하다)
        // + 꺾쇠의 여백 0.04. 방의 화면 윗변은 이 윗변 + 위 띠 (7.5 × 0.14 = 1.05) = 7.85 다. 시설 그림의 키를 바꾸면 HomeFrameTests 가 알린다.
        private const float RoomMarkDrop = 0.2f;

        // 방의 바깥 열이 Safe Area 밖으로 나가도 되는 폭 (칸). 0 이면 격자의 끝 (x 0) 에서 멈춘다.
        // 0.7 (방의 그림 끝까지) 과 견주어 0 으로 두었다 (M10g S5): 16:9 의 처음 집에서 구석 규칙이 0.04 → 0 칸이 되지만, 4:3 에서 첫 자리의 친구가
        // 지도 버튼에 22 % 가리고 긴 목표의 판이 작업대의 꺾쇠를 덮는다. 넓힌 집의 구석에서 내려가는 가장 큰 양은 같다 (내려가는 칸의 수만 준다).
        private const float RoomWallSlack = 0f;

        // 빈 누름·거절의 갸웃, 밭일 칸마다의 통 튐과 흙·물 조각 (M10d R2). 조각은 설계 기준의 0.2 초.
        private const float RefuseTiltDegrees = 10f;
        private const float RefuseTiltSeconds = 0.32f;
        private const float WorkBumpHeight = 0.06f;
        private const float WorkBumpSeconds = 0.16f;
        private const float WorkBitSeconds = 0.2f;
        private const float WorkBitRise = 0.25f;

        // 밟는 가구 위에서 쉬기 (M10h S6). 알림은 1.5초 떠 있고 늦은 힌트는 20초다 (PlaceholderGuide, PlaceholderFarming).
        // 4초에서 줄였다 (S8): 어떤 입력이든 그 프레임에 깨므로 일찍 눕는 것은 잃는 것이 없고, 4초는 깔개 위에 서 본 사람이 눕기 전에 떠날 만큼 길었다.
        // 안내의 한 줄 (3초) 을 읽는 끝자락에 눕는 것은 받아들인다.
        private const float RestDelaySeconds = 2.5f;
        private const float RestSettleSeconds = 0.25f;
        private const float RestWakeSeconds = 0.16f;
        private const float RestHopHeight = 0.12f;

        // 첫 만남의 쉬는 자리 원판 (M10d R2): 비침, 빈 월드를 누를 때 튀는 높이·시간, 구역 모서리에서의 거리 (캔버스 단위).
        private const float StickHintAlpha = 0.5f;
        private const float StickHintBounceDistance = 36f;
        private const float StickHintBounceSeconds = 0.35f;
        private const float StickHintInset = 70f;

        // 조이스틱 구역 안의 짧은 누름 (M10f 고침 1). 왼쪽 절반의 작물을 직접 누른 것과 걸으려고 댄 엄지를 가른다.
        private const float StickTapSeconds = 0.3f;

        // 원판이 고양이를 덮을 때 곱하는 비침과, 덮는지 볼 고양이 몸의 가운데 높이 (칸, 발에서) (M10d R3).
        private const float StickCoverAlpha = 0.3f;
        private const float StickCoverHeight = 0.6f;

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

        // 먹이 주기의 딱지 (M11b S18): 버튼 그림의 오른쪽 위 테에 걸친 작은 원판과 그 안의 아이템 그림. 원판과 그림의 지름은 버튼 그림의 이 비율이고,
        // 가운데는 버튼의 가운데에서 버튼 반지름의 이 비율만큼 오른쪽 위다 (왼쪽 위 바깥은 글쇠 이름의 자리다).
        private const float ActionBadgeRatio = 0.42f;
        private const float ActionBadgeIconRatio = 0.3f;
        private const float ActionBadgeOffsetRatio = 0.68f;

        // 할 일이 없을 때: 아이콘은 따뜻한 베이지 발바닥(그림 자체의 색), 원판은 불투명한 베이지 원판과 옅은 테(UiKit.HudDiscIdle)다.
        // 숨기지 않는다 (엄지의 기준점, M10d R2). 비치게 두면 뒤의 덤불 선이 비쳐 얼룩졌다 (M10d R3).

        // 눌림 고리: 그림 테두리에서 바깥으로 떨어진 거리 (캔버스 단위, 고리 굵기 포함)와 색 (UI 키트의 갈색 테를 조금 밝게).
        private const float ActionRingSpread = 16f;
        private static readonly Color ActionRingColor = new Color(1f, 0.93f, 0.8f, 1f);

        // 키 표시: 버튼의 왼쪽 위 바깥에 놓인 작은 크림 알약과 글쇠 이름 (마지막 입력이 키보드일 때만 보인다).
        // 넓은 것은 "Space"·"스페이스", 좁은 것은 글자 하나다. 알약의 오른쪽 아래 모서리가 둥근 버튼이면 테두리의 왼쪽 위(135°) 점에서,
        // 든 것 칸이면 귀의 왼변과 칸의 윗변에서 KeyHintGap 만큼 떨어진다 (M10d R2: 알약이 테두리·펼침 꺾쇠에 붙어 있었다).
        private const float KeyHintHeight = 52f;
        private const float KeyHintLetterWidth = 52f;
        private const float KeyHintWideWidth = 150f;
        private const float KeyHintFontSize = 30f;
        private const float KeyHintGap = 8f;

        // 든 것 칸의 "I" 알약은 귀의 왼변에서 더 띄운다: 8 로는 SE 에서 알약과 귀의 테가 붙어 보였다 (6 단위 ≈ SE 4 px, M10d R3).
        private const float KeyHintBagExtraGap = 6f;
        private const float Diagonal = 0.70710678f;

        // 원판과 손잡이의 크림색과 비침. 동작 버튼의 발바닥은 글자색(갈색)이다.
        // 원판 바탕은 반쯤 비친다 (월드가 보이게). 테는 불투명한 두 겹(크림·갈색)이라 어떤 바닥에서도 같은 색으로 읽힌다 (M10d R3).
        private static readonly Color StickBaseColor = new Color(1f, 0.97f, 0.9f, 0.5f);
        private static readonly Color StickKnobColor = new Color(1f, 1f, 1f, 0.92f);

        // 쉬는 자리 원판은 진짜 원판보다 짙은 크림이다 (비침은 CanvasGroup 의 StickHintAlpha 가 정한다).
        private static readonly Color StickHintDiscColor = new Color(1f, 0.97f, 0.9f, 0.9f);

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
            SetFloat(settings, "_companionOfferSeconds", CompanionOfferSeconds);
            SetFloat(settings, "_loadRepeatSeconds", LoadRepeatSeconds);
            SetFloat(settings, "_loadAfterCollectSeconds", LoadAfterCollectSeconds);
            SetFloat(settings, "_softOfferAlpha", SoftOfferAlpha);
            SetFloat(settings, "_actionButtonSize", ActionButtonSize);
            SetFloat(settings, "_actionButtonHitSize", ActionButtonHitSize);
            SetFloat(settings, "_nudgePopScale", NudgePopScale);
            SetFloat(settings, "_nudgePopSeconds", NudgePopSeconds);
            SetFloat(settings, "_markPadding", MarkPadding);
            SetFloat(settings, "_markPulseDistance", MarkPulseDistance);
            SetFloat(settings, "_markPulseSeconds", MarkPulseSeconds);
            SetFloat(settings, "_markPopDistance", MarkPopDistance);
            SetFloat(settings, "_markPopSeconds", MarkPopSeconds);
            SetFloat(settings, "_cameraHudMargin", CameraHudMargin);
            SetFloat(settings, "_cameraHudBlend", CameraHudBlend);
            SetFloat(settings, "_markPicturePadding", MarkPicturePadding);
            SetFloat(settings, "_markMinSide", MarkMinSide);
            SetFloat(settings, "_cameraTopBand", CameraTopBand);
            SetBool(settings, "_isRoomFramed", IsRoomFramed);
            SetFloat(settings, "_roomMarkDrop", RoomMarkDrop);
            SetFloat(settings, "_roomWallSlack", RoomWallSlack);
            SetFloat(settings, "_refuseTiltDegrees", RefuseTiltDegrees);
            SetFloat(settings, "_refuseTiltSeconds", RefuseTiltSeconds);
            SetFloat(settings, "_workBumpHeight", WorkBumpHeight);
            SetFloat(settings, "_workBumpSeconds", WorkBumpSeconds);
            SetFloat(settings, "_workBitSeconds", WorkBitSeconds);
            SetFloat(settings, "_workBitRise", WorkBitRise);
            SetFloat(settings, "_restDelaySeconds", RestDelaySeconds);
            SetFloat(settings, "_restSettleSeconds", RestSettleSeconds);
            SetFloat(settings, "_restWakeSeconds", RestWakeSeconds);
            SetFloat(settings, "_restHopHeight", RestHopHeight);
            SetFloat(settings, "_stickHintAlpha", StickHintAlpha);
            SetFloat(settings, "_stickHintBounceDistance", StickHintBounceDistance);
            SetFloat(settings, "_stickHintBounceSeconds", StickHintBounceSeconds);
            SetFloat(settings, "_stickHintInset", StickHintInset);
            SetFloat(settings, "_stickTapSeconds", StickTapSeconds);
            SetFloat(settings, "_stickCoverAlpha", StickCoverAlpha);
            SetFloat(settings, "_stickCoverHeight", StickCoverHeight);
        }

        // 떠 있는 조이스틱의 구역: 왼쪽 아래 넓게, 위 띠는 뺀다. 그림이 없는 투명한 판이 누름을 받고, 원판과 손잡이는 댄 동안만 보인다.
        // 떨어지는 무늬 다음, 누르는 HUD 의 맨 아래 형제로 만든다: 같은 자리의 다른 UI 가 먼저 맞고, 창의 막(Blocker)이 뜨면 그 위를 덮는다.
        // 원판이 고양이(watched)를 덮으면 흐리게 한다 (M10d R3). worldCamera 는 고양이를 화면에 옮길 월드 카메라다.
        private static FloatingStick CreateStick(Transform parent, ControlSettings settings, Transform watched, Camera worldCamera)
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

            // 원판의 두 겹 테 (M10d R3, 바깥 크림·안쪽 갈색): 밝은 바닥(집 마루, 모래 길)과 어두운 바닥(숲, 흙)에서 같은 색으로 읽힌다.
            Image stickRim = CreateImage(stickBase.transform, "Rim", Color.white);
            stickRim.sprite = UiKit.Load(UiKit.StickRim);
            stickRim.raycastTarget = false;
            Stretch(stickRim.rectTransform);
            var baseGroup = stickBase.gameObject.AddComponent<CanvasGroup>();
            baseGroup.blocksRaycasts = false;
            baseGroup.interactable = false;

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
            SetObject(stick, "_baseGroup", baseGroup);
            SetObject(stick, "_watched", watched);
            SetObject(stick, "_worldCamera", worldCamera);
            CreateStickRestHint(rect, stick, settings, disc, watched, worldCamera);
            return stick;
        }

        // 첫 만남의 쉬는 자리 원판 (M10d R2): 진짜 원판과 같은 크림 원판·옅은 테·발바닥을 흐리게. 자리는 StickRestHint 가 Safe Area 를 보고 정한다.
        private static void CreateStickRestHint(
            RectTransform zone, FloatingStick stick, ControlSettings settings, Sprite disc, Transform watched, Camera worldCamera)
        {
            Image hint = CreateImage(zone, StickRestHintName, StickHintDiscColor);
            hint.sprite = disc;
            hint.raycastTarget = false;
            PlaceAt(hint.rectTransform, Vector2.zero, Vector2.zero, Vector2.one * settings.StickRadius * 2f);
            hint.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            Image rim = CreateImage(hint.transform, "Rim", Color.white);
            rim.sprite = UiKit.Load(UiKit.StickRim);
            rim.raycastTarget = false;
            Stretch(rim.rectTransform);
            Image paw = AddPaw(hint.rectTransform, settings.StickRadius * StickKnobRatio, UiStyle.Current.Text);

            var group = hint.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            var restHint = hint.gameObject.AddComponent<StickRestHint>();
            SetObject(restHint, "_settings", settings);
            SetObject(restHint, "_stick", stick);
            SetObject(restHint, "_moveAction", PlaceholderWorldBuilder.LoadActionReference(PlaceholderWorldBuilder.MoveActionPath));
            SetObject(restHint, "_pressAction", PlaceholderWorldBuilder.LoadActionReference(PlaceholderWorldBuilder.TapActionPath));
            SetObject(restHint, "_disc", hint.rectTransform);
            SetObject(restHint, "_group", group);
            SetObject(restHint, "_paw", paw.gameObject);
            SetObject(restHint, "_watched", watched);
            SetObject(restHint, "_worldCamera", worldCamera);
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

            // 눌린 동안만 켜지는 고리: 그림 테두리 밖 (엄지가 그림을 덮어도 가장자리로 보인다, M10d R2). 그림은 눌리면 줄어들고 고리는 그대로다.
            Image ring = CreateImage(hit.transform, "PressRing", ActionRingColor);
            ring.sprite = UiKit.Load(UiKit.PressRing);
            ring.raycastTarget = false;
            Place(ring.rectTransform, Vector2.zero, Vector2.one * (settings.ActionButtonSize + ActionRingSpread * 2f));
            ring.enabled = false;

            Image picture = CreateImage(hit.transform, "Picture", Color.white);
            picture.sprite = UiKit.Load(UiKit.HudDisc);
            picture.raycastTarget = false;
            Place(picture.rectTransform, Vector2.zero, Vector2.one * settings.ActionButtonSize);

            // 원판이 쉬고 있을 때의 자리. 그림이 없고 크기가 바뀌지 않는다 (HudCornerReporter 가 잰다).
            var footprint = new GameObject(ActionFootprintName, typeof(RectTransform));
            footprint.transform.SetParent(hit.transform, false);
            Place((RectTransform)footprint.transform, Vector2.zero, Vector2.one * settings.ActionButtonSize);

            Image icon = CreateImage(picture.transform, "Icon", Color.white);
            icon.sprite = UiKit.LoadActionIcon(UiKit.ActionPawEmpty);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            Place(icon.rectTransform, Vector2.zero, Vector2.one * settings.ActionButtonSize * ActionIconRatio);

            // 먹일 아이템이나 빈 밥그릇, 가방의 딱지. 먹이 주기, 배고픔·삐침, 가방을 펼치는 씨앗 고르기가 제안일 때만 켜진다 (그림은 ActionPadButton 이 넣는다).
            Image badge = CreateImage(picture.transform, "ItemBadge", Color.white);
            badge.sprite = UiKit.Load(UiKit.HudDisc);
            badge.raycastTarget = false;
            float badgeOffset = settings.ActionButtonSize * 0.5f * ActionBadgeOffsetRatio;
            Place(badge.rectTransform, new Vector2(badgeOffset, badgeOffset), Vector2.one * settings.ActionButtonSize * ActionBadgeRatio);
            Image badgeIcon = CreateImage(badge.transform, "Icon", Color.white);
            badgeIcon.preserveAspect = true;
            badgeIcon.raycastTarget = false;
            Place(badgeIcon.rectTransform, Vector2.zero, Vector2.one * settings.ActionButtonSize * ActionBadgeIconRatio);
            badge.gameObject.SetActive(false);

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
            SetColor(button, "_emptyColor", Color.white);
            SetObject(button, "_group", group);
            SetObject(button, "_pressRing", ring);
            SetObject(button, "_disc", picture);
            SetObject(button, "_discSprite", picture.sprite);
            SetObject(button, "_emptyDiscSprite", UiKit.Load(UiKit.HudDiscIdle));
            SetObject(button, "_keepHomeIcon", UiKit.LoadActionIcon(UiKit.ActionHome));
            SetObject(button, "_takeAlongIcon", UiKit.LoadActionIcon(UiKit.ActionFollow));
            SetObject(button, "_itemBadge", badge.gameObject);
            SetObject(button, "_itemIcon", badgeIcon);
            SetObject(button, "_emptyBowlIcon", UiKit.LoadActionIcon(UiKit.ActionBowl));
            SetObject(button, "_bagIcon", UiKit.Load(UiKit.Bag));
            SetObject(button, "_catalog", LoadRequiredAsset<ItemCatalog>(PlaceholderFarming.CatalogAssetPath));
            SetObject(button, "_controls", settings);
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
        // 설정 창도 여기다 (M10d R5): 타이틀로는 이 창의 으뜸 일이 아니고, 확인 키(스페이스)는 평소 가장 자주 누르는 동작 키라
        // Esc → 스페이스 → 스페이스로 게임을 나가게 두지 않는다. 타이틀로는 버튼을 직접 누르고, 그 확인 창만 확인 키(예)·취소 키(아니오)를 받는다.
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

        // 조작 뭉치(동작 버튼의 그림, 든 것 칸과 귀, 지도)가 차지한 사각형을 카메라에 알리는 것 (HudCornerReporter).
        // 동작 버튼은 누르는 영역이 아니라 보이는 원판의 자리다 (M10g 고침): 고양이를 가리는 것은 그림이고, 누르는 영역으로 재면 구석에서 0.16 칸을 더 내렸다.
        // 원판 그림 자체는 눌리면 줄어들어 잴 때마다 달라진다. 같은 크기의 움직이지 않는 빈 자리 (ActionFootprintName) 를 잰다.
        private static void AddHudCornerReporter(GameObject hud, ActionPadButton action, HotbarHud hotbar, Button map)
        {
            var reporter = hud.AddComponent<HudCornerReporter>();
            SetObjectArray(reporter, "_pieces", new List<Object>
            {
                action.transform.Find(ActionFootprintName), hotbar.transform.Find("Toggle"), map.transform,
            });
        }

        // 좌우 반전 (M10d R2, HudMirror): 조이스틱 구역, 조작 뭉치 셋, 펼친 판과 "+N" 알약, 키 표시 셋, 안내의 치우침을 거울로 바꾼다.
        // 판·알약·키 표시는 부모 안에서 한쪽 모서리에 붙어 있어 부모와 함께 따로 뒤집는다. 쉬는 자리 원판은 StickRestHint 가 구역의 쪽을 보고 놓는다.
        private static void AddHudMirror(
            GameObject hud, ActionPadButton action, HotbarHud hotbar, Button map, NoticeHud notice, List<Object> keyHints)
        {
            var targets = new List<Object>
            {
                hud.transform.Find(StickZoneName),
                action.transform,
                hotbar.transform,
                hotbar.transform.Find("Panel"),
                hotbar.transform.Find("Gain"),
                map.transform,
                notice.transform,
            };
            for (int i = 0; i < keyHints.Count; i++)
            {
                targets.Add(((GameObject)keyHints[i]).transform);
            }

            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i] == null)
                {
                    throw new System.InvalidOperationException("[Scenes] 좌우 반전의 대상이 없다 (" + i + "번)");
                }
            }

            var mirror = hud.AddComponent<HudMirror>();
            SetObjectArray(mirror, "_targets", targets);
        }

        // 조작 뭉치의 키 표시 셋: 동작 버튼(스페이스), 든 것 칸(I), 지도(M). 동작 버튼의 것은 그림의 자식이라 버튼과 함께 숨고 눌릴 때 함께 줄어든다.
        private static List<Object> CreateKeyHints(ActionPadButton action, HotbarHud hotbar, Button map)
        {
            float actionRim = ActionButtonSize * 0.5f * Diagonal + KeyHintGap;
            float mapRim = HotbarHeldSize * 0.5f * Diagonal + KeyHintGap;
            var toggleCorner = new Vector2(
                -UiKit.TabWidth * 0.5f - KeyHintGap - KeyHintBagExtraGap, HotbarToggleHeight * 0.5f - HotbarTabVisible + KeyHintGap);
            return new List<Object>
            {
                CreateKeyHint(action.transform.Find("Picture"), TextKeys.KeyAct, KeyHintWideWidth, new Vector2(-actionRim, actionRim)),
                CreateKeyHint(hotbar.transform.Find("Toggle"), TextKeys.KeyBag, KeyHintLetterWidth, toggleCorner),
                CreateKeyHint(map.transform, TextKeys.KeyMap, KeyHintLetterWidth, new Vector2(-mapRim, mapRim)),
            };
        }

        // bottomRight: 알약의 오른쪽 아래 모서리 (부모의 가운데에서).
        private static GameObject CreateKeyHint(Transform parent, string key, float width, Vector2 bottomRight)
        {
            if (parent == null)
            {
                throw new System.InvalidOperationException("[Scenes] 키 표시를 붙일 곳이 없다: " + key);
            }

            Image pill = CreatePillImage(parent, KeyHintName);
            pill.raycastTarget = false;
            RectTransform pillRect = pill.rectTransform;
            pillRect.anchorMin = new Vector2(0.5f, 0.5f);
            pillRect.anchorMax = new Vector2(0.5f, 0.5f);
            pillRect.pivot = new Vector2(1f, 0f);
            pillRect.anchoredPosition = bottomRight;
            pillRect.sizeDelta = new Vector2(width, KeyHintHeight);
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

        private static Image AddPaw(RectTransform parent, float size, Color color)
        {
            Image paw = CreateImage(parent, "Paw", color);
            paw.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderStickPaw.PawSpritePath);
            paw.preserveAspect = true;
            paw.raycastTarget = false;
            Place(paw.rectTransform, Vector2.zero, Vector2.one * size * PawRatio);
            return paw;
        }

        // 조이스틱과 동작 버튼은 가상 게임패드에 쓴다. UI 모듈이 그 스틱으로 버튼 사이를 옮겨 다니고 동작 버튼(남쪽 버튼)으로 고른 UI 를 누르지 않게
        // Game 씬의 UI 모듈은 포인터 액션만 있는 우리 에셋(IA_Ui)을 쓴다. 창 안의 버튼은 포인터로만 누른다 (키보드의 창 조작은 S6b 가 우리 액션으로 한다).
        // 방향·확인·취소의 참조만 떼고 패키지의 기본 에셋을 쓰면 안 된다 (M11b S15, 실측): 그 에셋에는 키보드 바인딩이 남아 있어, OS 가 키보드 설정이 바뀌었다고 알리면
        // (입력기 전환, 하드웨어 키보드 연결) Input System 이 에셋 전체를 다시 묶으며 닿아 있던 손가락을 뗐다가 다시 댄 것으로 만든다.
        // 조이스틱은 그 자리를 새 중심으로 잡아 엄지를 민 채 걸음이 서고, 누르고 있던 동작 버튼은 풀린다.
        private static void UsePointerOnlyUi(InputSystemUIInputModule module)
        {
            const string UiActions = PlaceholderWorldBuilder.UiInputActionsPath;

            // 먼저 비운다. 남은 참조가 있으면 모듈이 이름이 같은 액션의 참조를 씬 안에 새로 만들어, 아래의 에셋 참조가 들어가지 않는다.
            module.UnassignActions();
            module.actionsAsset = LoadRequiredAsset<InputActionAsset>(UiActions);
            module.point = PlaceholderWorldBuilder.LoadActionReference(UiActions, "Ui/Point");
            module.leftClick = PlaceholderWorldBuilder.LoadActionReference(UiActions, "Ui/Click");
            module.scrollWheel = PlaceholderWorldBuilder.LoadActionReference(UiActions, "Ui/ScrollWheel");
        }
    }
}
