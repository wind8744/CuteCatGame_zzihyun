using System;
using System.Collections.Generic;
using NUnit.Framework;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Tests.Sim
{
    /// <summary>맵의 장치: 예고가 먼저 오고, 누구의 편도 아니고, 이용하거나 피할 수 있다 (허브 §4.4, §9). 자리는 게임의 코스 A 그대로다.</summary>
    public sealed class HazardTests
    {
        private const int Runner = World.RunnerIndex;
        private const int Blocker = 1;
        private const float Tolerance = 1e-3f;

        // 옥상 A: 오른쪽 18–24 에 난간이 없고, y = 24 의 다리는 가운데다. 바람은 26–36 을 왼쪽으로 분다.
        private const float OpenY = 21f;
        private const float GapY = 24f;
        private const float WindY = 30f;

        // 시장 A: 장화 0 이 y = 25.6 을 오른쪽으로 지나고, 오른쪽 31–38.5 가 젖었다
        private const float BootY = 25.6f;
        private const float WetX = 2f;
        private const float WetY = 37.2f;

        // ---- 떨어짐 ----

        [Test]
        public void Edge_WalkingOut_StopsAtTheEdge()
        {
            SimBed bed = On("RooftopA", 1);
            bed.Place(Runner, 0f, OpenY);
            bed.SetInput(Runner, 1f, 0f, false);
            bed.StepSeconds(1.5f);

            Assert.AreEqual(0, bed.Count(SimEventType.Fall), "걷는 발은 가장자리에서 멈춘다");
            Assert.AreEqual(Half(bed) - bed.Tuning.CatRadius, bed.Runner.X, Tolerance);
        }

        [TestCase(Runner)]
        [TestCase(Blocker)]
        public void Edge_ShovedOut_FallsAndComesBackUnhurtToASafePlace(int cat)
        {
            SimBed bed = On("RooftopA", 1);
            bed.Throw(cat, 2.8f, OpenY, 8f, 0f);
            bed.StepSeconds(0.3f);

            Assert.AreEqual(1, bed.Count(SimEventType.Fall));
            Assert.AreEqual(CatState.Fall, bed.Cat(cat).State);

            float away = cat == Runner ? bed.Hazards.FallRunnerSeconds : bed.Hazards.FallBlockerSeconds;
            bed.StepSeconds(away);
            Assert.AreEqual(CatState.Free, bed.Cat(cat).State, "떨어져도 다시 뛴다");
            Assert.AreEqual(1, bed.Count(SimEventType.FallReturn));
            Assert.IsFalse(bed.World.IsVoid(bed.Cat(cat).X, bed.Cat(cat).Y));
            Assert.Less(bed.Cat(cat).X, Half(bed) - bed.Tuning.CatRadius, "가장자리 안쪽이다");
            Assert.Greater(bed.Cat(cat).Immune, 0f, "돌아오자마자 또 밀리지 않는다");
        }

        [Test]
        public void Edge_ShovedWhereThereIsARailing_BouncesBack()
        {
            SimBed bed = On("RooftopA", 1);
            bed.Throw(Runner, -2.8f, OpenY, -8f, 0f);
            bed.StepSeconds(0.5f);

            Assert.AreEqual(0, bed.Count(SimEventType.Fall));
            Assert.AreEqual(1, bed.Count(SimEventType.WallBounce));
        }

        [Test]
        public void Fall_Runner_GainsGritLikeBeingShoved()
        {
            SimBed bed = On("RooftopA", 1);
            bed.Throw(Runner, 2.8f, OpenY, 8f, 0f);
            bed.StepSeconds(0.3f);

            Assert.AreEqual(1, bed.World.Grit);
        }

        [TestCase(Runner, -1)]
        [TestCase(Blocker, 1)]
        public void RoofGap_RollingIn_ComesBackWithoutGainingGround(int cat, int side)
        {
            SimBed bed = On("RooftopA", 1);
            bed.Place(cat, 2.6f, GapY - side);
            bed.Cat(cat).State = CatState.Roll;
            bed.Cat(cat).Vy = side * 6f;
            bed.StepSeconds(0.3f);
            Assert.AreEqual(1, bed.Count(SimEventType.Fall));

            bed.StepSeconds(bed.Hazards.FallBlockerSeconds);
            Assert.Greater((bed.Cat(cat).Y - GapY) * side, bed.World.Course.ChokeThickness * 0.5f, "깃발은 아래 지붕, 막는 쪽은 위 지붕이다");
        }

        [Test]
        public void RoofGap_Bridge_CarriesAWalkerAndTheEdgeStopsTheRest()
        {
            SimBed bed = On("RooftopA", 1);
            bed.Place(Runner, 0f, GapY - 2f);
            bed.Place(Blocker, 2.6f, GapY + 2f);
            bed.SetInput(Runner, 0f, 1f, false);
            bed.SetInput(Blocker, 0f, -1f, false);
            bed.StepSeconds(1.5f);

            Assert.Greater(bed.Runner.Y, GapY + 1f, "다리를 건넌다");
            Assert.Greater(bed.Cat(Blocker).Y, GapY + bed.World.Course.ChokeThickness * 0.5f, "다리가 없으면 가장자리에서 멈춘다");
            Assert.AreEqual(0, bed.Count(SimEventType.Fall));
        }

        [Test]
        public void RoofGap_FlyingOver_LandsOnTheNextRoof()
        {
            SimBed bed = On("RooftopA", 1);
            bed.Throw(Runner, 2.6f, GapY - 1.2f, 0f, 9f);
            bed.Step(20);

            Assert.Greater(bed.Runner.Y, GapY + 1f);
            Assert.AreEqual(0, bed.Count(SimEventType.Fall));
        }

        // ---- 실외기 바람 ----

        [Test]
        public void Wind_Blow_ComesAfterItsWarning()
        {
            SimBed bed = On("RooftopA", 1);
            bed.Place(Runner, 0f, WindY);
            int warned = StepUntil(bed, SimEventType.WindWarn);
            Assert.AreEqual(HazardPhase.Warn, bed.World.GetWind(0, out _));
            int blew = StepUntil(bed, SimEventType.WindBlow);

            Assert.AreEqual(SimTuning.Ticks(bed.Hazards.WindWarnSeconds), blew);
            Assert.Greater(warned, 0);
            Assert.AreEqual(0f, bed.Runner.X, 0.1f, "예고하는 동안에는 밀지 않는다");
        }

        [Test]
        public void Wind_Blowing_DriftsBothTeamsAlikeAndOnlyInItsBand()
        {
            SimBed bed = On("RooftopA", 2);
            bed.Place(Runner, 1f, WindY);
            bed.Place(Blocker, 1f, WindY + 3f);
            bed.Place(2, 1f, 15f);
            StepUntil(bed, SimEventType.WindBlow);
            bed.Step(30);

            float drift = bed.Hazards.WindSpeed * 31f * SimTuning.Dt;
            Assert.AreEqual(1f - drift, bed.Runner.X, 0.01f);
            Assert.AreEqual(1f - drift, bed.Cat(Blocker).X, 0.01f, "누구의 편도 아니다");
            Assert.AreEqual(1f, bed.Cat(2).X, Tolerance, "바람이 없는 자리다");
        }

        [Test]
        public void Wind_WalkingAgainstIt_HoldsTheGround()
        {
            SimBed bed = On("RooftopA", 1);
            bed.Place(Runner, 0f, WindY);
            StepUntil(bed, SimEventType.WindBlow);
            bed.SetInput(Runner, 1f, 0f, false);
            bed.StepSeconds(bed.Hazards.WindBlowSeconds * 0.5f);

            Assert.Greater(bed.Runner.X, 0f, "마주 걸으면 이긴다");
        }

        [Test]
        public void Wind_Alone_NeverBlowsAStandingCatOffTheRoof()
        {
            SimBed bed = On("RooftopA", 1);
            bed.Place(Runner, -2.8f, WindY + 3f);
            Assert.IsTrue(bed.World.IsOpenEdge(-1, WindY + 3f), "전제: 난간이 없는 쪽으로 분다");
            StepUntil(bed, SimEventType.WindBlow);
            bed.StepSeconds(bed.Hazards.WindBlowSeconds);

            Assert.AreEqual(0, bed.Count(SimEventType.Fall));
        }

        // ---- 젖은 바닥 ----

        [Test]
        public void Wet_Rolling_GoesFartherThanOnDryFloor()
        {
            float wet = RollDistance(WetX);
            float dry = RollDistance(-WetX);

            Assert.Greater(wet, dry * 1.4f, "구르는 몸은 젖은 바닥에서 더 미끄러진다");
        }

        [Test]
        public void Wet_Walking_IsTheSameAsOnDryFloor()
        {
            SimBed bed = On("MarketA", 1);
            bed.Place(Runner, WetX, WetY - 1f);
            bed.Place(Blocker, -WetX, WetY - 1f);
            bed.SetInput(Runner, 0f, 1f, false);
            bed.SetInput(Blocker, 0f, 1f, false);
            bed.Step(20);

            Assert.IsTrue(bed.World.IsWet(WetX, WetY) && !bed.World.IsWet(-WetX, WetY));
            Assert.AreEqual(bed.Runner.Y / bed.Cat(Blocker).Y, 1f, 0.02f, "젖은 바닥은 걷는 길로는 손해가 없다");
        }

        // ---- 장화 ----

        [Test]
        public void Boot_Crossing_ComesAfterItsWarningAndBumpsWhoeverStandsInTheWay()
        {
            foreach (int cat in new[] { Runner, Blocker })
            {
                SimBed bed = On("MarketA", 1);
                bed.Place(cat, 0f, BootY);
                StepUntil(bed, SimEventType.BootWarn);
                int started = StepUntil(bed, SimEventType.BootStart);
                Assert.AreEqual(SimTuning.Ticks(bed.Hazards.BootWarnSeconds), started);
                Assert.AreEqual(0, bed.Count(SimEventType.HazardBump), "예고하는 동안에는 아직 안 온다");

                bed.StepSeconds(2f);
                SimEvent bump = bed.First(SimEventType.HazardBump);
                Assert.AreEqual(-1, bump.Actor);
                Assert.AreEqual(cat, bump.Target, "두 편 다 치인다");
                Assert.AreEqual((int)MoverKind.Boot, bump.Flags);
            }
        }

        [Test]
        public void Boot_SteppingAsideWhenWarned_IsNotHit()
        {
            SimBed bed = On("MarketA", 1);
            bed.Place(Runner, 0f, BootY);
            StepUntil(bed, SimEventType.BootWarn);
            bed.SetInput(Runner, 0f, 1f, false);
            bed.StepSeconds(bed.Hazards.BootWarnSeconds);
            bed.ClearInput(Runner);
            bed.StepSeconds(2.5f);

            Assert.AreEqual(0, bed.Count(SimEventType.HazardBump), "예고를 보고 비키면 맞지 않는다");
        }

        [Test]
        public void Boot_BothHalves_WalksAtTheSameTimes()
        {
            CollectionAssert.AreEqual(BootTimes(1), BootTimes(2));
        }

        // ---- 순찰 청소기 ----

        [Test]
        public void Patrol_StandingOnItsTrail_IsPushed_BesideIt_IsNot()
        {
            foreach (float aside in new[] { 0f, 1.6f })
            {
                SimBed bed = On("LivingA", 1);
                Mover patrol = Find(bed, MoverKind.Patrol);
                bed.Place(Runner, 1.6f - aside * 1.4f, 37.5f);
                for (int i = 0; i < 900 && patrol.Y < 38.9f; i++) bed.Step(1);

                Assert.AreEqual(aside > 0f ? 0 : 1, bed.Count(SimEventType.HazardBump));
            }
        }

        [Test]
        public void Patrol_AtTheEndOfItsTrail_StopsBeforeTurningBack()
        {
            SimBed bed = On("LivingA", 1);
            Mover patrol = Find(bed, MoverKind.Patrol);
            StepUntil(bed, SimEventType.PatrolTurn);
            float y = patrol.Y;
            bed.StepSeconds(bed.Hazards.PatrolTurnSeconds * 0.8f);
            Assert.AreEqual(0f, patrol.Speed, "돌아서는 동안이 예고다");
            Assert.AreEqual(y, patrol.Y, Tolerance);

            bed.StepSeconds(1f);
            Assert.AreNotEqual(y, patrol.Y);
        }

        [Test]
        public void Patrol_HitByARidingCat_ThrowsTheRiderOff()
        {
            SimBed bed = On("LivingA", 1);
            Mover patrol = Find(bed, MoverKind.Patrol);
            bed.Place(Runner, patrol.X, patrol.Y - 7f);
            bed.UseItem(Runner, ItemKind.Vacuum, 0f, 1f);
            bed.StepSeconds(bed.Items.VacuumMountSeconds);
            Assert.AreEqual(CatState.Ride, bed.Runner.State, "전제: 청소기에 탔다");
            bed.Place(Runner, patrol.X, patrol.Y - 2f);
            bed.Runner.State = CatState.Ride;
            bed.Runner.StateTicks = SimTuning.TicksPerSecond;
            bed.StepSeconds(0.6f);

            Assert.AreEqual(1, bed.Count(SimEventType.VacuumCrash));
        }

        // ---- 변형 규칙 ----

        [Test]
        public void Balloon_Launched_FliesFartherByItsScale()
        {
            float plain = ShovedDistance(null);
            float balloon = ShovedDistance("Balloon");

            Assert.Greater(balloon, plain * 1.3f);
            Assert.Less(balloon, plain * 1.9f);
        }

        [Test]
        public void Cucumbers_LieBetweenChokesAndLeaveTheMiddleFree()
        {
            SimBed bed = On("AlleyA", 1, "Cucumbers");
            MutatorData rule = bed.World.Mutator;
            int count = 0;
            for (int i = 0; i < World.MaxFieldItems; i++)
            {
                FieldItem item = bed.World.GetFieldItem(i);
                if (!item.Active) continue;
                count++;
                Assert.AreEqual(ItemKind.Cucumber, item.Kind);
                Assert.Greater(Math.Abs(item.X), bed.Items.CucumberRadius, "가운데로 지나가면 놀라지 않는다");
            }

            Assert.AreEqual((bed.World.ChokeCount - 1) * rule.CucumbersPerSection, count);

            FieldItem first = bed.Field(ItemKind.Cucumber);
            bed.Place(Blocker, first.X + 0.5f, first.Y + 0.5f);
            bed.Step(2);
            Assert.AreEqual(Blocker, bed.First(SimEventType.CucumberScare).Target, "밟으러 가면 누구든 놀란다");
        }

        [Test]
        public void ItemFeast_EveryFewSeconds_RefillsEveryone()
        {
            SimBed bed = On("AlleyA", 1, "ItemFeast");
            bed.World.GiveItem(Runner, ItemKind.Box, 2);
            bed.World.GiveItem(Blocker, ItemKind.Cucumber, 2);
            bed.Runner.ItemUses = 0;
            bed.Cat(Blocker).ItemUses = 1;
            bed.StepSeconds(bed.World.Mutator.ItemRefillSeconds - 0.1f);
            Assert.AreEqual(0, bed.Runner.ItemUses);

            bed.StepSeconds(0.2f);
            Assert.AreEqual(2, bed.Runner.ItemUses);
            Assert.AreEqual(2, bed.Cat(Blocker).ItemUses);
            Assert.AreEqual(2, bed.Count(SimEventType.ItemRefill));
        }

        [Test]
        public void GiantYarn_RollsDownOneLane_PushesWhoStaysAndSparesWhoStepsAside()
        {
            SimBed bed = On("AlleyA", 2, "GiantYarn");
            bed.StepSeconds(bed.World.Mutator.YarnEverySeconds);
            Mover yarn = Find(bed, MoverKind.GiantYarn);
            Assert.AreEqual(HazardPhase.Active, yarn.Phase);
            Assert.Greater(yarn.Y, bed.World.Course.Length, "결승선 너머에서 나온다: 닿기 전에 보인다");

            // 첫 털실은 가운데로 온다
            bed.Place(Runner, 0f, 54f);
            bed.Place(Blocker, 2.6f, 54f);
            bed.StepSeconds(4.5f);
            Assert.AreEqual(1, bed.Count(SimEventType.HazardBump));
            Assert.AreEqual(Runner, bed.First(SimEventType.HazardBump).Target);
        }

        [Test]
        public void Mutator_NextTurnWithoutIt_LeavesNothingBehind()
        {
            SimBed bed = On("AlleyA", 1, "Cucumbers");
            bed.BeginRun(1);

            Assert.IsNull(bed.World.Mutator);
            Assert.IsNull(bed.Field(ItemKind.Cucumber));
        }

        private static SimBed On(string course, int blockers, string mutator = null)
        {
            SimConfig config = SimBed.LoadConfig();
            var bed = new SimBed(config.FindCourse(course));
            bed.BeginRun(blockers, mutator == null ? null : config.FindMutator(mutator));
            for (int i = 0; i < bed.World.CatCount; i++) bed.Place(i, i, 3f + i * 2f);
            return bed;
        }

        private static float Half(SimBed bed)
        {
            return bed.World.Course.Width * 0.5f;
        }

        private static Mover Find(SimBed bed, MoverKind kind)
        {
            for (int i = 0; i < bed.World.MoverCount; i++)
            {
                if (bed.World.GetMover(i).Kind == kind) return bed.World.GetMover(i);
            }

            throw new InvalidOperationException("장치가 없다: " + kind);
        }

        // 그 사건이 날 때까지 걸린 틱
        private static int StepUntil(SimBed bed, SimEventType type)
        {
            const int Patience = 1200;
            int before = bed.Count(type);
            for (int i = 1; i <= Patience; i++)
            {
                bed.Step(1);
                if (bed.Count(type) > before) return i;
            }

            throw new InvalidOperationException("사건이 나지 않았다: " + type);
        }

        private static List<float> BootTimes(int blockers)
        {
            SimBed bed = On("MarketA", blockers);
            var times = new List<float>();
            for (int i = 0; i < 1800; i++)
            {
                int before = bed.Count(SimEventType.BootWarn);
                bed.Step(1);
                if (bed.Count(SimEventType.BootWarn) > before) times.Add(bed.World.ClockSeconds);
            }

            Assert.Greater(times.Count, 4);
            return times;
        }

        private static float RollDistance(float x)
        {
            SimBed bed = On("MarketA", 1);
            bed.Place(Runner, x, WetY);
            bed.Runner.State = CatState.Roll;
            bed.Runner.StateTicks = SimTuning.TicksPerSecond;
            bed.Runner.Vy = -3.5f;
            for (int i = 0; i < 180 && bed.Runner.State == CatState.Roll; i++) bed.Step(1);
            return WetY - bed.Runner.Y;
        }

        private static float ShovedDistance(string mutator)
        {
            // 벽에 닿지 않는 빈 골목에서 잰다
            var bed = new SimBed(SimBed.OpenCourse());
            bed.BeginRun(1, mutator == null ? null : bed.Config.FindMutator(mutator));
            bed.Place(Runner, 0f, 50f);
            bed.Place(Blocker, 0f, 51.5f);
            bed.Tap(Blocker, 0f, -1f);
            bed.StepSeconds(0.3f);
            Assert.AreEqual(1, bed.Count(SimEventType.Hit), "전제: 밀쳤다");
            bed.StepSeconds(1.2f);
            return 50f - bed.Runner.Y;
        }
    }
}
