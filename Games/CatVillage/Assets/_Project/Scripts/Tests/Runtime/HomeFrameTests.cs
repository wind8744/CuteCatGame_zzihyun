using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 집의 틀 (M10g S5, 결정 205, 설계 §2 의 3). 세 화면 (SE 가로 16:9, 노치 19.5:9, 4:3) × 오른손·왼손 × 처음 집·넓힌 집에서 본다 (PhoneView):
    /// - 방은 위 HUD 띠에 맞춰 서고 조작 뭉치의 반대쪽으로 붙는다. 방의 끝은 Safe Area 를 벗어나지 않는다.
    /// - 시설 넷과 침대 어느 것을 겨눠도 카메라가 그대로고, 꺾쇠의 획과 시설의 그림이 위 판 아래다.
    /// - 폰의 처음 집: 바닥 어디에 서도 카메라가 그대로고 뭉치의 그림이 바닥을 덮지 않는다.
    /// - 4:3 과 넓힌 집: 카메라가 내려가는 것은 뭉치 쪽 아래 구석에서뿐이고 설계의 값을 넘지 않는다. 걸어 들어가고 나올 때 튀지 않는다.
    /// - 집의 친구의 첫 세 자리가 버튼에 가리지 않는다.
    /// - 집에서 불러온 첫 프레임, 문으로 든 첫 프레임, 왼손으로 바꾼 순간, 화면이 바뀐 뒤에 미끄러지지 않고 맞는다. 바깥 지역은 전처럼 따라간다.
    /// - 스위치 (ControlSettings.IsRoomFramed) 를 끄면 가운데다. 가구로 동쪽 열을 막아도 틀이 같다.
    /// 모든 파일은 이 테스트의 임시 폴더에만 쓴다 (걸음의 기록은 CATVILLAGE_CAPTURE_DIR 이 있을 때만 그 폴더에).
    /// </summary>
    public sealed class HomeFrameTests : SceneTestBase
    {
        private const string HudName = "UI_Hud";
        private const string MapButtonName = "Map";
        private const string PictureName = "Picture";
        private const string HotbarTabName = "Tab";
        private const string StickRestHintName = "RestHint";
        private const string FarmId = PlayModeTestHelpers.FarmRegionId;
        private const string LogPrefix = "[HomeFrame] ";
        private const string TraceFilePrefix = "m10g-s5-walk-";
        private const string TraceExtension = ".csv";

        private const int TabletWidth = 2048;
        private const int TabletHeight = 1536;
        private const int BaseLevel = 0;
        private const int ExpandedLevel = 1;
        private const int SecondDay = 2;
        private const int FriendBond = 6;
        private const int FirstDay = 1;
        private const int MorningMinute = 600;
        private const int FriendCount = 3;

        // 바닥의 첫 줄 (문 칸의 줄 y 0 은 바닥이 아니다) 과 북쪽 벽의 줄.
        private const int FloorFirstRow = 1;
        private const float FloorTop = 6f;

        // 카메라가 "그대로" 인 한도 (칸): 꺾쇠가 뜨고 질 때, 폰의 처음 집의 바닥 어디에서나 (설계 §2 의 3).
        private const float StillWithMark = 0.01f;
        private const float StillOnFloor = 0.05f;
        private const float Exact = 0.001f;

        // 화면 한 픽셀 안쪽의 오차 (칸으로 바꿔 쓴다).
        private const float PixelSlack = 1.5f;

        // 문 칸의 가운데가 화면 아랫변에서 떨어져 있어야 하는 높이 (칸). 지금 0.15 다: 깔개의 2/3 가 보이고 문에 선 고양이가 다 보인다.
        // 화면 높이의 2 % 라, 안내만 보고 걷는 시험 (GuideFollowTests) 이 그 칸을 보이는 칸으로 치는 높이이기도 하다.
        private const float DoorAboveBottom = 0.14f;

        // 구석 규칙이 내린 것으로 치는 가장 작은 양 (칸).
        private const float LoweredAtLeast = 0.02f;

        // 폰의 처음 집에서 벽에 붙은 구석 자리 (칸의 가운데보다 몸의 반지름만큼 더 구석) 의 한도. 설계의 계산은 16:9 에서 0.21 이다.
        private const float WallCornerLimit = 0.25f;

        // 집의 친구의 몸이 버튼에 가려도 되는 몫 (설계 §2 의 3). 몸은 그림의 그물을 감싸는 사각형이다.
        private const float FriendCoverLimit = 0.1f;

        // 4:3 의 몫. 실측: 첫 자리 (참새) 10.5 % 는 든 것 칸의 어깨가 발끝에 닿는 것이고, 둘째 자리 (다람쥐) 11.4 % 는 둥근 지도 버튼을 감싸는 사각형의
        // 모서리라 그림은 닿지 않는다 (캡처로 보았다). 설계의 어림은 몸을 0.7 칸으로 보아 4 % 였다. 두 버튼의 틈 위에 앉는 자리라 방을 어느 쪽으로
        // 옮겨도 더 가린다 (0.7 칸 더 붙이면 22 %).
        private const float TabletFriendCoverLimit = 0.12f;

        // 걸음의 기록: 한 걸음 (칸), 카메라가 가려는 자리가 한 걸음에 움직이는 몫의 상한 (배).
        // 구석으로 곧게 걸으면 1 배 (고양이가 화면에서 멈춘다), 비스듬히 들면 두 방향의 몫이 겹쳐 1.5 배쯤이다 (실측은 기록에 남긴다). 바깥의 큰길은 2.3 배가 상한이다.
        private const float StepCells = 0.05f;
        private const float MaxCameraStepRatio = 2f;
        private const float FrameSeconds = 1f / 60f;
        private const int WalkFrameLimit = 600;
        private const float MaxCameraSpeedRatio = 2f;

        // 방향이 바뀐 것으로 치는 가장 작은 움직임 (칸, 한 프레임). 이보다 작은 떨림은 보간의 꼬리다.
        private const float TurnNoise = 0.0005f;

        // 도착한 뒤 카메라가 이만큼의 프레임 동안 가만히 있으면 다 따라온 것이다.
        private const int StillFrames = 5;

        // 틀이 바뀐 뒤 자리를 잡기까지 봐주는 프레임 (캔버스가 새 크기로 다시 재는 한 박자). 미끄러지면 0.15 초 = 수백 프레임이 걸린다 (배치 모드).
        private const int SettleFrames = 3;
        private const int WatchFrames = 12;
        private const float MovedAtLeast = 0.1f;

        private static readonly string[] s_topPlates = { "Clock", "Weather", "Coins", "Settings" };

        // 집의 시설 넷과 침대를 겨누는 자리 (서는 칸, 보는 쪽). 침대는 옆 칸과 아래 칸 둘이다.
        private static readonly (string Name, Vector2Int Stand, Vector2Int Facing)[] s_aims =
        {
            ("table", new Vector2Int(2, 5), Vector2Int.up),
            ("bookshelf", new Vector2Int(3, 5), Vector2Int.up),
            ("board", new Vector2Int(4, 5), Vector2Int.up),
            ("stove", new Vector2Int(6, 5), Vector2Int.up),
            ("bed-side", new Vector2Int(2, 5), Vector2Int.left),
            ("bed-below", new Vector2Int(1, 4), Vector2Int.up),
        };

        private readonly Vector2Int _middle = new Vector2Int(4, 3);
        private readonly Vector2Int _entry = new Vector2Int(4, 1);
        private readonly Vector2Int _farmDoorFront = new Vector2Int(22, 2);
        private readonly List<Vector3> _frames = new List<Vector3>();
        private readonly List<CameraFollow> _frameCameras = new List<CameraFollow>();

        private PhoneView _view;
        private bool _isRecording;
        private int _lastRecordedFrame = -1;
        private string _recordRegionId;
        private ControlSettings _controlsCopy;

        [TearDown]
        public void TearDownView()
        {
            StopRecording();
            Time.captureDeltaTime = 0f;
            if (_view != null)
            {
                _view.End();
                _view = null;
            }

            if (_controlsCopy != null)
            {
                UnityEngine.Object.Destroy(_controlsCopy);
                _controlsCopy = null;
            }
        }

        /// <summary>화면 셋: x 폭, y 높이 (픽셀), z 노치(1)인가. SE 가로, 노치 19.5:9, 4:3.</summary>
        public static IEnumerable<Vector3Int> Screens()
        {
            yield return new Vector3Int(PhoneView.SmallWidth, PhoneView.SmallHeight, 0);
            yield return new Vector3Int(PhoneView.WideWidth, PhoneView.WideHeight, 1);
            yield return new Vector3Int(TabletWidth, TabletHeight, 0);
        }

        /// <summary>폰 둘: SE 가로, 노치 19.5:9.</summary>
        public static IEnumerable<Vector3Int> Phones()
        {
            yield return new Vector3Int(PhoneView.SmallWidth, PhoneView.SmallHeight, 0);
            yield return new Vector3Int(PhoneView.WideWidth, PhoneView.WideHeight, 1);
        }

        /// <summary>
        /// 구석 규칙이 일하는 화면과 집: x 폭, y 높이, z 노치, w 집의 단계. 한도 (칸의 가운데에 섰을 때 내려가는 가장 큰 양) 는 LowerLimit 가 준다.
        /// </summary>
        public static IEnumerable<Vector4> LoweringCases()
        {
            yield return new Vector4(PhoneView.SmallWidth, PhoneView.SmallHeight, 0, ExpandedLevel);
            yield return new Vector4(PhoneView.WideWidth, PhoneView.WideHeight, 1, ExpandedLevel);
            yield return new Vector4(TabletWidth, TabletHeight, 0, BaseLevel);
            yield return new Vector4(TabletWidth, TabletHeight, 0, ExpandedLevel);
        }

        [UnityTest]
        public IEnumerator Home_OnEveryScreenAndHand_SitsUnderTheTopBandAwayFromTheControls(
            [ValueSource(nameof(Screens))] Vector3Int screen, [Values(false, true)] bool isMirrored, [Values(BaseLevel, ExpandedLevel)] int level)
        {
            yield return LoadFramedHome(screen, isMirrored, level, true);
            CameraFollow follow = FindFollow();
            Camera camera = follow.GetComponent<Camera>();
            ControlSettings controls = Controls();
            Region home = World.CurrentRegion;
            Bounds grid = home.WorldBounds;
            StandAt(_middle);
            follow.SnapToTarget();
            Vector3 at = follow.transform.position;
            float halfHeight = camera.orthographicSize;
            float halfWidth = halfHeight * camera.aspect;
            string where = Label(screen, isMirrored, level);
            Debug.Log(LogPrefix + where + " camera " + Format(at.x) + ", " + Format(at.y) + " view x " + Format(at.x - halfWidth) + ".." + Format(at.x + halfWidth)
                + " y " + Format(at.y - halfHeight) + ".." + Format(at.y + halfHeight));

            // 세로: 북쪽 줄의 가장 높은 꺾쇠의 윗변 (격자의 윗변 - RoomMarkDrop) 이 위 띠의 아랫변에 온다.
            float bandBottom = at.y + halfHeight - controls.CameraTopBand * halfHeight * 2f;
            Assert.AreEqual(grid.max.y - controls.RoomMarkDrop, bandBottom, Exact, where + ": 위 띠의 아랫변이 가장 높은 꺾쇠의 윗변이 아니다");

            // 문 칸 (나가는 길) 이 화면 안이다: 칸의 가운데 (고양이의 발이 서는 자리) 가 화면 아랫변보다 DoorAboveBottom 위다.
            RegionPortal door = home.GetComponentInChildren<RegionPortal>(true);
            Assert.IsNotNull(door, where + ": 전제: 집에 문이 있다");
            Assert.GreaterOrEqual(
                door.transform.position.y - (at.y - halfHeight), DoorAboveBottom, where + ": 문 칸의 가운데가 화면 아랫변에 너무 가깝다 (나가는 길이 보이지 않는다)");

            if (grid.size.x > halfWidth * 2f)
            {
                // 방이 화면보다 넓다 (4:3 의 넓힌 집): 가로로는 전처럼 고양이를 따라가되 벽 밖을 보이지 않는다.
                Assert.GreaterOrEqual(at.x - halfWidth, grid.min.x - Exact, where + ": 넓은 방의 서쪽 벽 밖이 보인다");
                Assert.LessOrEqual(at.x + halfWidth, grid.max.x + Exact, where + ": 넓은 방의 동쪽 벽 밖이 보인다");
                yield break;
            }

            // 가로 (뭉치가 오른쪽일 때의 말로 적는다. 왼쪽이면 거울이다): 가운데보다 뭉치 쪽으로 가지 않고, 방의 먼 끝이 Safe Area 안이고,
            // 뭉치의 안쪽 변이 걷는 끝에서 여백 + 번짐만큼 떨어졌거나 (구석 규칙이 일하지 않는다) 방의 먼 끝이 Safe Area 의 끝에 닿아 있다.
            Rect corner = Reporter().Reported;
            Rect safe = Reporter().ReportedSafeArea;
            float left = at.x - halfWidth;
            float width = halfWidth * 2f;
            float pixel = width / screen.x * PixelSlack;
            float quiet = controls.CameraHudMargin + controls.CameraHudBlend;
            float away;
            float room;
            float gap;
            if (isMirrored)
            {
                away = grid.center.x - at.x;
                room = left + safe.xMax * width - grid.max.x;
                gap = home.WalkArea.min.x + controls.BodyRadius - (left + corner.xMax * width);
            }
            else
            {
                away = at.x - grid.center.x;
                room = grid.min.x - (left + safe.xMin * width);
                gap = left + corner.xMin * width - (home.WalkArea.max.x - controls.BodyRadius);
            }

            Debug.Log(LogPrefix + where + " away " + Format(away) + " room inside safe area by " + Format(room) + " cluster gap " + Format(gap));
            Assert.GreaterOrEqual(away, -Exact, where + ": 방이 가운데보다 뭉치 쪽으로 갔다");
            Assert.GreaterOrEqual(room, -pixel, where + ": 방의 끝이 Safe Area 밖으로 나갔다");
            Assert.IsTrue(gap >= quiet - pixel || room <= pixel, where + ": 뭉치와의 틈 " + Format(gap) + " 이 모자란데 방을 더 붙이지 않았다 (Safe Area 까지 " + Format(room) + ")");
            if (gap > quiet + pixel)
            {
                Assert.AreEqual(0f, away, Exact, where + ": 필요보다 더 붙였다");
            }
        }

        [UnityTest]
        public IEnumerator Stations_AimedOnEveryScreenAndHand_KeepTheCameraStillAndStayBelowTheTopPlates(
            [ValueSource(nameof(Screens))] Vector3Int screen, [Values(false, true)] bool isMirrored, [Values(BaseLevel, ExpandedLevel)] int level)
        {
            yield return LoadFramedHome(screen, isMirrored, level, true);
            CameraFollow follow = FindFollow();
            Camera camera = follow.GetComponent<Camera>();
            ControlSettings controls = Controls();
            Region home = World.CurrentRegion;
            ActionTargetMark mark = UnityEngine.Object.FindAnyObjectByType<ActionTargetMark>(FindObjectsInactive.Include);
            Sprite cornerSprite = mark.GetComponentInChildren<SpriteRenderer>(true).sprite;
            string where = Label(screen, isMirrored, level);

            // 꺾쇠의 획은 감싼 사각형의 모서리에서 바깥으로 피벗만큼 나가고, 숨쉬기로 조금 더 벌어진다 (S4 의 실측: 0.07 + 0.03 칸).
            float reach = cornerSprite.pivot.x / cornerSprite.pixelsPerUnit + controls.MarkPulseDistance;
            float closest = float.PositiveInfinity;
            float highestMark = float.NegativeInfinity;
            foreach ((string name, Vector2Int stand, Vector2Int facing) in s_aims)
            {
                // 같은 자리에서 꺾쇠가 없을 때와 있을 때. 등을 돌려도 곁의 시설이 대상으로 남으므로, 조종을 잠깐 꺼서 꺾쇠를 지운다 (창이 떴을 때와 같다).
                StandFacing(stand, facing);
                Player.enabled = false;
                yield return null;
                yield return null;
                Assert.IsFalse(mark.IsVisible, where + " " + name + ": 전제: 조종을 끄면 꺾쇠가 없다");
                follow.SnapToTarget();
                Vector3 without = follow.transform.position;

                Player.enabled = true;
                StandFacing(stand, facing);
                yield return null;
                yield return null;
                Assert.IsTrue(mark.IsVisible, where + " " + name + ": 전제: 꺾쇠가 떴다");
                follow.SnapToTarget();
                Vector3 with = follow.transform.position;
                Assert.LessOrEqual(Vector2.Distance(with, without), StillWithMark, where + " " + name + ": 꺾쇠가 뜨자 카메라가 움직였다");

                Rect outline = mark.Outline;
                highestMark = Mathf.Max(highestMark, outline.yMax);
                float halfHeight = camera.orthographicSize;
                float bandBottom = with.y + halfHeight - controls.CameraTopBand * halfHeight * 2f;
                Assert.LessOrEqual(outline.yMax, bandBottom + Exact, where + " " + name + ": 꺾쇠의 윗변이 위 띠에 들어갔다");

                // 보이는 획 (사각형이 아니라) 과 대상의 그림이 위 판의 아랫변보다 아래다.
                float plates = TopPlatesBottom(camera);
                float strokes = outline.yMax + reach;
                closest = Mathf.Min(closest, plates - strokes);
                Assert.Less(strokes, plates, where + " " + name + ": 꺾쇠의 획 " + Format(strokes) + " 이 위 판 " + Format(plates) + " 에 닿는다");
                Assert.Less(mark.Area.yMax, plates, where + " " + name + ": 대상의 그림이 위 판에 가린다");
            }

            Debug.Log(LogPrefix + where + " highest mark top " + Format(highestMark) + " strokes below the plates by " + Format(closest));

            // 데이터의 값이 실제 꺾쇠와 맞는가: 가장 높은 꺾쇠의 윗변이 격자의 윗변에서 RoomMarkDrop 이다.
            Assert.AreEqual(
                home.WorldBounds.max.y - controls.RoomMarkDrop, highestMark, StillWithMark, where + ": RoomMarkDrop 이 시설 그림의 키와 어긋났다");
        }

        [UnityTest]
        public IEnumerator FirstHome_OnPhones_AnyFloorCell_HoldsTheCameraAndKeepsTheClusterOffTheFloor(
            [ValueSource(nameof(Phones))] Vector3Int screen, [Values(false, true)] bool isMirrored)
        {
            yield return LoadFramedHome(screen, isMirrored, BaseLevel, true);
            CameraFollow follow = FindFollow();
            Camera camera = follow.GetComponent<Camera>();
            ControlSettings controls = Controls();
            Region home = World.CurrentRegion;
            string where = Label(screen, isMirrored, BaseLevel);
            StandAt(_middle);
            follow.SnapToTarget();
            Vector3 rest = follow.transform.position;

            float farthest = 0f;
            int cells = 0;
            foreach (Vector2Int cell in FloorCells(home))
            {
                StandAt(cell);
                follow.SnapToTarget();
                float moved = Vector2.Distance(follow.transform.position, rest);
                farthest = Mathf.Max(farthest, moved);
                cells++;
                Assert.LessOrEqual(moved, StillOnFloor, where + ": 바닥 칸 " + cell + " 에 서자 카메라가 움직였다");
            }

            // 방 안은 7 × 5 = 35 칸이고 침대가 한 칸을 차지한다.
            Assert.AreEqual((PlayModeTestHelpers.HomeWidth - 2) * (int)(FloorTop - FloorFirstRow) - 1, cells, "전제: 걸을 수 있는 바닥은 34 칸이다");

            // 벽에 붙은 구석 자리 (뭉치 쪽 아래) 는 칸의 가운데보다 조금 더 내려간다.
            Bounds walk = home.WalkArea;
            float body = controls.BodyRadius;
            float cornerX = isMirrored ? walk.min.x + body : walk.max.x - body;
            Player.transform.position = new Vector3(cornerX, FloorFirstRow + body, Player.transform.position.z);
            follow.SnapToTarget();
            float atWall = Vector2.Distance(follow.transform.position, rest);
            Debug.Log(LogPrefix + where + " floor cells move the camera by at most " + Format(farthest) + ", the wall corner by " + Format(atWall));
            Assert.LessOrEqual(atWall, WallCornerLimit, where + ": 벽에 붙은 구석에서 카메라가 한도보다 움직였다");

            // 뭉치의 보이는 그림 (동작 버튼, 든 것 칸과 손잡이, 지도) 이 바닥을 덮지 않는다.
            StandAt(_middle);
            follow.SnapToTarget();
            var floor = Rect.MinMaxRect(walk.min.x, FloorFirstRow, walk.max.x, FloorTop);
            foreach (RectTransform picture in ClusterPictures())
            {
                Rect world = WorldRectOf(camera, picture);
                Assert.IsFalse(world.Overlaps(floor), where + ": " + picture.name + " 의 그림 " + Describe(world) + " 이 바닥 " + Describe(floor) + " 을 덮는다");
            }
        }

        [UnityTest]
        public IEnumerator LargeHomeAndTablet_Camera_LowersOnlyInTheClusterCornerWithinTheDesignedLimit(
            [ValueSource(nameof(LoweringCases))] Vector4 which, [Values(false, true)] bool isMirrored)
        {
            var screen = new Vector3Int((int)which.x, (int)which.y, (int)which.z);
            int level = (int)which.w;
            yield return LoadFramedHome(screen, isMirrored, level, true);
            CameraFollow follow = FindFollow();
            Camera camera = follow.GetComponent<Camera>();
            ControlSettings controls = Controls();
            Region home = World.CurrentRegion;
            string where = Label(screen, isMirrored, level);
            StandAt(_middle);
            follow.SnapToTarget();
            Vector3 rest = follow.transform.position;
            float halfHeight = camera.orthographicSize;
            float halfWidth = halfHeight * camera.aspect;
            bool followsAcross = home.WorldBounds.size.x > halfWidth * 2f;
            Rect corner = Reporter().Reported;
            float clusterTop = rest.y - halfHeight + corner.yMax * halfHeight * 2f + controls.CameraHudMargin;
            float limit = LowerLimit(screen, level);

            float deepest = 0f;
            int lowered = 0;
            int cells = 0;
            var covered = new StringBuilder();
            foreach (Vector2Int cell in FloorCells(home))
            {
                StandAt(cell);
                follow.SnapToTarget();
                Vector3 now = follow.transform.position;
                Vector3 cat = Player.transform.position;
                float lower = rest.y - now.y;
                cells++;
                Assert.GreaterOrEqual(lower, -Exact, where + ": 바닥 칸 " + cell + " 에서 카메라가 올라갔다");
                if (!followsAcross)
                {
                    Assert.AreEqual(rest.x, now.x, Exact, where + ": 바닥 칸 " + cell + " 에서 카메라가 가로로 움직였다");
                }

                if (lower <= LoweredAtLeast)
                {
                    continue;
                }

                // 내려간 칸은 뭉치 쪽 아래 구석이다: 뭉치의 안쪽 변 (여백 + 번짐만큼 바깥) 보다 구석 쪽이고, 틀의 자리에서 뭉치의 윗변 (여백만큼 위) 보다 낮다.
                lowered++;
                deepest = Mathf.Max(deepest, lower);
                covered.Append(' ').Append(cell.x).Append(',').Append(cell.y).Append('=').Append(Format(lower));
                float left = now.x - halfWidth;
                float beyond = isMirrored
                    ? left + corner.xMax * halfWidth * 2f + controls.CameraHudMargin + controls.CameraHudBlend - cat.x
                    : cat.x - (left + corner.xMin * halfWidth * 2f - controls.CameraHudMargin - controls.CameraHudBlend);
                Assert.Greater(beyond, 0f, where + ": 바닥 칸 " + cell + " 은 뭉치 쪽이 아닌데 카메라가 내려갔다");
                Assert.Less(cat.y, clusterTop, where + ": 바닥 칸 " + cell + " 은 뭉치보다 높은데 카메라가 내려갔다");
            }

            Debug.Log(LogPrefix + where + " lowers by at most " + Format(deepest) + " (limit " + Format(limit) + ") in " + lowered + "/" + cells + " cells:" + covered);
            Assert.Greater(lowered, 0, where + ": 전제: 이 화면과 집에서는 구석 규칙이 일한다");
            Assert.LessOrEqual(deepest, limit + StillWithMark, where + ": 구석에서 설계의 값보다 더 내려간다");
        }

        [UnityTest]
        public IEnumerator HomeFriends_FirstThreeSpots_AreNotCoveredByTheButtons(
            [ValueSource(nameof(Screens))] Vector3Int screen, [Values(false, true)] bool isMirrored, [Values(BaseLevel, ExpandedLevel)] int level)
        {
            string pets = PlayModeTestHelpers.PetsJson(
                null,
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, FriendBond, FirstDay),
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SquirrelPetId, FriendBond, FirstDay),
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.OtterPetId, FriendBond, FirstDay));
            yield return LoadPets(
                true,
                PlayModeTestHelpers.HomeRegionId,
                _middle,
                SecondDay,
                null,
                pets,
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(level));
            yield return BeginView(screen, isMirrored);
            CameraFollow follow = FindFollow();
            Camera camera = follow.GetComponent<Camera>();
            string where = Label(screen, isMirrored, level);
            StandAt(_middle);
            yield return null;
            follow.SnapToTarget();

            var buttons = new List<Rect>();
            foreach (RectTransform picture in ClusterPictures())
            {
                buttons.Add(WorldRectOf(camera, picture));
            }

            // 스틱을 쥐는 엄지의 쉬는 자리 (첫 걸음 전에만 보이는 흐린 원판의 자리). 가려도 되는 몫을 정하지 않았다: 왼손 조작에서 첫 자리들이 엄지 아래에
            // 오는 것을 숫자로 남긴다 (친구의 자리는 거울이 아니다).
            Transform restHint = Hud().Find(StickZoneName + "/" + StickRestHintName);
            Assert.IsNotNull(restHint, "스틱의 쉬는 자리 원판이 없다");
            Rect stick = WorldRectOf(camera, (RectTransform)restHint);
            float limit = screen.x == TabletWidth ? TabletFriendCoverLimit : FriendCoverLimit;
            int shown = 0;
            float worst = 0f;
            float underStick = 0f;
            for (int i = 0; i < FriendCount; i++)
            {
                Pet pet = PetObject(i);
                if (!pet.IsShown)
                {
                    continue;
                }

                // 몸은 꺾쇠가 감싸는 범위다 (그림의 그물. 스프라이트의 빈 여백은 세지 않는다).
                shown++;
                Assert.IsTrue(World.CurrentRegion.TryGetPictureArea(pet.Picture, pet.PictureFrame, out Rect picture), where + ": 집의 친구의 그림이 없다");
                float hidden = 0f;
                for (int b = 0; b < buttons.Count; b++)
                {
                    hidden += OverlapArea(picture, buttons[b]);
                }

                float share = hidden / (picture.width * picture.height);
                worst = Mathf.Max(worst, share);
                underStick += OverlapArea(picture, stick) / (picture.width * picture.height);
                Assert.LessOrEqual(share, limit, where + ": 집의 친구 " + pet.name + " 의 몸 " + Describe(picture) + " 이 버튼에 가린다");
            }

            Debug.Log(
                LogPrefix + where + " friends covered by at most " + Format(worst * 100f) + " %, under the resting thumb " + Format(underStick) + " of 3");
            Assert.AreEqual(FriendCount, shown, where + ": 전제: 집의 친구 셋이 보인다");
        }

        [UnityTest]
        public IEnumerator LargeHomeAndTablet_WalkingIntoTheClusterCornerAndBack_CameraNeverJumps(
            [ValueSource(nameof(LoweringCases))] Vector4 which, [Values(false, true)] bool isMirrored)
        {
            // 고양이를 조금씩 옮기며 카메라가 가려는 자리 (보간 없이) 를 잰다: 아랫줄을 따라, 비스듬히, 벽을 따라 내려가는 세 길.
            var screen = new Vector3Int((int)which.x, (int)which.y, (int)which.z);
            int level = (int)which.w;
            yield return LoadFramedHome(screen, isMirrored, level, true);
            CameraFollow follow = FindFollow();
            ControlSettings controls = Controls();
            Bounds walk = World.CurrentRegion.WalkArea;
            float body = controls.BodyRadius;
            string where = Label(screen, isMirrored, level);
            float far = isMirrored ? walk.max.x - body : walk.min.x + body;
            float near = isMirrored ? walk.min.x + body : walk.max.x - body;
            float low = FloorFirstRow + body;
            float high = FloorTop - body;
            float middle = (far + near) * 0.5f;

            float alongRow = StepRatio(follow, new Vector3(middle, low, 0f), new Vector3(near, low, 0f));
            float diagonal = StepRatio(follow, new Vector3(middle, high, 0f), new Vector3(near, low, 0f));
            float alongWall = StepRatio(follow, new Vector3(near, high, 0f), new Vector3(near, low, 0f));
            Debug.Log(LogPrefix + where + " step ratio along the bottom row " + Format(alongRow) + ", diagonal " + Format(diagonal) + ", down the wall " + Format(alongWall));
            Assert.LessOrEqual(alongRow, MaxCameraStepRatio, where + ": 아랫줄을 걸어 구석에 들 때 카메라가 걸음보다 크게 앞선다");
            Assert.LessOrEqual(diagonal, MaxCameraStepRatio, where + ": 비스듬히 구석에 들 때 카메라가 걸음보다 크게 앞선다");
            Assert.LessOrEqual(alongWall, MaxCameraStepRatio, where + ": 벽을 따라 구석으로 내려갈 때 카메라가 걸음보다 크게 앞선다");
        }

        [UnityTest]
        public IEnumerator LargeHome_ActuallyWalkedIntoTheCornerAndBack_CameraFollowsWithoutShaking(
            [ValueSource(nameof(Phones))] Vector3Int screen, [Values(false, true)] bool isMirrored)
        {
            // 시계가 도는 채로 스틱을 밀어 아랫줄을 뭉치 쪽 구석까지 걷고 돌아온다. 보간 (SmoothDamp) 까지 낀 카메라의 자리를 프레임마다 본다:
            // 걸음보다 빠르게 튀지 않고, 들어갈 때는 내려가기만 하고 나올 때는 올라가기만 한다 (떨지 않는다), 돌아오면 틀의 자리다.
            yield return LoadFramedHome(screen, isMirrored, ExpandedLevel, false);
            CameraFollow follow = FindFollow();
            ControlSettings controls = Controls();
            Bounds walk = World.CurrentRegion.WalkArea;
            string where = Label(screen, isMirrored, ExpandedLevel);
            float body = controls.BodyRadius;
            float near = isMirrored ? walk.min.x + body : walk.max.x - body;
            var start = new Vector2Int(6, FloorFirstRow);
            StandAt(start);
            follow.SnapToTarget();
            Vector3 rest = follow.transform.position;
            Time.captureDeltaTime = FrameSeconds;
            yield return null;

            var trace = new StringBuilder("frame,catX,catY,cameraX,cameraY\n");
            Vector2 toward = isMirrored ? Vector2.left : Vector2.right;
            // 벽에 닿아 멈추고 카메라가 다 내려갈 때까지 밀고, 돌아서 떠난 자리를 지나 카메라가 다 올라올 때까지 민다.
            var walkIn = new WalkRecord();
            HoldStick(toward);
            yield return Walk(follow, trace, walkIn, () => Mathf.Abs(Player.transform.position.x - near) < StepCells);
            float deepest = rest.y - follow.transform.position.y;

            var walkOut = new WalkRecord();
            HoldStick(-toward);
            float startX = World.CurrentRegion.CellToWorld(start).x;
            yield return Walk(follow, trace, walkOut, () => (Player.transform.position.x - startX) * toward.x < 0f);
            ReleaseStick();

            SaveTrace(where, trace);
            Debug.Log(LogPrefix + where + " walked in: lowered " + Format(deepest) + ", camera/cat speed " + Format(walkIn.FastestCamera / walkIn.FastestCat)
                + ", turns " + walkIn.Turns + "; walked out: speed " + Format(walkOut.FastestCamera / walkOut.FastestCat) + ", turns " + walkOut.Turns);
            Assert.Greater(deepest, LoweredAtLeast, where + ": 전제: 구석에서 카메라가 내려갔다");
            Assert.LessOrEqual(walkIn.FastestCamera, walkIn.FastestCat * MaxCameraSpeedRatio, where + ": 구석으로 걸어 들 때 카메라가 튄다");
            Assert.LessOrEqual(walkOut.FastestCamera, walkOut.FastestCat * MaxCameraSpeedRatio, where + ": 구석에서 걸어 나올 때 카메라가 튄다");
            Assert.AreEqual(0, walkIn.Turns, where + ": 구석으로 걸어 드는 동안 카메라가 오르내렸다 (떤다)");
            Assert.AreEqual(0, walkOut.Turns, where + ": 구석에서 걸어 나오는 동안 카메라가 오르내렸다 (떤다)");
            Assert.LessOrEqual(Vector2.Distance(follow.transform.position, rest), Exact, where + ": 돌아온 뒤 카메라가 틀의 자리로 돌아오지 않았다");
        }

        [UnityTest]
        public IEnumerator SavedInHome_Loaded_FirstFrameIsAlreadyFramed()
        {
            // 뭉치의 자리는 HUD 의 첫 LateUpdate 에 온다 (카메라의 LateUpdate 와의 순서는 정해져 있지 않다). 그 프레임이 그려지기 전에 방이 이미 제자리다.
            StartRecording(PlayModeTestHelpers.HomeRegionId);
            yield return LoadHome(false, _middle, null);
            yield return null;
            yield return null;
            StopRecording();
            CameraFollow follow = FindFollow();
            KeepFramesOf(follow);
            follow.SnapToTarget();
            Vector3 settled = follow.transform.position;
            Assert.Greater(_frames.Count, 0, "전제: 집이 뜬 프레임을 보았다");
            Debug.Log(LogPrefix + "loaded in the home: first frame " + Format(_frames[0].x) + ", " + Format(_frames[0].y) + " settled " + Format(settled.x) + ", " + Format(settled.y));
            AssertFramedAwayFromTheMiddle(settled);
            for (int i = 0; i < _frames.Count; i++)
            {
                Assert.LessOrEqual(Vector2.Distance(_frames[i], settled), Exact, "집에서 불러온 뒤 " + i + " 번째 프레임의 카메라가 자리 잡은 뒤와 다르다");
            }
        }

        [UnityTest]
        public IEnumerator Home_EnteredThroughTheDoor_FirstFrameIsAlreadyFramed()
        {
            yield return LoadWild(false, FarmId, _farmDoorFront, FirstDay, MorningMinute, null);
            yield return null;
            StartRecording(PlayModeTestHelpers.HomeRegionId);
            HoldStick(Vector2.up);
            yield return PlayModeTestHelpers.WaitUntil(
                () => World.CurrentRegion != null && World.CurrentRegion.Id == PlayModeTestHelpers.HomeRegionId && !World.IsTransitioning, "문으로 집에 듦");
            ReleaseStick();
            yield return null;
            StopRecording();
            CameraFollow follow = FindFollow();
            follow.SnapToTarget();
            Vector3 settled = follow.transform.position;
            Assert.Greater(_frames.Count, 0, "전제: 집이 뜬 프레임을 보았다");
            AssertFramedAwayFromTheMiddle(settled);
            Assert.LessOrEqual(Vector2.Distance(_frames[0], settled), Exact, "문으로 든 첫 프레임의 카메라가 자리 잡은 뒤와 다르다");
        }

        [UnityTest]
        public IEnumerator Home_SwitchedToLeftHand_SnapsThatFrameAndOutdoorsStillFollows()
        {
            yield return LoadHome(false, _middle, null);
            yield return null;
            CameraFollow follow = FindFollow();
            HudMirror mirror = Hud().GetComponent<HudMirror>();
            follow.SnapToTarget();
            Vector3 rightHanded = follow.transform.position;

            // 설정 창이 손을 바꾼 프레임: HUD 가 그 프레임의 LateUpdate 에 새 자리를 알리고, 그려지기 전에 방이 거울의 자리에 가 있다.
            StartRecording(PlayModeTestHelpers.HomeRegionId);
            mirror.SetMirrored(true);
            yield return null;
            yield return null;
            StopRecording();
            follow.SnapToTarget();
            Vector3 leftHanded = follow.transform.position;
            Debug.Log(LogPrefix + "hand switched in the home: " + Format(rightHanded.x) + " -> " + Format(leftHanded.x));
            Assert.Greater(rightHanded.x - leftHanded.x, MovedAtLeast, "전제: 이 화면에서 왼손이면 방이 반대쪽으로 붙는다");
            Assert.Greater(_frames.Count, 0, "전제: 바꾼 뒤의 프레임을 보았다");
            Assert.LessOrEqual(Vector2.Distance(_frames[0], leftHanded), Exact, "왼손으로 바꾼 프레임에 방이 미끄러진다 (바로 맞지 않았다)");

            // 바깥 지역은 전과 같다: 뭉치의 자리가 바뀌어도 그 자리에서 맞추지 않고 따라간다.
            mirror.SetMirrored(false);
            Assert.IsTrue(WarpToFarm(), "농장으로 옮기지 못했다");
            yield return null;
            Vector2Int corner = OutdoorCornerCell(follow, mirror);
            StandAt(corner);
            PhoneView.ReportHudCorner();
            follow.SnapToTarget();
            Vector3 before = follow.transform.position;
            mirror.SetMirrored(true);
            Canvas.ForceUpdateCanvases();
            PhoneView.ReportHudCorner();
            Assert.LessOrEqual(Vector2.Distance(follow.transform.position, before), Exact, "바깥에서 뭉치의 자리가 바뀌자 카메라가 바로 맞췄다 (전에는 따라갔다)");
            follow.SnapToTarget();
            Assert.Greater(Vector2.Distance(follow.transform.position, before), LoweredAtLeast, "전제: 이 칸에서는 손을 바꾸면 카메라가 갈 자리가 달라진다");
        }

        [UnityTest]
        public IEnumerator Home_ScreenResized_SnapsWithinAFewFramesInsteadOfSliding()
        {
            yield return LoadHome(false, _middle, null);
            yield return null;
            CameraFollow follow = FindFollow();
            follow.SnapToTarget();
            Vector3 before = follow.transform.position;

            // 화면이 길쭉한 폰으로 바뀐다. PhoneView 의 Settle (카메라를 바로 맞춘다) 을 부르지 않고 게임이 스스로 맞추는지 본다.
            StartRecording(PlayModeTestHelpers.HomeRegionId);
            _view = PhoneView.Begin(PhoneView.WideWidth, PhoneView.WideHeight);
            for (int i = 0; i < WatchFrames; i++)
            {
                yield return null;
            }

            StopRecording();
            follow.SnapToTarget();
            Vector3 settled = follow.transform.position;
            Debug.Log(LogPrefix + "screen resized in the home: " + Format(before.x) + " -> " + Format(settled.x) + " frames " + DescribeFrames());
            Assert.Greater(Vector2.Distance(settled, before), MovedAtLeast, "전제: 화면이 바뀌면 방의 자리가 달라진다");
            Assert.GreaterOrEqual(_frames.Count, WatchFrames - 1, "전제: 바뀐 뒤의 프레임을 보았다");
            for (int i = SettleFrames; i < _frames.Count; i++)
            {
                Assert.LessOrEqual(Vector2.Distance(_frames[i], settled), Exact, "화면이 바뀐 뒤 " + i + " 번째 프레임에도 방이 미끄러지는 중이다: " + DescribeFrames());
            }
        }

        [UnityTest]
        public IEnumerator Home_RoomFrameSwitchedOff_SitsInTheMiddle([Values(BaseLevel, ExpandedLevel)] int level)
        {
            yield return LoadFramedHome(new Vector3Int(PhoneView.WideWidth, PhoneView.WideHeight, 1), false, level, true);
            CameraFollow follow = FindFollow();
            Bounds grid = World.CurrentRegion.WorldBounds;
            follow.SnapToTarget();
            Assert.Greater(Vector2.Distance(follow.transform.position, grid.center), MovedAtLeast, "전제: 틀을 켠 방은 가운데가 아니다");

            // 에셋을 고치지 않는다: 복사한 수치에서 스위치를 끄고 이 씬의 카메라에만 끼운다.
            _controlsCopy = UnityEngine.Object.Instantiate(Controls());
            SetPrivate(_controlsCopy, "_isRoomFramed", false);
            SetPrivate(follow, "_controls", _controlsCopy);
            follow.SnapToTarget();
            Assert.AreEqual(grid.center.x, follow.transform.position.x, Exact, "스위치를 껐는데 방이 가로로 가운데가 아니다");
            Assert.AreEqual(grid.center.y, follow.transform.position.y, Exact, "스위치를 껐는데 방이 세로로 가운데가 아니다");
        }

        [UnityTest]
        public IEnumerator Home_EastColumnBlockedByFurniture_KeepsTheSameFrame()
        {
            // 걷는 범위는 지형만으로 정한다. 가구가 동쪽 열을 다 막아도 방이 덜 붙지 않는다 (19.5:9 의 처음 집은 걷는 끝으로 자리가 정해진다).
            var screen = new Vector3Int(PhoneView.WideWidth, PhoneView.WideHeight, 1);
            yield return LoadFramedHome(screen, false, BaseLevel, true);
            FindFollow().SnapToTarget();
            Vector3 bare = FindFollow().transform.position;
            _view.End();
            _view = null;

            int east = PlayModeTestHelpers.HomeWidth - 2;
            var pieces = new List<string>();
            for (int y = FloorFirstRow; y < FloorTop; y++)
            {
                pieces.Add(PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.ChairItemId, east, y));
            }

            yield return LoadHome(
                true, _middle, null, PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(BaseLevel, pieces.ToArray()));
            yield return BeginView(screen, false);
            Assert.IsFalse(World.CurrentRegion.WalkGrid.IsWalkable(new Vector2Int(east, FloorFirstRow)), "전제: 동쪽 열이 가구로 막혔다");
            StandAt(_middle);
            FindFollow().SnapToTarget();
            Assert.LessOrEqual(Vector2.Distance(FindFollow().transform.position, bare), Exact, "가구로 동쪽 열을 막자 방의 자리가 달라졌다");

            // 자고 일어나면 가구가 놓인 방에서 고양이가 다시 놓인다 (카메라가 걷는 범위를 다시 받는다). 그때도 같다.
            Assert.IsTrue(World.PlaceAtWakeSpot(), "전제: 깨어나는 자리로 옮겼다");
            StandAt(_middle);
            FindFollow().SnapToTarget();
            Assert.LessOrEqual(Vector2.Distance(FindFollow().transform.position, bare), Exact, "자고 일어나자 방의 자리가 달라졌다");
        }

        [UnityTest]
        public IEnumerator Home_FramedCameraAndHudReporter_LateUpdate_AllocateNothing()
        {
            // 방의 틀을 세는 카메라와 Safe Area 를 함께 알리는 HUD 의 매 프레임이 할당하지 않는다. 구석 (구석 규칙이 함께 일한다) 에서도 같다.
            var screen = new Vector3Int(PhoneView.WideWidth, PhoneView.WideHeight, 1);
            yield return LoadFramedHome(screen, false, ExpandedLevel, true);
            CameraFollow follow = FindFollow();
            Action cameraLateUpdate = PrivateAction(follow, "LateUpdate");
            Action reporterLateUpdate = PrivateAction(Hud().GetComponent<HudCornerReporter>(), "LateUpdate");
            cameraLateUpdate();
            reporterLateUpdate();
            Assert.That(() => cameraLateUpdate(), Is.Not.AllocatingGCMemory(), "방의 틀에 선 카메라의 LateUpdate");
            Assert.That(() => reporterLateUpdate(), Is.Not.AllocatingGCMemory(), "HUD 의 자리를 알리는 LateUpdate");

            StandAt(new Vector2Int(PlayModeTestHelpers.HomeLargeWidth - 2, FloorFirstRow));
            yield return null;
            cameraLateUpdate();
            Assert.That(() => cameraLateUpdate(), Is.Not.AllocatingGCMemory(), "구석에서 내려간 카메라의 LateUpdate");
        }

        private static Action PrivateAction(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, target.GetType().Name + "." + methodName + " 이 없다");
            return (Action)Delegate.CreateDelegate(typeof(Action), target, method);
        }

        // 집 (그 단계) 을 저장으로 띄우고 그 화면과 손으로 바꾼다. 고양이는 방의 가운데쯤에 선다.
        private IEnumerator LoadFramedHome(Vector3Int screen, bool isMirrored, int level, bool isFrozen)
        {
            yield return LoadHome(isFrozen, _middle, null, PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(level));
            int width = level == ExpandedLevel ? PlayModeTestHelpers.HomeLargeWidth : PlayModeTestHelpers.HomeWidth;
            Assert.AreEqual(width, World.CurrentRegion.WalkGrid.Width, "전제: 그 단계의 집이다");
            yield return BeginView(screen, isMirrored);
        }

        private IEnumerator BeginView(Vector3Int screen, bool isMirrored)
        {
            _view = PhoneView.Begin(screen.x, screen.y);
            yield return _view.Settle(screen.z != 0);
            Hud().GetComponent<HudMirror>().SetMirrored(isMirrored);
            Canvas.ForceUpdateCanvases();
            PhoneView.ReportHudCorner();
            FindFollow().SnapToTarget();
        }

        // 바닥의 걸을 수 있는 칸 (문 칸의 줄은 뺀다).
        private static IEnumerable<Vector2Int> FloorCells(Region home)
        {
            WalkGrid grid = home.WalkGrid;
            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    var cell = new Vector2Int(grid.Origin.x + x, grid.Origin.y + y);
                    if (cell.y >= FloorFirstRow && grid.IsWalkable(cell))
                    {
                        yield return cell;
                    }
                }
            }
        }

        // 설계 §4.4 의 값 (칸의 가운데에 섰을 때 구석 규칙이 내리는 가장 큰 양) 에 0.01 을 더했다: 꺾쇠의 윗변이 설계의 6.79 가 아니라 실측 6.80 이라 방이 그만큼 높다.
        private static float LowerLimit(Vector3Int screen, int level)
        {
            if (screen.x == TabletWidth)
            {
                return 0.73f;
            }

            Assert.AreEqual(ExpandedLevel, level, "폰의 처음 집에서는 구석 규칙이 일하지 않는다");
            return screen.x == PhoneView.SmallWidth ? 0.97f : 1.56f;
        }

        // from 에서 to 까지 고양이를 조금씩 옮기고 되돌아오며, 카메라가 가려는 자리가 한 걸음에 움직인 몫의 가장 큰 값을 잰다.
        private float StepRatio(CameraFollow follow, Vector3 from, Vector3 to)
        {
            int steps = Mathf.RoundToInt(Vector2.Distance(from, to) / StepCells);
            float step = Vector2.Distance(from, to) / steps;
            float z = Player.transform.position.z;
            float largest = 0f;
            Vector3 previous = Vector3.zero;
            for (int i = 0; i <= steps * 2; i++)
            {
                float t = i <= steps ? (float)i / steps : (float)(steps * 2 - i) / steps;
                Vector3 cat = Vector3.Lerp(from, to, t);
                cat.z = z;
                Player.transform.position = cat;
                follow.SnapToTarget();
                Vector3 now = follow.transform.position;
                if (i > 0)
                {
                    largest = Mathf.Max(largest, Vector2.Distance(now, previous) / step);
                }

                previous = now;
            }

            return largest;
        }

        // 스틱을 민 채로 arrived 가 되고 카메라가 멈출 때까지 프레임마다 고양이와 카메라의 자리를 적는다: 가장 빠른 걸음, 가장 빠른 카메라, 카메라의 세로 방향이 바뀐 횟수.
        private IEnumerator Walk(CameraFollow follow, StringBuilder trace, WalkRecord record, Func<bool> arrived)
        {
            Vector3 catBefore = Player.transform.position;
            Vector3 cameraBefore = follow.transform.position;
            float direction = 0f;
            int frame = 0;
            int still = 0;
            for (; frame < WalkFrameLimit && still < StillFrames; frame++)
            {
                yield return null;
                Vector3 cat = Player.transform.position;
                Vector3 camera = follow.transform.position;
                record.FastestCat = Mathf.Max(record.FastestCat, Vector2.Distance(cat, catBefore));
                record.FastestCamera = Mathf.Max(record.FastestCamera, Vector2.Distance(camera, cameraBefore));
                float moved = camera.y - cameraBefore.y;
                if (Mathf.Abs(moved) > TurnNoise)
                {
                    if (direction != 0f && Mathf.Sign(moved) != direction)
                    {
                        record.Turns++;
                    }

                    direction = Mathf.Sign(moved);
                }

                trace.Append(Time.frameCount).Append(',').Append(Format(cat.x)).Append(',').Append(Format(cat.y)).Append(',')
                    .Append(Format(camera.x)).Append(',').Append(Format(camera.y)).Append('\n');
                still = arrived() && Vector2.Distance(camera, cameraBefore) < TurnNoise * TurnNoise ? still + 1 : 0;
                catBefore = cat;
                cameraBefore = camera;
            }

            Assert.Less(frame, WalkFrameLimit, "걸음이 끝나지 않았다");
            Assert.Greater(record.FastestCat, 0f, "전제: 고양이가 걸었다");
        }

        private static void SaveTrace(string where, StringBuilder trace)
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                return;
            }

            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, TraceFilePrefix + where.Replace(' ', '-').Replace(':', '_') + TraceExtension), trace.ToString());
        }

        // 그려지기 직전 (모든 LateUpdate 뒤, 캔버스를 그리기 전) 의 카메라 자리를 그 지역에 있는 동안 프레임마다 적는다.
        private void StartRecording(string regionId)
        {
            _frames.Clear();
            _frameCameras.Clear();
            _recordRegionId = regionId;
            if (!_isRecording)
            {
                Canvas.willRenderCanvases += OnWillRenderCanvases;
                _isRecording = true;
            }
        }

        private void StopRecording()
        {
            if (_isRecording)
            {
                Canvas.willRenderCanvases -= OnWillRenderCanvases;
                _isRecording = false;
            }
        }

        private void OnWillRenderCanvases()
        {
            WorldController world = UnityEngine.Object.FindAnyObjectByType<WorldController>();
            CameraFollow follow = UnityEngine.Object.FindAnyObjectByType<CameraFollow>();
            if (world == null || follow == null || world.CurrentRegion == null || world.CurrentRegion.Id != _recordRegionId)
            {
                return;
            }

            // 한 프레임에 여러 번 불려도 마지막 것만 남긴다.
            if (_frames.Count > 0 && _lastRecordedFrame == Time.frameCount)
            {
                _frames[_frames.Count - 1] = follow.transform.position;
                _frameCameras[_frames.Count - 1] = follow;
                return;
            }

            _lastRecordedFrame = Time.frameCount;
            _frames.Add(follow.transform.position);
            _frameCameras.Add(follow);
        }

        // 지금 씬의 카메라가 아닌 것 (씬을 다시 불러오기 전의 카메라) 이 남긴 프레임을 버린다.
        private void KeepFramesOf(CameraFollow follow)
        {
            for (int i = _frames.Count - 1; i >= 0; i--)
            {
                if (_frameCameras[i] != follow)
                {
                    _frames.RemoveAt(i);
                    _frameCameras.RemoveAt(i);
                }
            }
        }

        private string DescribeFrames()
        {
            var text = new StringBuilder();
            for (int i = 0; i < _frames.Count; i++)
            {
                text.Append(i == 0 ? string.Empty : " | ").Append(Format(_frames[i].x)).Append(',').Append(Format(_frames[i].y));
            }

            return text.ToString();
        }

        // 틀의 자리가 가운데와 다르다 (이 화면에서 시험이 헛돌지 않는다).
        private void AssertFramedAwayFromTheMiddle(Vector3 settled)
        {
            Bounds grid = World.CurrentRegion.WorldBounds;
            Assert.Greater(Mathf.Abs(settled.x - grid.center.x), MovedAtLeast, "전제: 이 화면에서 방이 가로로 붙는다");
            Assert.Greater(settled.y - grid.center.y, MovedAtLeast, "전제: 방이 세로로 위 띠에 맞는다");
        }

        // 농장에서 손을 바꾸면 카메라가 갈 자리가 달라지는 걷는 칸 (뭉치 쪽 아래 구석) 을 찾는다.
        private Vector2Int OutdoorCornerCell(CameraFollow follow, HudMirror mirror)
        {
            Region farm = World.CurrentRegion;
            WalkGrid grid = farm.WalkGrid;
            var portals = new HashSet<Vector2Int>();
            foreach (RegionPortal portal in farm.GetComponentsInChildren<RegionPortal>(true))
            {
                portals.Add(farm.WorldToCell(portal.transform.position));
            }

            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = grid.Width - 1; x >= 0; x--)
                {
                    // 포털 칸에 서면 지역을 넘는다.
                    var cell = new Vector2Int(grid.Origin.x + x, grid.Origin.y + y);
                    if (!grid.IsWalkable(cell) || portals.Contains(cell))
                    {
                        continue;
                    }

                    StandAt(cell);
                    mirror.SetMirrored(false);
                    Canvas.ForceUpdateCanvases();
                    PhoneView.ReportHudCorner();
                    follow.SnapToTarget();
                    Vector3 right = follow.transform.position;
                    mirror.SetMirrored(true);
                    Canvas.ForceUpdateCanvases();
                    PhoneView.ReportHudCorner();
                    follow.SnapToTarget();
                    Vector3 left = follow.transform.position;
                    mirror.SetMirrored(false);
                    Canvas.ForceUpdateCanvases();
                    if (Vector2.Distance(left, right) > LoweredAtLeast)
                    {
                        return cell;
                    }
                }
            }

            Assert.Fail("농장에 손을 바꾸면 카메라가 달라지는 칸이 없다 (재는 방식이 틀렸다)");
            return default;
        }

        private bool WarpToFarm()
        {
            WorldDefinition world = PlayModeTestHelpers.FindLoadedAsset<WorldDefinition>();
            for (int i = 0; i < world.RegionCount; i++)
            {
                RegionDefinition definition = world.GetRegion(i);
                if (definition.Id != FarmId)
                {
                    continue;
                }

                SpawnPoint[] spawns = definition.Prefab.GetComponentsInChildren<SpawnPoint>(true);
                return spawns.Length > 0 && World.WarpTo(FarmId, spawns[0].Id);
            }

            return false;
        }

        // 위 판 (날씨, 시계, 재화, 설정) 의 아랫변 가운데 가장 낮은 것 (월드 y).
        private float TopPlatesBottom(Camera camera)
        {
            float lowest = float.PositiveInfinity;
            Transform hud = Hud();
            for (int i = 0; i < s_topPlates.Length; i++)
            {
                Transform plate = hud.Find(s_topPlates[i]);
                Assert.IsNotNull(plate, "위 판이 없다: " + s_topPlates[i]);
                lowest = Mathf.Min(lowest, WorldRectOf(camera, (RectTransform)plate).yMin);
            }

            return lowest;
        }

        // 조작 뭉치의 보이는 그림 넷: 동작 버튼의 그림 (누르는 영역은 더 넓다), 든 것 칸과 그 위의 손잡이 (누르는 판은 더 넓고 보이지 않는다), 지도.
        private RectTransform[] ClusterPictures()
        {
            Transform hud = Hud();
            Transform action = hud.Find(ActionButtonName);
            Assert.IsNotNull(action, "동작 버튼이 없다");
            Transform map = hud.Find(MapButtonName);
            Assert.IsNotNull(map, "지도 버튼이 없다");
            Transform held = HotbarToggle().Find(HotbarHeldName);
            Assert.IsNotNull(held, "든 것 칸이 없다");
            Transform tab = held.Find(HotbarTabName);
            Assert.IsNotNull(tab, "든 것 칸의 손잡이가 없다");
            return new[] { (RectTransform)action.Find(PictureName), (RectTransform)held, (RectTransform)tab, (RectTransform)map };
        }

        // UI 의 사각형이 이 화면에서 덮는 월드 사각형.
        private Rect WorldRectOf(Camera camera, RectTransform rect)
        {
            Rect pixels = _view.RectOf(rect);
            float halfHeight = camera.orthographicSize;
            float halfWidth = halfHeight * camera.aspect;
            Vector3 at = camera.transform.position;
            float left = at.x - halfWidth;
            float bottom = at.y - halfHeight;
            return Rect.MinMaxRect(
                left + pixels.xMin / _view.Width * halfWidth * 2f,
                bottom + pixels.yMin / _view.Height * halfHeight * 2f,
                left + pixels.xMax / _view.Width * halfWidth * 2f,
                bottom + pixels.yMax / _view.Height * halfHeight * 2f);
        }

        private static float OverlapArea(Rect a, Rect b)
        {
            float width = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            float height = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return width > 0f && height > 0f ? width * height : 0f;
        }

        private static Transform Hud()
        {
            GameObject hud = GameObject.Find(HudName);
            Assert.IsNotNull(hud, "HUD 캔버스가 없다");
            return hud.transform;
        }

        private static HudCornerReporter Reporter()
        {
            return Hud().GetComponent<HudCornerReporter>();
        }

        private static CameraFollow FindFollow()
        {
            CameraFollow follow = UnityEngine.Object.FindAnyObjectByType<CameraFollow>();
            Assert.IsNotNull(follow, "카메라 따라가기가 없다");
            return follow;
        }

        private static ControlSettings Controls()
        {
            return PlayModeTestHelpers.FindLoadedAsset<ControlSettings>();
        }

        private static void SetPrivate(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, target.GetType().Name + "." + fieldName + " 이 없다");
            field.SetValue(target, value);
        }

        private static string Label(Vector3Int screen, bool isMirrored, int level)
        {
            string size = screen.x == PhoneView.SmallWidth ? "16:9" : screen.x == TabletWidth ? "4:3" : "19.5:9";
            return size + (isMirrored ? " left" : " right") + (level == ExpandedLevel ? " large" : " first");
        }

        private static string Format(float value)
        {
            return value.ToString("F3", CultureInfo.InvariantCulture);
        }

        private static string Describe(Rect rect)
        {
            return "(x " + Format(rect.xMin) + "–" + Format(rect.xMax) + ", y " + Format(rect.yMin) + "–" + Format(rect.yMax) + ")";
        }

        private sealed class WalkRecord
        {
            public float FastestCat { get; set; }

            public float FastestCamera { get; set; }

            public int Turns { get; set; }
        }
    }
}
