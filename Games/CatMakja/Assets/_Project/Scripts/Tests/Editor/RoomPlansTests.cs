using System;
using System.Collections.Generic;
using NUnit.Framework;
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
                Assert.AreEqual(_furs.Count - 1, plan.Fur(plan.TeamOf(guestLink.LocalId)));
                Assert.AreEqual(freeMate, plan.Mate(plan.TeamOf(hostLink.LocalId)));
                Assert.AreEqual(ItemKind.Yarn, plan.Item(0));
                Assert.IsFalse(lastTurns.Contains(plan.TurnOf(0)) || lastTurns.Contains(plan.TurnOf(1)), "경기 " + n + " 의 턴 번호가 앞 판과 겹친다");
                lastTurns.Clear();
                lastTurns.Add(plan.TurnOf(0));
                lastTurns.Add(plan.TurnOf(1));
                courses.Add(plan.Course);

                Assert.AreEqual(RoomAnswer.Ok, host.EndMatch());
                Assert.AreEqual(RoomAnswer.Ok, host.AskVote(RoomVote.Again));
                Run(() => guest.State.Phase == RoomPhase.Result, "결과");
                Assert.AreEqual(RoomAnswer.Sent, guest.AskVote(RoomVote.Again));
                Run(() => guestPlans.Count == n + 2, "한 판 더");
            }

            Assert.AreEqual(4, courses.Count, "마흔 판에 네 맵이 다 나온다");
        }

        [Test]
        public void PlanOf_RefusesShapesTheDirectorCannotSet()
        {
            // 2:2 와 협동은 방의 규칙이 시작을 막는다. 그 문을 지나쳐 온 조건이 있어도 차림은 만들지 않는다 (S7 이 둘을 함께 넓힌다).
            var state = new RoomState();
            state.Match.SetSeat(0, 0, 0, RoomState.NoMate, ItemKind.Yarn);
            state.Match.SetSeat(1, 1, 0, RoomState.NoMate, ItemKind.Yarn);
            state.Match.SetSeat(2, RoomState.NoPeer, 0, 0, ItemKind.None);
            state.Match.SetSeat(3, RoomState.NoPeer, 0, 1, ItemKind.None);
            Assert.IsFalse(RoomPlans.CanPlan(state.Match), "한 팀에 사람 둘 (협동)");
            Assert.Throws<InvalidOperationException>(() => RoomPlans.PlanOf(state.Match));

            state.Match.SetSeat(2, 2, 0, RoomState.NoMate, ItemKind.Yarn);
            state.Match.SetSeat(3, 3, 0, RoomState.NoMate, ItemKind.Yarn);
            Assert.IsFalse(RoomPlans.CanPlan(state.Match), "2:2");
            Assert.IsFalse(RoomPlans.CanPlan(null));

            state.Match.SetSeat(1, RoomState.NoPeer, 0, 1, ItemKind.None);
            state.Match.SetSeat(3, RoomState.NoPeer, 0, 2, ItemKind.None);
            Assert.IsTrue(RoomPlans.CanPlan(state.Match), "1:1");
            OnlinePlan plan = RoomPlans.PlanOf(state.Match);
            Assert.AreEqual(0, plan.Owner(0));
            Assert.AreEqual(2, plan.Owner(1));
            Assert.AreEqual(1, plan.Mate(0));
            Assert.AreEqual(2, plan.Mate(1));
        }

        private RoomSetup Setup()
        {
            return new RoomSetup(RoomPlans.LimitsOf(_menu, _furs, ItemKind.Yarn), new RoomIdentity(1u, 2u, 3)) { Seed = 99u };
        }
    }
}
