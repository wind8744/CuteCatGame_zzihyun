using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 의뢰의 진행과 "quest" 섹션 DTO 사이의 변환과 복원 검증을 Unity 오브젝트 없이 확인한다.
    /// 진행은 축사 의뢰와 같은 줄이다: Catnip 10, Carrot 10, Minnow 5, Clover 5, 재화 500.
    /// </summary>
    public sealed class QuestSaveCodecTests
    {
        // 한 번 통과한 뒤에는 고치지 않는다. 바꾸려면 섹션 버전을 올린다.
        // 새 게임의 quest 섹션.
        private const string NewGameGolden =
            "{\"_itemIds\":[\"Catnip\",\"Carrot\",\"Minnow\",\"Clover\"],\"_counts\":[0,0,0,0],\"_coins\":0,\"_completedDay\":0}";

        // Catnip 10, Carrot 3, Clover 5 를 낸 뒤. 재화는 120 뿐이라 한 푼도 나가지 않았다 (한 번에 낼 수 있을 때만 낸다).
        private const string PartialGolden =
            "{\"_itemIds\":[\"Catnip\",\"Carrot\",\"Minnow\",\"Clover\"],\"_counts\":[10,3,0,5],\"_coins\":0,\"_completedDay\":0}";

        // 날 7 에 완수한 뒤.
        private const string CompletedGolden =
            "{\"_itemIds\":[\"Catnip\",\"Carrot\",\"Minnow\",\"Clover\"],\"_counts\":[10,10,5,5],\"_coins\":500,\"_completedDay\":7}";

        private const string CatnipId = "Catnip";
        private const string CarrotId = "Carrot";
        private const string MinnowId = "Minnow";
        private const string CloverId = "Clover";
        private const string UnknownId = "Ghost";

        private const int CatnipIndex = 0;
        private const int CarrotIndex = 1;
        private const int MinnowIndex = 2;
        private const int CloverIndex = 3;

        private const int CatnipRequired = 10;
        private const int CarrotRequired = 10;
        private const int MinnowRequired = 5;
        private const int CloverRequired = 5;
        private const int RequiredCoins = 500;
        private const int CompletedDay = 7;

        [Test]
        public void Capture_NewProgress_MatchesGolden()
        {
            string json = JsonUtility.ToJson(QuestSaveCodec.Capture(CreateProgress()));

            Assert.AreEqual(NewGameGolden, json);
        }

        [Test]
        public void Capture_AfterDeliveries_MatchesGolden()
        {
            QuestProgress progress = CreateProgress();
            progress.Deliver(CatnipIndex, 10);
            progress.Deliver(CarrotIndex, 3);
            progress.Deliver(CloverIndex, 5);
            Assert.AreEqual(0, progress.DeliverCoins(120), "모자란 재화는 나가지 않는다");

            string json = JsonUtility.ToJson(QuestSaveCodec.Capture(progress));

            Assert.AreEqual(PartialGolden, json);
        }

        [Test]
        public void Restore_CompletedGolden_RoundTrips()
        {
            QuestSaveData data = JsonUtility.FromJson<QuestSaveData>(CompletedGolden);
            QuestProgress progress = CreateProgress();

            int repaired = QuestSaveCodec.Restore(data, progress);

            Assert.AreEqual(0, repaired);
            Assert.AreEqual(CatnipRequired, progress.GetDelivered(CatnipIndex));
            Assert.AreEqual(CarrotRequired, progress.GetDelivered(CarrotIndex));
            Assert.AreEqual(MinnowRequired, progress.GetDelivered(MinnowIndex));
            Assert.AreEqual(CloverRequired, progress.GetDelivered(CloverIndex));
            Assert.AreEqual(RequiredCoins, progress.DeliveredCoins);
            Assert.AreEqual(CompletedDay, progress.CompletedDay);
            Assert.IsTrue(progress.IsComplete);

            // 다시 쓰면 같은 글자다.
            Assert.AreEqual(CompletedGolden, JsonUtility.ToJson(QuestSaveCodec.Capture(progress)));
        }

        [Test]
        public void Restore_NullData_Throws()
        {
            QuestProgress progress = CreateProgress();
            QuestSaveData data = JsonUtility.FromJson<QuestSaveData>(PartialGolden);

            Assert.Throws<InvalidDataException>(() => QuestSaveCodec.Restore(null, progress));
            Assert.Throws<ArgumentNullException>(() => QuestSaveCodec.Restore(data, null));

            Assert.AreEqual(0, progress.GetDelivered(CatnipIndex));
        }

        [Test]
        public void Restore_MismatchedListLengths_Throws()
        {
            var data = new QuestSaveData(
                new List<string> { CatnipId, CarrotId, MinnowId, CloverId }, new List<int> { 1, 2, 3 }, 0, 0);
            QuestProgress progress = CreateProgress();

            Assert.Throws<InvalidDataException>(() => QuestSaveCodec.Restore(data, progress));

            Assert.AreEqual(0, progress.GetDelivered(CatnipIndex));
        }

        [Test]
        public void Restore_NegativeValues_Throws()
        {
            var negativeCount = new QuestSaveData(new List<string> { CatnipId }, new List<int> { -1 }, 0, 0);
            var negativeCoins = new QuestSaveData(new List<string> { CatnipId }, new List<int> { 1 }, -1, 0);
            var negativeDay = new QuestSaveData(new List<string> { CatnipId }, new List<int> { 1 }, 0, -1);

            Assert.Throws<InvalidDataException>(() => QuestSaveCodec.Restore(negativeCount, CreateProgress()), "낸 수");
            Assert.Throws<InvalidDataException>(() => QuestSaveCodec.Restore(negativeCoins, CreateProgress()), "재화");
            Assert.Throws<InvalidDataException>(() => QuestSaveCodec.Restore(negativeDay, CreateProgress()), "완수한 날");
        }

        [Test]
        public void Restore_EmptyOrDuplicateItemId_Throws()
        {
            var emptyId = new QuestSaveData(new List<string> { CatnipId, string.Empty }, new List<int> { 1, 1 }, 0, 0);
            var nullId = new QuestSaveData(new List<string> { CatnipId, null }, new List<int> { 1, 1 }, 0, 0);
            var duplicateId = new QuestSaveData(new List<string> { CatnipId, CatnipId }, new List<int> { 1, 1 }, 0, 0);

            Assert.Throws<InvalidDataException>(() => QuestSaveCodec.Restore(emptyId, CreateProgress()), "빈 id");
            Assert.Throws<InvalidDataException>(() => QuestSaveCodec.Restore(nullId, CreateProgress()), "없는 id");
            Assert.Throws<InvalidDataException>(() => QuestSaveCodec.Restore(duplicateId, CreateProgress()), "같은 id 둘");
        }

        [Test]
        public void Restore_UnknownItemId_SkipsAndCounts()
        {
            // 의뢰의 표가 바뀌어 Ghost 의 줄이 사라졌다.
            var data = new QuestSaveData(
                new List<string> { CatnipId, UnknownId, CarrotId }, new List<int> { 2, 3, 4 }, 50, 0);
            QuestProgress progress = CreateProgress();

            int repaired = QuestSaveCodec.Restore(data, progress);

            Assert.AreEqual(1, repaired);
            Assert.AreEqual(2, progress.GetDelivered(CatnipIndex));
            Assert.AreEqual(4, progress.GetDelivered(CarrotIndex));
            Assert.AreEqual(0, progress.GetDelivered(MinnowIndex), "저장에 없는 줄");
            Assert.AreEqual(0, progress.GetDelivered(CloverIndex), "저장에 없는 줄");

            // 0 과 전부 사이의 재화(손으로 고친 저장)는 그대로 읽힌다. 다음 납품은 아이템이 다 찬 뒤 (결정 202) 남은 450 을 한 번에 낼 수 있을 때만 낸다.
            Assert.AreEqual(50, progress.DeliveredCoins);
            Assert.AreEqual(0, progress.DeliverCoins(RequiredCoins));
            for (int i = 0; i < progress.EntryCount; i++)
            {
                progress.Deliver(i, progress.GetRequired(i));
            }

            Assert.AreEqual(0, progress.DeliverCoins(449));
            Assert.AreEqual(450, progress.DeliverCoins(RequiredCoins));
            Assert.AreEqual(RequiredCoins, progress.DeliveredCoins);
        }

        [Test]
        public void Restore_ValuesAboveRequired_ClampAndCount()
        {
            var data = new QuestSaveData(new List<string> { CatnipId }, new List<int> { 25 }, 900, 0);
            QuestProgress progress = CreateProgress();

            int repaired = QuestSaveCodec.Restore(data, progress);

            Assert.AreEqual(2, repaired);
            Assert.AreEqual(CatnipRequired, progress.GetDelivered(CatnipIndex));
            Assert.AreEqual(RequiredCoins, progress.DeliveredCoins);
            Assert.IsFalse(progress.IsComplete);
        }

        [Test]
        public void Restore_CompletedDayWithShortCounts_StaysComplete()
        {
            var data = new QuestSaveData(
                new List<string> { CatnipId, CarrotId, MinnowId, CloverId }, new List<int> { 0, 0, 0, 0 }, 0, 4);
            QuestProgress progress = CreateProgress();

            int repaired = QuestSaveCodec.Restore(data, progress);

            // 필요 수가 나중에 늘어도 열린 축사는 닫히지 않는다.
            Assert.AreEqual(0, repaired);
            Assert.IsTrue(progress.IsComplete);
            Assert.AreEqual(4, progress.CompletedDay);
            Assert.IsFalse(progress.IsSatisfied);
        }

        [Test]
        public void Restore_WhenThrowing_LeavesTargetUntouched()
        {
            // 첫 줄은 정상이다. 둘째 줄이 틀렸다.
            var data = new QuestSaveData(new List<string> { CatnipId, CarrotId }, new List<int> { 3, -1 }, 100, 2);
            QuestProgress progress = CreateProgress();

            Assert.Throws<InvalidDataException>(() => QuestSaveCodec.Restore(data, progress));

            // 넣기 전에 전부 검증한다. 앞의 정상 줄도 들어가지 않았다.
            Assert.AreEqual(0, progress.GetDelivered(CatnipIndex));
            Assert.AreEqual(0, progress.DeliveredCoins);
            Assert.IsFalse(progress.IsComplete);
        }

        private static QuestProgress CreateProgress()
        {
            return new QuestProgress(
                new[] { CatnipId, CarrotId, MinnowId, CloverId },
                new[] { CatnipRequired, CarrotRequired, MinnowRequired, CloverRequired },
                RequiredCoins);
        }
    }
}
