using System;
using System.Collections;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UI;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 정산 때의 밤 (M10h S8c): 방에 푸른색을 곱하고 침대 곁을 달빛으로 남긴다 (NightBackdrop, SH_NightBackdrop).
    /// 달빛이 화면 셋 × 두 손 × 집 둘에서 침대 칸에 놓이는지, 그려진 색이 곱하기이고 걷히는 알파를 따르는지, 침대가 없으면 고른 밤인지,
    /// 카메라가 움직이면 따라가는지, 에셋의 머티리얼이 실행 중에 바뀌지 않는지, 매 프레임의 갱신이 할당하지 않는지 본다.
    /// 밤의 꾸밈이 실패해도 (머티리얼이 없다, 카메라가 없다) 날이 넘어가고 정산이 뜨는지도 본다 (M10h S8d).
    /// </summary>
    public sealed class NightMoonlightTests : SceneTestBase
    {
        private const string MoonProperty = "_Moon";
        private const string MoonRadiiProperty = "_MoonRadii";
        private const string MoonLightProperty = "_MoonLight";
        private const string NightColorProperty = "_NightColor";
        private const string MoonColorProperty = "_MoonColor";
        private const int ExpandedLevel = 1;

        // 달빛의 자리와 한 칸의 크기를 화면의 픽셀로 견줄 때의 오차 (px), 그려진 색을 견줄 때의 오차 (0–255 의 한 채널).
        private const float PixelTolerance = 0.5f;
        private const int ColorTolerance = 2;

        // 곱한 결과를 견줄 만큼 밝은 바탕 (0–255 의 가장 밝은 채널).
        private const int BrightEnough = 100;

        // 카메라를 옆으로 미는 거리 (칸) 와 할당을 재며 한 번에 미는 거리.
        private const float CameraPush = 1.5f;
        private const float CameraNudge = 0.01f;

        // 꾸밈이 실패한 채 넘기는 "그동안" 의 날 수.
        private const int AwayDays = 2;

        private readonly Vector2Int _wakeCell = new Vector2Int(1, 4);
        private readonly Vector2Int _elsewhere = new Vector2Int(5, 3);

        // 침대 (1, 5) 에서 대각으로 한 칸 (달빛이 번지는 도중) 과, 달빛이 닿지 않는 방의 반대쪽 구석.
        private readonly Vector2Int _nearCell = new Vector2Int(2, 4);
        private readonly Vector2Int _farCell = new Vector2Int(7, 1);

        private PhoneView _view;
        private Action _lateUpdate;
        private Transform _pushed;

        [TearDown]
        public void TearDown()
        {
            if (_view != null)
            {
                _view.End();
                _view = null;
            }
        }

        [UnityTest]
        public IEnumerator Moonlight_AfterSleep_SitsOnBedCellOnEveryScreenHandAndHome(
            [ValueSource(typeof(SummaryPanelTests), nameof(SummaryPanelTests.Screens))] Vector3Int screen,
            [Values(false, true)] bool isMirrored,
            [Values(0, ExpandedLevel)] int level)
        {
            yield return LoadHome(true, _elsewhere, null, PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(level));
            Assert.AreEqual(level, Decor.HomeLevel, "전제: 집의 단계");
            yield return BeginView(screen, isMirrored);
            Assert.IsFalse(Night.HasMoonlight, "전제: 낮에는 달빛이 없다");

            RequestSleep(true);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 판이 뜸");
            yield return null;

            Bed bed = FindBed();
            Assert.IsTrue(bed.SleepSpot.IsShown, "전제: 침대에 고양이가 있다");
            Assert.IsTrue(Night.HasMoonlight, "침대 곁에 달빛이 없다");
            AssertMoonlightOn(bed.transform.position);

            // 침대 칸은 화면 안이다: 달빛의 가운데가 보인다.
            Vector2 spot = _view.ScreenPointOf(bed.transform.position);
            Assert.IsTrue(new Rect(0f, 0f, _view.Width, _view.Height).Contains(spot), "침대 칸이 화면 밖이다: " + spot);

            var settings = PlayModeTestHelpers.FindLoadedAsset<DaySettings>();
            Material night = NightMaterial();
            Vector4 radii = night.GetVector(MoonRadiiProperty);
            Assert.AreEqual(settings.MoonInnerCells, radii.x, "달빛이 다 비치는 반지름");
            Assert.AreEqual(settings.MoonOuterCells, radii.y, "달빛이 다 번지는 반지름");
            Assert.AreEqual((Color32)settings.NightColor, (Color32)night.GetColor(NightColorProperty), "밤의 색");
            Assert.AreEqual((Color32)settings.MoonColor, (Color32)night.GetColor(MoonColorProperty), "달빛의 색");

            yield return DismissSummary();
            Assert.IsFalse(Night.HasMoonlight, "밤이 걷혔는데 달빛이 남았다");
        }

        [UnityTest]
        public IEnumerator Night_Rendered_MultipliesRoomAndFollowsFadeAndIsEvenWithoutBed()
        {
            yield return LoadHome(true, _elsewhere, null);
            yield return BeginView(new Vector3Int(PhoneView.SmallWidth, PhoneView.SmallHeight, 0), false);
            var settings = PlayModeTestHelpers.FindLoadedAsset<DaySettings>();
            Region region = World.CurrentRegion;
            Bed bed = FindBed();
            Vector3 bedCenter = bed.transform.position;
            Vector2 onBed = _view.ScreenPointOf(bedCenter);
            Vector2 near = _view.ScreenPointOf(region.CellToWorld(_nearCell));
            Vector2 far = _view.ScreenPointOf(region.CellToWorld(_farCell));
            float nearCells = (region.CellToWorld(_nearCell) - bedCenter).magnitude;
            Assert.Less(nearCells, settings.MoonOuterCells, "전제: 가까운 칸은 달빛 안이다");
            Assert.Greater(nearCells, settings.MoonInnerCells, "전제: 가까운 칸은 달빛이 번지는 도중이다");
            Assert.Greater((region.CellToWorld(_farCell) - bedCenter).magnitude, settings.MoonOuterCells, "전제: 먼 칸은 달빛 밖이다");

            Texture2D picture = _view.Capture();
            Color32 dayFar = PixelAt(picture, far);
            Object.Destroy(picture);

            // 흐름 없이 밤만 덮는다: 방의 그림이 낮과 똑같아 같은 픽셀을 견줄 수 있다. 알파가 0 이면 곱하는 색이 1 이라 낮 그대로다.
            Night.Show();
            Night.LightBed(bedCenter);
            var group = Night.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            picture = _view.Capture();
            Color32 baseBed = PixelAt(picture, onBed);
            Color32 baseNear = PixelAt(picture, near);
            Color32 baseFar = PixelAt(picture, far);
            Object.Destroy(picture);
            AssertColor(dayFar, baseFar, "알파 0 의 밤이 방의 색을 바꿨다");
            AssertBright(baseBed, "침대");
            AssertBright(baseNear, "침대 곁의 바닥");
            AssertBright(baseFar, "먼 바닥");

            // 다 덮인 밤: 침대 칸은 달빛의 색, 먼 곳은 밤의 색, 그 사이는 두 색이 smoothstep 으로 섞인 색을 곱한 것이다 (렌더 공간인 선형에서).
            Color night = Linear(settings.NightColor);
            Color moon = Linear(settings.MoonColor);
            Color between = Color.Lerp(night, moon, MoonAmount(nearCells, settings));
            group.alpha = 1f;
            picture = _view.Capture();
            AssertColor(Multiply(baseBed, moon, 1f), PixelAt(picture, onBed), "침대 칸에 달빛의 색이 곱해지지 않았다");
            AssertColor(Multiply(baseNear, between, 1f), PixelAt(picture, near), "침대 곁에 번지는 달빛이 곱해지지 않았다");
            AssertColor(Multiply(baseFar, night, 1f), PixelAt(picture, far), "먼 곳에 밤의 색이 곱해지지 않았다");
            Color32 fullFar = PixelAt(picture, far);
            Object.Destroy(picture);

            // 걷히는 도중: 묶음의 알파만큼만 곱한다. 낮과 밤의 사이에 있고 어느 쪽으로도 튀지 않는다.
            foreach (float alpha in new[] { 0.25f, 0.5f, 0.75f })
            {
                group.alpha = alpha;
                picture = _view.Capture();
                AssertColor(Multiply(baseBed, moon, alpha), PixelAt(picture, onBed), "걷히는 도중의 침대 칸, 알파 " + alpha);
                AssertColor(Multiply(baseFar, night, alpha), PixelAt(picture, far), "걷히는 도중의 먼 곳, 알파 " + alpha);
                Color32 halfway = PixelAt(picture, far);
                Object.Destroy(picture);
                Assert.Less(halfway.r, baseFar.r, "걷히는 도중이 낮보다 밝다, 알파 " + alpha);
                Assert.Greater(halfway.r, fullFar.r, "걷히는 도중이 밤보다 어둡다, 알파 " + alpha);
            }

            // 다시 덮으면 달빛이 없다 (침대를 알려 주지 않았다): 침대 칸도 먼 곳과 같은 밤의 색이다.
            Night.Hide();
            Night.Show();
            Assert.IsFalse(Night.HasMoonlight, "다시 덮은 밤에 앞의 달빛이 남았다");
            picture = _view.Capture();
            AssertColor(Multiply(baseBed, night, 1f), PixelAt(picture, onBed), "달빛 없는 밤의 침대 칸이 고르지 않다");
            AssertColor(Multiply(baseNear, night, 1f), PixelAt(picture, near), "달빛 없는 밤의 침대 곁이 고르지 않다");
            AssertColor(Multiply(baseFar, night, 1f), PixelAt(picture, far), "달빛 없는 밤의 먼 곳");
            Object.Destroy(picture);
            Night.Hide();
        }

        [UnityTest]
        public IEnumerator Night_BedWithoutSleepSpot_IsEvenAfterSleep()
        {
            // 자는 자리가 없는 침대 (고양이는 깨는 칸에 웅크린 채다): 흐름이 침대를 알려 주지 않으므로 달빛 없이 고른 밤이다.
            yield return LoadHome(true, _elsewhere, null);
            Bed bed = FindBed();
            FieldInfo spot = typeof(Bed).GetField("_sleepSpot", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(spot, "Bed._sleepSpot 이 없다");
            spot.SetValue(bed, null);

            RequestSleep(true);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 판이 뜸");
            yield return null;
            Assert.IsTrue(Night.IsShown, "전제: 밤이 덮였다");
            Assert.IsFalse(Night.HasMoonlight, "침대에 들지 않았는데 달빛이 있다");
            Assert.AreEqual(0f, NightMaterial().GetFloat(MoonLightProperty), "달빛이 켜져 있다");
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Moonlight_CameraMoves_StaysOnBed()
        {
            yield return LoadHome(true, _wakeCell, null);
            yield return BeginView(new Vector3Int(PhoneView.SmallWidth, PhoneView.SmallHeight, 0), false);
            RequestSleep(true);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 판이 뜸");
            yield return null;
            Bed bed = FindBed();
            Vector2 before = _view.ScreenPointOf(bed.transform.position);
            AssertMoonlightOn(bed.transform.position);

            // 정산이 떠 있는 동안 카메라가 옮겨졌다 (화면이 돌았다, 나뉘었다). 다음 프레임에 달빛이 침대를 따라간다.
            var follow = Object.FindAnyObjectByType<CameraFollow>();
            follow.enabled = false;
            follow.transform.position += Vector3.right * CameraPush;
            yield return null;
            Vector2 after = _view.ScreenPointOf(bed.transform.position);
            Assert.Greater(Mathf.Abs(after.x - before.x), PixelTolerance, "전제: 침대의 화면 자리가 바뀌었다");
            AssertMoonlightOn(bed.transform.position);

            follow.enabled = true;
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Night_ShownAndAimed_LeavesMaterialAssetUntouched()
        {
            yield return LoadHome(true, _wakeCell, null);
            FieldInfo field = typeof(NightBackdrop).GetField("_material", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "NightBackdrop._material 이 없다");
            var asset = (Material)field.GetValue(Night);
            Assert.IsTrue(asset != null, "밤의 머티리얼이 씬에 묶여 있지 않다. 월드 빌더를 다시 돌린다");
            var tint = Night.GetComponent<Image>();
            Assert.AreSame(asset, tint.material, "전제: 씬의 그림이 에셋의 머티리얼을 가리킨다 (그래서 셰이더가 빌드에 실린다)");
            Vector4 moon = asset.GetVector(MoonProperty);
            Vector4 radii = asset.GetVector(MoonRadiiProperty);
            Color nightColor = asset.GetColor(NightColorProperty);
            Color moonColor = asset.GetColor(MoonColorProperty);
            Assert.AreEqual(0f, asset.GetFloat(MoonLightProperty), "전제: 에셋에는 달빛이 꺼져 있다");

            RequestSleep(true);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 판이 뜸");
            yield return null;

            // 그림은 복사본을 쓰고, 달빛의 값은 거기에만 있다.
            Material used = tint.material;
            Assert.AreNotSame(asset, used, "밤이 에셋의 머티리얼에 값을 쓴다");
            Assert.AreSame(asset.shader, used.shader, "복사본의 셰이더가 다르다");
            Assert.AreEqual(1f, used.GetFloat(MoonLightProperty), "복사본에 달빛이 없다");
            Assert.AreEqual(Color.white, tint.color, "그림의 색이 흰색이 아니면 묶음의 알파가 그대로 곱하는 몫이 되지 않는다");
            yield return DismissSummary();

            Assert.AreEqual(0f, asset.GetFloat(MoonLightProperty), "에셋의 달빛이 켜졌다");
            Assert.AreEqual(moon, asset.GetVector(MoonProperty), "에셋의 달빛 자리가 바뀌었다");
            Assert.AreEqual(radii, asset.GetVector(MoonRadiiProperty), "에셋의 반지름이 바뀌었다");
            Assert.AreEqual(nightColor, asset.GetColor(NightColorProperty), "에셋의 밤의 색이 바뀌었다");
            Assert.AreEqual(moonColor, asset.GetColor(MoonColorProperty), "에셋의 달빛의 색이 바뀌었다");

            // 다음 밤에도 같은 복사본을 쓴다 (밤마다 머티리얼을 새로 만들지 않는다).
            Night.Show();
            Assert.AreSame(used, tint.material, "밤마다 머티리얼을 새로 만든다");
            Night.Hide();
        }

        // ------------------------------------------------------------------ 밤의 꾸밈이 날 넘김을 막지 않는다 (M10h S8d)

        [UnityTest]
        public IEnumerator Night_MaterialMissing_StillTurnsTheDayAndShowsTheSummary_AndTheNextNightIsWhole([Values(false, true)] bool isAway)
        {
            // 밤은 날을 넘기기 전에 덮인다. 그 준비가 던지면 날 넘김과 저장, 정산이 함께 막혔다: 기록하고 밤 그림 없이 간다.
            yield return LoadHome(true, _wakeCell, null);
            FieldInfo field = typeof(NightBackdrop).GetField("_material", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "NightBackdrop._material 이 없다");
            var asset = (Material)field.GetValue(Night);
            field.SetValue(Night, null);
            var tint = Night.GetComponent<Image>();
            int day = Cycle.Day;

            LogAssert.Expect(LogType.Exception, new Regex("Exception"));
            if (isAway)
            {
                Assert.IsTrue(Cycle.SkipAhead(AwayDays, true), "그동안의 흐름이 시작되지 않았다");
            }
            else
            {
                RequestSleep(true);
            }

            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "밤의 꾸밈이 실패한 밤의 정산 판이 뜸");
            yield return null;
            Assert.AreEqual(day + (isAway ? AwayDays : 1), Cycle.Day, "밤의 꾸밈이 실패했다고 날이 넘어가지 않았다");
            Assert.IsTrue(Night.IsShown, "밤이 켜지지 않았다 (아래의 조작을 막지 않는다)");
            Assert.AreEqual(0f, Night.HudAlpha, "HUD 가 켜진 채다");
            Assert.IsFalse(Night.HasMoonlight, "밤 그림이 없는데 달빛이 있다");
            Assert.AreEqual(0f, tint.color.a, "꾸미지 못한 밤의 그림이 방을 덮는다");
            Assert.IsTrue(tint.enabled && tint.raycastTarget, "꾸미지 못한 밤이 아래의 누름을 막지 않는다");
            yield return DismissSummary();
            AssertNightIsOver();

            // 머티리얼이 돌아온 다음 밤은 처음부터 준비한다: 반쯤 된 준비가 남아 건너뛰지 않는다.
            field.SetValue(Night, asset);
            RequestSleep(true);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "다음 밤의 정산 판이 뜸");
            yield return null;
            Assert.AreNotSame(asset, tint.material, "다음 밤이 복사본을 만들지 않았다");
            Assert.AreSame(asset.shader, tint.material.shader, "다음 밤의 그림이 밤의 셰이더가 아니다");
            Assert.AreEqual(Color.white, tint.color, "다음 밤의 그림이 투명한 채다");
            Assert.IsTrue(Night.HasMoonlight, "다음 밤에 달빛이 없다");
            Assert.AreEqual(1f, NightMaterial().GetFloat(MoonLightProperty), "다음 밤의 복사본에 달빛이 없다");
            yield return DismissSummary();
            AssertNightIsOver();
        }

        [UnityTest]
        public IEnumerator Night_CameraMissing_IsEvenAndStillShowsTheSummary_AndTheNextNightIsLit()
        {
            // 달빛은 정산을 띄우는 길 위에서 겨눈다. 겨누지 못해도 고른 밤으로 정산은 뜬다.
            yield return LoadHome(true, _wakeCell, null);
            FieldInfo field = typeof(NightBackdrop).GetField("_camera", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "NightBackdrop._camera 가 없다");
            var camera = (Camera)field.GetValue(Night);
            Assert.IsTrue(camera != null, "전제: 밤이 카메라를 안다");
            field.SetValue(Night, null);
            var tint = Night.GetComponent<Image>();
            int day = Cycle.Day;

            LogAssert.Expect(LogType.Exception, new Regex("Exception"));
            RequestSleep(true);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "달빛을 겨누지 못한 밤의 정산 판이 뜸");
            yield return null;
            Assert.AreEqual(day + 1, Cycle.Day);
            Assert.IsTrue(Night.IsShown, "전제: 밤이 덮였다");
            Assert.AreEqual(Color.white, tint.color, "달빛만 없을 뿐 밤은 덮여야 한다");
            Assert.IsFalse(Night.HasMoonlight, "겨누지 못했는데 달빛이 있다");
            Assert.AreEqual(0f, NightMaterial().GetFloat(MoonLightProperty), "겨누지 못한 달빛이 켜져 있다");
            yield return DismissSummary();
            AssertNightIsOver();

            field.SetValue(Night, camera);
            RequestSleep(true);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "다음 밤의 정산 판이 뜸");
            yield return null;
            Assert.IsTrue(Night.HasMoonlight, "카메라가 돌아온 밤에 달빛이 없다");
            Assert.AreEqual(1f, NightMaterial().GetFloat(MoonLightProperty), "카메라가 돌아온 밤의 달빛이 꺼져 있다");
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator LateUpdate_WhileShown_DoesNotAllocate()
        {
            yield return LoadHome(true, _wakeCell, null);
            RequestSleep(true);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 판이 뜸");
            yield return null;
            Assert.IsTrue(Night.HasMoonlight, "전제: 달빛이 있다");
            MethodInfo method = typeof(NightBackdrop).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "NightBackdrop.LateUpdate 가 없다");
            _lateUpdate = (Action)Delegate.CreateDelegate(typeof(Action), Night, method);

            // 보는 틀이 그대로인 프레임 (다시 세지 않는다).
            TestDelegate still = StepStill;
            still();
            Assert.That(still, Is.Not.AllocatingGCMemory(), "보는 틀이 그대로인 프레임");

            // 카메라가 움직인 프레임 (다시 세어 머티리얼에 넣는다).
            var follow = Object.FindAnyObjectByType<CameraFollow>();
            follow.enabled = false;
            _pushed = follow.transform;
            Vector4 before = NightMaterial().GetVector(MoonProperty);
            TestDelegate moving = StepPushed;
            moving();
            Assert.That(moving, Is.Not.AllocatingGCMemory(), "카메라가 움직인 프레임");
            Assert.AreNotEqual(before.x, NightMaterial().GetVector(MoonProperty).x, "전제: 움직인 프레임에 달빛을 다시 셌다");

            follow.enabled = true;
            yield return DismissSummary();
        }

        private void StepStill()
        {
            _lateUpdate();
        }

        private void StepPushed()
        {
            _pushed.position += Vector3.right * CameraNudge;
            _lateUpdate();
        }

        private IEnumerator BeginView(Vector3Int screen, bool isMirrored)
        {
            _view = PhoneView.Begin(screen.x, screen.y);
            yield return _view.Settle(screen.z != 0);
            Object.FindAnyObjectByType<HudMirror>().SetMirrored(isMirrored);
            Canvas.ForceUpdateCanvases();
            PhoneView.ReportHudCorner();
            Object.FindAnyObjectByType<CameraFollow>().SnapToTarget();
        }

        private Bed FindBed()
        {
            Assert.IsTrue(World.CurrentRegion.TryFindInteractable(out Bed bed), "집에 침대가 없다");
            return bed;
        }

        // 밤의 그림이 지금 쓰는 머티리얼 (덮인 뒤에는 복사본이다).
        private Material NightMaterial()
        {
            return Night.GetComponent<Image>().material;
        }

        // 머티리얼의 달빛이 그 월드의 점에 있고, 한 칸이 가로로도 세로로도 화면의 한 칸과 같은 크기로 재진다.
        private void AssertMoonlightOn(Vector3 bedCenter)
        {
            Material night = NightMaterial();
            Assert.AreEqual(1f, night.GetFloat(MoonLightProperty), "달빛이 꺼져 있다");
            Vector4 moon = night.GetVector(MoonProperty);
            Vector2 spot = _view.ScreenPointOf(bedCenter);
            Assert.AreEqual(spot.x, moon.x * _view.Width, PixelTolerance, "달빛의 가로 자리 (px)");
            Assert.AreEqual(spot.y, moon.y * _view.Height, PixelTolerance, "달빛의 세로 자리 (px)");
            float cell = _view.ScreenPointOf(bedCenter + Vector3.right).x - spot.x;
            Assert.Greater(cell, 0f, "전제: 한 칸에 폭이 있다");
            Assert.AreEqual(cell, _view.Width / moon.z, PixelTolerance, "한 칸의 가로 (px)");
            Assert.AreEqual(cell, _view.Height / moon.w, PixelTolerance, "한 칸의 세로 (px): 달빛이 둥글지 않다");
        }

        // 셰이더의 셈: 그 거리 (칸) 에서의 달빛의 몫 (가운데 1, 바깥 반지름에서 0, smoothstep).
        private static float MoonAmount(float cells, DaySettings settings)
        {
            float fade = Mathf.Clamp01((cells - settings.MoonInnerCells) / (settings.MoonOuterCells - settings.MoonInnerCells));
            return 1f - fade * fade * (3f - 2f * fade);
        }

        // 화면의 색 (sRGB) 에 선형의 색을 amount 만큼 곱한 화면의 색. 곱은 선형에서 한다.
        private static Color32 Multiply(Color32 screen, Color linearTint, float amount)
        {
            Color linear = Linear(screen);
            Color result = new Color(
                linear.r * Mathf.Lerp(1f, linearTint.r, amount),
                linear.g * Mathf.Lerp(1f, linearTint.g, amount),
                linear.b * Mathf.Lerp(1f, linearTint.b, amount),
                1f);
            return new Color(ToScreen(result.r), ToScreen(result.g), ToScreen(result.b), 1f);
        }

        private static Color Linear(Color screen)
        {
            return new Color(ToLinear(screen.r), ToLinear(screen.g), ToLinear(screen.b), 1f);
        }

        // sRGB 의 정의대로 옮긴다 (엔진의 근사에 기대지 않는다).
        private static float ToLinear(float value)
        {
            return value <= 0.04045f ? value / 12.92f : Mathf.Pow((value + 0.055f) / 1.055f, 2.4f);
        }

        private static float ToScreen(float value)
        {
            return value <= 0.0031308f ? value * 12.92f : 1.055f * Mathf.Pow(value, 1f / 2.4f) - 0.055f;
        }

        private static Color32 PixelAt(Texture2D picture, Vector2 point)
        {
            return picture.GetPixel(Mathf.RoundToInt(point.x), Mathf.RoundToInt(point.y));
        }

        private static void AssertBright(Color32 color, string what)
        {
            Assert.GreaterOrEqual(Mathf.Max(color.r, Mathf.Max(color.g, color.b)), BrightEnough, "전제: " + what + " 의 바탕이 견줄 만큼 밝다: " + color);
        }

        private static void AssertColor(Color32 expected, Color32 actual, string message)
        {
            string detail = message + ": 기대 " + expected + ", 실제 " + actual;
            Assert.LessOrEqual(Mathf.Abs(expected.r - actual.r), ColorTolerance, detail);
            Assert.LessOrEqual(Mathf.Abs(expected.g - actual.g), ColorTolerance, detail);
            Assert.LessOrEqual(Mathf.Abs(expected.b - actual.b), ColorTolerance, detail);
        }
    }
}
