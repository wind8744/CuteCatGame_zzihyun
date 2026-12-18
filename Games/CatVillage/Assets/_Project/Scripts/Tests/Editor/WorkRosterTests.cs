using System;
using System.Globalization;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 일꾼의 장부(일마다 맡은 주민과 날짜 둘, 받는 상자)를 Unity 오브젝트 없이 확인한다.
    /// 한 주민은 많아야 한 일, 한 일은 많아야 한 주민이고, 날짜는 지우지 않고, 상자는 상한을 넘지 않는다.
    /// </summary>
    public sealed class WorkRosterTests
    {
        private const int JobCount = 3;
        private const int WorkerCount = 3;
        private const int Capacity = 60;
        private const int SmallCapacity = 5;

        private const int FourthDay = 4;
        private const int FifthDay = 5;

        private const string Egg = "Egg";
        private const string Minnow = "Minnow";
        private const string Clover = "Clover";

        [Test]
        public void Constructor_NewRoster_HasNoWorkersAndEmptyCrate()
        {
            var roster = new WorkRoster(JobCount, WorkerCount, Capacity);

            Assert.AreEqual(JobCount, roster.JobCount);
            Assert.AreEqual(WorkerCount, roster.WorkerCount);
            Assert.AreEqual(Capacity, roster.CrateCapacity);
            for (int job = 0; job < JobCount; job++)
            {
                AssertJob(roster, job, WorkRoster.NoWorker, WorkRoster.NoDay, WorkRoster.NoDay);
            }

            for (int worker = 0; worker < WorkerCount; worker++)
            {
                Assert.AreEqual(WorkRoster.NoJob, roster.FindJob(worker), "주민 " + Text(worker));
            }

            Assert.AreEqual(0, roster.CrateCount);
            Assert.AreEqual(0, roster.CrateEntryCount);
            Assert.AreEqual(Capacity, roster.CrateRoom);
        }

        [TestCase(-1, 3, 60)]
        [TestCase(3, -1, 60)]
        [TestCase(3, 3, -1)]
        public void Constructor_NegativeArgument_Throws(int jobCount, int workerCount, int crateCapacity)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new WorkRoster(jobCount, workerCount, crateCapacity));
        }

        [Test]
        public void Assign_EmptyJob_SetsWorker()
        {
            WorkRoster roster = CreateRoster();

            bool assigned = roster.Assign(0, 1);

            Assert.IsTrue(assigned);
            Assert.AreEqual(1, roster.GetWorker(0));
            Assert.AreEqual(0, roster.FindJob(1));
        }

        [Test]
        public void Assign_SameWorkerSameJob_ReturnsFalseAndChangesNothing()
        {
            WorkRoster roster = CreateRoster();
            roster.Assign(0, 1);

            bool assigned = roster.Assign(0, 1);

            Assert.IsFalse(assigned);
            AssertWorkers(roster, 1, WorkRoster.NoWorker, WorkRoster.NoWorker);
        }

        [Test]
        public void Assign_WorkerWithOtherJob_MovesWorker()
        {
            WorkRoster roster = CreateRoster();
            roster.Assign(0, 1);

            bool assigned = roster.Assign(2, 1);

            // 한 주민 한 일: 하던 일은 빈다.
            Assert.IsTrue(assigned);
            AssertWorkers(roster, WorkRoster.NoWorker, WorkRoster.NoWorker, 1);
            Assert.AreEqual(2, roster.FindJob(1));
        }

        [Test]
        public void Assign_JobWithOtherWorker_ReplacesWorker()
        {
            WorkRoster roster = CreateRoster();
            roster.Assign(0, 1);

            bool assigned = roster.Assign(0, 2);

            // 한 일 한 주민: 앞의 주민은 풀린다.
            Assert.IsTrue(assigned);
            AssertWorkers(roster, 2, WorkRoster.NoWorker, WorkRoster.NoWorker);
            Assert.AreEqual(WorkRoster.NoJob, roster.FindJob(1));
        }

        [Test]
        public void Assign_WorkerFromOneJobOntoOccupiedJob_LeavesOldJobEmpty()
        {
            WorkRoster roster = CreateRoster();
            roster.Assign(0, 0);
            roster.Assign(1, 1);

            bool assigned = roster.Assign(0, 1);

            Assert.IsTrue(assigned);
            AssertWorkers(roster, 1, WorkRoster.NoWorker, WorkRoster.NoWorker);
            Assert.AreEqual(WorkRoster.NoJob, roster.FindJob(0));

            // 어떤 주민도 두 일에 없다.
            for (int worker = 0; worker < WorkerCount; worker++)
            {
                int held = 0;
                for (int job = 0; job < JobCount; job++)
                {
                    if (roster.GetWorker(job) == worker)
                    {
                        held++;
                    }
                }

                Assert.LessOrEqual(held, 1, "두 일을 맡은 주민: " + Text(worker));
            }
        }

        [TestCase(-1, 0)]
        [TestCase(3, 0)]
        [TestCase(0, -1)]
        [TestCase(0, 3)]
        public void Assign_OutOfRange_Throws(int job, int worker)
        {
            WorkRoster roster = CreateRoster();
            roster.Assign(1, 2);

            Assert.Throws<ArgumentOutOfRangeException>(() => roster.Assign(job, worker));

            AssertWorkers(roster, WorkRoster.NoWorker, 2, WorkRoster.NoWorker);
        }

        [Test]
        public void Unassign_AssignedJob_ClearsWorkerAndKeepsDays()
        {
            WorkRoster roster = CreateRoster();
            roster.Assign(0, 1);
            roster.MarkWorked(0, FourthDay);

            bool unassigned = roster.Unassign(0);

            Assert.IsTrue(unassigned);
            AssertJob(roster, 0, WorkRoster.NoWorker, FourthDay, WorkRoster.NoDay);
            Assert.AreEqual(WorkRoster.NoJob, roster.FindJob(1));
        }

        [Test]
        public void Unassign_EmptyJob_ReturnsFalse()
        {
            WorkRoster roster = CreateRoster();

            Assert.IsFalse(roster.Unassign(0));
            AssertJob(roster, 0, WorkRoster.NoWorker, WorkRoster.NoDay, WorkRoster.NoDay);
        }

        [Test]
        public void GetStatus_ByWorkerAndDays_ReturnsNoneDayOffWorkedUnpaid()
        {
            WorkRoster roster = CreateRoster();

            // 맡은 주민이 없으면 그날 일한 기록이 있어도 None 이다.
            roster.MarkWorked(0, FourthDay);
            Assert.AreEqual(WorkStatus.None, roster.GetStatus(0, FourthDay), "주민 없음");

            roster.Assign(2, 2);
            Assert.AreEqual(WorkStatus.DayOff, roster.GetStatus(2, FourthDay), "맡은 뒤");

            roster.Assign(0, 0);
            Assert.AreEqual(WorkStatus.Worked, roster.GetStatus(0, FourthDay), "일한 날");

            roster.Assign(1, 1);
            roster.MarkUnpaid(1, FourthDay);
            Assert.AreEqual(WorkStatus.Unpaid, roster.GetStatus(1, FourthDay), "재화가 모자란 날");

            // 일한 적 없는 일에 날짜 없음을 물어도 "없음 == 없음"이 일한 것이 되지 않는다.
            Assert.AreEqual(WorkStatus.DayOff, roster.GetStatus(2, WorkRoster.NoDay), "날짜 없음");
        }

        [Test]
        public void MarkWorked_NextDay_IsDayOffWithoutClearing()
        {
            WorkRoster roster = CreateRoster();
            roster.Assign(0, 1);
            roster.MarkWorked(0, FourthDay);

            Assert.AreEqual(WorkStatus.Worked, roster.GetStatus(0, FourthDay));
            Assert.AreEqual(WorkStatus.DayOff, roster.GetStatus(0, FifthDay));
            Assert.AreEqual(FourthDay, roster.GetWorkedDay(0), "날이 바뀌어도 지우지 않는다");
        }

        [Test]
        public void MarkUnpaid_DayBelowOne_Throws()
        {
            WorkRoster roster = CreateRoster();

            Assert.Throws<ArgumentOutOfRangeException>(() => roster.MarkUnpaid(0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => roster.MarkWorked(0, 0));

            AssertJob(roster, 0, WorkRoster.NoWorker, WorkRoster.NoDay, WorkRoster.NoDay);
        }

        [Test]
        public void AddToCrate_WithRoom_AddsAndMergesSameItem()
        {
            WorkRoster roster = CreateRoster();

            int first = roster.AddToCrate(Egg, 2);
            int second = roster.AddToCrate(Minnow, 3);
            int third = roster.AddToCrate(Egg, 1);

            Assert.AreEqual(2, first);
            Assert.AreEqual(3, second);
            Assert.AreEqual(1, third);
            Assert.AreEqual(2, roster.CrateEntryCount);
            AssertEntry(roster, 0, Egg, 3);
            AssertEntry(roster, 1, Minnow, 3);
            Assert.AreEqual(6, roster.CrateCount);
            Assert.AreEqual(Capacity - 6, roster.CrateRoom);
            Assert.AreEqual(3, roster.CountInCrate(Egg));
            Assert.AreEqual(0, roster.CountInCrate(Clover));
            Assert.AreEqual(0, roster.CountInCrate(string.Empty));
            Assert.AreEqual(0, roster.CountInCrate(null));
        }

        [Test]
        public void AddToCrate_OverRoom_AddsOnlyWhatFits()
        {
            var roster = new WorkRoster(JobCount, WorkerCount, SmallCapacity);
            roster.AddToCrate(Egg, 3);

            int added = roster.AddToCrate(Minnow, 4);

            Assert.AreEqual(2, added);
            AssertEntry(roster, 1, Minnow, 2);
            Assert.AreEqual(SmallCapacity, roster.CrateCount);
            Assert.AreEqual(0, roster.CrateRoom);
        }

        [Test]
        public void AddToCrate_FullCrate_ReturnsZeroAndAddsNoEntry()
        {
            var roster = new WorkRoster(JobCount, WorkerCount, SmallCapacity);
            roster.AddToCrate(Egg, SmallCapacity);

            int added = roster.AddToCrate(Minnow, 1);

            Assert.AreEqual(0, added);
            Assert.AreEqual(1, roster.CrateEntryCount);
            Assert.AreEqual(SmallCapacity, roster.CrateCount);
            Assert.AreEqual(0, roster.CountInCrate(Minnow));
        }

        [TestCase("", 1)]
        [TestCase(null, 1)]
        [TestCase("Egg", 0)]
        public void AddToCrate_InvalidArgument_Throws(string itemId, int count)
        {
            WorkRoster roster = CreateRoster();

            // 빈 id 는 ArgumentException, 수는 그 하위인 ArgumentOutOfRangeException 이다.
            Assert.Catch<ArgumentException>(() => roster.AddToCrate(itemId, count));

            Assert.AreEqual(0, roster.CrateCount);
            Assert.AreEqual(0, roster.CrateEntryCount);
        }

        [Test]
        public void RemoveFromCrate_Part_KeepsEntry()
        {
            WorkRoster roster = CreateRoster();
            roster.AddToCrate(Egg, 3);

            roster.RemoveFromCrate(0, 2);

            Assert.AreEqual(1, roster.CrateEntryCount);
            AssertEntry(roster, 0, Egg, 1);
            Assert.AreEqual(1, roster.CrateCount);
        }

        [Test]
        public void RemoveFromCrate_Whole_RemovesEntryAndShiftsLater()
        {
            WorkRoster roster = CreateRoster();
            roster.AddToCrate(Egg, 2);
            roster.AddToCrate(Minnow, 3);
            roster.AddToCrate(Clover, 1);

            roster.RemoveFromCrate(0, 2);

            Assert.AreEqual(2, roster.CrateEntryCount);
            AssertEntry(roster, 0, Minnow, 3);
            AssertEntry(roster, 1, Clover, 1);
            Assert.AreEqual(4, roster.CrateCount);
            Assert.AreEqual(0, roster.CountInCrate(Egg));
        }

        [Test]
        public void TryTakeFromCrate_OneAtATime_RemovesEntryAtZeroAndRefusesMissing()
        {
            WorkRoster roster = CreateRoster();
            roster.AddToCrate("Egg", 2);
            roster.AddToCrate("Milk", 1);

            Assert.IsTrue(roster.TryTakeFromCrate("Egg"));
            Assert.AreEqual(1, roster.CountInCrate("Egg"));
            Assert.IsTrue(roster.TryTakeFromCrate("Egg"));
            Assert.AreEqual(1, roster.CrateEntryCount, "0 이 된 항목이 남았다");
            Assert.AreEqual("Milk", roster.GetCrateItemId(0));

            Assert.IsFalse(roster.TryTakeFromCrate("Egg"), "없는 것을 뺐다");
            Assert.IsFalse(roster.TryTakeFromCrate(null));
            Assert.IsFalse(roster.TryTakeFromCrate(string.Empty));
            Assert.AreEqual(1, roster.CrateCount, "거절한 빼기가 수를 바꿨다");
        }

        [Test]
        public void RemoveFromCrateAndSetJob_Invalid_ThrowAndChangeNothing()
        {
            WorkRoster roster = CreateRoster();
            roster.AddToCrate(Egg, 3);
            roster.Assign(0, 0);
            roster.MarkWorked(0, FourthDay);

            Assert.Throws<ArgumentOutOfRangeException>(() => roster.RemoveFromCrate(0, 4), "든 수보다 많이");
            Assert.Throws<ArgumentOutOfRangeException>(() => roster.RemoveFromCrate(0, 0), "0 개");
            Assert.Throws<ArgumentOutOfRangeException>(() => roster.RemoveFromCrate(1, 1), "범위 밖의 항목");
            Assert.Throws<ArgumentOutOfRangeException>(() => roster.RemoveFromCrate(-1, 1), "음수의 항목");
            Assert.Throws<ArgumentOutOfRangeException>(() => roster.GetCrateItemId(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => roster.GetCrateCount(-1));

            // 주민 0 은 이미 일 0 을 맡고 있다.
            ArgumentException taken = Assert.Catch<ArgumentException>(() => roster.SetJob(1, 0, 0, 0));
            Assert.IsNotInstanceOf<ArgumentOutOfRangeException>(taken, "이미 맡은 주민은 범위의 오류가 아니다");
            Assert.Throws<ArgumentOutOfRangeException>(() => roster.SetJob(0, WorkerCount, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => roster.SetJob(0, 0, -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => roster.SetJob(0, 0, 0, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => roster.SetJob(JobCount, 0, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => roster.FindJob(WorkerCount));

            Assert.AreEqual(1, roster.CrateEntryCount);
            AssertEntry(roster, 0, Egg, 3);
            Assert.AreEqual(3, roster.CrateCount);
            AssertJob(roster, 0, 0, FourthDay, WorkRoster.NoDay);
            AssertJob(roster, 1, WorkRoster.NoWorker, WorkRoster.NoDay, WorkRoster.NoDay);
        }

        // 테스트마다 새 장부를 만든다. 테스트끼리 상태를 나누지 않는다.
        private static WorkRoster CreateRoster()
        {
            return new WorkRoster(JobCount, WorkerCount, Capacity);
        }

        private static void AssertWorkers(WorkRoster roster, int first, int second, int third)
        {
            Assert.AreEqual(first, roster.GetWorker(0), "일 0 의 주민");
            Assert.AreEqual(second, roster.GetWorker(1), "일 1 의 주민");
            Assert.AreEqual(third, roster.GetWorker(2), "일 2 의 주민");
        }

        private static void AssertJob(WorkRoster roster, int job, int worker, int workedDay, int unpaidDay)
        {
            Assert.AreEqual(worker, roster.GetWorker(job), "맡은 주민: 일 " + Text(job));
            Assert.AreEqual(workedDay, roster.GetWorkedDay(job), "일한 날: 일 " + Text(job));
            Assert.AreEqual(unpaidDay, roster.GetUnpaidDay(job), "재화가 모자랐던 날: 일 " + Text(job));
        }

        private static void AssertEntry(WorkRoster roster, int index, string itemId, int count)
        {
            Assert.AreEqual(itemId, roster.GetCrateItemId(index), "항목 " + Text(index) + " 의 아이템");
            Assert.AreEqual(count, roster.GetCrateCount(index), "항목 " + Text(index) + " 의 수");
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
