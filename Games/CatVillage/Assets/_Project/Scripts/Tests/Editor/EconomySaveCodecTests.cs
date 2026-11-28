using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 재화·출하 상자의 모델과 "economy" 섹션 DTO 사이의 변환과 복원 검증을 Unity 오브젝트 없이 확인한다.
    /// 아이템의 최대 묶음은 가짜 규칙으로 준다 (아는 아이템이면 양수, 모르는 아이템이면 0).
    /// </summary>
    public sealed class EconomySaveCodecTests
    {
        // 재화 125 와 두 항목. EconomySaveDataTests 의 골든과 같은 글자다.
        private const string EconomyGoldenV1 =
            "{\"_coins\":125,\"_bin\":[{\"_itemId\":\"Catnip\",\"_count\":3},{\"_itemId\":\"Pumpkin\",\"_count\":1}]}";

        // 상자에 수확물과 씨앗이 함께 든 섹션. 버전 1 과 같은 모양이다 (씨앗의 항목도 아이템 id 와 수다).
        private const string EconomyWithSeedsJson =
            "{\"_coins\":40,\"_bin\":[{\"_itemId\":\"Catnip\",\"_count\":3},{\"_itemId\":\"CarrotSeeds\",\"_count\":6}]}";

        private const string EmptyObjectJson = "{}";

        // 목록의 타입이 어긋난 섹션. JsonUtility 는 던지지 않고 빈 목록으로 읽는다.
        private const string WrongTypedBinJson = "{\"_coins\":50,\"_bin\":3}";

        private const string HoeId = "Hoe";
        private const string WateringCanId = "WateringCan";
        private const string CatnipId = "Catnip";
        private const string CarrotId = "Carrot";
        private const string PumpkinId = "Pumpkin";
        private const string CarrotSeedsId = "CarrotSeeds";
        private const string UnknownItemId = "Ghost";
        private const string SeedsSuffix = "Seeds";
        private const int ToolMaxStack = 1;
        private const int StackMaxStack = 99;

        // 실제 설정과 같은 재화의 상한.
        private const int MaxCoins = 999999;
        private const int CoinsAboveMax = 5000000;

        private const int GoldenCoins = 125;
        private const int GoldenEntryCount = 2;
        private const int GoldenCatnipCount = 3;
        private const int GoldenPumpkinCount = 1;

        // 씨앗이 든 섹션의 값.
        private const int SeedsJsonCoins = 40;
        private const int SeedsJsonEntryCount = 2;
        private const int SeedsJsonSeedCount = 6;

        // 어긋난 값을 만드는 케이스들의 재화. 검사가 넣기보다 먼저면 던진 뒤의 지갑은 0 이다.
        private const int ValidCoins = 77;
        private const int NegativeCoins = -5;
        private const int WrongTypedBinCoins = 50;

        // 가방의 묶음(99)보다 큰 수. 상자는 같은 수확물의 여러 칸을 한 항목에 합친다.
        private const int CountAboveMaxStack = 250;

        [Test]
        public void Capture_WalletAndBin_MatchesGoldenV1()
        {
            Wallet wallet = CreateWallet();
            wallet.Set(GoldenCoins);
            var shipment = new Shipment();
            shipment.Add(CatnipId, GoldenCatnipCount);
            shipment.Add(PumpkinId, GoldenPumpkinCount);

            string json = JsonUtility.ToJson(EconomySaveCodec.Capture(wallet, shipment));

            Assert.AreEqual(EconomyGoldenV1, json);
        }

        [Test]
        public void Restore_GoldenV1_RebuildsWalletAndBin()
        {
            Wallet wallet = CreateWallet();
            var shipment = new Shipment();

            int adjusted = EconomySaveCodec.Restore(
                JsonUtility.FromJson<EconomySaveData>(EconomyGoldenV1), wallet, shipment, GetMaxStack);

            Assert.AreEqual(0, adjusted);
            Assert.AreEqual(GoldenCoins, wallet.Coins);
            Assert.AreEqual(GoldenEntryCount, shipment.EntryCount);
            AssertEntry(shipment, 0, CatnipId, GoldenCatnipCount);
            AssertEntry(shipment, 1, PumpkinId, GoldenPumpkinCount);
        }

        [Test]
        public void Restore_ThenCapture_RoundTripsGoldenV1()
        {
            Wallet wallet = CreateWallet();
            var shipment = new Shipment();
            EconomySaveCodec.Restore(
                JsonUtility.FromJson<EconomySaveData>(EconomyGoldenV1), wallet, shipment, GetMaxStack);

            string json = JsonUtility.ToJson(EconomySaveCodec.Capture(wallet, shipment));

            Assert.AreEqual(EconomyGoldenV1, json);
        }

        [Test]
        public void Restore_NullData_Throws()
        {
            Wallet wallet = CreateWallet();
            var shipment = new Shipment();

            // 빈 섹션을 읽으면 DTO 가 null 이다.
            Assert.Throws<InvalidDataException>(() => EconomySaveCodec.Restore(null, wallet, shipment, GetMaxStack));

            AssertUntouched(wallet, shipment);
        }

        [TestCase("NullBinList")]
        [TestCase("NullBinElement")]
        [TestCase("NegativeCoins")]
        [TestCase("EmptyItemId")]
        [TestCase("CountBelowOne")]
        [TestCase("DuplicateItem")]
        public void Restore_InvalidValue_ThrowsAndLeavesTargetsUntouched(string kind)
        {
            Wallet wallet = CreateWallet();
            var shipment = new Shipment();
            EconomySaveData data = CreateInvalidData(kind);

            Assert.Throws<InvalidDataException>(() => EconomySaveCodec.Restore(data, wallet, shipment, GetMaxStack));

            // 던지는 검사가 넣기보다 먼저다. 앞의 정상 항목과 재화도 들어가지 않았다.
            AssertUntouched(wallet, shipment);
        }

        [TestCase("CoinsAboveMax")]
        [TestCase("UnknownItem")]
        public void Restore_StaleContent_ClampsOrSkips(string kind)
        {
            Wallet wallet = CreateWallet();
            var shipment = new Shipment();

            switch (kind)
            {
                case "CoinsAboveMax":
                {
                    // 재화의 상한이 줄어든 뒤의 옛 저장. 상한으로 자르고 상자는 그대로 읽는다.
                    var data = new EconomySaveData(
                        CoinsAboveMax, new List<ShipmentEntrySaveData> { CreateGoodEntry() });

                    Assert.AreEqual(1, EconomySaveCodec.Restore(data, wallet, shipment, GetMaxStack));

                    Assert.AreEqual(MaxCoins, wallet.Coins);
                    Assert.AreEqual(1, shipment.EntryCount);
                    AssertEntry(shipment, 0, CatnipId, GoldenCatnipCount);
                    break;
                }

                case "UnknownItem":
                {
                    // 사라진 아이템의 항목만 건너뛴다. 그 뒤의 항목과 재화는 그대로 읽는다.
                    var data = new EconomySaveData(
                        ValidCoins,
                        new List<ShipmentEntrySaveData>
                        {
                            new ShipmentEntrySaveData(UnknownItemId, 2),
                            new ShipmentEntrySaveData(CarrotId, 1),
                        });

                    Assert.AreEqual(1, EconomySaveCodec.Restore(data, wallet, shipment, GetMaxStack));

                    Assert.AreEqual(ValidCoins, wallet.Coins);
                    Assert.AreEqual(1, shipment.EntryCount);
                    AssertEntry(shipment, 0, CarrotId, 1);
                    Assert.AreEqual(0, shipment.CountOf(UnknownItemId));
                    break;
                }

                default:
                    throw new ArgumentException("모르는 종류: " + kind, nameof(kind));
            }
        }

        [Test]
        public void Restore_CountAboveMaxStack_KeepsCount()
        {
            Wallet wallet = CreateWallet();
            var shipment = new Shipment();
            var data = new EconomySaveData(
                ValidCoins,
                new List<ShipmentEntrySaveData> { new ShipmentEntrySaveData(CatnipId, CountAboveMaxStack) });
            Assert.Greater(CountAboveMaxStack, GetMaxStack(CatnipId), "전제: 넣는 수가 가방의 묶음보다 크다");

            // 상자는 가방과 달리 묶음에 매이지 않는다. 자르지 않고, 고친 곳으로 세지도 않는다.
            Assert.AreEqual(0, EconomySaveCodec.Restore(data, wallet, shipment, GetMaxStack));

            Assert.AreEqual(ValidCoins, wallet.Coins);
            Assert.AreEqual(1, shipment.EntryCount);
            AssertEntry(shipment, 0, CatnipId, CountAboveMaxStack);
        }

        [Test]
        public void Restore_SeedEntry_KeepsEntryWithoutAdjusting()
        {
            Wallet wallet = CreateWallet();
            var shipment = new Shipment();

            // 출하 상자는 씨앗도 받는다. 씨앗의 항목은 건너뛰지 않고, 고친 곳으로 세지도 않는다.
            int adjusted = EconomySaveCodec.Restore(
                JsonUtility.FromJson<EconomySaveData>(EconomyWithSeedsJson), wallet, shipment, GetMaxStack);

            Assert.AreEqual(0, adjusted);
            Assert.AreEqual(SeedsJsonCoins, wallet.Coins);
            Assert.AreEqual(SeedsJsonEntryCount, shipment.EntryCount);
            AssertEntry(shipment, 0, CatnipId, GoldenCatnipCount);
            AssertEntry(shipment, 1, CarrotSeedsId, SeedsJsonSeedCount);
        }

        [Test]
        public void Capture_SeedEntry_WritesSameShapeAsProduce()
        {
            Wallet wallet = CreateWallet();
            wallet.Set(SeedsJsonCoins);
            var shipment = new Shipment();
            shipment.Add(CatnipId, GoldenCatnipCount);
            shipment.Add(CarrotSeedsId, SeedsJsonSeedCount);

            string json = JsonUtility.ToJson(EconomySaveCodec.Capture(wallet, shipment));

            // 섹션의 모양이 그대로라 버전을 올리지 않는다.
            Assert.AreEqual(EconomyWithSeedsJson, json);
        }

        [Test]
        public void Restore_EmptyObject_GivesZeroCoinsAndEmptyBin()
        {
            Wallet wallet = CreateWallet();
            var shipment = new Shipment();

            // 키가 없는 섹션은 재화 0 과 빈 목록으로 읽힌다. 새 게임과 같은 상태라 던지지 않는다.
            int adjusted = EconomySaveCodec.Restore(
                JsonUtility.FromJson<EconomySaveData>(EmptyObjectJson), wallet, shipment, GetMaxStack);

            Assert.AreEqual(0, adjusted);
            AssertUntouched(wallet, shipment);
        }

        [Test]
        public void Restore_WrongTypedBinJson_KeepsCoinsWithEmptyBin()
        {
            Wallet wallet = CreateWallet();
            var shipment = new Shipment();

            // 주인의 복원과 같은 두 걸음이다. 타입이 어긋난 목록은 조용히 빈 목록이 되어 재화만 남는다 (알고 받아들인 동작).
            Assert.DoesNotThrow(
                () => EconomySaveCodec.Restore(
                    JsonUtility.FromJson<EconomySaveData>(WrongTypedBinJson), wallet, shipment, GetMaxStack));

            Assert.AreEqual(WrongTypedBinCoins, wallet.Coins);
            Assert.AreEqual(0, shipment.EntryCount);
        }

        // 테스트마다 새 지갑을 만든다. 재화는 0 이다.
        private static Wallet CreateWallet()
        {
            return new Wallet(MaxCoins);
        }

        // InventorySaveCodecTests 와 같은 규칙: 도구는 1, 씨앗과 수확물은 99, 그 밖(Ghost, 빈 id)은 0.
        private static int GetMaxStack(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return 0;
            }

            if (itemId == HoeId || itemId == WateringCanId)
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

        // 어느 검사에도 걸리지 않는 항목: Catnip 셋.
        private static ShipmentEntrySaveData CreateGoodEntry()
        {
            return new ShipmentEntrySaveData(CatnipId, GoldenCatnipCount);
        }

        // 이 섹션의 주인이 스스로는 쓰지 않는 값을 종류 이름으로 만든다 ([TestCase] 의 인자는 결과의 테스트 이름이 된다).
        // 항목이 있는 종류는 정상 항목 하나 뒤에 한 군데만 어긋난 항목을 둔다.
        private static EconomySaveData CreateInvalidData(string kind)
        {
            switch (kind)
            {
                case "NullBinList":
                    return new EconomySaveData(ValidCoins, null);
                case "NullBinElement":
                    return CreateDataWithSecondEntry(null);
                case "NegativeCoins":
                    return new EconomySaveData(NegativeCoins, new List<ShipmentEntrySaveData> { CreateGoodEntry() });
                case "EmptyItemId":
                    return CreateDataWithSecondEntry(new ShipmentEntrySaveData(string.Empty, 1));
                case "CountBelowOne":
                    return CreateDataWithSecondEntry(new ShipmentEntrySaveData(PumpkinId, 0));
                case "DuplicateItem":
                    // 주인은 아이템 id 마다 항목 하나만 쓴다.
                    return CreateDataWithSecondEntry(new ShipmentEntrySaveData(CatnipId, 2));
                default:
                    throw new ArgumentException("모르는 종류: " + kind, nameof(kind));
            }
        }

        private static EconomySaveData CreateDataWithSecondEntry(ShipmentEntrySaveData second)
        {
            return new EconomySaveData(ValidCoins, new List<ShipmentEntrySaveData> { CreateGoodEntry(), second });
        }

        private static void AssertEntry(Shipment shipment, int index, string itemId, int count)
        {
            Assert.AreEqual(itemId, shipment.GetItemId(index));
            Assert.AreEqual(count, shipment.GetCount(index));
        }

        // 방금 만든 그대로인지 본다: 재화 0, 빈 상자.
        private static void AssertUntouched(Wallet wallet, Shipment shipment)
        {
            Assert.AreEqual(0, wallet.Coins, "지갑에 재화를 넣었다");
            Assert.AreEqual(0, shipment.EntryCount, "상자에 항목을 넣었다");
        }
    }
}
