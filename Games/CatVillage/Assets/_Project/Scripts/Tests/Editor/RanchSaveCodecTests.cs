using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>목장의 장부와 "ranch" 섹션 DTO 사이의 변환과 복원 검증을 Unity 오브젝트 없이 확인한다.</summary>
    public sealed class RanchSaveCodecTests
    {
        // 한 번 통과한 뒤에는 고치지 않는다. 바꾸려면 섹션 버전을 올린다.
        // 새 게임의 ranch 섹션 (동물 셋).
        private const string NewGameGolden =
            "{\"_animals\":["
            + "{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":0},"
            + "{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":0},"
            + "{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":0}"
            + "]}";

        // Tend(0, 3), Tend(1, 2), Tend(1, 3), Tend(2, 2), Collect(2, 3) 뒤.
        private const string TendedGolden =
            "{\"_animals\":["
            + "{\"_tendedDay\":3,\"_readyDay\":0,\"_collectedDay\":0},"
            + "{\"_tendedDay\":3,\"_readyDay\":3,\"_collectedDay\":0},"
            + "{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":3}"
            + "]}";

        private const int AnimalCount = 3;
        private const int SecondDay = 2;
        private const int ThirdDay = 3;

        [Test]
        public void Capture_NewLedger_MatchesGolden()
        {
            string json = JsonUtility.ToJson(RanchSaveCodec.Capture(new RanchLedger(AnimalCount)));

            Assert.AreEqual(NewGameGolden, json);
        }

        [Test]
        public void Capture_AfterTendAndCollect_MatchesGolden()
        {
            var ledger = new RanchLedger(AnimalCount);
            ledger.Tend(0, ThirdDay);
            ledger.Tend(1, SecondDay);
            ledger.Tend(1, ThirdDay);
            ledger.Tend(2, SecondDay);
            ledger.Collect(2, ThirdDay);

            string json = JsonUtility.ToJson(RanchSaveCodec.Capture(ledger));

            Assert.AreEqual(TendedGolden, json);
        }

        [Test]
        public void Restore_Golden_RoundTrips()
        {
            RanchSaveData data = JsonUtility.FromJson<RanchSaveData>(TendedGolden);
            var ledger = new RanchLedger(AnimalCount);

            int skipped = RanchSaveCodec.Restore(data, ledger);

            Assert.AreEqual(0, skipped);
            AssertDays(ledger, 0, ThirdDay, 0, 0);
            AssertDays(ledger, 1, ThirdDay, ThirdDay, 0);
            AssertDays(ledger, 2, 0, 0, ThirdDay);

            // 다시 쓰면 같은 글자다.
            Assert.AreEqual(TendedGolden, JsonUtility.ToJson(RanchSaveCodec.Capture(ledger)));
        }

        [Test]
        public void Restore_NullData_Throws()
        {
            var ledger = new RanchLedger(AnimalCount);
            RanchSaveData data = JsonUtility.FromJson<RanchSaveData>(TendedGolden);

            Assert.Throws<InvalidDataException>(() => RanchSaveCodec.Restore(null, ledger));
            Assert.Throws<ArgumentNullException>(() => RanchSaveCodec.Restore(data, null));

            AssertDays(ledger, 0, 0, 0, 0);
        }

        [Test]
        public void Restore_NullList_LeavesLedgerEmpty()
        {
            var ledger = new RanchLedger(AnimalCount);

            int skipped = RanchSaveCodec.Restore(new RanchSaveData(null), ledger);

            Assert.AreEqual(0, skipped);
            for (int i = 0; i < AnimalCount; i++)
            {
                AssertDays(ledger, i, 0, 0, 0);
            }
        }

        [Test]
        public void Restore_NegativeDay_ThrowsAndLeavesTargetUntouched()
        {
            // 첫 기록은 정상이다. 둘째 기록의 날짜 하나가 음수다.
            var animals = new List<RanchAnimalSaveData>
            {
                new RanchAnimalSaveData(SecondDay, 0, 0),
                new RanchAnimalSaveData(0, -1, 0),
            };
            var ledger = new RanchLedger(AnimalCount);

            Assert.Throws<InvalidDataException>(() => RanchSaveCodec.Restore(new RanchSaveData(animals), ledger));

            // 넣기 전에 전부 검증한다. 앞의 정상 기록도 들어가지 않았다.
            AssertDays(ledger, 0, 0, 0, 0);

            // 비어 있는 기록도 같다.
            animals[1] = null;
            Assert.Throws<InvalidDataException>(() => RanchSaveCodec.Restore(new RanchSaveData(animals), ledger));
            AssertDays(ledger, 0, 0, 0, 0);
        }

        [Test]
        public void Restore_MoreAnimalsThanLedger_SkipsAndCounts()
        {
            var animals = new List<RanchAnimalSaveData>
            {
                new RanchAnimalSaveData(1, 0, 0),
                new RanchAnimalSaveData(2, 0, 0),
                new RanchAnimalSaveData(3, 0, 0),
                new RanchAnimalSaveData(4, 0, 0),
                new RanchAnimalSaveData(5, 0, 0),
            };
            var ledger = new RanchLedger(AnimalCount);

            int skipped = RanchSaveCodec.Restore(new RanchSaveData(animals), ledger);

            // 동물이 줄었다. 남는 기록 둘을 버린다.
            Assert.AreEqual(2, skipped);
            AssertDays(ledger, 0, 1, 0, 0);
            AssertDays(ledger, 1, 2, 0, 0);
            AssertDays(ledger, 2, 3, 0, 0);
        }

        [Test]
        public void Restore_FewerAnimalsThanLedger_LeavesRestZero()
        {
            var animals = new List<RanchAnimalSaveData>
            {
                new RanchAnimalSaveData(SecondDay, ThirdDay, 1),
            };
            var ledger = new RanchLedger(AnimalCount);

            int skipped = RanchSaveCodec.Restore(new RanchSaveData(animals), ledger);

            // 동물이 늘었다. 새 동물은 빈 채다 (세지 않는다).
            Assert.AreEqual(0, skipped);
            AssertDays(ledger, 0, SecondDay, ThirdDay, 1);
            AssertDays(ledger, 1, 0, 0, 0);
            AssertDays(ledger, 2, 0, 0, 0);
        }

        private static void AssertDays(RanchLedger ledger, int index, int tendedDay, int readyDay, int collectedDay)
        {
            string animal = "동물 " + index.ToString(CultureInfo.InvariantCulture);
            Assert.AreEqual(tendedDay, ledger.GetTendedDay(index), "돌본 날: " + animal);
            Assert.AreEqual(readyDay, ledger.GetReadyDay(index), "산출물이 생긴 날: " + animal);
            Assert.AreEqual(collectedDay, ledger.GetCollectedDay(index), "주운 날: " + animal);
        }
    }
}
