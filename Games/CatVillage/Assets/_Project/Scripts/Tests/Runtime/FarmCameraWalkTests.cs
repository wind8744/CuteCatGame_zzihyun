using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 농장의 큰길을 걷는 동안의 카메라 (M11 R1). 초점이 끝 단계의 밭 전체(가로 10 칸)가 된 뒤 (S8) 큰길에서 카메라가 걸음의 다섯 배로 휙 돌고
    /// 고양이가 화면 끝에 붙었다. 좌우를 따로 붙들고 천천히 놓게 고친 것을 두 화면비(16:9, 19.5:9)에서 지킨다:
    /// 카메라가 고양이의 걸음보다 크게 앞서지 않는가, 고양이가 화면의 좌우 끝에서 떨어져 있는가, 표지판 아래에서는 여전히 끝 단계의 밭 전체가 보이는가.
    /// 산 순간 카메라가 움직이지 않는 것은 FarmExpansionBuyTests 가 본다. 모든 파일은 이 테스트의 임시 폴더에만 쓴다.
    /// </summary>
    public sealed class FarmCameraWalkTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const int NothingHarvested = 0;

        // 큰길 (y 8) 을 따라 재는 구간 (칸의 가운데). 양 끝의 세 칸 남짓은 지역의 끝이라 카메라가 더 못 가서 고양이가 끝으로 간다 (치우침과 무관하다).
        private const float RoadY = 8.5f;
        private const float RoadWestX = 3.5f;
        private const float RoadEastX = 26.5f;

        // 표지판 아래 (15, 8) 에서 연못 아래를 지나 집 쪽으로 내려가는 대각선의 끝.
        private const float DiagonalEndX = 22.5f;
        private const float DiagonalEndY = 4.5f;

        // 고양이를 이만큼씩(칸) 옮기며 카메라가 가려는 자리를 잰다.
        private const float StepCells = 0.05f;

        // 카메라가 가려는 자리가 고양이의 한 걸음에 움직이는 몫의 상한 (배). S8 은 큰길에서 5 배를 넘었고, 19.5:9 에서는 조작 뭉치의 변을 넘을 때 한꺼번에 튀었다.
        // 고친 뒤의 실측은 1.79–1.96 배다.
        private const float MaxCameraStepRatio = 2.3f;

        // 고양이가 화면의 좌우 끝에서 떨어져 있어야 하는 몫 (화면 너비에 대한 비율). GameSettings 의 CameraSideKeep (0.2) 에서 반올림의 여유를 뺐다.
        private const float MinSideRatio = 0.195f;

        // 실제로 걸을 때 (보간이 낀다) 의 상한: 카메라의 속도는 걸음의 이 배까지, 고양이는 좌우 끝에서 이 몫 이상.
        private const float MaxCameraSpeedRatio = 2.3f;
        private const float MinWalkingSideRatio = 0.13f;
        private const float FrameSeconds = 1f / 60f;
        private const int WalkFrames = 150;
        private const float MinWalkedCells = 6f;

        // 끝 단계의 밭 (x 5–14, y 9–12) 의 좌우 끝 (월드).
        private const float FieldLeft = 5f;
        private const float FieldRight = 15f;
        private const float FieldMiddleY = 11f;
        private const float ViewportTolerance = 0.002f;

        private readonly Vector2Int _belowFarmSign = new Vector2Int(15, 8);
        private PhoneView _view;

        [TearDown]
        public void TearDownView()
        {
            Time.captureDeltaTime = 0f;
            if (_view != null)
            {
                _view.End();
                _view = null;
            }
        }

        [UnityTest]
        public IEnumerator Road_WalkedEndToEnd_CameraNeverWhipsAndTheCatKeepsOffTheSides([Values(false, true)] bool isWide)
        {
            yield return LoadOnRoad(isWide, true);
            CameraFollow follow = FindFollow();
            Camera camera = follow.GetComponent<Camera>();

            float largest = 0f;
            float nearest = 1f;
            var from = new Vector3(RoadWestX, RoadY, 0f);
            var to = new Vector3(RoadEastX, RoadY, 0f);
            Measure(follow, camera, from, to, ref largest, ref nearest);
            Debug.Log(
                "[FarmCameraWalk] road " + (isWide ? "19.5:9" : "16:9") + " step ratio "
                + largest.ToString("F2", CultureInfo.InvariantCulture) + " side "
                + nearest.ToString("F3", CultureInfo.InvariantCulture));
            Assert.LessOrEqual(largest, MaxCameraStepRatio, "큰길에서 카메라가 걸음보다 크게 앞선다 (휙 돈다)");
            Assert.GreaterOrEqual(nearest, MinSideRatio, "큰길에서 고양이가 화면의 좌우 끝에 붙는다");
        }

        [UnityTest]
        public IEnumerator Diagonal_FromTheSignTowardHome_CameraNeverWhips([Values(false, true)] bool isWide)
        {
            // 좌우와 위아래의 놓기가 함께 걸리는 길. 둘의 세기를 곱하므로 어느 쪽도 몰아서 풀리지 않는다.
            yield return LoadOnRoad(isWide, true);
            CameraFollow follow = FindFollow();
            Camera camera = follow.GetComponent<Camera>();

            float largest = 0f;
            float nearest = 1f;
            Vector3 from = World.CurrentRegion.CellToWorld(_belowFarmSign);
            var to = new Vector3(DiagonalEndX, DiagonalEndY, 0f);
            Measure(follow, camera, from, to, ref largest, ref nearest);
            Debug.Log(
                "[FarmCameraWalk] diagonal " + (isWide ? "19.5:9" : "16:9") + " step ratio "
                + largest.ToString("F2", CultureInfo.InvariantCulture) + " side "
                + nearest.ToString("F3", CultureInfo.InvariantCulture));
            Assert.LessOrEqual(largest, MaxCameraStepRatio, "대각선에서 카메라가 걸음보다 크게 앞선다");
            Assert.GreaterOrEqual(nearest, MinSideRatio, "대각선에서 고양이가 화면의 좌우 끝에 붙는다");
        }

        [UnityTest]
        public IEnumerator BelowTheSign_EitherPhone_ShowsTheWholeFinalField([Values(false, true)] bool isWide)
        {
            // (b) 결정 (S8): 표지판 곁에서는 사기 전부터 끝 단계의 밭 전체가 보인다. 좌우를 느슨하게 붙든 뒤에도 그대로다.
            yield return LoadOnRoad(isWide, true);
            CameraFollow follow = FindFollow();
            Camera camera = follow.GetComponent<Camera>();
            follow.SnapToTarget();

            float left = camera.WorldToViewportPoint(new Vector3(FieldLeft, FieldMiddleY, 0f)).x;
            float right = camera.WorldToViewportPoint(new Vector3(FieldRight, FieldMiddleY, 0f)).x;
            Assert.GreaterOrEqual(left, -ViewportTolerance, "밭의 왼쪽 끝이 화면 밖이다");
            Assert.LessOrEqual(right, 1f + ViewportTolerance, "밭의 오른쪽 끝이 화면 밖이다");
            float cat = camera.WorldToViewportPoint(Player.transform.position).x;
            Assert.GreaterOrEqual(Mathf.Min(cat, 1f - cat), MinSideRatio, "표지판 아래에서 고양이가 화면 끝에 붙는다");
        }

        [UnityTest]
        public IEnumerator Road_ActuallyWalkedEastFromTheSign_CameraKeepsPaceWithTheCat([Values(false, true)] bool isWide)
        {
            // 시계가 도는 채로 스틱을 밀어 걷는다. 카메라의 보간(SmoothDamp)까지 낀 속도를 잰다. S8 은 여기서 걸음의 4.9 배였다.
            yield return LoadOnRoad(isWide, false);
            CameraFollow follow = FindFollow();
            Camera camera = follow.GetComponent<Camera>();
            Time.captureDeltaTime = FrameSeconds;
            yield return null;

            Vector3 start = Player.transform.position;
            Vector3 catBefore = start;
            Vector3 cameraBefore = follow.transform.position;
            float fastestCat = 0f;
            float fastestCamera = 0f;
            float nearest = 1f;
            HoldStick(Vector2.right);
            for (int i = 0; i < WalkFrames; i++)
            {
                yield return null;
                Vector3 catNow = Player.transform.position;
                Vector3 cameraNow = follow.transform.position;
                fastestCat = Mathf.Max(fastestCat, Vector2.Distance(catNow, catBefore));
                fastestCamera = Mathf.Max(fastestCamera, Vector2.Distance(cameraNow, cameraBefore));
                catBefore = catNow;
                cameraBefore = cameraNow;
                float side = camera.WorldToViewportPoint(catNow).x;
                nearest = Mathf.Min(nearest, Mathf.Min(side, 1f - side));
            }

            ReleaseStick();
            Debug.Log(
                "[FarmCameraWalk] walked " + (isWide ? "19.5:9" : "16:9") + " speed ratio "
                + (fastestCamera / fastestCat).ToString("F2", CultureInfo.InvariantCulture) + " side "
                + nearest.ToString("F3", CultureInfo.InvariantCulture));
            Assert.Greater(Player.transform.position.x - start.x, MinWalkedCells, "전제: 큰길을 동쪽으로 걸었다");
            Assert.LessOrEqual(fastestCamera, fastestCat * MaxCameraSpeedRatio, "걷는 동안 카메라가 휙 돈다");
            Assert.GreaterOrEqual(nearest, MinWalkingSideRatio, "걷는 동안 고양이가 화면의 좌우 끝에 붙는다");
        }

        // from 에서 to 까지 고양이를 조금씩 옮기며, 카메라가 가려는 자리(보간 없이)가 한 걸음에 움직인 몫의 가장 큰 값과 고양이가 좌우 끝에서 가장 가까웠던 몫을 잰다.
        private void Measure(CameraFollow follow, Camera camera, Vector3 from, Vector3 to, ref float largest, ref float nearest)
        {
            int steps = Mathf.RoundToInt(Vector2.Distance(from, to) / StepCells);
            float step = Vector2.Distance(from, to) / steps;
            Player.transform.position = from;
            follow.SnapToTarget();
            Vector3 previous = follow.transform.position;
            for (int i = 1; i <= steps; i++)
            {
                Player.transform.position = Vector3.Lerp(from, to, (float)i / steps);
                follow.SnapToTarget();
                Vector3 now = follow.transform.position;
                largest = Mathf.Max(largest, Vector2.Distance(now, previous) / step);
                previous = now;
                float side = camera.WorldToViewportPoint(Player.transform.position).x;
                nearest = Mathf.Min(nearest, Mathf.Min(side, 1f - side));
            }
        }

        private static CameraFollow FindFollow()
        {
            CameraFollow follow = Object.FindAnyObjectByType<CameraFollow>();
            Assert.IsNotNull(follow, "카메라 따라가기가 없다");
            return follow;
        }

        // 넓히지 않은 밭에서 표지판 아래에 켜고 폰 화면으로 바꾼다 (16:9 나 19.5:9).
        private IEnumerator LoadOnRoad(bool isWide, bool isFrozen)
        {
            yield return LoadGameWithFarm(
                isFrozen, FarmRegionId, _belowFarmSign, PlayModeTestHelpers.FarmJson(NothingHarvested), null);
            _view = isWide
                ? PhoneView.Begin(PhoneView.WideWidth, PhoneView.WideHeight)
                : PhoneView.Begin(PhoneView.SmallWidth, PhoneView.SmallHeight);
            yield return _view.Settle(false);
        }
    }
}
