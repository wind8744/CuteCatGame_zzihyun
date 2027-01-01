using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Settings;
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
    /// 리뷰 뒤에 고친 것 (M10g): 문을 가리키는 핀이 깔개의 바로 위에 뜬다 (홈 막대의 여백이 있는 폰도). 실내의 핀은 버튼을 덮지 않는다.
    /// 접힌 목표 판은 시설의 그림과 꺾쇠를 덮지 않는다 (두 언어의 가장 넓은 글로). 조작 뭉치를 버튼마다 재어 덜 내려가고, 뭉치가 바뀐 순간에는 틀이 잡는 축만 맞춘다.
    /// 바깥은 전보다 더 내려가는 칸이 없고 고양이가 버튼에 가리지 않는다.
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
        private const string GuideSectionId = "guide";
        private const string FirstDayGuideJson = "{\"_isOn\":true,\"_goalIds\":[],\"_lineIds\":[]}";
        private const string GoalPlatePath = "GuideGoal/Plate";
        private const string GoalTapName = "Tap";
        private const string PinDiscPath = "GuidePointer/Disc";
        private const string PinTailName = "Tail";
        private const string KoreanCode = "ko";
        private const string EnglishCode = "en";

        private const int TabletWidth = 2048;
        private const int TabletHeight = 1536;
        private const int BaseLevel = 0;
        private const int ExpandedLevel = 1;
        private const int SecondDay = 2;

        // 이날 자면 선물이 없는 아침이다 (선물은 2일째 하루뿐이다).
        private const int GiftlessDay = 5;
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

        // 폰의 처음 집에서 벽에 붙은 구석 자리 (칸의 가운데보다 몸의 반지름만큼 더 구석) 의 한도. 뭉치를 사각형 하나로 재던 때에는 16:9 에서 0.21 칸
        // 내려갔다 (지도 버튼의 곁인데 동작 버튼의 높이로 쟀다). 버튼마다 재면 0 이다 (M10g 고침): 걸어서 닿는 끝이 어느 버튼의 곁도 아니다.
        private const float WallCornerLimit = 0.001f;

        // 넓힌 집의 문 안의 칸 (문의 열) 에 섰을 때 카메라가 내려가도 되는 양 (칸). 실측: 왼손 16:9 0.24, 19.5:9 0.23 (지도 버튼의 번짐), 오른손 0.
        private const float DoorColumnLimit = 0.25f;

        // 핀: 한 번 흘리는 시간과 횟수, 아래를 가리키는 각도, 문의 열에서 벗어나도 되는 폭과 깔개의 윗변에서 끝까지의 한도 (칸. 틈 10 + 튐 12 단위 = 0.17 칸).
        private const float PinStep = 0.25f;
        private const int PinTicks = 4;
        private const float PinDown = 270f;
        private const float PinAside = 0.05f;
        private const float PinAboveMat = 0.2f;

        // 목표 판의 시간을 흘리는 걸음 (초) 과, 할당을 재는 한 프레임 (초).
        private const float PlateStep = 0.25f;
        private const float PlateFrame = 0.01f;

        // 글을 보이는 시간의 앞뒤로 두는 여유 (초): 시험이 세는 시간과 판이 센 시간이 몇 프레임 어긋나도 된다.
        private const float PlateSlack = 1f;

        // 창을 닫은 뒤, 접힌 판이 튀지 않는지 지켜보는 프레임. 접힌 판의 폭이 달라져도 되는 양 (단위).
        private const int CloseWatchFrames = 40;
        private const float FoldedWidthSlack = 0.5f;
        private const float FoldedShare = 0.7f;

        // 책장의 앞 (판 밑), 화덕의 앞 (오른손의 처음 집에서는 판 밖).
        private static readonly Vector2Int s_belowBookshelf = new Vector2Int(3, 5);
        private static readonly Vector2Int s_belowStove = new Vector2Int(6, 5);

        // 고양이의 몸 (발에서 좌우, 위로. 칸). GuidePointer 가 고양이를 피할 때 쓰는 크기와 같다.
        private const float CatHalfWidth = 0.32f;
        private const float CatHeight = 0.76f;

        // 집의 친구가 스틱을 쥐는 엄지의 쉬는 자리 (원판) 에 가려도 되는 몫 (셋의 합). 4:3 의 왼손 넓힌 집만 0.42 가 남는다: 방이 화면을 채워
        // 서쪽은 버튼 밑이고 가운데쯤의 자리가 원판의 끝에 걸친다.
        private const float ThumbCoverLimit = 0.01f;
        private const float TabletLeftLargeThumbCover = 0.45f;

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
        private readonly Vector2Int _largeEastCorner = new Vector2Int(11, 1);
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
            // 앉는 차례는 조작 손을 따른다 (M10g 고침): 왼손 조작의 처음 집에서는 서쪽 (버튼 쪽) 부터 앉아 스틱을 쥐는 엄지 밑에 오지 않는다.
            Services.Get<DeviceSettings>().SetLeftHanded(isMirrored);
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

            // 스틱을 쥐는 엄지의 쉬는 자리 (첫 걸음 전에만 보이는 흐린 원판의 자리). 전에는 왼손 조작의 처음 집에서 첫 자리들이 엄지 아래였다
            // (셋 가운데 16:9 2.0, 19.5:9 2.8, 4:3 1.4). 이제 처음 집의 자리는 손을 따라 거울이다.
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
            bool isTabletLeftLarge = screen.x == TabletWidth && isMirrored && level == ExpandedLevel;
            Assert.LessOrEqual(
                underStick, isTabletLeftLarge ? TabletLeftLargeThumbCover : ThumbCoverLimit, where + ": 집의 친구가 스틱을 쥐는 엄지의 쉬는 자리 밑에 앉았다");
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

        // ------------------------------------------------------------------ M10g 의 리뷰 뒤에 고친 것

        [UnityTest]
        public IEnumerator GuidePin_AtTheHomeDoor_FloatsRightAboveTheMat(
            [ValueSource(nameof(Screens))] Vector3Int screen, [Values(false, true)] bool isMirrored, [Values(BaseLevel, ExpandedLevel)] int level)
        {
            // 첫날의 아침: 안내가 켜져 있고 아직 한 걸음도 걷지 않았다 (쉬는 스틱의 원판이 떠 있다). 할 일은 농장에 있어 안내는 집의 문을 가리킨다.
            // 문 칸은 방의 틀에서 화면 아랫변에 걸친다 (가운데가 0.15 칸 위). 노치 폰에서는 그 가운데가 홈 막대의 여백 안이다.
            yield return LoadHome(
                true, _middle, null, PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(level), GuideSectionId, FirstDayGuideJson);
            yield return BeginView(screen, isMirrored);
            GuideController guide = UnityEngine.Object.FindAnyObjectByType<GuideController>();
            yield return PlayModeTestHelpers.WaitUntil(() => guide.IsPointingElsewhere, "안내가 집의 문을 가리킴");
            GuidePointer pointer = UnityEngine.Object.FindAnyObjectByType<GuidePointer>();
            CameraFollow follow = FindFollow();
            Camera camera = follow.GetComponent<Camera>();
            follow.SnapToTarget();
            for (int i = 0; i < PinTicks; i++)
            {
                pointer.Advance(PinStep);
            }

            string where = Label(screen, isMirrored, level);
            Transform restHint = Hud().Find(StickZoneName + "/" + StickRestHintName);
            Assert.IsNotNull(restHint, "스틱의 쉬는 자리 원판이 없다");
            Assert.IsTrue(restHint.GetComponentInParent<StickRestHint>().IsShown, where + ": 전제: 쉬는 스틱의 원판이 떠 있다");
            Assert.IsTrue(pointer.IsShown, where + ": 문을 가리키는 핀이 보이지 않는다");
            Assert.IsTrue(pointer.IsInside, where + ": 보이는 문을 화면 밖의 대상으로 쳤다 (핀이 화면 가장자리의 틀에 선다)");

            Region home = World.CurrentRegion;
            RegionPortal door = home.GetComponentInChildren<RegionPortal>(true);
            Assert.IsNotNull(door, where + ": 전제: 집에 문이 있다");
            Rect mat = home.CellArea(home.WorldToCell(door.transform.position));
            Rect pixels = PinPixels(pointer, out float angle);
            Rect pin = WorldRectOfPixels(camera, pixels);
            float pixel = camera.orthographicSize * 2f / screen.y * PixelSlack;
            Debug.Log(LogPrefix + where + " door pin " + Describe(pin) + " tip above the mat by " + Format(pin.yMin - mat.yMax) + " (mat top " + Format(mat.yMax) + ")");
            Assert.AreEqual(PinDown, angle, 1f, where + ": 핀이 아래를 가리키지 않는다");
            Assert.AreEqual(mat.center.x, pin.center.x, PinAside, where + ": 핀이 문의 열에 있지 않다");
            Assert.GreaterOrEqual(pin.yMin, mat.yMax - pixel, where + ": 핀의 끝이 깔개를 덮는다");
            Assert.LessOrEqual(pin.yMin - mat.yMax, PinAboveMat, where + ": 핀이 깔개의 바로 위가 아니다 (바닥 한가운데에 떠 있다)");

            // 핀은 Safe Area 안이고 조작 뭉치와 쉬는 스틱을 덮지 않는다.
            AssertInside(pixels, _view.SafeArea, where + ": 문의 핀");
            foreach (RectTransform picture in ClusterPictures())
            {
                Assert.IsFalse(pixels.Overlaps(_view.RectOf(picture)), where + ": 문의 핀이 " + picture.name + " 을 덮는다");
            }

            Assert.IsFalse(pixels.Overlaps(_view.RectOf((RectTransform)restHint)), where + ": 문의 핀이 쉬는 스틱을 덮는다");
        }

        [UnityTest]
        public IEnumerator GuidePin_OverAnyHomeFloorCell_StaysOffTheButtonsAndInsideTheSafeArea(
            [ValueSource(nameof(Screens))] Vector3Int screen, [Values(false, true)] bool isMirrored, [Values(BaseLevel, ExpandedLevel)] int level)
        {
            // 실내의 핀은 화면 아래까지 내려온다 (문을 가리키려고). 그 높이에 있는 조작 뭉치는 스스로 비킨다: 바닥 어느 칸을 가리켜도 버튼을 덮지 않는다.
            yield return LoadFramedHome(screen, isMirrored, level, true);
            EventBus bus = Services.Get<EventBus>();
            GuidePointer pointer = UnityEngine.Object.FindAnyObjectByType<GuidePointer>();
            Region home = World.CurrentRegion;
            string where = Label(screen, isMirrored, level);
            StandAt(_middle);
            FindFollow().SnapToTarget();
            bus.Publish(new GuideGoalChanged(GuideGoalKind.Ship, string.Empty, 0, 0, ActionKind.Ship, false));

            var buttons = new List<Rect>();
            RectTransform[] pictures = ClusterPictures();
            foreach (RectTransform picture in pictures)
            {
                buttons.Add(_view.RectOf(picture));
            }

            var cells = new List<Vector2Int>(FloorCells(home));
            RegionPortal door = home.GetComponentInChildren<RegionPortal>(true);
            cells.Add(home.WorldToCell(door.transform.position));
            int shown = 0;
            int step = 0;
            foreach (Vector2Int cell in cells)
            {
                Rect area = home.CellArea(cell);
                bus.Publish(new GuidePointerChanged(true, new Vector3(area.center.x, area.center.y, 0f), area.yMax, false, false, ++step));
                pointer.Advance(PinStep);
                pointer.Advance(PinStep);
                if (!pointer.IsShown)
                {
                    // 고양이의 바로 곁이라 설 자리가 없다 (꺾쇠에 맡긴다).
                    continue;
                }

                shown++;
                Rect pin = PinPixels(pointer, out _);
                AssertInside(pin, _view.SafeArea, where + ": 칸 " + cell + " 의 핀");
                for (int b = 0; b < buttons.Count; b++)
                {
                    Assert.IsFalse(pin.Overlaps(buttons[b]), where + ": 칸 " + cell + " 의 핀 " + pin + " 이 " + pictures[b].name + " " + buttons[b] + " 을 덮는다");
                }
            }

            Assert.Greater(shown, cells.Count / 2, where + ": 전제: 대부분의 칸에서 핀이 보인다");
        }

        [UnityTest]
        public IEnumerator GoalPlate_FoldedInTheHome_CoversNoStationOrMark_WithTheWidestWords(
            [ValueSource(nameof(Screens))] Vector3Int screen,
            [Values(false, true)] bool isMirrored,
            [Values(BaseLevel, ExpandedLevel)] int level,
            [Values(KoreanCode, EnglishCode)] string locale)
        {
            // 방의 틀에서는 목표 판의 자리가 북쪽 줄의 시설 위다. 실제로 뜨는 가장 넓은 글 (꼬리 "축사 4/5" 까지) 로 본다:
            // 펴진 판은 시설과 꺾쇠를 덮지만 (들어선 뒤의 몇 초만 펴져 있다), 접힌 판 (그림과 수) 은 어느 시설의 그림도 숨 쉬는 꺾쇠의 획도 덮지 않는다.
            yield return LoadFramedHome(screen, isMirrored, level, true);
            SelectLocale(locale);
            yield return null;
            CameraFollow follow = FindFollow();
            Camera camera = follow.GetComponent<Camera>();
            GuideSettings guide = PlayModeTestHelpers.FindLoadedAsset<GuideSettings>();
            GuideGoalPlate plate = UnityEngine.Object.FindAnyObjectByType<GuideGoalPlate>();
            var plateRect = (RectTransform)Hud().Find(GoalPlatePath);
            Assert.IsNotNull(plateRect, "목표 판이 없다");
            ActionTargetMark mark = UnityEngine.Object.FindAnyObjectByType<ActionTargetMark>(FindObjectsInactive.Include);
            string where = Label(screen, isMirrored, level) + " " + locale;

            StandFacing(_middle, Vector2Int.down);
            yield return null;
            yield return null;
            Assert.IsFalse(mark.IsVisible, where + ": 전제: 방의 가운데에서는 겨누는 것이 없다");
            follow.SnapToTarget();
            KoreanLayoutTests.ShowWidestGuideGoal(out float widest);
            Assert.IsFalse(plate.IsFolded, where + ": 전제: 새 목표는 실내에서도 펴서 보인다");
            Canvas.ForceUpdateCanvases();
            Rect open = WorldRectOf(camera, plateRect);
            Rect openTap = _view.HitRectOf(plateRect.Find(GoalTapName).GetComponent<Graphic>());

            // 글을 펴 두는 시간이 다하면 접힌다 (접히는 미끄러짐까지 넘긴다).
            for (float passed = 0f; passed < guide.RoomGoalSeconds + guide.GoalFoldSeconds + PlateStep; passed += PlateStep)
            {
                plate.Advance(PlateStep);
            }

            Assert.IsTrue(plate.IsFolded, where + ": 글을 펴 두는 시간이 지났는데 판이 접히지 않았다");
            Canvas.ForceUpdateCanvases();
            Rect folded = WorldRectOf(camera, plateRect);
            Rect foldedTap = _view.HitRectOf(plateRect.Find(GoalTapName).GetComponent<Graphic>());
            Assert.Less(folded.width, open.width - Exact, where + ": 접힌 판이 펴진 판보다 좁지 않다");
            Assert.AreEqual(openTap.width, foldedTap.width, PixelSlack, where + ": 접히자 누르는 자리가 줄었다");
            Assert.AreEqual(openTap.xMin, foldedTap.xMin, PixelSlack, where + ": 접히자 누르는 자리가 옮겨 갔다");

            int openCovers = 0;
            foreach ((string name, Vector2Int stand, Vector2Int facing) in s_aims)
            {
                StandFacing(stand, facing);
                yield return null;
                yield return null;
                Assert.IsTrue(mark.IsVisible, where + " " + name + ": 전제: 꺾쇠가 떴다");
                follow.SnapToTarget();
                Canvas.ForceUpdateCanvases();
                Rect now = WorldRectOf(camera, plateRect);
                Rect strokes = mark.Strokes;
                Assert.IsTrue(plate.IsFolded, where + " " + name + ": 글을 보일 시간이 다했는데 판이 펴졌다");
                Assert.AreEqual(folded.width, now.width, Exact, where + " " + name + ": 겨누는 동안 접힌 판의 폭이 달라졌다");
                Assert.IsFalse(now.Overlaps(strokes), where + " " + name + ": 접힌 판 " + Describe(now) + " 이 꺾쇠의 획 " + Describe(strokes) + " 을 덮는다");
                Assert.IsFalse(now.Overlaps(mark.Area), where + " " + name + ": 접힌 판 " + Describe(now) + " 이 대상의 그림 " + Describe(mark.Area) + " 을 덮는다");
                if (open.Overlaps(strokes) || open.Overlaps(mark.Area))
                {
                    openCovers++;
                }
            }

            Debug.Log(LogPrefix + where + " widest goal plate " + Format(widest) + " units: open " + Describe(open) + " covers " + openCovers + "/" + s_aims.Length
                + " aims, folded " + Describe(folded));
            if (!isMirrored && level == BaseLevel)
            {
                Assert.Greater(openCovers, 0, where + ": 전제: 오른손의 처음 집에서 펴진 가장 넓은 판은 시설이나 꺾쇠를 덮는다 (그래서 접는다)");
            }
        }

        // ------------------------------------------------------------------ M10g 의 재리뷰 뒤에 고친 것: 목표 판은 겨눈 것을 덮을 때만 접힌다

        [UnityTest]
        public IEnumerator GoalPlate_InTheHome_FoldsForAnAim_OnlyWhenItsWordsWouldCoverIt(
            [ValueSource(nameof(Screens))] Vector3Int screen, [Values(false, true)] bool isMirrored, [Values(BaseLevel, ExpandedLevel)] int level)
        {
            // 동작 버튼이 할 일을 낸다고 접지 않는다: 펴진 판 (가장 넓은 글) 이 그 꺾쇠의 획을 실제로 덮을 때만 접는다.
            // 왼손의 처음 집처럼 방이 판의 반대쪽에 붙으면 어느 시설을 겨눠도 펴진 채다. 침대의 꺾쇠는 판 밑이 아니다 (깨어난 자리에서 글이 접히지 않는다).
            yield return LoadFramedHome(screen, isMirrored, level, true);
            SelectLocale(EnglishCode);
            yield return null;
            CameraFollow follow = FindFollow();
            Camera camera = follow.GetComponent<Camera>();
            GuideGoalPlate plate = UnityEngine.Object.FindAnyObjectByType<GuideGoalPlate>();
            var plateRect = (RectTransform)Hud().Find(GoalPlatePath);
            ActionTargetMark mark = UnityEngine.Object.FindAnyObjectByType<ActionTargetMark>(FindObjectsInactive.Include);
            string where = Label(screen, isMirrored, level);

            yield return StandClear(mark, where);
            follow.SnapToTarget();
            KoreanLayoutTests.ShowWidestGuideGoal(out _);
            Canvas.ForceUpdateCanvases();
            Rect open = WorldRectOf(camera, plateRect);
            Vector3 openFrom = camera.transform.position;
            var covered = new StringBuilder();
            int folds = 0;
            bool isBedCovered = false;
            foreach ((string name, Vector2Int stand, Vector2Int facing) in s_aims)
            {
                // 글을 보일 시간을 다시 채운다 (아침). 겨누는 것이 없으니 펴진다.
                yield return StandClear(mark, where + " " + name);
                ShowMorning();
                Assert.IsFalse(plate.IsFolded, where + " " + name + ": 전제: 겨누는 것이 없는 아침에 판이 펴져 있다");

                StandFacing(stand, facing);
                yield return null;
                yield return null;
                Assert.IsTrue(mark.IsVisible, where + " " + name + ": 전제: 꺾쇠가 떴다");
                follow.SnapToTarget();
                Vector3 moved = camera.transform.position - openFrom;
                var openNow = new Rect(open.x + moved.x, open.y + moved.y, open.width, open.height);
                bool isCovered = openNow.Overlaps(mark.Strokes);
                PassPlate(plate, PlateStep * 2f);
                Assert.AreEqual(
                    isCovered, plate.IsFolded,
                    where + " " + name + ": 펴진 판 " + Describe(openNow) + " 과 꺾쇠의 획 " + Describe(mark.Strokes) + " 이 "
                    + (isCovered ? "겹치는데 판이 펴져 있다" : "겹치지 않는데 판이 접혔다"));
                if (isCovered)
                {
                    folds++;
                    covered.Append(' ').Append(name);
                    isBedCovered |= name.StartsWith("bed", StringComparison.Ordinal);
                }
            }

            Debug.Log(LogPrefix + where + " open goal plate " + Describe(open) + " folds for " + folds + "/" + s_aims.Length + " aims:" + covered);
            Assert.IsFalse(isBedCovered, where + ": 펴진 판이 침대의 꺾쇠를 덮는다 (깨어난 자리에서 아침의 글이 접힌다)");
            if (screen.x != TabletWidth && level == BaseLevel)
            {
                if (isMirrored)
                {
                    Assert.AreEqual(0, folds, where + ": 왼손의 처음 집에서는 펴진 판이 어느 꺾쇠도 덮지 않는데 접혔다");
                }
                else
                {
                    Assert.Greater(folds, 0, where + ": 전제: 오른손의 처음 집에서는 판 밑의 시설이 있다");
                }
            }
        }

        [UnityTest]
        public IEnumerator GoalPlate_CoveringAnAim_OpensWhenPressed_AndDoesNotBlinkBetweenSteps()
        {
            // 오른손 16:9 의 처음 집: 책장은 펴진 판 밑이다.
            var screen = new Vector3Int(PhoneView.SmallWidth, PhoneView.SmallHeight, 0);
            yield return LoadFramedHome(screen, false, BaseLevel, true);
            CameraFollow follow = FindFollow();
            GuideSettings guide = PlayModeTestHelpers.FindLoadedAsset<GuideSettings>();
            GuideGoalPlate plate = UnityEngine.Object.FindAnyObjectByType<GuideGoalPlate>();
            var plateRect = (RectTransform)Hud().Find(GoalPlatePath);
            ActionTargetMark mark = UnityEngine.Object.FindAnyObjectByType<ActionTargetMark>(FindObjectsInactive.Include);
            yield return StandClear(mark, "가운데");
            follow.SnapToTarget();
            KoreanLayoutTests.ShowWidestGuideGoal(out float widest);
            string words = plate.Text;

            yield return Aim(s_belowBookshelf, mark, follow);
            PassPlate(plate, PlateStep + guide.GoalFoldSeconds);
            Assert.IsTrue(plate.IsFolded, "전제: 책장을 겨누면 그것을 덮는 판이 접힌다");
            Assert.AreNotEqual(words, plate.ShownText, "접힌 판에 글이 그대로다");

            // 겨누는 채로 오래 있어도 글을 보일 시간은 닳지 않는다. 그 채로 판을 누르면 글이 펴지고, 그 시간만큼 보인 뒤 다시 접힌다.
            PassPlate(plate, guide.RoomGoalSeconds * 2f);
            Assert.IsTrue(ExecuteEvents.ExecuteHierarchy(
                plateRect.Find(GoalTapName).gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler) != null, "판의 누르는 자리가 누름을 받지 않았다");
            Assert.IsTrue(mark.IsVisible, "전제: 누른 뒤에도 책장을 겨누고 있다");
            Assert.IsFalse(plate.IsFolded, "겨누는 중에 판을 눌렀는데 글이 펴지지 않았다");
            Assert.AreEqual(words, plate.ShownText);
            Assert.AreEqual(widest, plateRect.rect.width, PixelSlack, "눌러 편 판의 폭이 펴진 폭이 아니다");
            PassPlate(plate, guide.RoomGoalSeconds - 2f * PlateStep);
            Assert.IsFalse(plate.IsFolded, "눌러 편 글이 그 시간을 채우기 전에 접혔다");
            PassPlate(plate, 3f * PlateStep + guide.GoalFoldSeconds);
            Assert.IsTrue(plate.IsFolded, "눌러 편 글이 그 시간이 지났는데 접히지 않았다");

            // 물러서서 다시 채운다 (아침). 책장으로 돌아가 접힌 뒤: 한두 걸음 떨어졌다 돌아오는 사이에는 펴지지 않는다 (깜박이지 않는다).
            yield return StandClear(mark, "가운데");
            ShowMorning();
            Assert.IsFalse(plate.IsFolded, "전제: 아침에 펴진다");
            yield return Aim(s_belowBookshelf, mark, follow);
            PassPlate(plate, PlateStep + guide.GoalFoldSeconds);
            Assert.IsTrue(plate.IsFolded, "전제: 다시 접혔다");
            // 판은 제 Update 로도 시간을 센다 (서고 겨누는 네 프레임). 프레임의 길이를 정해 두고 그만큼을 뺀다.
            Time.captureDeltaTime = PlateFrame;
            float shortWhile = guide.GoalUnfoldSeconds - 10f * PlateFrame;
            Assert.Greater(shortWhile, guide.GoalUnfoldSeconds * 0.5f, "전제: 다시 펴기까지 기다리는 시간이 있다");
            for (int i = 0; i < 3; i++)
            {
                yield return StandClear(mark, "걸음 " + i);
                for (float passed = 0f; passed < shortWhile; passed += PlateFrame)
                {
                    plate.Advance(PlateFrame);
                    Assert.IsTrue(plate.IsFolded, "걸음 " + i + ": 꺾쇠가 잠깐 사라진 사이 (" + Format(passed) + " 초) 에 판이 펴졌다");
                }

                yield return Aim(s_belowBookshelf, mark, follow);
                plate.Advance(PlateFrame);
                Assert.IsTrue(plate.IsFolded, "걸음 " + i + ": 돌아와 겨눴는데 판이 펴져 있다");
            }

            // 접혀 있는 동안에는 글을 보일 시간이 닳지 않는다: 책장을 오래 겨누다 떠나도 남은 시간만큼 글이 보인다.
            PassPlate(plate, guide.RoomGoalSeconds * 2f);
            Assert.IsTrue(plate.IsFolded, "전제: 책장을 겨누는 동안 접혀 있다");

            // 화덕은 판 밖이다: 책장에서 화덕으로 가면 기다린 뒤에 펴지고, 남은 시간이 지나면 접힌다.
            yield return Aim(s_belowStove, mark, follow);
            PassPlate(plate, guide.GoalUnfoldSeconds + PlateFrame);
            Assert.IsFalse(plate.IsFolded, "판 밖의 화덕을 겨누는데 판이 접혀 있다");
            Assert.AreEqual(words, plate.ShownText);
            PassPlate(plate, guide.RoomGoalSeconds + guide.GoalFoldSeconds + PlateStep);
            Assert.IsTrue(plate.IsFolded, "글을 보일 시간이 다했는데 접히지 않았다");
            yield return StandClear(mark, "가운데");
            PassPlate(plate, guide.GoalUnfoldSeconds * 4f);
            Assert.IsTrue(plate.IsFolded, "시간이 다한 판이 물러서자 다시 펴졌다");
        }

        [UnityTest]
        public IEnumerator GoalPlate_WakingByTheBed_ShowsItsWordsForTheWholeTime(
            [ValueSource(nameof(Phones))] Vector3Int screen, [Values(false, true)] bool isMirrored, [Values(ActionKind.Sleep, ActionKind.Place)] ActionKind offered)
        {
            // 고양이는 늘 침대의 이웃 칸에서 깬다: 동작 버튼이 잠자기를 내고 침대에 꺾쇠가 뜬다. 그래도 아침의 글은 제 시간만큼 보인다.
            // 첫 아침 (2일째) 만 선물로 받은 깔개가 골라져 있어 앞 칸에 놓기가 뜬다.
            yield return LoadFramedHome(screen, isMirrored, BaseLevel, false);
            Time.captureDeltaTime = FrameSeconds;
            GuideSettings guide = PlayModeTestHelpers.FindLoadedAsset<GuideSettings>();
            GuideGoalPlate plate = UnityEngine.Object.FindAnyObjectByType<GuideGoalPlate>();
            ActionTargetMark mark = UnityEngine.Object.FindAnyObjectByType<ActionTargetMark>(FindObjectsInactive.Include);
            string where = Label(screen, isMirrored, BaseLevel);
            Services.Get<EventBus>().Publish(new GuideGoalChanged(GuideGoalKind.Harvest, string.Empty, 2, 4, ActionKind.Harvest, false));
            string words = plate.Text;
            PassPlate(plate, guide.RoomGoalSeconds + guide.GoalFoldSeconds + PlateStep);
            Assert.IsTrue(plate.IsFolded, where + ": 전제: 자기 전에 글을 보일 시간이 다해 접혀 있다");

            Cycle.SetTime(offered == ActionKind.Place ? FirstDay : GiftlessDay, MorningMinute);
            yield return Sleep();
            Assert.IsFalse(plate.IsFolded, where + ": 아침에 판이 접힌 채다");
            yield return WatchPlateStayOpen(plate, mark, guide, offered, words, where);
        }

        [UnityTest]
        public IEnumerator GoalPlate_ContinuingByTheBed_ShowsItsWordsForTheWholeTime(
            [ValueSource(nameof(Phones))] Vector3Int screen, [Values(false, true)] bool isMirrored)
        {
            // 이어하기의 첫 화면: 침대 곁 (깨어난 자리) 에서 불러온다. 안내가 켜진 저장이라 목표가 뜬다.
            yield return LoadFramedHome(screen, isMirrored, BaseLevel, true);
            Assert.IsTrue(World.PlaceAtWakeSpot(), "전제: 깨어나는 자리로 옮겼다");
            Vector2Int wake = PlayerCell;
            _view.End();
            _view = null;
            Time.timeScale = 1f;
            yield return LoadHome(
                false, wake, null, PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(BaseLevel), GuideSectionId, FirstDayGuideJson);
            Time.captureDeltaTime = FrameSeconds;
            yield return BeginView(screen, isMirrored);
            GuideSettings guide = PlayModeTestHelpers.FindLoadedAsset<GuideSettings>();
            GuideGoalPlate plate = UnityEngine.Object.FindAnyObjectByType<GuideGoalPlate>();
            ActionTargetMark mark = UnityEngine.Object.FindAnyObjectByType<ActionTargetMark>(FindObjectsInactive.Include);
            string where = Label(screen, isMirrored, BaseLevel);
            yield return PlayModeTestHelpers.WaitUntil(() => plate.IsVisible, where + ": 첫날의 목표가 뜸");
            Assert.IsFalse(plate.IsFolded, where + ": 이어하기의 첫 화면에서 판이 접힌 채다");
            yield return WatchPlateStayOpen(plate, mark, guide, ActionKind.Sleep, plate.Text, where);
        }

        [UnityTest]
        public IEnumerator GoalPlate_WithACompanionOrADishInHand_DoesNotFoldWhenTheCatStops()
        {
            // 함께 다니는 친구는 집에 따라와 고양이가 멈추면 곧 동작 버튼에 뜬다 (옅은 제안). 요리를 들면 먹기가 뜬다 (대상이 없다).
            // 어느 것도 판 밑의 것을 겨눈 것이 아니다: 설 때마다 접히지 않는다.
            var screen = new Vector3Int(PhoneView.SmallWidth, PhoneView.SmallHeight, 0);
            string pets = PlayModeTestHelpers.PetsJson(
                PlayModeTestHelpers.SparrowPetId, PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, FriendBond, FirstDay));
            string dish = PlayModeTestHelpers.InventoryJson(Inventory.NoSelection, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.FishSkewerItemId, 1));
            yield return LoadPets(
                false, PlayModeTestHelpers.HomeRegionId, _middle, SecondDay, dish, pets,
                PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(BaseLevel));
            Time.captureDeltaTime = FrameSeconds;
            yield return BeginView(screen, false);
            GuideSettings guide = PlayModeTestHelpers.FindLoadedAsset<GuideSettings>();
            GuideGoalPlate plate = UnityEngine.Object.FindAnyObjectByType<GuideGoalPlate>();
            ActionTargetMark mark = UnityEngine.Object.FindAnyObjectByType<ActionTargetMark>(FindObjectsInactive.Include);
            PetController petController = UnityEngine.Object.FindAnyObjectByType<PetController>();
            Assert.IsTrue(petController.IsFollowing, "전제: 친구가 따라다닌다");
            Services.Get<EventBus>().Publish(new GuideGoalChanged(GuideGoalKind.Harvest, string.Empty, 2, 4, ActionKind.Harvest, false));
            string words = plate.Text;

            StandFacing(_middle, Vector2Int.down);
            yield return WatchPlateStayOpen(plate, mark, guide, ActionKind.Pet, words, "곁의 친구");

            // 요리를 든다: 먹기가 뜨고 꺾쇠는 없다.
            ShowMorning();
            Assert.IsFalse(plate.IsFolded, "전제: 다시 채우면 펴진다");
            SelectItem(PlayModeTestHelpers.FishSkewerItemId);
            yield return PlayModeTestHelpers.WaitUntil(() => Player.Offer.Kind == ActionKind.Eat, "요리를 들어 먹기가 뜸");
            yield return null;
            Assert.IsFalse(mark.IsVisible, "전제: 먹기에는 꺾쇠가 없다");
            PassPlate(plate, guide.RoomGoalSeconds - PlateSlack);
            Assert.AreEqual(ActionKind.Eat, Player.Offer.Kind, "전제: 아직 요리를 들고 있다");
            Assert.IsFalse(plate.IsFolded, "요리를 들고 섰다고 판이 접혔다");
        }

        [UnityTest]
        public IEnumerator GoalPlate_FoldedOverAStation_StaysFoldedWhenItsWindowCloses()
        {
            // 책장 앞에서 도감을 열었다 닫는다. 창이 떠 있는 동안에는 꺾쇠가 없고, 닫는 프레임에 조작이 먼저 풀린다:
            // 그 사이에 판이 한 프레임 펴졌다 접히며 튀지 않는다. 창이 떠 있는 동안 수가 올라도 같다.
            var screen = new Vector3Int(PhoneView.SmallWidth, PhoneView.SmallHeight, 0);
            yield return LoadFramedHome(screen, false, BaseLevel, false);
            Time.captureDeltaTime = FrameSeconds;
            EventBus bus = Services.Get<EventBus>();
            GuideSettings guide = PlayModeTestHelpers.FindLoadedAsset<GuideSettings>();
            GuideGoalPlate plate = UnityEngine.Object.FindAnyObjectByType<GuideGoalPlate>();
            var plateRect = (RectTransform)Hud().Find(GoalPlatePath);
            ActionTargetMark mark = UnityEngine.Object.FindAnyObjectByType<ActionTargetMark>(FindObjectsInactive.Include);
            bus.Publish(new GuideGoalChanged(GuideGoalKind.Harvest, string.Empty, 2, 4, ActionKind.Harvest, false, 4, 5));
            float openWidth = plateRect.rect.width;
            StandFacing(s_belowBookshelf, Vector2Int.up);
            yield return PlayModeTestHelpers.WaitUntil(() => plate.IsFolded, "책장을 겨눠 그것을 덮는 판이 접힘");
            yield return WaitSeconds(guide.GoalFoldSeconds * 2f);
            Assert.IsTrue(mark.IsVisible, "전제: 책장에 꺾쇠가 떠 있다");
            float foldedWidth = plateRect.rect.width;
            Assert.Less(foldedWidth, openWidth * FoldedShare, "전제: 접힌 판이 좁다");

            yield return OpenAlmanac();
            yield return null;
            Assert.IsFalse(mark.IsVisible, "전제: 창이 떠 있는 동안에는 꺾쇠가 없다");
            bus.Publish(new GuideGoalChanged(GuideGoalKind.Harvest, string.Empty, 3, 4, ActionKind.Harvest, false, 4, 5));
            Assert.IsTrue(plate.IsFolded, "창이 떠 있는 동안 수가 오르자 접힌 판이 펴졌다");
            PlayModeTestHelpers.Click(AlmanacWindow, CloseButtonName);
            int seen = 0;
            for (int frame = 0; frame < CloseWatchFrames; frame++)
            {
                Assert.IsTrue(plate.IsFolded, "창을 닫은 뒤 " + frame + " 번째 프레임에 판이 펴졌다 (꺾쇠 " + (mark.IsVisible ? "있음" : "없음") + ")");
                Assert.LessOrEqual(plateRect.rect.width, foldedWidth + FoldedWidthSlack, "창을 닫은 뒤 " + frame + " 번째 프레임에 판의 폭이 튀었다");
                seen += mark.IsVisible ? 1 : 0;
                yield return null;
            }

            Assert.IsFalse(AlmanacWindow.IsOpen, "전제: 창이 닫혔다");
            Assert.Greater(seen, 0, "전제: 창을 닫자 책장의 꺾쇠가 돌아왔다");
            Assert.AreEqual("3/4", plate.ShownText, "접힌 판의 수가 오르지 않았다");

            // 글을 보일 시간은 남아 있었다: 물러서면 다시 펴진다 (시간이 다해 접혀 있던 것이 아니다).
            StandFacing(_middle, Vector2Int.down);
            yield return PlayModeTestHelpers.WaitUntil(() => !plate.IsFolded, "책장에서 물러서 판이 다시 펴짐");
        }

        [UnityTest]
        public IEnumerator HomeGoalPlateAndPin_EveryFrame_AllocateNothing()
        {
            // 실내의 판: 펴진 채 (꺾쇠가 떠 있어 덮는지 잰다), 접히기 시작하는 프레임, 접히는 중, 접힌 뒤, 다시 펴기를 기다리는 동안. 실내의 핀: 문을 가리키는 동안.
            var screen = new Vector3Int(PhoneView.WideWidth, PhoneView.WideHeight, 1);
            yield return LoadFramedHome(screen, false, BaseLevel, true);
            CameraFollow follow = FindFollow();
            GuideSettings guide = PlayModeTestHelpers.FindLoadedAsset<GuideSettings>();
            GuideGoalPlate plate = UnityEngine.Object.FindAnyObjectByType<GuideGoalPlate>();
            GuidePointer pointer = UnityEngine.Object.FindAnyObjectByType<GuidePointer>();
            ActionTargetMark mark = UnityEngine.Object.FindAnyObjectByType<ActionTargetMark>(FindObjectsInactive.Include);
            yield return StandClear(mark, "가운데");
            follow.SnapToTarget();
            KoreanLayoutTests.ShowWidestGuideGoal(out _);
            Region home = World.CurrentRegion;
            RegionPortal door = home.GetComponentInChildren<RegionPortal>(true);
            Rect mat = home.CellArea(home.WorldToCell(door.transform.position));
            Services.Get<EventBus>().Publish(new GuidePointerChanged(true, mat.center, mat.yMax, true, false, 0));
            for (int i = 0; i < PinTicks; i++)
            {
                pointer.Advance(PinStep);
            }

            Assert.IsTrue(pointer.IsShown, "전제: 문을 가리키는 핀이 보인다");
            Action pinLateUpdate = PrivateAction(pointer, "LateUpdate");
            pinLateUpdate();
            Assert.That(() => pinLateUpdate(), Is.Not.AllocatingGCMemory(), "실내의 핀의 LateUpdate");
            Assert.That(() => pointer.Advance(PlateFrame), Is.Not.AllocatingGCMemory(), "실내의 핀이 흐르는 프레임");

            // 꺾쇠는 시험이 알린다 (진짜 꺾쇠는 방의 가운데라 없다): 판의 제 Update 가 먼저 접지 않게, 알린 그 자리에서 잰다.
            EventBus bus = Services.Get<EventBus>();
            Camera camera = follow.GetComponent<Camera>();
            Rect open = WorldRectOf(camera, (RectTransform)Hud().Find(GoalPlatePath));
            Rect floor = home.CellArea(_middle);
            bus.Publish(new ActionMarkChanged(true, floor));
            plate.Advance(PlateFrame);
            Assert.IsFalse(plate.IsFolded, "전제: 판 밖의 것을 겨누면 펴진 채다");
            Assert.That(() => plate.Advance(PlateFrame), Is.Not.AllocatingGCMemory(), "펴진 판 (꺾쇠를 덮는지 잰다)");

            // 한 번 접었다 펴 둔다 (글자 칸을 처음 켜고 끌 때의 등록은 한 번뿐이다).
            bus.Publish(new ActionMarkChanged(true, open));
            PassPlate(plate, guide.GoalFoldSeconds + PlateStep);
            Assert.IsTrue(plate.IsFolded, "전제: 판 밑의 것을 겨눠 접혔다");
            bus.Publish(new ActionMarkChanged(true, floor));
            PassPlate(plate, guide.GoalUnfoldSeconds + PlateStep);
            Assert.IsFalse(plate.IsFolded, "전제: 다시 펴졌다");

            bus.Publish(new ActionMarkChanged(true, open));
            Assert.IsFalse(plate.IsFolded, "전제: 아직 접히기 전이다");
            Assert.That(() => plate.Advance(PlateFrame), Is.Not.AllocatingGCMemory(), "판이 접히기 시작하는 프레임");
            Assert.IsTrue(plate.IsFolded, "전제: 판 밑의 것을 겨눠 접히기 시작했다");
            Assert.That(() => plate.Advance(PlateFrame), Is.Not.AllocatingGCMemory(), "판이 접히는 중");
            PassPlate(plate, guide.GoalFoldSeconds + PlateStep);
            Assert.That(() => plate.Advance(PlateFrame), Is.Not.AllocatingGCMemory(), "접힌 판");

            bus.Publish(new ActionMarkChanged(false, default));
            Assert.That(() => plate.Advance(PlateFrame), Is.Not.AllocatingGCMemory(), "접힌 판이 다시 펴기를 기다리는 프레임");
            Assert.IsTrue(plate.IsFolded, "전제: 아직 기다리는 중이다");
            Action plateUpdate = PrivateAction(plate, "Update");
            plateUpdate();
            Assert.That(() => plateUpdate(), Is.Not.AllocatingGCMemory(), "판의 Update");
        }

        [UnityTest]
        public IEnumerator LargeHome_OnPhones_WalkingOutTheDoor_LowersTheCameraLittle(
            [ValueSource(nameof(Phones))] Vector3Int screen, [Values(false, true)] bool isMirrored)
        {
            // 왼손의 넓힌 집에서는 문의 열이 조작 뭉치 (지도 버튼) 의 곁이다. 뭉치를 사각형 하나로 재던 때에는 동작 버튼의 높이만큼 내렸다.
            yield return LoadFramedHome(screen, isMirrored, ExpandedLevel, true);
            CameraFollow follow = FindFollow();
            string where = Label(screen, isMirrored, ExpandedLevel);
            StandAt(_middle);
            follow.SnapToTarget();
            Vector3 rest = follow.transform.position;
            RegionPortal door = World.CurrentRegion.GetComponentInChildren<RegionPortal>(true);
            Vector3 doorAt = door.transform.position;

            float inside = LoweredAt(follow, rest, World.CurrentRegion.CellToWorld(_entry));
            float atDoor = LoweredAt(follow, rest, doorAt);

            // 전의 규칙 (뭉치 전체가 사각형 하나) 으로 같은 자리를 잰다.
            Services.Get<EventBus>().Publish(new HudCornerChanged(WholeCluster(), Reporter().ReportedSafeArea));
            float insideBefore = LoweredAt(follow, rest, World.CurrentRegion.CellToWorld(_entry));
            float atDoorBefore = LoweredAt(follow, rest, doorAt);
            PhoneView.ReportHudCorner();
            Debug.Log(LogPrefix + where + " door column lowers by " + Format(inside) + " (whole cluster " + Format(insideBefore) + "), on the door cell "
                + Format(atDoor) + " (whole cluster " + Format(atDoorBefore) + ")");
            Assert.LessOrEqual(inside, DoorColumnLimit, where + ": 문 안의 칸에서 카메라가 한도보다 내려간다");
            Assert.LessOrEqual(inside, insideBefore + Exact, where + ": 문 안의 칸에서 전보다 더 내려간다");
            Assert.LessOrEqual(atDoor, atDoorBefore + Exact, where + ": 문 칸에서 전보다 더 내려간다");
            if (isMirrored)
            {
                Assert.Less(inside, insideBefore - LoweredAtLeast, where + ": 왼손의 문의 열이 전보다 덜 내려가지 않는다 (버튼마다 재지 않는다)");
            }
            else
            {
                Assert.LessOrEqual(inside, Exact, where + ": 오른손에서는 문의 열이 뭉치에서 멀다");
            }
        }

        [UnityTest]
        public IEnumerator WideRoom_ClusterMoved_SnapsOnlyTheAxisTheFrameHolds()
        {
            // 4:3 의 넓힌 집: 방이 화면보다 넓어 가로로는 고양이를 따라가고 (틀이 잡지 않는다) 세로만 틀이 잡는다.
            var screen = new Vector3Int(TabletWidth, TabletHeight, 0);
            yield return LoadFramedHome(screen, true, ExpandedLevel, true);
            CameraFollow follow = FindFollow();
            HudMirror mirror = Hud().GetComponent<HudMirror>();
            StandAt(_middle);
            follow.SnapToTarget();
            Vector3 before = follow.transform.position;

            // 고양이가 동쪽 아래 구석으로 옮겨 갔고 카메라는 아직 따라가지 않았다 (한 프레임도 지나지 않았다). 이때 뭉치가 그 구석으로 온다 (오른손으로 바꿨다).
            Vector3 corner = World.CurrentRegion.CellToWorld(_largeEastCorner);
            Player.transform.position = new Vector3(corner.x, corner.y, Player.transform.position.z);
            Assert.LessOrEqual(Vector2.Distance(follow.transform.position, before), Exact, "전제: 고양이를 옮겨도 카메라는 아직 그 자리다");
            mirror.SetMirrored(false);
            Canvas.ForceUpdateCanvases();
            PhoneView.ReportHudCorner();
            Vector3 after = follow.transform.position;
            follow.SnapToTarget();
            Vector3 settled = follow.transform.position;
            Debug.Log(LogPrefix + "cluster moved in the wide room: before " + Format(before.x) + ", " + Format(before.y) + " at once " + Format(after.x) + ", " + Format(after.y)
                + " settled " + Format(settled.x) + ", " + Format(settled.y));
            Assert.Greater(Mathf.Abs(settled.x - before.x), MovedAtLeast, "전제: 가로로 갈 자리가 달라졌다");
            Assert.Greater(before.y - settled.y, LoweredAtLeast, "전제: 구석 규칙이 세로로 내린다");
            Assert.AreEqual(before.x, after.x, Exact, "틀이 잡지 않는 가로를 뭉치가 바뀐 순간에 바로 맞췄다 (화면이 가로로 튄다)");
            Assert.AreEqual(settled.y, after.y, Exact, "틀이 잡는 세로를 그 자리에서 맞추지 않았다 (방이 미끄러진다)");
        }

        [UnityTest]
        public IEnumerator Outdoors_ButtonByButton_NeverLowersMoreThanTheWholeCluster_AndTheCatStaysOffTheButtons(
            [ValueSource(nameof(Screens))] Vector3Int screen, [Values(false, true)] bool isMirrored)
        {
            // 바깥 지역: 뭉치를 버튼마다 재면 (M10g 고침) 사각형 하나로 재던 때보다 덜 내려갈 뿐 더 내려가는 칸은 없고, 어느 칸에 서도 고양이의 몸이 버튼의 그림에 가리지 않는다.
            yield return LoadGameFrozen();
            yield return BeginView(screen, isMirrored);
            CameraFollow follow = FindFollow();
            EventBus bus = Services.Get<EventBus>();
            WorldDefinition world = PlayModeTestHelpers.FindLoadedAsset<WorldDefinition>();
            string where = Label(screen, isMirrored, BaseLevel);
            RectTransform[] pictures = ClusterPictures();
            Rect whole = WholeCluster();
            Rect safeArea = Reporter().ReportedSafeArea;
            var summary = new StringBuilder();
            for (int r = 0; r < world.RegionCount; r++)
            {
                RegionDefinition definition = world.GetRegion(r);
                if (definition.IsIndoor)
                {
                    continue;
                }

                SpawnPoint[] spawns = definition.Prefab.GetComponentsInChildren<SpawnPoint>(true);
                Assert.Greater(spawns.Length, 0, definition.Id + " 에 스폰이 없다");
                Assert.IsTrue(World.WarpTo(definition.Id, spawns[0].Id), definition.Id + " 로 옮기지 못했다");
                yield return null;
                Region region = World.CurrentRegion;
                WalkGrid grid = region.WalkGrid;
                int cells = 0;
                int changed = 0;
                float most = 0f;
                for (int i = 0; i < grid.CellCount; i++)
                {
                    Vector2Int cell = grid.FromIndex(i);
                    if (!grid.IsWalkable(cell) || region.TryGetPortalAt(cell, out _))
                    {
                        continue;
                    }

                    StandAt(cell);
                    bus.Publish(new HudCornerChanged(whole, safeArea));
                    follow.SnapToTarget();
                    Vector3 before = follow.transform.position;
                    PhoneView.ReportHudCorner();
                    follow.SnapToTarget();
                    Vector3 now = follow.transform.position;
                    cells++;
                    Assert.AreEqual(before.x, now.x, Exact, where + " " + definition.Id + cell + ": 버튼마다 재자 카메라가 가로로 달라졌다");
                    Assert.GreaterOrEqual(now.y, before.y - Exact, where + " " + definition.Id + cell + ": 버튼마다 재자 전보다 더 내려갔다");
                    if (now.y - before.y > LoweredAtLeast)
                    {
                        changed++;
                        most = Mathf.Max(most, now.y - before.y);
                    }

                    Rect cat = CatPixels();
                    for (int p = 0; p < pictures.Length; p++)
                    {
                        Rect button = _view.RectOf(pictures[p]);
                        Assert.IsFalse(cat.Overlaps(button), where + " " + definition.Id + cell + ": 고양이의 몸 " + cat + " 이 " + pictures[p].name + " " + button + " 에 가린다");
                    }
                }

                Assert.Greater(cells, 0, definition.Id + ": 본 칸이 없다");
                summary.Append(' ').Append(definition.Id).Append(' ').Append(changed).Append('/').Append(cells).Append(" up to ").Append(Format(most));
            }

            Debug.Log(LogPrefix + where + " outdoors, cells where the camera lowers less than with the whole cluster:" + summary);
        }

        // 겨누는 것이 없는 방의 가운데에 선다 (꺾쇠가 사라진 것이 판에 닿도록 두 프레임을 넘긴다).
        private IEnumerator StandClear(ActionTargetMark mark, string where)
        {
            StandFacing(_middle, Vector2Int.down);
            yield return null;
            yield return null;
            Assert.IsFalse(mark.IsVisible, where + ": 전제: 방의 가운데에서는 겨누는 것이 없다");
        }

        // 그 칸에서 북쪽의 시설을 겨눈다 (꺾쇠가 뜬 것이 판에 닿도록 두 프레임을 넘기고, [정지] 의 카메라를 맞춘다).
        private IEnumerator Aim(Vector2Int stand, ActionTargetMark mark, CameraFollow follow)
        {
            StandFacing(stand, Vector2Int.up);
            yield return null;
            yield return null;
            Assert.IsTrue(mark.IsVisible, "전제: " + stand + " 에서 시설을 겨눴다");
            follow.SnapToTarget();
        }

        // 아침이 왔다고 알린다 (정산이 닫혔다): 실내의 판이 글을 보일 시간을 다시 채운다.
        private static void ShowMorning()
        {
            Services.Get<EventBus>().Publish(new DayShown(DayShownKind.Slept, SecondDay, MorningMinute));
        }

        private static void PassPlate(GuideGoalPlate plate, float seconds)
        {
            for (float passed = 0f; passed < seconds; passed += PlateStep)
            {
                plate.Advance(Mathf.Min(PlateStep, seconds - passed));
            }
        }

        private static IEnumerator WaitSeconds(float seconds)
        {
            for (float passed = 0f; passed < seconds; passed += Time.unscaledDeltaTime)
            {
                yield return null;
            }
        }

        // 프레임을 흘리며 본다: 동작 버튼이 offered 를 내고 꺾쇠가 뜬 채로도, 판은 글을 보일 시간 (앞뒤 여유를 뺀) 내내 펴져 있고 그 뒤에 접힌다.
        // 시험이 세는 시간은 판이 세는 것과 같은 셈이다 (긴 프레임은 자른다).
        private IEnumerator WatchPlateStayOpen(
            GuideGoalPlate plate, ActionTargetMark mark, GuideSettings guide, ActionKind offered, string words, string where)
        {
            float shown = 0f;
            int aimedFrames = 0;
            int frames = 0;
            while (shown < guide.RoomGoalSeconds - PlateSlack)
            {
                Assert.IsFalse(
                    plate.IsFolded,
                    where + ": 글이 " + Format(shown) + " 초 보이고 접혔다 (제안 " + Player.Offer.Kind + ", 꺾쇠 " + (mark.IsVisible ? "있음" : "없음") + ")");
                Assert.AreEqual(words, plate.ShownText, where + ": 판에 글이 보이지 않는다");
                aimedFrames += Player.Offer.Kind == offered && mark.IsVisible ? 1 : 0;
                frames++;
                yield return null;
                shown += Mathf.Min(Time.unscaledDeltaTime, guide.LongFrameSeconds);
            }

            Debug.Log(LogPrefix + where + " plate stayed open for " + Format(shown) + " s over " + frames + " frames, " + aimedFrames + " of them with " + offered + " offered and marked");
            Assert.Greater(aimedFrames, frames / 2, where + ": 전제: 그동안 대부분 " + offered + " 이 제안되고 꺾쇠가 떠 있었다");
            yield return WaitSeconds(PlateSlack * 2f + guide.GoalFoldSeconds);
            Assert.IsTrue(plate.IsFolded, where + ": 글을 보일 시간이 지났는데 접히지 않았다");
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

        // 칸의 가운데에 섰을 때 구석 규칙이 내리는 가장 큰 양 (실측을 0.01 로 올림). 조작 뭉치를 버튼마다 잰 값이다 (M10g 고침).
        // 뭉치를 사각형 하나로 재던 설계 §4.4 의 값은 4:3 0.73, 16:9 의 넓힌 집 0.97, 19.5:9 의 넓힌 집 1.56 이었다.
        private static float LowerLimit(Vector3Int screen, int level)
        {
            if (screen.x == TabletWidth)
            {
                return level == ExpandedLevel ? 0.60f : 0.41f;
            }

            Assert.AreEqual(ExpandedLevel, level, "폰의 처음 집에서는 구석 규칙이 일하지 않는다");
            return screen.x == PhoneView.SmallWidth ? 0.82f : 1.15f;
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

        // 고양이를 그 자리에 세웠을 때 카메라가 틀의 자리 (rest) 에서 내려간 양 (칸).
        private float LoweredAt(CameraFollow follow, Vector3 rest, Vector3 world)
        {
            Player.transform.position = new Vector3(world.x, world.y, Player.transform.position.z);
            follow.SnapToTarget();
            return rest.y - follow.transform.position.y;
        }

        // 전의 규칙이 재던 것 (뷰포트 비율): 동작 버튼의 누르는 영역, 든 것 칸과 손잡이, 지도를 감싼 사각형 하나.
        private Rect WholeCluster()
        {
            Transform hud = Hud();
            Canvas.ForceUpdateCanvases();
            Rect action = _view.RectOf((RectTransform)hud.Find(ActionButtonName));
            Rect held = _view.RectOf((RectTransform)HotbarToggle());
            Rect map = _view.RectOf((RectTransform)hud.Find(MapButtonName));
            return Rect.MinMaxRect(
                Mathf.Min(action.xMin, held.xMin, map.xMin) / _view.Width,
                Mathf.Min(action.yMin, held.yMin, map.yMin) / _view.Height,
                Mathf.Max(action.xMax, held.xMax, map.xMax) / _view.Width,
                Mathf.Max(action.yMax, held.yMax, map.yMax) / _view.Height);
        }

        // 고양이의 몸이 이 화면에서 덮는 자리 (픽셀). 가리킴이 고양이를 피할 때 쓰는 크기와 같다 (발에서 좌우 0.32, 위로 0.76 칸).
        private Rect CatPixels()
        {
            Vector3 feet = Player.transform.position;
            Vector2 low = _view.ScreenPointOf(feet + new Vector3(-CatHalfWidth, 0f, 0f));
            Vector2 high = _view.ScreenPointOf(feet + new Vector3(CatHalfWidth, CatHeight, 0f));
            return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
        }

        // 핀이 이 화면에서 덮는 자리 (픽셀): 둥근 쪽에 뾰족한 끝까지 더한 것. angle 은 끝이 향하는 각도다.
        private Rect PinPixels(GuidePointer pointer, out float angle)
        {
            Transform hud = Hud();
            Transform disc = hud.Find(PinDiscPath);
            Assert.IsNotNull(disc, "핀의 원판이 없다");
            Canvas.ForceUpdateCanvases();
            Rect round = _view.RectOf((RectTransform)disc);
            angle = disc.Find(PinTailName).localEulerAngles.z;
            FieldInfo reachField = typeof(GuidePointer).GetField("_reach", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(reachField, "GuidePointer._reach 가 없다");
            float reach = (float)reachField.GetValue(pointer) * _view.Height / ((RectTransform)hud).rect.height;
            Vector2 tip = round.center + new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * reach;
            return Rect.MinMaxRect(Mathf.Min(round.xMin, tip.x), Mathf.Min(round.yMin, tip.y), Mathf.Max(round.xMax, tip.x), Mathf.Max(round.yMax, tip.y));
        }

        private static void AssertInside(Rect inner, Rect outer, string what)
        {
            Assert.IsTrue(
                inner.xMin >= outer.xMin - PixelSlack && inner.xMax <= outer.xMax + PixelSlack && inner.yMin >= outer.yMin - PixelSlack && inner.yMax <= outer.yMax + PixelSlack,
                what + " " + inner + " 이 " + outer + " 밖이다");
        }

        // UI 의 사각형이 이 화면에서 덮는 월드 사각형.
        private Rect WorldRectOf(Camera camera, RectTransform rect)
        {
            return WorldRectOfPixels(camera, _view.RectOf(rect));
        }

        // 화면의 픽셀 사각형이 덮는 월드 사각형.
        private Rect WorldRectOfPixels(Camera camera, Rect pixels)
        {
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
