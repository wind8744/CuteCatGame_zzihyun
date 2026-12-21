using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.Cats;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 목장 동물과 애완동물의 움직임과 반응 (M11c S21): 여럿이 다른 박자로 숨 쉬고, 돌봄과 먹이에 기뻐하고, 따라올 때 걷고, 동작 버튼의 대상이 되면 고양이를 보며 고개를 들고,
    /// 먹이를 줄 수 있으면 먹힐 것이 말풍선에 뜨고, 시무룩한 날은 시무룩하다. 그리고 오는 연출과 싸우지 않는다.
    /// 실제 씬에서 프레임을 1/60 초로 고정해 흘린다. 크기와 자리는 그림의 틀(쉬는 자세)에서 재고, 움직임은 그림에서 잰다.
    /// </summary>
    public sealed class CreatureFeelTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const int StartDay = 2;
        private const int FirstDay = 1;
        private const int SecondDay = 2;
        private const int ThirdDay = 3;

        // 주인공의 그림에서 발치로 치는 높이의 몫 (그 위는 몸과 얼굴이다).
        private const float FeetShare = 0.25f;
        private const int FourthDay = 4;
        private const int Bond = 6;
        private const int FoodCount = 3;
        private const int FirstChicken = 0;
        private const int SecondChicken = 1;
        private const int AnimalCount = 3;

        private const float FrameSeconds = 1f / 60f;
        private const float ShortSeconds = 0.4f;
        private const float LongSeconds = 1.2f;
        private const int MaxFrames = 1200;

        // 숨이 서로 어긋났다고 볼 세로 배율의 차이, 움직였다고 볼 거리 (칸), 그대로라고 볼 오차.
        private const float OutOfStep = 0.002f;
        private const float Moved = 0.005f;
        private const float Tolerance = 0.0005f;

        // 말풍선의 꼬리 끝과 머리 끝 사이 (칸): 4~6 px.
        private const float MinTailGap = 0.04f;
        private const float MaxTailGap = 0.06f;

        private const string CaptureFilePrefix = "s21-";
        private const string PngExtension = ".png";

        // 목장의 스폰, 첫 닭 (5, 10) 의 왼쪽 칸과 오른쪽 칸, 축사 문.
        private readonly Vector2Int _ranchSpawn = new Vector2Int(1, 7);
        private readonly Vector2Int _leftOfChicken = new Vector2Int(4, 10);
        private readonly Vector2Int _rightOfChicken = new Vector2Int(6, 10);
        private readonly Vector2Int _ranchDoor = new Vector2Int(13, 11);
        private readonly Vector2Int _betweenChickenAndDoor = new Vector2Int(9, 9);

        // 소 (17, 9) 의 왼쪽 칸 (첫 닭에서 열두 칸 떨어져 있다) 과 오른쪽 칸 (왼쪽 칸은 아래의 가로등이 고양이를 가린다).
        private readonly Vector2Int _besideCow = new Vector2Int(16, 9);
        private readonly Vector2Int _rightOfCow = new Vector2Int(18, 9);

        // Farm 의 (6, 8) 에 서면 동반은 서쪽 (5, 8) 에 놓인다. 큰길(y 8)을 동쪽으로 걸어가 서는 칸.
        private readonly Vector2Int _catCell = new Vector2Int(6, 8);
        private readonly Vector2Int _walkEnd = new Vector2Int(10, 8);

        // Village: 야생의 참새의 칸과 그 왼쪽 칸.
        private readonly Vector2Int _wildSparrow = new Vector2Int(29, 15);
        private readonly Vector2Int _besideWildSparrow = new Vector2Int(28, 15);

        // 집: 고양이의 자리와 친구의 첫 자리.
        private readonly Vector2Int _homeCat = new Vector2Int(6, 2);
        private readonly Vector2Int _firstSpot = new Vector2Int(7, 1);

        [TearDown]
        public void TearDownFrameTime()
        {
            Time.captureDeltaTime = 0f;
        }

        // ---- 목장 ----

        [UnityTest]
        public IEnumerator Animals_BreatheOutOfStep_WhileFrameAndMarkStayStill()
        {
            yield return LoadRanchFlowing();
            Animal first = AnimalObject(FirstChicken);
            Animal second = AnimalObject(SecondChicken);
            Assert.AreEqual(RanchData.GetAnimal(FirstChicken).Id, RanchData.GetAnimal(SecondChicken).Id, "전제: 둘 다 닭이다");

            // 두 닭 (5, 10) 과 (8, 10) 의 사이에 서서 둘 다 화면에 든다 (화면 밖의 동물은 숨 쉬지 않는다).
            StandFacing(_rightOfChicken, Vector2Int.down);
            yield return null;
            yield return null;
            Assert.IsTrue(first.Body.IsAnimating && second.Body.IsAnimating, "전제: 두 닭이 화면 안에서 숨 쉰다");
            Vector3 frameScale = first.PictureFrame.localScale;
            Vector3 framePosition = first.PictureFrame.localPosition;
            Rect area = World.CurrentRegion.TargetArea(first);

            float smallest = float.MaxValue;
            float largest = float.MinValue;
            float furthestApart = 0f;
            float end = Time.time + 2f / CreatureMotion().Get(CatAnimState.Idle).BreathsPerSecond;
            while (Time.time < end)
            {
                yield return null;
                float firstHeight = first.Picture.transform.localScale.y;
                float secondHeight = second.Picture.transform.localScale.y;
                smallest = Mathf.Min(smallest, firstHeight);
                largest = Mathf.Max(largest, firstHeight);
                if (!first.Body.Animator.IsNudging && !second.Body.Animator.IsNudging)
                {
                    furthestApart = Mathf.Max(furthestApart, Mathf.Abs(firstHeight - secondHeight));
                }

                // 숨은 그림에만 걸린다. 틀과, 틀에서 재는 대상 표시의 범위는 그대로다.
                Assert.AreEqual(frameScale, first.PictureFrame.localScale, "숨 쉬는 동안 틀의 크기가 바뀌었다");
                Assert.AreEqual(framePosition, first.PictureFrame.localPosition, "숨 쉬는 동안 틀의 자리가 바뀌었다");
                Assert.AreEqual(area, World.CurrentRegion.TargetArea(first), "숨 쉬는 동안 대상 표시의 범위가 바뀌었다");
            }

            float breath = CreatureMotion().Get(CatAnimState.Idle).Breath;
            Assert.Greater(breath, 0f, "전제: 가만히 있는 상태에 숨이 있다");
            Assert.Greater(largest - smallest, breath, "숨 쉬지 않는다 (그림의 세로 배율이 그대로다)");
            Assert.Greater(furthestApart, OutOfStep, "두 닭이 같은 박자로 숨 쉰다");
        }

        [UnityTest]
        public IEnumerator Animals_Idle_FidgetNowAndThen()
        {
            yield return LoadRanchFlowing();
            CreatureFeelSettings feel = Feel();
            StandFacing(_rightOfChicken, Vector2Int.down);
            yield return null;
            float end = Time.time + feel.FidgetMaxSeconds + LongSeconds;
            while (Time.time < end)
            {
                yield return null;
            }

            // 화면에 든 두 닭은 그동안 한 번은 꼼지락거린다.
            for (int i = FirstChicken; i <= SecondChicken; i++)
            {
                Assert.IsTrue(AnimalObject(i).Body.IsAnimating, "전제: 화면 안이다: " + i);
                Assert.Greater(AnimalObject(i).Body.FidgetCount, 0, "가만히 있는 동안 한 번도 꼼지락거리지 않았다: " + i);
            }
        }

        [UnityTest]
        public IEnumerator Tend_ByTheCat_TurnsToTheCatAndCheersOnce_HeartRidesTheBody()
        {
            yield return LoadRanchFlowing();
            Animal chicken = AnimalObject(FirstChicken);
            CatAnimator animator = chicken.Body.Animator;
            ActionTargetMark mark = Object.FindAnyObjectByType<ActionTargetMark>();

            // 닭이 고양이의 반대쪽(오른쪽)을 보게 해 두고 왼쪽 칸에서 돌본다.
            animator.SetFacingLeft(false);
            StandFacing(_leftOfChicken, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Animal, Player.Offer.Kind, "전제: 닭이 대상이다");
            Assert.AreSame(chicken, Player.Offer.Target, "전제: 첫 닭이 대상이다");

            Assert.IsTrue(Act(), "돌봄의 동작이 거절됐다");
            Assert.IsTrue(Ranch.IsTendedToday(FirstChicken), "돌보지 못했다");
            Assert.IsTrue(animator.IsFacingLeft, "돌봄을 받은 닭이 고양이(왼쪽)를 보지 않는다");
            Assert.IsTrue(chicken.Picture.flipX, "그림이 뒤집히지 않았다 (오른쪽을 보게 그린 그림이다)");
            Assert.AreEqual(CatAnimState.Happy, animator.State, "돌봄을 받은 닭이 기뻐하지 않는다");
            Assert.IsTrue(animator.IsPlayingOnce, "기쁨이 한 번만 그리는 것이 아니다");
            Assert.AreSame(chicken.Body.Animator.Poses.GetSprite(CatPose.Happy), chicken.Picture.sprite, "기쁨의 그림이 아니다");
            Assert.IsTrue(chicken.IsHeartShown, "하트가 뜨지 않았다");
            Capture("tend-1-cheer-start");

            // 뛰는 동안: 하트는 그림의 자식이라 몸과 함께 뜨고, 꺾쇠는 쉬는 자세의 범위에 그대로 있다.
            Transform heart = chicken.Picture.transform.Find("Heart");
            Assert.IsNotNull(heart, "하트가 그림의 자식이 아니다");
            float heartRest = chicken.PictureFrame.TransformPoint(heart.localPosition).y;

            // 꺾쇠는 돌아본 뒤의 그림을 감싼다 (뒤집으면 실루엣의 자리가 바뀐다). 그 뒤로 뛰는 동안은 그대로다.
            yield return null;
            Rect marked = mark.Area;
            float highest = 0f;
            int frames = 0;
            while (animator.IsPlayingOnce)
            {
                yield return null;
                Assert.Less(frames++, MaxFrames, "기쁨이 끝나지 않는다");
                highest = Mathf.Max(highest, heart.position.y - heartRest);
                if (Player.Offer.Target == chicken)
                {
                    Assert.Less((marked.center - mark.Area.center).magnitude, Tolerance, "몸이 뛰는데 꺾쇠가 따라 움직였다");
                    Assert.AreEqual(marked.size.y, mark.Area.size.y, Tolerance, "몸이 뛰는데 꺾쇠의 크기가 바뀌었다");
                }

                if (frames == 8)
                {
                    Capture("tend-2-cheer-hop");
                }
            }

            float hop = CreatureMotion().Get(CatAnimState.Happy).HopHeight * chicken.PictureFrame.lossyScale.y;
            Assert.Greater(highest, hop * 0.8f, "하트가 몸과 함께 뜨지 않았다");
            Assert.AreEqual(CatAnimState.Idle, animator.State, "기쁨이 끝났는데 가만히 있지 않는다");
            Assert.IsTrue(animator.IsFacingLeft, "기쁨이 끝나자 고개를 돌렸다");

            // 이미 손길을 받은 닭을 또 누르면 작게 통 튈 뿐 다시 기뻐하지 않는다. 반대쪽에서 누르면 돌아보기는 한다.
            StandFacing(_rightOfChicken, Vector2Int.left);
            yield return null;
            yield return null;
            Assert.AreSame(chicken, Player.Offer.Target, "전제: 오른쪽에서도 첫 닭이 대상이다");
            Act();
            Assert.AreEqual(CatAnimState.Idle, animator.State, "이미 돌본 닭이 또 기뻐한다");
            Assert.IsTrue(animator.IsNudging, "또 누른 손길에 아무 답이 없다");
            Assert.IsFalse(animator.IsFacingLeft, "오른쪽에서 눌렀는데 고양이(오른쪽)를 보지 않는다");
        }

        [UnityTest]
        public IEnumerator Arrival_PosesTheFrameOnly_TweensRestUntilItEnds()
        {
            yield return LoadRanchFlowing();
            ExpansionCues cues = Object.FindAnyObjectByType<ExpansionCues>();
            Assert.IsNotNull(cues, "넓어지는 연출이 없다");
            Region region = World.CurrentRegion;
            Animal chicken = AnimalObject(FirstChicken);
            Transform picture = chicken.Picture.transform;
            Transform frame = chicken.PictureFrame;
            Vector3 restScale = frame.localScale;
            Vector3 restPosition = frame.localPosition;

            // 닭과 문의 사이에 선다: 오는 내내 닭이 화면 안이다 (화면 밖이면 몸이 저절로 쉬어 아래의 단언이 아무것도 보지 않는다).
            StandFacing(_betweenChickenAndDoor, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.IsTrue(chicken.Body.IsAnimating, "전제: 숨 쉬고 있다");
            AssertOnScreen(chicken.transform.position, "닭");
            AssertOnScreen(region.CellToWorld(_ranchDoor), "축사 문");

            cues.Arrive(chicken, region.CellToWorld(_ranchDoor), chicken.transform.position, RanchData.GetAnimal(FirstChicken).Height, 0f);
            bool sawFrameMove = false;
            int frames = 0;
            while (cues.IsArriving(chicken))
            {
                yield return null;
                Assert.Less(frames++, MaxFrames, "등장이 끝나지 않는다");
                if (!cues.IsArriving(chicken))
                {
                    break;
                }

                // 오는 동안: 크기와 자리는 연출이 틀에 정하고, 그림은 쉬는 자세다 (숨도 꼼지락도 더해지지 않는다).
                sawFrameMove |= (frame.localPosition - restPosition).magnitude > Moved || Mathf.Abs(frame.localScale.x - restScale.x) > Moved;
                Assert.IsFalse(chicken.Body.IsAnimating, "오는 동안 그림의 트윈이 돈다");
                Assert.AreEqual(Vector3.one, picture.localScale, "오는 동안 그림의 배율이 연출과 겹쳤다");
                Assert.AreEqual(Vector3.zero, picture.localPosition, "오는 동안 그림의 자리가 연출과 겹쳤다");
                Assert.AreEqual(Quaternion.identity, picture.localRotation, "오는 동안 그림이 기울었다");
                if (frames == 20)
                {
                    // 오는 중에 돌봐도 된다. 그 기쁨은 뛰지 않는다 (오는 연출이 그림을 정한다).
                    AssertOnScreen(chicken.Picture.transform.position, "오는 닭");
                    chicken.TurnToward(chicken.transform.position + Vector3.left);
                    chicken.Interact();
                    Assert.IsFalse(chicken.Body.Animator.IsPlayingOnce, "오는 중의 돌봄이 기쁨의 트윈을 걸었다");
                    Capture("arrive-1-midway");
                }
            }

            Assert.IsTrue(sawFrameMove, "전제: 연출이 틀을 움직였다");
            yield return null;
            Assert.AreEqual(restScale.x, frame.localScale.x, Tolerance, "닿은 뒤의 틀의 크기");
            Assert.Less((frame.localPosition - restPosition).magnitude, Tolerance, "닿은 뒤의 틀의 자리");
            Assert.IsTrue(chicken.Body.IsAnimating, "닿았는데 그림의 트윈이 돌지 않는다");
            Assert.IsTrue(Ranch.IsTendedToday(FirstChicken), "오는 중의 돌봄이 받아들여지지 않았다");
            Assert.IsTrue(chicken.IsHeartShown, "오는 중에 돌본 동물의 하트");
            Assert.AreEqual(CatAnimState.Idle, chicken.Body.Animator.State, "오는 중의 돌봄이 기쁨의 트윈을 걸어 두었다");

            // 닿은 뒤에는 다시 숨 쉰다.
            float smallest = float.MaxValue;
            float largest = float.MinValue;
            float end = Time.time + 1f / CreatureMotion().Get(CatAnimState.Idle).BreathsPerSecond;
            while (Time.time < end)
            {
                yield return null;
                smallest = Mathf.Min(smallest, picture.localScale.y);
                largest = Mathf.Max(largest, picture.localScale.y);
            }

            Assert.Greater(largest - smallest, OutOfStep, "닿은 뒤에 숨 쉬지 않는다");
        }

        [UnityTest]
        public IEnumerator Body_OffScreen_RestsAndResumes()
        {
            yield return LoadRanchFlowing();
            Animal chicken = AnimalObject(FirstChicken);
            CreatureBody body = chicken.Body;
            StandFacing(_leftOfChicken, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.IsTrue(body.IsAnimating, "전제: 화면 안에서 숨 쉰다");
            Assert.IsTrue(body.Animator.enabled);

            // 고양이가 목장의 반대쪽 끝(소의 곁)으로 가면 카메라가 따라가 첫 닭은 화면 밖이다.
            Camera view = Object.FindAnyObjectByType<CameraFollow>().GetComponent<Camera>();
            StandFacing(_besideCow, Vector2Int.up);
            yield return null;
            yield return null;
            Assert.Greater(
                Mathf.Abs(chicken.transform.position.x - view.transform.position.x), view.orthographicSize * view.aspect + 1f,
                "전제: 첫 닭이 화면에서 한 칸 넘게 벗어났다");
            Assert.IsFalse(body.IsAnimating, "화면 밖인데 움직인다");
            Assert.IsFalse(body.Animator.enabled, "화면 밖인데 트윈이 돈다");
            Assert.AreEqual(Vector3.one, chicken.Picture.transform.localScale, "화면 밖의 그림이 쉬는 자세가 아니다");
            int fidgets = body.FidgetCount;
            float end = Time.time + Feel().FidgetMaxSeconds + ShortSeconds;
            while (Time.time < end)
            {
                yield return null;
            }

            Assert.AreEqual(fidgets, body.FidgetCount, "화면 밖에서 꼼지락거렸다");
            Assert.AreEqual(Vector3.one, chicken.Picture.transform.localScale, "화면 밖에서 숨 쉬었다");

            // 돌아오면 다시 숨 쉰다.
            StandFacing(_leftOfChicken, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.IsTrue(body.IsAnimating && body.Animator.enabled, "다시 보이는데 돌지 않는다");
            float smallest = float.MaxValue;
            float largest = float.MinValue;
            end = Time.time + 1f / CreatureMotion().Get(CatAnimState.Idle).BreathsPerSecond;
            while (Time.time < end)
            {
                yield return null;
                smallest = Mathf.Min(smallest, chicken.Picture.transform.localScale.y);
                largest = Mathf.Max(largest, chicken.Picture.transform.localScale.y);
            }

            Assert.Greater(largest - smallest, OutOfStep, "다시 보이는데 숨 쉬지 않는다");
        }

        // ---- 애완동물 ----

        [UnityTest]
        public IEnumerator Companion_Following_WalksFacingItsWay_ThenStands()
        {
            yield return LoadFollowing(FarmRegionId, _catCell, FoodBag());
            Pet sparrow = Sparrow();
            CatAnimator animator = sparrow.Body.Animator;
            Assert.AreEqual(CatAnimState.Idle, animator.BaseState, "전제: 서 있다");
            Vector3 frameScale = sparrow.PictureFrame.localScale;

            HoldStick(Vector2.right);
            bool sawWalk = false;
            float highest = 0f;
            int frames = 0;
            while (PlayerCell.x < _walkEnd.x)
            {
                yield return null;
                Assert.Less(frames++, MaxFrames, "걷기가 끝나지 않는다");
                if (!sawWalk && animator.BaseState != CatAnimState.Walk)
                {
                    // 고양이가 첫 칸을 벗어나기 전이다. 따라오기 시작한 뒤에는 고양이가 걷는 내내 한 프레임도 서지 않는다.
                    continue;
                }

                Assert.AreEqual(CatAnimState.Walk, animator.BaseState, "고양이가 걷는 동안 걷기가 끊겼다: 프레임 " + frames);

                // 걷는 동안: 걷기의 트윈이 그림에 걸리고 (통통 튄다), 가는 쪽(오른쪽)을 본다. 볼 쪽은 애니메이터만 정한다.
                sawWalk = true;
                highest = Mathf.Max(highest, sparrow.Picture.transform.localPosition.y);
                Assert.IsFalse(animator.IsFacingLeft, "오른쪽으로 따라오는데 왼쪽을 본다");
                Assert.AreEqual(animator.IsFacingLeft, sparrow.Picture.flipX, "그림의 뒤집기가 애니메이터의 보는 쪽과 다르다");
                Assert.AreEqual(frameScale, sparrow.PictureFrame.localScale, "걷는 동안 틀의 크기가 바뀌었다");
                if (frames % 10 == 0 && frames <= 40)
                {
                    Capture("follow-" + (frames / 10) + "-walk");
                }
            }

            ReleaseStick();
            Assert.IsTrue(sawWalk, "따라오는 동안 한 번도 걷는 상태가 아니었다");
            Assert.Greater(highest, 0f, "걷는데 튀지 않는다");
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "섬");
            yield return WaitSeconds(LongSeconds);
            Assert.AreNotEqual(CatAnimState.Walk, animator.BaseState, "다 따라왔는데 아직 걷는 상태다");
            Assert.AreEqual(CatAnimState.Idle, animator.BaseState, "다 따라온 뒤의 상태");
        }

        [UnityTest]
        public IEnumerator Offered_Companion_PerksOnceTowardTheCat_AndStaysQuietUntilCooldown()
        {
            yield return LoadFollowing(FarmRegionId, _catCell, FoodBag());
            Pet sparrow = Sparrow();
            CatAnimator animator = sparrow.Body.Animator;
            CreatureFeelSettings feel = Feel();

            // 동반은 왼쪽 칸에서 왼쪽을 본 채다. 올라오기 전에는 반응이 없다.
            animator.SetFacingLeft(true);
            Assert.AreEqual(0, Pets.PerkCount, "전제: 아직 반응한 적이 없다");
            yield return PlayModeTestHelpers.WaitUntil(() => Player.Offer.Kind == ActionKind.Pet, "동반이 대상이 됨");
            yield return null;
            Assert.AreEqual(1, Pets.PerkCount, "대상이 된 순간에 반응하지 않았다");
            Assert.IsFalse(animator.IsFacingLeft, "대상이 된 동반이 고양이(오른쪽)를 보지 않는다");
            Assert.IsTrue(animator.IsNudging, "고개를 들지 않는다 (짧은 트윈이 없다)");
            Assert.AreEqual(CatAnimState.Idle, animator.State, "반응이 자세를 바꿨다");
            Capture("perk-1-start");

            // 고개를 든다: 발을 축으로 고양이 쪽 머리가 들리게 기운다 (오른쪽을 보면 반시계). 살짝 뜨고, 꺾쇠는 그대로다.
            ActionTargetMark mark = Object.FindAnyObjectByType<ActionTargetMark>();
            Rect marked = mark.Area;
            float lifted = 0f;
            float tilted = 0f;
            int frames = 0;
            while (animator.IsNudging)
            {
                yield return null;
                Assert.Less(frames++, MaxFrames, "반응이 끝나지 않는다");
                Transform picture = sparrow.Picture.transform;
                lifted = Mathf.Max(lifted, picture.localPosition.y);
                tilted = Mathf.Max(tilted, Mathf.DeltaAngle(0f, picture.localEulerAngles.z));
                Assert.Less((marked.center - mark.Area.center).magnitude, Tolerance, "고개를 드는데 꺾쇠가 따라 움직였다");
                if (frames == 10)
                {
                    Capture("perk-2-up");
                }
            }

            Assert.Greater(lifted, feel.PerkLift * 0.8f, "통 튀지 않았다");
            Assert.Greater(tilted, feel.PerkDegrees * 0.8f, "고개를 고양이 쪽으로 들지 않았다");
            Assert.LessOrEqual(frames * FrameSeconds, feel.PerkSeconds + FrameSeconds * 2f, "반응이 길다");

            // 계속 대상인 동안에는 다시 튀지 않는다.
            yield return WaitSeconds(LongSeconds);
            Assert.AreEqual(ActionKind.Pet, Player.Offer.Kind, "전제: 아직 대상이다");
            Assert.AreEqual(1, Pets.PerkCount, "대상인 동안 되풀이해 반응했다");

            // 한 걸음 걷고 다시 서서 대상이 돼도, 쉬는 시간 안에는 고양이를 보기만 한다.
            yield return StepRightAndWaitForOffer();
            Assert.Less(Time.time, PerkReadyTime(), "전제: 아직 쉬는 시간 안이다");
            Assert.AreEqual(1, Pets.PerkCount, "섰다 걸었다 하는데 그때마다 반응한다");
            Assert.IsFalse(animator.IsFacingLeft, "다시 대상이 된 동반이 고양이(오른쪽)를 보지 않는다");

            // 쉬는 시간이 지난 뒤에 다시 대상이 되면 또 반응한다.
            yield return WaitSeconds(feel.PerkCooldownSeconds);
            Assert.AreEqual(1, Pets.PerkCount, "대상이 바뀌지 않았는데 쉬는 시간이 지났다고 반응했다");
            yield return StepRightAndWaitForOffer();
            Assert.AreEqual(2, Pets.PerkCount, "쉬는 시간이 지났는데 반응하지 않는다");
        }

        [UnityTest]
        public IEnumerator FoodBubble_ShowsWhatThePressFeeds_OverTheHeadAndClearOfTheCat_ThenFedHidesIt()
        {
            string bag = PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CloverItemId, FoodCount),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, 1));
            yield return LoadFollowing(FarmRegionId, _catCell, bag);
            Pet sparrow = Sparrow();
            PetFoodBubble bubble = Object.FindAnyObjectByType<PetFoodBubble>();
            Assert.IsNotNull(bubble, "먹이 말풍선이 없다");
            ActionPadButton button = Object.FindAnyObjectByType<ActionPadButton>();
            ItemCatalog catalog = PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>();
            Assert.IsTrue(catalog.TryGetItem(PlayModeTestHelpers.CloverItemId, out ItemDefinition clover));

            // 빈손으로 대상이 되면 말풍선이 없다 (그 누름은 쓰다듬기다).
            yield return PlayModeTestHelpers.WaitUntil(() => Player.Offer.Kind == ActionKind.Pet, "동반이 대상이 됨");
            yield return null;
            Assert.IsFalse(bubble.IsVisible, "빈손인데 말풍선이 떴다");
            Assert.IsFalse(bubble.Bubble.enabled || bubble.Icon.enabled, "숨은 말풍선의 그림이 켜져 있다");

            // 먹는 것을 들면: 누르면 나갈 바로 그것이 뜬다 (버튼의 딱지와 같은 아이템).
            SelectItem(PlayModeTestHelpers.CloverItemId);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Pet, Player.Offer.Kind, "전제: 먹이를 들어도 동반이 대상이다");
            Assert.IsTrue(bubble.IsVisible, "먹이를 들었는데 말풍선이 없다");
            Assert.AreSame(clover, bubble.Food, "말풍선의 먹이가 고른 것이 아니다");
            Assert.AreSame(
                PetData.GetPet(Pets.IndexOf(PlayModeTestHelpers.SparrowPetId)).GetFoodPicture(clover.Id), bubble.Icon.sprite,
                "말풍선의 그림이 그 크기로 그린 먹이 그림이 아니다");
            Assert.AreEqual(Vector3.one, bubble.Icon.transform.localScale, "말풍선의 먹이 그림을 줄이거나 늘렸다");
            Assert.AreSame(clover.Icon, button.ItemBadgeIcon, "말풍선과 버튼의 딱지가 다른 것을 보인다");
            Assert.AreEqual(ActionDetail.Feed, Pets.GetDetailAt(Player.Offer.Cell, out string itemId));
            Assert.AreEqual(clover.Id, itemId, "말풍선과 버튼의 판정이 다른 것을 먹인다");

            // 다 튀어나온 뒤의 자리: 꼬리 끝이 머리 끝에서 4~6 px 위다. 먹이 그림은 풍선 안에 든다.
            yield return WaitSeconds(ShortSeconds);
            Assert.AreEqual(Vector3.one, bubble.transform.localScale, "다 튀어나온 말풍선의 크기");
            float gap = bubble.transform.position.y - sparrow.HeadTop.y;
            Assert.GreaterOrEqual(gap, MinTailGap - Tolerance, "말풍선의 꼬리가 머리에 닿는다");
            Assert.LessOrEqual(gap, MaxTailGap + Tolerance, "말풍선의 꼬리가 머리에서 멀다");
            Assert.AreEqual(sparrow.HeadTop.x, bubble.transform.position.x, Tolerance, "말풍선이 머리의 위에 있지 않다");
            Bounds balloon = bubble.Bubble.bounds;
            Bounds icon = bubble.Icon.bounds;
            Assert.IsTrue(
                icon.min.x > balloon.min.x && icon.max.x < balloon.max.x && icon.min.y > balloon.min.y && icon.max.y < balloon.max.y,
                "아이콘이 풍선 밖으로 나간다: " + icon + " / " + balloon);
            Assert.Greater(bubble.Icon.sortingOrder, bubble.Bubble.sortingOrder, "아이콘이 풍선에 가린다");
            Assert.Greater(bubble.Bubble.sortingOrder, sparrow.Picture.sortingOrder, "풍선이 몸에 가린다");

            // 주인공의 그림(쉬는 자세)과 겹치지 않는다.
            SpriteRenderer cat = Player.GetComponent<CatAnimator>().Renderer;
            Assert.IsTrue(World.CurrentRegion.TryGetPictureArea(cat, cat.transform.parent, out Rect catArea));
            var balloonArea = Rect.MinMaxRect(balloon.min.x, balloon.min.y, balloon.max.x, balloon.max.y);
            Assert.IsFalse(balloonArea.Overlaps(catArea), "말풍선이 주인공을 덮는다: " + balloonArea + " / " + catArea);
            Capture("bubble-1-clover");

            // 몸이 숨 쉬고 튀어도 말풍선은 흔들리지 않는다.
            Vector3 at = bubble.transform.position;
            sparrow.Body.Hop();
            yield return WaitSeconds(Feel().HopSeconds * 0.5f);
            Assert.AreEqual(at, bubble.transform.position, "몸이 튀는데 말풍선이 따라 움직였다");

            // 먹지 않는 것을 들면 말풍선이 없다 (그 누름은 아무것도 먹이지 않는다).
            SelectItem(PlayModeTestHelpers.MinnowItemId);
            yield return null;
            yield return null;
            Assert.IsFalse(bubble.IsVisible, "먹지 않는 것을 들었는데 말풍선이 떴다");
            Assert.IsNull(bubble.Food);

            // 다시 먹이를 들고 누르면: 먹이가 하나 줄고, 그 자리에서 기뻐하고, 오늘은 더 먹지 않으므로 말풍선이 사라진다.
            SelectItem(PlayModeTestHelpers.CloverItemId);
            yield return null;
            yield return null;
            Assert.IsTrue(bubble.IsVisible, "전제: 다시 떴다");
            HoldAct();
            yield return null;
            yield return null;
            ReleaseAct();
            yield return null;
            Assert.AreEqual(FoodCount - 1, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "먹이가 하나 줄지 않았다");
            Assert.AreEqual(CatAnimState.Happy, sparrow.Body.Animator.State, "먹이를 받았는데 기뻐하지 않는다");
            Assert.IsTrue(sparrow.Body.Animator.IsPlayingOnce);
            yield return null;
            Assert.IsFalse(bubble.IsVisible, "오늘 먹였는데 말풍선이 남았다");
            Capture("bubble-2-fed");
            yield return PlayModeTestHelpers.WaitUntil(() => !sparrow.Body.Animator.IsPlayingOnce, "기쁨이 끝남");
            Assert.AreEqual(CatAnimState.Idle, sparrow.Body.Animator.State, "기쁨이 끝난 뒤의 상태");
        }

        [UnityTest]
        public IEnumerator FoodBubble_WildPet_PerksAtTheCat_AndNeverCoversTheCatFromAnySide()
        {
            // 날 4 의 Village 에는 야생의 참새가 제 칸에 있다.
            Time.captureDeltaTime = 0f;
            yield return LoadPets(false, PlayModeTestHelpers.VillageRegionId, _besideWildSparrow, FourthDay, FoodBag(), null);
            Time.captureDeltaTime = FrameSeconds;
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _wildSparrow);
            Pet sparrow = Sparrow();
            PetFoodBubble bubble = Object.FindAnyObjectByType<PetFoodBubble>();
            SpriteRenderer cat = Player.GetComponent<CatAnimator>().Renderer;
            SelectItem(PlayModeTestHelpers.CloverItemId);

            // 왼쪽 칸에서 마주 보면: 야생의 것도 대상이 된 순간 고양이(왼쪽)를 보며 고개를 들고, 말풍선이 뜬다.
            sparrow.Body.Animator.SetFacingLeft(false);
            StandFacing(_besideWildSparrow, Vector2Int.right);
            yield return PlayModeTestHelpers.WaitUntil(() => bubble.IsVisible, "말풍선이 뜸");
            Assert.AreEqual(1, Pets.PerkCount, "야생의 것이 대상이 됐는데 반응하지 않았다");
            Assert.IsTrue(sparrow.Body.Animator.IsFacingLeft, "야생의 것이 고양이(왼쪽)를 보지 않는다");
            Capture("bubble-3-wild");

            // 고양이가 어느 옆에 서서 마주 보든 (위, 아래, 왼쪽, 오른쪽) 말풍선은 주인공의 그림(쉬는 자세)에 닿지 않는다.
            Vector2Int[] sides = { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down };
            int seen = 0;
            for (int i = 0; i < sides.Length; i++)
            {
                StandFacing(_wildSparrow + sides[i], -sides[i]);
                yield return null;
                yield return null;
                AssertPetAt(PlayModeTestHelpers.SparrowPetId, _wildSparrow);
                if (Player.Offer.Kind != ActionKind.Pet || !bubble.IsVisible)
                {
                    continue;
                }

                seen++;
                yield return WaitSeconds(ShortSeconds);
                Assert.IsTrue(World.CurrentRegion.TryGetPictureArea(cat, cat.transform.parent, out Rect catArea));
                Bounds balloon = bubble.Bubble.bounds;
                var balloonArea = Rect.MinMaxRect(balloon.min.x, balloon.min.y, balloon.max.x, balloon.max.y);
                Assert.IsFalse(balloonArea.Overlaps(catArea), "말풍선이 주인공을 덮는다 (" + sides[i] + "): " + balloonArea + " / " + catArea);
                if (sides[i] == Vector2Int.up)
                {
                    Capture("bubble-4-cat-above");
                }
            }

            Assert.AreEqual(sides.Length, seen, "네 옆 모두에서 말풍선을 보지 못했다");

            // 그 칸에 올라서면 참새가 비켜선다 (같은 칸에 겹쳐 서지 않는다). 말풍선도 주인공의 얼굴에 오지 않는다.
            StandFacing(_wildSparrow, Vector2Int.down);
            yield return WaitSeconds(LongSeconds);
            Assert.IsTrue(Pets.TryGetCell(PlayModeTestHelpers.SparrowPetId, out Vector2Int stepped));
            Assert.AreNotEqual(PlayerCell, stepped, "참새가 고양이의 칸에 겹쳐 서 있다");
            Assert.AreEqual(ActionKind.Pet, Player.Offer.Kind, "전제: 비켜선 참새가 여전히 대상이다");
            Assert.AreEqual(ActionDetail.Feed, Pets.GetDetailAt(Player.Offer.Cell, out _), "전제: 누르면 먹인다");
            Assert.IsTrue(bubble.IsVisible, "비켜선 참새에게 먹일 수 있는데 말풍선이 없다");
            Assert.IsTrue(World.CurrentRegion.TryGetPictureArea(cat, cat.transform.parent, out Rect steppedCatArea));
            Bounds steppedBalloon = bubble.Bubble.bounds;
            var steppedArea = Rect.MinMaxRect(steppedBalloon.min.x, steppedBalloon.min.y, steppedBalloon.max.x, steppedBalloon.max.y);
            Assert.IsFalse(steppedArea.Overlaps(steppedCatArea), "비켜선 뒤의 말풍선이 주인공을 덮는다: " + steppedArea + " / " + steppedCatArea);
        }

        [UnityTest]
        public IEnumerator Sulky_Friend_LooksSad_BubbleTakesThePlaceOfItsBadge_FeedingCheersItUp()
        {
            // Sparrow 는 그저께(날 1) 먹였다: 날 3 에 시무룩해서 집의 자리에 있다.
            Time.captureDeltaTime = 0f;
            string pets = PlayModeTestHelpers.PetsJson(
                PlayModeTestHelpers.SparrowPetId, PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, Bond, FirstDay));
            yield return LoadPets(false, PlayModeTestHelpers.HomeRegionId, _homeCat, ThirdDay, FoodBag(), pets);
            Time.captureDeltaTime = FrameSeconds;
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
            Assert.IsTrue(Pets.IsSulky(PlayModeTestHelpers.SparrowPetId), "전제: Sparrow 가 시무룩하다");
            Pet sparrow = Sparrow();
            CatAnimator animator = sparrow.Body.Animator;
            yield return null;
            yield return null;

            Assert.AreEqual(CatAnimState.Sad, animator.BaseState, "시무룩한 친구의 상태가 슬픔이 아니다");
            Assert.AreEqual(CatAnimState.Sad, animator.State);
            Assert.AreSame(animator.Poses.GetSprite(CatPose.Sad), sparrow.Picture.sprite, "시무룩한 그림이 아니다");
            Assert.AreSame(PetData.SulkBadge, sparrow.BadgeSprite, "시무룩한 표시가 아니다");
            int fidgets = sparrow.Body.FidgetCount;
            Capture("sulk-1-sad");

            // 먹이를 들고 마주 서면 말풍선이 시무룩한 표시의 자리에 뜨고, 그동안 표시는 숨는다 (둘이 쌓이지 않는다).
            SelectItem(PlayModeTestHelpers.CloverItemId);
            Assert.IsTrue(FaceCell(_firstSpot), "시무룩한 친구를 볼 자리가 없다");
            PetFoodBubble bubble = Object.FindAnyObjectByType<PetFoodBubble>();
            yield return PlayModeTestHelpers.WaitUntil(() => bubble.IsVisible, "말풍선이 뜸");
            yield return WaitSeconds(ShortSeconds);
            SpriteRenderer badge = sparrow.Picture.transform.Find("Badge").GetComponent<SpriteRenderer>();
            Assert.IsFalse(badge.enabled && badge.gameObject.activeInHierarchy, "말풍선이 떴는데 시무룩한 표시가 남아 있다");
            Assert.IsNull(sparrow.BadgeSprite, "말풍선이 떴는데 시무룩한 표시가 남아 있다");
            Assert.LessOrEqual(bubble.transform.position.y - sparrow.HeadTop.y, MaxTailGap + Tolerance, "숨은 표시의 자리만큼 떠 있다");
            Assert.AreEqual(fidgets, sparrow.Body.FidgetCount, "시무룩한 동안 꼼지락거렸다");
            Capture("sulk-2-bubble");

            // 먹이를 내려놓으면 말풍선이 사라지고 표시가 돌아온다.
            TapSlot(Bag.SelectedIndex);
            yield return null;
            yield return null;
            Assert.IsFalse(bubble.IsVisible, "빈손인데 말풍선이 남았다");
            Assert.AreSame(PetData.SulkBadge, sparrow.BadgeSprite, "말풍선이 사라졌는데 시무룩한 표시가 돌아오지 않았다");
            SelectItem(PlayModeTestHelpers.CloverItemId);

            // 고양이가 바로 위 칸에서 내려다봐도 말풍선은 고양이의 발치에만 닿고 얼굴에는 오지 않는다.
            StandFacing(_firstSpot + Vector2Int.up, Vector2Int.down);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Pet, Player.Offer.Kind, "전제: 위 칸에서도 친구가 대상이다");
            Assert.IsTrue(bubble.IsVisible, "위 칸에서 말풍선이 없다");
            yield return WaitSeconds(ShortSeconds);
            SpriteRenderer cat = Player.GetComponent<CatAnimator>().Renderer;
            Assert.IsTrue(World.CurrentRegion.TryGetPictureArea(cat, cat.transform.parent, out Rect catArea));
            Assert.LessOrEqual(
                bubble.Bubble.bounds.max.y, catArea.yMin + catArea.height * FeetShare,
                "말풍선이 위 칸에 선 주인공의 발치를 넘어 올라온다: " + bubble.Bubble.bounds + " / " + catArea);
            Capture("sulk-2b-cat-above");

            // 먹이면 기뻐하고 (풀린 동반은 선 자리에서 따라오기 시작한다), 기쁨이 끝나면 더는 시무룩하지 않다. 말풍선은 다음 프레임에 사라진다.
            Assert.IsTrue(Act(), "먹이의 동작이 거절됐다");
            Assert.AreEqual(FoodCount - 1, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "먹이가 하나 줄지 않았다");
            Assert.AreEqual(CatAnimState.Happy, animator.State, "먹이를 받았는데 기뻐하지 않는다");
            yield return null;
            yield return null;
            Assert.IsFalse(bubble.IsVisible, "먹였는데 말풍선이 남아 있다");
            Assert.AreEqual(CatAnimState.Happy, animator.State, "기쁨이 바로 끊겼다");
            Capture("sulk-3-fed");
            yield return PlayModeTestHelpers.WaitUntil(() => !animator.IsPlayingOnce, "기쁨이 끝남");
            Assert.IsFalse(Pets.IsSulky(PlayModeTestHelpers.SparrowPetId));
            Assert.AreNotEqual(CatAnimState.Sad, animator.State, "먹였는데 아직 시무룩한 그림이다");
        }

        [UnityTest]
        public IEnumerator EveryFrame_CreaturesMovingAndBubbleShown_DoesNotAllocate()
        {
            yield return LoadFollowing(FarmRegionId, _catCell, FoodBag());
            Pet sparrow = Sparrow();
            PetFoodBubble bubble = Object.FindAnyObjectByType<PetFoodBubble>();
            CreatureFeelSettings feel = Feel();
            SelectItem(PlayModeTestHelpers.CloverItemId);
            yield return PlayModeTestHelpers.WaitUntil(() => bubble.IsVisible, "말풍선이 뜸");

            Action playerUpdate = PrivateAction(Player, "Update");
            Action petsLate = PrivateAction(Pets, "LateUpdate");
            Action bubbleLate = PrivateAction(bubble, "LateUpdate");
            Action bodyUpdate = PrivateAction(sparrow.Body, "Update");
            Action bodyFidget = PrivateAction(sparrow.Body, "Fidget");
            CatAnimator animator = sparrow.Body.Animator;
            Vector3 catAt = Player.transform.position;
            Vector2Int cell = Player.Offer.Cell;
            TestDelegate frame = () =>
            {
                playerUpdate();
                petsLate();
                bubbleLate();

                // 꼼지락은 틈이 찰 때만 일어나므로 그 길을 따로 부른다 (끄덕임·통 튐).
                bodyUpdate();
                bodyFidget();
                animator.Tick(FrameSeconds);
                Pets.Unattend();
                Pets.Attend(cell, catAt);
                Pets.TryGetFeedPreview(cell, out _, out _, out _);
                Pets.GetDetailAt(cell, out _);
                sparrow.Perk(catAt, feel.PerkLift, feel.PerkDegrees, feel.PerkSeconds);
                sparrow.Body.Hop();
                sparrow.StepToward(sparrow.transform.position + Vector3.right, 0.001f);
                sparrow.StepToward(sparrow.transform.position, 0.001f);
                sparrow.Body.SetPosed(true);
                sparrow.Body.SetPosed(false);
            };
            frame();
            Assert.That(frame, Is.Not.AllocatingGCMemory(), "말풍선이 뜬 채 펫이 움직이는 프레임");

            // 목장: 동물의 숨·꼼지락·돌아보기·오는 자세.
            Time.captureDeltaTime = 0f;
            yield return LoadRanch(false, _ranchSpawn, StartDay, null, null);
            Time.captureDeltaTime = FrameSeconds;
            yield return null;
            yield return null;
            Animal chicken = AnimalObject(FirstChicken);
            Action chickenUpdate = PrivateAction(chicken.Body, "Update");
            Action chickenFidget = PrivateAction(chicken.Body, "Fidget");
            CatAnimator chickenAnimator = chicken.Body.Animator;
            Vector3 left = chicken.transform.position + Vector3.left;
            Vector3 right = chicken.transform.position + Vector3.right;
            var offset = new Vector2(0.1f, 0.05f);
            TestDelegate ranchFrame = () =>
            {
                chickenUpdate();
                chickenFidget();
                chickenAnimator.Tick(FrameSeconds);
                chicken.TurnToward(left);
                chicken.TurnToward(right);
                chicken.PoseArrival(0.5f, offset);
                chicken.PoseArrival(1f, Vector2.zero);
                World.CurrentRegion.TargetArea(chicken);
            };
            ranchFrame();
            Assert.That(ranchFrame, Is.Not.AllocatingGCMemory(), "목장의 동물이 움직이는 프레임");
        }

        // ---- 느낌을 볼 연속 캡처 (CATVILLAGE_CAPTURE_DIR 가 있을 때만) ----

        [UnityTest]
        public IEnumerator Capture_FeelStrips()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable)))
            {
                Assert.Ignore("캡처 폴더가 없다 (" + PlayModeTestHelpers.CaptureDirectoryVariable + ")");
            }

            // 닭: 숨 3 초 → 돌봄의 기쁨.
            yield return LoadRanchFlowing();
            StandFacing(_leftOfChicken, Vector2Int.right);
            yield return null;
            yield return Strip("ranch", 0, 45, 4);
            Act();
            yield return Strip("ranch", 45, 20, 3);

            // 소 (0.95 칸, 그림의 폭이 캔버스에 꽉 찬다): 숨 → 돌봄의 기쁨.
            StandFacing(_rightOfCow, Vector2Int.left);
            yield return null;
            yield return Strip("cow", 0, 10, 4);
            Act();
            yield return Strip("cow", 10, 20, 3);

            // 펫: 따라오기 → 멈춰서 고개 들기 → 먹이를 들어 말풍선 → 먹이.
            yield return LoadFollowing(FarmRegionId, _catCell, FoodBag());
            HoldStick(Vector2.right);
            yield return Strip("pet", 0, 22, 3);
            ReleaseStick();
            yield return Strip("pet", 22, 26, 3);
            SelectItem(PlayModeTestHelpers.CloverItemId);
            yield return Strip("pet", 48, 14, 3);
            HoldAct();
            yield return null;
            yield return null;
            ReleaseAct();
            yield return Strip("pet", 62, 22, 3);
        }

        // count 장을 every 프레임마다 찍는다. 이름은 <prefix>-<번호 세 자리>.
        private static IEnumerator Strip(string prefix, int first, int count, int every)
        {
            for (int i = 0; i < count; i++)
            {
                for (int f = 0; f < every; f++)
                {
                    yield return null;
                }

                Capture("strip-" + prefix + "-" + (first + i).ToString("D3"));
            }
        }

        // 시간이 흐르는 목장 (날 2, 아무도 돌보지 않았다). 프레임은 1/60 초로 고정한다.
        private IEnumerator LoadRanchFlowing()
        {
            Time.captureDeltaTime = 0f;
            yield return LoadRanch(false, _ranchSpawn, StartDay, null, null);
            Assert.AreEqual(PlayModeTestHelpers.RanchRegionId, World.CurrentRegion.Id, "전제: 목장에서 시작한다");
            Assert.IsTrue(Ranch.IsOpen, "전제: 축사가 열려 있다");
            Time.captureDeltaTime = FrameSeconds;

            // 켜진 다음 프레임에 몸이 처음의 때를 흘린다 (Start).
            yield return null;
            yield return null;
        }

        // 시간이 흐르는 씬에 동반(참새, 어제 먹였다)과 함께 놓는다. 프레임은 1/60 초로 고정한다.
        private IEnumerator LoadFollowing(string regionId, Vector2Int cell, string inventoryJson)
        {
            Time.captureDeltaTime = 0f;
            string pets = PlayModeTestHelpers.PetsJson(
                PlayModeTestHelpers.SparrowPetId, PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, Bond, SecondDay));
            yield return LoadPets(false, regionId, cell, ThirdDay, inventoryJson, pets);
            Assert.AreEqual(cell, PlayerCell, "전제: 시작 칸");
            Assert.IsTrue(Pets.IsFollowing, "전제: 동반이 따라다닌다");
            Time.captureDeltaTime = FrameSeconds;

            // 불러온 첫 프레임들의 기다림을 버린다 (방금 선 것으로 한다).
            Player.enabled = false;
            Player.enabled = true;
            Player.Steer(Vector2.zero);
            yield return null;
        }

        // 오른쪽으로 한 칸 걷고 서서 동반이 다시 대상이 될 때까지 기다린다.
        private IEnumerator StepRightAndWaitForOffer()
        {
            int from = PlayerCell.x;
            HoldStick(Vector2.right);
            yield return PlayModeTestHelpers.WaitUntil(() => PlayerCell.x > from, "한 칸 걸음");
            Assert.AreNotEqual(ActionKind.Pet, Player.Offer.Kind, "전제: 걷는 동안에는 대상이 아니다");
            ReleaseStick();
            yield return PlayModeTestHelpers.WaitUntil(() => Player.Offer.Kind == ActionKind.Pet, "동반이 다시 대상이 됨");
            yield return null;
        }

        // 참새가 다시 반응해도 되는 때 (PetController 의 장부).
        private float PerkReadyTime()
        {
            FieldInfo field = typeof(PetController).GetField("_perkReadyTimes", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "PetController 에 반응의 쉬는 시간이 없다");
            return ((float[])field.GetValue(Pets))[Pets.IndexOf(PlayModeTestHelpers.SparrowPetId)];
        }

        private Pet Sparrow()
        {
            return PetObject(Pets.IndexOf(PlayModeTestHelpers.SparrowPetId));
        }

        private static string FoodBag()
        {
            return PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CloverItemId, FoodCount));
        }

        private static CreatureFeelSettings Feel()
        {
            return PlayModeTestHelpers.FindLoadedAsset<CreatureFeelSettings>();
        }

        // 동물용 움직임 표 (고양이의 표준 표도 불러와 있으므로 동물의 애니메이터가 쓰는 것을 고른다).
        private CatMotion CreatureMotion()
        {
            foreach (CatMotion motion in Resources.FindObjectsOfTypeAll<CatMotion>())
            {
                if (motion.name == "SO_CatMotion_Creature")
                {
                    return motion;
                }
            }

            Assert.Fail("동물용 움직임 표가 불러와 있지 않다");
            return null;
        }

        // 그 점이 카메라의 화면 안이다.
        private static void AssertOnScreen(Vector3 point, string what)
        {
            Vector3 view = Camera.main.WorldToViewportPoint(point);
            Assert.IsTrue(view.x > 0f && view.x < 1f && view.y > 0f && view.y < 1f, "전제: " + what + " 이 화면 안이다: " + view);
        }

        private static IEnumerator WaitSeconds(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end)
            {
                yield return null;
            }
        }

        private static Action PrivateAction(object target, string name)
        {
            MethodInfo method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "메서드가 없다: " + name);
            return (Action)Delegate.CreateDelegate(typeof(Action), target, method);
        }

        // CATVILLAGE_CAPTURE_DIR 가 있을 때만 찍는다 (없어도 시험은 그대로 본다).
        private static void Capture(string name)
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                return;
            }

            Directory.CreateDirectory(directory);
            PlayModeTestHelpers.Capture(Path.Combine(directory, CaptureFilePrefix + name + PngExtension), true);
        }
    }
}
