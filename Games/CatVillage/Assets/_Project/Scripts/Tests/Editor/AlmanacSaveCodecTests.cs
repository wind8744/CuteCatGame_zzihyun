using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 도감의 장부와 "almanac" 섹션 DTO 사이의 변환과 복원 검증을 Unity 오브젝트 없이 확인한다.
    /// id 는 에셋에서 읽지 않고 여기에 글자로 적는다.
    /// </summary>
    public sealed class AlmanacSaveCodecTests
    {
        // 한 번 통과한 뒤에는 고치지 않는다. 바꾸려면 섹션 버전을 올린다. 글자가 다르면 골든이 아니라 DTO 의 필드 선언 순서를 맞춘다.
        private const string EmptyGolden = "{\"_items\":[],\"_gifts\":[]}";

        // 당근과 잉어를 얻고 모찌에게 호박을 주었다.
        private const string Golden =
            "{\"_items\":[\"Carrot\",\"Carp\"],\"_gifts\":[{\"_residentId\":\"Mochi\",\"_itemId\":\"Pumpkin\"}]}";

        private const string CarrotId = "Carrot";
        private const string CarpId = "Carp";
        private const string PumpkinId = "Pumpkin";
        private const string MochiId = "Mochi";

        // 칸이 있는 아이템 셋과 선물의 쌍 셋: (M, A), (M, B), (N, A).
        private const string ItemA = "A";
        private const string ItemB = "B";
        private const string ItemC = "C";
        private const string ResidentM = "M";
        private const string ResidentN = "N";

        // 칸이 없는 것.
        private const string ToolId = "Hoe";

        private const string EmptyObjectJson = "{}";
        private const string UnknownFieldJson = "{\"_items\":[\"A\"],\"_future\":3}";

        // 섹션 포장의 id 필드와 날짜에서 계산하는 값의 이름은 저장 글자에 나타나지 않는다.
        private const string WrapperIdText = "\"_id\":\"";
        private const string BannedWordOne = "eason";
        private const string BannedWordTwo = "eather";

        [Test]
        public void Capture_NullLedger_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => AlmanacSaveCodec.Capture(null));
        }

        [Test]
        public void Capture_EmptyLedger_MatchesGolden()
        {
            AlmanacSaveData data = AlmanacSaveCodec.Capture(CreateLedger());

            Assert.AreEqual(0, data.Items.Count);
            Assert.AreEqual(0, data.Gifts.Count);
            Assert.AreEqual(EmptyGolden, JsonUtility.ToJson(data));
        }

        [Test]
        public void Capture_ItemsAndGifts_MatchesGolden()
        {
            AlmanacLedger ledger = CreateGoldenLedger();
            Assert.IsTrue(ledger.MarkItem(CarrotId));
            Assert.IsTrue(ledger.MarkItem(CarpId));
            Assert.IsTrue(ledger.MarkGift(MochiId, PumpkinId));

            AlmanacSaveData data = AlmanacSaveCodec.Capture(ledger);

            Assert.AreEqual(Golden, JsonUtility.ToJson(data));
        }

        [Test]
        public void Capture_KeepsMarkOrder()
        {
            AlmanacLedger ledger = CreateLedger();
            ledger.MarkItem(ItemC);
            ledger.MarkItem(ItemA);
            ledger.MarkGift(ResidentN, ItemA);
            ledger.MarkGift(ResidentM, ItemA);

            AlmanacSaveData data = AlmanacSaveCodec.Capture(ledger);

            CollectionAssert.AreEqual(new[] { ItemC, ItemA }, data.Items);
            Assert.AreEqual(2, data.Gifts.Count);
            Assert.AreEqual(ResidentN, data.Gifts[0].ResidentId);
            Assert.AreEqual(ItemA, data.Gifts[0].ItemId);
            Assert.AreEqual(ResidentM, data.Gifts[1].ResidentId);
            Assert.AreEqual(ItemA, data.Gifts[1].ItemId);
        }

        [Test]
        public void Restore_NullArguments_Throw()
        {
            Assert.Throws<InvalidDataException>(() => AlmanacSaveCodec.Restore(null, CreateLedger()));
            Assert.Throws<ArgumentNullException>(() => AlmanacSaveCodec.Restore(new AlmanacSaveData(), null));

            // 이미 기록이 있는 장부에는 읽어 넣지 않는다 (아이템이든 선물이든).
            AlmanacLedger withItem = CreateLedger();
            withItem.MarkItem(ItemA);
            Assert.Throws<ArgumentException>(() => AlmanacSaveCodec.Restore(new AlmanacSaveData(), withItem));

            AlmanacLedger withGift = CreateLedger();
            withGift.MarkGift(ResidentM, ItemA);
            Assert.Throws<ArgumentException>(() => AlmanacSaveCodec.Restore(new AlmanacSaveData(), withGift));
        }

        [Test]
        public void Restore_NullLists_ReadAsEmpty()
        {
            AlmanacLedger ledger = CreateLedger();

            int skipped = AlmanacSaveCodec.Restore(new AlmanacSaveData(null, null), ledger);

            Assert.AreEqual(0, skipped);
            Assert.AreEqual(0, ledger.ItemCount);
            Assert.AreEqual(0, ledger.GiftCount);
        }

        [Test]
        public void Restore_RoundTrip_KeepsEverything()
        {
            AlmanacLedger source = CreateLedger();
            source.MarkItem(ItemB);
            source.MarkItem(ItemC);
            source.MarkItem(ItemA);
            source.MarkGift(ResidentN, ItemA);
            source.MarkGift(ResidentM, ItemB);
            source.MarkGift(ResidentM, ItemA);

            // 파일을 거친 것과 같게 글자로 바꿨다가 다시 읽는다.
            string json = JsonUtility.ToJson(AlmanacSaveCodec.Capture(source));
            AlmanacLedger restored = CreateLedger();
            int skipped = AlmanacSaveCodec.Restore(JsonUtility.FromJson<AlmanacSaveData>(json), restored);

            Assert.AreEqual(0, skipped);
            Assert.AreEqual(source.ItemCount, restored.ItemCount);
            for (int i = 0; i < source.ItemCount; i++)
            {
                Assert.AreEqual(source.GetItemId(i), restored.GetItemId(i), "아이템의 순서");
            }

            Assert.AreEqual(source.GiftCount, restored.GiftCount);
            for (int i = 0; i < source.GiftCount; i++)
            {
                Assert.AreEqual(source.GetGiftResidentId(i), restored.GetGiftResidentId(i), "선물의 주민의 순서");
                Assert.AreEqual(source.GetGiftItemId(i), restored.GetGiftItemId(i), "선물의 아이템의 순서");
            }

            Assert.AreEqual(json, JsonUtility.ToJson(AlmanacSaveCodec.Capture(restored)));
        }

        [Test]
        public void Restore_NullOrEmptyItem_Throws()
        {
            var withNull = new AlmanacSaveData(new List<string> { ItemA, null }, new List<AlmanacGiftSaveData>());
            var withEmpty = new AlmanacSaveData(new List<string> { ItemA, string.Empty }, new List<AlmanacGiftSaveData>());

            Assert.Throws<InvalidDataException>(() => AlmanacSaveCodec.Restore(withNull, CreateLedger()));
            Assert.Throws<InvalidDataException>(() => AlmanacSaveCodec.Restore(withEmpty, CreateLedger()));
        }

        [Test]
        public void Restore_DuplicateItem_Throws()
        {
            var duplicated = new AlmanacSaveData(new List<string> { ItemA, ItemA }, new List<AlmanacGiftSaveData>());
            Assert.Throws<InvalidDataException>(() => AlmanacSaveCodec.Restore(duplicated, CreateLedger()));

            // 칸이 없는 id 는 겹쳐 있어도 건너뛰기만 한다 (줄마다 센다).
            var untracked = new AlmanacSaveData(new List<string> { ToolId, ToolId }, new List<AlmanacGiftSaveData>());
            AlmanacLedger ledger = CreateLedger();
            Assert.AreEqual(2, AlmanacSaveCodec.Restore(untracked, ledger));
            Assert.AreEqual(0, ledger.ItemCount);
        }

        [Test]
        public void Restore_UntrackedItem_SkipsAndCounts()
        {
            var data = new AlmanacSaveData(new List<string> { ItemA, ToolId, ItemB }, new List<AlmanacGiftSaveData>());
            AlmanacLedger ledger = CreateLedger();

            int skipped = AlmanacSaveCodec.Restore(data, ledger);

            Assert.AreEqual(1, skipped);
            Assert.AreEqual(2, ledger.ItemCount);
            Assert.AreEqual(ItemA, ledger.GetItemId(0));
            Assert.AreEqual(ItemB, ledger.GetItemId(1));
            Assert.IsFalse(ledger.HasItem(ToolId));
        }

        [Test]
        public void Restore_NullGiftEntry_Throws()
        {
            var data = new AlmanacSaveData(new List<string>(), new List<AlmanacGiftSaveData> { null });

            Assert.Throws<InvalidDataException>(() => AlmanacSaveCodec.Restore(data, CreateLedger()));
        }

        [Test]
        public void Restore_GiftWithEmptyId_Throws()
        {
            var emptyResident = new AlmanacSaveData(
                new List<string>(), new List<AlmanacGiftSaveData> { new AlmanacGiftSaveData(string.Empty, ItemA) });
            var nullItem = new AlmanacSaveData(
                new List<string>(), new List<AlmanacGiftSaveData> { new AlmanacGiftSaveData(ResidentM, null) });

            Assert.Throws<InvalidDataException>(() => AlmanacSaveCodec.Restore(emptyResident, CreateLedger()));
            Assert.Throws<InvalidDataException>(() => AlmanacSaveCodec.Restore(nullItem, CreateLedger()));
        }

        [Test]
        public void Restore_DuplicateGift_Throws()
        {
            var data = new AlmanacSaveData(
                new List<string>(),
                new List<AlmanacGiftSaveData>
                {
                    new AlmanacGiftSaveData(ResidentM, ItemA),
                    new AlmanacGiftSaveData(ResidentM, ItemA),
                });

            Assert.Throws<InvalidDataException>(() => AlmanacSaveCodec.Restore(data, CreateLedger()));
        }

        [Test]
        public void Restore_UntrackedGift_SkipsAndCounts()
        {
            var data = new AlmanacSaveData(
                new List<string>(),
                new List<AlmanacGiftSaveData>
                {
                    new AlmanacGiftSaveData(ResidentM, ItemA),
                    new AlmanacGiftSaveData(ResidentN, ItemB),
                });
            AlmanacLedger ledger = CreateLedger();

            int skipped = AlmanacSaveCodec.Restore(data, ledger);

            Assert.AreEqual(1, skipped);
            Assert.AreEqual(1, ledger.GiftCount);
            Assert.IsTrue(ledger.HasGift(ResidentM, ItemA));
            Assert.IsFalse(ledger.HasGift(ResidentN, ItemB));
        }

        [Test]
        public void Restore_Golden_ReadsItemsAndGifts()
        {
            AlmanacLedger ledger = CreateGoldenLedger();

            int skipped = AlmanacSaveCodec.Restore(JsonUtility.FromJson<AlmanacSaveData>(Golden), ledger);

            Assert.AreEqual(0, skipped);
            Assert.AreEqual(2, ledger.ItemCount);
            Assert.AreEqual(CarrotId, ledger.GetItemId(0));
            Assert.AreEqual(CarpId, ledger.GetItemId(1));
            Assert.AreEqual(1, ledger.GiftCount);
            Assert.IsTrue(ledger.HasGift(MochiId, PumpkinId));
        }

        [Test]
        public void Restore_EmptyJsonObject_ReadsEmpty()
        {
            // 필드가 빠진 글자는 목록이 null 이든 빈 목록이든 빈 장부로 읽힌다.
            AlmanacSaveData data = JsonUtility.FromJson<AlmanacSaveData>(EmptyObjectJson);
            Assert.IsNotNull(data, "준비: 빈 객체는 DTO 로 읽힌다");
            AlmanacLedger ledger = CreateLedger();

            int skipped = AlmanacSaveCodec.Restore(data, ledger);

            Assert.AreEqual(0, skipped);
            Assert.AreEqual(0, ledger.ItemCount);
            Assert.AreEqual(0, ledger.GiftCount);
        }

        [Test]
        public void Restore_UnknownField_IsIgnored()
        {
            AlmanacLedger ledger = CreateLedger();

            int skipped = AlmanacSaveCodec.Restore(JsonUtility.FromJson<AlmanacSaveData>(UnknownFieldJson), ledger);

            Assert.AreEqual(0, skipped);
            Assert.AreEqual(1, ledger.ItemCount);
            Assert.AreEqual(ItemA, ledger.GetItemId(0));
            Assert.AreEqual(0, ledger.GiftCount);
        }

        [Test]
        public void SaveText_NeverContainsWrapperIdOrBannedWords()
        {
            AlmanacLedger ledger = CreateLedger();
            ledger.MarkItem(ItemA);
            ledger.MarkItem(ItemB);
            ledger.MarkItem(ItemC);
            ledger.MarkGift(ResidentM, ItemA);
            ledger.MarkGift(ResidentM, ItemB);
            ledger.MarkGift(ResidentN, ItemA);

            string json = JsonUtility.ToJson(AlmanacSaveCodec.Capture(ledger));

            Assert.AreEqual(ledger.TrackedItemCount, ledger.ItemCount, "준비: 가득 찬 장부");
            Assert.AreEqual(ledger.TrackedGiftCount, ledger.GiftCount, "준비: 가득 찬 장부");
            StringAssert.Contains(ResidentN, json, "준비: 선물이 글자에 실렸다");
            StringAssert.DoesNotContain(WrapperIdText, json);
            StringAssert.DoesNotContain(BannedWordOne, json);
            StringAssert.DoesNotContain(BannedWordTwo, json);
        }

        // 아이템 {A, B, C}, 선물 {(M, A), (M, B), (N, A)}.
        private static AlmanacLedger CreateLedger()
        {
            return new AlmanacLedger(
                new[] { ItemA, ItemB, ItemC },
                new[] { ResidentM, ResidentM, ResidentN },
                new[] { ItemA, ItemB, ItemA });
        }

        // 골든의 글자에 나오는 것에 칸이 있는 장부.
        private static AlmanacLedger CreateGoldenLedger()
        {
            return new AlmanacLedger(new[] { CarrotId, CarpId }, new[] { MochiId }, new[] { PumpkinId });
        }
    }
}
