using System;
using System.Collections.Generic;
using NUnit.Framework;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Editor;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>
    /// 방과 이 빌드의 데이터 사이 (M2 S6a): 방에서 고를 수 있는 것이 실제 목록에서 나오고, 방이 시작한 경기는 언제나 이 빌드가 차릴 수 있는 차림이 된다.
    /// </summary>
    public sealed class RoomPlansTests
    {
        private const double Frame = 1.0 / 60.0;

        private MatchMenuAsset _menu;
        private HeroFursAsset _furs;

        [SetUp]
        public void LoadData()
        {
            _menu = MakjaDataBuilder.LoadRequired<MatchMenuAsset>(MakjaPaths.MatchMenu);
            _furs = MakjaDataBuilder.LoadRequired<HeroFursAsset>(MakjaPaths.HeroFurs);
        }

        [Test]
        public void Limits_ListTheFirstCourseOfEveryMap_AndThisBuildsCatsFursAndLevel()
        {
            RoomLimits limits = RoomPlans.LimitsOf(_menu, _furs, ItemKind.Yarn);

            var maps = new HashSet<MapKind>();
            for (int i = 0; i < limits.CourseCount; i++)
            {
                CourseAsset course = _menu.GetCourse(limits.CourseAt(i));
                Assert.AreEqual(1, _menu.NumberInMap(course), course.name + " 는 그 맵의 첫 코스가 아니다");
                Assert.IsTrue(maps.Add(course.Map), "같은 맵이 두 번 나왔다: " + course.Map);
            }

            var all = new HashSet<MapKind>();
            for (int i = 0; i < _menu.CourseCount; i++) all.Add(_menu.GetCourse(i).Map);
            CollectionAssert.AreEquivalent(all, maps, "모든 맵이 하나씩 나온다");
            Assert.AreEqual(4, limits.CourseCount, "A 코스 넷");
            Assert.AreEqual(_menu.CatCount, limits.MateCount);
            Assert.AreEqual(_furs.Count, limits.FurCount);
            Assert.AreEqual(_menu.LevelCount, limits.LevelCount);
            Assert.AreEqual(_menu.NormalLevel, limits.Level);
            Assert.AreEqual(ItemKind.Yarn, limits.StartItem);
            Assert.AreEqual(ItemKind.None, limits.MateItem, "AI 짝꿍은 소품을 들지 않는다");
            Assert.AreEqual(limits.Print(), RoomPlans.LimitsOf(_menu, _furs, ItemKind.Yarn).Print(), "같은 빌드의 두 기기는 같은 지문을 낸다");
            Assert.AreNotEqual(limits.Print(), RoomPlans.LimitsOf(_menu, _furs, ItemKind.None).Print());
        }

        // 게임의 문 (M2 S7b): 방은 넷까지, 한 편에 둘까지 연다. 방 화면의 한 줄은 자리의 사람 수에서 나온다.
        [TestCase(new[] { 0 }, RoomShape.Alone)]
        [TestCase(new[] { 0, 2 }, RoomShape.Duel)]
        [TestCase(new[] { 0, 3 }, RoomShape.Duel)]
        [TestCase(new[] { 0, 1 }, RoomShape.Coop)]
        [TestCase(new[] { 2, 3 }, RoomShape.Coop)]
        [TestCase(new[] { 0, 1, 2 }, RoomShape.TwoOnOne)]
        [TestCase(new[] { 1, 2, 3 }, RoomShape.TwoOnOne)]
        [TestCase(new[] { 0, 1, 2, 3 }, RoomShape.TwoOnTwo)]
        public void ShapeOf_NamesWhatTheSeatsWouldOpen_AndTheDoorOpensEveryShape(int[] people, RoomShape shape)
        {
            var state = new RoomState();
            for (int seat = 0; seat < RoomState.SeatCount; seat++)
            {
                int at = Array.IndexOf(people, seat);
                if (at >= 0) state.SetHuman(seat, at, 0);
                else state.SetAi(seat, seat);
            }

            Assert.AreEqual(shape, RoomPlans.ShapeOf(state));
            Assert.AreEqual(shape == RoomShape.Coop, state.IsCoop);

            // 혼자만 못 열고 나머지 모양은 문이 다 연다. 기본 규칙 (1:1) 은 사람이 둘인 편을 막는다.
            RoomRules door = RoomPlans.OpenRules();
            Assert.AreEqual(RoomPlans.MaxPeople, door.MaxPeople);
            Assert.AreEqual(RoomState.SeatCount, door.MaxPeople);
            Assert.AreEqual(shape == RoomShape.Alone ? RoomStartBlock.NeedPeople : RoomStartBlock.None, door.ShapeBlock(state));
            Assert.AreEqual(shape == RoomShape.Duel || shape == RoomShape.Alone, new RoomRules().ShapeBlock(state) != RoomStartBlock.ModeClosed);
        }

        [Test]
        public void LinkOutbox_HasAShareForEveryGuestTheDoorLetsIn()
        {
            // 방장의 신뢰 줄은 손님마다의 몫을 미리 잡는다 (LinkTuning.OutboxPeers). 문이 받는 사람 수가 늘면 함께 늘려야 한다 (S7d):
            // 모자라면 한 손님이 막혔을 때 줄 전체가 차, 멀쩡한 손님에게 갈 경기의 말을 싣지 못하고 그 손님까지 끊는다.
            Assert.AreEqual(RoomPlans.MaxPeople - 1, new LinkTuning().OutboxPeers);
            Assert.AreEqual(RoomPlans.OpenRules().MaxPeople - 1, new LinkTuning().OutboxPeers);
        }

        [Test]
        public void Limits_CarryTheGentleLevel_ForCoop()
        {
            RoomLimits limits = RoomPlans.LimitsOf(_menu, _furs, ItemKind.Yarn);
            Assert.AreEqual(_menu.GentleLevel, limits.GentleLevel);
            Assert.AreNotEqual(limits.Level, limits.GentleLevel, "순한 맛은 보통과 다른 수준이다");
            Assert.Less(limits.GentleLevel, limits.LevelCount);
        }

        [Test]
        public void EveryMatchARoomStarts_IsAPlanThisBuildCanSet_AndNeverReusesTheLastTurns()
        {
            var net = new FakeNet(5u);
            var hostLink = new NetLink(net.AddPeer());
            var guestLink = new NetLink(net.AddPeer());
            var host = new Room(hostLink, Setup());
            var guest = new Room(guestLink, Setup());
            var hostPlans = new List<OnlinePlan>();
            var guestPlans = new List<OnlinePlan>();
            host.MatchStarted += match => hostPlans.Add(RoomPlans.PlanOf(match));
            guest.MatchStarted += match => guestPlans.Add(RoomPlans.PlanOf(match));
            double now = 0.0;
            void Run(Func<bool> isDone, string what)
            {
                for (int i = 0; !isDone(); i++)
                {
                    Assert.Less(i, 600, what);
                    now += Frame;
                    net.AdvanceTo(now);
                    guestLink.Pump(now);
                    guest.Tick(now);
                    guestLink.Flush();
                    hostLink.Pump(now);
                    host.Tick(now);
                    hostLink.Flush();
                }
            }

            Run(() => guest.Status == RoomStatus.Joined, "들어가기");
            Assert.AreEqual(RoomAnswer.Sent, guest.AskFur(_furs.Count - 1));
            int freeMate = 0;
            while (host.State.SeatOfMate(freeMate) != RoomState.NoSeat) freeMate++;
            Assert.AreEqual(RoomAnswer.MateTaken, host.AskMate(1, host.State.Mate(3)), "상대 팀의 짝꿍은 가져오지 못한다");
            Assert.AreEqual(RoomAnswer.Ok, host.AskMate(1, freeMate));
            Run(() => !guest.IsPending, "털");
            Assert.AreEqual(RoomAnswer.Sent, guest.AskReady(true));
            Run(() => host.StartBlock == RoomStartBlock.None, "준비");
            Assert.AreEqual(RoomStartBlock.None, host.Start());
            Run(() => guestPlans.Count == 1, "시작");
            var courses = new HashSet<int>();
            var lastTurns = new HashSet<int>();
            for (int n = 0; n < 40; n++)
            {
                OnlinePlan plan = guestPlans[n];
                Assert.IsTrue(plan.IsValid(_menu.CourseCount, _menu.CatCount, _menu.LevelCount, _furs.Count), "경기 " + n + " 의 차림을 차릴 수 없다");
                Assert.AreEqual(hostPlans[n].Seed, plan.Seed);
                Assert.AreEqual(hostPlans[n].Course, plan.Course);
                Assert.AreEqual(1, _menu.NumberInMap(_menu.GetCourse(plan.Course)), "아무거나는 A 코스에서 나온다");
                Assert.AreEqual(_furs.Count - 1, plan.Fur(plan.PlaceOf(guestLink.LocalId)));
                Assert.AreEqual(freeMate, plan.Mate(plan.PlaceOf(hostLink.LocalId) ^ 1), "방장의 짝꿍 (같은 팀의 다른 자리)");
                Assert.AreEqual(ItemKind.Yarn, plan.Item(0));
                Assert.IsFalse(lastTurns.Contains(plan.TurnOf(0)) || lastTurns.Contains(plan.TurnOf(1)), "경기 " + n + " 의 턴 번호가 앞 판과 겹친다");
                lastTurns.Clear();
                lastTurns.Add(plan.TurnOf(0));
                lastTurns.Add(plan.TurnOf(1));
                courses.Add(plan.Course);

                Assert.AreEqual(RoomAnswer.Ok, host.EndMatch(0));
                Assert.AreEqual(RoomAnswer.Ok, host.AskVote(RoomVote.Again));
                Run(() => guest.State.Phase == RoomPhase.Result, "결과");
                Assert.AreEqual(RoomAnswer.Sent, guest.AskVote(RoomVote.Again));
                Run(() => guestPlans.Count == n + 2, "한 판 더");
            }

            Assert.AreEqual(4, courses.Count, "마흔 판에 네 맵이 다 나온다");
        }

        [Test]
        public void PlanOf_SetsEveryShapeWithAPerson_SeatForSeat()
        {
            // S7a 가 모양을 열었다 (M2 D4): 방의 자리 넷이 차림의 자리 넷으로 그대로 간다. 앞 단계에서는 팀마다 사람 하나인 조건만 차렸다.
            var state = new RoomState();
            state.Match.SetSeat(0, 0, 0, RoomState.NoMate, ItemKind.Yarn);
            state.Match.SetSeat(1, 1, 1, RoomState.NoMate, ItemKind.Box);
            state.Match.SetSeat(2, RoomState.NoPeer, 0, 0, ItemKind.None);
            state.Match.SetSeat(3, RoomState.NoPeer, 0, 1, ItemKind.None);
            state.Match.SetRunner(0, 1);
            state.Match.SetRunner(1, 3);
            Assert.IsTrue(RoomPlans.CanPlan(state.Match), "한 팀에 사람 둘 (협동)");
            OnlinePlan coop = RoomPlans.PlanOf(state.Match);
            Assert.IsTrue(coop.IsValid(_menu.CourseCount, _menu.CatCount, _menu.LevelCount, _furs.Count));
            Assert.AreEqual(2, coop.PeopleOn(0));
            Assert.AreEqual(0, coop.PeopleOn(1));
            Assert.AreEqual(1, coop.Runner(0), "달리는 자리는 방이 정한 그대로다");
            Assert.AreEqual(3, coop.Runner(1));
            Assert.AreEqual(1, coop.Fur(1));
            Assert.AreEqual(ItemKind.Box, coop.Item(1));
            Assert.AreEqual(1, coop.Mate(3));

            state.Match.SetSeat(2, 2, 0, RoomState.NoMate, ItemKind.Yarn);
            state.Match.SetSeat(3, 3, 0, RoomState.NoMate, ItemKind.Yarn);
            Assert.IsTrue(RoomPlans.CanPlan(state.Match), "2:2");
            Assert.IsTrue(RoomPlans.PlanOf(state.Match).IsValid(_menu.CourseCount, _menu.CatCount, _menu.LevelCount, _furs.Count));
            Assert.IsFalse(RoomPlans.CanPlan(null));

            state.Match.SetSeat(1, RoomState.NoPeer, 0, 1, ItemKind.None);
            state.Match.SetSeat(3, RoomState.NoPeer, 0, 2, ItemKind.None);
            state.Match.SetRunner(0, 0);
            state.Match.SetRunner(1, 2);
            Assert.IsTrue(RoomPlans.CanPlan(state.Match), "1:1");
            OnlinePlan plan = RoomPlans.PlanOf(state.Match);
            Assert.AreEqual(0, plan.Owner(0));
            Assert.AreEqual(2, plan.Owner(2));
            Assert.AreEqual(1, plan.Mate(1));
            Assert.AreEqual(2, plan.Mate(3));

            // 사람이 없는 조건은 차리지 않는다
            state.Match.SetSeat(0, RoomState.NoPeer, 0, 0, ItemKind.None);
            state.Match.SetSeat(2, RoomState.NoPeer, 0, 3, ItemKind.None);
            Assert.IsFalse(RoomPlans.CanPlan(state.Match));
            Assert.Throws<InvalidOperationException>(() => RoomPlans.PlanOf(state.Match));
        }

        private RoomSetup Setup()
        {
            // 마흔 판을 사람보다 훨씬 빠르게 돈다: 너무 잦은 청을 가리는 문은 열어 둔다
            return new RoomSetup(RoomPlans.LimitsOf(_menu, _furs, ItemKind.Yarn), new RoomIdentity(1u, 2u, 3)) { Seed = 99u, AskBurst = 1000 };
        }
    }
}
