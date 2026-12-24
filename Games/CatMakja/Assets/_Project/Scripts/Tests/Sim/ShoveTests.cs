using NUnit.Framework;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Tests.Sim
{
    /// <summary>밀치기와 모아 치기, 쿨다운, 받아치기, 맞부딪침 (허브 §4.4).</summary>
    public sealed class ShoveTests
    {
        private const int Runner = World.RunnerIndex;
        private const int Blocker = 1;
        private const int Mate = 2;
        private const float Tolerance = 1e-4f;

        [Test]
        public void Shove_EnemyInReach_LaunchesTargetAndStartsCooldown()
        {
            var bed = new SimBed(SimBed.OpenCourse());
            bed.BeginRun(1);
            bed.Place(Runner, 0f, 10f);
            bed.Place(Blocker, 0f, 12f);

            bed.Tap(Blocker, 0f, -1f);
            bed.StepSeconds(0.5f);

            SimEvent hit = bed.First(SimEventType.Hit);
            Assert.AreEqual(Blocker, hit.Actor);
            Assert.AreEqual(Runner, hit.Target);
            Assert.AreEqual(1f, hit.Value, Tolerance, "보통 밀치기의 힘은 1 이다");
            Assert.Less(bed.Runner.Y, 10f, "깃발 고양이가 뒤로 밀려났다");
            Assert.AreEqual(1, bed.World.Grit, "막히면 근성 한 칸이 찬다");
            Assert.Greater(bed.Cat(Blocker).Cooldown, 0f);
        }

        [Test]
        public void CanStartShove_SaysExactlyWhenAPressWouldStartOne()
        {
            // 온라인의 화면은 누른 프레임에 시동을 미리 보인다 (M2 S4b). 미리 보인 것이 진짜와 어긋나지 않으려면 이 물음이 세계의 규칙과 한 벌이어야 한다.
            var bed = new SimBed(SimBed.OpenCourse());
            bed.Begin(1);
            int starts = 0;
            int refusals = 0;

            // 준비 구간부터: 누르고 쥐었다 떼기를 여러 길이로 되풀이한다 (시동, 모으기, 돌진, 헛침, 쿨다운을 다 지난다)
            for (int tick = 0; tick < 900; tick++)
            {
                bool isPressing = tick % 37 < 1 + tick / 37 % 9 * 3;
                for (int cat = 0; cat <= Blocker; cat++)
                {
                    bed.SetInput(cat, 0f, cat == Runner ? 1f : 0f, isPressing);
                }

                bool runnerCan = bed.World.CanStartShove(Runner);
                bool blockerCan = bed.World.CanStartShove(Blocker);
                int before = bed.Log.Count;
                bed.Step(1);

                bool runnerDid = false;
                bool blockerDid = false;
                for (int i = before; i < bed.Log.Count; i++)
                {
                    if (bed.Log[i].Type != SimEventType.ShoveStart) continue;
                    runnerDid |= bed.Log[i].Actor == Runner;
                    blockerDid |= bed.Log[i].Actor == Blocker;
                }

                Assert.AreEqual(isPressing && runnerCan, runnerDid, "깃발 고양이, 틱 " + tick);
                Assert.AreEqual(isPressing && blockerCan, blockerDid, "막는 고양이, 틱 " + tick);
                if (blockerDid) starts++;
                if (isPressing && !blockerCan) refusals++;
                if (bed.World.Phase == TurnPhase.Done) break;
            }

            Assert.Greater(starts, 5, "전제: 시동이 여러 번 걸렸다");
            Assert.Greater(refusals, 50, "전제: 설 수 없는 때의 누름도 여러 번 있었다");
        }

        [Test]
        public void Shove_Teammate_PassesThroughWithoutHit()
        {
            var bed = new SimBed(SimBed.OpenCourse());
            bed.BeginRun(2);
            bed.Place(Runner, 0f, 40f);
            bed.Place(Blocker, 0f, 10f);
            bed.Place(Mate, 0f, 8.5f);

            bed.Tap(Blocker, 0f, -1f);
            bed.StepSeconds(0.7f);

            Assert.AreEqual(0, bed.Count(SimEventType.Hit), "같은 편은 밀리지 않는다");
            Assert.AreEqual(1, bed.Count(SimEventType.Whiff));
            Assert.AreEqual(CatState.Free, bed.Cat(Mate).State);
        }

        [Test]
        public void Shove_HeldThroughCooldown_FiresAgainOnlyWhenReady()
        {
            var bed = new SimBed(SimBed.OpenCourse());
            bed.BeginRun(1);
            bed.Place(Runner, 0f, 40f);
            bed.Place(Blocker, 0f, 10f);

            bed.Tap(Blocker, 0f, -1f);
            bed.Step(5);
            bed.SetInput(Blocker, 0f, 0f, true);
            bed.StepSeconds(bed.Tuning.ShoveCooldown - 0.25f);
            Assert.AreEqual(1, bed.Count(SimEventType.ShoveStart), "쿨다운 동안은 다시 나가지 않는다");

            bed.StepSeconds(0.5f);
            Assert.AreEqual(2, bed.Count(SimEventType.ShoveStart), "누르고 있으면 쿨다운이 끝나는 대로 나간다");
        }

        [Test]
        public void Charge_HeldToMax_FiresAloneWithMaxPower()
        {
            var bed = new SimBed(SimBed.OpenCourse());
            bed.BeginRun(1);
            bed.Place(Runner, 0f, 10f);
            bed.Place(Blocker, 0f, 12.5f);

            bed.SetInput(Blocker, 0f, 0f, true);
            bed.StepSeconds(bed.Tuning.ShoveWindup + bed.Tuning.ChargeMaxHold + bed.Tuning.ChargeLungeTime + 0.2f);

            SimEvent lunge = bed.First(SimEventType.LungeStart);
            Assert.IsTrue(SimBed.Has(lunge, SimEvent.FlagCharged));
            Assert.AreEqual(bed.Tuning.ChargePowerMax, lunge.Value, Tolerance);
            SimEvent hit = bed.First(SimEventType.Hit);
            Assert.IsTrue(SimBed.Has(hit, SimEvent.FlagCharged));
            Assert.AreEqual(bed.Tuning.ChargePowerMax, hit.Value, Tolerance);
        }

        [Test]
        public void Charge_ReleasedBeforeMinHold_IsPlainShove()
        {
            var bed = new SimBed(SimBed.OpenCourse());
            bed.BeginRun(1);
            bed.Place(Runner, 0f, 40f);
            bed.Place(Blocker, 0f, 10f);

            bed.SetInput(Blocker, 0f, 0f, true);
            bed.StepSeconds(bed.Tuning.ChargeMinHold - 0.1f);
            bed.ClearInput(Blocker);
            bed.Step(2);

            SimEvent lunge = bed.First(SimEventType.LungeStart);
            Assert.IsFalse(SimBed.Has(lunge, SimEvent.FlagCharged));
            Assert.AreEqual(1f, lunge.Value, Tolerance);
        }

        [Test]
        public void Shove_TargetRecovering_CountersWithScaledPower()
        {
            var bed = new SimBed(SimBed.OpenCourse());
            bed.BeginRun(1);
            bed.Place(Runner, 0f, 10f);
            bed.Place(Blocker, 0f, 12f);
            bed.Runner.State = CatState.Recover;
            bed.Runner.StateTicks = SimTuning.TicksPerSecond;

            bed.Tap(Blocker, 0f, -1f);
            bed.StepSeconds(0.5f);

            SimEvent hit = bed.First(SimEventType.Hit);
            Assert.IsTrue(SimBed.Has(hit, SimEvent.FlagCounter));
            Assert.AreEqual(bed.Tuning.CounterScale, hit.Value, Tolerance);
        }

        [Test]
        public void Charge_TargetRecovering_CounterCappedAtChargeMax()
        {
            var bed = new SimBed(SimBed.OpenCourse());
            bed.BeginRun(1);
            bed.Place(Runner, 0f, 10f);
            bed.Place(Blocker, 0f, 12.5f);
            bed.Runner.State = CatState.Recover;
            bed.Runner.StateTicks = SimTuning.TicksPerSecond * 3;

            bed.SetInput(Blocker, 0f, 0f, true);
            bed.StepSeconds(bed.Tuning.ShoveWindup + bed.Tuning.ChargeMaxHold + bed.Tuning.ChargeLungeTime + 0.2f);

            SimEvent hit = bed.First(SimEventType.Hit);
            Assert.IsTrue(SimBed.Has(hit, SimEvent.FlagCounter));
            Assert.IsTrue(SimBed.Has(hit, SimEvent.FlagCharged));
            Assert.AreEqual(bed.Tuning.ChargePowerMax, hit.Value, Tolerance, "받아치기와 모아 치기가 겹쳐도 가장 센 힘을 넘지 않는다");
        }

        [Test]
        public void Shove_HeadOnLunges_ClashAndBothBounce()
        {
            var bed = new SimBed(SimBed.OpenCourse());
            bed.BeginRun(1);
            bed.Place(Runner, 0f, 10f);
            bed.Place(Blocker, 0f, 12.6f);

            bed.SetInput(Runner, 0f, 1f, true);
            bed.Tap(Blocker, 0f, -1f);
            bed.ClearInput(Runner);
            bed.StepSeconds(0.3f);

            Assert.AreEqual(1, bed.Count(SimEventType.Clash));
            Assert.AreEqual(0, bed.Count(SimEventType.Hit), "맞부딪치면 어느 쪽도 맞은 것이 아니다");
            Assert.Less(bed.Runner.Vy, 0f, "깃발 고양이가 뒤로 튕긴다");
            Assert.Greater(bed.Cat(Blocker).Vy, 0f, "막는 고양이도 제 뒤로 튕긴다");
        }

        [Test]
        public void Shove_FromBehindRunner_FlagsOwnGoal()
        {
            var bed = new SimBed(SimBed.OpenCourse());
            bed.BeginRun(1);
            bed.Place(Runner, 0f, 10f);
            bed.Place(Blocker, 0f, 8f);

            bed.Tap(Blocker, 0f, 1f);
            bed.StepSeconds(0.5f);

            SimEvent hit = bed.First(SimEventType.Hit);
            Assert.IsTrue(SimBed.Has(hit, SimEvent.FlagOwnGoal), "결승선 쪽으로 밀면 자책이다");
            Assert.Greater(bed.Runner.Y, 10f);
        }

        [Test]
        public void Shove_HeavierTarget_FliesSlower()
        {
            var light = new SimBed(SimBed.OpenCourse());
            float lightSpeed = LaunchSpeedOf(light, 1f);
            var heavy = new SimBed(SimBed.OpenCourse());
            float heavySpeed = LaunchSpeedOf(heavy, 1.3f);

            Assert.AreEqual(lightSpeed / 1.3f, heavySpeed, 1e-3f, "날아가는 속도는 몸무게에 반비례한다");
        }

        private static float LaunchSpeedOf(SimBed bed, float weight)
        {
            // 깃발 고양이가 막는 고양이를 민다: 근성이 끼지 않는다
            bed.BeginRun(1);
            bed.Place(Runner, 0f, 10f);
            bed.Place(Blocker, 0f, 12f);
            float before = bed.Cat(Blocker).Spec.Weight;
            bed.Cat(Blocker).Spec = new CatSpec { Name = "Test", Weight = weight, SpeedScale = 1f };
            bed.Tap(Runner, 0f, 1f);
            float speed = 0f;
            for (int i = 0; i < SimTuning.TicksPerSecond / 2; i++)
            {
                bed.Step(1);
                if (bed.Count(SimEventType.Hit) > 0)
                {
                    speed = bed.Cat(Blocker).Vy;
                    break;
                }
            }

            Assert.AreEqual(1f, before, Tolerance, "전제: 시험 판의 고양이는 보통 체급이다");
            Assert.Greater(speed, 0f, "막는 고양이가 맞지 않았다");
            return speed;
        }
    }
}
