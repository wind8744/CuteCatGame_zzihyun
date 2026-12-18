using System;
using NUnit.Framework;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;
using CatGames.CatMakja.Sim.Stickers;

namespace CatGames.CatMakja.Tests.Sim
{
    /// <summary>
    /// 솜씨와 사고 스티커 열여덟 장 (허브 §11.2): 장마다 얻는 경우와 아슬아슬하게 못 얻는 경우. 사건을 지어내지 않고 진짜 판을 돌린다.
    /// 우리가 달리면 나는 0 번이고, 막으면 1 번이다. 진행 스티커는 KeepsakeTests 가 본다.
    /// </summary>
    public sealed class StickerTests
    {
        private const int Runner = World.RunnerIndex;
        private const int First = 1;
        private const int Second = 2;
        private const int Patience = 1200;
        private const float CourseLength = 72f;
        private const float FarY = 60f;

        private StickerWatch _watch;
        private SimBed _bed;

        // ---- 솜씨 ----

        [TestCase(false)]
        [TestCase(true)]
        public void Untouched_OnlyWithoutBeingKnocked(bool isKnocked)
        {
            Run(SimBed.OpenCourse());
            if (isKnocked)
            {
                _bed.Place(Runner, 0f, 20f);
                _bed.Place(First, 0f, 21.5f);
                _bed.Tap(First, 0f, -1f);
                _bed.StepSeconds(2f);
                Assert.AreEqual(1, _bed.Count(SimEventType.Hit), "전제: 한 번 맞았다");
            }

            _bed.Place(First, 2.5f, 10f);
            FinishRun();
            Check(StickerId.Untouched, !isKnocked);
        }

        [TestCase(1000, 994, false, true, true)]
        [TestCase(1000, 993, false, true, false)]
        [TestCase(1000, 994, true, true, false)]
        [TestCase(994, 1000, false, false, false)]
        public void PhotoFinish_OnlyWithinATenthWhenRunningSecond(int theirs, int ours, bool ranFirst, bool won, bool isEarned)
        {
            End(Finished(ours), Finished(theirs), ranFirst, won);
            Check(StickerId.PhotoFinish, isEarned);
        }

        [TestCase(2.9f, true, true)]
        [TestCase(3.1f, true, false)]
        [TestCase(2.9f, false, false)]
        public void LastInch_OnlyWithinThreeMetersAndWinning(float left, bool won, bool isEarned)
        {
            End(Finished(1200), new TurnRecord(false, 2400, 1f - left / CourseLength), true, won);
            Check(StickerId.LastInch, isEarned);
        }

        [TestCase(true, true, true)]
        [TestCase(true, false, false)]
        [TestCase(false, true, false)]
        public void HeavyCounter_NeedsBothTheChargeAndTheOpening(bool isCharged, bool isRecovering, bool isEarned)
        {
            Run(SimBed.OpenCourse());
            _bed.Place(Runner, 0f, 20f);
            _bed.Place(First, 0f, isCharged ? 22.5f : 21.5f);
            if (isCharged)
            {
                // 가장 길게 모으면 저절로 나간다
                if (isRecovering) MakeRecover(First);
                _bed.SetInput(Runner, 0f, 0f, true);
                _bed.StepSeconds(_bed.Tuning.ShoveWindup + _bed.Tuning.ChargeMaxHold + _bed.Tuning.ChargeLungeTime + 0.2f);
                _bed.ClearInput(Runner);
            }
            else
            {
                MakeRecover(First);
                _bed.Tap(Runner, 0f, 1f);
                _bed.StepSeconds(0.3f);
            }

            SimEvent hit = _bed.First(SimEventType.Hit);
            Assert.AreEqual(isCharged, SimBed.Has(hit, SimEvent.FlagCharged), "전제");
            Assert.AreEqual(isRecovering, SimBed.Has(hit, SimEvent.FlagCounter), "전제");
            Check(StickerId.HeavyCounter, isEarned);
        }

        [TestCase(3, true)]
        [TestCase(2, false)]
        public void TripleStrike_NeedsThreeInOneRun(int strikes, bool isEarned)
        {
            Run(SimBed.OpenCourse());
            for (int i = 0; i < strikes; i++)
            {
                Bowl(Runner, First, Second, 1f);
                Assert.AreEqual(i + 1, _bed.Count(SimEventType.Bowl), "전제: 쓰러뜨렸다");
            }

            Check(StickerId.TripleStrike, isEarned);
        }

