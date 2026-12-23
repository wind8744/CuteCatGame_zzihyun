using System.Collections.Generic;
using NUnit.Framework;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Tests.Sim
{
    /// <summary>한 홀의 진행과 입력 기록 (허브 §6.5, §16.3).</summary>
    public sealed class SessionTests
    {
        private const string Pond = "size 10 20 / par 3 / tee 0 2 / cup 0 12 / water rect -4 6 4 8";

        [Test]
        public void Ball_InWater_ComesBackToWhereItWasHit()
        {
            HoleSession session = Open(Pond);

            Play(session, GolfBed.Shot(0, 1));
            double x = session.BallX;
            Play(session, GolfBed.Shot(90, 8));

            Assert.AreEqual(BallEnd.Water, session.Stroke.End);
            Assert.Greater(x, 0.8);
            Assert.AreEqual(x, session.BallX);
            Assert.AreEqual(2, session.Strokes, "벌타는 없다");
            Assert.IsTrue(session.CanTap);
        }

        [Test]
        public void Tap_WhileRollingOrAfterHoled_IsRefused()
        {
            HoleSession session = Open("size 10 20 / par 2 / tee 0 2 / cup 0 6");

            Assert.IsTrue(session.Tap(GolfBed.Shot(90, 4.5)));
            Assert.IsFalse(session.Tap(GolfBed.Shot(90, 4.5)));
            while (session.Tick())
            {
            }

            Assert.IsTrue(session.IsHoled);
            Assert.IsFalse(session.Tap(GolfBed.Shot(90, 4.5)));
            Assert.AreEqual(1, session.Strokes);
        }

        [Test]
        public void Restart_ClearsEverything()
        {
            HoleSession session = Open(Pond);
            ulong fresh = session.Hash;
            Play(session, GolfBed.Shot(0, 1));
            session.Tap(GolfBed.Shot(0, 1));

            session.Restart();

            Assert.AreEqual(0, session.BallX);
            Assert.AreEqual(0, session.Strokes);
            Assert.AreEqual(0, session.Records.Count);
            Assert.AreEqual(fresh, session.Hash);
            Assert.IsTrue(session.CanTap);
        }

        [Test]
        public void Replay_OfRecordedInputs_GivesTheSameStates()
        {
            foreach ((string name, Field field, WalkMap map) in GolfBed.Fields())
            {
                var session = new HoleSession(field, map);
                int number = 0;
                foreach (ShotInput shot in GolfBed.Spread(12))
                {
                    if (session.IsHoled) break;
                    session.Tap(shot);
                    int wait = 7 * number++ % 20;
                    while (session.Tick())
                    {
                        if (session.IsRolling && session.Stroke.CanPounce && wait-- <= 0) session.TryPounce(PounceInput.BatAtAngle(number));
                    }
                }

                var records = new List<StrokeRecord>(session.Records);
                var again = new HoleSession(field, map);

                Assert.IsTrue(HoleReplay.Run(again, records), name);
                Assert.AreEqual(session.Hash, again.Hash, name);
                Assert.AreEqual(session.BallX, again.BallX, name);
                Assert.AreEqual(session.Strokes, again.Strokes, name);
            }
        }

        [Test]
        public void Replay_WhenPounceIsNoLongerPossible_IsRefused()
        {
            HoleSession session = Open(Pond);
            var records = new List<StrokeRecord> { new StrokeRecord(GolfBed.Shot(0, 1), 3, PounceInput.Catch) };

            Assert.IsFalse(HoleReplay.Run(session, records));
        }

        private static HoleSession Open(string text)
        {
            Field field = GolfBed.Hole(text);
            return new HoleSession(field, new WalkMap(field));
        }

        private static void Play(HoleSession session, ShotInput shot)
        {
            Assert.IsTrue(session.Tap(shot));
            while (session.Tick())
            {
            }
        }
    }
}
