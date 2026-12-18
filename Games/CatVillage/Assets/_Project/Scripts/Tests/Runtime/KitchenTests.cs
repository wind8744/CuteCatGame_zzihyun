using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 부엌을 Game 씬에서 확인한다: 요리 창이 뜨고 닫히는 흐름(시계와 입력의 잠금), 줄의 글자와 버튼, 조리가 가방에서 빼고 넣는 것.
    /// 조리는 전부 아니면 전무다: 재료가 다 있고 조리 뒤의 가방에 자리가 있을 때만 재료가 빠지고 요리 하나가 들어온다.
    /// 가방의 처음 상태는 저장을 심어 만들고 집의 화덕 앞에서 시작한다. 화덕까지 걸어가는 테스트 하나만 [8배속] 이고 나머지는 [정지] 다:
    /// [정지] 에서는 고양이가 화덕에 도착하지 못하므로 창을 버스의 요청으로 연다.
    /// </summary>
    public sealed class KitchenTests : SceneTestBase
    {
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CarrotSeedsItemId = "CarrotSeeds";
        private const string CatnipItemId = "Catnip";
        private const string CarrotItemId = "Carrot";
        private const string PumpkinItemId = "Pumpkin";
        private const string CabbageItemId = "Cabbage";

        // 레시피의 번호. 요리 창의 줄 순서와 같다.
        private const int FishSkewerRow = 0;
        private const int SaladRow = 1;
        private const int PuddingRow = 3;
        private const int CatnipCookieRow = 4;
        private const int CarrotCakeRow = 5;
        private const int CheeseOmeletRow = 6;
        private const int EggSaladRow = 7;
        private const int RecipeCount = 8;

        // UI_Kitchen/Content/Window/Row<번호> 아래의 이름.
        private const string DishName = "Dish";
        private const string FirstIngredientIconPath = "Ingredient0/Icon";
        private const string FirstIngredientCountPath = "Ingredient0/Count";

        // 재료의 그림과 그 숫자의 칸 사이의 틈의 아래 한계 (캔버스 단위, M11b S18).
        private const float MinIconCountGap = 6f;
        private const string IconNamePrefix = "SPR_Icon_";

        // 새 게임의 가방: 칸 0 호미, 1 물뿌리개, 2~3 씨앗, 4 부터 받은 칸, 끝 칸에 낚싯대.
        private const int FirstExtraSlot = 4;
        private const int SecondExtraSlot = 5;
        private const int ThirdExtraSlot = 6;
        private const int FourthExtraSlot = 7;
        private const int StarterToolCount = 1;
        private const int StarterSeedCount = 6;

        // 가득 찬 가방에서 받은 칸 하나를 뺀 나머지 (전부 낚싯대).
        private const int RodsInFullBag = PlayModeTestHelpers.BagSlotCount - 1;

        // 심은 시각(10:00)과 그 2분 뒤. 게임 1분은 실제 0.5초다 (SO_DaySettings_Main).
        private const int FirstDay = 1;
        private const int SecondDay = 2;
        private const int TwoMinutesAfterSeeded = SeededMinute + 2;
        private const float TwoGameMinutesSeconds = 1f;

        // 시계가 멈춰 있는지 볼 때 한 번에 흘려 보는 실제 시간 (초). 흐른다면 게임 2시간이다.
        private const float LongAdvanceSeconds = 60f;

        // 떠 있는 안내를 내릴 때 흘리는 실제 시간 (초). 안내는 1.5초 동안 뜬다.
        private const float NoticeGoneSeconds = 10f;

        // 테스트가 쓰는 칸. Vector2Int 는 const 가 될 수 없고 테스트는 static 필드를 두지 않으므로 인스턴스의 readonly 필드로 둔다.
        // 집의 문 앞(FromFarm), 화덕(막힌 칸), 화덕 앞에 서는 칸.
        private readonly Vector2Int _door = new Vector2Int(4, 1);
        private readonly Vector2Int _stove = new Vector2Int(6, 6);
        private readonly Vector2Int _besideStove = new Vector2Int(6, 5);

        [UnityTest]
        public IEnumerator KitchenRequested_OpensKitchen_StopsClockAndLocksInput()
        {
            yield return LoadKitchen(true, null);
            Assert.IsFalse(Kitchen.IsOpen, "전제: 요리 창이 닫혀 있다");

            RequestKitchen();

            // 그 호출 안에서 창이 뜨고 시계와 입력이 잠긴다.
            Assert.IsTrue(Kitchen.IsOpen, "요청했는데 요리 창이 뜨지 않았다");
            Assert.IsTrue(Cycle.IsBusy, "요리 창이 떴는데 흐름이 잠기지 않았다");
            Assert.IsFalse(Player.enabled, "요리 창이 떴는데 입력이 잠기지 않았다");

            // 흐른다면 게임 2시간이 지난다.
            Cycle.Advance(LongAdvanceSeconds);
            AssertClock(FirstDay, SeededMinute);

            Assert.IsFalse(UseCell(_door), "입력이 잠겨 있는데 동작이 받아들여졌다");

            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator CloseButton_ClosesKitchen_ResumesClockAndInput()
        {
            yield return LoadKitchen(true, null);
            yield return OpenKitchen();
            Assert.IsTrue(Cycle.IsBusy, "전제: 요리 창이 떠 있는 동안 잠겨 있다");

            yield return CloseKitchen();

            Assert.IsFalse(Kitchen.IsOpen, "Close 를 눌렀는데 요리 창이 열려 있다");
            Assert.IsFalse(Cycle.IsBusy, "창이 닫혔는데 흐름이 잠긴 채다");
            Assert.IsTrue(Player.enabled, "창이 닫혔는데 입력이 풀리지 않았다");

            // 시계가 다시 흐른다. 게임 2분의 실제 시간을 흘리면 정확히 2분이 넘어간다.
            Cycle.Advance(TwoGameMinutesSeconds);
            AssertClock(FirstDay, TwoMinutesAfterSeeded);
        }

        [UnityTest]
        public IEnumerator UseStove_FromBeside_Opens()
        {
            yield return LoadWild(false, PlayModeTestHelpers.HomeRegionId, _door, SeededDay, SeededMinute, null);
            Time.timeScale = FastTimeScale;
            Assert.AreEqual(_door, PlayerCell, "전제: 고양이가 문 앞에 있다");

            Assert.IsTrue(UseCell(_stove), "화덕 옆까지 가는 길을 찾지 못했다");
            Assert.IsTrue(Kitchen.IsOpen, "탭한 프레임에 창이 뜨지 않았다 (M10c S2)");

            // 걷기의 시작이나 끝이 아니라 결과(창이 뜸)로 기다린다.
            yield return PlayModeTestHelpers.WaitUntil(() => Kitchen.IsOpen, "화덕 옆까지 걸어가 요리 창이 뜸");

            // 막힌 칸의 대상은 그 칸에서 가장 가까운 걸을 수 있는 칸에서 실행된다.
            // M10c S2: 창은 탭한 프레임에 뜨고 고양이는 창 뒤에서 걸어온다. 선 뒤에 칸을 본다.
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 대상 옆에 도착함");
            Assert.AreEqual(_besideStove, PlayerCell, "화덕 바로 아래의 칸에 서야 한다");
            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "화덕으로 걷다가 지역이 바뀌었다");

            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator Kitchen_StarterBag_ShowsEveryRowUncookable()
        {
            string[] dishIds =
            {
                PlayModeTestHelpers.FishSkewerItemId,
                PlayModeTestHelpers.SaladItemId,
                PlayModeTestHelpers.HotPotItemId,
                PlayModeTestHelpers.PuddingItemId,
                PlayModeTestHelpers.CatnipCookieItemId,
                PlayModeTestHelpers.CarrotCakeItemId,
                PlayModeTestHelpers.CheeseOmeletItemId,
                PlayModeTestHelpers.EggSaladItemId,
            };
            string[][] texts =
            {
                new[] { "0/3" },
                new[] { "0/1", "0/2" },
                new[] { "0/2", "0/2" },
                new[] { "0/1", "0/1" },
                new[] { "0/2", "0/1" },
                new[] { "0/2", "0/1", "0/1" },
                new[] { "0/1", "0/2" },
                new[] { "0/1", "0/1" },
            };

            yield return LoadKitchen(true, null);
            yield return OpenKitchen();

            // 레시피는 처음부터 전부 보인다. 재료가 없는 줄은 Cook 이 꺼져 있고 모자란 수가 모자람의 색이다.
            Assert.AreEqual(RecipeCount, Kitchen.RowCount, "켜진 줄의 수");
            Assert.AreEqual(RecipeCount, Cooking.RecipeCount, "레시피의 수");
            for (int row = 0; row < RecipeCount; row++)
            {
                string label = "줄 " + row.ToString(CultureInfo.InvariantCulture);
                Assert.IsTrue(KitchenRow(row).activeSelf, label + " 이 꺼져 있다");
                Assert.AreEqual(texts[row].Length, Kitchen.GetIngredientCount(row), label + " 의 재료 칸 수");
                for (int slot = 0; slot < texts[row].Length; slot++)
                {
                    string slotLabel = label + " 의 재료 " + slot.ToString(CultureInfo.InvariantCulture);
                    Assert.AreEqual(texts[row][slot], Kitchen.GetIngredientText(row, slot), slotLabel + " 의 글자");
                    Assert.IsTrue(Kitchen.IsIngredientLacking(row, slot), slotLabel + " 가 모자람의 색이 아니다");
                }

                Assert.IsFalse(Kitchen.IsRowCookable(row), label + " 의 Cook 이 켜져 있다");
                Assert.IsFalse(Cooking.CanCook(row), label + " 를 만들 수 있다고 한다");
                Assert.AreEqual(IconNamePrefix + dishIds[row], RowSpriteName(row, DishName), label + " 의 요리 아이콘");
            }

            Assert.AreEqual(
                IconNamePrefix + PlayModeTestHelpers.MinnowItemId,
                RowSpriteName(FishSkewerRow, FirstIngredientIconPath),
                "첫 줄의 재료 아이콘");

            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator IngredientIcon_KeepsAGapFromItsCount()
        {
            yield return LoadKitchen(true, null);
            yield return OpenKitchen();

            // 폭을 채우는 그림 (치즈, 생선) 이 숫자에 닿지 않게, 그림의 칸이 숫자의 칸보다 틈만큼 왼쪽에서 끝난다 (S18). 칸은 줄마다 같은 조립이다.
            for (int row = 0; row < RecipeCount; row++)
            {
                Transform parent = KitchenRow(row).transform;
                var icon = (RectTransform)parent.Find(FirstIngredientIconPath);
                var count = (RectTransform)parent.Find(FirstIngredientCountPath);
                float iconRight = icon.anchoredPosition.x + icon.rect.xMax;
                float countLeft = count.anchoredPosition.x + count.rect.xMin;
                Assert.GreaterOrEqual(
                    countLeft - iconRight, MinIconCountGap, "재료의 그림과 숫자 사이에 틈이 없다: 줄 " + row.ToString(CultureInfo.InvariantCulture));
                Assert.GreaterOrEqual(
                    icon.anchoredPosition.x + icon.rect.xMin, ((RectTransform)icon.parent).rect.xMin, "재료의 그림이 제 칸의 왼쪽을 넘는다");
            }

            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator Kitchen_WithIngredients_ShowsCountsAndEnablesOnlyCookableRows()
        {
            yield return LoadKitchen(true, PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, 5),
                PlayModeTestHelpers.SlotJson(CatnipItemId, 1),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CloverItemId, 1)));
            yield return OpenKitchen();

            // 재료가 남는 줄: 가진 수가 그대로 보이고 Cook 이 켜져 있다.
            Assert.AreEqual("5/3", Kitchen.GetIngredientText(FishSkewerRow, 0));
            Assert.IsFalse(Kitchen.IsIngredientLacking(FishSkewerRow, 0), "넉넉한 재료가 모자람의 색이다");
            Assert.IsTrue(Kitchen.IsRowCookable(FishSkewerRow), "재료가 다 있는 줄의 Cook 이 꺼져 있다");

            // 재료 하나가 모자란 줄: 모자란 재료만 모자람의 색이고 Cook 이 꺼져 있다.
            Assert.AreEqual("1/1", Kitchen.GetIngredientText(SaladRow, 0));
            Assert.IsFalse(Kitchen.IsIngredientLacking(SaladRow, 0), "다 있는 재료가 모자람의 색이다");
            Assert.AreEqual("1/2", Kitchen.GetIngredientText(SaladRow, 1));
            Assert.IsTrue(Kitchen.IsIngredientLacking(SaladRow, 1), "모자란 재료가 모자람의 색이 아니다");
            Assert.IsFalse(Kitchen.IsRowCookable(SaladRow), "재료가 모자란 줄의 Cook 이 켜져 있다");

            // 같은 재료를 쓰는 다른 줄도 같은 가방을 본다.
            Assert.AreEqual("1/2", Kitchen.GetIngredientText(CatnipCookieRow, 0));
            Assert.IsTrue(Kitchen.IsIngredientLacking(CatnipCookieRow, 0), "모자란 재료가 모자람의 색이 아니다");

            Assert.IsTrue(Cooking.CanCook(FishSkewerRow));
            Assert.IsFalse(Cooking.CanCook(SaladRow));

            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator Cook_WithIngredients_RemovesThemAndAddsDish()
        {
            // M11 S6: 앞 네 칸이 찬 가방이다 (도구 두 칸 대신 낚싯대). 요리가 "번호가 가장 낮은 빈 칸"인 받은 칸에 드는 것을 본다.
            yield return LoadKitchen(true, PlayModeTestHelpers.PackedBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, 1),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, 1)));
            yield return OpenKitchen();
            Assert.IsTrue(Kitchen.IsRowCookable(PuddingRow), "전제: 재료가 다 있는 줄의 Cook 이 켜져 있다");

            RequestCook(PuddingRow);

            // 요청한 그 호출 안에서 재료가 빠지고 요리가 번호가 가장 낮은 빈 칸에 들어온다.
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.EggItemId), "재료가 가방에 남아 있다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.MilkItemId), "재료가 가방에 남아 있다");
            AssertSlot(FirstExtraSlot, PlayModeTestHelpers.PuddingItemId, 1);
            AssertSlot(SecondExtraSlot, string.Empty, 0);
            AssertNotice(CookedText);

            // 창의 줄이 다시 채워지고 창은 떠 있는 채다.
            Assert.AreEqual("0/1", Kitchen.GetIngredientText(PuddingRow, 0));
            Assert.AreEqual("0/1", Kitchen.GetIngredientText(PuddingRow, 1));
            Assert.IsFalse(Kitchen.IsRowCookable(PuddingRow), "재료를 다 쓴 줄의 Cook 이 켜져 있다");
            Assert.IsTrue(Kitchen.IsOpen, "조리했더니 요리 창이 닫혔다");

            // 핫바도 따라 바뀐다. 요리가 들어온 칸과 재료가 빠져 빈 칸.
            Assert.AreEqual(PlayModeTestHelpers.PuddingItemId, Hotbar.GetItemId(FirstExtraSlot), "핫바의 요리 칸");
            Assert.IsTrue(Hotbar.HasIcon(FirstExtraSlot), "핫바의 요리 칸에 그림이 없다");
            Assert.AreEqual("1", Hotbar.GetCountText(FirstExtraSlot), "핫바의 요리의 수");
            Assert.AreEqual(string.Empty, Hotbar.GetItemId(SecondExtraSlot), "핫바의 빈 칸에 아이템이 남아 있다");
            Assert.IsFalse(Hotbar.HasIcon(SecondExtraSlot), "핫바의 빈 칸에 그림이 남아 있다");

            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator Cook_Twice_SecondFailsAndChangesNothing()
        {
            yield return LoadKitchen(true, PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, 5)));

            Assert.IsTrue(Cooking.Cook(FishSkewerRow), "재료가 다 있는데 조리가 false 다");
            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.MinnowItemId), "남은 재료");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "만든 요리");

            Notice.Advance(NoticeGoneSeconds);
            Assert.IsFalse(Notice.IsVisible, "전제: 첫 조리의 안내가 내려갔다");
            string[] snapshot = SnapshotBag();

            // 남은 재료로는 하나를 더 만들 수 없다. 일부만 빠지지 않는다.
            Assert.IsFalse(Cooking.Cook(FishSkewerRow), "재료가 모자란데 조리가 true 다");

            AssertBagUnchanged(snapshot, "재료가 모자란 조리가 가방을 바꿨다");
            Assert.IsFalse(Notice.IsVisible, "재료가 모자란 조리에 안내가 떴다");
        }

        [UnityTest]
        public IEnumerator Cook_Repeatedly_RefreshesRowUntilIngredientsRunOut()
        {
            yield return LoadKitchen(true, PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, 6)));
            yield return OpenKitchen();

            RequestCook(FishSkewerRow);

            Assert.AreEqual("3/3", Kitchen.GetIngredientText(FishSkewerRow, 0));
            Assert.IsTrue(Kitchen.IsRowCookable(FishSkewerRow), "재료가 남았는데 Cook 이 꺼졌다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId));

            RequestCook(FishSkewerRow);

            Assert.AreEqual("0/3", Kitchen.GetIngredientText(FishSkewerRow, 0));
            Assert.IsFalse(Kitchen.IsRowCookable(FishSkewerRow), "재료를 다 썼는데 Cook 이 켜져 있다");
            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId));
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.MinnowItemId));

            // 꺼진 버튼의 요청이 와도 주인이 다시 본다.
            RequestCook(FishSkewerRow);

            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "재료 없이 요리가 늘었다");

            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator Cook_MissingOneIngredient_ChangesNothingAndShowsNoNotice()
        {
            // 재료 셋 가운데 우유가 없다.
            yield return LoadKitchen(true, PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(CarrotItemId, 2),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, 1)));
            string[] snapshot = SnapshotBag();

            Assert.IsFalse(Cooking.Cook(CarrotCakeRow), "재료 하나가 없는데 조리가 true 다");

            AssertBagUnchanged(snapshot, "재료가 모자란 조리가 있는 재료를 가져갔다");
            Assert.IsFalse(Notice.IsVisible, "재료가 모자란 조리에 안내가 떴다");
        }

        [UnityTest]
        public IEnumerator Cook_FullBagNoSlotFrees_ShowsBagFullAndChangesNothing()
        {
            // 재료 칸에서 일부만 빠진다. 그 칸은 비지 않으므로 요리가 들어갈 자리가 없다.
            yield return LoadKitchen(true, PlayModeTestHelpers.FullBagJson(
                -1, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, 5)));
            string[] snapshot = SnapshotBag();

            Assert.IsFalse(Cooking.Cook(FishSkewerRow), "자리가 없는데 조리가 true 다");

            AssertBagUnchanged(snapshot, "자리가 없는 조리가 가방을 바꿨다");
            Assert.AreEqual(5, Bag.CountOf(PlayModeTestHelpers.MinnowItemId));
            AssertNotice(BagFullNoticeText);
        }

        [UnityTest]
        public IEnumerator Cook_FullBagIngredientSlotFrees_PutsDishInFreedSlot()
        {
            // 재료 칸이 통째로 빈다. 그 칸이 요리의 자리가 된다.
            yield return LoadKitchen(true, PlayModeTestHelpers.FullBagJson(
                -1, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, 3)));

            Assert.IsTrue(Cooking.Cook(FishSkewerRow), "재료 칸이 비는데 조리가 false 다");

            AssertSlot(0, PlayModeTestHelpers.FishSkewerItemId, 1);
            Assert.AreEqual(RodsInFullBag, Bag.CountOf(PlayModeTestHelpers.RodItemId), "다른 칸이 바뀌었다");
            AssertNotice(CookedText);
        }

        [UnityTest]
        public IEnumerator Cook_FullBagSecondIngredientSlotFrees_PutsDishInThatSlot()
        {
            // 첫 재료(Catnip 2)는 칸에서 일부만 빠지고 둘째 재료(Egg 1)의 칸이 통째로 빈다. 그 칸이 요리의 자리가 된다.
            yield return LoadKitchen(true, PlayModeTestHelpers.FullBagJson(
                -1,
                PlayModeTestHelpers.SlotJson(CatnipItemId, 3),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, 1)));

            Assert.IsTrue(Cooking.Cook(CatnipCookieRow), "둘째 재료의 칸이 비는데 조리가 false 다");

            AssertSlot(0, CatnipItemId, 1);
            AssertSlot(1, PlayModeTestHelpers.CatnipCookieItemId, 1);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.EggItemId), "재료가 가방에 남아 있다");
            Assert.AreEqual(RodsInFullBag - 1, Bag.CountOf(PlayModeTestHelpers.RodItemId), "다른 칸이 바뀌었다");
            AssertNotice(CookedText);
        }

        [UnityTest]
        public IEnumerator Cook_FullBagWithDishStack_StacksDish()
        {
            // 빈 칸은 없지만 같은 요리의 묶음에 자리가 있다.
            yield return LoadKitchen(true, PlayModeTestHelpers.FullBagJson(
                -1,
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.FishSkewerItemId, 4),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, 5)));

            Assert.IsTrue(Cooking.Cook(FishSkewerRow), "요리의 묶음에 자리가 있는데 조리가 false 다");

            AssertSlot(0, PlayModeTestHelpers.FishSkewerItemId, 5);
            AssertSlot(1, PlayModeTestHelpers.MinnowItemId, 2);
        }

        [UnityTest]
        public IEnumerator Cook_IngredientInTwoSlots_TakesLowestSlotFirst()
        {
            // M11 S6: 앞 네 칸이 찬 가방이다 (도구 두 칸 대신 낚싯대). 요리가 "번호가 가장 낮은 빈 칸"인 받은 칸에 드는 것을 본다.
            yield return LoadKitchen(true, PlayModeTestHelpers.PackedBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, 1),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, 1),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, 1)));

            Assert.IsTrue(Cooking.Cook(PuddingRow));

            // 앞 칸의 달걀이 먼저 나간다. 그 칸이 비었다가 요리가 들어온다.
            AssertSlot(FirstExtraSlot, PlayModeTestHelpers.PuddingItemId, 1);
            AssertSlot(SecondExtraSlot, string.Empty, 0);
            AssertSlot(ThirdExtraSlot, PlayModeTestHelpers.EggItemId, 1);
        }

        [UnityTest]
        public IEnumerator Cook_Success_ClearsSelection()
        {
            // M11 S6: 앞 네 칸이 찬 가방이다 (도구 두 칸 대신 낚싯대). 요리가 "번호가 가장 낮은 빈 칸"인 받은 칸에 드는 것을 본다.
            yield return LoadKitchen(true, PlayModeTestHelpers.PackedBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, 3)));
            SelectItem(PlayModeTestHelpers.MinnowItemId);
            Assert.AreEqual(FirstExtraSlot, Bag.SelectedIndex, "전제: 재료의 칸을 골랐다");

            Assert.IsTrue(Cooking.Cook(FishSkewerRow));

            // 선택은 번호다. 고른 재료 칸이 비고 그 칸에 요리가 들어오면 고른 것이 요리가 되므로, 만들면 선택을 푼다.
            AssertSlot(FirstExtraSlot, PlayModeTestHelpers.FishSkewerItemId, 1);
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "조리한 뒤에 핫바의 선택이 남아 있다");
            Assert.IsTrue(Bag.SelectedItem == null, "조리한 뒤에 고른 것이 있다");

            // 고른 것이 없으므로 자기 칸의 탭이 방금 만든 요리를 먹지 않는다.
            UseOwnCell();
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "선택이 풀렸는데 만든 요리를 먹었다");
        }

        [UnityTest]
        public IEnumerator Cook_SelectionOnOtherSlot_AlsoClears()
        {
            yield return LoadKitchen(true, PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, 3)));
            // M11 S6: 호미 대신 낚싯대를 고른다. 재료가 아닌 칸이면 되므로 같은 것을 본다.
            SelectRod();
            yield return OpenKitchen();

            // 창의 Cook 을 누른 것과 같은 길이다. 재료가 아닌 칸을 골랐어도 풀린다.
            RequestCook(FishSkewerRow);

            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "전제: 요리를 만들었다");
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "조리한 뒤에 핫바의 선택이 남아 있다");

            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator Cook_MissingIngredient_KeepsSelection()
        {
            // 재료 셋 가운데 둘이 모자란다.
            yield return LoadKitchen(true, PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, 1)));
            SelectItem(PlayModeTestHelpers.MinnowItemId);

            Assert.IsFalse(Cooking.Cook(FishSkewerRow), "전제: 재료가 모자라 만들지 못했다");

            Assert.AreEqual(FirstExtraSlot, Bag.SelectedIndex, "실패한 조리가 선택을 풀었다");
        }

        [UnityTest]
        public IEnumerator Cook_FullBag_KeepsSelection()
        {
            // 재료 칸에서 일부만 빠져 요리가 들어갈 자리가 없다.
            yield return LoadKitchen(true, PlayModeTestHelpers.FullBagJson(
                -1, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, 5)));
            SelectItem(PlayModeTestHelpers.MinnowItemId);
            int selected = Bag.SelectedIndex;

            Assert.IsFalse(Cooking.Cook(FishSkewerRow), "전제: 자리가 없어 만들지 못했다");

            Assert.AreEqual(selected, Bag.SelectedIndex, "실패한 조리가 선택을 풀었다");
            AssertNotice(BagFullNoticeText);
        }

        [UnityTest]
        public IEnumerator Cook_LeavesToolsSeedsAndOtherProduce()
        {
            yield return LoadKitchen(true, PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, 3),
                PlayModeTestHelpers.SlotJson(PumpkinItemId, 2),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CarpItemId, 1),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.PuddingItemId, 1)));

            Assert.IsTrue(Cooking.Cook(FishSkewerRow));

            // 레시피의 재료만 나간다.
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.MinnowItemId), "재료가 가방에 남아 있다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "만든 요리");

            // 도구, 씨앗, 다른 수확물과 물고기, 다른 요리는 그대로다.
            // M11 S6: 도구는 낚싯대로 본다 (호미·물뿌리개의 수를 세지 않는다).
            Assert.AreEqual(StarterSeedCount, Bag.CountOf(CatnipSeedsItemId));
            Assert.AreEqual(StarterSeedCount, Bag.CountOf(CarrotSeedsItemId));
            Assert.AreEqual(2, Bag.CountOf(PumpkinItemId));
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CarpItemId));
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.PuddingItemId));
            Assert.AreEqual(StarterToolCount, Bag.CountOf(PlayModeTestHelpers.RodItemId));
        }

        [UnityTest]
        public IEnumerator Cook_IndexOutOfRange_ReturnsFalseAndChangesNothing()
        {
            yield return LoadKitchen(true, PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, 3)));
            string[] snapshot = SnapshotBag();

            Assert.IsFalse(Cooking.Cook(-1), "없는 번호의 조리가 true 다");
            Assert.IsFalse(Cooking.Cook(RecipeCount), "없는 번호의 조리가 true 다");
            Assert.IsFalse(Cooking.CanCook(-1));
            Assert.IsFalse(Cooking.CanCook(RecipeCount));

            AssertBagUnchanged(snapshot, "없는 번호의 조리가 가방을 바꿨다");
        }

        [UnityTest]
        public IEnumerator CookButton_WhenKitchenClosed_PublishesNothing()
        {
            yield return LoadKitchen(true, PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, 3)));
            Assert.IsFalse(Kitchen.IsOpen, "전제: 요리 창이 닫혀 있다");
            string[] snapshot = SnapshotBag();

            // 꺼진 창의 버튼도 코드로는 눌린다. 이름이 같은 버튼이 줄마다 있어 그 줄에서 직접 찾는다.
            Button cookButton = KitchenRow(FishSkewerRow).GetComponentInChildren<Button>(true);
            Assert.IsTrue(cookButton != null, "줄에 버튼이 없다");
            Assert.AreEqual(CookButtonName, cookButton.name);
            cookButton.onClick.Invoke();

            AssertBagUnchanged(snapshot, "닫힌 창의 Cook 이 조리했다");
            Assert.IsFalse(Notice.IsVisible, "닫힌 창의 Cook 에 안내가 떴다");

            // 막는 것은 창이다. 주인은 창이 닫혀 있어도 만든다.
            Assert.IsTrue(Cooking.Cook(FishSkewerRow), "창이 닫혀 있다고 주인이 만들지 않았다");
        }

        [UnityTest]
        public IEnumerator Kitchen_CloseAndReopen_ShowsCurrentBagAndCooksAgain()
        {
            // M11 S6: 앞 네 칸이 찬 가방이다 (도구 두 칸 대신 낚싯대). 요리가 "번호가 가장 낮은 빈 칸"인 받은 칸에 드는 것을 본다.
            yield return LoadKitchen(true, PlayModeTestHelpers.PackedBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, 7),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, 1),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, 1)));
            yield return OpenKitchen();

            RequestCook(FishSkewerRow);

            Assert.AreEqual("4/3", Kitchen.GetIngredientText(FishSkewerRow, 0));
            Assert.IsTrue(Kitchen.IsRowCookable(FishSkewerRow));
            AssertSlot(FourthExtraSlot, PlayModeTestHelpers.FishSkewerItemId, 1);
            yield return CloseKitchen();

            // 닫힌 사이에 창을 거치지 않고 가방이 바뀐다 (출하, 선물, 납품이 그렇다).
            Assert.IsTrue(Bag.TryRemoveAt(FirstExtraSlot, 3), "전제: 가방에서 재료를 뺐다");
            yield return OpenKitchen();

            // 다시 연 창은 지금의 가방을 보인다. 닫기 전의 글자가 남아 있지 않다.
            Assert.AreEqual("1/3", Kitchen.GetIngredientText(FishSkewerRow, 0));
            Assert.IsTrue(Kitchen.IsIngredientLacking(FishSkewerRow, 0), "모자란 재료가 모자람의 색이 아니다");
            Assert.IsFalse(Kitchen.IsRowCookable(FishSkewerRow), "재료가 모자란 줄의 Cook 이 켜져 있다");
            Assert.AreEqual("1/1", Kitchen.GetIngredientText(PuddingRow, 0));
            Assert.AreEqual("1/1", Kitchen.GetIngredientText(PuddingRow, 1));
            Assert.IsTrue(Kitchen.IsRowCookable(PuddingRow));

            string[] snapshot = SnapshotBag();
            RequestCook(FishSkewerRow);
            AssertBagUnchanged(snapshot, "재료가 모자란 줄의 요청이 가방을 바꿨다");

            // 다시 연 창에서도 만들어진다.
            RequestCook(PuddingRow);

            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.PuddingItemId));
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.EggItemId));
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.MilkItemId));
            Assert.AreEqual("0/1", Kitchen.GetIngredientText(PuddingRow, 0));
            Assert.AreEqual("0/1", Kitchen.GetIngredientText(PuddingRow, 1));

            yield return CloseKitchen();
            Assert.IsFalse(Cycle.IsBusy, "창을 닫았는데 흐름이 잠긴 채다");
        }

        [UnityTest]
        public IEnumerator KitchenOpen_AwayDays_WaitUntilClosed()
        {
            yield return LoadKitchen(true, null);

            // 틈을 만들기 전에 시계를 한 번 보게 한다.
            Cycle.Advance(0f);
            yield return OpenKitchen();

            // 창이 떠 있는 동안 실제 시각이 하루만큼 건너뛴다. 넘길 날은 창이 닫힐 때까지 기다린다.
            Now += PlayModeTestHelpers.AwayDaySeconds;
            Cycle.Advance(0f);

            Assert.AreEqual(FirstDay, Cycle.Day, "요리 창이 떠 있는데 날이 넘어갔다");
            Assert.IsFalse(SummaryPanel.IsOpen, "요리 창이 떠 있는데 정산 패널이 떴다");
            Assert.IsTrue(Kitchen.IsOpen, "요리 창이 닫혔다");

            PlayModeTestHelpers.Click(Kitchen, CloseButtonName);
            yield return WaitForAwaySummary();

            Assert.AreEqual(SecondDay, Cycle.Day, "창을 닫았는데 기다리던 날이 넘어가지 않았다");
            Assert.IsFalse(Kitchen.IsOpen, "그동안 화면이 떴는데 요리 창이 열려 있다");
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator KitchenAndOtherFlows_DoNotOpenTogether()
        {
            yield return LoadKitchen(true, null);
            yield return OpenShop();

            RequestKitchen();

            Assert.IsFalse(Kitchen.IsOpen, "가게 창이 떠 있는데 요리 창이 떴다");
            yield return CloseShop();
            yield return OpenKitchen();

            RequestShop();
            RequestBoard();

            Assert.IsFalse(Shop.IsOpen, "요리 창이 떠 있는데 가게 창이 떴다");
            Assert.IsFalse(Board.IsOpen, "요리 창이 떠 있는데 게시판 창이 떴다");
            Assert.IsTrue(Kitchen.IsOpen, "다른 창의 요청에 요리 창이 닫혔다");
            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator Cook_ChainDishes_UseTheAteliersGoods()
        {
            // 사슬의 끝 (M11b S14): 공방의 치즈와 절임 달걀이 화덕의 재료다. 창의 맨 아랫줄 둘을 진짜 버튼으로 누른다.
            yield return LoadKitchen(true, PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CheeseItemId, 2),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, 2),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.PickledEggItemId, 1),
                PlayModeTestHelpers.SlotJson(CabbageItemId, 1)));
            yield return OpenKitchen();
            Assert.IsTrue(Kitchen.IsRowCookable(CheeseOmeletRow), "재료가 있는데 오믈렛의 Cook 이 꺼져 있다");
            Assert.IsTrue(Kitchen.IsRowCookable(EggSaladRow), "재료가 있는데 달걀 샐러드의 Cook 이 꺼져 있다");

            PlayModeTestHelpers.Click(KitchenRow(CheeseOmeletRow).transform, CookButtonName);
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CheeseOmeletItemId), "오믈렛이 가방에 들지 않았다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CheeseItemId), "치즈가 하나 줄지 않았다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.EggItemId), "달걀이 둘 줄지 않았다");
            Assert.IsFalse(Kitchen.IsRowCookable(CheeseOmeletRow), "달걀이 없는데 오믈렛의 Cook 이 켜져 있다");

            PlayModeTestHelpers.Click(KitchenRow(EggSaladRow).transform, CookButtonName);
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.EggSaladItemId), "달걀 샐러드가 가방에 들지 않았다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.PickledEggItemId), "절임 달걀이 줄지 않았다");
            Assert.AreEqual(0, Bag.CountOf(CabbageItemId), "양배추가 줄지 않았다");
            Assert.IsTrue(Kitchen.IsRowEatable(CheeseOmeletRow), "가진 오믈렛의 Eat 이 꺼져 있다");
            Assert.IsTrue(Kitchen.IsRowEatable(EggSaladRow), "가진 달걀 샐러드의 Eat 이 꺼져 있다");
            AssertNotice(CookedText);
            LogAssert.NoUnexpectedReceived();
            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator Cook_ShortRecipeAfterLongOne_UsesOnlyItsOwnLines()
        {
            yield return LoadKitchen(true, PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(CarrotItemId, 2),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, 2),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, 2),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, 3)));

            // 재료가 셋인 레시피.
            Assert.IsTrue(Cooking.Cook(CarrotCakeRow));
            Assert.AreEqual(0, Bag.CountOf(CarrotItemId));
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.EggItemId));
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.MilkItemId));
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CarrotCakeItemId));

            // 그 뒤의 재료가 하나인 레시피. 앞선 레시피의 재료(달걀, 우유)를 다시 가져가지 않는다.
            Assert.IsTrue(Cooking.Cook(FishSkewerRow));

            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.MinnowItemId));
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId));
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.EggItemId), "짧은 레시피가 앞선 레시피의 재료를 가져갔다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.MilkItemId), "짧은 레시피가 앞선 레시피의 재료를 가져갔다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CarrotCakeItemId));
            AssertNotice(CookedText);
            LogAssert.NoUnexpectedReceived();
        }

        // 그 줄 아래의 그림에 든 스프라이트의 이름. 그림이 비어 있으면 실패한다.
        private string RowSpriteName(int row, string childPath)
        {
            Transform child = KitchenRow(row).transform.Find(childPath);
            Assert.IsTrue(child != null, "줄 아래에 없다: " + childPath);
            Assert.IsTrue(child.TryGetComponent(out Image image), childPath + " 에 Image 가 없다");
            Assert.IsTrue(image.sprite != null, childPath + " 에 그림이 없다");
            return image.sprite.name;
        }

        private void AssertSlot(int index, string itemId, int count)
        {
            string slot = "칸 " + index.ToString(CultureInfo.InvariantCulture);
            Assert.AreEqual(itemId, Bag.GetItemId(index), slot + " 의 아이템");
            Assert.AreEqual(count, Bag.GetCount(index), slot + " 의 수");
        }

        private void AssertNotice(string text)
        {
            Assert.IsTrue(Notice.IsVisible, "안내가 뜨지 않았다: " + text);
            Assert.AreEqual(text, Notice.Text);
        }
    }
}
