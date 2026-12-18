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
        // 버전 2 (M11b S18): 받을 자격이 생긴 기념 가구의 목록이 끝에 붙었다.
        private const string EmptyGolden = "{\"_items\":[],\"_gifts\":[],\"_earned\":[]}";

        // 버전 1 의 글자 (M11a 까지의 파일). 그대로 읽혀야 한다.
        // 당근과 잉어를 얻고 모찌에게 호박을 주었다.
        private const string GoldenV1 =
            "{\"_items\":[\"Carrot\",\"Carp\"],\"_gifts\":[{\"_residentId\":\"Mochi\",\"_itemId\":\"Pumpkin\"}]}";

        // 버전 2 의 글자: 같은 기록에 받을 자격 하나.
        private const string Golden =
            "{\"_items\":[\"Carrot\",\"Carp\"],\"_gifts\":[{\"_residentId\":\"Mochi\",\"_itemId\":\"Pumpkin\"}],"
            + "\"_earned\":[\"TrophyCrops\"]}";

        private const string TrophyCropsId = "TrophyCrops";
        private const string TrophyFishId = "TrophyFish";
        private const string TrophyRanchId = "TrophyRanch";
        private const string TrophyDishesId = "TrophyDishes";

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
            Assert.AreEqual(0, data.Earned.Count);
            Assert.AreEqual(EmptyGolden, JsonUtility.ToJson(data));
        }

        [Test]
        public void Capture_ItemsAndGifts_MatchesGolden()
        {
            AlmanacLedger ledger = CreateGoldenLedger();
            Assert.IsTrue(ledger.MarkItem(CarrotId));
            Assert.IsTrue(ledger.MarkItem(CarpId));
            Assert.IsTrue(ledger.MarkGift(MochiId, PumpkinId));
            Assert.IsTrue(ledger.MarkEarned(TrophyCropsId));

            AlmanacSaveData data = AlmanacSaveCodec.Capture(ledger);

            Assert.AreEqual(Golden, JsonUtility.ToJson(data));
        }

        [Test]
        public void Version_IsTwoAndTheLastWithoutEarnedIsOne()
        {
            // 섹션의 버전은 파일에 적힌다. 자격의 목록을 더하며 2 가 됐다 (S18). 바꾸면 이주를 함께 둔다.
            Assert.AreEqual(2, AlmanacSaveCodec.CurrentVersion);
            Assert.AreEqual(1, AlmanacSaveCodec.LastVersionWithoutEarned);
        }

        [Test]
        public void IsFirstVersionCell_OnlyTheCellsThatCategoryHadAtVersionOne()
        {
            // 버전 1 의 파일이 적힌 때 (M11a) 의 칸. 분류는 기념 가구의 id 로 가리킨다. 이 글자는 옛 파일과 맞물려 있어 바꾸지 않는다.
            // (분류마다의 수와 지금의 표와의 맞물림은 AlmanacAssetTests 가 본다.)
            Assert.IsTrue(AlmanacSaveCodec.IsFirstVersionCell(TrophyRanchId, "Egg"));
            Assert.IsTrue(AlmanacSaveCodec.IsFirstVersionCell(TrophyRanchId, "Milk"));
            Assert.IsTrue(AlmanacSaveCodec.IsFirstVersionCell(TrophyDishesId, "Pudding"));
            Assert.IsTrue(AlmanacSaveCodec.IsFirstVersionCell(TrophyDishesId, "CarrotCake"));
            Assert.IsTrue(AlmanacSaveCodec.IsFirstVersionCell(TrophyCropsId, CarrotId));
            Assert.IsTrue(AlmanacSaveCodec.IsFirstVersionCell(TrophyFishId, CarpId));

            // 그 뒤에 분류에 더한 칸 (M11b 의 가공품 셋과 요리 둘) 은 어느 분류에서도 그때의 칸이 아니다.
            string[] trophies = { TrophyCropsId, TrophyFishId, "TrophyForage", TrophyRanchId, TrophyDishesId, "TrophyFurniture" };
            string[] added = { "Cheese", "PickledEgg", "AgedCheese", "CheeseOmelet", "EggSalad" };

            // 포함 목록이다: 앞으로 더할 칸 (아직 없는 id) 도 목록을 고치지 않은 채로 그때의 칸이 아니다. 빼기 목록이면 여기서 true 가 된다.
            string[] never = { "Yogurt", "SomethingNew", ToolId, string.Empty, null };
            foreach (string trophy in trophies)
            {
                foreach (string id in added)
                {
                    Assert.IsFalse(AlmanacSaveCodec.IsFirstVersionCell(trophy, id), "뒤에 더한 칸을 그때의 칸으로 봤다: " + trophy + ", " + id);
                }

                foreach (string id in never)
                {
                    Assert.IsFalse(AlmanacSaveCodec.IsFirstVersionCell(trophy, id), "목록에 없는 것을 그때의 칸으로 봤다: " + trophy + ", " + id);
                }
            }

            // 다른 분류의 칸, 아이템의 칸이 없는 분류, 모르는 분류는 false 다.
            Assert.IsFalse(AlmanacSaveCodec.IsFirstVersionCell(TrophyDishesId, "Egg"), "목장의 칸을 요리의 칸으로 봤다");
            Assert.IsFalse(AlmanacSaveCodec.IsFirstVersionCell(TrophyRanchId, CarrotId), "작물의 칸을 목장의 칸으로 봤다");
            Assert.IsFalse(AlmanacSaveCodec.IsFirstVersionCell("TrophyPets", "Egg"));
            Assert.IsFalse(AlmanacSaveCodec.IsFirstVersionCell("TrophyResidents", "Egg"));
            Assert.IsFalse(AlmanacSaveCodec.IsFirstVersionCell(string.Empty, "Egg"));
            Assert.IsFalse(AlmanacSaveCodec.IsFirstVersionCell(null, "Egg"));
        }

        [Test]
        public void Restore_Earned_RoundTripKeepsOrder()
        {
            AlmanacLedger source = CreateGoldenLedger();
            Assert.IsTrue(source.MarkEarned(TrophyFishId));
            Assert.IsTrue(source.MarkEarned(TrophyCropsId));

            string json = JsonUtility.ToJson(AlmanacSaveCodec.Capture(source));
            AlmanacLedger restored = CreateGoldenLedger();
            int skipped = AlmanacSaveCodec.Restore(JsonUtility.FromJson<AlmanacSaveData>(json), restored);

            Assert.AreEqual(0, skipped);
            Assert.AreEqual(2, restored.EarnedCount);
            Assert.AreEqual(TrophyFishId, restored.GetEarnedId(0));
            Assert.AreEqual(TrophyCropsId, restored.GetEarnedId(1));
            Assert.AreEqual(json, JsonUtility.ToJson(AlmanacSaveCodec.Capture(restored)));
        }

        [Test]
        public void Restore_UntrackedEarned_SkipsAndCounts()
        {
            // 표에서 사라진 기념 가구의 자격은 건너뛴다 (던지지 않는다).
            const string json = "{\"_items\":[],\"_gifts\":[],\"_earned\":[\"TrophyGone\",\"TrophyFish\"]}";
            AlmanacLedger ledger = CreateGoldenLedger();

            int skipped = AlmanacSaveCodec.Restore(JsonUtility.FromJson<AlmanacSaveData>(json), ledger);

            Assert.AreEqual(1, skipped);
            Assert.AreEqual(1, ledger.EarnedCount);
            Assert.IsTrue(ledger.HasEarned(TrophyFishId));
        }

        [Test]
        public void Restore_DuplicateOrEmptyEarned_Throws()
        {
            const string duplicate = "{\"_items\":[],\"_gifts\":[],\"_earned\":[\"TrophyFish\",\"TrophyFish\"]}";
            const string empty = "{\"_items\":[],\"_gifts\":[],\"_earned\":[\"\"]}";

            Assert.Throws<InvalidDataException>(
                () => AlmanacSaveCodec.Restore(JsonUtility.FromJson<AlmanacSaveData>(duplicate), CreateGoldenLedger()));
            Assert.Throws<InvalidDataException>(
                () => AlmanacSaveCodec.Restore(JsonUtility.FromJson<AlmanacSaveData>(empty), CreateGoldenLedger()));
        }

        [Test]
        public void Restore_IntoLedgerWithEarned_Throws()
        {
            AlmanacLedger ledger = CreateGoldenLedger();
            ledger.MarkEarned(TrophyFishId);

            Assert.Throws<ArgumentException>(
                () => AlmanacSaveCodec.Restore(JsonUtility.FromJson<AlmanacSaveData>(EmptyGolden), ledger));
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
        public void Restore_VersionOneGolden_ReadsItemsAndGiftsAndNoEarned()
        {
            // 버전 1 의 글자에는 자격의 목록이 없다. 빈 목록으로 읽는다 (그때 다 찼던 분류의 자격은 도감의 주인이 채운다).
            AlmanacLedger ledger = CreateGoldenLedger();

            int skipped = AlmanacSaveCodec.Restore(JsonUtility.FromJson<AlmanacSaveData>(GoldenV1), ledger);

            Assert.AreEqual(0, ledger.EarnedCount, "버전 1 의 글자에서 자격을 읽었다");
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
            return new AlmanacLedger(
                new[] { CarrotId, CarpId }, new[] { MochiId }, new[] { PumpkinId }, new[] { TrophyCropsId, TrophyFishId });
        }
    }
}
