using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 두 엄지 조작의 HUD 배치 (M10d S6a, 설계 기준 6). 가장 작은 폰(SE 가로)과 가장 길쭉한 폰(19.5:9, 노치와 홈 막대의 Safe Area)을 흉내 내어 본다 (PhoneView).
    /// - 모든 지역(넓힌 집 포함)의 걸을 수 있는 칸마다 고양이가 그 칸에 서면, 그 칸의 가운데가 화면 안이고 누름을 받는 HUD 의 누르는 영역 밑이 아니다.
    ///   조이스틱 구역은 그림이 없는 판이라 세지 않는다 (월드는 누름을 받지 않는다, M10d S5).
    /// - 조작 뭉치(동작 · 든 것 · 지도): 크기(72 / 48 pt, 누르는 영역 88 pt), 사이(12 pt), 누르는 영역끼리 겹치지 않음, Safe Area 안, 아래 한 줄의 순서.
    /// - 펼친 핫바의 판, 대사 창, 안내가 뭉치와 겹치지 않는다.
    /// - 조이스틱의 누르는 판은 화면 끝까지라 노치 쪽 구석에서도 잡히고, 원판 그림의 중심은 Safe Area 안이다 (M10d R1).
    /// - 좌우 반전(왼손 조작, M10d R2)에서도 위의 것이 모두 거울로 맞다 (칸과 뭉치 시험은 양쪽 배치로 돈다). 펼친 판은 조이스틱 구역과 겹치지 않는다.
    /// </summary>
    public sealed class HudClearanceTests : SceneTestBase
    {
        private const string HudName = "UI_Hud";
        private const string MapButtonName = "Map";
        private const string PictureName = "Picture";
        private const string PanelName = "Panel";
        private const string NoticeName = "Notice";
        private const string DialogueWindowPath = "UI_Dialogue/Window";

        // 폰의 가로 pt (픽셀 = pt × 배율).
        private const float SmallWidthPoints = 667f;
        private const float WideWidthPoints = 844f;

        // 설계 기준 6 과 사용자 결정 §9 168 의 크기 (pt). 반올림을 봐준다.
        private const float ActionPicturePoints = 72f;
        private const float ActionHitPoints = 88f;
        private const float SmallButtonPoints = 48f;
        private const float GapPoints = 12f;
        private const float PointTolerance = 0.6f;

        // 조이스틱 구석 누름: 손가락 id, 화면 끝에서 가장 가까운 자리 (픽셀), 원판 중심을 볼 때의 오차 (픽셀), 원판 그림의 이름.
        private const int CornerFinger = 7;
        private const float CornerMinPixels = 4f;
        private const float PixelTolerance = 1f;
        private const string StickBaseName = "Base";

        // 넓힌 집 (FurnitureLayoutTests 와 같다).
        private const int ExpandedLevel = 1;
        private readonly Vector2Int _homeEntry = new Vector2Int(4, 1);

        private readonly List<Rect> _hitRects = new List<Rect>();
        private readonly List<string> _hitNames = new List<string>();

        [UnityTest]
        public IEnumerator WalkableCells_EveryRegion_AreOnScreenAndClearOfHud(
            [ValueSource(nameof(PhoneSizes))] Vector3Int phone, [Values(false, true)] bool isMirrored)
        {
            yield return LoadGameFrozen();
            WorldDefinition world = PlayModeTestHelpers.FindLoadedAsset<WorldDefinition>();
            PhoneView view = PhoneView.Begin(phone.x, phone.y);
            var failures = new List<string>();
            int checkedCells = 0;
            try
            {
                yield return view.Settle(phone.z != 0);
                Mirror(isMirrored);
                for (int r = 0; r < world.RegionCount; r++)
                {
                    RegionDefinition definition = world.GetRegion(r);
                    SpawnPoint[] spawns = definition.Prefab.GetComponentsInChildren<SpawnPoint>(true);
                    Assert.Greater(spawns.Length, 0, definition.Id + " 에 스폰이 없다");
                    Assert.IsTrue(World.WarpTo(definition.Id, spawns[0].Id), definition.Id + " 로 옮기지 못했다");
                    yield return null;
                    checkedCells += CheckRegion(view, definition.Id, failures);
                }
            }
            finally
            {
                view.End();
            }

            Assert.Greater(checkedCells, 0, "본 칸이 없다");
            Assert.IsEmpty(failures, Label(phone, isMirrored) + ": HUD 밑이거나 화면 밖인 칸 " + failures.Count + " 개 (본 칸 " + checkedCells + "): "
                + string.Join(", ", failures));
        }

        [UnityTest]
        public IEnumerator WalkableCells_ExpandedHome_AreOnScreenAndClearOfHud(
            [ValueSource(nameof(PhoneSizes))] Vector3Int phone, [Values(false, true)] bool isMirrored)
        {
            yield return LoadHome(
                true, _homeEntry, null, PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(ExpandedLevel));
            Assert.AreEqual(PlayModeTestHelpers.HomeLargeWidth, World.CurrentRegion.WalkGrid.Width, "전제: 넓힌 집이다");
            PhoneView view = PhoneView.Begin(phone.x, phone.y);
            var failures = new List<string>();
            int checkedCells;
            try
            {
                yield return view.Settle(phone.z != 0);
                Mirror(isMirrored);
                checkedCells = CheckRegion(view, "ExpandedHome", failures);
            }
            finally
            {
                view.End();
            }

            Assert.Greater(checkedCells, 0, "본 칸이 없다");
            Assert.IsEmpty(failures, Label(phone, isMirrored) + ": HUD 밑이거나 화면 밖인 칸 " + failures.Count + ": " + string.Join(", ", failures));
        }

        [UnityTest]
        public IEnumerator StickZone_PressedInNotchCorner_GrabsAndDrawsBaseInsideSafeArea(
            [ValueSource(nameof(PhoneSizes))] Vector3Int phone)
        {
            // M10d R1: 조이스틱의 누르는 판은 화면 끝까지다. 노치·홈 막대 쪽 왼쪽 아래 구석(Safe Area 밖)에 대도 잡히고, 원판 그림의 중심은 Safe Area 안이다.
            yield return LoadGameFrozen();
            PhoneView view = PhoneView.Begin(phone.x, phone.y);
            FloatingStick stick = Object.FindAnyObjectByType<FloatingStick>();
            Assert.IsNotNull(stick, "조이스틱이 없다");
            Vector2 corner = Vector2.zero;
            try
            {
                yield return view.Settle(phone.z != 0);
                Rect safe = view.SafeArea;
                corner = new Vector2(Mathf.Max(CornerMinPixels, safe.xMin * 0.5f), Mathf.Max(CornerMinPixels, safe.yMin * 0.5f));
                PlayModeTestHelpers.QueueTouch(ControlTouch, CornerFinger, UnityEngine.InputSystem.TouchPhase.Began, corner);
                yield return null;
                yield return null;
                string where = Label(phone);
                Assert.IsTrue(stick.IsHeld, where + ": 구석 " + corner + " 의 누름을 조이스틱이 잡지 않았다");
                Assert.AreEqual(Vector2.zero, stick.Value, where + ": 막 댄 손가락의 값은 0 이다");

                var picture = (RectTransform)Hud().Find(StickZoneName + "/" + StickBaseName);
                Assert.IsNotNull(picture, "조이스틱 원판 그림이 없다");
                Vector2 center = view.RectOf(picture).center;
                Assert.GreaterOrEqual(center.x, safe.xMin - PixelTolerance, where + ": 원판 중심이 Safe Area 왼쪽 밖이다 " + center + " / " + safe);
                Assert.GreaterOrEqual(center.y, safe.yMin - PixelTolerance, where + ": 원판 중심이 Safe Area 아래 밖이다 " + center + " / " + safe);
            }
            finally
            {
                PlayModeTestHelpers.QueueTouch(ControlTouch, CornerFinger, UnityEngine.InputSystem.TouchPhase.Ended, corner);
                view.End();
            }

            yield return null;
            Assert.IsFalse(stick.IsHeld, "손가락을 뗐는데 쥐고 있다");
        }

        [UnityTest]
        public IEnumerator Cluster_OnSmallestAndWidestPhones_HasChosenSizesGapsAndOrderInsideSafeArea(
            [ValueSource(nameof(PhoneSizes))] Vector3Int phone, [Values(false, true)] bool isMirrored)
        {
            yield return LoadGameFrozen();
            PhoneView view = PhoneView.Begin(phone.x, phone.y);
            try
            {
                yield return view.Settle(phone.z != 0);
                Mirror(isMirrored);
                float pixelsPerPoint = phone.x / (phone.x == PhoneView.SmallWidth ? SmallWidthPoints : WideWidthPoints);
                Transform hud = Hud();

                var action = (RectTransform)hud.Find(ActionButtonName);
                Graphic actionHit = action.GetComponent<Graphic>();
                Rect actionPicture = view.RectOf((RectTransform)action.Find(PictureName));
                Graphic heldHit = HotbarToggle().GetComponent<Graphic>();
                Graphic mapHit = hud.Find(MapButtonName).GetComponent<Graphic>();
                Rect held = view.RectOf((RectTransform)HotbarToggle().Find(HotbarHeldName));
                Rect map = view.RectOf(mapHit.rectTransform);
                Rect zone = view.RectOf((RectTransform)hud.Find(StickZoneName));
                string where = Label(phone, isMirrored);

                // 조이스틱 구역과 뭉치는 서로 반대쪽 구석이다 (반전이면 구역이 오른쪽).
                Assert.AreEqual(isMirrored, zone.center.x > view.Width * 0.5f, where + ": 조이스틱 구역의 쪽");
                Assert.AreEqual(isMirrored, actionPicture.center.x < view.Width * 0.5f, where + ": 동작 버튼의 쪽");

                // 72 pt 는 가장 작은 폰의 값이다. 캔버스는 너비·높이의 중간으로 맞추므로 더 큰 폰에서는 조금 커진다.
                if (phone.x == PhoneView.SmallWidth)
                {
                    Assert.AreEqual(ActionPicturePoints, actionPicture.width / pixelsPerPoint, PointTolerance * 2f, where + ": 동작 버튼 그림의 지름");
                }
                else
                {
                    Assert.GreaterOrEqual(actionPicture.width / pixelsPerPoint, ActionPicturePoints, where + ": 동작 버튼 그림의 지름");
                }

                Assert.GreaterOrEqual(view.HitRectOf(actionHit).width / pixelsPerPoint, ActionHitPoints - PointTolerance, where + ": 동작 버튼의 누르는 영역");
                Assert.GreaterOrEqual(held.width / pixelsPerPoint, SmallButtonPoints - PointTolerance, where + ": 든 것 칸의 폭");
                Assert.GreaterOrEqual(held.height / pixelsPerPoint, SmallButtonPoints - PointTolerance, where + ": 든 것 칸의 높이");
                Assert.GreaterOrEqual(map.width / pixelsPerPoint, SmallButtonPoints - PointTolerance, where + ": 지도 버튼의 지름");

                // 아래 한 줄, 바깥 구석부터 동작 · 든 것 · 지도 (반전이면 왼쪽부터). 그림 사이는 12 pt 이상이고 누르는 영역끼리 겹치지 않는다.
                float actionHeldGap = isMirrored ? held.xMin - actionPicture.xMax : actionPicture.xMin - held.xMax;
                float heldMapGap = isMirrored ? map.xMin - held.xMax : held.xMin - map.xMax;
                Assert.GreaterOrEqual(actionHeldGap / pixelsPerPoint, GapPoints - PointTolerance, where + ": 동작 버튼과 든 것 칸 사이");
                Assert.GreaterOrEqual(heldMapGap / pixelsPerPoint, GapPoints - PointTolerance, where + ": 든 것 칸과 지도 사이");
                Assert.AreEqual(actionPicture.yMin, held.yMin, pixelsPerPoint, where + ": 든 것 칸이 동작 버튼과 아랫변을 맞추지 않는다");
                Assert.AreEqual(actionPicture.yMin, map.yMin, pixelsPerPoint, where + ": 지도가 동작 버튼과 아랫변을 맞추지 않는다");
                AssertApart(view.HitRectOf(actionHit), view.HitRectOf(heldHit), where + ": 동작 버튼과 든 것 칸의 누르는 영역");
                AssertApart(view.HitRectOf(heldHit), view.HitRectOf(mapHit), where + ": 든 것 칸과 지도의 누르는 영역");

                foreach (Graphic hit in new[] { actionHit, heldHit, mapHit })
                {
                    AssertInside(view.HitRectOf(hit), view.SafeArea, where + ": " + hit.name + " 의 누르는 영역이 Safe Area 밖이다");
                }

                // 안내(아래 가운데)와 펼친 판은 뭉치와 겹치지 않는다. 대사 창은 든 것 칸·지도 위에 뜬다 (동작 버튼은 대사 중에 숨는다).
                Hotbar.Expand();
                Canvas.ForceUpdateCanvases();
                Rect panel = view.RectOf((RectTransform)Hotbar.transform.Find(PanelName));
                AssertInside(panel, view.SafeArea, where + ": 펼친 판이 Safe Area 밖이다");
                AssertApart(panel, view.HitRectOf(actionHit), where + ": 펼친 판과 동작 버튼");
                AssertApart(panel, view.HitRectOf(mapHit), where + ": 펼친 판과 지도");
                AssertApart(panel, zone, where + ": 펼친 판과 조이스틱 구역");
                Hotbar.Collapse();

                Rect notice = view.RectOf((RectTransform)hud.Find(NoticeName));
                foreach (Graphic hit in new[] { actionHit, heldHit, mapHit })
                {
                    AssertApart(notice, view.HitRectOf(hit), where + ": 안내와 " + hit.name);
                }

                Rect dialogue = view.RectOf((RectTransform)hud.Find(DialogueWindowPath));
                AssertApart(dialogue, view.HitRectOf(heldHit), where + ": 대사 창과 든 것 칸");
                AssertApart(dialogue, view.HitRectOf(mapHit), where + ": 대사 창과 지도");
            }
            finally
            {
                view.End();
            }
        }

        /// <summary>폰 셋: x 폭, y 높이 (픽셀), z 노치(1)인가. SE 가로, 노치 19.5:9, 노치 없는 19.5:9.</summary>
        public static IEnumerable<Vector3Int> PhoneSizes()
        {
            yield return new Vector3Int(PhoneView.SmallWidth, PhoneView.SmallHeight, 0);
            yield return new Vector3Int(PhoneView.WideWidth, PhoneView.WideHeight, 1);
            yield return new Vector3Int(PhoneView.WideWidth, PhoneView.WideHeight, 0);
        }

        // 지금 지역의 걸을 수 있는 칸마다 서 보고 어긋난 칸을 failures 에 적는다. 본 칸의 수를 돌려준다.
        private int CheckRegion(PhoneView view, string regionName, List<string> failures)
        {
            Region region = World.CurrentRegion;
            WalkGrid grid = region.WalkGrid;
            CollectHitRects(view);
            int count = 0;
            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    var cell = new Vector2Int(grid.Origin.x + x, grid.Origin.y + y);
                    if (!grid.IsWalkable(cell))
                    {
                        continue;
                    }

                    StandAt(cell);
                    Vector2 point = view.ScreenPointOf(region.CellToWorld(cell));
                    count++;
                    if (point.x < 0f || point.x > view.Width || point.y < 0f || point.y > view.Height)
                    {
                        failures.Add(regionName + Cell(cell) + " 화면 밖");
                        continue;
                    }

                    for (int i = 0; i < _hitRects.Count; i++)
                    {
                        if (_hitRects[i].Contains(point))
                        {
                            failures.Add(regionName + Cell(cell) + " " + _hitNames[i] + " 밑 " + point + " in " + _hitRects[i]);
                            break;
                        }
                    }
                }
            }

            return count;
        }

        // 켜져 있고 누름을 받는 HUD 의 그림들 (조이스틱 구역과 누름을 막은 CanvasGroup 아래는 뺀다).
        private void CollectHitRects(PhoneView view)
        {
            _hitRects.Clear();
            _hitNames.Clear();
            Canvas.ForceUpdateCanvases();
            foreach (Graphic graphic in Hud().GetComponentsInChildren<Graphic>(false))
            {
                if (!graphic.isActiveAndEnabled || !graphic.raycastTarget || IsUnder(graphic.transform, StickZoneName) || IsRaycastBlocked(graphic.transform))
                {
                    continue;
                }

                _hitRects.Add(view.HitRectOf(graphic));
                _hitNames.Add(graphic.name);
            }

            Assert.Greater(_hitRects.Count, 0, "누름을 받는 HUD 가 없다 (재는 방식이 틀렸다)");
        }

        private static Transform Hud()
        {
            GameObject hud = GameObject.Find(HudName);
            Assert.IsNotNull(hud, "HUD 캔버스가 없다");
            return hud.transform;
        }

        private static bool IsUnder(Transform transform, string name)
        {
            for (Transform t = transform; t != null; t = t.parent)
            {
                if (t.name == name)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsRaycastBlocked(Transform transform)
        {
            for (Transform t = transform; t != null; t = t.parent)
            {
                if (t.TryGetComponent(out CanvasGroup group) && !group.blocksRaycasts)
                {
                    return true;
                }
            }

            return false;
        }

        private static void AssertApart(Rect a, Rect b, string what)
        {
            Assert.IsFalse(a.Overlaps(b), what + " 이 겹친다: " + a + " / " + b);
        }

        private static void AssertInside(Rect inner, Rect outer, string what)
        {
            const float tolerance = 0.5f;
            Assert.IsTrue(
                inner.xMin >= outer.xMin - tolerance && inner.xMax <= outer.xMax + tolerance
                    && inner.yMin >= outer.yMin - tolerance && inner.yMax <= outer.yMax + tolerance,
                what + ": " + inner + " / " + outer);
        }

        private static string Label(Vector3Int phone, bool isMirrored = false)
        {
            return phone.x.ToString(CultureInfo.InvariantCulture) + "x" + phone.y.ToString(CultureInfo.InvariantCulture)
                + (phone.z != 0 ? " 노치" : string.Empty) + (isMirrored ? " 반전" : string.Empty);
        }

        // 좌우 반전을 켜거나 끄고, 바뀐 뭉치의 자리를 카메라가 곧바로 알게 한다.
        private static void Mirror(bool isMirrored)
        {
            Transform hud = Hud();
            hud.GetComponent<HudMirror>().SetMirrored(isMirrored);
            Canvas.ForceUpdateCanvases();
            hud.GetComponent<HudCornerReporter>().ReportNow();
        }

        private static string Cell(Vector2Int cell)
        {
            return "(" + cell.x.ToString(CultureInfo.InvariantCulture) + "," + cell.y.ToString(CultureInfo.InvariantCulture) + ")";
        }
    }
}
