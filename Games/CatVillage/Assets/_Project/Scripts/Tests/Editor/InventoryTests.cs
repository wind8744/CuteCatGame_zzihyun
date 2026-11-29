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

        // 빼고 넣기(TryExchange)의 아이템: 뺄 것 둘, 넣을 것 하나. 넣을 것은 한 번에 하나고 묶음은 99 다.
        private const string Fish = "Fish";
        private const string Herb = "Herb";
        private const string Meal = "Meal";
        private const int MealPerExchange = 1;
        private const int MealMaxStack = 99;

        private const int TwoSlots = 2;
        private const int FourSlots = 4;

        // 실제 핫바의 칸 수. 가득 찬 가방에서 넣을 자리를 찾는 가장 긴 경로를 잰다.
        private const int HotbarSlots = 12;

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
            Assert.IsFalse(canAdd, "준비: 가방이 가득 차 있어야 열두 칸을 전부 본다");
            canAdd = true;

            Assert.That(measured, Is.Not.AllocatingGCMemory());

            Assert.IsFalse(canAdd, "재는 호출이 돌지 않았다");
        }

        [Test]
        public void TryExchange_AllPresent_RemovesLinesAndAddsOne()
        {
            var bag = new Inventory(FourSlots);
            bag.SetSlot(0, Fish, 3);
            bag.SetSlot(1, Herb, 2);

            Assert.IsTrue(Exchange(bag, new[] { Fish, Herb }, new[] { 2, 1 }, Meal));

            AssertSlot(bag, 0, Fish, 1);
            AssertSlot(bag, 1, Herb, 1);
            AssertSlot(bag, 2, Meal, 1);
            AssertSlot(bag, 3, NoItem, 0);
        }

        [Test]
        public void TryExchange_OneLineShort_ReturnsFalseAndChangesNothing()
        {
            var bag = new Inventory(FourSlots);
            bag.SetSlot(0, Fish, 3);

            // 둘째 줄의 것이 가방에 없다.
            Assert.IsFalse(Exchange(bag, new[] { Fish, Herb }, new[] { 2, 1 }, Meal));

            AssertSlot(bag, 0, Fish, 3);
            AssertSlot(bag, 1, NoItem, 0);
            AssertSlot(bag, 2, NoItem, 0);
            AssertSlot(bag, 3, NoItem, 0);

            // 있기는 하지만 수가 모자라다.
            bag.SetSlot(0, Fish, 1);
            Assert.IsFalse(Exchange(bag, new[] { Fish }, new[] { 2 }, Meal));

            AssertSlot(bag, 0, Fish, 1);
            AssertSlot(bag, 1, NoItem, 0);
            AssertSlot(bag, 2, NoItem, 0);
            AssertSlot(bag, 3, NoItem, 0);
        }

        [Test]
        public void TryExchange_FullBagSlotEmpties_PutsResultInFreedSlot()
        {
            Inventory bag = CreateFullBagWithFish(3);

            // 빈 칸이 없어도 뺄 것이 통째로 빠지는 칸이 자리가 된다.
            Assert.IsTrue(Exchange(bag, new[] { Fish }, new[] { 3 }, Meal));

            AssertSlot(bag, 0, Hoe, 1);
            AssertSlot(bag, 1, Meal, 1);
            AssertSlot(bag, 2, Hoe, 1);
            AssertSlot(bag, 3, Hoe, 1);
        }

        [Test]
        public void TryExchange_FullBagPartialTake_ReturnsFalseAndChangesNothing()
        {
            Inventory bag = CreateFullBagWithFish(5);

            // 일부만 빠지는 칸은 자리가 아니다.
            Assert.IsFalse(Exchange(bag, new[] { Fish }, new[] { 3 }, Meal));

            AssertSlot(bag, 0, Hoe, 1);
            AssertSlot(bag, 1, Fish, 5);
            AssertSlot(bag, 2, Hoe, 1);
            AssertSlot(bag, 3, Hoe, 1);
        }

        [Test]
        public void TryExchange_FullBagWithRoomInResultStack_StacksResult()
        {
            Inventory bag = CreateFullBagWithFish(5);
            bag.SetSlot(0, Meal, 4);

            Assert.IsTrue(Exchange(bag, new[] { Fish }, new[] { 3 }, Meal));

            AssertSlot(bag, 0, Meal, 5);
            AssertSlot(bag, 1, Fish, 2);
            AssertSlot(bag, 2, Hoe, 1);
            AssertSlot(bag, 3, Hoe, 1);
        }

        [Test]
        public void TryExchange_ResultStackAtMax_NeedsAnotherSlot()
        {
            Inventory bag = CreateFullBagWithFish(5);
            bag.SetSlot(0, Meal, MealMaxStack);

            // 묶음이 가득 찼고 뺄 것의 칸도 비지 않는다.
            Assert.IsFalse(Exchange(bag, new[] { Fish }, new[] { 3 }, Meal));

            AssertSlot(bag, 0, Meal, MealMaxStack);
            AssertSlot(bag, 1, Fish, 5);
            AssertSlot(bag, 2, Hoe, 1);
            AssertSlot(bag, 3, Hoe, 1);

            // 뺄 것의 칸이 통째로 비면 그 칸에 새 묶음이 놓인다.
            bag.SetSlot(1, Fish, 3);
            Assert.IsTrue(Exchange(bag, new[] { Fish }, new[] { 3 }, Meal));

            AssertSlot(bag, 0, Meal, MealMaxStack);
            AssertSlot(bag, 1, Meal, 1);
            AssertSlot(bag, 2, Hoe, 1);
            AssertSlot(bag, 3, Hoe, 1);
        }

        [Test]
        public void TryExchange_LineInTwoSlots_TakesLowestSlotFirst()
        {
            var bag = new Inventory(FourSlots);
            bag.SetSlot(0, Fish, 3);
            bag.SetSlot(2, Fish, 5);

            Assert.IsTrue(Exchange(bag, new[] { Fish }, new[] { 4 }, Meal));

            // 칸 0 이 통째로 비었다가 넣을 것이 그 칸에 들어온다 (번호가 가장 낮은 빈 칸).
            AssertSlot(bag, 0, Meal, 1);
            AssertSlot(bag, 1, NoItem, 0);
            AssertSlot(bag, 2, Fish, 4);
            AssertSlot(bag, 3, NoItem, 0);
        }

        [Test]
        public void TryExchange_FullBagSecondSlotOfLineEmpties_Succeeds()
        {
            var bag = new Inventory(FourSlots);
            bag.SetSlot(0, Fish, 2);
            bag.SetSlot(1, Hoe, 1);
            bag.SetSlot(2, Fish, 1);
            bag.SetSlot(3, Hoe, 1);

            Assert.IsTrue(Exchange(bag, new[] { Fish }, new[] { 3 }, Meal));

            // 두 칸이 비고 넣을 것은 번호가 낮은 칸에 놓인다.
            AssertSlot(bag, 0, Meal, 1);
            AssertSlot(bag, 1, Hoe, 1);
            AssertSlot(bag, 2, NoItem, 0);
            AssertSlot(bag, 3, Hoe, 1);
        }

        [Test]
        public void TryExchange_FullBagSecondLineSlotEmpties_PutsResultInThatSlot()
        {
            var bag = new Inventory(FourSlots);
            bag.SetSlot(0, Hoe, 1);
            bag.SetSlot(1, Fish, 3);
            bag.SetSlot(2, Herb, 1);
            bag.SetSlot(3, Hoe, 1);

            // 첫 줄의 칸은 일부만 빠져 남고, 둘째 줄의 칸이 통째로 비어 자리가 된다.
            Assert.IsTrue(Exchange(bag, new[] { Fish, Herb }, new[] { 2, 1 }, Meal), "둘째 줄의 칸이 비는데 false 다");

            AssertSlot(bag, 0, Hoe, 1);
            AssertSlot(bag, 1, Fish, 1);
            AssertSlot(bag, 2, Meal, 1);
            AssertSlot(bag, 3, Hoe, 1);
        }

        [Test]
        public void TryExchange_FullBagFirstLineSlotEmpties_PutsResultInThatSlot()
        {
            var bag = new Inventory(FourSlots);
            bag.SetSlot(0, Hoe, 1);
            bag.SetSlot(1, Herb, 1);
            bag.SetSlot(2, Fish, 3);
            bag.SetSlot(3, Hoe, 1);

            // 첫 줄의 칸이 통째로 비어 자리가 되고, 둘째 줄의 칸은 일부만 빠져 남는다.
            Assert.IsTrue(Exchange(bag, new[] { Herb, Fish }, new[] { 1, 2 }, Meal), "첫 줄의 칸이 비는데 false 다");

            AssertSlot(bag, 0, Hoe, 1);
            AssertSlot(bag, 1, Meal, 1);
            AssertSlot(bag, 2, Fish, 1);
            AssertSlot(bag, 3, Hoe, 1);
        }

        [Test]
        public void TryExchange_FullBagBothLinesPartialTake_ReturnsFalseAndChangesNothing()
        {
            var bag = new Inventory(FourSlots);
            bag.SetSlot(0, Hoe, 1);
            bag.SetSlot(1, Fish, 3);
            bag.SetSlot(2, Herb, 2);
            bag.SetSlot(3, Hoe, 1);
            bag.SetSelection(1);

            // 두 줄 모두 일부만 빠진다. 비는 칸이 없으므로 넣을 자리가 없다.
            Assert.IsFalse(Exchange(bag, new[] { Fish, Herb }, new[] { 2, 1 }, Meal), "비는 칸이 없는데 true 다");

            AssertSlot(bag, 0, Hoe, 1);
            AssertSlot(bag, 1, Fish, 3);
            AssertSlot(bag, 2, Herb, 2);
            AssertSlot(bag, 3, Hoe, 1);
            Assert.AreEqual(1, bag.SelectedIndex);
            Assert.AreEqual(Fish, bag.SelectedItemId);
        }

        [Test]
        public void TryExchange_CalledTwice_SecondFailsWhenLinesRunOut()
        {
            var bag = new Inventory(FourSlots);
            bag.SetSlot(0, Fish, 5);

            Assert.IsTrue(Exchange(bag, new[] { Fish }, new[] { 3 }, Meal));
            AssertSlot(bag, 0, Fish, 2);
            AssertSlot(bag, 1, Meal, 1);

            Assert.IsFalse(Exchange(bag, new[] { Fish }, new[] { 3 }, Meal));

            AssertSlot(bag, 0, Fish, 2);
            AssertSlot(bag, 1, Meal, 1);
            AssertSlot(bag, 2, NoItem, 0);
            AssertSlot(bag, 3, NoItem, 0);
        }

        [Test]
        public void TryExchange_KeepsSelectionIndex()
        {
            var bag = new Inventory(FourSlots);
            bag.SetSlot(0, Fish, 3);
            bag.SetSelection(0);

            Assert.IsTrue(Exchange(bag, new[] { Fish }, new[] { 3 }, Meal));

            // 선택은 번호다. 고른 칸의 내용이 바뀌어도 번호는 그대로다.
            Assert.AreEqual(0, bag.SelectedIndex);
            Assert.AreEqual(Meal, bag.SelectedItemId);
        }

        [Test]
        public void TryExchange_InvalidArguments_Throw()
        {
            var bag = new Inventory(FourSlots);
            bag.SetSlot(0, Fish, 3);
            bag.SetSlot(1, Herb, 2);
            string[] ids = { Fish, Herb };
            int[] counts = { 2, 1 };

            Assert.Throws<ArgumentNullException>(
                () => bag.TryExchange(null, counts, 2, Meal, MealPerExchange, MealMaxStack));
            Assert.Throws<ArgumentNullException>(
                () => bag.TryExchange(ids, null, 2, Meal, MealPerExchange, MealMaxStack));

            Assert.Throws<ArgumentOutOfRangeException>(
                () => bag.TryExchange(ids, counts, 0, Meal, MealPerExchange, MealMaxStack), "줄이 없다");
            Assert.Throws<ArgumentOutOfRangeException>(
                () => bag.TryExchange(ids, counts, 3, Meal, MealPerExchange, MealMaxStack), "줄이 배열보다 길다");
            Assert.Throws<ArgumentOutOfRangeException>(
                () => bag.TryExchange(ids, new[] { 2 }, 2, Meal, MealPerExchange, MealMaxStack), "줄이 수의 배열보다 길다");
            Assert.Throws<ArgumentOutOfRangeException>(
                () => bag.TryExchange(ids, counts, 2, Meal, 0, MealMaxStack), "넣을 수가 0 이다");
            Assert.Throws<ArgumentOutOfRangeException>(
                () => bag.TryExchange(ids, counts, 2, Meal, MealPerExchange, 0), "넣을 것의 묶음이 0 이다");

            Assert.Throws<ArgumentException>(
                () => bag.TryExchange(new[] { Fish, NoItem }, counts, 2, Meal, MealPerExchange, MealMaxStack), "빈 줄 id");
            Assert.Throws<ArgumentException>(
                () => bag.TryExchange(new[] { Fish, null }, counts, 2, Meal, MealPerExchange, MealMaxStack), "null 줄 id");
            Assert.Throws<ArgumentException>(
                () => bag.TryExchange(ids, new[] { 2, 0 }, 2, Meal, MealPerExchange, MealMaxStack), "줄의 수가 0 이다");
            Assert.Throws<ArgumentException>(
                () => bag.TryExchange(new[] { Fish, Fish }, counts, 2, Meal, MealPerExchange, MealMaxStack), "같은 id 가 두 줄이다");
            Assert.Throws<ArgumentException>(
                () => bag.TryExchange(ids, counts, 2, NoItem, MealPerExchange, MealMaxStack), "넣을 id 가 비었다");
            Assert.Throws<ArgumentException>(
                () => bag.TryExchange(ids, counts, 2, Herb, MealPerExchange, MealMaxStack), "넣을 것이 뺄 줄에도 있다");

            // 던진 어느 호출도 칸을 바꾸지 않았다.
            AssertSlot(bag, 0, Fish, 3);
            AssertSlot(bag, 1, Herb, 2);
            AssertSlot(bag, 2, NoItem, 0);
            AssertSlot(bag, 3, NoItem, 0);
        }

        [Test]
        public void TryExchange_Called_DoesNotAllocate()
        {
            Inventory bag = CreateFullBagWithFish(3);

            // 줄의 배열은 재는 구간 밖에서 만든다 (부르는 쪽이 재사용하는 버퍼다).
            string[] ids = { Fish };
            int[] counts = { 3 };

            // 성공하는 호출(모자란지 보기, 자리 세기, 빼기, 넣기를 전부 지난다)과 되돌리기. 가방이 처음과 같아져 되풀이해 잴 수 있다.
            // 재는 람다 자체를 미리 한 번 부른다. 람다가 처음 불릴 때 한 번만 생기는 할당(컴파일)을 재는 구간 밖으로 뺀다.
            bool ok = false;
            TestDelegate measured = () =>
            {
                ok = bag.TryExchange(ids, counts, 1, Meal, MealPerExchange, MealMaxStack);
                bag.SetSlot(1, Fish, 3);
            };
            measured();
            Assert.IsTrue(ok, "준비: 가득 찬 가방에서 성공해야 네 걸음을 전부 지난다");
            ok = false;

            Assert.That(measured, Is.Not.AllocatingGCMemory());

            Assert.IsTrue(ok, "재는 호출이 돌지 않았다");
            AssertSlot(bag, 1, Fish, 3);
        }

        // 빈 칸이 없는 네 칸 가방: 칸 1 에 뺄 것, 나머지는 호미 하나씩.
        private static Inventory CreateFullBagWithFish(int fishCount)
        {
            var bag = new Inventory(FourSlots);
            bag.SetSlot(0, Hoe, 1);
            bag.SetSlot(1, Fish, fishCount);
            bag.SetSlot(2, Hoe, 1);
            bag.SetSlot(3, Hoe, 1);
            return bag;
        }

        // 줄 전부를 빼고 넣을 것 하나를 넣는다.
        private static bool Exchange(Inventory bag, string[] removeIds, int[] removeCounts, string addId)
        {
            return bag.TryExchange(removeIds, removeCounts, removeIds.Length, addId, MealPerExchange, MealMaxStack);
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
