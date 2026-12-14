using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 작업대를 Game 씬에서 확인한다: 가구 창이 작업대의 모양으로 뜨고, 줄의 재료 수와 버튼이 가방을 따르고, 제작이 가방에서 빼고 넣는 것.
    /// 제작은 전부 아니면 전무다: 재료가 다 있고 만든 뒤의 가방에 자리가 있을 때만 재료가 빠지고 가구 하나가 들어온다.
    /// 가방은 저장을 심어 만들고 집의 작업대 앞 (2, 5) 에서 시작한다. 만든 뒤에 걷거나 놓는 테스트 둘만 시간을 흘리고 나머지는 [정지] 다:
    /// [정지] 에서는 고양이가 작업대에 도착하지 못하므로 창을 버스의 요청으로 연다.
    /// </summary>
    public sealed class DecorCraftTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string StartSpawnId = "Start";

        private const string CatnipItemId = "Catnip";
        private const string PumpkinItemId = "Pumpkin";

        // 레시피의 번호. 작업대의 줄 순서와 같다.
        private const int CatnipPillowRow = 0;
        private const int FishTankRow = 1;
        private const int PumpkinLampRow = 2;
        private const int PineTreeRow = 3;
        private const int RecipeCount = 4;

        // 레시피마다 재료는 두 줄이다. 가게의 첫 줄(의자)은 작업대의 첫 줄과 번호가 같다.
        private const int IngredientLineCount = 2;
        private const int FirstCost = 0;
        private const int SecondCost = 1;
        private const int ChairRow = 0;

        // 재료의 필요 수.
        private const int CatnipNeeded = 6;
        private const int CloverNeeded = 4;
        private const int MinnowNeeded = 6;
        private const int CarpNeeded = 2;
        private const int PumpkinNeeded = 2;
        private const int AcornNeeded = 3;
        private const int PineconeNeeded = 8;
        private const int MushroomNeeded = 2;

        // UI_Furniture/Content/Window/Row<번호> 아래의 이름.
        private const string RowIconName = "Icon";
        private const string IconNamePrefix = "SPR_Icon_";

        private const string CraftTitle = "Craft";
        private const string MakeText = "Make";

        // 새 게임의 가방: 칸 0 호미, 1 물뿌리개, 2~3 씨앗, 4 부터 받은 칸, 끝 칸에 낚싯대.
        private const int FirstExtraSlot = 4;

        // 가득 찬 가방에서 재료가 든 두 칸.
        private const int FullBagFirstSlot = 0;
        private const int FullBagSecondSlot = 1;

        private const int PlentyOfCoins = 9999;

        // 떠 있는 안내를 내릴 때 흘리는 실제 시간 (초). 안내는 1.5초 동안 뜬다.
        private const float NoticeGoneSeconds = 10f;

        // 집의 작업대(막힌 칸), 작업대 앞에 서는 칸, 문 앞(FromFarm), 걸어가야 닿는 열린 바닥.
        private readonly Vector2Int _craftTable = new Vector2Int(2, 6);
        private readonly Vector2Int _tableFront = new Vector2Int(2, 5);
        private readonly Vector2Int _entry = new Vector2Int(4, 1);
        private readonly Vector2Int _farFloor = new Vector2Int(4, 3);
        private readonly Vector2Int _walkTarget = new Vector2Int(3, 3);

        [UnityTest]
        public IEnumerator Request_OpensCraftWithFourRecipesAndMake()
        {
            string[] resultIds =
            {
                PlayModeTestHelpers.CatnipPillowItemId,
                PlayModeTestHelpers.FishTankItemId,
                PlayModeTestHelpers.PumpkinLampItemId,
                PlayModeTestHelpers.PineTreeItemId,
            };
            string[][] texts =
            {
                new[] { "0/6", "0/4" },
                new[] { "0/6", "0/2" },
                new[] { "0/2", "0/3" },
                new[] { "0/8", "0/2" },
            };

            yield return LoadCraft(true, _tableFront, PlayModeTestHelpers.StarterBagJson());
            Assert.IsFalse(FurnitureWindow.IsOpen, "전제: 가구 창이 닫혀 있다");

            RequestCraftTable();

            // 그 호출 안에서 창이 뜨고 잠긴다. 레시피는 처음부터 전부 보인다.
            Assert.IsTrue(FurnitureWindow.IsOpen, "요청했는데 가구 창이 뜨지 않았다");
            Assert.IsTrue(Cycle.IsBusy, "가구 창이 떴는데 흐름이 잠기지 않았다");
            Assert.IsFalse(Player.enabled, "가구 창이 떴는데 입력이 잠기지 않았다");
            Assert.AreEqual(CraftTitle, FurnitureWindow.TitleText, "작업대로 연 창의 제목");
            Assert.AreEqual(RecipeCount, FurnitureWindow.RowCount, "켜진 줄의 수");
            for (int row = 0; row < RecipeCount; row++)
            {
                string label = "줄 " + row.ToString(CultureInfo.InvariantCulture);
                Assert.IsTrue(FurnitureRow(row).gameObject.activeSelf, label + " 이 꺼져 있다");
                Assert.AreEqual(IngredientLineCount, FurnitureWindow.GetCostCount(row), label + " 의 값 칸 수");
                for (int slot = 0; slot < IngredientLineCount; slot++)
                {
                    string slotLabel = label + " 의 재료 " + slot.ToString(CultureInfo.InvariantCulture);
                    Assert.AreEqual(texts[row][slot], FurnitureWindow.GetCostText(row, slot), slotLabel + " 의 글자");
                    Assert.IsTrue(FurnitureWindow.IsCostLacking(row, slot), slotLabel + " 가 모자람의 색이 아니다");
                }

                Assert.AreEqual(MakeText, FurnitureWindow.GetButtonText(row), label + " 의 버튼");
                Assert.IsFalse(FurnitureWindow.IsRowEnabled(row), label + " 의 버튼이 켜져 있다");
                Assert.IsFalse(Decor.CanCraft(row), label + " 를 만들 수 있다고 한다");
                Assert.AreEqual(IconNamePrefix + resultIds[row], RowSpriteName(row), label + " 의 아이콘");
            }

            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Open_WithPartialMaterials_ShowsCountsAndDisablesMake()
        {
            // 재료 하나가 하나 모자라다: 모자란 재료만 모자람의 색이고 버튼이 꺼져 있다.
            yield return LoadCraft(true, _tableFront, PillowBag(CatnipNeeded, CloverNeeded - 1));
            yield return OpenCraft();

            Assert.AreEqual("6/6", FurnitureWindow.GetCostText(CatnipPillowRow, FirstCost));
            Assert.IsFalse(FurnitureWindow.IsCostLacking(CatnipPillowRow, FirstCost), "다 있는 재료가 모자람의 색이다");
            Assert.AreEqual("3/4", FurnitureWindow.GetCostText(CatnipPillowRow, SecondCost));
            Assert.IsTrue(FurnitureWindow.IsCostLacking(CatnipPillowRow, SecondCost), "모자란 재료가 모자람의 색이 아니다");
            Assert.IsFalse(FurnitureWindow.IsRowEnabled(CatnipPillowRow), "재료가 모자란 줄의 버튼이 켜져 있다");
            Assert.IsFalse(Decor.CanCraft(CatnipPillowRow));
            yield return CloseFurniture();

            // 필요 수와 같으면 켜진다.
            yield return LoadCraft(true, _tableFront, PillowBag(CatnipNeeded, CloverNeeded));
            yield return OpenCraft();

            Assert.AreEqual("4/4", FurnitureWindow.GetCostText(CatnipPillowRow, SecondCost));
            Assert.IsFalse(FurnitureWindow.IsCostLacking(CatnipPillowRow, SecondCost), "다 있는 재료가 모자람의 색이다");
            Assert.IsTrue(FurnitureWindow.IsRowEnabled(CatnipPillowRow), "재료가 다 있는 줄의 버튼이 꺼져 있다");
            Assert.IsTrue(Decor.CanCraft(CatnipPillowRow));
            Assert.IsFalse(FurnitureWindow.IsRowEnabled(FishTankRow), "재료가 없는 다른 줄의 버튼이 켜져 있다");
            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Craft_WithMaterials_ExchangesDeselectsAndNotifies()
        {
            yield return LoadCraft(true, _tableFront, TankBag(MinnowNeeded + 1, CarpNeeded));
            SelectItem(PlayModeTestHelpers.MinnowItemId);
            Assert.AreEqual(FirstExtraSlot, Bag.SelectedIndex, "전제: 재료의 칸을 골랐다");
            yield return OpenCraft();
            Assert.IsTrue(FurnitureWindow.IsRowEnabled(FishTankRow), "전제: 재료가 다 있는 줄이 켜져 있다");

            ClickOrder(FishTankRow);

            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.MinnowItemId), "재료가 필요 수만큼 빠지지 않았다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.CarpItemId), "재료가 필요 수만큼 빠지지 않았다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.FishTankItemId), "만든 가구가 가방에 들지 않았다");
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "만든 뒤에 선택이 풀리지 않았다");
            Assert.IsTrue(Notice.IsVisible, "만들었는데 안내가 뜨지 않았다");
            Assert.AreEqual(CraftedText, Notice.Text);

            // 떠 있는 창이 다시 채워진다.
            Assert.AreEqual("1/6", FurnitureWindow.GetCostText(FishTankRow, FirstCost));
            Assert.IsTrue(FurnitureWindow.IsCostLacking(FishTankRow, FirstCost), "모자라진 재료가 모자람의 색이 아니다");
            Assert.AreEqual("0/2", FurnitureWindow.GetCostText(FishTankRow, SecondCost));
            Assert.IsFalse(FurnitureWindow.IsRowEnabled(FishTankRow), "재료가 모자라졌는데 버튼이 켜져 있다");
            Assert.IsTrue(FurnitureWindow.IsOpen, "만들었는데 창이 닫혔다");

            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Craft_Repeated_UntilMaterialsRunOut()
        {
            yield return LoadCraft(true, _tableFront, PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.PineconeItemId, PineconeNeeded * 2),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MushroomItemId, MushroomNeeded * 2)));
            yield return OpenCraft();

            ClickOrder(PineTreeRow);
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.PineTreeItemId), "첫 번째를 만들지 못했다");
            Assert.IsTrue(FurnitureWindow.IsRowEnabled(PineTreeRow), "한 번 더 만들 재료가 있는데 버튼이 꺼졌다");
            ClickOrder(PineTreeRow);

            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.PineTreeItemId), "두 번째를 만들지 못했다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.PineconeItemId), "재료가 남았다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.MushroomItemId), "재료가 남았다");
            Assert.IsFalse(FurnitureWindow.IsRowEnabled(PineTreeRow), "재료가 떨어졌는데 버튼이 켜져 있다");

            // 앞의 안내를 내린 뒤에 본다. 세 번째는 아무것도 바꾸지 않고 안내도 없다.
            Notice.Advance(NoticeGoneSeconds);
            Assert.IsFalse(Notice.IsVisible, "전제: 앞의 안내가 내려갔다");
            string[] snapshot = SnapshotBag();

            ClickOrder(PineTreeRow);
            Assert.IsFalse(Decor.Craft(PineTreeRow), "재료가 없는데 만들었다고 한다");

            AssertBagUnchanged(snapshot, "재료가 없는데 가방이 바뀌었다");
            Assert.IsFalse(Notice.IsVisible, "재료가 없는데 안내가 다시 떴다");

            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Craft_LackingMaterials_ChangesNothingAndShowsNoNotice()
        {
            yield return LoadCraft(true, _tableFront, PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PumpkinItemId, PumpkinNeeded - 1),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.AcornItemId, AcornNeeded)));
            yield return OpenCraft();
            string[] snapshot = SnapshotBag();
            Assert.IsFalse(FurnitureWindow.IsRowEnabled(PumpkinLampRow), "전제: 재료가 모자란 줄이 꺼져 있다");

            // 꺼진 버튼도 코드로는 눌린다. 재료는 주인이 다시 본다.
            ClickOrder(PumpkinLampRow);

            AssertBagUnchanged(snapshot, "재료가 모자란데 가방이 바뀌었다");
            Assert.IsFalse(Notice.IsVisible, "재료가 모자랄 뿐인데 안내가 떴다");

            Assert.IsFalse(Decor.Craft(PumpkinLampRow), "재료가 모자란데 만들었다고 한다");

            AssertBagUnchanged(snapshot, "재료가 모자란데 가방이 바뀌었다 (직접 호출)");
            Assert.IsFalse(Notice.IsVisible, "재료가 모자랄 뿐인데 안내가 떴다 (직접 호출)");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.PumpkinLampItemId));

            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Craft_FullBagWithIngredientSlotsEmptied_Succeeds()
        {
            // 빈 칸은 없지만 재료가 통째로 빠지는 칸이 자리가 된다.
            yield return LoadCraft(true, _tableFront, PlayModeTestHelpers.FullBagJson(
                Inventory.NoSelection,
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, MinnowNeeded),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CarpItemId, CarpNeeded)));
            yield return OpenCraft();

            ClickOrder(FishTankRow);

            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.FishTankItemId), "재료의 칸이 비는데 만들지 못했다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.MinnowItemId));
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.CarpItemId));

            // 재료가 있던 두 칸 가운데 하나에 가구가 들고 하나는 빈다.
            int tankSlots = 0;
            int emptySlots = 0;
            for (int slot = FullBagFirstSlot; slot <= FullBagSecondSlot; slot++)
            {
                if (Bag.GetCount(slot) == 0)
                {
                    emptySlots++;
                }
                else if (Bag.GetItemId(slot) == PlayModeTestHelpers.FishTankItemId && Bag.GetCount(slot) == 1)
                {
                    tankSlots++;
                }
            }

            Assert.AreEqual(1, tankSlots, "재료가 있던 칸에 가구 하나가 들지 않았다");
            Assert.AreEqual(1, emptySlots, "재료가 있던 나머지 칸이 비지 않았다");
            Assert.AreEqual(CraftedText, Notice.Text);

            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Craft_FullBagWithNoRoom_ShowsBagFullAndKeepsEverything()
        {
            // 재료가 하나씩 남아 두 칸이 다 비지 않는다. 가구가 들 자리가 없다.
            yield return LoadCraft(true, _tableFront, PlayModeTestHelpers.FullBagJson(
                Inventory.NoSelection,
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, MinnowNeeded + 1),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CarpItemId, CarpNeeded + 1)));
            yield return OpenCraft();
            string[] snapshot = SnapshotBag();
            Assert.IsTrue(FurnitureWindow.IsRowEnabled(FishTankRow), "전제: 재료는 다 있어 버튼이 켜져 있다");

            ClickOrder(FishTankRow);

            Assert.IsTrue(Notice.IsVisible, "가방이 가득 찼는데 안내가 뜨지 않았다");
            Assert.AreEqual(BagFullNoticeText, Notice.Text);
            AssertBagUnchanged(snapshot, "만들지 못했는데 가방의 칸이 바뀌었다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.FishTankItemId));

            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Craft_FromSelectedIngredientSlot_NextActDoesNotPlace()
        {
            // M11 S6: 재료를 가방의 앞 칸에 둔다. 도구 두 칸이 빠진 시작 가방에서는 앞의 빈 칸이 고른 칸보다 낮아,
            // "비운 고른 칸이 번호가 가장 낮은 빈 칸이다"라는 이 시험의 전제를 도구 없이 세우려는 것이다.
            yield return LoadCraft(
                false,
                _tableFront,
                PlayModeTestHelpers.InventoryJson(
                    Inventory.NoSelection,
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, MinnowNeeded),
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CarpItemId, CarpNeeded)));
            Time.timeScale = FastTimeScale;
            SelectItem(PlayModeTestHelpers.MinnowItemId);
            int selectedSlot = Bag.SelectedIndex;
            yield return OpenCraft();

            ClickOrder(FishTankRow);

            // 고른 재료 칸이 비고 그 칸(번호가 가장 낮은 빈 칸)에 가구가 들어왔다. 선택은 풀려 있다.
            Assert.AreEqual(PlayModeTestHelpers.FishTankItemId, Bag.GetItemId(selectedSlot), "전제: 가구가 골라져 있던 칸에 들어왔다");
            Assert.AreEqual(1, Bag.GetCount(selectedSlot));
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "만든 뒤에 선택이 풀리지 않았다");
            yield return CloseFurniture();

            // 창을 닫고 누른 바닥의 동작은 할 일이 없다. 가구를 놓지 않는다.
            Assert.IsFalse(UseCell(_walkTarget), "바닥에 할 일이 없는데 동작이 일어났다");
            Assert.AreEqual(0, Decor.PieceCount, "바닥의 동작이 만든 가구를 놓았다");
            AssertNoPiece(_walkTarget);
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.FishTankItemId), "놓이지 않았는데 가구가 줄었다");
        }

        [UnityTest]
        public IEnumerator Craft_RowOutOfRange_ReturnsFalse()
        {
            yield return LoadCraft(true, _tableFront, PillowBag(CatnipNeeded, CloverNeeded));
            string[] snapshot = SnapshotBag();

            // 레시피는 0 부터 3 까지다.
            Assert.IsFalse(Decor.Craft(-1), "음수의 레시피로 만들었다고 한다");
            Assert.IsFalse(Decor.Craft(RecipeCount), "레시피 다음의 번호로 만들었다고 한다");
            Assert.IsFalse(Decor.Craft(99), "없는 레시피로 만들었다고 한다");
            Assert.IsFalse(Decor.CanCraft(RecipeCount), "레시피 다음의 번호를 만들 수 있다고 한다");
            Assert.IsFalse(Decor.CanCraft(-1), "음수의 레시피를 만들 수 있다고 한다");

            AssertBagUnchanged(snapshot, "없는 레시피인데 가방이 바뀌었다");
            Assert.IsFalse(Notice.IsVisible, "없는 레시피인데 안내가 떴다");
        }

        [UnityTest]
        public IEnumerator CloseAndReopen_AfterBagChanges_ShowsNewCounts()
        {
            yield return LoadCraft(true, _tableFront, PillowBag(CatnipNeeded, CloverNeeded));
            yield return OpenCraft();
            ClickOrder(CatnipPillowRow);
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CatnipPillowItemId), "전제: 방석을 만들었다");
            yield return CloseFurniture();

            // 닫힌 사이에 가방이 바뀐다. 레시피의 둘째 재료가 클로버다.
            ItemDefinition clover = DecorData.GetRecipe(CatnipPillowRow).GetIngredient(SecondCost);
            Assert.AreEqual(PlayModeTestHelpers.CloverItemId, clover.Id, "전제: 첫 레시피의 둘째 재료");
            Assert.IsTrue(Bag.TryAdd(clover, 2), "전제: 클로버 둘을 넣었다");

            yield return OpenCraft();

            Assert.AreEqual("0/6", FurnitureWindow.GetCostText(CatnipPillowRow, FirstCost), "다시 연 창의 첫 재료");
            Assert.AreEqual("2/4", FurnitureWindow.GetCostText(CatnipPillowRow, SecondCost), "다시 연 창의 둘째 재료");
            Assert.IsTrue(FurnitureWindow.IsCostLacking(CatnipPillowRow, SecondCost), "모자란 재료가 모자람의 색이 아니다");
            Assert.IsFalse(FurnitureWindow.IsRowEnabled(CatnipPillowRow), "재료가 모자란데 버튼이 켜져 있다");

            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Orders_FollowTheOpenWindow_ShopNeverCraftsAndCraftNeverBuys()
        {
            yield return LoadCraft(
                true,
                _tableFront,
                PillowBag(CatnipNeeded, CloverNeeded),
                "economy",
                PlayModeTestHelpers.EconomyJson(PlentyOfCoins));
            yield return OpenCraft();

            // 작업대의 첫 줄은 방석이다. 재화가 넉넉해도 의자를 사지 않는다.
            ClickOrder(CatnipPillowRow);

            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CatnipPillowItemId), "작업대에서 만들지 못했다");
            Assert.AreEqual(PlentyOfCoins, Economy.Coins, "작업대의 주문이 재화를 줄였다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "작업대의 주문이 의자를 샀다");
            yield return CloseFurniture();

            // 같은 재료를 한 번 더 채워 둔다. 가게의 첫 줄은 의자다. 재료가 있어도 방석을 만들지 않는다.
            RecipeDefinition recipe = DecorData.GetRecipe(CatnipPillowRow);
            Assert.IsTrue(Bag.TryAdd(recipe.GetIngredient(FirstCost), CatnipNeeded), "전제: 재료를 다시 채웠다");
            Assert.IsTrue(Bag.TryAdd(recipe.GetIngredient(SecondCost), CloverNeeded), "전제: 재료를 다시 채웠다");
            Assert.IsTrue(Decor.CanCraft(CatnipPillowRow), "전제: 방석을 한 번 더 만들 재료가 있다");
            Assert.IsTrue(World.WarpTo(VillageRegionId, StartSpawnId), "마을로 옮기지 못했다");
            yield return OpenFurnitureShop();

            ClickOrder(ChairRow);

            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "가게에서 사지 못했다");
            Assert.AreEqual(PlentyOfCoins - PlayModeTestHelpers.ChairPrice, Economy.Coins, "가게의 주문이 값만큼 줄이지 않았다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CatnipPillowItemId), "가게의 주문이 방석을 만들었다");
            Assert.AreEqual(CatnipNeeded, Bag.CountOf(CatnipItemId), "가게의 주문이 재료를 뺐다");
            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator CraftAtHome_ThenPlace_EndToEnd()
        {
            yield return LoadCraft(false, _entry, PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PumpkinItemId, PumpkinNeeded),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.AcornItemId, AcornNeeded)));
            Time.timeScale = FastTimeScale;

            // 작업대를 탭하면 그 앞까지 걸어가 창이 작업대의 모양으로 뜬다.
            Assert.IsTrue(UseCell(_craftTable), "작업대 옆까지 가는 길을 찾지 못했다");
            Assert.IsTrue(FurnitureWindow.IsOpen, "탭한 프레임에 창이 뜨지 않았다 (M10c S2)");
            yield return PlayModeTestHelpers.WaitUntil(() => FurnitureWindow.IsOpen, "작업대 옆까지 걸어가 가구 창이 뜸");
            Assert.AreEqual(CraftTitle, FurnitureWindow.TitleText, "작업대에서 연 창의 제목");
            // M10c S2: 창은 탭한 프레임에 뜨고 고양이는 창 뒤에서 걸어온다. 선 뒤에 칸을 본다.
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 대상 옆에 도착함");
            Assert.AreEqual(_tableFront, PlayerCell, "작업대 바로 아래의 칸에 서야 한다");

            ClickOrder(PumpkinLampRow);

            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.PumpkinLampItemId), "호박등을 만들지 못했다");
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "만든 뒤에 선택이 풀리지 않았다");
            yield return CloseFurniture();

            // 만든 가구를 골라 열린 바닥에 놓는다. 닿지 않는 칸이라 걸어가서 놓는다.
            SelectItem(PlayModeTestHelpers.PumpkinLampItemId);
            Assert.IsTrue(UseCell(_farFloor), "열린 바닥의 동작이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(() => Decor.PieceCount == 1, "만든 호박등이 집의 바닥에 놓임");

            AssertPiece(_farFloor, PlayModeTestHelpers.PumpkinLampItemId);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.PumpkinLampItemId), "놓은 가구가 가방에 남았다");
        }

        // 저장을 심고 집의 그 칸에서 시작한다. 조각은 없다.
        private IEnumerator LoadCraft(bool isFrozen, Vector2Int catCell, string inventoryJson, params string[] extraSections)
        {
            yield return LoadHome(isFrozen, catCell, inventoryJson, extraSections);
            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "전제: 집에서 시작한다");
            Assert.AreEqual(catCell, PlayerCell, "전제: 고양이가 심은 칸에 있다");
            Assert.AreEqual(0, Decor.PieceCount, "전제: 조각이 없다");
        }

        // 시작 물품 뒤의 두 칸에 방석의 재료(캣닢, 클로버)를 든 가방. 고른 칸은 없다.
        private static string PillowBag(int catnip, int clover)
        {
            return PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(CatnipItemId, catnip),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CloverItemId, clover));
        }

        // 시작 물품 뒤의 두 칸에 어항의 재료(잔챙이, 잉어)를 든 가방. 고른 칸은 없다.
        private static string TankBag(int minnow, int carp)
        {
            return PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, minnow),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CarpItemId, carp));
        }

        // 그 줄의 아이콘에 든 스프라이트의 이름. 없으면 실패한다.
        private string RowSpriteName(int row)
        {
            Transform icon = FurnitureRow(row).Find(RowIconName);
            Assert.IsTrue(icon != null, "줄 아래에 아이콘이 없다: " + RowIconName);
            Sprite sprite = icon.GetComponent<Image>().sprite;
            Assert.IsTrue(sprite != null, "줄의 아이콘에 그림이 없다: " + row.ToString(CultureInfo.InvariantCulture));
            return sprite.name;
        }
    }
}
