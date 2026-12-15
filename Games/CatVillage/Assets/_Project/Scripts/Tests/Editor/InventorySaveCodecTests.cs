using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 가방 모델과 "inventory" 섹션 DTO 사이의 변환과 복원 검증을 Unity 오브젝트 없이 확인한다.
    /// 최대 묶음은 가짜 규칙이 답한다: 낚싯대는 1, 씨앗과 수확물은 99, 그 밖은 모르는 아이템(0)이다 (지금의 카탈로그처럼 괭이와 물뿌리개를 모른다).
    /// M11 S7: 버전 2 까지의 저장은 괭이와 물뿌리개의 칸만 비워 읽는다. 옛 골든의 글자는 고치지 않고, 그것을 읽은 결과의 단언만 바꿨다.
    /// 옮김을 뺀 변이를 잡으려고 그 두 도구를 아직 아는 가짜 규칙(GetMaxStackWithFarmTools)으로도 읽어 본다.
    /// </summary>
    public sealed class InventorySaveCodecTests
    {
        // 칸 여덟 개(빈 칸 둘 포함)와 고른 칸 1. FarmSaveDataTests 의 골든과 같은 글자다.
        private const string InventoryGoldenV1 =
            "{\"_slots\":["
            + "{\"_itemId\":\"Hoe\",\"_count\":1},"
            + "{\"_itemId\":\"WateringCan\",\"_count\":1},"
            + "{\"_itemId\":\"CatnipSeeds\",\"_count\":5},"
            + "{\"_itemId\":\"CarrotSeeds\",\"_count\":6},"
            + "{\"_itemId\":\"PumpkinSeeds\",\"_count\":6},"
            + "{\"_itemId\":\"Catnip\",\"_count\":2},"
            + "{\"_itemId\":\"\",\"_count\":0},"
            + "{\"_itemId\":\"\",\"_count\":0}"
            + "],\"_selectedIndex\":1}";

        // 버전 2 의 새 게임 가방: 열두 칸, 시작 물품 넷, 빈 칸 일곱, 끝 칸에 낚싯대, 고른 칸 없음. 한 번 통과한 뒤에는 고치지 않는다.
        private const string InventoryGoldenV2 =
            "{\"_slots\":["
            + "{\"_itemId\":\"Hoe\",\"_count\":1},"
            + "{\"_itemId\":\"WateringCan\",\"_count\":1},"
            + "{\"_itemId\":\"CatnipSeeds\",\"_count\":6},"
            + "{\"_itemId\":\"CarrotSeeds\",\"_count\":6},"
            + "{\"_itemId\":\"\",\"_count\":0},"
            + "{\"_itemId\":\"\",\"_count\":0},"
            + "{\"_itemId\":\"\",\"_count\":0},"
            + "{\"_itemId\":\"\",\"_count\":0},"
            + "{\"_itemId\":\"\",\"_count\":0},"
            + "{\"_itemId\":\"\",\"_count\":0},"
            + "{\"_itemId\":\"\",\"_count\":0},"
            + "{\"_itemId\":\"FishingRod\",\"_count\":1}"
            + "],\"_selectedIndex\":-1}";

        // 버전 3 의 새 게임 가방: 열두 칸, 씨앗 두 가지, 빈 칸 아홉, 끝 칸에 낚싯대, 고른 칸 없음. 한 번 통과한 뒤에는 고치지 않는다.
        private const string InventoryGoldenV3 =
            "{\"_slots\":["
            + "{\"_itemId\":\"CatnipSeeds\",\"_count\":6},"
            + "{\"_itemId\":\"CarrotSeeds\",\"_count\":6},"
            + "{\"_itemId\":\"\",\"_count\":0},"
            + "{\"_itemId\":\"\",\"_count\":0},"
            + "{\"_itemId\":\"\",\"_count\":0},"
            + "{\"_itemId\":\"\",\"_count\":0},"
            + "{\"_itemId\":\"\",\"_count\":0},"
            + "{\"_itemId\":\"\",\"_count\":0},"
            + "{\"_itemId\":\"\",\"_count\":0},"
            + "{\"_itemId\":\"\",\"_count\":0},"
            + "{\"_itemId\":\"\",\"_count\":0},"
            + "{\"_itemId\":\"FishingRod\",\"_count\":1}"
            + "],\"_selectedIndex\":-1}";

        // 버전 2 의 골든을 읽은 가방을 다시 쓴 글자 (버전 3): 괭이와 물뿌리개의 두 칸만 비고 나머지 칸의 자리와 수가 그대로다 (골든은 고른 칸이 없다).
        private const string GoldenV2AsV3 =
            "{\"_slots\":["
            + "{\"_itemId\":\"\",\"_count\":0},"
            + "{\"_itemId\":\"\",\"_count\":0},"
            + "{\"_itemId\":\"CatnipSeeds\",\"_count\":6},"
            + "{\"_itemId\":\"CarrotSeeds\",\"_count\":6},"
            + "{\"_itemId\":\"\",\"_count\":0},"
            + "{\"_itemId\":\"\",\"_count\":0},"
            + "{\"_itemId\":\"\",\"_count\":0},"
            + "{\"_itemId\":\"\",\"_count\":0},"
            + "{\"_itemId\":\"\",\"_count\":0},"
            + "{\"_itemId\":\"\",\"_count\":0},"
            + "{\"_itemId\":\"\",\"_count\":0},"
            + "{\"_itemId\":\"FishingRod\",\"_count\":1}"
            + "],\"_selectedIndex\":-1}";

        // 칸 목록의 타입이 어긋난 섹션. JsonUtility 는 던지지 않고 빈 목록으로 읽는다.
        private const string WrongTypedSlotsJson = "{\"_slots\":3}";
        private const string EmptyObjectJson = "{}";

        private const string HoeId = "Hoe";
        private const string WateringCanId = "WateringCan";
        private const string CatnipSeedsId = "CatnipSeeds";
        private const string CarrotSeedsId = "CarrotSeeds";
        private const string PumpkinSeedsId = "PumpkinSeeds";
        private const string CatnipId = "Catnip";
        private const string CarrotId = "Carrot";
        private const string PumpkinId = "Pumpkin";
        private const string UnknownItemId = "Ghost";
        private const string SeedsSuffix = "Seeds";

        // 섹션의 버전. 1 은 여덟 칸, 2 는 열두 칸과 낚싯대, 3 은 괭이와 물뿌리개가 없다.
        private const int VersionOne = 1;
        private const int VersionTwo = 2;
        private const int CurrentVersion = 3;

        private const int ToolMaxStack = 1;
        private const int StackMaxStack = 99;
        private const int BagSlotCount = 8;
        private const int GoldenSelectedIndex = 1;

        // 버전 2 의 가방: 열두 칸이고 낚싯대가 끝 칸에 있다.
        private const int TwelveSlotCount = 12;
        private const string RodId = "FishingRod";
        private const int RodSlot = 11;

        // 가방 칸 수를 넘는 저장. 가방 칸 수를 줄인 뒤의 옛 저장에서 생긴다.
        private const int OverflowSlotCount = 10;

        // 여덟 칸 가방의 밖을 가리키는 고른 칸.
        private const int SelectedIndexBeyondBag = 9;

        // 최대 묶음을 넘는 수량.
        private const int OversizedCount = 500;

        [Test]
        public void Capture_EightSlots_MatchesGoldenV1()
        {
            var bag = new Inventory(BagSlotCount);
            bag.SetSlot(0, HoeId, 1);
            bag.SetSlot(1, WateringCanId, 1);
            bag.SetSlot(2, CatnipSeedsId, 5);
            bag.SetSlot(3, CarrotSeedsId, 6);
            bag.SetSlot(4, PumpkinSeedsId, 6);
            bag.SetSlot(5, CatnipId, 2);
            bag.SetSelection(GoldenSelectedIndex);

            string json = JsonUtility.ToJson(InventorySaveCodec.Capture(bag));

            Assert.AreEqual(InventoryGoldenV1, json);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Restore_GoldenV1_ClearsOnlyToolSlotsAndKeepsRest(bool catalogKnowsFarmTools)
        {
            var bag = new Inventory(BagSlotCount);

            int adjusted = InventorySaveCodec.Restore(
                JsonUtility.FromJson<InventorySaveData>(InventoryGoldenV1), bag, MaxStackRule(catalogKnowsFarmTools), VersionOne);

            // 괭이와 물뿌리개의 칸만 빈다. 고친 것으로 세지 않고, 다른 칸을 당기지 않는다.
            // 고른 칸은 물뿌리개가 있던 칸 1 이었다. 그 칸이 비워졌으므로 고른 것이 없는 상태로 읽는다 (M11 R2).
            Assert.AreEqual(0, adjusted);
            AssertSlot(bag, 0, string.Empty, 0);
            AssertSlot(bag, 1, string.Empty, 0);
            AssertSlot(bag, 2, CatnipSeedsId, 5);
            AssertSlot(bag, 3, CarrotSeedsId, 6);
            AssertSlot(bag, 4, PumpkinSeedsId, 6);
            AssertSlot(bag, 5, CatnipId, 2);
            AssertEmptyFrom(bag, 6);
            Assert.AreEqual(Inventory.NoSelection, bag.SelectedIndex);
        }

        [Test]
        public void Restore_EightSlotGoldenIntoTwelveSlots_KeepsOrderAndLeavesRestEmpty()
        {
            var bag = new Inventory(TwelveSlotCount);

            int adjusted = InventorySaveCodec.Restore(
                JsonUtility.FromJson<InventorySaveData>(InventoryGoldenV1), bag, GetMaxStack, VersionOne);

            // 저장에 없는 뒤 네 칸은 건드리지 않는다. 고친 것으로 세지도 않는다. 앞 두 칸(괭이, 물뿌리개)은 빈다.
            Assert.AreEqual(0, adjusted);
            Assert.AreEqual(TwelveSlotCount, bag.SlotCount);
            AssertSlot(bag, 0, string.Empty, 0);
            AssertSlot(bag, 1, string.Empty, 0);
            AssertSlot(bag, 2, CatnipSeedsId, 5);
            AssertSlot(bag, 3, CarrotSeedsId, 6);
            AssertSlot(bag, 4, PumpkinSeedsId, 6);
            AssertSlot(bag, 5, CatnipId, 2);
            AssertEmptyFrom(bag, 6);
            Assert.AreEqual(Inventory.NoSelection, bag.SelectedIndex, "고른 칸이 비워진 도구의 칸이면 고른 것이 없다");
        }

        [Test]
        public void Capture_TwelveSlotStarterBag_WritesGoldenV2Text()
        {
            var bag = new Inventory(TwelveSlotCount);
            bag.SetSlot(0, HoeId, 1);
            bag.SetSlot(1, WateringCanId, 1);
            bag.SetSlot(2, CatnipSeedsId, 6);
            bag.SetSlot(3, CarrotSeedsId, 6);
            bag.SetSlot(RodSlot, RodId, 1);

            string json = JsonUtility.ToJson(InventorySaveCodec.Capture(bag));

            Assert.AreEqual(InventoryGoldenV2, json);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Restore_GoldenV2Text_ClearsOnlyToolSlotsAndKeepsRodInLastSlot(bool catalogKnowsFarmTools)
        {
            var bag = new Inventory(TwelveSlotCount);

            int adjusted = InventorySaveCodec.Restore(
                JsonUtility.FromJson<InventorySaveData>(InventoryGoldenV2), bag, MaxStackRule(catalogKnowsFarmTools), VersionTwo);

            Assert.AreEqual(0, adjusted);
            AssertSlot(bag, 0, string.Empty, 0);
            AssertSlot(bag, 1, string.Empty, 0);
            AssertSlot(bag, 2, CatnipSeedsId, 6);
            AssertSlot(bag, 3, CarrotSeedsId, 6);
            for (int i = 4; i < RodSlot; i++)
            {
                AssertSlot(bag, i, string.Empty, 0);
            }

            AssertSlot(bag, RodSlot, RodId, 1);
            Assert.AreEqual(Inventory.NoSelection, bag.SelectedIndex);
        }

        [Test]
        public void Capture_NewGameBag_WritesGoldenV3Text()
        {
            var bag = new Inventory(TwelveSlotCount);
            bag.SetSlot(0, CatnipSeedsId, 6);
            bag.SetSlot(1, CarrotSeedsId, 6);
            bag.SetSlot(RodSlot, RodId, 1);

            string json = JsonUtility.ToJson(InventorySaveCodec.Capture(bag));

            Assert.AreEqual(InventoryGoldenV3, json);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RestoreThenCapture_GoldenV2_WritesV3TextThatReadsBackTheSame(bool catalogKnowsFarmTools)
        {
            Func<string, int> maxStackOf = MaxStackRule(catalogKnowsFarmTools);
            var migrated = new Inventory(TwelveSlotCount);
            InventorySaveCodec.Restore(JsonUtility.FromJson<InventorySaveData>(InventoryGoldenV2), migrated, maxStackOf, VersionTwo);

            string written = JsonUtility.ToJson(InventorySaveCodec.Capture(migrated));

            // 버전 2 를 읽어 버전 3 으로 쓴 글자: 두 칸만 비었다.
            Assert.AreEqual(GoldenV2AsV3, written);

            // 그것을 버전 3 으로 다시 읽고 다시 써도 같다 (왕복). 고친 곳이 없다.
            var reread = new Inventory(TwelveSlotCount);
            int adjusted = InventorySaveCodec.Restore(
                JsonUtility.FromJson<InventorySaveData>(written), reread, GetMaxStack, CurrentVersion);
            Assert.AreEqual(0, adjusted);
            Assert.AreEqual(written, JsonUtility.ToJson(InventorySaveCodec.Capture(reread)));
        }

        [TestCase(VersionOne, false)]
        [TestCase(VersionOne, true)]
        [TestCase(VersionTwo, false)]
        [TestCase(VersionTwo, true)]
        public void Restore_OldVersionToolsAnywhere_ClearsThoseSlotsOnly(int version, bool catalogKnowsFarmTools)
        {
            // 도구를 옮겨 둔 가방: 괭이가 칸 5, 물뿌리개가 칸 9 에 있고 고른 칸이 괭이의 칸이다. 나머지는 흩어진 묶음들이다.
            InventorySlotSaveData[] slots = CreateEmptySlots(TwelveSlotCount);
            slots[0] = CreateSlot(CarrotId, 40);
            slots[2] = CreateSlot(CatnipSeedsId, 5);
            slots[5] = CreateSlot(HoeId, 1);
            slots[6] = CreateSlot(CarrotId, 99);
            slots[9] = CreateSlot(WateringCanId, 1);
            slots[10] = CreateSlot(PumpkinId, 7);
            slots[RodSlot] = CreateSlot(RodId, 1);
            var bag = new Inventory(TwelveSlotCount);

            int adjusted = InventorySaveCodec.Restore(CreateData(5, slots), bag, MaxStackRule(catalogKnowsFarmTools), version);

            Assert.AreEqual(0, adjusted, "없앤 도구의 칸을 비우는 것은 고친 것으로 세지 않는다");
            AssertSlot(bag, 0, CarrotId, 40);
            AssertSlot(bag, 1, string.Empty, 0);
            AssertSlot(bag, 2, CatnipSeedsId, 5);
            AssertSlot(bag, 3, string.Empty, 0);
            AssertSlot(bag, 4, string.Empty, 0);
            AssertSlot(bag, 5, string.Empty, 0);
            AssertSlot(bag, 6, CarrotId, 99);
            AssertSlot(bag, 7, string.Empty, 0);
            AssertSlot(bag, 8, string.Empty, 0);
            AssertSlot(bag, 9, string.Empty, 0);
            AssertSlot(bag, 10, PumpkinId, 7);
            AssertSlot(bag, RodSlot, RodId, 1);
            Assert.AreEqual(Inventory.NoSelection, bag.SelectedIndex, "고른 칸이 비워진 도구의 칸이면 고른 것이 없다");
            Assert.AreEqual(0, bag.CountOf(HoeId) + bag.CountOf(WateringCanId), "없앤 도구가 가방에 남았다");
        }

        [TestCase(VersionOne, 2)]
        [TestCase(VersionTwo, 2)]
        [TestCase(VersionOne, 3)]
        [TestCase(VersionTwo, 3)]
        [TestCase(VersionTwo, Inventory.NoSelection)]
        public void Restore_OldVersionSelectionOnAnotherSlot_KeepsThatIndex(int version, int selectedIndex)
        {
            // 도구가 아닌 칸 (씨앗의 칸 2, 빈 칸 3) 을 골랐거나 고른 것이 없었다. 옮김은 고른 칸을 건드리지 않는다.
            InventorySlotSaveData[] slots = CreateEmptySlots(TwelveSlotCount);
            slots[0] = CreateSlot(HoeId, 1);
            slots[1] = CreateSlot(WateringCanId, 1);
            slots[2] = CreateSlot(CatnipSeedsId, 5);
            var bag = new Inventory(TwelveSlotCount);

            int adjusted = InventorySaveCodec.Restore(CreateData(selectedIndex, slots), bag, GetMaxStack, version);

            Assert.AreEqual(0, adjusted);
            Assert.AreEqual(selectedIndex, bag.SelectedIndex);
        }

        [Test]
        public void Restore_CurrentVersionEmptySlotSelected_KeepsItAsWritten()
        {
            // 버전 3 은 적힌 그대로 읽는다. 빈 칸을 고른 것 (칸을 고른 뒤 다 쓴 경우) 은 이 빌드가 스스로 쓰는 모양이다.
            InventorySlotSaveData[] slots = CreateEmptySlots(TwelveSlotCount);
            slots[2] = CreateSlot(CatnipSeedsId, 5);
            var bag = new Inventory(TwelveSlotCount);

            int adjusted = InventorySaveCodec.Restore(CreateData(0, slots), bag, GetMaxStack, CurrentVersion);

            Assert.AreEqual(0, adjusted);
            Assert.AreEqual(0, bag.SelectedIndex);
        }

        [Test]
        public void Restore_OldVersionToolBeyondBag_IsNotCountedAsAdjusted()
        {
            // 가방 칸 수를 넘는 칸의 도구도 옮김이다 (넘쳐서 버린 것으로 세지 않는다). 넘치는 다른 아이템은 예전처럼 센다.
            InventorySlotSaveData[] slots = CreateEmptySlots(OverflowSlotCount);
            slots[0] = CreateSlot(CatnipSeedsId, 5);
            slots[BagSlotCount] = CreateSlot(HoeId, 1);
            slots[BagSlotCount + 1] = CreateSlot(CatnipId, 2);
            var bag = new Inventory(BagSlotCount);

            int adjusted = InventorySaveCodec.Restore(CreateData(Inventory.NoSelection, slots), bag, GetMaxStack, VersionTwo);

            Assert.AreEqual(1, adjusted);
            AssertSlot(bag, 0, CatnipSeedsId, 5);
            AssertEmptyFrom(bag, 1);
        }

        [Test]
        public void Restore_CurrentVersionWithRetiredToolIds_TreatsThemAsUnknownItems()
        {
            // 버전 3 의 주인은 괭이와 물뿌리개를 쓰지 않는다. 그래도 적혀 있으면 사라진 아이템과 같은 길이다: 그 칸만 비우고 고친 것으로 센다.
            InventorySaveData data = CreateData(
                Inventory.NoSelection, CreateSlot(HoeId, 1), CreateSlot(WateringCanId, 1), CreateSlot(CatnipSeedsId, 5));
            var bag = new Inventory(BagSlotCount);

            int adjusted = InventorySaveCodec.Restore(data, bag, GetMaxStack, CurrentVersion);

            Assert.AreEqual(2, adjusted);
            AssertSlot(bag, 0, string.Empty, 0);
            AssertSlot(bag, 1, string.Empty, 0);
            AssertSlot(bag, 2, CatnipSeedsId, 5);
            AssertEmptyFrom(bag, 3);
        }

        [TestCase(-1)]
        [TestCase(0)]
        public void Restore_OldVersionToolSlotWithInvalidCount_StillThrows(int count)
        {
            // 검사가 옮김보다 먼저다. 없앨 칸이어도 주인이 쓰지 않는 값(음수, 0 개짜리 아이템)이면 깨진 저장이다.
            InventorySaveData data = CreateData(Inventory.NoSelection, CreateSlot(CatnipSeedsId, 5), CreateSlot(HoeId, count));
            var bag = new Inventory(BagSlotCount);

            Assert.Throws<InvalidDataException>(() => InventorySaveCodec.Restore(data, bag, GetMaxStack, VersionTwo));

            AssertUntouched(bag);
        }

        [Test]
        public void IsRetiredFarmTool_OnlyHoeAndWateringCan_AreRetired()
        {
            Assert.IsTrue(InventorySaveCodec.IsRetiredFarmTool(HoeId));
            Assert.IsTrue(InventorySaveCodec.IsRetiredFarmTool(WateringCanId));
            Assert.IsFalse(InventorySaveCodec.IsRetiredFarmTool(RodId));
            Assert.IsFalse(InventorySaveCodec.IsRetiredFarmTool(CatnipSeedsId));
            Assert.IsFalse(InventorySaveCodec.IsRetiredFarmTool(string.Empty));
            Assert.IsFalse(InventorySaveCodec.IsRetiredFarmTool(null));
            Assert.AreEqual(VersionTwo, InventorySaveCodec.LastVersionWithFarmTools);
        }

        [Test]
        public void Restore_NullData_Throws()
        {
            var bag = new Inventory(BagSlotCount);

            // 빈 섹션을 읽으면 DTO 가 null 이다.
            Assert.Throws<InvalidDataException>(() => InventorySaveCodec.Restore(null, bag, GetMaxStack, CurrentVersion));

            AssertUntouched(bag);
        }

        [TestCase("NoSlots")]
        [TestCase("NullSlotList")]
        [TestCase("NullSlotElement")]
        [TestCase("NegativeCount")]
        [TestCase("CountWithoutItem")]
        [TestCase("NullItemWithCount")]
        [TestCase("ItemWithoutCount")]
        [TestCase("SelectedBelowMinusOne")]
        [TestCase("InvalidOverflowSlot")]
        public void Restore_InvalidValue_ThrowsInvalidData(string kind)
        {
            var bag = new Inventory(BagSlotCount);
            InventorySaveData data = CreateInvalidData(kind);

            Assert.Throws<InvalidDataException>(() => InventorySaveCodec.Restore(data, bag, GetMaxStack, CurrentVersion));

            // 검사가 넣기보다 먼저다. 앞의 정상 칸도 들어가지 않았다.
            AssertUntouched(bag);
        }

        [TestCase("UnknownItem")]
        [TestCase("CountAboveMaxStack")]
        [TestCase("FewerSlots")]
        [TestCase("MoreSlots")]
        [TestCase("SelectedBeyondSlots")]
        public void Restore_StaleContent_NormalizesSlots(string kind)
        {
            var bag = new Inventory(BagSlotCount);
            switch (kind)
            {
                case "UnknownItem":
                {
                    // 사라진 아이템의 칸만 비운다. 앞뒤 칸은 그대로다.
                    InventorySaveData data = CreateData(
                        Inventory.NoSelection,
                        CreateSlot(RodId, 1),
                        CreateSlot(UnknownItemId, 3),
                        CreateSlot(CatnipSeedsId, 5));

                    Assert.AreEqual(1, InventorySaveCodec.Restore(data, bag, GetMaxStack, CurrentVersion));

                    AssertSlot(bag, 0, RodId, 1);
                    AssertSlot(bag, 1, string.Empty, 0);
                    AssertSlot(bag, 2, CatnipSeedsId, 5);
                    AssertEmptyFrom(bag, 3);
                    Assert.AreEqual(Inventory.NoSelection, bag.SelectedIndex);
                    break;
                }

                case "CountAboveMaxStack":
                {
                    // 최대 묶음이 줄었다. 넘치는 수량은 최대 묶음으로 자른다.
                    InventorySaveData data = CreateData(
                        Inventory.NoSelection, CreateSlot(RodId, 1), CreateSlot(CatnipSeedsId, OversizedCount));

                    Assert.AreEqual(1, InventorySaveCodec.Restore(data, bag, GetMaxStack, CurrentVersion));

                    AssertSlot(bag, 0, RodId, 1);
                    AssertSlot(bag, 1, CatnipSeedsId, StackMaxStack);
                    AssertEmptyFrom(bag, 2);
                    break;
                }

                case "FewerSlots":
                {
                    // 가방 칸 수가 늘었다. 모자란 칸은 빈 칸으로 남고 세지 않는다.
                    InventorySaveData data = CreateData(
                        Inventory.NoSelection,
                        CreateSlot(RodId, 1),
                        CreateSlot(RodId, 1),
                        CreateSlot(CatnipSeedsId, 5));

                    Assert.AreEqual(0, InventorySaveCodec.Restore(data, bag, GetMaxStack, CurrentVersion));

                    AssertSlot(bag, 0, RodId, 1);
                    AssertSlot(bag, 1, RodId, 1);
                    AssertSlot(bag, 2, CatnipSeedsId, 5);
                    AssertEmptyFrom(bag, 3);
                    break;
                }

                case "MoreSlots":
                {
                    // 가방 칸 수가 줄었다. 아홉째 칸(번호 8)의 아이템은 버리고 앞 여덟 칸만 읽는다.
                    InventorySlotSaveData[] slots = CreateEmptySlots(OverflowSlotCount);
                    slots[0] = CreateSlot(RodId, 1);
                    slots[BagSlotCount] = CreateSlot(CatnipSeedsId, 5);
                    InventorySaveData data = CreateData(Inventory.NoSelection, slots);

                    Assert.AreEqual(1, InventorySaveCodec.Restore(data, bag, GetMaxStack, CurrentVersion));

                    Assert.AreEqual(BagSlotCount, bag.SlotCount);
                    AssertSlot(bag, 0, RodId, 1);
                    AssertEmptyFrom(bag, 1);
                    Assert.AreEqual(0, bag.CountOf(CatnipSeedsId));
                    break;
                }

                case "SelectedBeyondSlots":
                {
                    // 고른 칸이 가방 밖이면 선택 없음으로 읽는다.
                    InventorySlotSaveData[] slots = CreateEmptySlots(BagSlotCount);
                    slots[0] = CreateSlot(RodId, 1);
                    InventorySaveData data = CreateData(SelectedIndexBeyondBag, slots);

                    Assert.AreEqual(1, InventorySaveCodec.Restore(data, bag, GetMaxStack, CurrentVersion));

                    AssertSlot(bag, 0, RodId, 1);
                    AssertEmptyFrom(bag, 1);
                    Assert.AreEqual(Inventory.NoSelection, bag.SelectedIndex);
                    break;
                }

                default:
                    throw new ArgumentException("모르는 종류: " + kind, nameof(kind));
            }
        }

        [Test]
        public void Restore_NullItemId_ReadsEmptySlot()
        {
            var bag = new Inventory(BagSlotCount);
            InventorySaveData data = CreateData(
                Inventory.NoSelection, CreateSlot(RodId, 1), CreateSlot(null, 0), CreateSlot(CatnipSeedsId, 5));

            int adjusted = InventorySaveCodec.Restore(data, bag, GetMaxStack, CurrentVersion);

            // 아이템 id 가 null 이고 수량이 0 인 칸은 빈 칸이다. 고친 것으로 세지 않는다.
            Assert.AreEqual(0, adjusted);
            AssertSlot(bag, 0, RodId, 1);
            AssertSlot(bag, 1, string.Empty, 0);
            AssertSlot(bag, 2, CatnipSeedsId, 5);
            AssertEmptyFrom(bag, 3);
        }

        [Test]
        public void Restore_WrongTypedSlotsJson_ThrowsAndLeavesBagEmpty()
        {
            var bag = new Inventory(BagSlotCount);

            // 주인의 복원과 같은 두 걸음이다: 섹션 글자를 DTO 로 읽고, 그 DTO 를 코덱에 넘긴다.
            // 어느 걸음이 던지는지는 가리지 않는다. 타입이 어긋난 목록이 정상 가방으로 읽히지만 않으면 된다.
            Assert.Catch(() => InventorySaveCodec.Restore(
                JsonUtility.FromJson<InventorySaveData>(WrongTypedSlotsJson), bag, GetMaxStack, CurrentVersion));

            AssertUntouched(bag);
        }

        private static int GetMaxStack(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return 0;
            }

            if (itemId == RodId)
            {
                return ToolMaxStack;
            }

            bool isSeeds = itemId.EndsWith(SeedsSuffix, StringComparison.Ordinal);
            if (isSeeds || itemId == CatnipId || itemId == CarrotId || itemId == PumpkinId)
            {
                return StackMaxStack;
            }

            return 0;
        }

        // 괭이와 물뿌리개를 아직 아는 규칙 (M11 전의 카탈로그). 옮김이 "모르는 아이템이라 비워진 것"에 기대지 않는지 볼 때 쓴다.
        private static int GetMaxStackWithFarmTools(string itemId)
        {
            return itemId == HoeId || itemId == WateringCanId ? ToolMaxStack : GetMaxStack(itemId);
        }

        private static Func<string, int> MaxStackRule(bool knowsFarmTools)
        {
            return knowsFarmTools ? (Func<string, int>)GetMaxStackWithFarmTools : GetMaxStack;
        }

        private static InventorySlotSaveData CreateSlot(string itemId, int count)
        {
            return new InventorySlotSaveData(itemId, count);
        }

        private static InventorySlotSaveData[] CreateEmptySlots(int count)
        {
            var slots = new InventorySlotSaveData[count];
            for (int i = 0; i < count; i++)
            {
                slots[i] = CreateSlot(string.Empty, 0);
            }

            return slots;
        }

        private static InventorySaveData CreateData(int selectedIndex, params InventorySlotSaveData[] slots)
        {
            return new InventorySaveData(new List<InventorySlotSaveData>(slots), selectedIndex);
        }

        // 이 섹션의 주인이 스스로는 쓰지 않는 값을 종류 이름으로 만든다 ([TestCase] 의 인자는 결과의 테스트 이름이 된다).
        // 칸이 있는 종류는 정상 칸 뒤에 한 군데만 어긋난 칸을 둔다.
        private static InventorySaveData CreateInvalidData(string kind)
        {
            switch (kind)
            {
                case "NoSlots":
                    // 주인은 언제나 칸 수만큼 쓴다. 키가 없는 섹션은 빈 목록으로 읽힌다.
                    return JsonUtility.FromJson<InventorySaveData>(EmptyObjectJson);
                case "NullSlotList":
                    return new InventorySaveData(null, Inventory.NoSelection);
                case "NullSlotElement":
                    return CreateData(Inventory.NoSelection, CreateSlot(RodId, 1), null);
                case "NegativeCount":
                    return CreateData(Inventory.NoSelection, CreateSlot(RodId, 1), CreateSlot(CatnipSeedsId, -1));
                case "CountWithoutItem":
                    return CreateData(Inventory.NoSelection, CreateSlot(RodId, 1), CreateSlot(string.Empty, 2));
                case "NullItemWithCount":
                    // 키가 없는 문자열은 null 로 읽힌다. 빈 문자열과 같은 "비었다"다.
                    return CreateData(Inventory.NoSelection, CreateSlot(RodId, 1), CreateSlot(null, 2));
                case "ItemWithoutCount":
                    return CreateData(Inventory.NoSelection, CreateSlot(RodId, 1), CreateSlot(CatnipSeedsId, 0));
                case "SelectedBelowMinusOne":
                    return CreateData(Inventory.NoSelection - 1, CreateSlot(RodId, 1));
                case "InvalidOverflowSlot":
                {
                    // 가방 칸 수를 넘는 칸도 검사한다: 앞 아홉 칸은 정상이고 열째 칸의 수량이 음수다.
                    InventorySlotSaveData[] slots = CreateEmptySlots(OverflowSlotCount);
                    slots[0] = CreateSlot(RodId, 1);
                    slots[OverflowSlotCount - 1] = CreateSlot(RodId, -1);
                    return CreateData(Inventory.NoSelection, slots);
                }

                default:
                    throw new ArgumentException("모르는 종류: " + kind, nameof(kind));
            }
        }

        private static void AssertSlot(Inventory bag, int index, string itemId, int count)
        {
            string label = "칸 " + index.ToString(CultureInfo.InvariantCulture);
            Assert.AreEqual(itemId, bag.GetItemId(index), label + " 의 아이템");
            Assert.AreEqual(count, bag.GetCount(index), label + " 의 수량");
        }

        // firstIndex 부터 끝까지 빈 칸인지 본다.
        private static void AssertEmptyFrom(Inventory bag, int firstIndex)
        {
            for (int i = firstIndex; i < bag.SlotCount; i++)
            {
                AssertSlot(bag, i, string.Empty, 0);
            }
        }

        // 방금 만든 가방 그대로인지 본다: 모든 칸이 비어 있고 고른 칸이 없다.
        private static void AssertUntouched(Inventory bag)
        {
            AssertEmptyFrom(bag, 0);
            Assert.AreEqual(Inventory.NoSelection, bag.SelectedIndex);
        }
    }
}
