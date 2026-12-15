using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 가방 열두 칸과 낚싯대를 Game 씬에서 확인한다: 새 게임의 끝 칸, 여덟 칸이던 때의 저장("inventory" 버전 1)을 읽는 길,
    /// 괭이와 물뿌리개가 든 버전 2 를 읽는 길, 지금 버전(3)을 적힌 그대로 읽는 길, 낚싯대가 출하되지 않는 것. 전부 [정지] 다.
    /// M11 S7 (§9 171): 새 게임의 가방에 괭이와 물뿌리개가 없고, 버전 2 까지의 저장은 그 두 칸만 비워 읽는다.
    /// 옛 골든의 글자는 고치지 않았다. 그것을 읽은 가방과 다시 쓴 글자의 기대만 바꿨다.
    /// </summary>
    public sealed class BagTwelveTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string ClockSectionId = "clock";
        private const string WorldSectionId = "world";
        private const string InventorySectionId = "inventory";

        private const string HoeItemId = "Hoe";
        private const string WateringCanItemId = "WateringCan";
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CarrotSeedsItemId = "CarrotSeeds";
        private const string PumpkinSeedsItemId = "PumpkinSeeds";
        private const string CatnipItemId = "Catnip";
        private const string CarrotItemId = "Carrot";
        private const string PumpkinItemId = "Pumpkin";
        private const string NoItemId = "";
        private const string NoCountText = "";

        private const string NothingToShipText = "Nothing to ship";

        // 섹션 "inventory" 버전 1 의 골든 문자열 (FarmSaveLoadTests 의 것과 글자까지 같다). 여덟 칸이고 고른 칸은 1 이다. 고치지 않는다.
        private const string GoldenV1InventoryText = "{\"_slots\":[{\"_itemId\":\"Hoe\",\"_count\":1},{\"_itemId\":\"WateringCan\",\"_count\":1},{\"_itemId\":\"CatnipSeeds\",\"_count\":5},{\"_itemId\":\"CarrotSeeds\",\"_count\":6},{\"_itemId\":\"PumpkinSeeds\",\"_count\":6},{\"_itemId\":\"Catnip\",\"_count\":2},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0}],\"_selectedIndex\":1}";

        // 위의 저장을 읽은 뒤 다시 쓴 모양 (버전 3): 괭이와 물뿌리개의 두 칸이 비고, 골든의 나머지 칸, 빈 칸 셋, 끝 칸에 낚싯대.
        // 고른 칸은 물뿌리개가 있던 칸이었으므로 고른 것이 없다 (M11 R2).
        private const string GoldenV1AsTwelveSlotsText = "{\"_slots\":[{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"CatnipSeeds\",\"_count\":5},{\"_itemId\":\"CarrotSeeds\",\"_count\":6},{\"_itemId\":\"PumpkinSeeds\",\"_count\":6},{\"_itemId\":\"Catnip\",\"_count\":2},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"FishingRod\",\"_count\":1}],\"_selectedIndex\":-1}";

        // 섹션 "inventory" 버전 2 의 골든 문자열: 새 게임의 가방에서 고른 칸만 낚싯대의 칸으로 바꿨다. 한 번 통과한 뒤에는 고치지 않는다.
        private const string GoldenV2InventoryText = "{\"_slots\":[{\"_itemId\":\"Hoe\",\"_count\":1},{\"_itemId\":\"WateringCan\",\"_count\":1},{\"_itemId\":\"CatnipSeeds\",\"_count\":6},{\"_itemId\":\"CarrotSeeds\",\"_count\":6},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"FishingRod\",\"_count\":1}],\"_selectedIndex\":11}";

        // 위의 버전 2 골든을 읽은 뒤 다시 쓴 모양 (버전 3): 괭이와 물뿌리개의 두 칸만 비고 씨앗과 낚싯대의 칸, 고른 칸이 그대로다.
        private const string GoldenV2AsVersionThreeText = "{\"_slots\":[{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"CatnipSeeds\",\"_count\":6},{\"_itemId\":\"CarrotSeeds\",\"_count\":6},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"FishingRod\",\"_count\":1}],\"_selectedIndex\":11}";

        // 섹션 "inventory" 버전 3 의 골든 문자열: 새 게임의 가방 그대로다 (씨앗 두 가지, 빈 칸 아홉, 끝 칸에 낚싯대, 고른 칸 없음). 한 번 통과한 뒤에는 고치지 않는다.
        private const string GoldenV3NewGameText = "{\"_slots\":[{\"_itemId\":\"CatnipSeeds\",\"_count\":6},{\"_itemId\":\"CarrotSeeds\",\"_count\":6},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"FishingRod\",\"_count\":1}],\"_selectedIndex\":-1}";

        // 저장 파일에 "inventory" 섹션이 버전 3 으로 적힌 모양.
        private const string InventoryVersionThreeText = "\"_id\":\"inventory\",\"_version\":3";

        // 가방을 고쳐 읽었을 때의 경고 (InventoryController). 옮김은 고쳐 읽는 것이 아니라서 이 경고가 나면 안 된다.
        private const string RestoreAdjustedLogText = "[Inventory] RestoreAdjusted";

        // 골든의 가방: 칸 0·1 에 괭이와 물뿌리개 (읽으면 빈다), 칸 2 에 Catnip 씨앗 다섯, 칸 4 에 호박 씨앗 여섯, 칸 5 에 Catnip 둘, 칸 6 부터 빈 칸.
        // 고른 칸은 1 (물뿌리개가 있던 칸) 이다.
        private const int HoeSlot = 0;
        private const int WateringCanSlot = 1;
        private const int CatnipSeedsSlot = 2;
        private const int CarrotSeedsSlot = 3;
        private const int PumpkinSeedsSlot = 4;
        private const int GoldenCatnipSlot = 5;
        private const int GoldenFirstEmptySlot = 6;

        // 지금 버전으로 심는 가방의 앞 두 칸.
        private const int FirstSlot = 0;
        private const int SecondSlot = 1;
        private const int GoldenCatnipSeedCount = 5;
        private const int GoldenCatnipCount = 2;

        // 새 게임의 가방: 칸 0·1 이 씨앗 두 가지, 칸 2 부터 낚싯대의 칸 앞까지 빈 칸.
        private const int NewGameFirstEmptySlot = 2;

        // 버전 2 의 골든(옛 새 게임의 가방): 칸 0~3 이 시작 물품이었다. 칸 4 부터 낚싯대의 칸 앞까지 빈 칸.
        private const int StarterFirstEmptySlot = 4;
        private const int ToolCount = 1;
        private const int StarterSeedCount = 6;
        private const int EmptyCount = 0;

        // 가방이 여덟 칸이던 때의 칸 수와, 그 여덟 칸을 채우는 수확물의 수.
        private const int LegacySlotCount = 8;
        private const int CarriedProduceCount = 3;

        // 도구를 옮겨 둔 버전 2 의 가방에서 물뿌리개와 괭이가 있던 칸.
        private const int MovedWateringCanSlot = 4;
        private const int MovedHoeSlot = 7;

        private readonly Vector2Int _start = new Vector2Int(7, 2);

        [UnityTest]
        public IEnumerator Start_NewGame_HasSeedsAndRodButNoFarmTools()
        {
            yield return LoadGameFrozen();

            Assert.AreEqual(PlayModeTestHelpers.BagSlotCount, Bag.SlotCount, "가방의 칸 수");
            Assert.AreEqual(0, Bag.CountOf(HoeItemId), "새 게임의 가방에 괭이가 있다");
            Assert.AreEqual(0, Bag.CountOf(WateringCanItemId), "새 게임의 가방에 물뿌리개가 있다");
            AssertSlot(FirstSlot, CatnipSeedsItemId, StarterSeedCount);
            AssertSlot(SecondSlot, CarrotSeedsItemId, StarterSeedCount);
            AssertEmptyBetween(NewGameFirstEmptySlot, PlayModeTestHelpers.RodSlot);
            AssertSlot(PlayModeTestHelpers.RodSlot, PlayModeTestHelpers.RodItemId, ToolCount);
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "새 게임은 고른 칸이 없다");

            // 낚싯대는 쌓이지 않는 도구라 아이콘만 보이고 수량 글자가 없다.
            Assert.AreEqual(PlayModeTestHelpers.RodItemId, Hotbar.GetItemId(PlayModeTestHelpers.RodSlot), "핫바의 끝 칸에 보이는 아이템");
            Assert.IsTrue(Hotbar.HasIcon(PlayModeTestHelpers.RodSlot), "핫바의 끝 칸에 낚싯대의 아이콘이 보이지 않는다");
            Assert.AreEqual(NoCountText, Hotbar.GetCountText(PlayModeTestHelpers.RodSlot), "낚싯대에 수량 글자가 보인다");

            // 새 게임의 저장은 버전 3 이고 그 글자가 골든이다.
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            StringAssert.Contains(InventoryVersionThreeText, File.ReadAllText(PlayModeTestHelpers.SaveFilePath(SaveDirectory)));
            Assert.AreEqual(GoldenV3NewGameText, PlayModeTestHelpers.ReadSection(SaveDirectory, InventorySectionId));
        }

        [UnityTest]
        public IEnumerator Relaunch_V1EightSlotBag_KeepsSlotsAndGrantsRodLast()
        {
            yield return LoadLegacy(GoldenV1InventoryText);

            AssertGoldenV1BagWithRod();

            // 낚싯대를 넣어 주는 것은 고쳐 읽은 것이 아니다. 경고도 오류도 없다.
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Relaunch_CurrentBagWithoutRod_DoesNotGrant()
        {
            // M11 S6: 앞 두 칸은 호미·물뿌리개 대신 씨앗 둘이다. 지금 버전으로 심는 가방이라 곧 없어질 도구를 담지 않는다.
            // 지키는 것은 그대로다: 낚싯대 없이 적힌 지금 버전의 가방에 낚싯대를 넣어 주지 않는다.
            string bag = PlayModeTestHelpers.InventoryJson(
                Inventory.NoSelection,
                PlayModeTestHelpers.SlotJson(CatnipSeedsItemId, StarterSeedCount),
                PlayModeTestHelpers.SlotJson(CarrotSeedsItemId, StarterSeedCount));
            yield return LoadCurrent(bag);

            // 지금 버전(3)의 저장은 적힌 그대로 읽는다. 낚싯대는 버전 1 의 저장에만 넣어 준다.
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.RodItemId), "지금 버전의 저장에 낚싯대를 넣어 줬다");
            AssertSlot(FirstSlot, CatnipSeedsItemId, StarterSeedCount);
            AssertSlot(SecondSlot, CarrotSeedsItemId, StarterSeedCount);
            AssertEmptyBetween(SecondSlot + 1, Bag.SlotCount);
        }

        [UnityTest]
        public IEnumerator Relaunch_V1FullOfEightItems_StillGrantsRod()
        {
            // 여덟 칸이 전부 찬 저장. 그때의 가방에는 빈 칸이 없었지만 지금의 가방에는 뒤에 네 칸이 더 있다.
            string[] slots =
            {
                PlayModeTestHelpers.SlotJson(HoeItemId, ToolCount),
                PlayModeTestHelpers.SlotJson(WateringCanItemId, ToolCount),
                PlayModeTestHelpers.SlotJson(CatnipSeedsItemId, StarterSeedCount),
                PlayModeTestHelpers.SlotJson(CarrotSeedsItemId, StarterSeedCount),
                PlayModeTestHelpers.SlotJson(PumpkinSeedsItemId, StarterSeedCount),
                PlayModeTestHelpers.SlotJson(CatnipItemId, CarriedProduceCount),
                PlayModeTestHelpers.SlotJson(CarrotItemId, CarriedProduceCount),
                PlayModeTestHelpers.SlotJson(PumpkinItemId, CarriedProduceCount),
            };
            Assert.AreEqual(LegacySlotCount, slots.Length, "준비: 여덟 칸짜리 저장");
            yield return LoadLegacy(
                "{\"_slots\":[" + string.Join(",", slots) + "],\"_selectedIndex\":"
                + Inventory.NoSelection.ToString(CultureInfo.InvariantCulture) + "}");

            // 괭이와 물뿌리개의 칸이 비어도 낚싯대는 예전처럼 번호가 가장 높은 빈 칸(끝 칸)에 든다. 비워진 앞 칸으로 가지 않는다.
            AssertSlot(HoeSlot, NoItemId, EmptyCount);
            AssertSlot(WateringCanSlot, NoItemId, EmptyCount);
            AssertSlot(PumpkinSeedsSlot, PumpkinSeedsItemId, StarterSeedCount);
            AssertSlot(LegacySlotCount - 1, PumpkinItemId, CarriedProduceCount);
            AssertEmptyBetween(LegacySlotCount, PlayModeTestHelpers.RodSlot);
            AssertSlot(PlayModeTestHelpers.RodSlot, PlayModeTestHelpers.RodItemId, ToolCount);
        }

        [UnityTest]
        public IEnumerator Save_AfterV1Load_WritesTwelveSlotsAsVersionThree()
        {
            yield return LoadLegacy(GoldenV1InventoryText);
            AssertGoldenV1BagWithRod();

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            // 다음 저장부터는 지금 버전(3)이다. 그래야 다시 읽을 때 낚싯대를 또 넣어 주지 않는다.
            string fileText = File.ReadAllText(PlayModeTestHelpers.SaveFilePath(SaveDirectory));
            StringAssert.Contains(InventoryVersionThreeText, fileText);
            Assert.AreEqual(GoldenV1AsTwelveSlotsText, PlayModeTestHelpers.ReadSection(SaveDirectory, InventorySectionId));
        }

        [UnityTest]
        public IEnumerator Relaunch_GoldenV2Inventory_ClearsOnlyToolSlotsAndRoundTripsAsVersionThree()
        {
            var warnings = new List<string>();
            Application.LogCallback collect = (condition, stackTrace, type) =>
            {
                if (type == LogType.Warning)
                {
                    warnings.Add(condition);
                }
            };
            Application.logMessageReceived += collect;
            try
            {
                yield return LoadToolBag(GoldenV2InventoryText);
            }
            finally
            {
                Application.logMessageReceived -= collect;
            }

            // 괭이와 물뿌리개의 두 칸만 빈다. 씨앗과 낚싯대의 칸, 수, 고른 칸은 그대로다.
            AssertGoldenV2BagWithoutTools();

            // 옮김은 고쳐 읽은 것이 아니다. 오류도, "가방을 고쳤다"는 경고도 없다.
            LogAssert.NoUnexpectedReceived();
            foreach (string warning in warnings)
            {
                StringAssert.DoesNotContain(RestoreAdjustedLogText, warning);
            }

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            // 다시 쓰면 버전 3 이다 (옛 빌드가 이 파일에 두 도구를 다시 적지 못한다).
            StringAssert.Contains(InventoryVersionThreeText, File.ReadAllText(PlayModeTestHelpers.SaveFilePath(SaveDirectory)));
            Assert.AreEqual(GoldenV2AsVersionThreeText, PlayModeTestHelpers.ReadSection(SaveDirectory, InventorySectionId));

            // 그 버전 3 을 다시 읽고 다시 써도 같다 (왕복).
            yield return Relaunch(SceneNames.Game);
            AssertGoldenV2BagWithoutTools();
            Assert.IsTrue(Saver.SaveNow(), "두 번째 저장을 하지 못했다");
            Assert.AreEqual(GoldenV2AsVersionThreeText, PlayModeTestHelpers.ReadSection(SaveDirectory, InventorySectionId));
        }

        [UnityTest]
        public IEnumerator Relaunch_V2ToolsMovedAndSelected_ClearsThemWhereverTheyAre()
        {
            // 도구를 옮겨 둔 버전 2 의 가방: 물뿌리개가 칸 4, 괭이가 칸 7 이고 고른 칸이 괭이다. 낚싯대는 없다 (버전 2 에는 넣어 주지 않는다).
            string bag = PlayModeTestHelpers.InventoryJson(
                MovedHoeSlot,
                PlayModeTestHelpers.SlotJson(CarrotItemId, CarriedProduceCount),
                PlayModeTestHelpers.SlotJson(NoItemId, EmptyCount),
                PlayModeTestHelpers.SlotJson(CatnipSeedsItemId, GoldenCatnipSeedCount),
                PlayModeTestHelpers.SlotJson(NoItemId, EmptyCount),
                PlayModeTestHelpers.SlotJson(WateringCanItemId, ToolCount),
                PlayModeTestHelpers.SlotJson(PumpkinItemId, CarriedProduceCount),
                PlayModeTestHelpers.SlotJson(NoItemId, EmptyCount),
                PlayModeTestHelpers.SlotJson(HoeItemId, ToolCount),
                PlayModeTestHelpers.SlotJson(CatnipItemId, GoldenCatnipCount));
            yield return LoadToolBag(bag);

            // 칸을 당기지 않는다: 다른 아이템은 제자리고, 도구가 있던 칸만 빈다.
            AssertSlot(0, CarrotItemId, CarriedProduceCount);
            AssertSlot(1, NoItemId, EmptyCount);
            AssertSlot(2, CatnipSeedsItemId, GoldenCatnipSeedCount);
            AssertSlot(3, NoItemId, EmptyCount);
            AssertSlot(MovedWateringCanSlot, NoItemId, EmptyCount);
            AssertSlot(5, PumpkinItemId, CarriedProduceCount);
            AssertSlot(6, NoItemId, EmptyCount);
            AssertSlot(MovedHoeSlot, NoItemId, EmptyCount);
            AssertSlot(8, CatnipItemId, GoldenCatnipCount);
            AssertEmptyBetween(9, Bag.SlotCount);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.RodItemId), "버전 2 의 저장에 낚싯대를 넣어 줬다");

            // 고른 칸이 비워진 도구의 칸이다. 새 게임처럼 고른 것이 없는 상태로 읽는다 (M11 R2. 빈손은 밭일을 다 한다).
            AssertNothingSelected();
            Assert.IsFalse(Hotbar.HasIcon(MovedHoeSlot), "비워진 칸에 아이콘이 남았다");
            Assert.IsFalse(Hotbar.HasIcon(MovedWateringCanSlot), "비워진 칸에 아이콘이 남았다");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Relaunch_V2HoeInFirstSlotSelected_StartsWithNothingSelectedAndNextItemIsNotHeld()
        {
            // M10d 의 흔한 저장: 괭이가 첫 칸에 있고 그것을 든 채로 껐다. 그 칸은 비워진다.
            string bag = PlayModeTestHelpers.InventoryJson(
                FirstSlot,
                PlayModeTestHelpers.SlotJson(HoeItemId, ToolCount),
                PlayModeTestHelpers.SlotJson(WateringCanItemId, ToolCount),
                PlayModeTestHelpers.SlotJson(CatnipSeedsItemId, GoldenCatnipSeedCount));
            yield return LoadToolBag(bag);

            // 빈 칸에 선택 표시가 남지 않고, 접힌 핫바는 새 게임처럼 가방 그림이다 (빈 카드가 아니다).
            AssertNothingSelected();
            Assert.IsTrue(Hotbar.IsBagShown, "고른 것이 없는데 접힌 핫바에 가방 그림이 없다");
            Assert.IsTrue(Hotbar.HeldIcon == null, "고른 것이 없는데 접힌 핫바에 든 것의 그림이 있다");

            // 처음 얻는 새 아이템은 가장 낮은 빈 칸 (괭이가 있던 칸) 에 들어간다. 고르지 않았으므로 든 것이 되지 않는다.
            ItemCatalog catalog = PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>();
            Assert.IsTrue(catalog.TryGetItem(CarrotItemId, out ItemDefinition carrot), "카탈로그에 당근이 없다");
            Assert.IsTrue(Bag.TryAdd(carrot, CarriedProduceCount), "가방에 넣지 못했다");
            yield return null;
            AssertSlot(FirstSlot, CarrotItemId, CarriedProduceCount);
            AssertNothingSelected();
            Assert.IsTrue(Hotbar.IsBagShown, "새 아이템이 들어오자 접힌 핫바가 든 것으로 바뀌었다");

            // 다시 써도 고른 것이 없다.
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            StringAssert.EndsWith(
                "\"_selectedIndex\":-1}", PlayModeTestHelpers.ReadSection(SaveDirectory, InventorySectionId), "다시 쓴 가방의 고른 칸");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ShipRequested_RodSelected_KeepsRodAndShipsNothing()
        {
            yield return LoadGameFrozen();
            SelectItem(PlayModeTestHelpers.RodItemId);
            Assert.AreEqual(PlayModeTestHelpers.RodSlot, Bag.SelectedIndex, "전제: 낚싯대의 칸을 골랐다");
            string bagBefore = Bag.CaptureState();

            RequestShip();

            // 낚싯대는 고른 칸이어도 상자에 가지 않는다.
            Assert.AreEqual(0, Economy.ShippedCount, "옮길 것이 없는데 상자에 무언가 들었다");
            Assert.AreEqual(bagBefore, Bag.CaptureState(), "옮길 것이 없는데 가방이 바뀌었다");
            AssertSlot(PlayModeTestHelpers.RodSlot, PlayModeTestHelpers.RodItemId, ToolCount);
            Assert.IsTrue(Notice.IsVisible, "옮길 것이 없다는 안내가 뜨지 않았다");
            Assert.AreEqual(NothingToShipText, Notice.Text);
        }

        [UnityTest]
        public IEnumerator HotbarSlotTapped_LastSlot_SelectsRod()
        {
            yield return LoadGameFrozen();

            TapSlot(PlayModeTestHelpers.RodSlot);

            Assert.AreEqual(PlayModeTestHelpers.RodSlot, Bag.SelectedIndex, "탭한 끝 칸이 골라지지 않았다");
            Assert.IsTrue(Bag.SelectedItem != null, "고른 칸의 아이템 정의가 없다");
            Assert.AreEqual(ItemKind.FishingRod, Bag.SelectedItem.Kind, "끝 칸의 아이템의 종류");
            for (int i = 0; i < Hotbar.SlotCount; i++)
            {
                Assert.AreEqual(i == PlayModeTestHelpers.RodSlot, Hotbar.IsSelected(i), SlotLabel(i) + " 의 선택 표시");
            }
        }

        // 가방이 여덟 칸이고 낚싯대가 없던 때의 저장(모든 섹션이 버전 1)을 심고 [정지] 로 이어 한다.
        private IEnumerator LoadLegacy(string inventoryJson)
        {
            FreezeTime();
            PlayModeTestHelpers.WriteLegacySave(
                SaveDirectory,
                Now,
                ClockSectionId,
                PlayModeTestHelpers.ClockJson(SeededDay, SeededMinute),
                WorldSectionId,
                PlayModeTestHelpers.WorldJson(VillageRegionId, _start.x, _start.y),
                InventorySectionId,
                inventoryJson);
            yield return Relaunch(SceneNames.Game);
        }

        // 괭이와 물뿌리개가 아이템이던 때의 저장("inventory" 버전 2, 나머지는 지금 버전)을 심고 [정지] 로 이어 한다.
        private IEnumerator LoadToolBag(string inventoryJson)
        {
            FreezeTime();
            PlayModeTestHelpers.WriteSaveWithToolBag(
                SaveDirectory,
                Now,
                ClockSectionId,
                PlayModeTestHelpers.ClockJson(SeededDay, SeededMinute),
                WorldSectionId,
                PlayModeTestHelpers.WorldJson(VillageRegionId, _start.x, _start.y),
                InventorySectionId,
                inventoryJson);
            yield return Relaunch(SceneNames.Game);
        }

        // 지금의 저장("inventory" 버전 3)을 심고 [정지] 로 이어 한다.
        private IEnumerator LoadCurrent(string inventoryJson)
        {
            FreezeTime();
            PlayModeTestHelpers.WriteSave(
                SaveDirectory,
                Now,
                ClockSectionId,
                PlayModeTestHelpers.ClockJson(SeededDay, SeededMinute),
                WorldSectionId,
                PlayModeTestHelpers.WorldJson(VillageRegionId, _start.x, _start.y),
                InventorySectionId,
                inventoryJson);
            yield return Relaunch(SceneNames.Game);
        }

        // 버전 2 의 골든을 읽은 가방: 괭이와 물뿌리개의 두 칸만 비고, 씨앗 두 칸과 끝 칸의 낚싯대, 고른 칸(낚싯대)이 그대로다.
        private void AssertGoldenV2BagWithoutTools()
        {
            Assert.AreEqual(PlayModeTestHelpers.BagSlotCount, Bag.SlotCount, "가방의 칸 수");
            Assert.AreEqual(0, Bag.CountOf(HoeItemId) + Bag.CountOf(WateringCanItemId), "없앤 도구가 가방에 남았다");
            AssertSlot(HoeSlot, NoItemId, EmptyCount);
            AssertSlot(WateringCanSlot, NoItemId, EmptyCount);
            AssertSlot(CatnipSeedsSlot, CatnipSeedsItemId, StarterSeedCount);
            AssertSlot(CarrotSeedsSlot, CarrotSeedsItemId, StarterSeedCount);
            AssertEmptyBetween(StarterFirstEmptySlot, PlayModeTestHelpers.RodSlot);
            AssertSlot(PlayModeTestHelpers.RodSlot, PlayModeTestHelpers.RodItemId, ToolCount);
            Assert.AreEqual(PlayModeTestHelpers.RodSlot, Bag.SelectedIndex, "고른 칸");
        }

        // 골든의 여덟 칸 가운데 괭이와 물뿌리개의 두 칸만 비고 나머지는 그대로다. 그 뒤는 빈 칸 셋과 끝 칸의 낚싯대다.
        private void AssertGoldenV1BagWithRod()
        {
            Assert.AreEqual(PlayModeTestHelpers.BagSlotCount, Bag.SlotCount, "가방의 칸 수");
            Assert.AreEqual(0, Bag.CountOf(HoeItemId) + Bag.CountOf(WateringCanItemId), "없앤 도구가 가방에 남았다");
            AssertSlot(HoeSlot, NoItemId, EmptyCount);
            AssertSlot(WateringCanSlot, NoItemId, EmptyCount);
            AssertSlot(CatnipSeedsSlot, CatnipSeedsItemId, GoldenCatnipSeedCount);
            AssertSlot(CarrotSeedsSlot, CarrotSeedsItemId, StarterSeedCount);
            AssertSlot(PumpkinSeedsSlot, PumpkinSeedsItemId, StarterSeedCount);
            AssertSlot(GoldenCatnipSlot, CatnipItemId, GoldenCatnipCount);
            AssertEmptyBetween(GoldenFirstEmptySlot, PlayModeTestHelpers.RodSlot);
            AssertSlot(PlayModeTestHelpers.RodSlot, PlayModeTestHelpers.RodItemId, ToolCount);

            // 골든의 고른 칸은 물뿌리개가 있던 칸 1 이다. 그 칸이 비워졌으므로 고른 것이 없다 (M11 R2).
            AssertNothingSelected();
        }

        // 가방에도 핫바에도 고른 칸이 없다 (새 게임과 같은 상태).
        private void AssertNothingSelected()
        {
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "가방의 고른 칸");
            Assert.IsTrue(Bag.SelectedItem == null, "고른 것이 없는데 든 것이 있다");
            Assert.AreEqual(Inventory.NoSelection, Hotbar.SelectedIndex, "핫바의 고른 칸");
            for (int i = 0; i < Hotbar.SlotCount; i++)
            {
                Assert.IsFalse(Hotbar.IsSelected(i), SlotLabel(i) + " 에 선택 표시가 남았다");
            }
        }

        private static string SlotLabel(int index)
        {
            return "칸 " + index.ToString(CultureInfo.InvariantCulture);
        }

        private void AssertSlot(int index, string itemId, int count)
        {
            Assert.AreEqual(itemId, Bag.GetItemId(index), SlotLabel(index) + " 의 아이템");
            Assert.AreEqual(count, Bag.GetCount(index), SlotLabel(index) + " 의 수량");
        }

        // first 부터 end 앞까지가 전부 빈 칸이다.
        private void AssertEmptyBetween(int first, int end)
        {
            for (int i = first; i < end; i++)
            {
                AssertSlot(i, NoItemId, EmptyCount);
            }
        }
    }
}
