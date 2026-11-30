using System.Globalization;
using System.IO;
using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 일꾼의 장부와 "work" 섹션 DTO 사이의 변환과 복원 검증을 Unity 오브젝트 없이 확인한다.
    /// DTO 는 글자에서 만든다 (파일에서 오는 길과 같다). 가짜 규칙에서 Egg 와 Minnow 만 아는 아이템이다.
    /// </summary>
    public sealed class WorkSaveCodecTests
    {
        // 한 번 통과한 뒤에는 고치지 않는다. 바꾸려면 섹션 버전을 올린다.
        // 새 게임의 work 섹션 (일 하나).
        private const string OneJobGolden =
            "{\"_jobs\":[{\"_jobId\":\"Water\",\"_residentId\":\"\",\"_workedDay\":0,\"_unpaidDay\":0}],\"_crate\":[]}";

        // 날 4 의 아침: Nabi 가 물을 주고 Mochi 는 재화가 모자랐다. 상자에 Egg 2, Minnow 4.
        private const string BusyGolden =
            "{\"_jobs\":["
            + "{\"_jobId\":\"Water\",\"_residentId\":\"Nabi\",\"_workedDay\":4,\"_unpaidDay\":0},"
            + "{\"_jobId\":\"Ranch\",\"_residentId\":\"Mochi\",\"_workedDay\":0,\"_unpaidDay\":4},"
            + "{\"_jobId\":\"Gather\",\"_residentId\":\"\",\"_workedDay\":0,\"_unpaidDay\":0}"
            + "],\"_crate\":[{\"_itemId\":\"Egg\",\"_count\":2},{\"_itemId\":\"Minnow\",\"_count\":4}]}";

        private const string WaterId = "Water";
        private const string RanchId = "Ranch";
        private const string GatherId = "Gather";
        private const string UnknownJobId = "Fishing";

        private const string MochiId = "Mochi";
        private const string NabiId = "Nabi";
        private const string KkamiId = "Kkami";
        private const string UnknownResidentId = "Bob";

        private const string Egg = "Egg";
        private const string Minnow = "Minnow";
        private const string UnknownItem = "Ghost";

        private const int WaterJob = 0;
        private const int RanchJob = 1;
        private const int GatherJob = 2;
        private const int MochiWorker = 0;
        private const int NabiWorker = 1;

        private const int Capacity = 60;
        private const int SmallCapacity = 5;
        private const int KnownMaxStack = 99;
        private const int FourthDay = 4;

        private const int JobCount = 3;
        private const int WorkerCount = 3;

        [Test]
        public void Capture_NewRosterOneJob_MatchesGolden()
        {
            string[] jobIds = { WaterId };
            var roster = new WorkRoster(jobIds.Length, WorkerCount, Capacity);

            string json = JsonUtility.ToJson(WorkSaveCodec.Capture(roster, jobIds, CreateWorkerIds()));

            Assert.AreEqual(OneJobGolden, json);
        }

        [Test]
        public void Capture_ThreeJobsWithWorkersDaysAndCrate_MatchesGolden()
        {
            WorkRoster roster = CreateBusyRoster();

            string json = JsonUtility.ToJson(WorkSaveCodec.Capture(roster, CreateJobIds(), CreateWorkerIds()));

            Assert.AreEqual(BusyGolden, json);
        }

        [Test]
        public void Restore_CapturedRoster_RoundTrips()
        {
            string captured = JsonUtility.ToJson(WorkSaveCodec.Capture(CreateBusyRoster(), CreateJobIds(), CreateWorkerIds()));
            WorkRoster roster = CreateRoster();

            int adjusted = Restore(captured, roster);

            Assert.AreEqual(0, adjusted);
            Assert.AreEqual(captured, JsonUtility.ToJson(WorkSaveCodec.Capture(roster, CreateJobIds(), CreateWorkerIds())));
            AssertJob(roster, WaterJob, NabiWorker, FourthDay, WorkRoster.NoDay);
            AssertJob(roster, RanchJob, MochiWorker, WorkRoster.NoDay, FourthDay);
            AssertJob(roster, GatherJob, WorkRoster.NoWorker, WorkRoster.NoDay, WorkRoster.NoDay);
            Assert.AreEqual(2, roster.CountInCrate(Egg));
            Assert.AreEqual(4, roster.CountInCrate(Minnow));
        }

        [Test]
        public void Restore_Null_Throws()
        {
            WorkRoster roster = CreateRoster();

            Assert.Throws<InvalidDataException>(() => WorkSaveCodec.Restore(null, roster, CreateJobIds(), CreateWorkerIds(), GetFakeMaxStack));

            AssertEmpty(roster);
        }

        [Test]
        public void Restore_EmptyObject_LeavesRosterEmpty()
        {
            WorkRoster roster = CreateRoster();

            // 필드가 하나도 없는 섹션은 일의 기록도 상자의 항목도 없는 것이다.
            int adjusted = Restore("{}", roster);

            Assert.AreEqual(0, adjusted);
            AssertEmpty(roster);
        }

        [Test]
        public void Restore_JobWithEmptyId_Throws()
        {
            WorkRoster roster = CreateRoster();
            string json = SectionJson(JobJson(string.Empty, NabiId, 0, 0));

            Assert.Throws<InvalidDataException>(() => Restore(json, roster));

            AssertEmpty(roster);
        }

        [Test]
        public void Restore_DuplicateJobId_Throws()
        {
            WorkRoster roster = CreateRoster();

            // "같은 일에 두 주민"은 이 모양으로만 올 수 있다.
            string json = SectionJson(JobJson(WaterId, NabiId, 0, 0) + "," + JobJson(WaterId, MochiId, 0, 0));

            Assert.Throws<InvalidDataException>(() => Restore(json, roster));

            AssertEmpty(roster);
        }

        [TestCase(-1, 0)]
        [TestCase(0, -1)]
        public void Restore_NegativeDay_Throws(int workedDay, int unpaidDay)
        {
            WorkRoster roster = CreateRoster();
            string json = SectionJson(JobJson(WaterId, NabiId, workedDay, unpaidDay));

            Assert.Throws<InvalidDataException>(() => Restore(json, roster));

            AssertEmpty(roster);
        }

        [Test]
        public void Restore_UnknownJob_SkipsItAndCounts()
        {
            WorkRoster roster = CreateRoster();
            string json = SectionJson(
                JobJson(UnknownJobId, MochiId, FourthDay, 0) + "," + JobJson(WaterId, NabiId, FourthDay, 0));

            int adjusted = Restore(json, roster);

            // 사라진 일의 주민은 어디에도 맡지 않은 채다.
            Assert.AreEqual(1, adjusted);
            AssertJob(roster, WaterJob, NabiWorker, FourthDay, WorkRoster.NoDay);
            AssertJob(roster, RanchJob, WorkRoster.NoWorker, WorkRoster.NoDay, WorkRoster.NoDay);
            AssertJob(roster, GatherJob, WorkRoster.NoWorker, WorkRoster.NoDay, WorkRoster.NoDay);
            Assert.AreEqual(WorkRoster.NoJob, roster.FindJob(MochiWorker));
        }

        [Test]
        public void Restore_UnknownResident_LeavesJobEmptyAndKeepsDays()
        {
            WorkRoster roster = CreateRoster();
            string json = SectionJson(JobJson(WaterId, UnknownResidentId, FourthDay, 0));

            int adjusted = Restore(json, roster);

            Assert.AreEqual(1, adjusted);
            AssertJob(roster, WaterJob, WorkRoster.NoWorker, FourthDay, WorkRoster.NoDay);
        }

        [Test]
        public void Restore_SameResidentOnTwoJobs_KeepsTheFirst()
        {
            WorkRoster roster = CreateRoster();
            string json = SectionJson(JobJson(WaterId, NabiId, 0, 0) + "," + JobJson(RanchId, NabiId, 0, FourthDay));

            int adjusted = Restore(json, roster);

            // 파일의 앞쪽이 이긴다. 뒤의 일은 비지만 날짜는 살린다.
            Assert.AreEqual(1, adjusted);
            AssertJob(roster, WaterJob, NabiWorker, WorkRoster.NoDay, WorkRoster.NoDay);
            AssertJob(roster, RanchJob, WorkRoster.NoWorker, WorkRoster.NoDay, FourthDay);
            Assert.AreEqual(WaterJob, roster.FindJob(NabiWorker));
        }

        [TestCase("", 1, "Egg", 1)]
        [TestCase("Egg", 0, "Minnow", 1)]
        [TestCase("Egg", 1, "Egg", 2)]
        public void Restore_InvalidCrateEntry_Throws(string firstId, int firstCount, string secondId, int secondCount)
        {
            WorkRoster roster = CreateRoster();
            string json = SectionJson(
                JobJson(WaterId, NabiId, 0, 0), CrateJson(firstId, firstCount) + "," + CrateJson(secondId, secondCount));

            Assert.Throws<InvalidDataException>(() => Restore(json, roster));

            AssertEmpty(roster);
        }

        [Test]
        public void Restore_UnknownCrateItem_SkipsIt()
        {
            WorkRoster roster = CreateRoster();
            string json = SectionJson(string.Empty, CrateJson(UnknownItem, 3) + "," + CrateJson(Egg, 2));

            int adjusted = Restore(json, roster);

            Assert.AreEqual(1, adjusted);
            Assert.AreEqual(1, roster.CrateEntryCount);
            Assert.AreEqual(Egg, roster.GetCrateItemId(0));
            Assert.AreEqual(2, roster.GetCrateCount(0));
            Assert.AreEqual(2, roster.CrateCount);
        }

        [Test]
        public void Restore_CrateOverCapacity_ClipsToCapacity()
        {
            var roster = new WorkRoster(JobCount, WorkerCount, SmallCapacity);
            string json = SectionJson(string.Empty, CrateJson(Egg, 4) + "," + CrateJson(Minnow, 4));

            int adjusted = Restore(json, roster);

            Assert.AreEqual(1, adjusted);
            Assert.AreEqual(4, roster.CountInCrate(Egg));
            Assert.AreEqual(1, roster.CountInCrate(Minnow));
            Assert.AreEqual(SmallCapacity, roster.CrateCount);
        }

        [Test]
        public void Restore_Throwing_LeavesRosterUntouched()
        {
            WorkRoster roster = CreateRoster();

            // 첫 기록은 정상이고 둘째 기록이 틀렸다. 검사가 넣기보다 먼저라 첫 기록도 들어가지 않는다.
            string json = SectionJson(
                JobJson(WaterId, NabiId, FourthDay, 0) + "," + JobJson(RanchId, MochiId, -1, 0), CrateJson(Egg, 2));

            Assert.Throws<InvalidDataException>(() => Restore(json, roster));

            AssertEmpty(roster);
        }

        // 테스트마다 새 장부를 만든다. 테스트끼리 상태를 나누지 않는다.
        private static WorkRoster CreateRoster()
        {
            return new WorkRoster(JobCount, WorkerCount, Capacity);
        }

        // 번호가 자리다: 일 0 ~ 2, 주민 0 ~ 2.
        private static string[] CreateJobIds()
        {
            return new[] { WaterId, RanchId, GatherId };
        }

        private static string[] CreateWorkerIds()
        {
            return new[] { MochiId, NabiId, KkamiId };
        }

        // BusyGolden 의 장부.
        private static WorkRoster CreateBusyRoster()
        {
            WorkRoster roster = CreateRoster();
            roster.Assign(WaterJob, NabiWorker);
            roster.MarkWorked(WaterJob, FourthDay);
            roster.Assign(RanchJob, MochiWorker);
            roster.MarkUnpaid(RanchJob, FourthDay);
            roster.AddToCrate(Egg, 2);
            roster.AddToCrate(Minnow, 4);
            return roster;
        }

        private static int Restore(string json, WorkRoster roster)
        {
            WorkSaveData data = JsonUtility.FromJson<WorkSaveData>(json);
            return WorkSaveCodec.Restore(data, roster, CreateJobIds(), CreateWorkerIds(), GetFakeMaxStack);
        }

        private static int GetFakeMaxStack(string itemId)
        {
            return itemId == Egg || itemId == Minnow ? KnownMaxStack : 0;
        }

        private static string SectionJson(string jobs)
        {
            return SectionJson(jobs, string.Empty);
        }

        private static string SectionJson(string jobs, string crate)
        {
            return "{\"_jobs\":[" + jobs + "],\"_crate\":[" + crate + "]}";
        }

        private static string JobJson(string jobId, string residentId, int workedDay, int unpaidDay)
        {
            return "{\"_jobId\":\"" + jobId + "\",\"_residentId\":\"" + residentId + "\",\"_workedDay\":" + Text(workedDay)
                + ",\"_unpaidDay\":" + Text(unpaidDay) + "}";
        }

        private static string CrateJson(string itemId, int count)
        {
            return "{\"_itemId\":\"" + itemId + "\",\"_count\":" + Text(count) + "}";
        }

        private static void AssertJob(WorkRoster roster, int job, int worker, int workedDay, int unpaidDay)
        {
            Assert.AreEqual(worker, roster.GetWorker(job), "맡은 주민: 일 " + Text(job));
            Assert.AreEqual(workedDay, roster.GetWorkedDay(job), "일한 날: 일 " + Text(job));
            Assert.AreEqual(unpaidDay, roster.GetUnpaidDay(job), "재화가 모자랐던 날: 일 " + Text(job));
        }

        private static void AssertEmpty(WorkRoster roster)
        {
            for (int job = 0; job < roster.JobCount; job++)
            {
                AssertJob(roster, job, WorkRoster.NoWorker, WorkRoster.NoDay, WorkRoster.NoDay);
            }

            Assert.AreEqual(0, roster.CrateEntryCount, "상자의 항목");
            Assert.AreEqual(0, roster.CrateCount, "상자의 합");
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
