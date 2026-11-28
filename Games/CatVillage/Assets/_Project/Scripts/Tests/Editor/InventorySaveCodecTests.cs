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
    /// 최대 묶음은 가짜 규칙이 답한다: 도구는 1, 씨앗과 수확물은 99, 그 밖은 모르는 아이템(0)이다.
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

        [Test]
        public void Restore_GoldenV1_RebuildsBag()
        {
            var bag = new Inventory(BagSlotCount);

            int adjusted = InventorySaveCodec.Restore(
                JsonUtility.FromJson<InventorySaveData>(InventoryGoldenV1), bag, GetMaxStack);

            Assert.AreEqual(0, adjusted);
            AssertSlot(bag, 0, HoeId, 1);
            AssertSlot(bag, 1, WateringCanId, 1);
            AssertSlot(bag, 2, CatnipSeedsId, 5);
            AssertSlot(bag, 3, CarrotSeedsId, 6);
            AssertSlot(bag, 4, PumpkinSeedsId, 6);
            AssertSlot(bag, 5, CatnipId, 2);
            AssertEmptyFrom(bag, 6);
            Assert.AreEqual(GoldenSelectedIndex, bag.SelectedIndex);
        }

        [Test]
        public void Restore_EightSlotGoldenIntoTwelveSlots_KeepsOrderAndLeavesRestEmpty()
        {
            var bag = new Inventory(TwelveSlotCount);

            int adjusted = InventorySaveCodec.Restore(
                JsonUtility.FromJson<InventorySaveData>(InventoryGoldenV1), bag, GetMaxStack);

            // 저장에 없는 뒤 네 칸은 건드리지 않는다. 고친 것으로 세지도 않는다.
            Assert.AreEqual(0, adjusted);
            Assert.AreEqual(TwelveSlotCount, bag.SlotCount);
            AssertSlot(bag, 0, HoeId, 1);
            AssertSlot(bag, 1, WateringCanId, 1);
            AssertSlot(bag, 2, CatnipSeedsId, 5);
            AssertSlot(bag, 3, CarrotSeedsId, 6);
            AssertSlot(bag, 4, PumpkinSeedsId, 6);
            AssertSlot(bag, 5, CatnipId, 2);
            AssertEmptyFrom(bag, 6);
            Assert.AreEqual(GoldenSelectedIndex, bag.SelectedIndex);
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

        [Test]
        public void Restore_GoldenV2Text_RestoresRodInLastSlot()
        {
            var bag = new Inventory(TwelveSlotCount);

            int adjusted = InventorySaveCodec.Restore(
                JsonUtility.FromJson<InventorySaveData>(InventoryGoldenV2), bag, GetMaxStack);

            Assert.AreEqual(0, adjusted);
            AssertSlot(bag, 0, HoeId, 1);
            AssertSlot(bag, 1, WateringCanId, 1);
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
        public void Restore_NullData_Throws()
        {
            var bag = new Inventory(BagSlotCount);

            // 빈 섹션을 읽으면 DTO 가 null 이다.
            Assert.Throws<InvalidDataException>(() => InventorySaveCodec.Restore(null, bag, GetMaxStack));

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

            Assert.Throws<InvalidDataException>(() => InventorySaveCodec.Restore(data, bag, GetMaxStack));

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
                        CreateSlot(HoeId, 1),
                        CreateSlot(UnknownItemId, 3),
                        CreateSlot(CatnipSeedsId, 5));

                    Assert.AreEqual(1, InventorySaveCodec.Restore(data, bag, GetMaxStack));

                    AssertSlot(bag, 0, HoeId, 1);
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
                        Inventory.NoSelection, CreateSlot(HoeId, 1), CreateSlot(CatnipSeedsId, OversizedCount));

                    Assert.AreEqual(1, InventorySaveCodec.Restore(data, bag, GetMaxStack));

                    AssertSlot(bag, 0, HoeId, 1);
                    AssertSlot(bag, 1, CatnipSeedsId, StackMaxStack);
                    AssertEmptyFrom(bag, 2);
                    break;
                }

                case "FewerSlots":
                {
                    // 가방 칸 수가 늘었다. 모자란 칸은 빈 칸으로 남고 세지 않는다.
                    InventorySaveData data = CreateData(
                        Inventory.NoSelection,
                        CreateSlot(HoeId, 1),
                        CreateSlot(WateringCanId, 1),
                        CreateSlot(CatnipSeedsId, 5));

                    Assert.AreEqual(0, InventorySaveCodec.Restore(data, bag, GetMaxStack));

                    AssertSlot(bag, 0, HoeId, 1);
                    AssertSlot(bag, 1, WateringCanId, 1);
                    AssertSlot(bag, 2, CatnipSeedsId, 5);
                    AssertEmptyFrom(bag, 3);
                    break;
                }

                case "MoreSlots":
                {
                    // 가방 칸 수가 줄었다. 아홉째 칸(번호 8)의 아이템은 버리고 앞 여덟 칸만 읽는다.
                    InventorySlotSaveData[] slots = CreateEmptySlots(OverflowSlotCount);
                    slots[0] = CreateSlot(HoeId, 1);
                    slots[BagSlotCount] = CreateSlot(CatnipSeedsId, 5);
                    InventorySaveData data = CreateData(Inventory.NoSelection, slots);

                    Assert.AreEqual(1, InventorySaveCodec.Restore(data, bag, GetMaxStack));

                    Assert.AreEqual(BagSlotCount, bag.SlotCount);
                    AssertSlot(bag, 0, HoeId, 1);
                    AssertEmptyFrom(bag, 1);
                    Assert.AreEqual(0, bag.CountOf(CatnipSeedsId));
                    break;
                }

                case "SelectedBeyondSlots":
                {
                    // 고른 칸이 가방 밖이면 선택 없음으로 읽는다.
                    InventorySlotSaveData[] slots = CreateEmptySlots(BagSlotCount);
                    slots[0] = CreateSlot(HoeId, 1);
                    InventorySaveData data = CreateData(SelectedIndexBeyondBag, slots);

                    Assert.AreEqual(1, InventorySaveCodec.Restore(data, bag, GetMaxStack));

                    AssertSlot(bag, 0, HoeId, 1);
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
                Inventory.NoSelection, CreateSlot(HoeId, 1), CreateSlot(null, 0), CreateSlot(CatnipSeedsId, 5));

            int adjusted = InventorySaveCodec.Restore(data, bag, GetMaxStack);

            // 아이템 id 가 null 이고 수량이 0 인 칸은 빈 칸이다. 고친 것으로 세지 않는다.
            Assert.AreEqual(0, adjusted);
            AssertSlot(bag, 0, HoeId, 1);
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
                JsonUtility.FromJson<InventorySaveData>(WrongTypedSlotsJson), bag, GetMaxStack));

            AssertUntouched(bag);
        }

        private static int GetMaxStack(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return 0;
            }

            if (itemId == HoeId || itemId == WateringCanId || itemId == RodId)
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
                    return CreateData(Inventory.NoSelection, CreateSlot(HoeId, 1), null);
                case "NegativeCount":
                    return CreateData(Inventory.NoSelection, CreateSlot(HoeId, 1), CreateSlot(CatnipSeedsId, -1));
                case "CountWithoutItem":
                    return CreateData(Inventory.NoSelection, CreateSlot(HoeId, 1), CreateSlot(string.Empty, 2));
                case "NullItemWithCount":
                    // 키가 없는 문자열은 null 로 읽힌다. 빈 문자열과 같은 "비었다"다.
                    return CreateData(Inventory.NoSelection, CreateSlot(HoeId, 1), CreateSlot(null, 2));
                case "ItemWithoutCount":
                    return CreateData(Inventory.NoSelection, CreateSlot(HoeId, 1), CreateSlot(CatnipSeedsId, 0));
                case "SelectedBelowMinusOne":
                    return CreateData(Inventory.NoSelection - 1, CreateSlot(HoeId, 1));
                case "InvalidOverflowSlot":
                {
                    // 가방 칸 수를 넘는 칸도 검사한다: 앞 아홉 칸은 정상이고 열째 칸의 수량이 음수다.
                    InventorySlotSaveData[] slots = CreateEmptySlots(OverflowSlotCount);
                    slots[0] = CreateSlot(HoeId, 1);
                    slots[OverflowSlotCount - 1] = CreateSlot(HoeId, -1);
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
