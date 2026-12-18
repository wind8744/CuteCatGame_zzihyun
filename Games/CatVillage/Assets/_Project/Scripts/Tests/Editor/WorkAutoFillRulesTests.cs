using System;
using System.Collections.Generic;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 게시판의 "빈 자리 채우기"의 규칙을 Unity 오브젝트 없이 확인한다 (M11b S13). 표의 글자 넷은 창의 줄 (물, 목장, 공방, 채집) 에 있는 주민의 첫 글자고 점은 빈 자리다.
    /// 장부의 일의 번호는 하루치의 순서 (물, 목장, 채집, 공방) 라 채우는 순서와 다르다.
    /// </summary>
    public sealed class WorkAutoFillRulesTests
    {
        // 장부의 일의 번호 (하루치의 순서).
        private const int Water = 0;
        private const int Ranch = 1;
        private const int Gather = 2;
        private const int Atelier = 3;
        private const int JobCount = 4;

        private const string WorkerLetters = "MNK";
        private const char EmptySeat = '.';
        private const int CrateCapacity = 80;

        private readonly int[] _fillOrder = { Water, Ranch, Atelier, Gather };
        private readonly int[] _suppliers = { WorkAutoFill.NoSupplier, WorkAutoFill.NoSupplier, WorkAutoFill.NoSupplier, Ranch };

        // 아무도 없을 때: 열린 일에 순서대로. 셋뿐이라 넷이 다 열리면 채집이 빈다.
        [TestCase("....", true, true, "MNK", "MNK.", TestName = "Plan_AllOpen_LeavesGatherEmpty")]
        [TestCase("....", true, false, "MNK", "MN.K", TestName = "Plan_AtelierNotBuilt_SkipsIt")]
        [TestCase("....", false, false, "MNK", "M..N", TestName = "Plan_BarnClosed_LeavesOneResidentIdle")]
        // 호감도가 모자란 주민은 건너뛴다.
        [TestCase("....", true, true, "MK", "MK..", TestName = "Plan_OneBelowLevel_SkipsThatResident")]
        [TestCase("....", true, true, "K", "K...", TestName = "Plan_OnlyOneEligible_FillsWater")]
        [TestCase("....", true, true, "", "....", TestName = "Plan_NobodyEligible_FillsNothing")]
        // 손으로 둔 자리는 어디에 있든 그대로고, 남은 주민이 남은 자리를 순서대로 채운다.
        [TestCase("N...", true, true, "MNK", "NMK.", TestName = "Plan_HandPlacedWater_Stays")]
        [TestCase(".M..", true, true, "MNK", "NMK.", TestName = "Plan_HandPlacedRanch_Stays")]
        [TestCase("..M.", true, true, "MNK", "NKM.", TestName = "Plan_HandPlacedAtelier_GetsARancher")]
        [TestCase("...M", true, true, "MNK", "NK.M", TestName = "Plan_HandPlacedGather_IsNotMovedUp")]
        [TestCase("K..M", true, true, "MNK", "KN.M", TestName = "Plan_TwoHandPlaced_FillsRanchFirst")]
        [TestCase("KM..", true, true, "MNK", "KMN.", TestName = "Plan_RanchStaffed_FillsAtelier")]
        [TestCase("N.M.", true, true, "MN", "N.M.", TestName = "Plan_RestBelowLevel_FillsNothing")]
        [TestCase("MN.K", true, true, "MNK", "MN.K", TestName = "Plan_EveryoneBusy_FillsNothing")]
        // 공방은 목장에 주민이 있을 때만. 없으면 주민을 묶지 않고 채집으로 넘어간다.
        [TestCase("....", false, true, "MNK", "M..N", TestName = "Plan_NoRancherPossible_SkipsAtelier")]
        [TestCase("M...", false, true, "MN", "M..N", TestName = "Plan_NoRancherPossible_SendsTheLastOneToGather")]
        public void Plan_Table(string seats, bool isBarnOpen, bool isAtelierOpen, string eligible, string expected)
        {
            WorkRoster roster = CreateRoster(seats);
            var plan = new int[JobCount];

            int added = WorkAutoFill.Plan(
                roster, _fillOrder, _suppliers, OpenJobs(isBarnOpen, isAtelierOpen), Eligible(eligible), plan);

            Assert.AreEqual(expected, Show(roster, plan));
            Assert.AreEqual(CountSeated(expected) - CountSeated(seats), added, "붙인 수");
            Assert.AreEqual(seats, Show(roster, null), "묻기만 했는데 장부가 바뀌었다");
        }

        // 표에 없는 조합까지 전부: 주민 셋이 있을 수 있는 모든 자리 × 열림 × 호감도.
        [Test]
        public void Plan_EveryCombination_KeepsHandPlacedSeatsAndFillsOnce()
        {
            int checkedCount = 0;
            foreach (string seats in AllSeatings())
            {
                for (int flags = 0; flags < 32; flags++)
                {
                    bool isBarnOpen = (flags & 1) != 0;
                    bool isAtelierOpen = (flags & 2) != 0;
                    bool[] isOpen = OpenJobs(isBarnOpen, isAtelierOpen);
                    bool[] isEligible = { (flags & 4) != 0, (flags & 8) != 0, (flags & 16) != 0 };
                    string where = seats + " 축사 " + isBarnOpen + " 공방 " + isAtelierOpen + " 주민 " + (flags >> 2);
                    WorkRoster roster = CreateRoster(seats);
                    var plan = new int[JobCount];

                    int added = WorkAutoFill.Plan(roster, _fillOrder, _suppliers, isOpen, isEligible, plan);

                    for (int job = 0; job < JobCount; job++)
                    {
                        if (plan[job] == WorkRoster.NoWorker)
                        {
                            continue;
                        }

                        Assert.AreEqual(WorkRoster.NoWorker, roster.GetWorker(job), "손으로 둔 자리를 바꾼다: " + where);
                        Assert.AreEqual(WorkRoster.NoJob, roster.FindJob(plan[job]), "일하는 주민을 옮긴다: " + where);
                        Assert.IsTrue(isOpen[job], "닫힌 일을 채운다: " + where);
                        Assert.IsTrue(isEligible[plan[job]], "호감도가 모자란 주민을 붙인다: " + where);
                    }

                    if (plan[Atelier] != WorkRoster.NoWorker)
                    {
                        Assert.IsTrue(
                            roster.GetWorker(Ranch) != WorkRoster.NoWorker || plan[Ranch] != WorkRoster.NoWorker,
                            "목장에 아무도 없는데 공방을 채운다: " + where);
                    }

                    // 그대로 붙이면 (장부는 한 주민 한 일이라 겹치면 앞의 자리가 빈다) 붙인 수만큼 늘고, 다시 물으면 채울 것이 없다 (버튼이 꺼진다).
                    Apply(roster, plan);
                    Assert.AreEqual(CountSeated(seats) + added, CountSeated(Show(roster, null)), "같은 주민을 두 번 붙였다: " + where);
                    Assert.AreEqual(
                        0, WorkAutoFill.Plan(roster, _fillOrder, _suppliers, isOpen, isEligible, plan), "채운 뒤에도 채울 것이 남았다: " + where);
                    checkedCount++;
                }
            }

            // 네 자리에 서로 다른 주민 0–3 명: 1 + 12 + 36 + 24 = 73 가지.
            Assert.AreEqual(73 * 32, checkedCount, "준비: 조합의 수");
        }

        [Test]
        public void Plan_OtherOrder_FollowsTheGivenOrder()
        {
            // 순서는 데이터다. 공방이 목장보다 앞이면 그때는 목장이 비어 있어 건너뛴다 (빌더는 이런 순서를 막는다).
            WorkRoster roster = CreateRoster("....");
            var plan = new int[JobCount];

            WorkAutoFill.Plan(roster, new[] { Gather, Atelier, Ranch, Water }, _suppliers, OpenJobs(true, true), Eligible("MNK"), plan);

            Assert.AreEqual("KN.M", Show(roster, plan));
        }

        [Test]
        public void Plan_BadArguments_Throw()
        {
            WorkRoster roster = CreateRoster("....");
            bool[] isOpen = OpenJobs(true, true);
            bool[] isEligible = Eligible("MNK");
            var plan = new int[JobCount];

            Assert.Throws<ArgumentNullException>(() => WorkAutoFill.Plan(null, _fillOrder, _suppliers, isOpen, isEligible, plan));
            Assert.Throws<ArgumentNullException>(() => WorkAutoFill.Plan(roster, null, _suppliers, isOpen, isEligible, plan));
            Assert.Throws<ArgumentNullException>(() => WorkAutoFill.Plan(roster, _fillOrder, null, isOpen, isEligible, plan));
            Assert.Throws<ArgumentException>(() => WorkAutoFill.Plan(roster, _fillOrder, _suppliers, new bool[1], isEligible, plan));
            Assert.Throws<ArgumentException>(() => WorkAutoFill.Plan(roster, _fillOrder, _suppliers, isOpen, new bool[1], plan));
            Assert.Throws<ArgumentException>(() => WorkAutoFill.Plan(roster, _fillOrder, _suppliers, isOpen, isEligible, new int[1]));
        }

        private static bool[] OpenJobs(bool isBarnOpen, bool isAtelierOpen)
        {
            var isOpen = new bool[JobCount];
            isOpen[Water] = true;
            isOpen[Ranch] = isBarnOpen;
            isOpen[Gather] = true;
            isOpen[Atelier] = isAtelierOpen;
            return isOpen;
        }

        private static bool[] Eligible(string letters)
        {
            var isEligible = new bool[WorkerLetters.Length];
            for (int i = 0; i < isEligible.Length; i++)
            {
                isEligible[i] = letters.IndexOf(WorkerLetters[i]) >= 0;
            }

            return isEligible;
        }

        private WorkRoster CreateRoster(string seats)
        {
            var roster = new WorkRoster(JobCount, WorkerLetters.Length, CrateCapacity);
            for (int row = 0; row < seats.Length; row++)
            {
                if (seats[row] != EmptySeat)
                {
                    roster.Assign(_fillOrder[row], WorkerLetters.IndexOf(seats[row]));
                }
            }

            return roster;
        }

        private static void Apply(WorkRoster roster, int[] plan)
        {
            for (int job = 0; job < plan.Length; job++)
            {
                if (plan[job] != WorkRoster.NoWorker)
                {
                    roster.Assign(job, plan[job]);
                }
            }
        }

        // 창의 줄의 순서로 적는다. plan 이 null 이면 장부만.
        private string Show(WorkRoster roster, int[] plan)
        {
            var seats = new char[JobCount];
            for (int row = 0; row < JobCount; row++)
            {
                int job = _fillOrder[row];
                int worker = plan != null && plan[job] != WorkRoster.NoWorker ? plan[job] : roster.GetWorker(job);
                seats[row] = worker == WorkRoster.NoWorker ? EmptySeat : WorkerLetters[worker];
            }

            return new string(seats);
        }

        private static int CountSeated(string seats)
        {
            return seats.Length - seats.Split(EmptySeat).Length + 1;
        }

        // 네 자리에 주민이 한 번씩만 나오는 모든 배치.
        private static List<string> AllSeatings()
        {
            var all = new List<string> { string.Empty };
            for (int row = 0; row < JobCount; row++)
            {
                var next = new List<string>();
                foreach (string seats in all)
                {
                    next.Add(seats + EmptySeat);
                    foreach (char letter in WorkerLetters)
                    {
                        if (seats.IndexOf(letter) < 0)
                        {
                            next.Add(seats + letter);
                        }
                    }
                }

                all = next;
            }

            return all;
        }
    }
}
