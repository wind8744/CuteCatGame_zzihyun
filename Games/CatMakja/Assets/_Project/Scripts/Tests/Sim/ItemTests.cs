using NUnit.Framework;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Tests.Sim
{
    /// <summary>소품 다섯의 규칙과 받아치는 법 (허브 §8). 놓은 쪽과 그 편도 똑같이 당한다.</summary>
    public sealed class ItemTests
    {
        private const int Runner = World.RunnerIndex;
        private const int Blocker = 1;
        private const int Mate = 2;
        private const float Tolerance = 1e-3f;

        private SimBed _bed;

        [SetUp]
        public void SetUp()
        {
            // 셋을 서로 먼 곳에 세워 두고 테스트마다 쓰는 고양이만 옮긴다
            _bed = new SimBed(SimBed.OpenCourse());
            _bed.BeginRun(2);
            _bed.Place(Runner, 0f, 10f);
            _bed.Place(Blocker, 0f, 40f);
            _bed.Place(Mate, 2.5f, 60f);
        }

        // ---- 함께 ----

        [Test]
        public void Use_ButtonHeld_UsesOnceAndLeavesTheRest()
        {
            _bed.World.GiveItem(Runner, ItemKind.Cucumber, _bed.Items.UsesPerTurn);
            Assert.AreEqual(2, _bed.Runner.ItemUses, "한 턴에 두 번이다");

            HoldItem(Runner, _bed.Items.ReuseSeconds * 2f);

            Assert.AreEqual(1, _bed.Count(SimEventType.ItemUsed), "누르고 있어도 한 번이다");
            Assert.AreEqual(1, _bed.Runner.ItemUses);
        }

        [Test]
        public void Use_NoUsesLeft_DoesNothing()
        {
            _bed.World.GiveItem(Runner, ItemKind.Box, 0);

            HoldItem(Runner, 0.2f);

            Assert.AreEqual(0, _bed.Count(SimEventType.ItemUsed));
            Assert.IsFalse(_bed.Runner.Boxed);
        }

        [Test]
        public void Press_WhileNotReady_IsRememberedAndUsedWhenReady()
        {
            // 사람의 누름은 세계가 기억한다 (M2 §3.2): 쓸 수 없는 틱에 눌러도 PressBufferSeconds 안에 쓸 수 있게 되면 그때 쓴다
            int buffer = SimTuning.Ticks(_bed.Items.PressBufferSeconds);
            _bed.World.GiveItem(Runner, ItemKind.Cucumber, _bed.Items.UsesPerTurn);
            _bed.Runner.ItemCooldownTicks = buffer - 2;

            _bed.PressItem(Runner);
            Assert.AreEqual(0, _bed.Count(SimEventType.ItemUsed), "전제: 누른 틱에는 아직 못 쓴다");
            _bed.Step(buffer);

            Assert.AreEqual(1, _bed.Count(SimEventType.ItemUsed), "기억했다가 한 번 쓴다");
            _bed.StepSeconds(_bed.Items.ReuseSeconds + 0.1f);
            Assert.AreEqual(1, _bed.Count(SimEventType.ItemUsed), "쓴 누름은 잊는다");
        }

        [Test]
        public void Press_LongerThanTheBuffer_IsForgotten()
        {
            int buffer = SimTuning.Ticks(_bed.Items.PressBufferSeconds);
            _bed.World.GiveItem(Runner, ItemKind.Cucumber, _bed.Items.UsesPerTurn);
            _bed.Runner.ItemCooldownTicks = buffer + 2;

            _bed.PressItem(Runner);
            _bed.StepSeconds(_bed.Items.ReuseSeconds);

            Assert.AreEqual(0, _bed.Count(SimEventType.ItemUsed));
        }

        [Test]
        public void HeldItem_WhileNotReady_IsNotRemembered()
        {
            // AI 의 입력 (Item) 은 기억하지 않는다: 오프라인 AI 의 판이 그대로다
            _bed.World.GiveItem(Runner, ItemKind.Cucumber, _bed.Items.UsesPerTurn);
            _bed.Runner.ItemCooldownTicks = 2;

            _bed.StepHoldingItem(Runner);
            _bed.ClearInput(Runner);
            _bed.Step(SimTuning.Ticks(_bed.Items.PressBufferSeconds));

            Assert.AreEqual(0, _bed.Count(SimEventType.ItemUsed));
        }

        [Test]
        public void Use_DuringPrep_DoesNothing()
        {
            _bed.Begin(1);
            _bed.UseItem(Blocker, ItemKind.Box, 0f, -1f);

            Assert.AreEqual(0, _bed.Count(SimEventType.ItemUsed), "준비 동안에는 쓸 수 없다");
        }

        [Test]
        public void Use_HitDuringWindup_ItemIsLost()
        {
            _bed.Place(Blocker, 0f, 11.5f);
            _bed.SetInput(Blocker, 0f, -1f, true);
            _bed.Step(1);
            _bed.UseItem(Runner, ItemKind.Vacuum, 0f, 1f);
            _bed.ClearInput(Blocker);
            _bed.StepSeconds(_bed.Items.VacuumMountSeconds);

            Assert.AreEqual(1, _bed.Count(SimEventType.Hit), "전제: 올라타는 동안 맞았다");
            Assert.AreNotEqual(CatState.Ride, _bed.Runner.State, "시동이 끊기면 타지 못한다");
            Assert.AreEqual(_bed.Items.VacuumUsesPerTurn - 1, _bed.Runner.ItemUses, "쓴 횟수는 돌아오지 않는다");
        }

        // ---- 털실 ----

        [Test]
        public void Yarn_ReachesCatOutOfShoveRange_LaunchesIt()
        {
            _bed.Place(Blocker, 0f, 17f);
            _bed.UseItem(Blocker, ItemKind.Yarn, 0f, -1f);
            _bed.StepSeconds(1.2f);

            SimEvent hit = _bed.First(SimEventType.YarnHit);
            Assert.AreEqual(Blocker, hit.Actor);
            Assert.AreEqual(Runner, hit.Target);
            Assert.AreEqual(_bed.Items.YarnPower, hit.Value, Tolerance);
            Assert.Less(_bed.Runner.Y, 10f, "밀치기가 닿지 않는 곳에서 밀려났다");
            Assert.IsNull(_bed.Field(ItemKind.Yarn), "맞히면 풀린다");
        }

        [Test]
        public void Yarn_Teammate_IsHitToo()
        {
            _bed.Place(Blocker, 0f, 40f);
            _bed.Place(Mate, 0f, 36f);
            _bed.UseItem(Blocker, ItemKind.Yarn, 0f, -1f);
            _bed.StepSeconds(0.8f);

            Assert.AreEqual(Mate, _bed.First(SimEventType.YarnHit).Target, "편을 가리지 않는다");
        }

        [Test]
        public void Yarn_Shoved_GoesBackAndHitsTheThrower()
        {
            _bed.Place(Blocker, 0f, 16f);
            _bed.UseItem(Blocker, ItemKind.Yarn, 0f, -1f);
            while (_bed.Field(ItemKind.Yarn) == null || _bed.Field(ItemKind.Yarn).Y > 13f) _bed.Step(1);
            _bed.Tap(Runner, 0f, 1f);
            _bed.StepSeconds(1.2f);

            SimEvent returned = _bed.First(SimEventType.YarnReturned);
            Assert.AreEqual(Runner, returned.Actor);
            Assert.AreEqual(Blocker, returned.Target);
            Assert.AreEqual(Blocker, _bed.First(SimEventType.YarnHit).Target, "되돌려 보낸 털실은 던진 쪽이 맞는다");
        }

        [Test]
        public void Yarn_BouncesOffWalls_ThenHitsItsOwner()
        {
            // 옆벽에 곧장 던지면 튕겨 돌아온다
            _bed.Place(Blocker, 0f, 40f);
            _bed.UseItem(Blocker, ItemKind.Yarn, 1f, 0f);
            _bed.StepSeconds(1.5f);

            Assert.GreaterOrEqual(_bed.Count(SimEventType.YarnBounce), 1);
            SimEvent hit = _bed.First(SimEventType.YarnHit);
            Assert.AreEqual(Blocker, hit.Target, "한 번 튕긴 털실은 주인도 맞힌다");
            Assert.IsTrue(SimBed.Has(hit, SimEvent.FlagOwnItem));
        }

        [Test]
        public void Yarn_AllBouncesUsed_Unravels()
        {
            _bed.Place(Blocker, 0f, 40f);
            _bed.UseItem(Blocker, ItemKind.Yarn, 1f, 0f);
            _bed.StepSeconds(0.3f);
            _bed.Place(Blocker, 0f, 60f);
            _bed.StepSeconds(_bed.Items.YarnLifeSeconds);

            Assert.AreEqual(_bed.Items.YarnMaxBounces, _bed.Count(SimEventType.YarnBounce));
            Assert.IsNull(_bed.Field(ItemKind.Yarn));
            Assert.AreEqual(1, _bed.Count(SimEventType.ItemGone));
        }

        [Test]
        public void Yarn_SideStepped_Passes()
        {
            _bed.Place(Blocker, 0f, 17f);
            _bed.UseItem(Blocker, ItemKind.Yarn, 0f, -1f);
            _bed.SetInput(Runner, 1f, 0f, false);
            _bed.StepSeconds(1f);

            Assert.AreEqual(0, _bed.Count(SimEventType.YarnHit), "보고 옆으로 비키면 맞지 않는다");
        }

        // ---- 상자 ----

        [Test]
        public void Box_FrontShove_BouncesTheAttacker()
        {
            _bed.Place(Blocker, 0f, 11.6f);
            _bed.UseItem(Runner, ItemKind.Box, 0f, 1f);
            _bed.Tap(Blocker, 0f, -1f);
            _bed.StepSeconds(0.4f);

            SimEvent blocked = _bed.First(SimEventType.ItemBlocked);
            Assert.AreEqual(Blocker, blocked.Actor);
            Assert.AreEqual(Runner, blocked.Target);
            Assert.AreEqual(0, _bed.Count(SimEventType.Hit));
            Assert.IsTrue(_bed.Runner.Boxed, "한 번은 버틴다");
            Assert.Greater(_bed.Cat(Blocker).Y, 11.6f, "친 쪽이 튕겨 나간다");
        }

        [Test]
        public void Box_SecondFrontShove_TearsIt()
        {
            _bed.UseItem(Runner, ItemKind.Box, 0f, 1f);
            for (int i = 0; i < _bed.Items.BoxFrontHits; i++)
            {
                Assert.IsTrue(_bed.Runner.Boxed);
                _bed.Place(Blocker, 0f, 11.6f);
                _bed.Tap(Blocker, 0f, -1f);
                _bed.StepSeconds(0.4f);
            }

            Assert.IsFalse(_bed.Runner.Boxed);
            Assert.IsTrue(SimBed.Has(_bed.First(SimEventType.BoxOff), SimEvent.FlagTorn));
        }

        [TestCase(1f, 0f)]
        [TestCase(0f, -1f)]
        public void Box_SideOrBackShove_LaunchesAndTears(float fromX, float fromY)
        {
            _bed.UseItem(Runner, ItemKind.Box, 0f, 1f);
            _bed.Place(Blocker, fromX * 1.6f, 10f + fromY * 1.6f);
            _bed.Tap(Blocker, -fromX, -fromY);
            _bed.StepSeconds(0.4f);

            Assert.AreEqual(1, _bed.Count(SimEventType.Hit), "옆이나 뒤는 뚫린다");
            Assert.IsFalse(_bed.Runner.Boxed);
        }

        [Test]
        public void Box_YarnFromTheFront_TearsItInsteadOfLaunching()
        {
            _bed.Place(Blocker, 0f, 14f);
            _bed.UseItem(Runner, ItemKind.Box, 0f, 1f);
            _bed.UseItem(Blocker, ItemKind.Yarn, 0f, -1f);
            _bed.StepSeconds(1f);

            Assert.AreEqual(0, _bed.Count(SimEventType.YarnHit));
            Assert.IsFalse(_bed.Runner.Boxed, "털실 한 번이면 벗겨진다");
            Assert.IsTrue(SimBed.Has(_bed.First(SimEventType.BoxOff), SimEvent.FlagTorn));
        }

        [Test]
        public void Box_OwnShove_PopsOutAndHits()
        {
            _bed.Place(Blocker, 0f, 11.6f);
            _bed.UseItem(Runner, ItemKind.Box, 0f, 1f);
            _bed.StepSeconds(_bed.Items.ReuseSeconds);
            _bed.Tap(Runner, 0f, 1f);
            _bed.StepSeconds(0.4f);

            Assert.IsTrue(SimBed.Has(_bed.First(SimEventType.BoxOff), SimEvent.FlagPopped));
            Assert.AreEqual(Blocker, _bed.First(SimEventType.Hit).Target);
        }

        [Test]
        public void Box_Worn_WalksSlowerAndRunsOut()
        {
            _bed.UseItem(Runner, ItemKind.Box, 0f, 1f);
            _bed.SetInput(Runner, 0f, 1f, false);
            float from = _bed.Runner.Y;
            _bed.StepSeconds(1f);

            float full = _bed.Tuning.WalkSpeed * _bed.Runner.Spec.SpeedScale;
            Assert.AreEqual(full * _bed.Items.BoxMoveScale, _bed.Runner.Y - from, 0.2f);

            _bed.ClearInput(Runner);
            _bed.StepSeconds(_bed.Items.BoxSeconds);
            Assert.IsFalse(_bed.Runner.Boxed, "시간이 다하면 벗는다");
        }

        // ---- 용수철 발판 ----

        [Test]
        public void Spring_Stepped_FliesOverCatsAndLandsWithAPush()
        {
            PlaceSpring(0f, 1f);
            _bed.Place(Blocker, 0.4f, 10f + _bed.Items.SpringPlaceAhead + _bed.Items.SpringDistance * 0.5f);
            WalkRunnerUntil(CatState.Fly);
            _bed.ClearInput(Runner);
            float from = _bed.Runner.Y;
            _bed.Place(Mate, 0.4f, from + _bed.Items.SpringDistance + 0.5f);
            _bed.StepSeconds(_bed.Items.SpringFlySeconds + 0.05f);

            Assert.AreEqual(_bed.Items.SpringDistance, _bed.Runner.Y - from, 0.3f);
            Assert.AreEqual(CatState.Free, _bed.Cat(Blocker).State, "나는 동안은 아래의 고양이를 넘는다");
            SimEvent bump = _bed.First(SimEventType.SpringBump);
            Assert.AreEqual(Mate, bump.Target, "내리는 자리의 고양이는 밀려난다");
            Assert.AreEqual(_bed.Items.SpringLandPower, bump.Value, Tolerance);
        }

        [Test]
        public void Spring_LandingRecover_CanBeCountered()
        {
            PlaceSpring(0f, 1f);
            WalkRunnerUntil(CatState.Fly);
            _bed.ClearInput(Runner);
            while (_bed.Runner.State == CatState.Fly) _bed.Step(1);
            _bed.Place(Blocker, 0f, _bed.Runner.Y + 1.5f);
            _bed.Tap(Blocker, 0f, -1f);
            _bed.StepSeconds(0.4f);

            Assert.IsTrue(SimBed.Has(_bed.First(SimEventType.Hit), SimEvent.FlagCounter), "내린 직후는 받아치기를 당한다");
        }

        [Test]
        public void Spring_EnemySteps_FliesTheSameWay()
        {
            PlaceSpring(0f, 1f);
            _bed.Place(Runner, 0f, 20f);
            FieldItem pad = _bed.Field(ItemKind.Spring);
            _bed.Place(Blocker, pad.X, pad.Y);
            _bed.Step(2);

            Assert.AreEqual(CatState.Fly, _bed.Cat(Blocker).State, "발판은 모두의 것이다");
            Assert.Greater(_bed.Cat(Blocker).Vy, 0f);
        }

        [Test]
        public void Spring_PointingBack_SendsTheRunnerBackOnceAndFillsGrit()
        {
            _bed.Place(Blocker, 0f, 14f);
            _bed.UseItem(Blocker, ItemKind.Spring, 0f, -1f);
            _bed.StepSeconds(_bed.Items.SpringPlaceSeconds + 0.05f);
            FieldItem pad = _bed.Field(ItemKind.Spring);
            _bed.Place(Blocker, 2.5f, 40f);
            float from = pad.Y;
            _bed.Place(Runner, pad.X, pad.Y);
            _bed.StepSeconds(_bed.Items.SpringFlySeconds + 0.1f);

            Assert.Less(_bed.Runner.Y, from - _bed.Items.SpringDistance * 0.8f, "화살 쪽으로 뒤로 난다");
            Assert.AreEqual(1, _bed.World.Grit, "당한 것이니 근성이 찬다");
        }

        [Test]
        public void Spring_UsedUp_Disappears()
        {
            PlaceSpring(0f, 1f);
            FieldItem pad = _bed.Field(ItemKind.Spring);
            for (int i = 0; i < _bed.Items.SpringUses; i++)
            {
                Assert.IsTrue(pad.Active);
                _bed.Place(Runner, pad.X, pad.Y);
                _bed.StepSeconds(_bed.Items.SpringFlySeconds + _bed.Items.SpringRearmSeconds + 0.1f);
            }

            Assert.AreEqual(_bed.Items.SpringUses, _bed.Count(SimEventType.SpringLaunch));
            Assert.IsNull(_bed.Field(ItemKind.Spring));
        }

        [Test]
        public void Spring_LeftAlone_Expires()
        {
            PlaceSpring(0f, 1f);
            _bed.Place(Runner, 0f, 20f);
            _bed.StepSeconds(_bed.Items.SpringLifeSeconds);

            Assert.IsNull(_bed.Field(ItemKind.Spring));
        }

        [Test]
        public void Spring_OverBoxPile_FliesOver_ButChokeWallStops()
        {
            // 상자 더미 앞에서 위로: 넘는다. 벽 앞에서 위로: 못 넘는다.
            foreach (bool overBoxes in new[] { true, false })
            {
                var bed = new SimBed(SimBed.OneChokeCourse());
                bed.BeginRun(1);
                bed.Place(Blocker, 0f, 60f);
                float x = overBoxes ? SimBed.BoxX : 2.6f;
                bed.Place(Runner, x, SimBed.ChokeY - 3f);
                bed.UseItem(Runner, ItemKind.Spring, 0f, 1f);
                bed.StepSeconds(bed.Items.SpringPlaceSeconds + 0.05f);
                bed.SetInput(Runner, 0f, 1f, false);
                for (int i = 0; i < 60 && bed.Runner.State != CatState.Fly; i++) bed.Step(1);
                Assert.AreEqual(CatState.Fly, bed.Runner.State);
                bed.ClearInput(Runner);
                bed.StepSeconds(bed.Items.SpringFlySeconds + 0.1f);

                if (overBoxes) Assert.Greater(bed.Runner.Y, SimBed.ChokeY, "상자 더미는 넘는다");
                else Assert.Less(bed.Runner.Y, SimBed.ChokeY, "길목의 벽은 못 넘는다");
            }
        }

        // ---- 오이 ----

        [Test]
        public void Cucumber_RollsAheadThenScaresAnyoneNear_OwnerToo()
        {
            float from = _bed.Runner.Y;
            float ahead = _bed.Items.CucumberRollAhead;
            _bed.UseItem(Runner, ItemKind.Cucumber, 0f, 1f);
            _bed.StepSeconds(_bed.Items.CucumberArmSeconds * 0.5f);
            FieldItem cucumber = _bed.Field(ItemKind.Cucumber);
            Assert.IsFalse(cucumber.Armed, "구르는 동안은 듣지 않는다");
            Assert.Greater(cucumber.Y, from + ahead * 0.3f, "발밑에 놓이지 않고 굴러간다");
            Assert.Less(cucumber.Y, from + ahead * 0.8f);

            _bed.StepSeconds(_bed.Items.CucumberArmSeconds * 0.5f + 0.05f);
            Assert.IsTrue(cucumber.Armed, "서면 듣는다");
            Assert.AreEqual(from + ahead, cucumber.Y, 0.05f, "보는 쪽 앞에 선다");
            Assert.AreEqual(0, _bed.Count(SimEventType.CucumberScare), "떨어져 선 놓은 쪽은 놀라지 않는다");

            WalkRunnerUntil(CatState.Startle);
            SimEvent scare = _bed.First(SimEventType.CucumberScare);
            Assert.AreEqual(Runner, scare.Target, "다가가면 놓은 쪽도 놀란다");
            Assert.IsTrue(SimBed.Has(scare, SimEvent.FlagOwnItem));
            Assert.IsNull(_bed.Field(ItemKind.Cucumber), "한 번 놀라게 하면 끝이다");
        }

        [Test]
        public void Cucumber_RolledAtAWall_StopsInFrontOfIt()
        {
            var bed = new SimBed(SimBed.OneChokeCourse());
            bed.BeginRun(1);
            bed.Place(Blocker, 0f, 60f);
            bed.Place(Runner, 2.6f, SimBed.ChokeY - 3f);
            bed.UseItem(Runner, ItemKind.Cucumber, 0f, 1f);
            bed.StepSeconds(bed.Items.CucumberArmSeconds + 0.05f);

            FieldItem cucumber = bed.Field(ItemKind.Cucumber);
            Assert.IsTrue(cucumber.Armed);
            Assert.Less(cucumber.Y, SimBed.ChokeY - bed.Items.CucumberBody * 0.5f, "벽을 넘어가지 않는다");
            Assert.Greater(cucumber.Y, SimBed.ChokeY - 1.5f, "벽까지는 굴러간다");
        }

        [Test]
        public void Cucumber_WalkedInto_JumpsBackAndLosesControl()
        {
            ArmedCucumber(0f, 14f);
            _bed.SetInput(Runner, 0f, 1f, false);
            for (int i = 0; i < 120 && _bed.Runner.State != CatState.Startle; i++) _bed.Step(1);
            Assert.AreEqual(CatState.Startle, _bed.Runner.State);
            float at = _bed.Runner.Y;

            _bed.StepSeconds(_bed.Items.CucumberStunSeconds * 0.9f);

            Assert.AreEqual(CatState.Startle, _bed.Runner.State, "아직 조작할 수 없다");
            Assert.AreEqual(at - _bed.Items.CucumberJump, _bed.Runner.Y, 0.3f, "온 쪽으로 물러난다");
            Assert.AreEqual(1, _bed.World.Grit);
        }

        [Test]
        public void Cucumber_OtherSideOfTheAlley_IsSafe()
        {
            ArmedCucumber(-2.4f, 14f);
            _bed.Place(Runner, 2.4f, 10f);
            _bed.SetInput(Runner, 0f, 1f, false);
            _bed.StepSeconds(2f);

            Assert.Greater(_bed.Runner.Y, 16f);
            Assert.AreEqual(0, _bed.Count(SimEventType.CucumberScare), "돌아가면 된다");
        }

        [Test]
        public void Cucumber_ShovedOntoIt_IsScared()
        {
            // 날아가는 동안은 오이를 넘고, 내려 구르다가 놀란다
            ArmedCucumber(0f, 17.5f);
            _bed.Place(Blocker, 0f, 12f);
            _bed.Place(Runner, 0f, 10.6f);
            _bed.Tap(Runner, 0f, 1f);
            _bed.StepSeconds(1.5f);

            Assert.AreEqual(Blocker, _bed.First(SimEventType.Hit).Target, "전제: 밀쳐서 보냈다");
            Assert.AreEqual(Blocker, _bed.First(SimEventType.CucumberScare).Target, "상대를 오이 쪽으로 밀칠 수 있다");
        }

        [Test]
        public void Cucumber_BoxedCat_DoesNotSeeIt()
        {
            ArmedCucumber(0f, 12f);
            _bed.UseItem(Runner, ItemKind.Box, 0f, 1f);
            _bed.SetInput(Runner, 0f, 1f, false);
            _bed.StepSeconds(1.5f);

            Assert.Greater(_bed.Runner.Y, 12.5f);
            Assert.AreEqual(0, _bed.Count(SimEventType.CucumberScare));
            Assert.IsNotNull(_bed.Field(ItemKind.Cucumber));
        }

        [Test]
        public void Cucumber_LeftAlone_Expires()
        {
            ArmedCucumber(0f, 30f);
            _bed.StepSeconds(_bed.Items.CucumberLifeSeconds);

            Assert.IsNull(_bed.Field(ItemKind.Cucumber));
        }

        // ---- 로봇 청소기 ----

        [Test]
        public void Vacuum_RidesForwardAndPushesWhoeverItTouches()
        {
            Ride(0f, 1f);
            _bed.Place(Blocker, 0.2f, _bed.Runner.Y + 4f);
            _bed.StepSeconds(1f);

            SimEvent bump = _bed.First(SimEventType.VacuumBump);
            Assert.AreEqual(Blocker, bump.Target);
            Assert.AreEqual(_bed.Items.VacuumPower, bump.Value, Tolerance);
            Assert.AreEqual(CatState.Ride, _bed.Runner.State, "밀어내도 멈추지 않는다");
        }

        [Test]
        public void Vacuum_FrontShove_IsBlocked_SideShove_KnocksOff()
        {
            foreach (bool isSide in new[] { false, true })
            {
                SetUp();
                Ride(0f, 1f);
                float strike = _bed.Tuning.ShoveWindup * _bed.Items.VacuumSpeed;
                if (isSide) _bed.Place(Blocker, 2f, _bed.Runner.Y + strike + 0.4f);
                else _bed.Place(Blocker, 0f, _bed.Runner.Y + strike + 2f);
                _bed.Tap(Blocker, isSide ? -1f : 0f, isSide ? 0f : -1f);
                _bed.StepSeconds(0.35f);

                Assert.AreEqual(isSide ? 0 : 1, _bed.Count(SimEventType.ItemBlocked) + _bed.Count(SimEventType.VacuumBump), "정면은 튕겨 나가고 옆은 안 튕긴다");
                Assert.AreEqual(isSide ? 1 : 0, _bed.Count(SimEventType.Hit));
                Assert.AreEqual(isSide, _bed.Runner.State != CatState.Ride, "옆에서 치면 내린다");
            }
        }

        [Test]
        public void Vacuum_IntoWall_CrashesAndDizzies()
        {
            Ride(1f, 0f);
            _bed.SetInput(Runner, 1f, 0f, false);
            _bed.StepSeconds(0.8f);

            Assert.AreEqual(1, _bed.Count(SimEventType.VacuumCrash));
            Assert.AreEqual(CatState.Dizzy, _bed.Runner.State);
            _bed.ClearInput(Runner);
            _bed.StepSeconds(_bed.Items.VacuumDizzySeconds);
            Assert.AreEqual(CatState.Free, _bed.Runner.State);
        }

        [Test]
        public void Vacuum_AlongWall_SlidesWithoutCrash()
        {
            _bed.Place(Runner, 2.2f, 10f);
            Ride(0.25f, 1f);
            _bed.StepSeconds(1f);

            Assert.AreEqual(0, _bed.Count(SimEventType.VacuumCrash), "얕게 닿으면 벽을 탄다");
            Assert.AreEqual(CatState.Ride, _bed.Runner.State);
        }

        [Test]
        public void Vacuum_Steering_TurnsNoFasterThanItsLimit()
        {
            Ride(0f, 1f);
            _bed.SetInput(Runner, 1f, 0f, false);
            _bed.StepSeconds(0.25f);

            double turned = System.Math.Atan2(_bed.Runner.FaceX, _bed.Runner.FaceY) * 180.0 / System.Math.PI;
            Assert.AreEqual(_bed.Items.VacuumTurnDegrees * 0.25f, turned, 3.0);
        }

        [Test]
        public void Vacuum_Steering_WithinOneTicksTurn_FacesTheStick()
        {
            Ride(0f, 1f);
            float small = _bed.Items.VacuumTurnDegrees * SimTuning.Dt * 0.5f * (float)(System.Math.PI / 180.0);
            float sx = (float)System.Math.Sin(small);
            float sy = (float)System.Math.Cos(small);
            _bed.SetInput(Runner, sx, sy, false);
            _bed.Step(1);

            Assert.AreEqual(sx, _bed.Runner.FaceX, 1e-6f, "한 틱에 돌 수 있는 안이면 스틱 쪽을 바로 본다");
            Assert.AreEqual(sy, _bed.Runner.FaceY, 1e-6f);
        }

        [Test]
        public void Vacuum_Steering_StraightBack_TurnsOneSideAtTheLimit()
        {
            Ride(0f, 1f);
            _bed.SetInput(Runner, 0f, -1f, false);
            _bed.Step(1);

            double turned = System.Math.Atan2(_bed.Runner.FaceX, _bed.Runner.FaceY) * 180.0 / System.Math.PI;
            Assert.AreEqual(_bed.Items.VacuumTurnDegrees * SimTuning.Dt, System.Math.Abs(turned), 1e-3, "정반대도 한 틱 몫만 돈다");
        }

        [Test]
        public void Vacuum_TimeUp_StepsOffWithAnOpening()
        {
            Ride(0f, 1f);
            while (_bed.Runner.State == CatState.Ride) _bed.Step(1);

            Assert.AreEqual(CatState.Recover, _bed.Runner.State, "내린 직후 비틀거린다");
            _bed.Place(Blocker, 0f, _bed.Runner.Y + 1.5f);
            _bed.Tap(Blocker, 0f, -1f);
            _bed.StepSeconds(0.4f);
            Assert.IsTrue(SimBed.Has(_bed.First(SimEventType.Hit), SimEvent.FlagCounter));
        }

        [Test]
        public void Vacuum_ButtonAgain_StepsOffBeforeTimeIsUp()
        {
            Ride(0f, 1f);
            _bed.StepSeconds(0.5f);
            _bed.StepHoldingItem(Runner);
            _bed.ClearInput(Runner);

            Assert.AreEqual(CatState.Recover, _bed.Runner.State, "단추를 다시 누르면 먼저 내린다");
            Assert.AreEqual(1, _bed.Count(SimEventType.VacuumOff));
            Assert.AreEqual(0, _bed.Count(SimEventType.VacuumCrash));
            _bed.StepSeconds(_bed.Items.VacuumStepOffSeconds);
            Assert.AreEqual(CatState.Free, _bed.Runner.State);
        }

        [Test]
        public void Vacuum_HeldSinceMounting_KeepsRiding()
        {
            _bed.World.GiveItem(Runner, ItemKind.Vacuum, 1);
            HoldItem(Runner, _bed.Items.VacuumMountSeconds + 0.5f);

            Assert.AreEqual(CatState.Ride, _bed.Runner.State, "탄 누름을 쥐고 있어도 내리지 않는다");
        }

        // ---- 소품끼리 ----

        [Test]
        public void YarnMeetsCucumber_ClearsItAndRollsOn()
        {
            ArmedCucumber(0f, 20f);
            _bed.Place(Blocker, 0f, 24f);
            _bed.UseItem(Blocker, ItemKind.Yarn, 0f, -1f);
            _bed.StepSeconds(0.8f);

            Assert.IsNull(_bed.Field(ItemKind.Cucumber), "털실이 오이를 치운다");
            Assert.IsNotNull(_bed.Field(ItemKind.Yarn));
            Assert.AreEqual(0, _bed.Count(SimEventType.CucumberScare));
        }

        [Test]
        public void YarnMeetsYarn_BothUnravel()
        {
            _bed.Place(Runner, 0f, 30f);
            _bed.World.GiveItem(Blocker, ItemKind.Yarn, 2);
            _bed.UseItem(Runner, ItemKind.Yarn, 0f, 1f);
            _bed.UseItem(Blocker, ItemKind.Yarn, 0f, -1f);
            _bed.StepSeconds(0.9f);

            Assert.IsNull(_bed.Field(ItemKind.Yarn));
            Assert.AreEqual(2, _bed.Count(SimEventType.ItemGone), "엉켜서 둘 다 풀린다");
            Assert.AreEqual(0, _bed.Count(SimEventType.YarnHit));
        }

        [Test]
        public void VacuumMeetsCucumberAndYarn_SwallowsBoth()
        {
            ArmedCucumber(0f, 14f);
            _bed.Place(Blocker, 0f, 24f);
            Ride(0f, 1f);
            _bed.UseItem(Blocker, ItemKind.Yarn, 0f, -1f);
            _bed.StepSeconds(1.3f);

            Assert.IsNull(_bed.Field(ItemKind.Cucumber));
            Assert.IsNull(_bed.Field(ItemKind.Yarn));
            Assert.AreEqual(CatState.Ride, _bed.Runner.State, "탄 채로 빨아들인다");
            Assert.AreEqual(0, _bed.Count(SimEventType.YarnHit) + _bed.Count(SimEventType.CucumberScare));
        }

        [Test]
        public void VacuumMeetsVacuum_BothCrash()
        {
            _bed.Place(Blocker, 0f, 22f);
            _bed.World.GiveItem(Runner, ItemKind.Vacuum, 2);
            _bed.UseItem(Runner, ItemKind.Vacuum, 0f, 1f);
            _bed.UseItem(Blocker, ItemKind.Vacuum, 0f, -1f);
            _bed.StepSeconds(_bed.Items.VacuumMountSeconds + 1.2f);

            Assert.AreEqual(2, _bed.Count(SimEventType.VacuumCrash), "정면으로 만나면 둘 다 내려 어질하다");
        }

        [Test]
        public void BoxOnSpring_FliesInTheBox()
        {
            PlaceSpring(0f, 1f);
            _bed.StepSeconds(_bed.Items.ReuseSeconds);
            _bed.UseItem(Runner, ItemKind.Box, 0f, 1f);
            WalkRunnerUntil(CatState.Fly);

            Assert.IsTrue(_bed.Runner.Boxed, "상자를 쓴 채로 난다");
        }

        [Test]
        public void SpringOverCucumber_LandsPastItWithoutAScare()
        {
            ArmedCucumber(0f, 10f + _bed.Items.SpringPlaceAhead + _bed.Items.SpringDistance * 0.5f);
            PlaceSpring(0f, 1f);
            WalkRunnerUntil(CatState.Fly);
            _bed.ClearInput(Runner);
            _bed.StepSeconds(_bed.Items.SpringFlySeconds * 0.9f);

            Assert.AreEqual(0, _bed.Count(SimEventType.CucumberScare), "나는 동안은 오이를 넘는다");
        }

        private void HoldItem(int cat, float seconds)
        {
            for (int i = 0; i < SimTuning.Ticks(seconds); i++) _bed.StepHoldingItem(cat);
            _bed.ClearInput(cat);
        }

        private void PlaceSpring(float dirX, float dirY)
        {
            _bed.UseItem(Runner, ItemKind.Spring, dirX, dirY);
            _bed.StepSeconds(_bed.Items.SpringPlaceSeconds + 0.05f);
            Assert.IsNotNull(_bed.Field(ItemKind.Spring), "전제: 발판이 놓였다");
        }

        // 셋째 고양이가 그 자리에 가서 서도록 아래에서 굴리고 먼 곳으로 돌아간다. 들을 때까지 기다린다.
        private void ArmedCucumber(float x, float y)
        {
            _bed.Place(Mate, x, y - _bed.Items.CucumberRollAhead);
            _bed.UseItem(Mate, ItemKind.Cucumber, 0f, 1f);
            _bed.Place(Mate, 2.5f, 60f);
            _bed.StepSeconds(_bed.Items.CucumberArmSeconds + 0.05f);
            Assert.IsTrue(_bed.Field(ItemKind.Cucumber).Armed, "전제: 오이가 듣는다");
        }

        private void WalkRunnerUntil(CatState state)
        {
            _bed.SetInput(Runner, 0f, 1f, false);
            for (int i = 0; i < 120 && _bed.Runner.State != state; i++) _bed.Step(1);
            Assert.AreEqual(state, _bed.Runner.State);
        }

        private void Ride(float dirX, float dirY)
        {
            _bed.UseItem(Runner, ItemKind.Vacuum, dirX, dirY);
            _bed.StepSeconds(_bed.Items.VacuumMountSeconds);
            Assert.AreEqual(CatState.Ride, _bed.Runner.State, "전제: 청소기에 탔다");
        }
    }
}
