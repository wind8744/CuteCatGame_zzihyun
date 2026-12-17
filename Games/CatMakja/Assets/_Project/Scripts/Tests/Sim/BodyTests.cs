using NUnit.Framework;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Tests.Sim
{
    /// <summary>날아가는 몸: 벽에 튕김, 볼링, 상자 더미, 그리고 감시 장치 "집사의 손" (허브 §4.4, §9, §10.3).</summary>
    public sealed class BodyTests
    {
        private const int Runner = World.RunnerIndex;
        private const int Blocker = 1;
        private const int Mate = 2;
        private const float ThrowSpeed = 9f;

        [Test]
        public void Wall_FlyingCatHitsSideWall_BouncesBack()
        {
            var bed = new SimBed(SimBed.OpenCourse());
            bed.BeginRun(1);
            bed.Place(Runner, 0f, 40f);
            bed.Throw(Blocker, 2.5f, 10f, ThrowSpeed, 0f);

            bed.StepSeconds(0.2f);

            Assert.AreEqual(1, bed.Count(SimEventType.WallBounce));
            Assert.AreEqual(-ThrowSpeed * bed.Tuning.WallBounce, bed.Cat(Blocker).Vx, 1e-3f, "벽에서 반대로 튕기며 느려진다");
            float edge = bed.World.Course.Width * 0.5f - bed.Tuning.CatRadius;
            Assert.LessOrEqual(bed.Cat(Blocker).X, edge);
        }

        [Test]
        public void Wall_WalkingCat_StaysInsideAlley()
        {
            var bed = new SimBed(SimBed.OpenCourse());
            bed.BeginRun(0);
            bed.Place(Runner, 0f, 10f);
            bed.SetInput(Runner, 1f, 0f, false);

            bed.StepSeconds(2f);

            float edge = bed.World.Course.Width * 0.5f - bed.Tuning.CatRadius;
            Assert.AreEqual(edge, bed.Runner.X, 1e-4f);
            Assert.AreEqual(0, bed.Count(SimEventType.WallBounce), "걸어서 닿은 벽은 튕기지 않는다");
        }

        [Test]
        public void Choke_WalkingIntoPillar_Blocked_ThroughGap_Passes()
        {
            var bed = new SimBed(SimBed.OneChokeCourse());
            bed.BeginRun(0);
            bed.Place(Runner, 2.5f, SimBed.ChokeY - 3f);
            bed.SetInput(Runner, 0f, 1f, false);
            bed.StepSeconds(2f);
            float wallBottom = SimBed.ChokeY - bed.World.Course.ChokeThickness * 0.5f;
            Assert.LessOrEqual(bed.Runner.Y, wallBottom - bed.Tuning.CatRadius + 1e-3f, "기둥은 걸어서 지나지 못한다");

            bed.Place(Runner, 0f, SimBed.ChokeY - 3f);
            bed.StepSeconds(2f);
            Assert.Greater(bed.Runner.Y, SimBed.ChokeY + 1f, "틈으로는 지난다");
        }

        [Test]
        public void Bowl_FlyingCatHitsStandingCat_KnocksItOnEvenOnSameTeam()
        {
            var bed = new SimBed(SimBed.OpenCourse());
            bed.BeginRun(2);
            bed.Place(Runner, 0f, 40f);
            bed.Place(Mate, 0f, 12f);
            bed.Throw(Blocker, 0f, 10f, 0f, ThrowSpeed);

            bed.StepSeconds(0.3f);

            SimEvent bowl = bed.First(SimEventType.Bowl);
            Assert.AreEqual(Blocker, bowl.Actor);
            Assert.AreEqual(Mate, bowl.Target);
            Assert.Greater(bed.Cat(Mate).Y, 12f, "맞은 고양이가 같은 쪽으로 날아간다");
            Assert.Less(bed.Cat(Blocker).Vy, ThrowSpeed, "날아온 몸은 힘을 잃는다");
        }

        [Test]
        public void Bowl_SlowRollingCat_DoesNotKnock()
        {
            var bed = new SimBed(SimBed.OpenCourse());
            bed.BeginRun(2);
            bed.Place(Runner, 0f, 40f);
            bed.Place(Mate, 0f, 11.2f);
            bed.Throw(Blocker, 0f, 10f, 0f, bed.Tuning.BowlMinSpeed - 1f);

            bed.StepSeconds(0.5f);

            Assert.AreEqual(0, bed.Count(SimEventType.Bowl));
        }

        [Test]
        public void BoxStack_SecondHeavyHit_CollapsesIntoNewGap()
        {
            var bed = new SimBed(SimBed.OneChokeCourse());
            bed.BeginRun(1);
            bed.Place(Runner, 0f, 5f);
            Assert.AreEqual(1, bed.World.GapCount(0), "전제: 틈은 하나다");

            bed.Throw(Blocker, SimBed.BoxX, SimBed.ChokeY - 1.5f, 0f, ThrowSpeed);
            bed.StepSeconds(bed.Tuning.BoxHitGap + 0.2f);
            Assert.AreEqual(1, bed.Count(SimEventType.BoxTilt), "첫 번째는 기운다");
            Assert.IsFalse(bed.First(SimEventType.BoxTilt).HasCatTarget, "상자 더미의 Target 은 길목 번호지 고양이가 아니다");
            Assert.IsFalse(bed.World.BoxCollapsed(0));

            bed.Throw(Blocker, SimBed.BoxX, SimBed.ChokeY - 1.5f, 0f, ThrowSpeed);
            bed.StepSeconds(0.5f);
            Assert.AreEqual(1, bed.Count(SimEventType.BoxCollapse), "두 번째에 무너진다");
            Assert.IsTrue(bed.World.BoxCollapsed(0));
            Assert.AreEqual(2, bed.World.GapCount(0), "무너진 자리가 새 틈이 된다");

            bed.Place(Blocker, 3f, 60f);
            bed.Place(Runner, SimBed.BoxX, SimBed.ChokeY - 3f);
            bed.SetInput(Runner, 0f, 1f, false);
            bed.StepSeconds(2f);
            Assert.Greater(bed.Runner.Y, SimBed.ChokeY + 1f, "새 틈으로 지난다");
        }

        [Test]
        public void BoxStack_WalkingCat_DoesNotTiltIt()
        {
            var bed = new SimBed(SimBed.OneChokeCourse());
            bed.BeginRun(0);
            bed.Place(Runner, SimBed.BoxX, SimBed.ChokeY - 2f);
            bed.SetInput(Runner, 0f, 1f, false);

            bed.StepSeconds(2f);

            Assert.AreEqual(0, bed.World.BoxHits(0));
            Assert.Less(bed.Runner.Y, SimBed.ChokeY);
        }

        [Test]
        public void Watchdog_BlockerStandingInGapWhileRunnerStalls_IsCarriedAside()
        {
            var bed = new SimBed(SimBed.OneChokeCourse());
            bed.BeginRun(1);
            bed.Place(Runner, 0f, SimBed.ChokeY - 2.5f);
            bed.Place(Blocker, 0f, SimBed.ChokeY - 1f);

            bed.StepSeconds(bed.Tuning.WatchdogSeconds - 0.2f);
            Assert.AreEqual(0, bed.World.WatchdogCount);
            bed.StepSeconds(0.3f);

            Assert.AreEqual(1, bed.World.WatchdogCount, "새 거리가 오래 없으면 손이 틈에 선 고양이를 든다");
            SimEvent carried = bed.First(SimEventType.Watchdog);
            Assert.AreEqual(Blocker, carried.Actor);
            GapData gap = bed.World.GetGap(0, 0);
            float x = bed.Cat(Blocker).X;
            Assert.IsTrue(x < gap.Left || x > gap.Right, "틈 밖에 내려놓는다");
        }

        [Test]
        public void Watchdog_NoBlockerInGap_DoesNothing()
        {
            var bed = new SimBed(SimBed.OneChokeCourse());
            bed.BeginRun(1);
            bed.Place(Runner, 0f, SimBed.ChokeY - 2.5f);
            bed.Place(Blocker, 2.8f, SimBed.ChokeY - 1f);

            bed.StepSeconds(bed.Tuning.WatchdogSeconds + 0.5f);

            Assert.AreEqual(0, bed.World.WatchdogCount, "들 고양이가 없으면 손은 오지 않는다");
            Assert.AreEqual(0, bed.Count(SimEventType.Watchdog));
        }

        [Test]
        public void Watchdog_RunnerMakingProgress_NeverComes()
        {
            var bed = new SimBed(SimBed.OpenCourse());
            bed.BeginRun(0);
            bed.SetInput(Runner, 0f, 1f, false);

            bed.StepSeconds(10f);

            Assert.AreEqual(0f, bed.World.MaxStallSeconds, 0.5f);
        }
    }
}
