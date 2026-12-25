using NUnit.Framework;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>온라인 경기의 조건 (OnlinePlan) 에서 턴마다의 차림이 나온다: 같은 값을 쥔 기기들이 같은 차림을 낸다.</summary>
    public sealed class OnlinePlanTests
    {
        private const int Host = 0;
        private const int Guest = 1;

        [Test]
        public void Fill_FirstHalf_SeatsTheRunningTeamsHumanAsTheRunner()
        {
            OnlinePlan plan = Plan(firstTeam: 1);
            var setup = new TurnSetup();

            plan.Fill(setup, 0, default, 0);

            Assert.AreEqual(OnlinePlan.SeatCount, setup.SeatCount);
            Assert.AreEqual(OnlinePlan.RunnerSeat, setup.SeatOf(Guest), "전반에는 팀 1 (손님) 이 달린다");
            Assert.AreEqual(OnlinePlan.BlockerSeat, setup.SeatOf(Host));
            Assert.IsFalse(setup.IsInputSeat(OnlinePlan.MateSeat), "짝꿍은 두뇌다");
            Assert.IsFalse(setup.HasChallenge);
            Assert.AreEqual(plan.TurnOf(0), setup.Turn);
            Assert.AreEqual(2, setup.Delay);
            Assert.AreEqual(3, setup.Course);
        }

        [Test]
        public void Fill_SecondHalf_SwapsTheSeats_AndCarriesTheFirstRecord()
        {
            OnlinePlan plan = Plan(firstTeam: 1);
            var first = new TurnSetup();
            var second = new TurnSetup();
            var record = new TurnRecord(false, 3600, 0.4f);

            plan.Fill(first, 0, default, 0);
            plan.Fill(second, 1, record, 0);

            Assert.AreEqual(OnlinePlan.RunnerSeat, second.SeatOf(Host));
            Assert.AreEqual(OnlinePlan.BlockerSeat, second.SeatOf(Guest));
            Assert.IsTrue(second.HasChallenge);
            Assert.AreEqual(0.4f, second.Challenge.Progress);
            Assert.AreNotEqual(first.Seed, second.Seed, "두 반이 같은 씨앗으로 돈다");
            Assert.AreEqual((first.Turn + 1) % (TurnSetup.MaxTurn + 1), second.Turn);
        }

        [Test]
        public void Fill_HumanGone_LeavesThatSeatToTheBrainFromTheStart()
        {
            OnlinePlan plan = Plan(firstTeam: 0);
            var setup = new TurnSetup();

            plan.Fill(setup, 1, default, 1 << Guest);

            Assert.IsTrue(setup.IsInputSeat(OnlinePlan.BlockerSeat) != setup.IsInputSeat(OnlinePlan.RunnerSeat), "한 자리만 사람이다");
            Assert.AreEqual(-1, setup.SeatOf(Guest));
            Assert.AreEqual(OnlinePlan.BlockerSeat, setup.SeatOf(Host), "후반에는 팀 0 (방장) 이 막는다");
        }

        [Test]
        public void Fill_TwoDevicesWithTheSameValues_WriteTheSameSetup()
        {
            var a = new TurnSetup();
            var b = new TurnSetup();
            var record = new TurnRecord(true, 1234, 1f);

            Plan(firstTeam: 0).Fill(a, 1, record, 0);
            Plan(firstTeam: 0).Fill(b, 1, record, 0);

            Assert.IsTrue(a.IsValid());
            Assert.AreEqual(a.Turn, b.Turn);
            Assert.AreEqual(a.Seed, b.Seed);
            Assert.AreEqual(a.Challenge.Ticks, b.Challenge.Ticks);
            for (int seat = 0; seat < OnlinePlan.SeatCount; seat++)
            {
                Assert.AreEqual(a.Owner(seat), b.Owner(seat));
                Assert.AreEqual(a.Persona(seat), b.Persona(seat));
                Assert.AreEqual(a.Level(seat), b.Level(seat));
                Assert.AreEqual(a.Item(seat), b.Item(seat));
            }

            Assert.AreEqual(OnlinePlan.HeroPersona, a.Persona(OnlinePlan.RunnerSeat));
            Assert.AreEqual(OnlinePlan.FirstMatePersona + 2, a.Persona(OnlinePlan.MateSeat), "후반에 막는 팀 0 의 짝꿍 (목록의 2 번)");
            Assert.AreEqual(ItemKind.Yarn, a.Item(OnlinePlan.BlockerSeat));
        }

        [Test]
        public void TurnOf_WrapsAtTheLargestTurnNumber()
        {
            OnlinePlan plan = Plan(firstTeam: 0);
            plan.FirstTurn = TurnSetup.MaxTurn;

            Assert.AreEqual(TurnSetup.MaxTurn, plan.TurnOf(0));
            Assert.AreEqual(0, plan.TurnOf(1));
        }

        [Test]
        public void IsValid_RejectsValuesOutsideTheLists_AndOneDeviceOnBothTeams()
        {
            Assert.IsTrue(Plan(0).IsValid(8, 3, 3, 4));
            Assert.IsFalse(Plan(0).IsValid(3, 3, 3, 4), "코스 3 은 목록 밖이다");
            Assert.IsFalse(Plan(0).IsValid(8, 2, 3, 4), "짝꿍 2 는 목록 밖이다");
            Assert.IsFalse(Plan(0).IsValid(8, 3, 1, 4), "수준 1 은 목록 밖이다");
            Assert.IsFalse(Plan(0).IsValid(8, 3, 3, 2), "털 3 은 목록 밖이다");

            OnlinePlan same = Plan(0);
            same.SetTeam(1, Host, 0, 0, ItemKind.None, ItemKind.None);
            Assert.IsFalse(same.IsValid(8, 3, 3, 4));
        }

        [Test]
        public void TeamOf_FindsTheHumansTeam()
        {
            OnlinePlan plan = Plan(0);

            Assert.AreEqual(0, plan.TeamOf(Host));
            Assert.AreEqual(1, plan.TeamOf(Guest));
            Assert.AreEqual(-1, plan.TeamOf(5));
        }

        [Test]
        public void TwoOnTwo_SeatsOneRunnerAndBothBlockers_AndTheRunnersTeammateRests()
        {
            // 넷이 방의 자리 그대로 앉았다 (기기 번호 = 자리). 팀 0 이 먼저 달리고 이번 판에는 자리 1 이 달린다 (방이 정한다).
            OnlinePlan plan = Crowd(4, 0);
            plan.SetRunner(0, 1);
            plan.SetRunner(1, 2);
            var setup = new TurnSetup();

            plan.Fill(setup, 0, default, 0);

            Assert.AreEqual(1, setup.Owner(OnlinePlan.RunnerSeat));
            Assert.AreEqual(2, setup.Owner(OnlinePlan.BlockerSeat));
            Assert.AreEqual(3, setup.Owner(OnlinePlan.MateSeat));
            Assert.AreEqual(-1, setup.SeatOf(0), "달리는 사람의 짝은 쉰다");
            Assert.AreEqual(OnlinePlan.NoSeat, plan.SeatOf(0, 0));
            Assert.AreEqual(OnlinePlan.MateSeat, plan.SeatOf(0, 3));
            for (int seat = 0; seat < OnlinePlan.SeatCount; seat++) Assert.AreEqual(OnlinePlan.HeroPersona, setup.Persona(seat), "셋 다 사람이다");
            Assert.IsTrue(setup.IsValid());

            plan.Fill(setup, 1, new TurnRecord(true, 1000, 1f), 0);
            Assert.AreEqual(2, setup.Owner(OnlinePlan.RunnerSeat), "후반에는 팀 1 의 달리는 자리");
            Assert.AreEqual(0, setup.Owner(OnlinePlan.BlockerSeat));
            Assert.AreEqual(1, setup.Owner(OnlinePlan.MateSeat));
            Assert.AreEqual(-1, setup.SeatOf(3));
            Assert.AreEqual(1, plan.TeamOf(3));
            Assert.AreEqual(3, plan.PlaceOf(3));
            Assert.AreEqual(OnlinePlan.NoPlace, plan.PlaceOf(7));
        }

        [Test]
        public void TwoOnTwo_SomeoneGone_LeavesOnlyThatSeatToTheBrain()
        {
            OnlinePlan plan = Crowd(4, 0);
            var setup = new TurnSetup();

            plan.Fill(setup, 0, default, 1 << 3);

            Assert.AreEqual(0, setup.Owner(OnlinePlan.RunnerSeat));
            Assert.AreEqual(2, setup.Owner(OnlinePlan.BlockerSeat));
            Assert.AreEqual(TurnSetup.NoOwner, setup.Owner(OnlinePlan.MateSeat), "나간 사람의 자리");
            Assert.AreEqual(OnlinePlan.HeroPersona, setup.Persona(OnlinePlan.MateSeat), "두뇌가 그 사람의 고양이를 몬다");

            // 쉬는 사람이 나간 것은 그 턴의 차림에 닿지 않는다
            plan.Fill(setup, 0, default, 1 << 1);
            Assert.AreEqual(3, setup.Owner(OnlinePlan.MateSeat));
            Assert.AreEqual(0, setup.Owner(OnlinePlan.RunnerSeat));
        }

        [Test]
        public void TwoAgainstOne_ThePersonOfTheBlockingTeamTakesTheFrontSeat_WhereverTheySit()
        {
            // 팀 0 은 사람 둘, 팀 1 은 자리 2 가 AI 고 자리 3 이 사람이다
            OnlinePlan plan = Crowd(2, 0);
            plan.SetAi(2, 1, ItemKind.None);
            plan.SetHuman(3, 2, 0, ItemKind.Spring);
            plan.SetRunner(1, 3);
            var setup = new TurnSetup();

            plan.Fill(setup, 0, default, 0);

            Assert.AreEqual(2, setup.Owner(OnlinePlan.BlockerSeat), "사람이 앞에서 막는다");
            Assert.AreEqual(ItemKind.Spring, setup.Item(OnlinePlan.BlockerSeat));
            Assert.AreEqual(TurnSetup.NoOwner, setup.Owner(OnlinePlan.MateSeat));
            Assert.AreEqual(OnlinePlan.FirstMatePersona + 1, setup.Persona(OnlinePlan.MateSeat));
            Assert.IsTrue(plan.IsValid(8, 3, 3, 4));
        }

        [Test]
        public void Coop_BothPeopleBlockTheAiRunner_AndOneRunsAgainstTwoBrains()
        {
            OnlinePlan plan = Crowd(2, 1);
            plan.SetAi(2, 0, ItemKind.None);
            plan.SetAi(3, 2, ItemKind.None);
            plan.SetRunner(0, 1);
            plan.SetRunner(1, 3);
            var setup = new TurnSetup();

            // 전반: AI 팀이 달린다 (자리 3 의 고양이). 두 사람이 막는다.
            plan.Fill(setup, 0, default, 0);
            Assert.AreEqual(TurnSetup.NoOwner, setup.Owner(OnlinePlan.RunnerSeat));
            Assert.AreEqual(OnlinePlan.FirstMatePersona + 2, setup.Persona(OnlinePlan.RunnerSeat));
            Assert.AreEqual(0, setup.Owner(OnlinePlan.BlockerSeat));
            Assert.AreEqual(1, setup.Owner(OnlinePlan.MateSeat));

            // 후반: 자리 1 의 사람이 달리고 자리 0 의 사람은 쉰다. AI 둘이 막는다.
            plan.Fill(setup, 1, new TurnRecord(true, 900, 1f), 0);
            Assert.AreEqual(1, setup.Owner(OnlinePlan.RunnerSeat));
            Assert.AreEqual(-1, setup.SeatOf(0));
            Assert.AreEqual(OnlinePlan.FirstMatePersona + 0, setup.Persona(OnlinePlan.BlockerSeat));
            Assert.AreEqual(OnlinePlan.FirstMatePersona + 2, setup.Persona(OnlinePlan.MateSeat));
            Assert.IsTrue(plan.IsValid(8, 3, 3, 4));
            Assert.AreEqual(0, plan.PeopleOn(1));
        }

        [Test]
        public void IsValid_RejectsARunnerThatCannotBe_AndAMatchWithNobody()
        {
            OnlinePlan plan = Crowd(2, 0);
            plan.SetAi(2, 0, ItemKind.None);
            plan.SetAi(3, 1, ItemKind.None);
            Assert.IsTrue(plan.IsValid(8, 3, 3, 4));

            Assert.Throws<System.ArgumentOutOfRangeException>(() => plan.SetRunner(0, 2), "남의 팀 자리는 달리는 자리로 적지 못한다");
            Assert.Throws<System.ArgumentOutOfRangeException>(() => plan.SetRunner(1, OnlinePlan.PlaceCount));
            plan.SetAi(1, 2, ItemKind.None);
            plan.SetRunner(0, 1);
            Assert.IsFalse(plan.IsValid(8, 3, 3, 4), "사람이 있는 팀에서 AI 가 달린다");
            plan.SetRunner(0, 0);
            Assert.IsTrue(plan.IsValid(8, 3, 3, 4));

            plan.SetAi(0, 0, ItemKind.None);
            plan.SetAi(2, 1, ItemKind.None);
            plan.SetAi(3, 2, ItemKind.None);
            plan.SetAi(1, 3, ItemKind.None);
            Assert.IsFalse(plan.IsValid(8, 4, 3, 4), "사람이 없는 경기");
        }

        // 앞의 people 자리에 사람이 방의 자리 차례로 앉은 차림 (기기 번호 = 자리). 나머지는 시험이 채운다.
        private static OnlinePlan Crowd(int people, int firstTeam)
        {
            var plan = new OnlinePlan { Seed = 77u, Course = 3, Level = 1, FirstTeam = firstTeam, Delay = 2, FirstTurn = 4 };
            for (int place = 0; place < people; place++) plan.SetHuman(place, place, place % 3, ItemKind.Yarn);
            return plan;
        }

        private static OnlinePlan Plan(int firstTeam)
        {
            var plan = new OnlinePlan { Seed = 77u, Course = 3, Level = 1, FirstTeam = firstTeam, Delay = 2, FirstTurn = 4 };
            plan.SetTeam(0, Host, 1, 2, ItemKind.Yarn, ItemKind.None);
            plan.SetTeam(1, Guest, 3, 0, ItemKind.Box, ItemKind.None);
            return plan;
        }
    }
}
