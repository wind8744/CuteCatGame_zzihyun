using NUnit.Framework;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Tests.Sim
{
    /// <summary>근성과 털 세우기, 길목에 묶였을 때의 한 칸, 추격 본능 (허브 §4.5).</summary>
    public sealed class GritTests
    {
        private const int Runner = World.RunnerIndex;
        private const int Blocker = 1;
        private const float Tolerance = 1e-3f;

        [Test]
        public void Grit_SecondHit_LaunchesSlowerByStackScale()
        {
            var bed = new SimBed(SimBed.OpenCourse());
            bed.BeginRun(1);

            float first = HitRunner(bed);
            float second = HitRunner(bed);

            Assert.AreEqual(first / (1f + bed.Tuning.GritPerStack), second, Tolerance, "근성 한 칸마다 덜 밀린다");
            Assert.AreEqual(2, bed.World.Grit);
        }

        [Test]
        public void Grit_Full_ArmorBouncesShoverThenSettlesToTwo()
        {
            var bed = new SimBed(SimBed.OpenCourse());
            bed.BeginRun(1);
            for (int i = 0; i < bed.Tuning.GritMax; i++)
            {
                HitRunner(bed);
            }

            Assert.IsTrue(bed.World.ArmorActive, "칸이 다 차면 털이 선다");
            Assert.AreEqual(1, bed.Count(SimEventType.ArmorOn));

            int hits = bed.Count(SimEventType.Hit);
            bed.Place(Runner, 0f, 10f);
            bed.Place(Blocker, 0f, 12f);
            bed.Tap(Blocker, 0f, -1f);
            bed.StepSeconds(0.3f);

            Assert.AreEqual(1, bed.Count(SimEventType.ArmorBounce));
            Assert.AreEqual(hits, bed.Count(SimEventType.Hit), "털이 선 동안은 맞지 않는다");
            Assert.AreEqual(CatState.Free, bed.Runner.State);
            Assert.AreEqual(10f, bed.Runner.Y, Tolerance, "깃발 고양이는 밀리지 않는다");
            Assert.Greater(bed.Cat(Blocker).Vy, 0f, "밀친 쪽이 튕겨 나간다");

            bed.StepSeconds(bed.Tuning.ArmorSeconds);
            Assert.IsFalse(bed.World.ArmorActive);
            Assert.AreEqual(bed.Tuning.GritAfterArmor, bed.World.Grit, "털이 가라앉으면 두 칸으로 돌아간다");
        }

        [Test]
        public void Grit_RunnerHeldNearChoke_GainsStackEveryStuckSeconds()
        {
            var bed = new SimBed(SimBed.OneChokeCourse());
            bed.BeginRun(0);
            bed.Place(Runner, 0f, SimBed.ChokeY - bed.Tuning.StuckZone + 1f);

            bed.StepSeconds(bed.Tuning.StuckSeconds - 0.1f);
            Assert.AreEqual(0, bed.World.Grit);
            bed.StepSeconds(0.2f);

            Assert.AreEqual(1, bed.World.Grit, "길목 앞에 묶여 있으면 맞지 않아도 한 칸이 찬다");
            Assert.IsTrue(SimBed.Has(bed.First(SimEventType.GritGain), SimEvent.FlagStuck));
        }

        [Test]
        public void Grit_RunnerFarFromChoke_DoesNotGain()
        {
            var bed = new SimBed(SimBed.OneChokeCourse());
            bed.BeginRun(0);
            bed.Place(Runner, 0f, SimBed.ChokeY - bed.Tuning.StuckZone - 2f);

            bed.StepSeconds(bed.Tuning.StuckSeconds * 2f);

            Assert.AreEqual(0, bed.World.Grit);
        }

        [Test]
        public void Grit_ChokePassed_ResetsStacks()
        {
            var bed = new SimBed(SimBed.OneChokeCourse());
            bed.BeginRun(0);
            bed.Place(Runner, 0f, SimBed.ChokeY - 2f);
            bed.StepSeconds(bed.Tuning.StuckSeconds + 0.1f);
            Assert.AreEqual(1, bed.World.Grit, "전제: 한 칸이 찼다");

            bed.SetInput(Runner, 0f, 1f, false);
            bed.StepSeconds(1.5f);

            Assert.AreEqual(1, bed.World.ChokesPassed);
            Assert.AreEqual(1, bed.Count(SimEventType.ChokePassed));
            Assert.AreEqual(0, bed.World.Grit, "길목을 지나면 근성이 비워진다");
        }

        [Test]
        public void Chase_BlockerBehindRunner_WalksFaster()
        {
            var bed = new SimBed(SimBed.OpenCourse());
            bed.BeginRun(1);
            bed.Place(Runner, 0f, 30f);
            bed.Place(Blocker, 2f, 10f);

            bed.SetInput(Blocker, 0f, 1f, false);
            bed.StepSeconds(1f);

            Assert.IsTrue(bed.Cat(Blocker).Chasing);
            Assert.AreEqual(10f + bed.Tuning.WalkSpeed * bed.Tuning.ChaseScale, bed.Cat(Blocker).Y, 0.05f, "깃발 고양이 뒤에서는 빨라진다");
        }

        [Test]
        public void Chase_BlockerAheadOfRunner_WalksAtNormalSpeed()
        {
            var bed = new SimBed(SimBed.OpenCourse());
            bed.BeginRun(1);
            bed.Place(Runner, 0f, 10f);
            bed.Place(Blocker, 2f, 30f);

            bed.SetInput(Blocker, 0f, 1f, false);
            bed.StepSeconds(1f);

            Assert.IsFalse(bed.Cat(Blocker).Chasing);
            Assert.AreEqual(30f + bed.Tuning.WalkSpeed, bed.Cat(Blocker).Y, 0.05f);
        }

        // 막는 고양이가 깃발 고양이를 한 번 밀친다. 맞는 순간 깃발 고양이가 날아가는 속도를 돌려준다.
        private static float HitRunner(SimBed bed)
        {
            bed.Place(Runner, 0f, 10f);
            bed.Place(Blocker, 0f, 12f);
            int before = bed.Count(SimEventType.Hit);
            bed.Tap(Blocker, 0f, -1f);
            float speed = 0f;
            for (int i = 0; i < SimTuning.TicksPerSecond; i++)
            {
                bed.Step(1);
                if (speed == 0f && bed.Count(SimEventType.Hit) > before)
                {
                    speed = -bed.Runner.Vy;
                }
            }

            Assert.Greater(speed, 0f, "깃발 고양이가 맞지 않았다");
            return speed;
        }
    }
}
