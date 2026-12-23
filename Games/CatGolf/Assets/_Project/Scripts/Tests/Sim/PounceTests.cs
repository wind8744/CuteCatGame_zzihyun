using NUnit.Framework;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Tests.Sim
{
    /// <summary>덮치기의 규칙 (허브 §6.3).</summary>
    public sealed class PounceTests
    {
        [Test]
        public void Pounce_BeforeReadyTime_IsNotPossible()
        {
            Stroke stroke = Begin(GolfBed.Room(), 3);
            int ready = SimClock.ToTicks(0.35);

            for (int tick = 0; tick < ready; tick++)
            {
                Assert.IsFalse(stroke.TryPounce(PounceInput.Catch), "틱 " + tick);
                stroke.Tick();
            }

            Assert.IsTrue(stroke.CanPounce);
        }

        [Test]
        public void Pounce_WhenBallIsOutOfReach_IsNotPossible()
        {
            Field field = GolfBed.Room();
            Assert.IsTrue(field.CanLeap(0, 2, 0, 4.29));
            Assert.IsFalse(field.CanLeap(0, 2, 0, 4.31));
        }

        [Test]
        public void Pounce_ThroughHighWallOrFoilOrMochi_IsNotPossible_ButOverLowWallAndWaterIs()
        {
            Assert.IsFalse(GolfBed.Room("wall high -5 5 5 5").CanLeap(0, 4, 0, 6));
            Assert.IsFalse(GolfBed.Room("foil rect -5 4.8 5 5.2").CanLeap(0, 4, 0, 6));
            Assert.IsFalse(GolfBed.Room("mochi 0 5 0.6").CanLeap(0, 4, 0, 6));
            Assert.IsTrue(GolfBed.Room("wall low -5 5 5 5").CanLeap(0, 4, 0, 6));
            Assert.IsTrue(GolfBed.Room("water rect -5 4.8 5 5.2").CanLeap(0, 4, 0, 6));
        }

        [Test]
        public void Bat_ReachesBallAfterLeap_AndKeepsItsSpeed()
        {
            Field field = GolfBed.Room();
            Stroke stroke = BeginReady(field, 9);
            int contact = stroke.CurrentTick + SimClock.ToTicks(0.2);
            BallState expected = stroke.BallAt(contact);

            Assert.IsTrue(stroke.TryPounce(PounceInput.BatToward(1, 0)));
            Assert.IsTrue(stroke.HasPounced);
            stroke.RunTo(contact);

            Assert.AreEqual(contact, stroke.ContactTick);
            Assert.AreEqual(expected.X, stroke.Ball.X);
            Assert.AreEqual(expected.Y, stroke.Ball.Y);
            Assert.AreEqual(GolfBed.Speed(expected), stroke.Ball.VelocityX, 1e-9);
            Assert.AreEqual(BallTouch.Paw, stroke.Ball.Touch);
            Assert.AreEqual(SimClock.ToTicks(0.35), stroke.Ball.AirTicks);
        }

        [Test]
        public void Bat_OnSlowBall_GivesTheLeastSpeed()
        {
            Field field = GolfBed.Room();

            Assert.AreEqual(field.Tuning.BatMinSpeed, field.Bat(BallState.At(0, 5, 0, 0.3), 1, 0).VelocityX, 1e-9);
        }

        [Test]
        public void Catch_LeavesBallWhereThePawLanded()
        {
            Stroke stroke = BeginReady(GolfBed.Room(), 9);
            BallState expected = stroke.BallAt(stroke.CurrentTick + stroke.LeapTicks);

            stroke.TryPounce(PounceInput.Catch);
            stroke.RunTo(stroke.LastTick);

            Assert.AreEqual(BallEnd.Stopped, stroke.End);
            Assert.AreEqual(expected.X, stroke.BallAt(stroke.LastTick).X);
            Assert.AreEqual(expected.Y, stroke.BallAt(stroke.LastTick).Y);
        }

        [Test]
        public void Catch_OverTheCup_IsADunk_AtAnySpeed()
        {
            Field field = GolfBed.Hole("size 10 20 / par 2 / tee 0 2 / cup 0 6");
            var track = new BallTrack();

            Stroke.Resolve(field, BallState.At(0.3, 6, 0, 7), PounceInput.Catch, track, 0);

            Assert.AreEqual(BallEnd.Holed, track.End);
        }

        [Test]
        public void Pounce_SecondTimeInOneStroke_IsNotPossible()
        {
            Stroke stroke = BeginReady(GolfBed.Room(), 9);
            stroke.TryPounce(PounceInput.BatToward(0, 1));

            while (stroke.Tick()) Assert.IsFalse(stroke.CanPounce, "틱 " + stroke.CurrentTick);

            stroke.Begin(0, 2, GolfBed.Shot(90, 9));
            Assert.IsFalse(stroke.HasPounced, "다음 타에는 다시 한 번이 있다");
        }

        [Test]
        public void Press_BeforeCatIsReady_AimsFromTheFirstPossibleTick()
        {
            Stroke stroke = Begin(GolfBed.Room(), 9);
            stroke.PressPounce();
            Assert.IsFalse(stroke.IsAimingPounce);

            while (!stroke.CanPounce) stroke.Tick();
            Assert.IsTrue(stroke.IsAimingPounce);
            Assert.IsTrue(stroke.ReleasePounce(PounceInput.BatToward(1, 0)));

            Stroke other = BeginReady(GolfBed.Room(), 9);
            other.TryPounce(PounceInput.BatToward(1, 0));
            stroke.RunTo(stroke.LastTick);
            other.RunTo(other.LastTick);
            Assert.AreEqual(other.LastTick, stroke.LastTick);
            Assert.AreEqual(other.Ball.X, stroke.Ball.X, "미리 누르기는 되는 순간 누른 것과 같다");
        }

        [Test]
        public void Release_WhenPounceIsNotPossible_KeepsTheChance()
        {
            Stroke stroke = Begin(GolfBed.Room(), 9);
            stroke.PressPounce();

            Assert.IsFalse(stroke.ReleasePounce(PounceInput.Catch));

            Assert.IsFalse(stroke.HasPounced);
            while (!stroke.CanPounce) stroke.Tick();
            Assert.IsTrue(stroke.TryPounce(PounceInput.Catch));
        }

        [Test]
        public void Cancel_WhileHolding_KeepsTheChance()
        {
            Stroke stroke = BeginReady(GolfBed.Room(), 9);
            stroke.PressPounce();

            stroke.CancelPounce();

            Assert.IsFalse(stroke.ReleasePounce(PounceInput.Catch));
            Assert.IsTrue(stroke.CanPounce);
        }

        [Test]
        public void Nabi_AfterPounceBesideHer_KeepsResting()
        {
            // 나비가 친 공을 곧바로 덮쳐 쳐도, 쉬는 1초 동안은 나비가 또 치지 않는다
            Field field = GolfBed.Room("nabi 0 5 0.8 0 6");
            BallState ball = BallState.At(0, 5, 6, 0);
            ball.NabiRestTicks = 50;

            BallState hit = field.Bat(ball, 0, 1);

            Assert.AreEqual(50, hit.NabiRestTicks);
        }

        private static Stroke Begin(Field field, double range)
        {
            Stroke stroke = GolfBed.StrokeOn(field);
            stroke.Begin(0, 2, GolfBed.Shot(90, range));
            return stroke;
        }

        private static Stroke BeginReady(Field field, double range)
        {
            Stroke stroke = Begin(field, range);
            while (!stroke.CanPounce) Assert.IsTrue(stroke.Tick(), "덮칠 때가 오지 않았다");
            return stroke;
        }
    }
}
