using System.Collections;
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
    /// 버전 2 를 적힌 그대로 읽는 길, 낚싯대가 출하되지 않는 것. 전부 [정지] 다.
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

        // 위의 저장을 읽은 뒤 다시 쓴 모양: 골든의 여덟 칸, 빈 칸 셋, 끝 칸에 낚싯대. 고른 칸은 그대로다.
        private const string GoldenV1AsTwelveSlotsText = "{\"_slots\":[{\"_itemId\":\"Hoe\",\"_count\":1},{\"_itemId\":\"WateringCan\",\"_count\":1},{\"_itemId\":\"CatnipSeeds\",\"_count\":5},{\"_itemId\":\"CarrotSeeds\",\"_count\":6},{\"_itemId\":\"PumpkinSeeds\",\"_count\":6},{\"_itemId\":\"Catnip\",\"_count\":2},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"FishingRod\",\"_count\":1}],\"_selectedIndex\":1}";

        // 섹션 "inventory" 버전 2 의 골든 문자열: 새 게임의 가방에서 고른 칸만 낚싯대의 칸으로 바꿨다. 한 번 통과한 뒤에는 고치지 않는다.
        private const string GoldenV2InventoryText = "{\"_slots\":[{\"_itemId\":\"Hoe\",\"_count\":1},{\"_itemId\":\"WateringCan\",\"_count\":1},{\"_itemId\":\"CatnipSeeds\",\"_count\":6},{\"_itemId\":\"CarrotSeeds\",\"_count\":6},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"FishingRod\",\"_count\":1}],\"_selectedIndex\":11}";

        // 저장 파일에 "inventory" 섹션이 버전 2 로 적힌 모양.
        private const string InventoryVersionTwoText = "\"_id\":\"inventory\",\"_version\":2";

        // 골든의 가방: 칸 2 에 Catnip 씨앗 다섯, 칸 4 에 호박 씨앗 여섯, 칸 5 에 Catnip 둘, 칸 6 부터 빈 칸. 고른 칸은 1 이다.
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
        private const int GoldenSelectedIndex = 1;
        private const int GoldenCatnipSeedCount = 5;
        private const int GoldenCatnipCount = 2;

        // 새 게임의 가방: 칸 0~3 이 시작 물품, 칸 4 부터 낚싯대의 칸 앞까지 빈 칸.
        private const int StarterFirstEmptySlot = 4;
        private const int ToolCount = 1;
        private const int StarterSeedCount = 6;
        private const int EmptyCount = 0;

        // 가방이 여덟 칸이던 때의 칸 수와, 그 여덟 칸을 채우는 수확물의 수.
        private const int LegacySlotCount = 8;
        private const int CarriedProduceCount = 3;

        private readonly Vector2Int _start = new Vector2Int(7, 2);

        [UnityTest]
        public IEnumerator Start_NewGame_PutsRodInLastSlotAndKeepsFirstFour()
        {
            yield return LoadGameFrozen();

            Assert.AreEqual(PlayModeTestHelpers.BagSlotCount, Bag.SlotCount, "가방의 칸 수");
            AssertSlot(HoeSlot, HoeItemId, ToolCount);
            AssertSlot(WateringCanSlot, WateringCanItemId, ToolCount);
            AssertSlot(CatnipSeedsSlot, CatnipSeedsItemId, StarterSeedCount);
            AssertSlot(CarrotSeedsSlot, CarrotSeedsItemId, StarterSeedCount);
            AssertEmptyBetween(StarterFirstEmptySlot, PlayModeTestHelpers.RodSlot);
            AssertSlot(PlayModeTestHelpers.RodSlot, PlayModeTestHelpers.RodItemId, ToolCount);
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "새 게임은 고른 칸이 없다");

            // 낚싯대는 쌓이지 않는 도구라 아이콘만 보이고 수량 글자가 없다.
            Assert.AreEqual(PlayModeTestHelpers.RodItemId, Hotbar.GetItemId(PlayModeTestHelpers.RodSlot), "핫바의 끝 칸에 보이는 아이템");
            Assert.IsTrue(Hotbar.HasIcon(PlayModeTestHelpers.RodSlot), "핫바의 끝 칸에 낚싯대의 아이콘이 보이지 않는다");
            Assert.AreEqual(NoCountText, Hotbar.GetCountText(PlayModeTestHelpers.RodSlot), "낚싯대에 수량 글자가 보인다");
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
        public IEnumerator Relaunch_V2BagWithoutRod_DoesNotGrant()
        {
            // M11 S6: 앞 두 칸은 호미·물뿌리개 대신 씨앗 둘이다. 지금 버전으로 심는 가방이라 곧 없어질 도구를 담지 않는다.
            // 지키는 것은 그대로다: 낚싯대 없이 적힌 지금 버전의 가방에 낚싯대를 넣어 주지 않는다.
            string bag = PlayModeTestHelpers.InventoryJson(
                Inventory.NoSelection,
                PlayModeTestHelpers.SlotJson(CatnipSeedsItemId, StarterSeedCount),
                PlayModeTestHelpers.SlotJson(CarrotSeedsItemId, StarterSeedCount));
            yield return LoadCurrent(bag);

            // 버전 2 의 저장은 적힌 그대로 읽는다.
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.RodItemId), "버전 2 의 저장에 낚싯대를 넣어 줬다");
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

            AssertSlot(HoeSlot, HoeItemId, ToolCount);
            AssertSlot(PumpkinSeedsSlot, PumpkinSeedsItemId, StarterSeedCount);
            AssertSlot(LegacySlotCount - 1, PumpkinItemId, CarriedProduceCount);
            AssertEmptyBetween(LegacySlotCount, PlayModeTestHelpers.RodSlot);
            AssertSlot(PlayModeTestHelpers.RodSlot, PlayModeTestHelpers.RodItemId, ToolCount);
        }

        [UnityTest]
        public IEnumerator Save_AfterV1Load_WritesTwelveSlotsAsVersionTwo()
        {
            yield return LoadLegacy(GoldenV1InventoryText);
            AssertGoldenV1BagWithRod();

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            // 다음 저장부터는 버전 2 다. 그래야 다시 읽을 때 낚싯대를 또 넣어 주지 않는다.
            string fileText = File.ReadAllText(PlayModeTestHelpers.SaveFilePath(SaveDirectory));
            StringAssert.Contains(InventoryVersionTwoText, fileText);
            Assert.AreEqual(GoldenV1AsTwelveSlotsText, PlayModeTestHelpers.ReadSection(SaveDirectory, InventorySectionId));
        }

        [UnityTest]
        public IEnumerator Relaunch_GoldenV2Inventory_RestoresAsWritten()
        {
            yield return LoadCurrent(GoldenV2InventoryText);

            AssertSlot(HoeSlot, HoeItemId, ToolCount);
            AssertSlot(WateringCanSlot, WateringCanItemId, ToolCount);
            AssertSlot(CatnipSeedsSlot, CatnipSeedsItemId, StarterSeedCount);
            AssertSlot(CarrotSeedsSlot, CarrotSeedsItemId, StarterSeedCount);
            AssertEmptyBetween(StarterFirstEmptySlot, PlayModeTestHelpers.RodSlot);
            AssertSlot(PlayModeTestHelpers.RodSlot, PlayModeTestHelpers.RodItemId, ToolCount);
            Assert.AreEqual(PlayModeTestHelpers.RodSlot, Bag.SelectedIndex, "고른 칸");
            LogAssert.NoUnexpectedReceived();

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            Assert.AreEqual(GoldenV2InventoryText, PlayModeTestHelpers.ReadSection(SaveDirectory, InventorySectionId));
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

        // 지금의 저장("inventory" 버전 2)을 심고 [정지] 로 이어 한다.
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

        // 골든의 여덟 칸과 고른 칸이 그대로고, 그 뒤는 빈 칸 셋과 끝 칸의 낚싯대다.
        private void AssertGoldenV1BagWithRod()
        {
            Assert.AreEqual(PlayModeTestHelpers.BagSlotCount, Bag.SlotCount, "가방의 칸 수");
            AssertSlot(HoeSlot, HoeItemId, ToolCount);
            AssertSlot(WateringCanSlot, WateringCanItemId, ToolCount);
            AssertSlot(CatnipSeedsSlot, CatnipSeedsItemId, GoldenCatnipSeedCount);
            AssertSlot(CarrotSeedsSlot, CarrotSeedsItemId, StarterSeedCount);
            AssertSlot(PumpkinSeedsSlot, PumpkinSeedsItemId, StarterSeedCount);
            AssertSlot(GoldenCatnipSlot, CatnipItemId, GoldenCatnipCount);
            AssertEmptyBetween(GoldenFirstEmptySlot, PlayModeTestHelpers.RodSlot);
            AssertSlot(PlayModeTestHelpers.RodSlot, PlayModeTestHelpers.RodItemId, ToolCount);
            Assert.AreEqual(GoldenSelectedIndex, Bag.SelectedIndex, "고른 칸");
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
