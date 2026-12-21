using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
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
    /// 동물과 펫의 머리 위 표시, 동작 버튼의 딱지, 작은 대상의 꺾쇠, 말풍선을 담는 카메라 (M11c S22b):
    /// 먹은 하트는 떠오르는 하트가 사라진 뒤에 켜지고 동반은 잠깐만, 집의 친구와 야생은 그날 내내 켜 둔다. 하트는 보는 쪽의 머리 위에 있다.
    /// 배고프거나 삐친 것은 버튼에 빈 밥그릇이, 안 먹는 것은 옅은 하트가 보인다. 실제 씬에서 프레임을 1/60 초로 고정해 흘린다.
    /// </summary>
    public sealed class CreatureMarkTests : SceneTestBase
    {
        private const int FirstDay = 1;
        private const int SecondDay = 2;
        private const int ThirdDay = 3;
        private const int FourthDay = 4;
        private const int Bond = 5;
        private const int FoodCount = 3;
        private const int Cow = 2;
        private const int AnimalCount = 3;

        private const float FrameSeconds = 1f / 60f;
        private const float ShortSeconds = 0.4f;

        // 기쁨이 끝나 발이 땅에 닿기까지 넉넉한 시간 (초).
        private const float LongEnoughToLand = 1.2f;
        private const float Tolerance = 0.0005f;

        // 동반의 먹은 하트가 머무는 시간 (초) 과 그 오차.
        private const float CompanionHeartSeconds = 2.5f;
        private const float TimeTolerance = 0.1f;

        // 꺾쇠의 가장 짧은 변 (칸) 과 뷰포트의 오차.
        private const float MinMarkSide = 0.8f;
        private const float ViewportTolerance = 0.005f;

        private const string FarmRegionId = "Farm";
        private const string BowlIconName = "SPR_Action_Bowl";
        private const string HeartIconName = "SPR_Action_Heart";
        private const string CaptureFilePrefix = "s22b-";
        private const string PngExtension = ".png";

        // Farm 의 풀밭과 맨 윗줄 (동반은 서쪽에 놓인다), Village 의 야생의 참새의 칸과 그 왼쪽 칸.
        private readonly Vector2Int _farmCat = new Vector2Int(6, 8);
        private readonly Vector2Int _farmTopRow = new Vector2Int(4, 15);
        private readonly Vector2Int _wildSparrow = new Vector2Int(29, 15);
        private readonly Vector2Int _besideWildSparrow = new Vector2Int(28, 15);

        // 집: 친구 셋이 앉는 칸, 그 곁의 고양이의 칸.
        private readonly Vector2Int _firstSpot = new Vector2Int(7, 1);
        private readonly Vector2Int _secondSpot = new Vector2Int(6, 1);
        private readonly Vector2Int _thirdSpot = new Vector2Int(7, 3);
        private readonly Vector2Int _besideFirstSpots = new Vector2Int(6, 2);
        private readonly Vector2Int _besideThirdSpot = new Vector2Int(6, 3);

        private readonly Vector2Int _villageStart = new Vector2Int(7, 2);

        // 목장: 스폰, 소 (17, 9) 의 양옆, 두 닭의 사이.
        private readonly Vector2Int _ranchSpawn = new Vector2Int(1, 7);
        private readonly Vector2Int _leftOfCow = new Vector2Int(16, 9);
        private readonly Vector2Int _rightOfCow = new Vector2Int(18, 9);
        private readonly Vector2Int _betweenChickens = new Vector2Int(6, 10);

        [TearDown]
        public void TearDownFrameTime()
        {
            Time.captureDeltaTime = 0f;
        }

        // ---- 먹은 하트 ----

        [UnityTest]
        public IEnumerator FedHeart_OfTheCompanion_WaitsForThePop_ThenGoesAwaySoon_AndStaysAway()
        {
            yield return LoadSparrow(FarmRegionId, _farmCat, SecondDay, PlayModeTestHelpers.CloverItemId, true);
            Pet sparrow = PetOf(PlayModeTestHelpers.SparrowPetId);
            SelectItem(PlayModeTestHelpers.CloverItemId);
            Assert.IsTrue(FaceCell(CellOfSparrow()), "동반을 볼 자리가 없다");
            HeartPops hearts = Object.FindAnyObjectByType<HeartPops>();

            // 먹이와 이어진 쓰다듬기: 떠오르는 하트가 하나라도 있는 동안은 머무는 하트를 켜지 않는다 (머리 위에서 겹친다).
            Assert.IsTrue(Act(), "먹이의 동작이 거절됐다");
            Assert.IsTrue(Pets.IsFollowing, "전제: 동반이다");
            yield return null;
            Act();
            Assert.Greater(hearts.ActiveCount, 0, "전제: 쓰다듬은 하트가 떠오른다");
            float poppedAt = Time.time;
            while (sparrow.BadgeSprite == null)
            {
                yield return null;
                Assert.Less(Time.time - poppedAt, Feel().HeartSeconds + TimeTolerance, "떠오르는 하트가 사라졌는데 먹은 하트가 없다");
            }

            // 켜진 때에는 떠오르던 것이 다 옅어졌다 (마지막 프레임의 앞뒤 한둘은 두 컴포넌트의 순서다).
            float shownAt = Time.time;
            Assert.AreSame(PetData.FedBadge, sparrow.BadgeSprite);
            yield return null;
            yield return null;
            Assert.AreEqual(0, hearts.ActiveCount, "하트가 떠오르는 동안 먹은 하트가 켜졌다");

            // 잠깐 뒤에 꺼지고, 다시 켜지지 않는다 (곁에 붙어 다니는 것의 머리에 하루 내내 떠 있지 않다).
            while (sparrow.BadgeSprite != null)
            {
                yield return null;
                Assert.Less(Time.time - shownAt, CompanionHeartSeconds + TimeTolerance, "동반의 먹은 하트가 남아 있다");
            }

            Assert.AreEqual(CompanionHeartSeconds, Time.time - shownAt, TimeTolerance, "동반의 먹은 하트가 머문 시간");
            Act();
            yield return WaitSeconds(Feel().HeartSeconds + ShortSeconds);
            Assert.IsNull(sparrow.BadgeSprite, "쓰다듬었더니 꺼진 먹은 하트가 다시 켜졌다");
        }

        [UnityTest]
        public IEnumerator FedHeart_OfAFriendAtHome_StaysAllDay()
        {
            yield return LoadSparrow(PlayModeTestHelpers.HomeRegionId, _besideFirstSpots, SecondDay, PlayModeTestHelpers.CloverItemId, false);
            yield return FeedAndAssertHeartStays(_firstSpot);

            // 집에 두면 동반이던 것도 하트를 되찾는다 (오늘 먹인 친구가 누구인지 집에서 한눈에 보인다).
            Time.captureDeltaTime = 0f;
            yield return LoadSparrow(PlayModeTestHelpers.HomeRegionId, _besideFirstSpots, ThirdDay, PlayModeTestHelpers.CloverItemId, true);
            Pet sparrow = PetOf(PlayModeTestHelpers.SparrowPetId);
            Assert.IsNull(sparrow.BadgeSprite, "먹인 지 오래된 동반의 머리에 하트가 있다");
            Assert.IsTrue(FaceCell(CellOfSparrow()), "동반을 볼 자리가 없다");
            yield return null;
            Assert.AreEqual(ActionDetail.KeepHome, Pets.GetDetailAt(CellOfSparrow(), out _), "전제: 빈손의 누름은 집에 두기다");
            Assert.IsTrue(Act(), "집에 두기가 거절됐다");
            Assert.AreEqual(string.Empty, Pets.CompanionId, "전제: 집에 두었다");
            Assert.AreSame(PetData.FedBadge, sparrow.BadgeSprite, "집에 둔, 오늘 먹인 친구의 하트가 없다");
        }

        [UnityTest]
        public IEnumerator FedHeart_OfAWildPet_StaysAllDay()
        {
            yield return LoadPets(
                false, PlayModeTestHelpers.VillageRegionId, _besideWildSparrow, FourthDay, Food(PlayModeTestHelpers.CloverItemId), null);
            Time.captureDeltaTime = FrameSeconds;
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _wildSparrow);
            yield return FeedAndAssertHeartStays(_wildSparrow);
        }

        [UnityTest]
        public IEnumerator FedMarks_EveryFrame_DoNotAllocate_AlsoWhenTheHeartTurnsOnAndOff()
        {
            yield return LoadSparrow(FarmRegionId, _farmCat, SecondDay, PlayModeTestHelpers.CloverItemId, true);
            Pet sparrow = PetOf(PlayModeTestHelpers.SparrowPetId);
            SelectItem(PlayModeTestHelpers.CloverItemId);
            Assert.IsTrue(FaceCell(CellOfSparrow()), "동반을 볼 자리가 없다");
            Assert.IsTrue(Act(), "먹이의 동작이 거절됐다");
            Pets.Advance(FrameSeconds);

            float untilOn = Feel().HeartSeconds;
            TestDelegate turnOn = () => Pets.Advance(untilOn);
            Assert.That(turnOn, Is.Not.AllocatingGCMemory(), "먹은 하트가 켜지는 프레임");
            Assert.AreSame(PetData.FedBadge, sparrow.BadgeSprite, "전제: 잰 프레임에 켜졌다");
            TestDelegate turnOff = () => Pets.Advance(CompanionHeartSeconds);
            Assert.That(turnOff, Is.Not.AllocatingGCMemory(), "먹은 하트가 꺼지는 프레임");
            Assert.IsNull(sparrow.BadgeSprite, "전제: 잰 프레임에 꺼졌다");
        }

        // ---- 머리의 자리 ----

        [UnityTest]
        public IEnumerator Heart_OfTheCow_SitsOverItsHeadOnWhicheverSideItLooks()
        {
            yield return LoadRanchFlowing(SecondDay);
            Animal cow = AnimalObject(Cow);
            float offset = RanchData.GetAnimal(Cow).HeadOffset;
            Assert.Greater(offset, 0.1f, "전제: 소의 머리는 몸의 가운데에서 벗어나 있다");
            Transform heart = cow.Picture.transform.Find("Heart");
            float center = cow.transform.position.x;

            foreach (Vector2Int side in new[] { _leftOfCow, _rightOfCow })
            {
                bool isLeft = side == _leftOfCow;
                StandFacing(side, isLeft ? Vector2Int.right : Vector2Int.left);
                cow.TurnToward(Player.transform.position);
                Assert.AreEqual(isLeft, cow.Body.Animator.IsFacingLeft, "전제: 소가 고양이를 본다");

                // 돌아본 그 호출 안에서 옮겨진다 (한 프레임 동안 엉덩이 위에 뜨지 않는다).
                float expected = isLeft ? -offset : offset;
                Assert.AreEqual(expected, cow.PictureFrame.TransformPoint(heart.localPosition).x - center, Tolerance, "하트의 가로 자리");
            }

            StandFacing(_leftOfCow, Vector2Int.right);
            yield return null;
            yield return null;
            Act();
            yield return WaitSeconds(LongEnoughToLand);
            Assert.IsTrue(cow.IsHeartShown, "전제: 돌본 소의 하트가 떠 있다");
            Capture("cow-left");
            StandFacing(_rightOfCow, Vector2Int.left);
            yield return null;
            Act();
            yield return WaitSeconds(LongEnoughToLand);
            Capture("cow-right");
        }

        // ---- 동작 버튼 ----

        [UnityTest]
        public IEnumerator Button_WildPetFedWithTheLastFood_DoesNotAskForMore()
        {
            string lastClover = PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CloverItemId, 1));
            yield return LoadPets(false, PlayModeTestHelpers.VillageRegionId, _besideWildSparrow, FourthDay, lastClover, null);
            Time.captureDeltaTime = FrameSeconds;
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _wildSparrow);
            SelectItem(PlayModeTestHelpers.CloverItemId);
            Assert.IsTrue(FaceCell(_wildSparrow), "참새를 볼 자리가 없다");
            Assert.IsTrue(Act(), "먹이의 동작이 거절됐다");
            Assert.IsNull(Bag.SelectedItem, "전제: 마지막 먹이를 줘 빈손이다");
            ActionPadButton button = Object.FindAnyObjectByType<ActionPadButton>();
            yield return null;
            yield return null;

            // 머리 위의 하트가 "오늘은 됐다" 고 하는데 버튼이 밥그릇을 내밀지 않는다.
            Assert.AreEqual(ActionKind.Pet, Player.Offer.Kind, "전제: 참새가 대상이다");
            Assert.AreEqual(ActionDetail.None, button.ShownDetail);
            Assert.IsFalse(button.IsItemBadgeShown, "오늘 먹인 야생의 것인데 빈 밥그릇이 있다");
            Act();
            Assert.AreEqual(PetAlreadyFedText, Notice.Text, "오늘 먹였는데 배고프다고 한다");
        }

        [UnityTest]
        public IEnumerator Button_HungryOrSulkingWithoutFood_ShowsTheEmptyBowl_NotFoodFadesTheHeart()
        {
            // 야생의 참새 앞에 빈손으로: 누르면 "배고파 보여요" 다. 버튼이 먼저 빈 밥그릇으로 말한다.
            yield return LoadPets(
                false, PlayModeTestHelpers.VillageRegionId, _besideWildSparrow, FourthDay, BagWith(PlayModeTestHelpers.MinnowItemId), null);
            Time.captureDeltaTime = FrameSeconds;
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _wildSparrow);
            StandFacing(_besideWildSparrow, Vector2Int.right);
            ActionPadButton button = Object.FindAnyObjectByType<ActionPadButton>();
            yield return null;
            yield return null;
            AssertBowl(button, "배고픈 야생의 것");
            Capture("button-hungry");

            // 먹지 않는 것을 들면: 딱지가 없고 하트가 옅다.
            SelectItem(PlayModeTestHelpers.MinnowItemId);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionDetail.NotFood, button.ShownDetail);
            Assert.IsFalse(button.IsItemBadgeShown, "먹지 않는 것을 들었는데 딱지가 있다");
            Assert.IsTrue(button.IsSoftShown, "먹지 않는 것을 들었는데 하트가 옅지 않다");
            Assert.AreEqual(HeartIconName, button.ShownIcon.name);
            float soft = button.ShownIconColor.a;
            Capture("button-notfood");

            // 먹는 것을 들면 그 아이템의 딱지와 또렷한 하트다.
            SelectItem(PlayModeTestHelpers.CloverItemId);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionDetail.Feed, button.ShownDetail);
            Assert.AreNotEqual(BowlIconName, button.ItemBadgeIcon.name, "먹이를 들었는데 빈 밥그릇이 남았다");
            Assert.IsFalse(button.IsSoftShown);
            Assert.Greater(button.ShownIconColor.a, soft, "먹는 것의 하트가 먹지 않는 것보다 또렷하지 않다");

            // 시무룩한 집의 친구 앞에 빈손으로: 같은 밥그릇이다.
            Time.captureDeltaTime = 0f;
            yield return LoadSparrow(PlayModeTestHelpers.HomeRegionId, _besideFirstSpots, FirstDay, PlayModeTestHelpers.CloverItemId, false);
            Assert.IsTrue(Pets.IsSulky(PlayModeTestHelpers.SparrowPetId), "전제: 시무룩하다");
            Assert.IsTrue(FaceCell(_firstSpot), "친구를 볼 자리가 없다");
            button = Object.FindAnyObjectByType<ActionPadButton>();
            yield return null;
            yield return null;
            AssertBowl(button, "시무룩한 친구");
            Capture("button-sulky");
        }

        // ---- 꺾쇠와 카메라 ----

        [UnityTest]
        public IEnumerator Mark_AroundASmallPet_KeepsItsCornersApart()
        {
            yield return LoadSparrow(FarmRegionId, _farmCat, SecondDay, PlayModeTestHelpers.CloverItemId, true);
            Assert.IsTrue(FaceCell(CellOfSparrow()), "동반을 볼 자리가 없다");
            ActionTargetMark mark = Object.FindAnyObjectByType<ActionTargetMark>();
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Pet, Player.Offer.Kind, "전제: 동반이 대상이다");
            Assert.Less(mark.Area.width, MinMarkSide * 0.75f, "전제: 참새는 작다");
            Assert.GreaterOrEqual(mark.Outline.width, MinMarkSide - Tolerance, "꺾쇠의 폭");
            Assert.GreaterOrEqual(mark.Outline.height, MinMarkSide - Tolerance, "꺾쇠의 높이");
            Assert.Less((mark.Outline.center - mark.Area.center).magnitude, Tolerance, "벌린 꺾쇠의 가운데가 대상에서 벗어났다");
        }

        [UnityTest]
        public IEnumerator Camera_AtTheTopOfARegion_KeepsTheFoodBubbleBelowTheHudBand()
        {
            // 지역의 가장 높은 걸을 수 있는 줄. 꺾쇠는 띠 아래에 들지만 말풍선은 카메라를 더 올려야 든다.
            yield return LoadSparrow(FarmRegionId, _farmTopRow, SecondDay, PlayModeTestHelpers.CloverItemId, true);
            Assert.AreEqual(_farmTopRow.y, CellOfSparrow().y, "전제: 동반도 맨 윗줄에 있다");
            SelectItem(PlayModeTestHelpers.CloverItemId);
            Assert.IsTrue(FaceCell(CellOfSparrow()), "동반을 볼 자리가 없다");
            PetFoodBubble bubble = Object.FindAnyObjectByType<PetFoodBubble>();
            yield return PlayModeTestHelpers.WaitUntil(() => bubble.IsVisible, "말풍선이 뜸");
            yield return WaitSeconds(ShortSeconds);
            CameraFollow follow = Object.FindAnyObjectByType<CameraFollow>();
            follow.SnapToTarget();

            ControlSettings controls = PlayModeTestHelpers.FindLoadedAsset<ControlSettings>();
            Bounds balloon = bubble.Bubble.bounds;
            float top = follow.GetComponent<Camera>().WorldToViewportPoint(new Vector3(balloon.center.x, balloon.max.y, 0f)).y;
            Assert.LessOrEqual(top, 1f - controls.CameraTopBand + ViewportTolerance, "말풍선이 위 HUD 띠 밑에 들어갔다: 펫의 칸 " + CellOfSparrow());
            Assert.AreEqual(bubble.Top, balloon.max.y, 0.01f, "카메라가 아는 말풍선의 윗변이 그림과 다르다");
            Capture("bubble-top");
        }

        // ---- 사람과 리뷰어가 보는 화면 (CATVILLAGE_CAPTURE_DIR 가 있을 때만) ----

        [UnityTest]
        public IEnumerator Capture_HomeThreeFriends_HoldingFood()
        {
            RequireCapture();

            // Sparrow 는 오늘 먹였고, Squirrel 은 어제 먹였고, Otter 는 그저께 먹여 시무룩하다.
            string pets = PlayModeTestHelpers.PetsJson(
                null,
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, Bond, ThirdDay),
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SquirrelPetId, Bond, SecondDay),
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.OtterPetId, Bond, FirstDay));
            string bag = PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.AcornItemId, FoodCount),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, FoodCount));
            yield return LoadPets(false, PlayModeTestHelpers.HomeRegionId, _besideFirstSpots, ThirdDay, bag, pets);
            Time.captureDeltaTime = FrameSeconds;
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
            AssertPetAt(PlayModeTestHelpers.SquirrelPetId, _secondSpot);
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _thirdSpot);
            PetFoodBubble bubble = Object.FindAnyObjectByType<PetFoodBubble>();

            SelectItem(PlayModeTestHelpers.AcornItemId);
            StandFacing(_besideFirstSpots, Vector2Int.down);
            yield return PlayModeTestHelpers.WaitUntil(() => bubble.IsVisible, "다람쥐의 말풍선이 뜸");
            yield return WaitSeconds(ShortSeconds);
            Capture("home-acorn");
            SelectItem(PlayModeTestHelpers.MinnowItemId);
            StandFacing(_besideThirdSpot, Vector2Int.right);
            yield return PlayModeTestHelpers.WaitUntil(() => bubble.IsVisible, "수달의 말풍선이 뜸");
            yield return WaitSeconds(ShortSeconds);
            Capture("home-minnow");
        }

        [UnityTest]
        public IEnumerator Capture_WinterRanch_ChickensAndCowOnSnow()
        {
            RequireCapture();
            yield return LoadRanchFlowing(PlayModeTestHelpers.FirstWinterDay);
            for (int i = 0; i < AnimalCount; i++)
            {
                Ranch.Tend(i);
            }

            StandFacing(_betweenChickens, Vector2Int.left);
            yield return WaitSeconds(LongEnoughToLand);
            Capture("winter-chickens");
            StandFacing(_rightOfCow, Vector2Int.left);
            yield return WaitSeconds(LongEnoughToLand);
            Object.FindAnyObjectByType<CameraFollow>().SnapToTarget();
            Capture("winter-cow");
        }

        [UnityTest]
        public IEnumerator Capture_CloverAndMushroom_OnTheGround()
        {
            RequireCapture();
            yield return LoadWild(false, PlayModeTestHelpers.VillageRegionId, _villageStart, FirstDay, SeededMinute, null);
            foreach (string itemId in new[] { PlayModeTestHelpers.CloverItemId, PlayModeTestHelpers.MushroomItemId })
            {
                Vector2Int cell = default;
                bool isFound = false;
                for (int day = FirstDay; !isFound && day < PlayModeTestHelpers.FirstWinterDay; day++)
                {
                    Cycle.SetTime(day, SeededMinute);
                    for (int i = 0; !isFound && i < Wilds.ForageSpotCount; i++)
                    {
                        cell = Wilds.GetForageCell(i);
                        ItemDefinition item = Forage.GetItemAt(cell);
                        isFound = item != null && item.Id == itemId;
                    }
                }

                Assert.IsTrue(isFound, "그 채집물이 난 날이 없다: " + itemId);
                StandFacing(cell + Vector2Int.left, Vector2Int.right);
                Object.FindAnyObjectByType<CameraFollow>().SnapToTarget();
                yield return WaitSeconds(ShortSeconds);
                Capture("forage-" + itemId);
            }
        }

        [UnityTest]
        public IEnumerator Capture_FoodBubble_EveryFood()
        {
            RequireCapture();
            yield return CaptureFoods(PlayModeTestHelpers.SparrowPetId, "Dandelion", "Clover", "Berry", "Pinecone");
            yield return CaptureFoods(PlayModeTestHelpers.SquirrelPetId, "Acorn", "Mushroom", "Carrot");
            yield return CaptureFoods(PlayModeTestHelpers.OtterPetId, "Minnow", "Carp", "Catfish", "Trout", "Smelt");
        }

        private IEnumerator CaptureFoods(string petId, params string[] foodIds)
        {
            foreach (string foodId in foodIds)
            {
                Time.captureDeltaTime = 0f;
                yield return LoadPets(
                    false, FarmRegionId, _farmCat, ThirdDay, Food(foodId),
                    PlayModeTestHelpers.PetsJson(petId, PlayModeTestHelpers.FriendJson(petId, Bond, SecondDay)));
                Time.captureDeltaTime = FrameSeconds;
                SelectItem(foodId);
                Assert.IsTrue(Pets.TryGetCell(petId, out Vector2Int cell) && FaceCell(cell), "동반을 볼 자리가 없다");
                PetFoodBubble bubble = Object.FindAnyObjectByType<PetFoodBubble>();
                yield return PlayModeTestHelpers.WaitUntil(() => bubble.IsVisible, "말풍선이 뜸: " + foodId);
                yield return WaitSeconds(ShortSeconds);
                Capture("food-" + petId + "-" + foodId);
            }
        }

        // 그 칸의 참새에게 먹이를 주고, 동반의 하트가 꺼질 시간이 지나도 하트가 남는지 본다.
        private IEnumerator FeedAndAssertHeartStays(Vector2Int cell)
        {
            Pet sparrow = PetOf(PlayModeTestHelpers.SparrowPetId);
            SelectItem(PlayModeTestHelpers.CloverItemId);
            Assert.IsTrue(FaceCell(cell), "참새를 볼 자리가 없다");
            Assert.IsTrue(Act(), "먹이의 동작이 거절됐다");
            Assert.AreEqual(string.Empty, Pets.CompanionId, "전제: 동반이 아니다");
            yield return WaitSeconds(Feel().HeartSeconds + ShortSeconds);
            Assert.AreSame(PetData.FedBadge, sparrow.BadgeSprite, "먹은 하트가 켜지지 않았다: " + cell);
            yield return WaitSeconds(CompanionHeartSeconds + ShortSeconds);
            Assert.AreSame(PetData.FedBadge, sparrow.BadgeSprite, "동반이 아닌데 먹은 하트가 꺼졌다: " + cell);
            Capture("fed-" + World.CurrentRegion.Id);
        }

        private static void AssertBowl(ActionPadButton button, string what)
        {
            Assert.AreEqual(ActionDetail.WantsFood, button.ShownDetail, what);
            Assert.IsTrue(button.IsItemBadgeShown, "빈 밥그릇의 딱지가 없다: " + what);
            Assert.AreEqual(BowlIconName, button.ItemBadgeIcon.name, what);
            Assert.AreEqual(HeartIconName, button.ShownIcon.name, what);
            Assert.IsFalse(button.IsSoftShown, "하트가 옅다: " + what);
        }

        // 친구 참새 하나 (날 3) 와 빈손. isCompanion 이면 함께 다닌다.
        private IEnumerator LoadSparrow(string regionId, Vector2Int cell, int fedDay, string foodId, bool isCompanion)
        {
            Time.captureDeltaTime = 0f;
            string pets = PlayModeTestHelpers.PetsJson(
                isCompanion ? PlayModeTestHelpers.SparrowPetId : null, PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, Bond, fedDay));
            yield return LoadPets(false, regionId, cell, ThirdDay, Food(foodId), pets);
            Time.captureDeltaTime = FrameSeconds;
            yield return null;
        }

        private IEnumerator LoadRanchFlowing(int day)
        {
            Time.captureDeltaTime = 0f;
            yield return LoadRanch(false, _ranchSpawn, day, null, null);
            Time.captureDeltaTime = FrameSeconds;
            yield return null;
            yield return null;
        }

        private static string Food(string itemId)
        {
            return PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(itemId, FoodCount));
        }

        // 참새의 먹이 (Clover) 와 그 아이템 하나씩.
        private static string BagWith(string itemId)
        {
            return PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CloverItemId, FoodCount), PlayModeTestHelpers.SlotJson(itemId, 1));
        }

        private Vector2Int CellOfSparrow()
        {
            Assert.IsTrue(Pets.TryGetCell(PlayModeTestHelpers.SparrowPetId, out Vector2Int cell), "참새가 놓여 있지 않다");
            return cell;
        }

        private Pet PetOf(string petId)
        {
            return PetObject(Pets.IndexOf(petId));
        }

        private static CreatureFeelSettings Feel()
        {
            return PlayModeTestHelpers.FindLoadedAsset<CreatureFeelSettings>();
        }

        private static IEnumerator WaitSeconds(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end)
            {
                yield return null;
            }
        }

        private static void RequireCapture()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable)))
            {
                Assert.Ignore("캡처 폴더가 없다 (" + PlayModeTestHelpers.CaptureDirectoryVariable + ")");
            }
        }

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
