using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 요리 창의 Eat 과 비싼 요리의 확인을 Game 씬에서 확인한다. Eat 은 가방에 그 요리가 있고 오늘 아직 먹지 않았을 때만 켜지고,
    /// 누르면 동작 버튼의 먹기와 같은 길로 하나를 먹는다 (창은 열린 채다). 출하 값이 문턱 이상인 요리는 처음에는 먹지 않고 안내만 띄우며,
    /// 정해진 실제 시간 안에 같은 요리로 다시 먹으려 하면 먹는다. 동작 버튼의 먹기와 Eat 은 그 확인을 함께 쓴다.
    /// 집의 화덕 앞에서 시작하고 전부 [정지] 다: 먹기는 걷지 않고, 확인의 시간은 실제 시간이다.
    /// </summary>
    public sealed class KitchenEatTests : SceneTestBase
    {
        // 레시피의 번호. 요리 창의 줄 순서와 같다. 앞의 셋은 문턱(100)보다 싸고 뒤의 셋은 문턱 이상이다.
        private const int FishSkewerRow = 0;
        private const int HotPotRow = 2;
        private const int PuddingRow = 3;
        private const int CatnipCookieRow = 4;
        private const int CheeseOmeletRow = 6;
        private const int EggSaladRow = 7;
        private const int RecipeCount = 8;

        private const int TwoDishes = 2;
        private const int OneDish = 1;

        private const int FirstDay = 1;
        private const int SecondDay = 2;
        private const int NoFedDay = 0;
        private const float NormalSpeedMultiplier = 1f;

        // 둘레 여덟 칸에 주민·시설·애완동물이 없는 집 가운데 (M10d S4b G1: 이웃이 있으면 동작 버튼은 먹기보다 그쪽이다).
        private readonly Vector2Int _clearFloor = new Vector2Int(3, 3);
        private readonly Vector2Int _stove = new Vector2Int(6, 6);

        // 확인이 살아 있는 시간을 넘길 때 더 기다리는 실제 시간 (초).
        private const float HoldMarginSeconds = 0.5f;

        // 연타를 막는 시간(0.4 초)을 넘길 때 더 기다리는 실제 시간 (초).
        private const float GapMarginSeconds = 0.05f;

        // 떠 있는 안내를 내릴 때 흘리는 실제 시간 (초). 안내는 1.5초 동안 뜬다.
        private const float NoticeGoneSeconds = 10f;

        [UnityTest]
        public IEnumerator Kitchen_NoDishInBag_AllEatButtonsAreOff()
        {
            yield return LoadKitchen(true, null);
            yield return OpenKitchen();

            for (int row = 0; row < RecipeCount; row++)
            {
                Assert.IsFalse(Kitchen.IsRowEatable(row), "가방에 요리가 없는데 Eat 이 켜져 있다: " + row);
            }

            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator Kitchen_DishInBag_EatIsOnForThatRowOnly()
        {
            yield return LoadKitchen(true, BagWith(PlayModeTestHelpers.FishSkewerItemId, OneDish));
            yield return OpenKitchen();

            for (int row = 0; row < RecipeCount; row++)
            {
                Assert.AreEqual(row == FishSkewerRow, Kitchen.IsRowEatable(row), "Eat 이 켜져 있는가: " + row);
            }

            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator Kitchen_AfterEatingToday_EatIsOffAndRequestShowsAlreadyAte()
        {
            yield return LoadKitchen(true, BagWith(PlayModeTestHelpers.FishSkewerItemId, TwoDishes));
            SelectItem(PlayModeTestHelpers.FishSkewerItemId);
            Assert.IsTrue(EatAwayFromStove(), "전제: 자기 칸의 탭으로 먹었다");
            Assert.IsTrue(Cooking.IsFed, "전제: 먹은 상태다");
            Notice.Advance(NoticeGoneSeconds);

            yield return OpenKitchen();

            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "전제: 요리가 하나 남았다");
            Assert.IsFalse(Kitchen.IsRowEatable(FishSkewerRow), "오늘 먹었는데 Eat 이 켜져 있다");

            // 꺼진 버튼의 요청이 와도 주인이 다시 본다. 자기 칸의 탭과 같은 안내다.
            ClickEat(FishSkewerRow);

            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "같은 날 다시 먹어 요리가 줄었다");
            AssertNotice(AlreadyFedText);

            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator Cook_DishAppears_TurnsItsEatOn()
        {
            yield return LoadKitchen(true, BagWith(PlayModeTestHelpers.MinnowItemId, 3));
            yield return OpenKitchen();
            Assert.IsFalse(Kitchen.IsRowEatable(FishSkewerRow), "전제: 만들기 전에는 Eat 이 꺼져 있다");

            RequestCook(FishSkewerRow);

            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "전제: 요리를 만들었다");
            Assert.IsTrue(Kitchen.IsRowEatable(FishSkewerRow), "만든 요리의 Eat 이 켜지지 않았다");

            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator EatButton_CheapDish_EatsOneSpeedsUpAndTurnsEveryEatOff()
        {
            yield return LoadKitchen(true, PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.FishSkewerItemId, TwoDishes),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.PuddingItemId, OneDish)));
            yield return OpenKitchen();
            AssertNotFed("전제");
            Assert.IsTrue(Kitchen.IsRowEatable(PuddingRow), "전제: 다른 요리의 Eat 도 켜져 있다");

            ClickEat(FishSkewerRow);

            // 전부 그 호출 안에서 바뀐다. 창은 열린 채다.
            Assert.AreEqual(TwoDishes - 1, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "요리가 하나 줄지 않았다");
            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.PuddingItemId), "누르지 않은 요리가 줄었다");
            Assert.AreEqual(FirstDay, Cooking.FedDay, "먹은 날");
            AssertFed("Eat 으로 먹은 뒤");
            AssertNotice(EatenText);
            Assert.IsTrue(Kitchen.IsOpen, "Eat 을 눌렀는데 요리 창이 닫혔다");
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "Eat 이 핫바의 칸을 골랐다");

            // 오늘은 더 먹을 수 없다. 요리가 남아 있어도 모든 줄의 Eat 이 꺼진다.
            Assert.IsFalse(Kitchen.IsRowEatable(FishSkewerRow), "먹은 뒤에 그 줄의 Eat 이 켜져 있다");
            Assert.IsFalse(Kitchen.IsRowEatable(PuddingRow), "먹은 뒤에 다른 줄의 Eat 이 켜져 있다");

            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator EatButton_DishJustBelowConfirmPrice_EatsAtOnce()
        {
            yield return LoadKitchen(true, BagWith(PlayModeTestHelpers.HotPotItemId, OneDish));
            yield return OpenKitchen();

            ClickEat(HotPotRow);

            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.HotPotItemId), "문턱보다 싼 요리를 바로 먹지 않았다");
            AssertFed("싼 요리를 먹은 뒤");
            AssertNotice(EatenText);

            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator EatButton_DishNotInBag_ChangesNothingAndShowsNoNotice()
        {
            yield return LoadKitchen(true, BagWith(PlayModeTestHelpers.FishSkewerItemId, OneDish));
            yield return OpenKitchen();
            string[] snapshot = SnapshotBag();

            // 꺼진 버튼의 요청. 가방에 없는 요리는 싸든 비싸든 아무 일도 없다 (확인도 걸리지 않는다).
            ClickEat(HotPotRow);
            ClickEat(PuddingRow);
            ClickEat(PuddingRow);

            AssertBagUnchanged(snapshot, "가방에 없는 요리의 Eat 이 가방을 바꿨다");
            AssertNotFed("가방에 없는 요리의 Eat 뒤");
            Assert.IsFalse(Notice.IsVisible, "가방에 없는 요리의 Eat 에 안내가 떴다");

            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator EatRequested_WhileKitchenClosed_StillEats()
        {
            yield return LoadKitchen(true, BagWith(PlayModeTestHelpers.FishSkewerItemId, OneDish));
            Assert.IsFalse(Kitchen.IsOpen, "전제: 요리 창이 닫혀 있다");

            // 버튼은 닫힌 창에서 요청을 내지 않는다.
            ClickEat(FishSkewerRow);
            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "닫힌 창의 버튼이 요청을 냈다");

            // 요청이 오면 주인은 창과 상관없이 먹는다 (Cook 과 같다).
            RequestEat(FishSkewerRow);

            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "요청이 왔는데 먹지 않았다");
            AssertFed("요청으로 먹은 뒤");
        }

        [UnityTest]
        public IEnumerator EatButton_ExpensiveDish_FirstTapKeepsDishAndAsksAgain()
        {
            yield return LoadKitchen(true, BagWith(PlayModeTestHelpers.PuddingItemId, OneDish));
            yield return OpenKitchen();

            ClickEat(PuddingRow);

            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.PuddingItemId), "비싼 요리의 첫 탭이 요리를 먹었다");
            Assert.AreEqual(NoFedDay, Cooking.FedDay, "먹지 않았는데 먹은 날이 적혔다");
            AssertNotFed("비싼 요리의 첫 탭 뒤");
            AssertNotice(EatConfirmText);
            Assert.IsTrue(Kitchen.IsRowEatable(PuddingRow), "확인을 기다리는데 Eat 이 꺼졌다");

            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator EatButton_ExpensiveDish_SecondTapInTime_Eats()
        {
            yield return LoadKitchen(true, BagWith(PlayModeTestHelpers.PuddingItemId, TwoDishes));
            yield return OpenKitchen();
            ClickEat(PuddingRow);
            AssertNotice(EatConfirmText);

            // 안내가 떠 있는 동안의 둘째 탭이다 (연타가 아닌, 막는 시간 뒤의 누름). 삼켜지지 않고 먹는다.
            yield return WaitPastEatGap();
            ClickEat(PuddingRow);

            Assert.AreEqual(TwoDishes - 1, Bag.CountOf(PlayModeTestHelpers.PuddingItemId), "둘째 탭에 하나가 줄지 않았다");
            Assert.AreEqual(FirstDay, Cooking.FedDay, "먹은 날");
            AssertFed("둘째 탭 뒤");
            AssertNotice(EatenText);

            // 셋째 탭(연달아 누른 손가락)은 먹지 않고 먹은 안내를 덮지 않는다.
            ClickEat(PuddingRow);

            Assert.AreEqual(TwoDishes - 1, Bag.CountOf(PlayModeTestHelpers.PuddingItemId), "같은 날 다시 먹어 요리가 줄었다");
            AssertNotice(EatenText);

            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator EatButton_ExpensiveDish_AfterHoldTime_AsksAgain()
        {
            yield return LoadKitchen(true, BagWith(PlayModeTestHelpers.PuddingItemId, OneDish));
            yield return OpenKitchen();
            ClickEat(PuddingRow);
            AssertNotice(EatConfirmText);

            // 요리 창에서는 게임의 시계가 멈춰 있다. 확인은 실제 시간으로 풀린다. 그 사이에 안내는 스스로 내려간다.
            yield return PlayModeTestHelpers.WaitForRealSeconds(CookingData.EatConfirmSeconds + HoldMarginSeconds);
            Assert.IsFalse(Notice.IsVisible, "전제: 안내가 내려갔다");

            ClickEat(PuddingRow);

            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.PuddingItemId), "시간이 지난 뒤의 탭이 요리를 먹었다");
            AssertNotFed("시간이 지난 뒤의 탭 뒤");
            AssertNotice(EatConfirmText);

            // 그 탭이 새 첫 탭이다. 이어서 누르면 먹는다.
            yield return WaitPastEatGap();
            ClickEat(PuddingRow);

            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.PuddingItemId), "다시 건 확인의 둘째 탭에 먹지 않았다");
            AssertFed("다시 건 확인의 둘째 탭 뒤");

            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator EatButton_OtherExpensiveDish_StartsItsOwnConfirm()
        {
            yield return LoadKitchen(true, PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.PuddingItemId, OneDish),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CatnipCookieItemId, OneDish)));
            yield return OpenKitchen();
            ClickEat(PuddingRow);
            AssertNotice(EatConfirmText);
            Notice.Advance(NoticeGoneSeconds);

            // 다른 비싼 요리의 탭은 앞의 확인을 잇지 않는다. 그 요리의 첫 탭이다.
            ClickEat(CatnipCookieRow);

            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.PuddingItemId), "다른 요리의 탭이 앞의 요리를 먹었다");
            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.CatnipCookieItemId), "다른 요리의 첫 탭이 그 요리를 먹었다");
            AssertNotFed("다른 요리의 첫 탭 뒤");
            AssertNotice(EatConfirmText);

            // 앞의 요리로 돌아가도 그 요리의 확인은 이미 바뀌었다. 다시 첫 탭이다.
            ClickEat(PuddingRow);

            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.PuddingItemId), "바뀐 확인으로 앞의 요리를 먹었다");
            AssertNotFed("앞의 요리로 돌아간 첫 탭 뒤");

            yield return WaitPastEatGap();
            ClickEat(PuddingRow);

            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.PuddingItemId), "같은 요리의 둘째 탭에 먹지 않았다");
            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.CatnipCookieItemId), "누르다 만 요리가 줄었다");
            AssertFed("같은 요리의 둘째 탭 뒤");

            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator EatButton_CheapDishWhileConfirmPending_EatsThatDishAtOnce()
        {
            yield return LoadKitchen(true, PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.PuddingItemId, OneDish),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.FishSkewerItemId, OneDish)));
            yield return OpenKitchen();
            ClickEat(PuddingRow);
            AssertNotice(EatConfirmText);

            ClickEat(FishSkewerRow);

            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "싼 요리를 바로 먹지 않았다");
            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.PuddingItemId), "싼 요리의 탭이 기다리던 비싼 요리를 먹었다");
            AssertFed("싼 요리를 먹은 뒤");
            AssertNotice(EatenText);

            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator UseOwnCell_ExpensiveDish_FirstActAsksAndSecondEats()
        {
            yield return LoadKitchen(true, BagWith(PlayModeTestHelpers.PuddingItemId, OneDish));
            SelectItem(PlayModeTestHelpers.PuddingItemId);

            // 먹지 않았어도 탭은 받아들여진 것이다 (걷지 않는다).
            Assert.IsTrue(EatAwayFromStove(), "첫 탭이 받아들여지지 않았다");

            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.PuddingItemId), "비싼 요리의 첫 탭이 요리를 먹었다");
            AssertNotFed("자기 칸의 첫 탭 뒤");
            AssertNotice(EatConfirmText);
            Assert.IsFalse(Mover.IsMoving, "확인을 기다리는데 고양이가 걷는다");

            yield return WaitPastEatGap();
            Assert.IsTrue(EatAwayFromStove(), "둘째 탭이 받아들여지지 않았다");

            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.PuddingItemId), "둘째 탭에 먹지 않았다");
            Assert.AreEqual(FirstDay, Cooking.FedDay, "먹은 날");
            AssertFed("자기 칸의 둘째 탭 뒤");
            AssertNotice(EatenText);
        }

        [UnityTest]
        public IEnumerator UseOwnCell_ExpensiveDish_SecondActRightAfterFirst_IsNotTheConfirm()
        {
            // 동작 버튼 연타: 첫 누름 직후(막는 시간 안)의 둘째 누름은 "먹는다" 가 아니다. 기다림은 그대로라 막는 시간 뒤의 누름은 먹는다.
            yield return LoadKitchen(true, BagWith(PlayModeTestHelpers.PuddingItemId, OneDish));
            SelectItem(PlayModeTestHelpers.PuddingItemId);
            Assert.IsTrue(EatAwayFromStove(), "전제: 첫 누름이 받아들여졌다");
            Assert.IsTrue(EatAwayFromStove(), "전제: 연타의 둘째 누름도 받아들여졌다 (동작은 먹기)");

            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.PuddingItemId), "연타의 둘째 누름이 비싼 요리를 먹었다");
            AssertNotFed("연타의 둘째 누름 뒤");
            AssertNotice(EatConfirmText);

            yield return WaitPastEatGap();
            Assert.IsTrue(EatAwayFromStove(), "막는 시간 뒤의 누름이 받아들여지지 않았다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.PuddingItemId), "막는 시간 뒤의 둘째 누름에 먹지 않았다");
            AssertFed("막는 시간 뒤의 둘째 누름 뒤");
        }

        [UnityTest]
        public IEnumerator UseOwnCell_ExpensiveDish_AfterHoldTime_AsksAgain()
        {
            yield return LoadKitchen(true, BagWith(PlayModeTestHelpers.PuddingItemId, OneDish));
            SelectItem(PlayModeTestHelpers.PuddingItemId);
            Assert.IsTrue(EatAwayFromStove(), "전제: 첫 탭이 받아들여졌다");
            AssertNotice(EatConfirmText);

            yield return PlayModeTestHelpers.WaitForRealSeconds(CookingData.EatConfirmSeconds + HoldMarginSeconds);

            Assert.IsTrue(EatAwayFromStove(), "시간이 지난 뒤의 탭이 받아들여지지 않았다");

            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.PuddingItemId), "시간이 지난 뒤의 탭이 요리를 먹었다");
            AssertNotFed("시간이 지난 뒤의 탭 뒤");
            AssertNotice(EatConfirmText);
        }

        [UnityTest]
        public IEnumerator UseOwnCell_OtherDishSelected_JudgesThatDish()
        {
            yield return LoadKitchen(true, PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.PuddingItemId, OneDish),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CatnipCookieItemId, OneDish)));
            SelectItem(PlayModeTestHelpers.PuddingItemId);
            Assert.IsTrue(EatAwayFromStove(), "전제: 첫 탭이 받아들여졌다");

            // 다른 비싼 요리를 골라 누르면 그 요리의 첫 탭이다.
            SelectItem(PlayModeTestHelpers.CatnipCookieItemId);
            Assert.IsTrue(EatAwayFromStove(), "다른 요리의 탭이 받아들여지지 않았다");

            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.PuddingItemId), "다른 요리의 탭이 앞의 요리를 먹었다");
            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.CatnipCookieItemId), "다른 요리의 첫 탭이 그 요리를 먹었다");
            AssertNotFed("다른 요리의 첫 탭 뒤");

            yield return WaitPastEatGap();
            Assert.IsTrue(EatAwayFromStove(), "같은 요리의 둘째 탭이 받아들여지지 않았다");

            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.CatnipCookieItemId), "같은 요리의 둘째 탭에 먹지 않았다");
            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.PuddingItemId));
            AssertFed("같은 요리의 둘째 탭 뒤");
        }

        [UnityTest]
        public IEnumerator UseOwnCellThenEatButton_SameExpensiveDish_Eats()
        {
            yield return LoadKitchen(true, BagWith(PlayModeTestHelpers.PuddingItemId, OneDish));
            SelectItem(PlayModeTestHelpers.PuddingItemId);
            Assert.IsTrue(EatAwayFromStove(), "전제: 첫 탭이 받아들여졌다");
            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.PuddingItemId), "전제: 첫 탭은 먹지 않았다");

            // 자기 칸의 탭이 건 확인을 창의 Eat 이 잇는다.
            yield return WaitPastEatGap();
            yield return OpenKitchen();
            ClickEat(PuddingRow);

            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.PuddingItemId), "탭이 건 확인을 Eat 이 잇지 못했다");
            AssertFed("탭 뒤의 Eat 뒤");
            AssertNotice(EatenText);

            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator EatButtonThenUseOwnCell_SameExpensiveDish_Eats()
        {
            yield return LoadKitchen(true, BagWith(PlayModeTestHelpers.PuddingItemId, OneDish));
            SelectItem(PlayModeTestHelpers.PuddingItemId);
            yield return OpenKitchen();
            ClickEat(PuddingRow);
            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.PuddingItemId), "전제: 첫 탭은 먹지 않았다");
            yield return CloseKitchen();

            // 창의 Eat 이 건 확인을 자기 칸의 탭이 잇는다.
            yield return WaitPastEatGap();
            Assert.IsTrue(EatAwayFromStove(), "창을 닫은 뒤의 탭이 받아들여지지 않았다");

            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.PuddingItemId), "Eat 이 건 확인을 탭이 잇지 못했다");
            AssertFed("Eat 뒤의 탭 뒤");
            AssertNotice(EatenText);
        }

        [UnityTest]
        public IEnumerator DayChange_WhileConfirmPending_DropsTheConfirm()
        {
            yield return LoadKitchen(true, BagWith(PlayModeTestHelpers.PuddingItemId, OneDish));
            SelectItem(PlayModeTestHelpers.PuddingItemId);
            Assert.IsTrue(EatAwayFromStove(), "전제: 첫 탭이 받아들여졌다");

            Cycle.SetTime(SecondDay, SeededMinute);

            // 어제 건 확인은 오늘의 탭을 둘째 탭으로 만들지 않는다.
            Assert.IsTrue(EatAwayFromStove(), "다음 날의 탭이 받아들여지지 않았다");

            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.PuddingItemId), "어제 건 확인으로 먹었다");
            AssertNotFed("다음 날의 첫 탭 뒤");
            AssertNotice(EatConfirmText);
        }

        [UnityTest]
        public IEnumerator UseOwnCell_ExpensiveDishWhenAlreadyFed_ShowsAlreadyAteWithoutConfirm()
        {
            yield return LoadKitchen(true, PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.FishSkewerItemId, OneDish),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.PuddingItemId, OneDish)));
            SelectItem(PlayModeTestHelpers.FishSkewerItemId);
            Assert.IsTrue(EatAwayFromStove(), "전제: 싼 요리를 먹었다");
            Notice.Advance(NoticeGoneSeconds);

            SelectItem(PlayModeTestHelpers.PuddingItemId);
            Assert.IsTrue(EatAwayFromStove(), "먹은 날의 탭이 받아들여지지 않았다");
            AssertNotice(AlreadyFedText);

            // 확인이 걸리지 않았다. 다시 눌러도 같은 안내고 요리는 그대로다.
            Assert.IsTrue(EatAwayFromStove(), "먹은 날의 둘째 탭이 받아들여지지 않았다");

            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.PuddingItemId), "오늘 이미 먹었는데 비싼 요리를 먹었다");
            AssertNotice(AlreadyFedText);
        }

        // M11b S17: 가공품으로 만든 요리 둘도 걸음의 배수는 같고, 하루에 둘을 먹어 쌓이지 않는다.
        [UnityTest]
        public IEnumerator EatButton_ChainDishesOneAfterAnother_SpeedDoesNotStack()
        {
            yield return LoadKitchen(true, PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CheeseOmeletItemId, OneDish),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggSaladItemId, OneDish)));
            yield return OpenKitchen();
            ClickEat(CheeseOmeletRow);
            AssertNotFed("비싼 요리의 첫 탭 뒤");
            yield return WaitPastEatGap();
            ClickEat(CheeseOmeletRow);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.CheeseOmeletItemId), "둘째 탭에 오믈렛을 먹지 않았다");
            AssertFed("오믈렛을 먹은 뒤");

            yield return WaitPastEatGap();
            ClickEat(EggSaladRow);
            yield return WaitPastEatGap();
            ClickEat(EggSaladRow);
            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.EggSaladItemId), "같은 날 둘째 요리를 먹었다");
            AssertFed("같은 날 둘째 요리를 누른 뒤");
            yield return CloseKitchen();

            // 다음 날에는 풀리고, 달걀 샐러드도 같은 배수다.
            yield return Sleep();
            AssertNotFed("다음 날 아침");
            yield return OpenKitchen();
            ClickEat(EggSaladRow);
            yield return WaitPastEatGap();
            ClickEat(EggSaladRow);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.EggSaladItemId), "다음 날 달걀 샐러드를 먹지 않았다");
            AssertFed("달걀 샐러드를 먹은 뒤");
            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator Act_BesideStoveWithDish_OpensKitchenWhoseEatEats()
        {
            // 화덕 옆에서 요리를 들고 누르면 먹기가 아니라 화덕이다 (이웃 > 먹기, M10d S2). 그래도 먹는 길이 있다: 열린 요리 창의 Eat.
            yield return LoadKitchen(true, BagWith(PlayModeTestHelpers.FishSkewerItemId, OneDish));
            SelectItem(PlayModeTestHelpers.FishSkewerItemId);
            StandFacing(_stove + Vector2Int.down, Vector2Int.up);

            Assert.IsTrue(Act(), "화덕 앞에서 누른 동작 버튼이 아무 일도 하지 않았다");
            Assert.IsTrue(Kitchen.IsOpen, "화덕 앞의 동작 버튼이 요리 창을 열지 않았다");
            Assert.AreEqual(OneDish, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "화덕 앞의 동작 버튼이 요리를 먹었다");
            Assert.IsTrue(Kitchen.IsRowEatable(FishSkewerRow), "요리 창의 Eat 이 꺼져 있다");

            ClickEat(FishSkewerRow);

            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "요리 창의 Eat 이 먹지 않았다");
            AssertFed("화덕 앞에서 연 창의 Eat 뒤");
            yield return CloseKitchen();
        }

        // 비싼 요리의 첫 누름 뒤 둘째 누름을 확인으로 받기까지의 실제 시간을 넘긴다 (연타는 확인이 아니다, M10d R1).
        private IEnumerator WaitPastEatGap()
        {
            yield return PlayModeTestHelpers.WaitForRealSeconds(CookingData.EatConfirmMinGapSeconds + GapMarginSeconds);
        }

        // 자기 칸의 먹기 (탭 길의 TapSelf 의 후계): 둘레가 빈 칸에 서서 동작 버튼으로 먹는다. 동작 버튼이 먹기를 했으면 true.
        private bool EatAwayFromStove()
        {
            StandAt(_clearFloor);
            Assert.AreEqual(ActionKind.Eat, Player.PickOffer().Kind, "전제: 둘레가 빈 칸에서 요리를 들면 동작 버튼은 먹기다");
            return UseOwnCell();
        }

        // 시작 물품 뒤의 첫 칸에 그 아이템을 count 개 넣은 가방.
        private static string BagWith(string itemId, int count)
        {
            return PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(itemId, count));
        }

        private void AssertNotice(string text)
        {
            Assert.IsTrue(Notice.IsVisible, "안내가 뜨지 않았다: " + text);
            Assert.AreEqual(text, Notice.Text);
        }

        // 먹은 상태: 주인, 고양이의 속도 배율, 시계 줄의 표시가 전부 켜져 있다.
        private void AssertFed(string when)
        {
            Assert.IsTrue(Cooking.IsFed, when + ": 먹은 상태가 아니다");
            Assert.AreEqual(PlayModeTestHelpers.FedSpeedMultiplier, Mover.SpeedMultiplier, when + ": 고양이의 속도 배율");
            Assert.IsTrue(FedDisplay.IsShown, when + ": 먹은 표시가 꺼져 있다");
        }

        // 먹지 않은 상태: 셋의 반대.
        private void AssertNotFed(string when)
        {
            Assert.IsFalse(Cooking.IsFed, when + ": 먹은 상태다");
            Assert.AreEqual(NormalSpeedMultiplier, Mover.SpeedMultiplier, when + ": 고양이의 속도 배율");
            Assert.IsFalse(FedDisplay.IsShown, when + ": 먹은 표시가 켜져 있다");
        }
    }
}
