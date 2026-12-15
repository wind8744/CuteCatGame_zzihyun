using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Cats;
using CatGames.Core.Settings;
using CatGames.Core;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 두 엄지 조작의 반응 (M10d R2): 빈 누름의 갸웃, 눌린 버튼의 고리, 밭일 칸마다의 통 튐과 흙 조각, 첫 만남의 쉬는 자리 원판,
    /// 설정 창의 조작 손(좌우 반전)과 그 저장, 집 북쪽 줄의 꺾쇠가 위 HUD 띠 아래에 오는 카메라.
    /// </summary>
    public sealed class TwoThumbFeedbackTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string FarmRegionId = "Farm";
        private const string PictureName = "Picture";
        private const string RingName = "PressRing";
        private const string PawName = "Paw";
        private const string BaseName = "Base";
        private const string GearName = "Settings";
        private const string SettingsPanelName = "UI_Settings";
        private const string HandButtonPath = "Content/Window/HandButton";
        private const int RightHandIndex = 0;
        private const int LeftHandIndex = 1;
        private const int EmptyFinger = 5;
        private const int ZoneFinger = 6;
        private const float BitGoneSeconds = 0.4f;
        private const float ViewportTolerance = 0.01f;
        private const string LeftHandedMarker = "\"_leftHanded\":true";
        private const string RightHandedMarker = "\"_leftHanded\":false";

        // 빈 월드를 누를 자리 (화면 비율): 조이스틱 구역(왼쪽 45%) 밖, 위 HUD 와 아래 뭉치 사이.
        private static readonly Vector2 EmptyWorldRatio = new Vector2(0.62f, 0.55f);

        // 조이스틱 구역 안의 자리 (화면 비율).
        private static readonly Vector2 ZoneRatio = new Vector2(0.2f, 0.35f);

        private readonly Vector2Int _villageStart = new Vector2Int(7, 2);
        private readonly Vector2Int _farmStart = new Vector2Int(4, 11);
        private readonly Vector2Int _soil = new Vector2Int(5, 11);
        private readonly Vector2Int _homeBedSide = new Vector2Int(1, 4);
        private readonly Vector2Int _belowBookshelf = new Vector2Int(3, 5);

        [UnityTest]
        public IEnumerator EmptyPress_TiltsCatOnce_AndCountsRefusal()
        {
            yield return LoadWild(false, VillageRegionId, _villageStart, SeededDay, SeededMinute, null);
            StandFacing(_villageStart, Vector2Int.down);
            yield return null;
            Assert.IsFalse(Player.Offer.HasAction, "전제: 시작 칸 아래에는 할 일이 없다");
            PlayerCues cues = FindCues();
            int tilts = cues.TiltCount;
            int refused = Player.RefusedCount;

            HoldAct();
            yield return null;
            yield return null;
            Assert.AreEqual(refused + 1, Player.RefusedCount, "빈 누름을 세지 않았다");
            Assert.AreEqual(tilts + 1, cues.TiltCount, "빈 누름에 고양이가 갸웃하지 않았다");
            Assert.IsTrue(Player.GetComponent<CatAnimator>().IsNudging, "갸웃이 그림에 보이지 않는다");
            ReleaseAct();
            yield return null;
            Assert.AreEqual(refused + 1, Player.RefusedCount, "누른 채 두는 동안 빈 누름을 더 셌다");
        }

        [UnityTest]
        public IEnumerator ActionButton_WhilePressed_ShowsRingOutsideRim()
        {
            yield return LoadGameFrozen();
            ActionPadButton button = Object.FindAnyObjectByType<ActionPadButton>();
            Assert.IsNotNull(button, "동작 버튼이 없다");
            var picture = (RectTransform)button.transform.Find(PictureName);
            var ring = (RectTransform)button.transform.Find(RingName);
            Assert.IsNotNull(ring, "눌림 고리가 없다");
            Assert.IsFalse(button.IsRingShown, "누르기 전에 고리가 보인다");
            Assert.Greater(ring.rect.width, picture.rect.width, "고리가 버튼 그림의 테 바깥이 아니다");

            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, picture.TransformPoint(picture.rect.center));
            PlayModeTestHelpers.QueueTouch(ControlTouch, EmptyFinger, TouchPhase.Began, point);
            yield return null;
            yield return null;
            Assert.IsTrue(button.IsRingShown, "누른 동안 고리가 없다");
            PlayModeTestHelpers.QueueTouch(ControlTouch, EmptyFinger, TouchPhase.Ended, point);
            yield return null;
            yield return null;
            Assert.IsFalse(button.IsRingShown, "뗐는데 고리가 남았다");
        }

        [UnityTest]
        public IEnumerator SoilCell_Worked_BumpsCatKicksBitAndDoesNotAllocate()
        {
            yield return LoadWild(
                false, FarmRegionId, _farmStart, SeededDay, SeededMinute, PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection));
            PlayerCues cues = FindCues();
            int bumps = cues.BumpCount;
            Assert.AreEqual(0, cues.ActiveBitCount, "전제: 조각이 없다");

            Assert.IsTrue(UseCell(_soil), "흙을 갈지 못했다");
            yield return PlayModeTestHelpers.WaitUntil(() => cues.BumpCount > bumps, "간 칸의 반응");
            Assert.AreEqual(bumps + 1, cues.BumpCount, "한 칸에 한 번 튄다");
            Assert.AreEqual(1, cues.ActiveBitCount, "흙 조각이 없다");
            Assert.IsTrue(Player.GetComponent<CatAnimator>().IsNudging, "고양이가 튀지 않았다");

            Action lateUpdate = PrivateAction(cues, "LateUpdate");
            lateUpdate();
            Assert.That(() => lateUpdate(), Is.Not.AllocatingGCMemory());

            yield return new WaitForSeconds(BitGoneSeconds);
            Assert.AreEqual(0, cues.ActiveBitCount, "흙 조각이 사라지지 않았다");
        }

        [UnityTest]
        public IEnumerator RestHint_UntilFirstWalk_SitsInSafeCornerAndBouncesOnEmptyPress()
        {
            yield return LoadGameFrozen();
            StickRestHint hint = Object.FindAnyObjectByType<StickRestHint>();
            Assert.IsNotNull(hint, "쉬는 자리 원판이 없다");
            FloatingStick stick = Object.FindAnyObjectByType<FloatingStick>();
            yield return null;
            Assert.IsTrue(hint.IsShown, "첫 걸음 전인데 쉬는 자리 원판이 없다");

            // 자리: 조이스틱 구역의 왼쪽 아래, 화면 안이다.
            var disc = (RectTransform)hint.transform;
            Vector2 center = RectTransformUtility.WorldToScreenPoint(null, disc.TransformPoint(disc.rect.center));
            Assert.Less(center.x, Screen.width * 0.25f, "원판이 왼쪽 아래 구석이 아니다");
            Assert.Less(center.y, Screen.height * 0.4f, "원판이 아래쪽이 아니다");
            Vector3[] corners = new Vector3[4];
            disc.GetWorldCorners(corners);
            Assert.GreaterOrEqual(corners[0].x, 0f, "원판이 화면 왼쪽 밖이다");
            Assert.GreaterOrEqual(corners[0].y, 0f, "원판이 화면 아래 밖이다");

            // 넣은 누름이 어느 프레임에 처리되는지는 정해져 있지 않다 (배치 모드에서 한 프레임 늦기도 한다). 그리고 코루틴은 Update 뒤 LateUpdate 앞에 깨어나서,
            // 조이스틱이 잡힌 바로 그 프레임에는 원판의 LateUpdate 가 아직 돌지 않았다. 그래서 프레임 수가 아니라 조건으로 기다린다.

            // 빈 월드 누름: 한 번 튄다.
            var empty = new Vector2(Screen.width * EmptyWorldRatio.x, Screen.height * EmptyWorldRatio.y);
            Assert.IsEmpty(UiHitsAt(empty), "전제: 빈 월드 자리가 UI 밑이다");
            PlayModeTestHelpers.QueueTouch(ControlTouch, EmptyFinger, TouchPhase.Began, empty);
            yield return PlayModeTestHelpers.WaitUntil(() => hint.BounceCount > 0, "빈 월드를 누르면 원판이 튐");
            PlayModeTestHelpers.QueueTouch(ControlTouch, EmptyFinger, TouchPhase.Ended, empty);
            yield return WaitForTouchPressed(false, "빈 월드의 손가락을 뗌");
            Assert.AreEqual(1, hint.BounceCount, "빈 월드를 한 번 눌렀는데 원판이 한 번 튀지 않았다");

            // 구역 안 누름: 튀지 않고, 진짜 원판이 뜬 동안 숨는다.
            var inZone = new Vector2(Screen.width * ZoneRatio.x, Screen.height * ZoneRatio.y);
            PlayModeTestHelpers.QueueTouch(ControlTouch, ZoneFinger, TouchPhase.Began, inZone);
            yield return PlayModeTestHelpers.WaitUntil(() => stick.IsHeld, "조이스틱 구역을 누르면 조이스틱이 잡힘");
            yield return PlayModeTestHelpers.WaitUntil(() => !hint.IsShown, "조이스틱을 쥔 동안 쉬는 자리 원판이 숨음");
            Assert.IsTrue(stick.IsHeld, "전제: 조이스틱을 쥔 채다");
            Assert.AreEqual(1, hint.BounceCount, "조이스틱 구역의 누름에 튀었다");
            PlayModeTestHelpers.QueueTouch(ControlTouch, ZoneFinger, TouchPhase.Ended, inZone);
            yield return PlayModeTestHelpers.WaitUntil(() => !stick.IsHeld, "손가락을 떼면 조이스틱이 풀림");
            yield return PlayModeTestHelpers.WaitUntil(() => hint.IsShown, "아직 걷지 않았으니 쉬는 자리 원판이 다시 보임");
            Assert.IsFalse(hint.IsDismissed, "걷지 않았는데 안내가 끝났다");

            // 한 번 걸으면 이 판에서는 다시 보이지 않는다.
            HoldStick(Vector2.right);
            yield return PlayModeTestHelpers.WaitUntil(() => hint.IsDismissed, "걸으면 안내가 끝남");
            ReleaseStick();
            yield return null;
            Assert.IsFalse(hint.IsShown, "걸었는데 원판이 보인다");

            // 걸은 뒤의 빈 월드 누름: 그 누름이 들어온 것을 확인한 뒤에 튀지 않았는지 본다.
            PlayModeTestHelpers.QueueTouch(ControlTouch, EmptyFinger, TouchPhase.Began, empty);
            yield return WaitForTouchPressed(true, "걸은 뒤 빈 월드를 누름");
            yield return null;
            PlayModeTestHelpers.QueueTouch(ControlTouch, EmptyFinger, TouchPhase.Ended, empty);
            yield return WaitForTouchPressed(false, "걸은 뒤 빈 월드의 손가락을 뗌");
            Assert.AreEqual(1, hint.BounceCount, "걸은 뒤에도 튀었다");
            Assert.IsFalse(hint.IsShown, "걸은 뒤의 누름에 원판이 다시 보인다");
        }

        [UnityTest]
        public IEnumerator StickDiscs_OverCat_FadeAndHidePaw_WithoutAllocating()
        {
            // M10d R3: 구석에 선 고양이가 쉬는 자리 원판이나 진짜 원판 밑에 깔리지 않는다. 원판이 더 흐려지고 쉬는 자리 원판은 발바닥을 숨긴다.
            yield return LoadGameFrozen();
            StickRestHint hint = Object.FindAnyObjectByType<StickRestHint>();
            FloatingStick stick = Object.FindAnyObjectByType<FloatingStick>();
            ControlSettings controls = PlayModeTestHelpers.FindLoadedAsset<ControlSettings>();
            var disc = (RectTransform)hint.transform;
            Transform paw = disc.Find(PawName);
            Assert.IsNotNull(paw, "쉬는 자리 원판에 발바닥이 없다");
            yield return null;
            Assert.IsTrue(hint.IsShown, "전제: 첫 걸음 전이다");
            Assert.IsFalse(hint.IsCoveringWatched, "전제: 시작 자리의 고양이는 원판 밑이 아니다");
            CanvasGroup hintGroup = hint.GetComponent<CanvasGroup>();
            Assert.AreEqual(controls.StickHintAlpha, hintGroup.alpha, ViewportTolerance, "전제: 덮지 않으면 원래의 비침");

            // 고양이를 원판 가운데 밑으로 옮긴다 ([정지] 라 카메라는 그대로다).
            Vector2 center = RectTransformUtility.WorldToScreenPoint(null, disc.TransformPoint(disc.rect.center));
            Camera camera = Camera.main;
            Vector3 under = camera.ScreenToWorldPoint(new Vector3(center.x, center.y, -camera.transform.position.z));
            Mover.Teleport(new Vector3(under.x, under.y - controls.StickCoverHeight, 0f));
            yield return null;
            Assert.IsTrue(hint.IsCoveringWatched, "고양이가 원판 밑인데 덮었다고 보지 않는다");
            Assert.Less(hintGroup.alpha, controls.StickHintAlpha, "고양이를 덮었는데 원판이 더 흐려지지 않았다");
            Assert.Greater(hintGroup.alpha, 0f, "덮어도 원판은 남는다 (자리 안내)");
            Assert.IsFalse(paw.gameObject.activeSelf, "고양이를 덮었는데 발바닥이 남았다");
            Action hintLateUpdate = PrivateAction(hint, "LateUpdate");
            hintLateUpdate();
            Assert.That(() => hintLateUpdate(), Is.Not.AllocatingGCMemory());

            // 그 자리에 엄지를 대면 진짜 원판이 고양이를 덮고, 그 원판도 흐려진다.
            PlayModeTestHelpers.QueueTouch(ControlTouch, ZoneFinger, TouchPhase.Began, center);
            yield return null;
            yield return null;
            Assert.IsTrue(stick.IsHeld, "전제: 조이스틱이 잡혔다");
            Assert.IsTrue(stick.IsCoveringWatched, "진짜 원판이 고양이를 덮었는데 덮었다고 보지 않는다");
            CanvasGroup baseGroup = stick.transform.Find(BaseName).GetComponent<CanvasGroup>();
            Assert.AreEqual(controls.StickCoverAlpha, baseGroup.alpha, ViewportTolerance, "고양이를 덮은 진짜 원판이 흐려지지 않았다");
            Action stickLateUpdate = PrivateAction(stick, "LateUpdate");
            stickLateUpdate();
            Assert.That(() => stickLateUpdate(), Is.Not.AllocatingGCMemory());
            PlayModeTestHelpers.QueueTouch(ControlTouch, ZoneFinger, TouchPhase.Ended, center);
            yield return null;
            yield return null;

            // 고양이가 비켜나면 되돌아온다.
            StandAt(_villageStart);
            yield return null;
            Assert.IsFalse(hint.IsCoveringWatched, "고양이가 비켰는데 덮었다고 본다");
            Assert.AreEqual(controls.StickHintAlpha, hintGroup.alpha, ViewportTolerance, "비켰는데 원래의 비침으로 돌아오지 않았다");
            Assert.IsTrue(paw.gameObject.activeSelf, "비켰는데 발바닥이 돌아오지 않았다");
        }

        [UnityTest]
        public IEnumerator HandButtons_InSettings_MirrorHudInPlaceAndSave()
        {
            yield return LoadGameFrozen();
            Transform hud = GameObject.Find(HudCanvasName).transform;
            HudMirror mirror = hud.GetComponent<HudMirror>();
            Assert.IsNotNull(mirror, "HUD 에 좌우 반전이 없다");
            Assert.IsFalse(mirror.IsMirrored, "처음에는 오른손 조작이다");
            var zone = (RectTransform)hud.Find(StickZoneName);
            var action = (RectTransform)hud.Find(ActionButtonName);

            hud.Find(GearName).GetComponent<Button>().onClick.Invoke();
            Transform panel = hud.Find(SettingsPanelName);
            Assert.IsNotNull(panel, "설정 창이 없다");
            HandButton(panel, LeftHandIndex).onClick.Invoke();
            Canvas.ForceUpdateCanvases();

            Assert.IsTrue(Services.Get<DeviceSettings>().IsLeftHanded, "왼손 조작이 기기 설정에 없다");
            Assert.IsTrue(mirror.IsMirrored, "HUD 가 그 자리에서 바뀌지 않았다");
            Assert.Greater(ScreenCenterX(zone), Screen.width * 0.5f, "조이스틱 구역이 오른쪽으로 가지 않았다");
            Assert.Less(ScreenCenterX(action), Screen.width * 0.5f, "동작 버튼이 왼쪽으로 가지 않았다");
            string section = PlayModeTestHelpers.ReadSection(Path.Combine(SaveDirectory, GameServices.SettingsFolderName), DeviceSettings.SectionId);
            StringAssert.Contains(LeftHandedMarker, section, "왼손 조작이 저장되지 않았다");

            HandButton(panel, RightHandIndex).onClick.Invoke();
            Canvas.ForceUpdateCanvases();
            Assert.IsFalse(mirror.IsMirrored, "오른손으로 되돌아가지 않았다");
            Assert.Less(ScreenCenterX(zone), Screen.width * 0.5f, "조이스틱 구역이 왼쪽으로 돌아오지 않았다");
            section = PlayModeTestHelpers.ReadSection(Path.Combine(SaveDirectory, GameServices.SettingsFolderName), DeviceSettings.SectionId);
            StringAssert.Contains(RightHandedMarker, section, "오른손 조작이 저장되지 않았다");
        }

        [UnityTest]
        public IEnumerator HomeNorthRow_Bracket_StaysBelowTopHudBand()
        {
            yield return LoadHome(true, _homeBedSide, null, PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(0));
            ActionTargetMark mark = Object.FindAnyObjectByType<ActionTargetMark>(FindObjectsInactive.Include);
            CameraFollow follow = Object.FindAnyObjectByType<CameraFollow>();
            ControlSettings controls = PlayModeTestHelpers.FindLoadedAsset<ControlSettings>();
            StandFacing(_belowBookshelf, Vector2Int.up);
            yield return null;
            yield return null;
            Assert.IsTrue(mark.IsVisible, "전제: 책장에 꺾쇠가 있다");
            follow.SnapToTarget();

            Camera camera = follow.GetComponent<Camera>();
            Rect outline = mark.Outline;
            float top = camera.WorldToViewportPoint(new Vector3(outline.center.x, outline.yMax, 0f)).y;
            Assert.LessOrEqual(top, 1f - controls.CameraTopBand + ViewportTolerance, "책장의 꺾쇠가 위 HUD 띠 밑에 들어갔다");
            float cat = camera.WorldToViewportPoint(Player.transform.position).y;
            Assert.Greater(cat, 0f, "카메라를 올리다 고양이가 화면 밖으로 나갔다");
        }

        private static PlayerCues FindCues()
        {
            PlayerCues cues = Object.FindAnyObjectByType<PlayerCues>();
            Assert.IsNotNull(cues, "플레이어 반응이 없다. 월드 빌더를 다시 돌린다");
            return cues;
        }

        private static Button HandButton(Transform panel, int index)
        {
            Transform button = panel.Find(HandButtonPath + index);
            Assert.IsNotNull(button, "조작 손 버튼이 없다: " + index);
            return button.GetComponent<Button>();
        }

        private static float ScreenCenterX(RectTransform rect)
        {
            return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)).x;
        }

        // 넣은 터치가 입력 시스템에 들어올(또는 떼어질) 때까지 기다린다. 누름을 듣는 쪽의 콜백은 그 갱신 안에서 이미 불렸다.
        private IEnumerator WaitForTouchPressed(bool isPressed, string description)
        {
            return PlayModeTestHelpers.WaitUntil(() => ControlTouch.primaryTouch.press.isPressed == isPressed, description);
        }

        private static List<RaycastResult> UiHitsAt(Vector2 screenPoint)
        {
            var pointer = new PointerEventData(EventSystem.current) { position = screenPoint };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            return hits;
        }

        private static Action PrivateAction(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, target.GetType().Name + "." + methodName + " 이 없다");
            return (Action)Delegate.CreateDelegate(typeof(Action), target, method);
        }
    }
}
