using System;
using System.Collections;
using System.IO;
using System.Reflection;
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
    /// 함께 다니는 애완동물과 동작 버튼 (M10d R1): 동반은 늘 곁(이웃 칸)에 있어 이웃 물러서기로 고르면 버튼을 독차지한다.
    /// 그래서 동반은 마주 보거나 발밑일 때만 쓰다듬기이고, 곁에 있는 동안 요리를 들면 먹기, 수확물을 들거나 빈손이면 쓰다듬기가 아니다.
    /// M11b S15 "멈추면 대상": 멈춘 직후는 위와 같고, 멈춰 서서 아무 제안 없이 ControlSettings.CompanionOfferSeconds 가 지나면 곁의 동반이 맨 마지막 대상이 된다.
    /// 앞의 셋은 [정지] 라 시간이 흐르지 않는다 (멈춘 직후 = M10d R1 그대로). 나머지는 프레임을 1/60 초로 고정해 흘린다.
    /// 실제 씬에서 동반을 놓고(저장의 동반) 플레이어의 제안을 읽는다. 순수 규칙은 EditMode ActionPickerTests 가 본다.
    /// </summary>
    public sealed class CompanionOfferTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string CatnipItemId = "Catnip";
        private const int ThirdDay = 3;
        private const int SecondDay = 2;
        private const int Bond = 6;
        private const int OneItem = 1;
        private const int FoodCount = 3;

        // 프레임의 길이, 기다림(0.5 초)보다 짧은 시간과 넉넉히 넘는 시간, 연달아 누르는 사이 (초당 다섯 번 꼴).
        private const float FrameSeconds = 1f / 60f;
        private const float ShortSeconds = 0.4f;
        private const float LongSeconds = 1.2f;
        private const float TapGapSeconds = 0.15f;
        private const int MashTaps = 8;
        private const int ShortSteps = 5;
        private const float ShortStepSeconds = 0.1f;

        // 한 번 재는 프레임의 어긋남 (걷기가 끝난 다음 프레임부터 세고, 다 찬 다음 프레임에 올라온다).
        private const float FrameSlack = FrameSeconds * 4f;

        private const string KeepHomeIconName = "SPR_Action_Home";

        private const string CaptureFilePrefix = "s15-";
        private const string PngExtension = ".png";

        // Farm 의 (6, 8) 에 서면 동반은 서쪽 (5, 8) 에 놓인다 (PetFollowTests 와 같다). 오른쪽(7, 8)은 빈 풀밭이다.
        private readonly Vector2Int _catCell = new Vector2Int(6, 8);
        private readonly Vector2Int _companionCell = new Vector2Int(5, 8);

        // 큰길(y 8)을 동쪽으로 걸어가 서는 칸과, 흙 바로 왼쪽 칸 (오른쪽을 보면 앞이 흙이다).
        private readonly Vector2Int _walkEnd = new Vector2Int(9, 8);
        private readonly Vector2Int _besideSoil = new Vector2Int(4, 11);
        private readonly Vector2Int _soil = new Vector2Int(5, 11);

        // Village 의 채집 자리와 그 옆, 동반이 채집 자리가 아니라 등 뒤에 서도록 걸어오기 시작하는 칸. 집의 가운데. Farm 에서 Village 로 가는 포털. 목장의 길 위.
        private readonly Vector2Int _spot = new Vector2Int(2, 19);
        private readonly Vector2Int _besideSpot = new Vector2Int(3, 19);
        private readonly Vector2Int _towardSpot = new Vector2Int(5, 19);
        private readonly Vector2Int _homeCenter = new Vector2Int(4, 3);
        private readonly Vector2Int _villagePortal = new Vector2Int(0, 8);
        private readonly Vector2Int _nearPortal = new Vector2Int(3, 8);
        private readonly Vector2Int _ranchPath = new Vector2Int(5, 7);

        [TearDown]
        public void TearDownFrameTime()
        {
            Time.captureDeltaTime = 0f;
        }

        [UnityTest]
        public IEnumerator CompanionBeside_HoldingDish_OffersEat()
        {
            yield return LoadWithCompanion(
                PlayModeTestHelpers.InventoryJson(0, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.FishSkewerItemId, OneItem)));
            yield return Face(Vector2Int.right);
            Assert.AreEqual(ActionKind.Eat, Player.Offer.Kind, "곁에 동반이 있어도 요리를 들면 먹기다: " + Player.Offer.Kind + " " + Player.Offer.Cell);
        }

        [UnityTest]
        public IEnumerator CompanionBeside_HoldingCrop_DoesNotOfferPet()
        {
            yield return LoadWithCompanion(PlayModeTestHelpers.InventoryJson(0, PlayModeTestHelpers.SlotJson(CatnipItemId, OneItem)));
            yield return Face(Vector2Int.right);
            Assert.AreNotEqual(ActionKind.Pet, Player.Offer.Kind, "등 뒤·곁의 동반이 수확물을 든 버튼을 차지했다");
        }

        [UnityTest]
        public IEnumerator CompanionBeside_EmptyHanded_OffersNothing_FacingIt_OffersPet()
        {
            yield return LoadWithCompanion(PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection));
            yield return Face(Vector2Int.right);
            Assert.IsFalse(Player.Offer.HasAction, "빈손에 곁의 동반만 있는데 할 일이 있다: " + Player.Offer.Kind + " " + Player.Offer.Cell);

            yield return Face(Vector2Int.left);
            Assert.AreEqual(ActionKind.Pet, Player.Offer.Kind, "동반을 마주 보면 쓰다듬기다");
            Assert.AreEqual(_companionCell, Player.Offer.Cell, "마주 본 동반의 칸");
        }

        [UnityTest]
        public IEnumerator Stopped_HalfSecondWithNothingElse_OffersCompanionBehind_OnePressFeeds()
        {
            // 기준 6: 걷다 멈춘다 → 0.5 초 뒤 등 뒤의 동반이 대상이다. 먹이 고르기 1 + 동작 1 = 2 누름, 방향 맞추기 0.
            yield return LoadFlowing(FarmRegionId, _catCell, FoodBag());
            yield return WalkToCell(_walkEnd, until: () => PlayerCell.x >= _walkEnd.x);
            Assert.AreEqual(ActionKind.None, Player.Offer.Kind, "걷는 동안 제안이 있다");
            Capture("farm-1-walking");
            ReleaseStick();
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "섬");
            float stopped = Time.time;
            Assert.IsFalse(Player.Offer.HasAction, "멈춘 직후에 제안이 있다");
            Capture("farm-2-just-stopped");
            while (!Player.Offer.HasAction)
            {
                yield return null;
                Assert.Less(Time.time - stopped, LongSeconds, "멈춰 섰는데 동반이 대상이 되지 않았다");
            }

            float waited = Time.time - stopped;
            Assert.AreEqual(Controls().CompanionOfferSeconds, waited, FrameSlack, "기다린 시간");
            TestContext.Out.WriteLine("멈춘 뒤 " + waited.ToString("F3") + " 초에 올라왔다");
            AssertOffersCompanion("0.5 초 뒤");
            Assert.AreEqual(Vector2Int.right, Player.Facing, "방향은 걷던 그대로다");

            // 표시가 펫의 그림을 감싸고 펫이 고양이(오른쪽)를 본다.
            yield return null;
            ActionTargetMark mark = Object.FindAnyObjectByType<ActionTargetMark>();
            Pet sparrow = PetObject(Pets.IndexOf(PlayModeTestHelpers.SparrowPetId));
            SpriteRenderer picture = sparrow.Picture;

            // 표시는 쉬는 자세의 범위를 감싼다 (그림의 틀에서 잰다): 펫이 숨 쉬고 고개를 들어도 꺾쇠는 흔들리지 않는다.
            Assert.IsTrue(World.CurrentRegion.TryGetPictureArea(picture, sparrow.PictureFrame, out Rect area));
            Assert.IsTrue(mark.IsVisible, "표시가 없다");
            Assert.Less((area.center - mark.Area.center).magnitude, FrameSlack, "표시가 펫에 있지 않다");
            Assert.IsFalse(picture.flipX, "펫이 고양이(오른쪽)를 보지 않는다");

            // 멈춰서 뜬 제안은 보통 제안보다 옅다 (S18, ux3): 꺾쇠도 버튼의 그림도. 빈손의 하트는 아이템을 쓰지 않아 딱지가 없다.
            ActionPadButton button = Object.FindAnyObjectByType<ActionPadButton>();
            Assert.IsTrue(Player.Offer.IsSoft);
            Assert.IsTrue(mark.IsSoft, "멈춰서 뜬 동반의 꺾쇠가 옅지 않다");
            Assert.IsTrue(button.IsSoftShown, "멈춰서 뜬 동반의 하트가 옅지 않다");
            Assert.Less(button.ShownIconColor.a, 1f, "옅은 그림의 비침");
            Assert.AreEqual(ActionDetail.None, button.ShownDetail);
            Assert.IsFalse(button.IsItemBadgeShown, "빈손인데 아이템의 딱지가 있다");
            Capture("farm-3-offered");

            int acts = Player.ActCount;
            SelectItem(PlayModeTestHelpers.CloverItemId);
            yield return null;
            AssertOffersCompanion("먹이를 들어도");

            // 펼쳤다 접힌 핫바의 사각형이 카메라에 알려진 뒤에 찍는다.
            yield return null;

            // 먹이를 들면 그 누름은 먹이 주기다: 하트 곁에 먹일 아이템의 그림이 붙는다 (누르기 전에 무엇이 나가는지 보인다).
            ItemCatalog catalog = PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>();
            Assert.IsTrue(catalog.TryGetItem(PlayModeTestHelpers.CloverItemId, out ItemDefinition clover));
            Assert.AreEqual(ActionDetail.Feed, button.ShownDetail, "먹이를 들었는데 버튼이 먹이 주기가 아니다");
            Assert.IsTrue(button.IsItemBadgeShown, "먹일 아이템의 딱지가 없다");
            Assert.AreEqual(clover.Icon, button.ItemBadgeIcon);
            Assert.IsTrue(button.IsSoftShown, "먹이를 들었더니 옅은 제안이 진해졌다");
            Capture("farm-4-holding-food");
            yield return Tap();
            Assert.AreEqual(FoodCount - 1, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "먹이가 하나 줄지 않았다");
            Assert.AreEqual(ThirdDay, Pets.GetLastFedDay(PlayModeTestHelpers.SparrowPetId), "오늘 먹인 것이 아니다");
            Assert.AreEqual(acts + 1, Player.ActCount, "동작은 한 번이다");
            AssertOffersCompanion("먹인 뒤에도 (표시가 깜빡이지 않는다)");
            yield return null;
            Assert.AreEqual(ActionDetail.None, button.ShownDetail, "오늘 먹였는데 버튼이 아직 먹이 주기다");
            Assert.IsFalse(button.IsItemBadgeShown, "오늘 먹였는데 딱지가 남았다");
            Capture("farm-5-fed");
        }

        [UnityTest]
        public IEnumerator Offered_CompanionOnTheRight_TurnsToTheCat()
        {
            // 왼쪽으로 걷다 멈추면 펫은 오른쪽에서 왼쪽을 본 채 선다. 그 자리에서 펫만 돌려세워 놓고, 올라온 뒤 다시 고양이를 보는지 본다.
            yield return LoadFlowing(FarmRegionId, _walkEnd, FoodBag());
            yield return WalkToCell(_catCell);
            Pet sparrow = PetObject(Pets.IndexOf(PlayModeTestHelpers.SparrowPetId));
            SpriteRenderer picture = sparrow.Picture;
            yield return WaitSeconds(ShortSeconds);
            Assert.IsFalse(Player.Offer.HasAction, "전제: 아직 올라오지 않았다");

            // 볼 쪽은 애니메이터가 그림을 뒤집어 정한다 (M11c S21). 그림은 오른쪽을 보게 그렸다.
            sparrow.Body.Animator.SetFacingLeft(false);
            yield return null;
            Assert.IsFalse(picture.flipX, "전제: 선 펫은 스스로 돌지 않는다");
            yield return WaitSeconds(ShortSeconds);
            AssertOffersCompanion("멈춘 뒤");
            Assert.IsTrue(picture.flipX, "펫이 고양이(왼쪽)를 보지 않는다");
        }

        [UnityTest]
        public IEnumerator Offered_StartWalking_DropsAtOnce_AndShortStepsNeverShowIt()
        {
            yield return LoadFlowing(FarmRegionId, _catCell, FoodBag());
            yield return WaitSeconds(LongSeconds);
            AssertOffersCompanion("전제");

            HoldStick(Vector2.right);
            yield return PlayModeTestHelpers.WaitUntil(() => Mover.IsMoving, "걷기 시작");
            Assert.IsFalse(Player.Offer.HasAction, "걷기 시작한 프레임에 내려가지 않았다");

            // 짧게 끊어 걷는 동안에는 한 번도 올라오지 않는다 (깜빡임 없음).
            for (int i = 0; i < ShortSteps; i++)
            {
                HoldStick(Vector2.right);
                yield return AssertNothingOfferedFor(ShortStepSeconds, "끊어 걷는 중");
                ReleaseStick();
                yield return AssertNothingOfferedFor(ShortSeconds, "끊어 걷다 잠깐 섬");
            }

            yield return WaitSeconds(ShortSeconds);
            AssertOffersCompanion("다 멈춘 뒤");
        }

        [UnityTest]
        public IEnumerator Standing_WithDishOrSoilOrResident_KeepsThatOffer()
        {
            // 다른 일이 있으면 아무리 서 있어도 그 일이다.
            yield return LoadFlowing(
                FarmRegionId, _catCell,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.FishSkewerItemId, OneItem)));
            SelectItem(PlayModeTestHelpers.FishSkewerItemId);
            yield return WaitSeconds(LongSeconds);
            Assert.AreEqual(ActionKind.Eat, Player.Offer.Kind, "요리를 든 채면 먹기다");

            yield return LoadFlowing(FarmRegionId, _besideSoil, PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection));
            StandFacing(_besideSoil, Vector2Int.right);
            yield return WaitSeconds(LongSeconds);
            Assert.IsTrue(Pets.IsFollowing, "전제: 동반이 곁에 있다");
            Assert.AreEqual(ActionKind.Till, Player.Offer.Kind, "흙 앞이면 갈기다");
            Assert.AreEqual(_soil, Player.Offer.Cell);
            Capture("farm-6-beside-soil");

            // 돌아서서 흙이 앞에서 벗어나면 그때부터 0.5 초다.
            StandFacing(_besideSoil, Vector2Int.down);
            yield return AssertNothingOfferedFor(ShortSeconds, "흙에서 돌아선 직후");
            yield return WaitSeconds(ShortSeconds);
            AssertOffersCompanion("돌아선 뒤");
            StandFacing(_besideSoil, Vector2Int.right);
            yield return null;
            Assert.AreEqual(ActionKind.Till, Player.Offer.Kind, "다른 제안이 생겼는데 바로 내려가지 않았다");
        }

        [UnityTest]
        public IEnumerator Offered_ThenDishChosen_BecomesEatAtOnce()
        {
            // 이미 올라온 뒤에 요리를 들어도 먹기가 먼저다 (동반은 맨 마지막).
            yield return LoadFlowing(
                FarmRegionId, _catCell,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.FishSkewerItemId, OneItem)));
            yield return WaitSeconds(LongSeconds);
            AssertOffersCompanion("전제: 올라와 있다");
            SelectItem(PlayModeTestHelpers.FishSkewerItemId);
            yield return null;
            Assert.AreEqual(ActionKind.Eat, Player.Offer.Kind, "요리를 들었는데 바로 먹기로 바뀌지 않았다");
        }

        [UnityTest]
        public IEnumerator Held_WhileStandingWalkingOrWatering_NeverBecomesCompanion()
        {
            // 멈춘 직후부터 누르고 있는 동안.
            yield return LoadFlowing(FarmRegionId, _catCell, FoodBag());
            SelectItem(PlayModeTestHelpers.CloverItemId);
            HoldAct();
            yield return AssertNothingOfferedFor(LongSeconds, "누르고 서 있는 동안");
            ReleaseAct();
            yield return AssertNothingOfferedFor(ShortSeconds, "뗀 직후");

            // 꾹 눌러 걷기: 누른 채 걷다 멈춰 서 있는 동안.
            HoldAct();
            HoldStick(Vector2.right);
            yield return AssertNothingOfferedFor(ShortStepSeconds, "누른 채 걷는 동안");
            ReleaseStick();
            yield return AssertNothingOfferedFor(LongSeconds, "누른 채 멈춘 동안");
            ReleaseAct();
            Assert.AreEqual(FoodCount, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "먹이가 나갔다");

            // 다 기다린 바로 그 프레임에 누른 것: 보인 적이 없으니 누르는 동안 올라오지 않는다.
            yield return WaitSeconds(LongSeconds);
            AssertOffersCompanion("전제");
            StandFacing(_catCell, Vector2Int.down);
            HoldStick(Vector2.down);
            yield return PlayModeTestHelpers.WaitUntil(() => Mover.IsMoving, "걷기 시작");
            ReleaseStick();
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "섬");
            float stopped = Time.time;
            while (Time.time - stopped < Controls().CompanionOfferSeconds - FrameSlack)
            {
                yield return null;
            }

            // 다 차는 프레임의 앞뒤로 누르기 시작하는 때를 한 프레임씩 옮겨 본다.
            Assert.IsFalse(Player.Offer.HasAction, "전제: 아직이다");
            HoldAct();
            yield return AssertNothingOfferedFor(LongSeconds, "다 차기 직전에 누른 채");
            ReleaseAct();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Held_StartingOnEachFrameAroundReady_OnlyPressesWhatWasShown()
        {
            // 다 차는 프레임 둘레의 어느 프레임에 누르기 시작해도: 보인 뒤의 누름만 펫에게 가고, 보이기 전의 누름은 누르는 동안 펫이 되지 않는다.
            yield return LoadFlowing(FarmRegionId, _catCell, FoodBag());
            SelectItem(PlayModeTestHelpers.CloverItemId);
            int waitFrames = Mathf.RoundToInt(Controls().CompanionOfferSeconds / FrameSeconds);
            int fed = 0;
            int empty = 0;
            for (int offset = -4; offset <= 4; offset++)
            {
                HoldStick(Vector2.right);
                yield return PlayModeTestHelpers.WaitUntil(() => Mover.IsMoving, "걷기 시작");
                ReleaseStick();
                yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "섬");
                for (int i = 0; i < waitFrames + offset; i++)
                {
                    yield return null;
                }

                int acts = Player.ActCount;
                int refused = Player.RefusedCount;
                HoldAct();
                yield return PlayModeTestHelpers.WaitUntil(
                    () => Player.ActCount + Player.RefusedCount > acts + refused, "누름이 닿음");
                bool wentToPet = Player.ActCount > acts;
                Assert.AreEqual(wentToPet, Player.Offer.HasAction, "누른 순간의 일과 누르는 동안의 표시가 다르다 (" + offset + ")");
                yield return WaitSeconds(ShortSeconds);
                Assert.AreEqual(wentToPet, Player.Offer.HasAction, "누르는 동안 대상이 바뀌었다 (" + offset + ")");
                ReleaseAct();
                yield return null;
                fed += wentToPet ? 1 : 0;
                empty += wentToPet ? 0 : 1;
            }

            Assert.Greater(fed, 0, "전제: 보인 뒤에 누른 때가 있다");
            Assert.Greater(empty, 0, "전제: 보이기 전에 누른 때가 있다");
        }

        [UnityTest]
        public IEnumerator Watering_HeldThenReleased_WaitsFromTheStart()
        {
            // 연속 물 주기: 누르는 동안은 잠근 일 그대로이고, 물을 다 준 뒤에도 누르는 동안 펫이 되지 않는다.
            yield return LoadFlowing(
                FarmRegionId, _besideSoil, PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection),
                "farm", PlayModeTestHelpers.FarmJson(
                    0, PlayModeTestHelpers.PlotJson(FarmRegionId, _soil.x, _soil.y, CatnipItemId, 0, 0)));
            StandFacing(_besideSoil, Vector2Int.right);
            yield return null;
            Assert.AreEqual(ActionKind.Water, Player.Offer.Kind, "전제: 앞 칸은 물이다");
            HoldAct();
            float end = Time.time + LongSeconds;
            while (Time.time < end)
            {
                yield return null;
                Assert.AreEqual(ActionKind.Water, Player.Offer.Kind, "누르는 동안 물이 아니다");
            }

            Assert.IsTrue(Player.IsRepeating, "전제: 누른 채 반복이다");
            ReleaseAct();
            yield return null;
            yield return AssertNothingOfferedFor(ShortSeconds, "물을 다 주고 뗀 직후");
            yield return WaitSeconds(ShortSeconds);
            AssertOffersCompanion("손을 뗀 뒤");
        }

        [UnityTest]
        public IEnumerator Mashing_AfterTargetIsGone_NeverFeedsTheCompanion()
        {
            // 줍기: 첫 누름이 채집물을 줍고 대상이 사라진다. 그 뒤의 연달은 누름은 손에 든 먹이를 펫에게 주지 않는다.
            yield return LoadFlowing(PlayModeTestHelpers.VillageRegionId, _towardSpot, FoodBag());
            SelectItem(PlayModeTestHelpers.CloverItemId);
            yield return WalkToCell(_besideSpot);
            Assert.AreEqual(ActionKind.Forage, Player.Offer.Kind, "전제: 주울 것 옆이다");
            Assert.AreEqual(_spot, Player.Offer.Cell);
            yield return Tap();
            Assert.AreEqual(1, Forage.ForagedToday, "전제: 주웠다");
            int food = Bag.CountOf(PlayModeTestHelpers.CloverItemId);

            for (int i = 0; i < MashTaps; i++)
            {
                yield return AssertNothingOfferedFor(TapGapSeconds, "연달아 누르는 사이 " + i);
                yield return Tap();
            }

            Assert.AreEqual(food, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "연달아 누르다 먹이가 나갔다");
            Assert.AreEqual(SecondDay, Pets.GetLastFedDay(PlayModeTestHelpers.SparrowPetId));
            yield return AssertNothingOfferedFor(ShortSeconds, "마지막 누름 뒤");
            yield return WaitSeconds(ShortSeconds);
            AssertOffersCompanion("손을 멈춘 뒤");
        }

        [UnityTest]
        public IEnumerator HurriedTaps_WithoutWork_DoNotDelayTheCompanion()
        {
            // 일 없이 막 멈춘 자리에서 서둘러 누르는 손: 빈 누름이 기다림을 처음으로 돌리지 않아 곧 펫에 닿는다.
            yield return LoadFlowing(FarmRegionId, _catCell, FoodBag());
            SelectItem(PlayModeTestHelpers.CloverItemId);
            HoldStick(Vector2.right);
            yield return PlayModeTestHelpers.WaitUntil(() => Mover.IsMoving, "걷기 시작");
            ReleaseStick();
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "섬");
            int refused = Player.RefusedCount;
            int taps = 0;
            while (Bag.CountOf(PlayModeTestHelpers.CloverItemId) == FoodCount)
            {
                yield return WaitSeconds(TapGapSeconds);
                yield return Tap();
                Assert.Less(taps++, MashTaps, "계속 눌러도 펫에 닿지 않는다");
            }

            Assert.Greater(Player.RefusedCount, refused, "전제: 올라오기 전의 빈 누름이 있었다");
            Assert.AreEqual(FoodCount - 1, Bag.CountOf(PlayModeTestHelpers.CloverItemId));
        }

        [UnityTest]
        public IEnumerator Window_OpenedWhileOffered_HidesItAndWaitsAgainAfterClose()
        {
            yield return LoadFlowing(FarmRegionId, _catCell, FoodBag());
            yield return WaitSeconds(LongSeconds);
            AssertOffersCompanion("전제");
            ActionTargetMark mark = Object.FindAnyObjectByType<ActionTargetMark>();

            yield return OpenShop();
            Assert.IsFalse(Player.Offer.HasAction, "창이 열렸는데 제안이 있다");
            yield return AssertNothingOfferedFor(LongSeconds, "창이 열린 동안");
            Assert.IsFalse(mark.IsVisible, "창이 열린 동안 표시가 있다");
            AssertInputLocked("창이 열린 동안");
            yield return CloseShop();
            yield return AssertNothingOfferedFor(ShortSeconds, "창을 닫은 직후");
            yield return WaitSeconds(ShortSeconds);
            AssertOffersCompanion("창을 닫은 뒤");
        }

        [UnityTest]
        public IEnumerator Region_AfterWalkingThrough_WaitsAgain()
        {
            yield return LoadFlowing(FarmRegionId, _nearPortal, FoodBag());
            yield return WaitSeconds(LongSeconds);
            AssertOffersCompanion("전제");
            yield return WalkToCell(_villagePortal, false);
            Assert.IsFalse(Player.Offer.HasAction, "전환이 시작됐는데 제안이 있다");
            while (World.IsTransitioning || World.CurrentRegion.Id != PlayModeTestHelpers.VillageRegionId)
            {
                yield return null;
                Assert.IsFalse(Player.Offer.HasAction, "전환 중에 제안이 있다");
            }

            // 들어선 쪽의 앞 칸에 동반이 놓이면 마주 본 것이라 바로 쓰다듬기다 (M10d 그대로). 여기서는 옆으로 돌아서 곁에 있는 경우를 본다.
            Player.Face(Vector2Int.up);
            yield return null;
            yield return AssertNothingOfferedFor(ShortSeconds - FrameSeconds, "새 지역에 들어선 직후");
            yield return WaitSeconds(ShortSeconds);
            AssertOffersCompanion("새 지역에서 멈춰 선 뒤");
        }

        [UnityTest]
        public IEnumerator NoCompanion_StandingStill_OffersNothing()
        {
            // 펫이 없거나 (장부가 비었다) 집에 두었으면 (친구지만 동반이 아니다) 아무리 서 있어도 할 일이 없다.
            foreach (string pets in new[] { PlayModeTestHelpers.PetsJson(null), FriendsJson(null) })
            {
                yield return LoadPets(false, FarmRegionId, _catCell, ThirdDay, FoodBag(), pets);
                Time.captureDeltaTime = FrameSeconds;
                Assert.IsFalse(Pets.IsFollowing, "전제: 따라다니는 것이 없다");
                int refused = Player.RefusedCount;
                yield return AssertNothingOfferedFor(LongSeconds, "동반 없이 서 있는 동안");
                yield return Tap();
                Assert.AreEqual(refused + 1, Player.RefusedCount, "빈 누름이 아니었다");
                Time.captureDeltaTime = 0f;
            }
        }

        [UnityTest]
        public IEnumerator Home_Offered_OnePressLeavesItHome_MashingDoesNotTakeItBack()
        {
            yield return LoadFlowing(PlayModeTestHelpers.HomeRegionId, _homeCenter, PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection));
            StandFacing(_homeCenter, Vector2Int.right);
            yield return AssertNothingOfferedFor(ShortSeconds, "집에서 멈춘 직후");
            Capture("home-1-just-stopped");
            yield return WaitSeconds(ShortSeconds);
            AssertOffersCompanion("집에서");
            yield return null;

            // 집에서 멈춰서 뜬 동반의 누름은 집에 두기다: 하트가 아니라 제 그림이고, 옅다.
            ActionPadButton button = Object.FindAnyObjectByType<ActionPadButton>();
            Assert.AreEqual(ActionDetail.KeepHome, button.ShownDetail, "집의 동반의 누름이 집에 두기로 보이지 않는다");
            Assert.AreEqual(KeepHomeIconName, button.ShownIcon.name);
            Assert.IsTrue(button.IsSoftShown);
            Capture("home-2-offered");
            yield return Tap();
            Assert.AreEqual(string.Empty, Pets.CompanionId, "집에 두지 않았다");
            for (int i = 0; i < MashTaps; i++)
            {
                yield return WaitSeconds(TapGapSeconds);
                yield return Tap();
            }

            Assert.AreEqual(string.Empty, Pets.CompanionId, "연달아 누르다 다시 데려갔다");
            Capture("home-3-left-home");
        }

        [UnityTest]
        public IEnumerator Ranch_Stopped_OffersCompanion()
        {
            yield return LoadFlowing(PlayModeTestHelpers.RanchRegionId, _ranchPath, FoodBag());
            HoldStick(Vector2.right);
            yield return PlayModeTestHelpers.WaitUntil(() => PlayerCell.x > _ranchPath.x + 1, "목장의 길을 걷는다");
            Assert.IsFalse(Player.Offer.HasAction, "전제: 길 위에는 할 일이 없다: " + Player.Offer.Kind);
            Capture("ranch-1-walking");
            ReleaseStick();
            yield return AssertNothingOfferedFor(ShortSeconds, "목장에서 멈춘 직후");
            Capture("ranch-2-just-stopped");
            yield return WaitSeconds(ShortSeconds);
            AssertOffersCompanion("목장에서");
            yield return null;
            Capture("ranch-3-offered");
            SelectItem(PlayModeTestHelpers.CloverItemId);
            yield return null;
            AssertOffersCompanion("먹이를 들어도");
            Capture("ranch-4-holding-food");
        }

        [UnityTest]
        public IEnumerator EveryFrame_WaitingOfferedHeldOrWalking_DoesNotAllocate()
        {
            yield return LoadFlowing(FarmRegionId, _catCell, FoodBag());
            ActionTargetMark mark = Object.FindAnyObjectByType<ActionTargetMark>();
            Action update = PrivateAction(Player, "Update");
            Action draw = PrivateAction(mark, "LateUpdate");
            TestDelegate frame = () =>
            {
                update();
                draw();
            };
            frame();
            Assert.IsFalse(Player.Offer.HasAction, "전제: 기다리는 중이다");
            Assert.That(frame, Is.Not.AllocatingGCMemory(), "기다리는 프레임");

            yield return WaitSeconds(LongSeconds);
            AssertOffersCompanion("전제");
            Assert.That(frame, Is.Not.AllocatingGCMemory(), "올라와 있는 프레임");

            HoldStick(Vector2.right);
            yield return PlayModeTestHelpers.WaitUntil(() => Mover.IsMoving, "걷기 시작");
            Assert.That(frame, Is.Not.AllocatingGCMemory(), "걷는 프레임");
            ReleaseStick();
            HoldAct();
            yield return WaitSeconds(ShortSeconds);
            Assert.That(frame, Is.Not.AllocatingGCMemory(), "누르고 있는 프레임");
            ReleaseAct();
            yield return null;
        }

        // 시간이 흐르는 씬에 동반(참새, 어제 먹였다)과 함께 놓는다. 프레임은 1/60 초로 고정한다.
        private IEnumerator LoadFlowing(string regionId, Vector2Int cell, string inventoryJson, params string[] extraSections)
        {
            Time.captureDeltaTime = 0f;
            yield return LoadPets(false, regionId, cell, ThirdDay, inventoryJson, FriendsJson(PlayModeTestHelpers.SparrowPetId), extraSections);
            Assert.AreEqual(regionId, World.CurrentRegion.Id, "전제: 시작 지역");
            Assert.AreEqual(cell, PlayerCell, "전제: 시작 칸");
            Assert.IsTrue(Pets.IsFollowing, "전제: 동반이 따라다닌다");
            Time.captureDeltaTime = FrameSeconds;

            // 불러온 첫 프레임들의 기다림을 버린다 (방금 선 것으로 한다).
            Player.enabled = false;
            Player.enabled = true;
            Player.Steer(Vector2.zero);
        }

        private static string FriendsJson(string companionId)
        {
            return PlayModeTestHelpers.PetsJson(
                companionId, PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, Bond, SecondDay));
        }

        private static string FoodBag()
        {
            return PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CloverItemId, FoodCount));
        }

        private static ControlSettings Controls()
        {
            return PlayModeTestHelpers.FindLoadedAsset<ControlSettings>();
        }

        private static IEnumerator WaitSeconds(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end)
            {
                yield return null;
            }
        }

        private IEnumerator AssertNothingOfferedFor(float seconds, string message)
        {
            float end = Time.time + seconds;
            while (Time.time < end)
            {
                yield return null;
                Assert.IsFalse(Player.Offer.HasAction, message + ": " + Player.Offer.Kind + " " + Player.Offer.Cell);
            }
        }

        // 동작 버튼을 두 프레임 눌렀다 뗀다.
        private IEnumerator Tap()
        {
            HoldAct();
            yield return null;
            yield return null;
            ReleaseAct();
            yield return null;
        }

        private void AssertOffersCompanion(string message)
        {
            Assert.AreEqual(ActionKind.Pet, Player.Offer.Kind, message + ": 동반이 대상이 아니다");
            Assert.AreEqual(ActionSlot.Companion, Player.Offer.Slot, message + ": 맨 마지막 자리로 고른 것이 아니다");
            Assert.IsTrue(Pets.TryGetCell(PlayModeTestHelpers.SparrowPetId, out Vector2Int cell));
            Assert.AreEqual(cell, Player.Offer.Cell, message + ": 동반의 칸이 아니다");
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

        private IEnumerator LoadWithCompanion(string inventoryJson)
        {
            string pets = PlayModeTestHelpers.PetsJson(
                PlayModeTestHelpers.SparrowPetId,
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, Bond, SecondDay));
            yield return LoadPets(true, FarmRegionId, _catCell, ThirdDay, inventoryJson, pets);
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "전제: 참새가 동반이다");
            Assert.IsTrue(Pets.TryGetCell(PlayModeTestHelpers.SparrowPetId, out Vector2Int cell), "전제: 동반이 놓였다");
            Assert.AreEqual(_companionCell, cell, "전제: 동반은 고양이의 서쪽에 있다");
        }

        // 걷지 않고 방향만 정한 뒤, 제안이 새로 고쳐지게 한 프레임 넘긴다.
        private IEnumerator Face(Vector2Int facing)
        {
            StandFacing(_catCell, facing);
            yield return null;
            Assert.AreEqual(facing, Player.Facing, "전제: " + facing + " 을 본다");
        }
    }
}