        [Test]
        public void TripleStrike_SplitAcrossTwoTurns_DoesNotCount()
        {
            Run(SimBed.OpenCourse());
            Bowl(Runner, First, Second, 1f);
            Bowl(Runner, First, Second, 1f);
            _watch.BeginTurn(_bed.World, true);
            Bowl(Runner, First, Second, 1f);
            Check(StickerId.TripleStrike, false);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void YarnReturn_OnlyWithAYarnSentBack(bool isReturned)
        {
            Run(SimBed.OpenCourse());
            _bed.Place(Runner, 0f, 10f);
            _bed.Place(First, 0f, 16f);
            if (isReturned)
            {
                _bed.UseItem(First, ItemKind.Yarn, 0f, -1f);
                while (_bed.Field(ItemKind.Yarn) == null || _bed.Field(ItemKind.Yarn).Y > 13f) _bed.Step(1);
                _bed.Tap(Runner, 0f, 1f);
            }
            else
            {
                _bed.UseItem(Runner, ItemKind.Yarn, 0f, 1f);
            }

            _bed.StepSeconds(1.2f);
            Assert.AreEqual(First, _bed.First(SimEventType.YarnHit).Target, "전제: 상대가 맞았다");
            Check(StickerId.YarnReturn, isReturned);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void BoxWall_NeedsBothShovesOnTheSameBox(bool isSameBox)
        {
            Run(SimBed.OpenCourse());
            _bed.Place(Runner, 0f, 10f);
            _bed.UseItem(Runner, ItemKind.Box, 0f, 1f);
            ShoveTheBox();
            if (!isSameBox)
            {
                _bed.Place(First, 0f, 40f);
                _bed.StepSeconds(_bed.Items.BoxSeconds);
                Assert.IsFalse(_bed.Runner.Boxed, "전제: 첫 상자는 시간이 다했다");
                _bed.Place(Runner, 0f, 10f);
                _bed.UseItem(Runner, ItemKind.Box, 0f, 1f);
            }

            ShoveTheBox();
            Assert.AreEqual(2, _bed.Count(SimEventType.ItemBlocked), "전제: 두 번 막았다");
            Check(StickerId.BoxWall, isSameBox);
        }

        [TestCase(0.4f, true)]
        [TestCase(2.6f, false)]
        public void SpringOver_NeedsBothBelow(float secondX, bool isEarned)
        {
            Run(SimBed.OpenCourse());
            FlyFromMySpring(() =>
            {
                float middle = _bed.Runner.Y + _bed.Items.SpringDistance * 0.4f;
                _bed.Place(First, 0.4f, middle);
                _bed.Place(Second, secondX, middle + 0.9f);
            });
            Assert.AreEqual(1, _bed.Count(SimEventType.SpringLand), "전제: 날아 내렸다");
            Check(StickerId.SpringOver, isEarned);
        }

        [TestCase(0.5f, true)]
        [TestCase(1.4f, false)]
        public void CucumberCombo_OnlyWhileTheRivalIsStunned(float waitOfStun, bool isEarned)
        {
            Run(SimBed.OpenCourse());
            FieldItem cucumber = ArmCucumber(Runner, 0f, 20f);
            _bed.Place(Runner, 2.5f, 10f);
            _bed.Place(First, cucumber.X, cucumber.Y + 0.4f);
            StepUntil(SimEventType.CucumberScare);
            Assert.AreEqual(First, _bed.First(SimEventType.CucumberScare).Target, "전제: 상대가 놀랐다");
            _bed.StepSeconds(_bed.Items.CucumberStunSeconds * waitOfStun);
            CatBody scared = _bed.Cat(First);
            _bed.Runner.X = scared.X;
            _bed.Runner.Y = scared.Y - 1.4f;
            _bed.Tap(Runner, 0f, 1f);
            _bed.StepSeconds(0.2f);
            Assert.AreEqual(First, _bed.First(SimEventType.Hit).Target, "전제: 밀쳤다");
            Check(StickerId.CucumberCombo, isEarned);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void VacuumSweep_NeedsBothInOneRide(bool isOneRide)
        {
            Run(SimBed.OpenCourse());
            Ride(Runner, 0f, 1f);
            _bed.Place(First, 0.2f, _bed.Runner.Y + 2f);
            StepUntil(SimEventType.VacuumBump);
            _bed.Place(First, 2.8f, FarY);
            if (!isOneRide)
            {
                while (_bed.Runner.State == CatState.Ride) _bed.Step(1);
                _bed.StepSeconds(_bed.Items.ReuseSeconds + 1f);
                _bed.Place(Runner, 0f, 12f);
                Ride(Runner, 0f, 1f);
            }

            _bed.Place(Second, 0.2f, _bed.Runner.Y + 2f);
            _bed.StepSeconds(0.6f);
            Assert.AreEqual(2, _bed.Count(SimEventType.VacuumBump), "전제: 둘 다 밀었다");
            Check(StickerId.VacuumSweep, isOneRide);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void NewGap_OnlyThroughTheBrokenPile(bool isThroughIt)
        {
            Run(SimBed.OneChokeCourse());
            BreakBoxes(Runner);
            PassChoke(isThroughIt ? SimBed.BoxX : 0f);
            Check(StickerId.NewGap, isThroughIt);
        }

        [Test]
        public void NewGap_BrokenByARival_DoesNotCount()
        {
            Run(SimBed.OneChokeCourse());
            BreakBoxes(First);
            PassChoke(SimBed.BoxX);
            Check(StickerId.NewGap, false);
        }

        // ---- 사고 ----

        [TestCase(1.2f, true)]
        [TestCase(12f, false)]
        public void OwnGoal_OnlyWhenMyShoveCarriesThemThrough(float below, bool isEarned)
        {
            Block(SimBed.OneChokeCourse());
            _bed.Place(Runner, 0f, SimBed.ChokeY - below);
            _bed.Place(First, 0f, SimBed.ChokeY - below - 1.5f);
            _bed.Tap(First, 0f, 1f);
            _bed.StepSeconds(2f);
            Assert.AreEqual(Runner, _bed.First(SimEventType.Hit).Target, "전제: 앞으로 날렸다");
            _bed.Place(First, 2.5f, 5f);
            _bed.SetInput(Runner, 0f, 1f, false);
            for (int i = 0; i < Patience && _bed.Runner.Y < SimBed.ChokeY + 1f; i++) _bed.Step(1);
            Assert.AreEqual(1, _bed.Count(SimEventType.ChokePassed), "전제: 결국 지나갔다");
            Check(StickerId.OwnGoal, isEarned);
        }

        [TestCase(First, true)]
        [TestCase(Second, false)]
        public void OwnCucumber_OnlyWhenIAmTheOneSpooked(int spooked, bool isEarned)
        {
            Block(SimBed.OpenCourse());
            FieldItem cucumber = ArmCucumber(First, 0f, 30f);
            _bed.Place(spooked, cucumber.X, cucumber.Y + 0.4f);
            StepUntil(SimEventType.CucumberScare);
            Assert.AreEqual(spooked, _bed.First(SimEventType.CucumberScare).Target, "전제");
            Check(StickerId.OwnCucumber, isEarned);
        }

        [TestCase(First, Second, true)]
        [TestCase(Second, First, false)]
        public void BowledPartner_OnlyWithARivalISent(int shover, int bowled, bool isEarned)
        {
            Block(SimBed.OpenCourse());
            Bowl(shover, Runner, bowled, -1f);
            Assert.AreEqual(bowled, _bed.First(SimEventType.Bowl).Target, "전제");
            Check(StickerId.BowledPartner, isEarned);
        }

        [TestCase(First, true)]
        [TestCase(Second, false)]
        public void VacuumCrash_OnlyWithMeRiding(int rider, bool isEarned)
        {
            Block(SimBed.OpenCourse());
            _bed.Place(rider, 0f, 40f);
            Ride(rider, 1f, 0f);
            _bed.SetInput(rider, 1f, 0f, false);
            _bed.StepSeconds(0.8f);
            Assert.AreEqual(1, _bed.Count(SimEventType.VacuumCrash), "전제: 박았다");
            Check(StickerId.VacuumCrash, isEarned);
        }

        [TestCase(First, true)]
        [TestCase(Runner, false)]
        public void LentSpring_OnlyWhenARivalFlies(int rider, bool isEarned)
        {
            Run(SimBed.OpenCourse());
            _bed.UseItem(Runner, ItemKind.Spring, 0f, 1f);
            _bed.StepSeconds(_bed.Items.SpringPlaceSeconds + 0.05f);
            FieldItem pad = _bed.Field(ItemKind.Spring);
            _bed.Place(Runner, 2.5f, 5f);
            _bed.Place(rider, pad.X, pad.Y);
            StepUntil(SimEventType.SpringLaunch);
            Assert.AreEqual(rider, _bed.First(SimEventType.SpringLaunch).Target, "전제");
            Check(StickerId.LentSpring, isEarned);
        }

        [TestCase(2, true)]
        [TestCase(1, false)]
        public void FellAndFinished_NeedsTwoFallsInTheRun(int falls, bool isEarned)
        {
            const float OpenY = 21f;
            Run(SimBed.LoadConfig().FindCourse("RooftopA"));
            for (int i = 0; i < falls; i++)
            {
                _bed.Throw(Runner, 2.8f, OpenY, 8f, 0f);
                StepUntil(SimEventType.FallReturn);
            }

            Assert.AreEqual(falls, _bed.Count(SimEventType.Fall), "전제");
            FinishRun();
            Check(StickerId.FellAndFinished, isEarned);
        }

        [TestCase(0.5f, true)]
        [TestCase(4f, false)]
        public void PassingHelp_OnlySoonAfterMyShove(float gapSeconds, bool isEarned)
        {
            // 시장 A 의 장화: 밀친 상대를 걷는 장화의 코앞에 세운다
            Run(SimBed.LoadConfig().FindCourse("MarketA"));
            StepUntil(SimEventType.BootStart);
            _bed.Place(Runner, 0f, 60f);
            _bed.Place(First, 0f, 61.5f);
            _bed.Tap(Runner, 0f, 1f);
            StepUntil(SimEventType.Hit);
            int shovedAt = _bed.World.Tick;
            for (int i = 0; i < Patience && _bed.Count(SimEventType.HazardBump) == 0; i++)
            {
                Mover boot = FindBoot();
                bool isDue = _bed.World.Tick - shovedAt >= SimTuning.Ticks(gapSeconds);
                if (isDue && boot != null && Math.Abs(boot.X) < 3f) _bed.Place(First, boot.X, boot.Y);
                _bed.Step(1);
            }

            Assert.AreEqual(First, _bed.First(SimEventType.HazardBump).Target, "전제: 장화에 밀렸다");
            Check(StickerId.PassingHelp, isEarned);
        }

        // ---- 함께 ----

        [Test]
        public void Watch_NewMatch_ForgetsTheLastOne()
        {
            End(Finished(994), Finished(1000), false, true);
            Assert.IsTrue(_watch.Earned.Has(StickerId.PhotoFinish));
            _watch.BeginMatch();
            Assert.IsTrue(_watch.Earned.IsEmpty);
        }

        [Test]
        public void Set_AddsJoinsAndRemoves()
        {
            StickerSet one = default(StickerSet).With(StickerId.Untouched).With(StickerId.EveryCourse);
            StickerSet two = default(StickerSet).With(StickerId.EveryCourse).With(StickerId.Champion);
            Assert.AreEqual(2, one.Count);
            Assert.AreEqual(3, one.Union(two).Count);
            Assert.IsTrue(one.Except(two).Has(StickerId.Untouched));
            Assert.IsFalse(one.Except(two).Has(StickerId.EveryCourse));
            Assert.AreEqual(StickerSet.StickerCount, Enum.GetValues(typeof(StickerId)).Length);
        }

        // ---- 도우미 ----

        private void Run(CourseData course)
        {
            Begin(course, true);
        }

        private void Block(CourseData course)
        {
            Begin(course, false);
        }

        private void Begin(CourseData course, bool playerRuns)
        {
            _watch = new StickerWatch();
            _watch.BeginMatch();
            _bed = new SimBed(course);
            _bed.BeginRun(2);
            _watch.BeginTurn(_bed.World, playerRuns);
            _bed.Ticked = _watch.Observe;
            _bed.Place(Runner, 0f, 10f);
            _bed.Place(First, 2.8f, FarY);
            _bed.Place(Second, -2.8f, FarY);
        }

        private void End(TurnRecord ours, TurnRecord theirs, bool ranFirst, bool won)
        {
            _watch = new StickerWatch();
            _watch.BeginMatch();
            _watch.EndMatch(ours, theirs, ranFirst, won, CourseLength);
        }

        private static TurnRecord Finished(int ticks)
        {
            return new TurnRecord(true, ticks, 1f);
        }

        private void Check(StickerId id, bool isEarned)
        {
            Assert.AreEqual(isEarned, _watch.Earned.Has(id), id.ToString());
        }

        private void FinishRun()
        {
            _bed.Place(First, 2.8f, 10f);
            _bed.Place(Second, -2.8f, 10f);
            _bed.Place(Runner, 0f, _bed.World.Course.Length - 1f);
            _bed.SetInput(Runner, 0f, 1f, false);
            StepUntil(SimEventType.Finish);
        }

        private void MakeRecover(int cat)
        {
            CatBody body = _bed.Cat(cat);
            body.State = CatState.Recover;
            body.StateTicks = SimTuning.TicksPerSecond * 3;
        }

        // shover 가 sent 를 dirY 쪽으로 날려 그 뒤의 bowled 를 쓰러뜨린다
        private void Bowl(int shover, int sent, int bowled, float dirY)
        {
            int before = _bed.Count(SimEventType.Bowl);
            _bed.Place(shover, 0f, 30f);
            _bed.Place(sent, 0f, 30f + dirY * 1.5f);
            _bed.Place(bowled, 0f, 30f + dirY * 3.6f);
            _bed.Tap(shover, 0f, dirY);
            for (int i = 0; i < Patience && _bed.Count(SimEventType.Bowl) == before; i++) _bed.Step(1);
            _bed.Place(sent, 2.8f, FarY);
            _bed.Place(bowled, -2.8f, FarY);
            _bed.StepSeconds(1f);
        }

        private void ShoveTheBox()
        {
            _bed.Place(First, 0f, _bed.Runner.Y + 1.6f);
            _bed.Tap(First, 0f, -1f);
            _bed.StepSeconds(0.4f);
        }

        private void FlyFromMySpring(Action flying)
        {
            _bed.UseItem(Runner, ItemKind.Spring, 0f, 1f);
            _bed.StepSeconds(_bed.Items.SpringPlaceSeconds + 0.05f);
            _bed.SetInput(Runner, 0f, 1f, false);
            for (int i = 0; i < Patience && _bed.Runner.State != CatState.Fly; i++) _bed.Step(1);
            Assert.AreEqual(CatState.Fly, _bed.Runner.State, "전제: 난다");
            _bed.ClearInput(Runner);
            flying();
            StepUntil(SimEventType.SpringLand);
        }

        private FieldItem ArmCucumber(int owner, float x, float y)
        {
            _bed.Place(owner, x, y);
            _bed.UseItem(owner, ItemKind.Cucumber, 0f, 1f);
            _bed.Place(owner, 2.8f, 5f);
            _bed.StepSeconds(_bed.Items.CucumberArmSeconds + 0.05f);
            FieldItem cucumber = _bed.Field(ItemKind.Cucumber);
            Assert.IsTrue(cucumber.Armed, "전제: 오이가 듣는다");
            return cucumber;
        }

        private void Ride(int cat, float dirX, float dirY)
        {
            _bed.UseItem(cat, ItemKind.Vacuum, dirX, dirY);
            _bed.StepSeconds(_bed.Items.VacuumMountSeconds);
            Assert.AreEqual(CatState.Ride, _bed.Cat(cat).State, "전제: 청소기에 탔다");
        }

        // 모아 치기로 무너뜨리고, 무너진 순간에 멈춘다 (그 돌진으로 틈을 지나 버리지 않게)
        private void BreakBoxes(int cat)
        {
            for (int i = 0; i < _bed.Tuning.BoxHitsToCollapse; i++)
            {
                _bed.Place(cat, SimBed.BoxX, SimBed.ChokeY - 1.4f);
                _bed.SetInput(cat, 0f, 1f, true);
                int before = _bed.Count(SimEventType.BoxTilt) + _bed.Count(SimEventType.BoxCollapse);
                for (int t = 0; t < Patience && _bed.Count(SimEventType.BoxTilt) + _bed.Count(SimEventType.BoxCollapse) == before; t++) _bed.Step(1);
                _bed.ClearInput(cat);
                _bed.Place(cat, 2.8f, 5f);
                _bed.StepSeconds(_bed.Tuning.BoxHitGap + 0.1f);
            }

            Assert.AreEqual(cat, _bed.First(SimEventType.BoxCollapse).Actor, "전제: 무너졌다");
            Assert.AreEqual(0, _bed.Count(SimEventType.ChokePassed), "전제: 아직 아무도 안 지났다");
        }

        private void PassChoke(float x)
        {
            _bed.Place(Runner, x, SimBed.ChokeY - 2f);
            _bed.SetInput(Runner, 0f, 1f, false);
            StepUntil(SimEventType.ChokePassed);
        }

        private Mover FindBoot()
        {
            for (int i = 0; i < _bed.World.MoverSlots; i++)
            {
                Mover mover = _bed.World.GetMover(i);
                if (mover != null && mover.Kind == MoverKind.Boot && mover.Phase == HazardPhase.Active) return mover;
            }

            return null;
        }

        private void StepUntil(SimEventType type)
        {
            int before = _bed.Count(type);
            for (int i = 0; i < Patience && _bed.Count(type) == before; i++) _bed.Step(1);
            Assert.Greater(_bed.Count(type), before, "사건이 나지 않았다: " + type);
        }
    }
}
