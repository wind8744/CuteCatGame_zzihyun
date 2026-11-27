using System;
using System.Globalization;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 가방(핫바)의 쌓기, 빼기, 선택 규칙을 Unity 없이 확인한다.
    /// 아이템의 최대 묶음은 에셋이 아니라 테스트가 넘긴다 (씨앗 99, 도구 1).
    /// </summary>
    public sealed class InventoryTests
    {
        private const string Seeds = "Seeds";
        private const string Hoe = "Hoe";
        private const string WateringCan = "WateringCan";
        private const string NoItem = "";

        private const int SeedMaxStack = 99;
        private const int ToolMaxStack = 1;

        private const int TwoSlots = 2;
        private const int FourSlots = 4;

        // 실제 핫바의 칸 수. 가득 찬 가방에서 넣을 자리를 찾는 가장 긴 경로를 잰다.
        private const int HotbarSlots = 8;

        [Test]
        public void Constructor_ZeroSlots_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Inventory(0));
        }

        [Test]
        public void TryAdd_EmptyBag_FillsFirstSlot()
        {
            var bag = new Inventory(FourSlots);

            bool added = bag.TryAdd(Seeds, 3, SeedMaxStack);

            Assert.IsTrue(added);
            AssertSlot(bag, 0, Seeds, 3);
            AssertSlot(bag, 1, NoItem, 0);
            AssertSlot(bag, 2, NoItem, 0);
            AssertSlot(bag, 3, NoItem, 0);
        }

        [Test]
        public void TryAdd_SameItemPresent_StacksBeforeUsingEmptySlot()
        {
            var bag = new Inventory(FourSlots);
            bag.SetSlot(1, Seeds, 5);

            bool added = bag.TryAdd(Seeds, 2, SeedMaxStack);

            Assert.IsTrue(added);
            AssertSlot(bag, 0, NoItem, 0);
            AssertSlot(bag, 1, Seeds, 7);
        }

        [Test]
        public void TryAdd_StackWouldExceedMax_SpillsIntoFirstEmptySlot()
        {
            var bag = new Inventory(FourSlots);
            bag.SetSlot(0, Seeds, 98);

            bool added = bag.TryAdd(Seeds, 3, SeedMaxStack);

            Assert.IsTrue(added);
            AssertSlot(bag, 0, Seeds, 99);
            AssertSlot(bag, 1, Seeds, 2);
            AssertSlot(bag, 2, NoItem, 0);
        }

        [Test]
        public void TryAdd_NoRoom_ReturnsFalseAndChangesNothing()
        {
            Inventory bag = CreateBagWithRoomForOneSeed();

            // 한 개는 들어가지만 두 개는 안 들어간다. 전부 아니면 전무다.
            bool added = bag.TryAdd(Seeds, 2, SeedMaxStack);

            Assert.IsFalse(added);
            AssertSlot(bag, 0, Hoe, 1);
            AssertSlot(bag, 1, Seeds, 98);
        }

        [Test]
        public void TryAdd_MaxStackOne_UsesOneSlotEach()
        {
            var bag = new Inventory(FourSlots);

            bool first = bag.TryAdd(Hoe, 1, ToolMaxStack);
            bool second = bag.TryAdd(Hoe, 1, ToolMaxStack);

            Assert.IsTrue(first);
            Assert.IsTrue(second);
            AssertSlot(bag, 0, Hoe, 1);
            AssertSlot(bag, 1, Hoe, 1);
            AssertSlot(bag, 2, NoItem, 0);
        }

        [Test]
        public void CanAdd_FullSlotsWithRoomInStack_CountsStackRoom()
        {
            Inventory bag = CreateBagWithRoomForOneSeed();

            bool canAddOne = bag.CanAdd(Seeds, 1, SeedMaxStack);
            bool canAddTwo = bag.CanAdd(Seeds, 2, SeedMaxStack);

            Assert.IsTrue(canAddOne, "빈 칸이 없어도 같은 아이템의 묶음에 남은 자리를 센다");
            Assert.IsFalse(canAddTwo);
            AssertSlot(bag, 0, Hoe, 1);
            AssertSlot(bag, 1, Seeds, 98);
        }

        [TestCase("", 1, 99)]
        [TestCase("Seeds", 0, 99)]
        [TestCase("Seeds", 1, 0)]
        public void TryAdd_InvalidArgument_Throws(string itemId, int count, int maxStack)
        {
            var bag = new Inventory(FourSlots);

            // 수량과 최대 묶음이 범위 밖이면 ArgumentOutOfRangeException 이다. 그것도 ArgumentException 으로 잡힌다.
            Assert.Catch<ArgumentException>(() => bag.TryAdd(itemId, count, maxStack));
        }

        [Test]
        public void TryRemoveAt_LastOne_EmptiesSlotAndKeepsSelection()
        {
            var bag = new Inventory(FourSlots);
            bag.SetSlot(2, Seeds, 1);
            bag.ToggleSelection(2);
            Assert.AreEqual(Seeds, bag.SelectedItemId);

            bool removed = bag.TryRemoveAt(2, 1);

            Assert.IsTrue(removed);
            AssertSlot(bag, 2, NoItem, 0);
            Assert.AreEqual(2, bag.SelectedIndex, "마지막 하나를 써도 선택은 그 칸에 남는다");
            Assert.AreEqual(NoItem, bag.SelectedItemId);
        }

        [Test]
        public void TryRemoveAt_MoreThanHeld_ReturnsFalseAndChangesNothing()
        {
            var bag = new Inventory(FourSlots);
            bag.SetSlot(0, Seeds, 2);

            bool removed = bag.TryRemoveAt(0, 3);

            Assert.IsFalse(removed);
            AssertSlot(bag, 0, Seeds, 2);
        }

        [Test]
        public void ToggleSelection_SameSlotTwice_ClearsSelection()
        {
            var bag = new Inventory(FourSlots);
            bag.SetSlot(0, Hoe, 1);

            bag.ToggleSelection(0);
            bag.ToggleSelection(0);

            Assert.AreEqual(Inventory.NoSelection, bag.SelectedIndex);
            Assert.AreEqual(NoItem, bag.SelectedItemId);
        }

        [Test]
        public void ToggleSelection_OtherSlot_MovesSelection()
        {
            var bag = new Inventory(FourSlots);
            bag.SetSlot(0, Hoe, 1);
            bag.SetSlot(1, Seeds, 5);

            bag.ToggleSelection(0);
            bag.ToggleSelection(1);

            Assert.AreEqual(1, bag.SelectedIndex);
            Assert.AreEqual(Seeds, bag.SelectedItemId);
        }

        [Test]
        public void ToggleSelection_EmptySlot_SelectsWithEmptyItemId()
        {
            var bag = new Inventory(FourSlots);

            // 선택은 번호일 뿐이라 빈 칸도 고를 수 있다.
            bag.ToggleSelection(3);

            Assert.AreEqual(3, bag.SelectedIndex);
            Assert.AreEqual(NoItem, bag.SelectedItemId);
        }

        [TestCase(-1)]
        [TestCase(FourSlots)]
        public void ToggleSelection_IndexOutOfRange_Throws(int index)
        {
            var bag = new Inventory(FourSlots);

            Assert.Throws<ArgumentOutOfRangeException>(() => bag.ToggleSelection(index));
        }

        [TestCase("Hoe", 0)]
        [TestCase("", 2)]
        [TestCase("Hoe", -1)]
        public void SetSlot_IdAndCountMismatch_Throws(string itemId, int count)
        {
            var bag = new Inventory(FourSlots);

            Assert.Throws<ArgumentException>(() => bag.SetSlot(0, itemId, count));
        }

        [Test]
        public void CountOf_ItemInTwoSlots_SumsBoth()
        {
            var bag = new Inventory(FourSlots);
            bag.SetSlot(0, Seeds, 99);
            bag.SetSlot(1, Hoe, 1);
            bag.SetSlot(2, Seeds, 4);

            Assert.AreEqual(103, bag.CountOf(Seeds));
            Assert.AreEqual(0, bag.CountOf(WateringCan), "가방에 없는 아이템");
            Assert.AreEqual(0, bag.CountOf(NoItem), "빈 칸은 세지 않는다");
        }

        [Test]
        public void CanAdd_FullBag_DoesNotAllocate()
        {
            var bag = new Inventory(HotbarSlots);
            bag.SetSlot(0, Hoe, 1);
            bag.SetSlot(1, WateringCan, 1);
            for (int i = 2; i < HotbarSlots; i++)
            {
                bag.SetSlot(i, Seeds, SeedMaxStack);
            }

            // 재는 람다 자체를 미리 한 번 부른다. 람다가 처음 불릴 때 한 번만 생기는 할당(컴파일)을 재는 구간 밖으로 뺀다.
            bool canAdd = true;
            TestDelegate measured = () => { canAdd = bag.CanAdd(Seeds, 1, SeedMaxStack); };
            measured();
            Assert.IsFalse(canAdd, "준비: 가방이 가득 차 있어야 여덟 칸을 전부 본다");
            canAdd = true;

            Assert.That(measured, Is.Not.AllocatingGCMemory());

            Assert.IsFalse(canAdd, "재는 호출이 돌지 않았다");
        }

        // 칸 0 호미, 칸 1 씨앗 묶음(0 이면 없음), 칸 2·3 은 빈 칸. 답이 TryAdd 가 실제로 빈 칸을 쓰는지와 같아야 한다.
        [TestCase(0, 1, true)]
        [TestCase(5, 1, false)]
        [TestCase(98, 1, false)]
        [TestCase(98, 2, true)]
        [TestCase(99, 1, true)]
        public void NeedsNewSlot_OneStackOfItem_MatchesWhatTryAddUses(int stackCount, int addCount, bool expected)
        {
            var bag = new Inventory(FourSlots);
            bag.SetSlot(0, Hoe, 1);
            if (stackCount > 0)
            {
                bag.SetSlot(1, Seeds, stackCount);
            }

            int emptyBefore = CountEmptySlots(bag);

            bool needsNewSlot = bag.NeedsNewSlot(Seeds, addCount, SeedMaxStack);

            Assert.AreEqual(expected, needsNewSlot);
            Assert.AreEqual(emptyBefore, CountEmptySlots(bag), "묻기만 했는데 가방이 바뀌었다");
            Assert.IsTrue(bag.TryAdd(Seeds, addCount, SeedMaxStack), "준비: 빈 칸이 있어 들어간다");
            Assert.AreEqual(expected, CountEmptySlots(bag) < emptyBefore, "TryAdd 가 빈 칸을 쓴 것과 답이 다르다");
        }

        [Test]
        public void NeedsNewSlot_RoomSplitAcrossStacks_SumsStackRoom()
        {
            var bag = new Inventory(FourSlots);
            bag.SetSlot(0, Seeds, 98);
            bag.SetSlot(2, Seeds, 98);

            Assert.IsFalse(bag.NeedsNewSlot(Seeds, 2, SeedMaxStack), "두 묶음에 한 자리씩 남아 둘이 들어간다");
            Assert.IsTrue(bag.NeedsNewSlot(Seeds, 3, SeedMaxStack), "묶음에 남은 자리는 둘뿐이다");
        }

        [Test]
        public void NeedsNewSlot_NoEmptySlot_AnswersFromStacksOnly()
        {
            // 빈 칸이 있는지는 보지 않는다. 그것은 CanAdd 가 답한다.
            Inventory bag = CreateBagWithRoomForOneSeed();

            Assert.IsFalse(bag.NeedsNewSlot(Seeds, 1, SeedMaxStack), "묶음에 한 자리가 남아 있다");
            Assert.IsTrue(bag.NeedsNewSlot(Seeds, 2, SeedMaxStack), "묶음에 다 들어가지 않는다");
            Assert.IsTrue(bag.NeedsNewSlot(WateringCan, 1, ToolMaxStack), "가방에 없는 아이템은 다른 아이템의 묶음에 들어가지 않는다");
            Assert.IsTrue(bag.NeedsNewSlot(Hoe, 1, ToolMaxStack), "가득 찬 묶음에는 들어가지 않는다");
        }

        [Test]
        public void NeedsNewSlot_InvalidArguments_Throws()
        {
            var bag = new Inventory(TwoSlots);

            Assert.Throws<ArgumentException>(() => bag.NeedsNewSlot(NoItem, 1, SeedMaxStack));
            Assert.Throws<ArgumentException>(() => bag.NeedsNewSlot(null, 1, SeedMaxStack));
            Assert.Throws<ArgumentOutOfRangeException>(() => bag.NeedsNewSlot(Seeds, 0, SeedMaxStack));
            Assert.Throws<ArgumentOutOfRangeException>(() => bag.NeedsNewSlot(Seeds, 1, 0));
        }

        [Test]
        public void NeedsNewSlot_FullBag_DoesNotAllocate()
        {
            var bag = new Inventory(HotbarSlots);
            bag.SetSlot(0, Hoe, 1);
            bag.SetSlot(1, WateringCan, 1);
            for (int i = 2; i < HotbarSlots; i++)
            {
                bag.SetSlot(i, Seeds, SeedMaxStack);
            }

            // 재는 람다 자체를 미리 한 번 부른다. 람다가 처음 불릴 때 한 번만 생기는 할당(컴파일)을 재는 구간 밖으로 뺀다.
            bool needsNewSlot = false;
            TestDelegate measured = () => { needsNewSlot = bag.NeedsNewSlot(Seeds, 1, SeedMaxStack); };
            measured();
            Assert.IsTrue(needsNewSlot, "준비: 묶음이 전부 가득 차 있어야 여덟 칸을 전부 본다");
            needsNewSlot = false;

            Assert.That(measured, Is.Not.AllocatingGCMemory());

            Assert.IsTrue(needsNewSlot, "재는 호출이 돌지 않았다");
        }

        private static int CountEmptySlots(Inventory bag)
        {
            int empty = 0;
            for (int i = 0; i < bag.SlotCount; i++)
            {
                if (bag.GetCount(i) == 0)
                {
                    empty++;
                }
            }

            return empty;
        }

        // 두 칸이 다 찼지만 씨앗 묶음에 한 자리가 남은 가방: 칸 0 호미 1, 칸 1 씨앗 98.
        private static Inventory CreateBagWithRoomForOneSeed()
        {
            var bag = new Inventory(TwoSlots);
            bag.SetSlot(0, Hoe, 1);
            bag.SetSlot(1, Seeds, 98);
            return bag;
        }

        private static void AssertSlot(Inventory bag, int index, string itemId, int count)
        {
            string slot = "칸 " + index.ToString(CultureInfo.InvariantCulture);
            Assert.AreEqual(itemId, bag.GetItemId(index), slot + " 의 아이템");
            Assert.AreEqual(count, bag.GetCount(index), slot + " 의 수량");
        }
    }
}
