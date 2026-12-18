using System;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 도감의 장부를 Unity 오브젝트 없이 확인한다: 칸이 있는 것만, 한 번만, 기록한 순서로 남고 줄지 않는다.
    /// id 는 에셋에서 읽지 않고 여기에 글자로 적는다.
    /// </summary>
    public sealed class AlmanacLedgerTests
    {
        // 칸이 있는 아이템 셋.
        private const string TrophyA = "TrophyA";
        private const string TrophyB = "TrophyB";
        private const string ItemA = "A";
        private const string ItemB = "B";
        private const string ItemC = "C";
        private const int TrackedItemCount = 3;

        // 칸이 있는 선물의 쌍 셋: (M, A), (M, B), (N, A).
        private const string ResidentM = "M";
        private const string ResidentN = "N";
        private const int TrackedGiftCount = 3;

        // 칸이 없는 것.
        private const string ToolId = "Hoe";
        private const string UnknownResident = "X";
        private const string LowerCaseA = "a";

        [Test]
        public void Constructor_NullArguments_Throw()
        {
            string[] items = TrackedItems();
            string[] residents = GiftResidents();
            string[] gifts = GiftItems();

            Assert.Throws<ArgumentNullException>(() => new AlmanacLedger(null, residents, gifts));
            Assert.Throws<ArgumentNullException>(() => new AlmanacLedger(items, null, gifts));
            Assert.Throws<ArgumentNullException>(() => new AlmanacLedger(items, residents, null));
        }

        [Test]
        public void Constructor_EmptyOrDuplicateIds_Throw()
        {
            string[] items = TrackedItems();
            string[] residents = GiftResidents();
            string[] gifts = GiftItems();

            // 빈 id 와 null id.
            Assert.Throws<ArgumentException>(() => new AlmanacLedger(new[] { ItemA, string.Empty }, residents, gifts));
            Assert.Throws<ArgumentException>(() => new AlmanacLedger(new[] { ItemA, null }, residents, gifts));
            Assert.Throws<ArgumentException>(
                () => new AlmanacLedger(items, new[] { string.Empty }, new[] { ItemA }));
            Assert.Throws<ArgumentException>(
                () => new AlmanacLedger(items, new[] { ResidentM }, new[] { string.Empty }));

            // 겹친 아이템과 겹친 쌍.
            Assert.Throws<ArgumentException>(() => new AlmanacLedger(new[] { ItemA, ItemB, ItemA }, residents, gifts));
            Assert.Throws<ArgumentException>(
                () => new AlmanacLedger(items, new[] { ResidentM, ResidentM }, new[] { ItemA, ItemA }));

            // 길이가 다른 쌍 배열.
            Assert.Throws<ArgumentException>(
                () => new AlmanacLedger(items, new[] { ResidentM, ResidentN }, new[] { ItemA }));

            // 빈 배열 셋은 칸이 없는 장부다.
            var empty = new AlmanacLedger(new string[0], new string[0], new string[0]);
            Assert.AreEqual(0, empty.TrackedItemCount);
            Assert.AreEqual(0, empty.TrackedGiftCount);
        }

        [Test]
        public void Constructor_Counts_MatchInputs()
        {
            AlmanacLedger ledger = CreateLedger();

            Assert.AreEqual(TrackedItemCount, ledger.TrackedItemCount);
            Assert.AreEqual(TrackedGiftCount, ledger.TrackedGiftCount);
            Assert.AreEqual(0, ledger.ItemCount);
            Assert.AreEqual(0, ledger.GiftCount);
            Assert.IsTrue(ledger.IsTrackedItem(ItemA));
            Assert.IsFalse(ledger.IsTrackedItem(ToolId));
            Assert.IsTrue(ledger.IsTrackedGift(ResidentN, ItemA));
            Assert.IsFalse(ledger.IsTrackedGift(ResidentN, ItemB));
        }

        [Test]
        public void MarkItem_Tracked_ReturnsTrueOnce()
        {
            AlmanacLedger ledger = CreateLedger();

            Assert.IsTrue(ledger.MarkItem(ItemA));
            Assert.IsFalse(ledger.MarkItem(ItemA));

            Assert.AreEqual(1, ledger.ItemCount);
            Assert.IsTrue(ledger.HasItem(ItemA));
            Assert.IsFalse(ledger.HasItem(ItemB));
        }

        [Test]
        public void MarkItem_Untracked_ReturnsFalseAndKeepsCount()
        {
            AlmanacLedger ledger = CreateLedger();

            Assert.IsFalse(ledger.MarkItem(ToolId));

            Assert.AreEqual(0, ledger.ItemCount);
            Assert.IsFalse(ledger.HasItem(ToolId));
        }

        [Test]
        public void MarkItem_NullOrEmpty_ReturnsFalse()
        {
            AlmanacLedger ledger = CreateLedger();

            Assert.IsFalse(ledger.MarkItem(null));
            Assert.IsFalse(ledger.MarkItem(string.Empty));

            Assert.AreEqual(0, ledger.ItemCount);
            Assert.IsFalse(ledger.HasItem(null));
            Assert.IsFalse(ledger.HasItem(string.Empty));
        }

        [Test]
        public void MarkItem_Order_IsMarkOrder()
        {
            AlmanacLedger ledger = CreateLedger();

            ledger.MarkItem(ItemC);
            ledger.MarkItem(ItemA);
            ledger.MarkItem(ItemB);

            Assert.AreEqual(TrackedItemCount, ledger.ItemCount);
            Assert.AreEqual(ItemC, ledger.GetItemId(0));
            Assert.AreEqual(ItemA, ledger.GetItemId(1));
            Assert.AreEqual(ItemB, ledger.GetItemId(2));
        }

        [Test]
        public void GetItemId_OutOfRange_Throws()
        {
            AlmanacLedger ledger = CreateLedger();
            ledger.MarkItem(ItemA);

            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.GetItemId(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.GetItemId(ledger.ItemCount));
        }

        [Test]
        public void HasItem_IsCaseSensitive()
        {
            AlmanacLedger ledger = CreateLedger();

            Assert.IsTrue(ledger.MarkItem(ItemA));

            Assert.IsFalse(ledger.HasItem(LowerCaseA));
            Assert.IsFalse(ledger.MarkItem(LowerCaseA), "대소문자가 다른 id 는 칸이 없는 id 다");
            Assert.AreEqual(1, ledger.ItemCount);
        }

        [Test]
        public void MarkGift_Tracked_ReturnsTrueOnce()
        {
            AlmanacLedger ledger = CreateLedger();

            Assert.IsTrue(ledger.MarkGift(ResidentM, ItemA));
            Assert.IsFalse(ledger.MarkGift(ResidentM, ItemA));

            Assert.AreEqual(1, ledger.GiftCount);
            Assert.IsTrue(ledger.HasGift(ResidentM, ItemA));
        }

        [Test]
        public void MarkGift_UntrackedPair_ReturnsFalse()
        {
            AlmanacLedger ledger = CreateLedger();

            Assert.IsFalse(ledger.MarkGift(ResidentN, ItemB), "그 주민의 칸이 아닌 선물");
            Assert.IsFalse(ledger.MarkGift(UnknownResident, ItemA), "칸이 없는 주민");
            Assert.IsFalse(ledger.MarkGift(ResidentM, ToolId), "칸이 없는 아이템");

            Assert.AreEqual(0, ledger.GiftCount);
            Assert.IsFalse(ledger.HasGift(ResidentN, ItemB));
            Assert.IsFalse(ledger.HasGift(UnknownResident, ItemA));
            Assert.IsFalse(ledger.HasGift(ResidentM, ToolId));
        }

        [Test]
        public void MarkGift_SameItemDifferentResident_AreSeparate()
        {
            AlmanacLedger ledger = CreateLedger();

            Assert.IsTrue(ledger.MarkGift(ResidentM, ItemA));
            Assert.IsFalse(ledger.HasGift(ResidentN, ItemA), "다른 주민의 같은 선물은 따로 센다");

            Assert.IsTrue(ledger.MarkGift(ResidentN, ItemA));
            Assert.AreEqual(2, ledger.GiftCount);
            Assert.IsTrue(ledger.HasGift(ResidentN, ItemA));
        }

        [Test]
        public void MarkGift_NullOrEmpty_ReturnsFalse()
        {
            AlmanacLedger ledger = CreateLedger();

            Assert.IsFalse(ledger.MarkGift(null, ItemA));
            Assert.IsFalse(ledger.MarkGift(string.Empty, ItemA));
            Assert.IsFalse(ledger.MarkGift(ResidentM, null));
            Assert.IsFalse(ledger.MarkGift(ResidentM, string.Empty));

            Assert.AreEqual(0, ledger.GiftCount);
            Assert.IsFalse(ledger.HasGift(null, ItemA));
            Assert.IsFalse(ledger.HasGift(ResidentM, string.Empty));
        }

        [Test]
        public void CountGifts_CountsPerResident()
        {
            AlmanacLedger ledger = CreateLedger();

            ledger.MarkGift(ResidentM, ItemA);
            ledger.MarkGift(ResidentM, ItemB);
            ledger.MarkGift(ResidentN, ItemA);

            Assert.AreEqual(2, ledger.CountGifts(ResidentM));
            Assert.AreEqual(1, ledger.CountGifts(ResidentN));
            Assert.AreEqual(0, ledger.CountGifts(UnknownResident));
            Assert.AreEqual(0, ledger.CountGifts(null));
        }

        [Test]
        public void GetGift_Order_IsMarkOrder()
        {
            AlmanacLedger ledger = CreateLedger();

            ledger.MarkGift(ResidentN, ItemA);
            ledger.MarkGift(ResidentM, ItemB);

            Assert.AreEqual(2, ledger.GiftCount);
            Assert.AreEqual(ResidentN, ledger.GetGiftResidentId(0));
            Assert.AreEqual(ItemA, ledger.GetGiftItemId(0));
            Assert.AreEqual(ResidentM, ledger.GetGiftResidentId(1));
            Assert.AreEqual(ItemB, ledger.GetGiftItemId(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.GetGiftResidentId(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.GetGiftResidentId(ledger.GiftCount));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.GetGiftItemId(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.GetGiftItemId(ledger.GiftCount));
        }

        [Test]
        public void MarkAndHas_KnownEntries_DoNotAllocate()
        {
            AlmanacLedger ledger = CreateLedger();
            ledger.MarkItem(ItemA);
            ledger.MarkItem(ItemB);
            ledger.MarkItem(ItemC);
            ledger.MarkGift(ResidentM, ItemA);
            ledger.MarkGift(ResidentM, ItemB);
            ledger.MarkGift(ResidentN, ItemA);

            // 재는 람다 자체를 미리 한 번 부른다. 람다가 처음 불릴 때 한 번만 생기는 할당(컴파일)을 재는 구간 밖으로 뺀다.
            int newMarks = 0;
            int hits = 0;
            TestDelegate measured = () =>
            {
                newMarks += ledger.MarkItem(ItemA) ? 1 : 0;
                hits += ledger.HasItem(ItemA) ? 1 : 0;
                newMarks += ledger.MarkGift(ResidentM, ItemA) ? 1 : 0;
                hits += ledger.HasGift(ResidentM, ItemA) ? 1 : 0;
            };
            measured();
            Assert.AreEqual(0, newMarks, "준비: 이미 있는 것은 다시 기록되지 않는다");
            Assert.AreEqual(2, hits, "준비: 이미 있는 것은 있다고 답한다");

            Assert.That(measured, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void MarkEarned_TrackedTrophy_IsKeptOnceInOrder()
        {
            // 받을 자격 (S18): 표에 있는 기념 가구만, 한 번만, 생긴 순서로 남는다. 칸이 늘어 분류가 다시 덜 찬 것이 돼도 지워지지 않는다 (지우는 길이 없다).
            var ledger = new AlmanacLedger(TrackedItems(), GiftResidents(), GiftItems(), new[] { TrophyA, TrophyB });
            Assert.AreEqual(0, ledger.EarnedCount);
            Assert.IsFalse(ledger.HasEarned(TrophyA));

            Assert.IsTrue(ledger.MarkEarned(TrophyB));
            Assert.IsTrue(ledger.MarkEarned(TrophyA));
            Assert.IsFalse(ledger.MarkEarned(TrophyB), "같은 자격이 두 번 기록됐다");

            Assert.AreEqual(2, ledger.EarnedCount);
            Assert.AreEqual(TrophyB, ledger.GetEarnedId(0));
            Assert.AreEqual(TrophyA, ledger.GetEarnedId(1));
            Assert.IsTrue(ledger.HasEarned(TrophyA));
            Assert.IsTrue(ledger.IsTrackedTrophy(TrophyA));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.GetEarnedId(2));
        }

        [Test]
        public void MarkEarned_UntrackedNullOrEmpty_ReturnsFalse()
        {
            var ledger = new AlmanacLedger(TrackedItems(), GiftResidents(), GiftItems(), new[] { TrophyA });

            Assert.IsFalse(ledger.MarkEarned(TrophyB), "표에 없는 기념 가구의 자격이 기록됐다");
            Assert.IsFalse(ledger.MarkEarned(null));
            Assert.IsFalse(ledger.MarkEarned(string.Empty));
            Assert.IsFalse(ledger.HasEarned(null));
            Assert.IsFalse(ledger.IsTrackedTrophy(ItemA), "아이템의 칸을 기념 가구로 봤다");
            Assert.AreEqual(0, ledger.EarnedCount);

            // 기념 가구의 표가 없는 장부 (셋을 받는 옛 생성자) 는 자격을 받지 않는다.
            Assert.IsFalse(CreateLedger().MarkEarned(TrophyA));
        }

        [Test]
        public void Constructor_BadTrophyIds_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new AlmanacLedger(TrackedItems(), GiftResidents(), GiftItems(), null));
            Assert.Throws<ArgumentException>(
                () => new AlmanacLedger(TrackedItems(), GiftResidents(), GiftItems(), new[] { TrophyA, string.Empty }));
            Assert.Throws<ArgumentException>(
                () => new AlmanacLedger(TrackedItems(), GiftResidents(), GiftItems(), new[] { TrophyA, TrophyA }));
        }

        private static AlmanacLedger CreateLedger()
        {
            return new AlmanacLedger(TrackedItems(), GiftResidents(), GiftItems());
        }

        private static string[] TrackedItems()
        {
            return new[] { ItemA, ItemB, ItemC };
        }

        private static string[] GiftResidents()
        {
            return new[] { ResidentM, ResidentM, ResidentN };
        }

        private static string[] GiftItems()
        {
            return new[] { ItemA, ItemB, ItemA };
        }
    }
}
