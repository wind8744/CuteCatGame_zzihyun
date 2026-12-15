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
        // 버전 1 (M10d 까지): 새 게임의 ranch 섹션 (동물 셋, 단계의 칸이 없다).
        private const string LegacyNewGameGolden =
            "{\"_animals\":["
            + "{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":0},"
            + "{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":0},"
            + "{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":0}"
            + "]}";

        // 버전 1: Tend(0, 3), Tend(1, 2), Tend(1, 3), Tend(2, 2), Collect(2, 3) 뒤.
        private const string LegacyTendedGolden =
            "{\"_animals\":["
            + "{\"_tendedDay\":3,\"_readyDay\":0,\"_collectedDay\":0},"
            + "{\"_tendedDay\":3,\"_readyDay\":3,\"_collectedDay\":0},"
            + "{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":3}"
            + "]}";

        // 버전 2 (M11): 같은 내용에 축사의 단계가 끝에 붙는다 (동물 셋인 장부).
        private const string NewGameGolden =
            "{\"_animals\":["
            + "{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":0},"
            + "{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":0},"
            + "{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":0}"
            + "],\"_level\":0}";

        private const string TendedGolden =
            "{\"_animals\":["
            + "{\"_tendedDay\":3,\"_readyDay\":0,\"_collectedDay\":0},"
            + "{\"_tendedDay\":3,\"_readyDay\":3,\"_collectedDay\":0},"
            + "{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":3}"
            + "],\"_level\":0}";

        // 버전 2: 넓힐 수 있는 축사 (모든 단계의 동물 여덟) 의 1 단계. 위와 같은 돌봄 뒤에 3번(1 단계에 온 닭)을 날 3 에 돌봤다.
        // 아직 오지 않은 동물 셋(5 ~ 7번)은 빈 기록이다.
        private const string ExpandedGolden =
            "{\"_animals\":["
            + "{\"_tendedDay\":3,\"_readyDay\":0,\"_collectedDay\":0},"
            + "{\"_tendedDay\":3,\"_readyDay\":3,\"_collectedDay\":0},"
            + "{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":3},"
            + "{\"_tendedDay\":3,\"_readyDay\":0,\"_collectedDay\":0},"
            + "{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":0},"
            + "{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":0},"
            + "{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":0},"
            + "{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":0}"
            + "],\"_level\":1}";

        private const int CurrentVersion = 2;

        // 넓힐 수 있는 축사: 동물마다 오는 단계 (에셋의 표와 같은 모양: 3 → 5 → 8) 와 끝 단계.
        private const int BaseLevel = 0;
        private const int FirstLevel = 1;
        private const int MaxLevel = 2;
        private const int AllAnimalCount = 8;
        private const int BaseAnimalCount = 3;
        private const int FirstNewAnimal = 3;
        private const int LastLevelAnimal = 6;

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

            int skipped = RanchSaveCodec.Restore(new RanchSaveData(null, BaseLevel), ledger);

            Assert.AreEqual(0, skipped);
            for (int i = 0; i < AnimalCount; i++)
            {
                AssertDays(ledger, i, 0, 0, 0);
            }
        }

        [Test]
        public void Restore_NegativeDay_SkipsOnlyThatAnimal()
        {
            // 첫 기록과 셋째 기록은 정상이다. 둘째 기록의 날짜 하나가 음수다.
            var animals = new List<RanchAnimalSaveData>
            {
                new RanchAnimalSaveData(SecondDay, 0, 0),
                new RanchAnimalSaveData(0, -1, 0),
                new RanchAnimalSaveData(0, 0, SecondDay),
            };
            var ledger = new RanchLedger(AnimalCount);

            // M11 R2: 기록 하나 때문에 던지면 섹션이 통째로 버려져 넓힌 단계까지 잃는다. 그 동물만 빈 기록으로 남긴다.
            int skipped = RanchSaveCodec.Restore(new RanchSaveData(animals, BaseLevel), ledger);

            Assert.AreEqual(1, skipped);
            AssertDays(ledger, 0, SecondDay, 0, 0);
            AssertDays(ledger, 1, 0, 0, 0);
            AssertDays(ledger, 2, 0, 0, SecondDay);

            // 비어 있는 기록도 같다.
            animals[1] = null;
            ledger = new RanchLedger(AnimalCount);
            Assert.AreEqual(1, RanchSaveCodec.Restore(new RanchSaveData(animals, BaseLevel), ledger));
            AssertDays(ledger, 0, SecondDay, 0, 0);
            AssertDays(ledger, 1, 0, 0, 0);
            AssertDays(ledger, 2, 0, 0, SecondDay);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Restore_OneBrokenRecordInExpandedBarn_KeepsLevelAndTheOtherAnimals(bool isNullRecord)
        {
            // 재화를 치르고 끝까지 넓힌 축사다. 1 단계에 온 동물의 기록 하나만 잘못됐다.
            var animals = new List<RanchAnimalSaveData>();
            for (int i = 0; i < AllAnimalCount; i++)
            {
                animals.Add(new RanchAnimalSaveData(SecondDay, 0, 0));
            }

            animals[FirstNewAnimal] = isNullRecord ? null : new RanchAnimalSaveData(SecondDay, 0, -1);
            RanchLedger ledger = CreateExpandable();

            int skipped = RanchSaveCodec.Restore(new RanchSaveData(animals, MaxLevel), ledger);

            Assert.AreEqual(1, skipped, "잘못된 기록 하나만 건너뛴 것으로 센다");
            Assert.AreEqual(MaxLevel, ledger.Level, "기록 하나 때문에 넓힌 단계를 잃었다");
            Assert.AreEqual(AllAnimalCount, ledger.ActiveCount);
            AssertDays(ledger, FirstNewAnimal, 0, 0, 0);
            AssertDays(ledger, 0, SecondDay, 0, 0);
            AssertDays(ledger, LastLevelAnimal, SecondDay, 0, 0);
        }

        [Test]
        public void Restore_BrokenRecordOfALaterAnimal_DoesNotRaiseTheLevel()
        {
            // 저장된 단계는 0 인데 끝 단계에 오는 동물에게 음수 날짜가 든 기록이 있다. 버리는 기록 때문에 축사가 넓어지지 않는다.
            var animals = new List<RanchAnimalSaveData>();
            for (int i = 0; i < AllAnimalCount; i++)
            {
                animals.Add(new RanchAnimalSaveData(0, 0, 0));
            }

            animals[LastLevelAnimal] = new RanchAnimalSaveData(SecondDay, -1, 0);
            RanchLedger ledger = CreateExpandable();

            Assert.AreEqual(1, RanchSaveCodec.Restore(new RanchSaveData(animals, BaseLevel), ledger));
            Assert.AreEqual(BaseLevel, ledger.Level);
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

            int skipped = RanchSaveCodec.Restore(new RanchSaveData(animals, BaseLevel), ledger);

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

            int skipped = RanchSaveCodec.Restore(new RanchSaveData(animals, BaseLevel), ledger);

            // 동물이 늘었다. 새 동물은 빈 채다 (세지 않는다).
            Assert.AreEqual(0, skipped);
            AssertDays(ledger, 0, SecondDay, ThirdDay, 1);
            AssertDays(ledger, 1, 0, 0, 0);
            AssertDays(ledger, 2, 0, 0, 0);
        }

        // ---- 버전과 단계 (M11) ----

        [Test]
        public void CurrentVersion_IsTwo()
        {
            Assert.AreEqual(CurrentVersion, RanchSaveCodec.CurrentVersion);
        }

        [Test]
        public void Capture_ExpandedLedger_MatchesGolden()
        {
            RanchLedger ledger = CreateExpandable();
            Assert.IsTrue(ledger.Expand());
            ledger.Tend(0, ThirdDay);
            ledger.Tend(1, SecondDay);
            ledger.Tend(1, ThirdDay);
            ledger.Tend(2, SecondDay);
            ledger.Collect(2, ThirdDay);
            ledger.Tend(FirstNewAnimal, ThirdDay);

            string json = JsonUtility.ToJson(RanchSaveCodec.Capture(ledger));

            Assert.AreEqual(ExpandedGolden, json);

            // 읽으면 같은 장부이고 다시 쓰면 같은 글자다.
            RanchLedger restored = CreateExpandable();
            Assert.AreEqual(0, RanchSaveCodec.Restore(JsonUtility.FromJson<RanchSaveData>(ExpandedGolden), restored));
            Assert.AreEqual(FirstLevel, restored.Level);
            AssertDays(restored, FirstNewAnimal, ThirdDay, 0, 0);
            Assert.AreEqual(ExpandedGolden, JsonUtility.ToJson(RanchSaveCodec.Capture(restored)));
        }

        [Test]
        public void Restore_LegacyGoldens_ReadLevelZeroAndKeepTheThreeRecords()
        {
            // 넓히기가 없던 때의 저장 둘 (버전 1). 읽는 분기가 없다: 단계가 없으니 0 이고, 세 마리의 기록은 그대로고, 뒤에 붙은 다섯은 빈 기록이다.
            RanchLedger empty = CreateExpandable();
            Assert.AreEqual(0, RanchSaveCodec.Restore(JsonUtility.FromJson<RanchSaveData>(LegacyNewGameGolden), empty));
            Assert.AreEqual(BaseLevel, empty.Level);
            for (int i = 0; i < AllAnimalCount; i++)
            {
                AssertDays(empty, i, 0, 0, 0);
            }

            RanchLedger tended = CreateExpandable();
            Assert.AreEqual(0, RanchSaveCodec.Restore(JsonUtility.FromJson<RanchSaveData>(LegacyTendedGolden), tended));
            Assert.AreEqual(BaseLevel, tended.Level);
            Assert.AreEqual(BaseAnimalCount, tended.ActiveCount);
            AssertDays(tended, 0, ThirdDay, 0, 0);
            AssertDays(tended, 1, ThirdDay, ThirdDay, 0);
            AssertDays(tended, 2, 0, 0, ThirdDay);
            for (int i = BaseAnimalCount; i < AllAnimalCount; i++)
            {
                AssertDays(tended, i, 0, 0, 0);
            }

            // 동물 셋인 장부로 읽어 다시 쓰면 버전 2 의 골든이다 (같은 기록에 단계 0 이 붙는다).
            var three = new RanchLedger(AnimalCount);
            Assert.AreEqual(0, RanchSaveCodec.Restore(JsonUtility.FromJson<RanchSaveData>(LegacyTendedGolden), three));
            Assert.AreEqual(TendedGolden, JsonUtility.ToJson(RanchSaveCodec.Capture(three)));
        }

        [Test]
        public void Restore_LevelAboveMax_ClampsToMax()
        {
            RanchLedger ledger = CreateExpandable();

            int skipped = RanchSaveCodec.Restore(new RanchSaveData(new List<RanchAnimalSaveData>(), MaxLevel + 1), ledger);

            Assert.AreEqual(0, skipped);
            Assert.AreEqual(MaxLevel, ledger.Level);
            Assert.AreEqual(AllAnimalCount, ledger.ActiveCount);
        }

        [Test]
        public void Restore_NegativeLevel_ThrowsAndLeavesTargetUntouched()
        {
            var animals = new List<RanchAnimalSaveData> { new RanchAnimalSaveData(SecondDay, 0, 0) };
            RanchLedger ledger = CreateExpandable();

            Assert.Throws<InvalidDataException>(() => RanchSaveCodec.Restore(new RanchSaveData(animals, -1), ledger));

            Assert.AreEqual(BaseLevel, ledger.Level);
            AssertDays(ledger, 0, 0, 0, 0);
        }

        [Test]
        public void Restore_RecordOfALaterAnimal_RaisesTheLevelToKeepIt()
        {
            // 저장된 단계는 0 인데 1 단계에 오는 동물에게 돌봄이 있다. 버리지 않고 그 동물까지 넓힌 것으로 읽는다.
            var animals = new List<RanchAnimalSaveData>();
            for (int i = 0; i < AllAnimalCount; i++)
            {
                animals.Add(new RanchAnimalSaveData(0, 0, 0));
            }

            animals[FirstNewAnimal] = new RanchAnimalSaveData(SecondDay, 0, 0);
            RanchLedger first = CreateExpandable();
            Assert.AreEqual(0, RanchSaveCodec.Restore(new RanchSaveData(animals, BaseLevel), first));
            Assert.AreEqual(FirstLevel, first.Level);
            AssertDays(first, FirstNewAnimal, SecondDay, 0, 0);

            // 주운 날만 남은 기록도 기록이다. 끝 단계의 동물이면 끝 단계까지 오른다.
            animals[LastLevelAnimal] = new RanchAnimalSaveData(0, 0, SecondDay);
            RanchLedger last = CreateExpandable();
            Assert.AreEqual(0, RanchSaveCodec.Restore(new RanchSaveData(animals, BaseLevel), last));
            Assert.AreEqual(MaxLevel, last.Level);
            AssertDays(last, LastLevelAnimal, 0, 0, SecondDay);
        }

        [Test]
        public void Restore_EmptyRecordsOfLaterAnimals_KeepTheSavedLevel()
        {
            RanchLedger ledger = CreateExpandable();

            int skipped = RanchSaveCodec.Restore(JsonUtility.FromJson<RanchSaveData>(ExpandedGolden), ledger);

            // 5 ~ 7번의 빈 기록은 단계를 올리지 않는다.
            Assert.AreEqual(0, skipped);
            Assert.AreEqual(FirstLevel, ledger.Level);
        }

        [Test]
        public void Restore_RecordOfAnAnimalThatNeverArrives_IsSkipped()
        {
            // 끝 단계가 줄어 어느 단계에도 오지 않게 된 동물의 기록. 단계를 끝 너머로 올리지 않고 지금 없는 동물의 것으로 건너뛴다.
            var ledger = new RanchLedger(new[] { BaseLevel, FirstLevel, MaxLevel }, FirstLevel);
            var animals = new List<RanchAnimalSaveData>
            {
                new RanchAnimalSaveData(SecondDay, 0, 0),
                new RanchAnimalSaveData(SecondDay, 0, 0),
                new RanchAnimalSaveData(SecondDay, 0, 0),
            };

            int skipped = RanchSaveCodec.Restore(new RanchSaveData(animals, MaxLevel), ledger);

            Assert.AreEqual(1, skipped);
            Assert.AreEqual(FirstLevel, ledger.Level, "저장된 단계는 끝 단계로 잘린다");
            AssertDays(ledger, 1, SecondDay, 0, 0);
            AssertDays(ledger, 2, 0, 0, 0);
        }

        // 에셋의 표와 같은 모양의 넓힐 수 있는 빈 장부: 처음 셋, 1 단계에 둘, 2 단계에 셋.
        private static RanchLedger CreateExpandable()
        {
            return new RanchLedger(
                new[] { BaseLevel, BaseLevel, BaseLevel, FirstLevel, FirstLevel, MaxLevel, MaxLevel, MaxLevel }, MaxLevel);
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
