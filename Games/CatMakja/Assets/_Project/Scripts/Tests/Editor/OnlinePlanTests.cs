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

        private static OnlinePlan Plan(int firstTeam)
        {
            var plan = new OnlinePlan { Seed = 77u, Course = 3, Level = 1, FirstTeam = firstTeam, Delay = 2, FirstTurn = 4 };
            plan.SetTeam(0, Host, 1, 2, ItemKind.Yarn, ItemKind.None);
            plan.SetTeam(1, Guest, 3, 0, ItemKind.Box, ItemKind.None);
            return plan;
        }
    }
}
