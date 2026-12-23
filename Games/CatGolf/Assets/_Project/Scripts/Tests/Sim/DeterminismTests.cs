using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using CatGames.CatGolf.Bots;
using CatGames.CatGolf.Sim;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatGolf.Tests.Sim
{
    /// <summary>같은 입력이면 어디서나 같은 상태이고, 틱은 할당하지 않는다 (허브 §16.3).</summary>
    public sealed class DeterminismTests
    {
        // Unity 밖에서 `Tools/HoleRunner/run.sh hash` 로 뽑은 지문. 규칙이나 수치, 홀을 바꾸면 다시 뽑아 함께 올린다.
        private const string GoldenFile = "Assets/_Project/Scripts/Tests/Sim/Data/Fingerprints.txt";

        [Test]
        public void States_OnEveryHole_MatchTheOnesFromDotNet()
        {
            var found = new List<string>();
            foreach ((string name, Field field, WalkMap map) in GolfBed.Fields()) found.Add(name + " 0x" + Fingerprint.Of(field, map).ToString("X16"));

            string[] golden = File.ReadAllText(GoldenFile).Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            CollectionAssert.AreEqual(golden, found);
        }

        [Test]
        public void States_FromReusedObjects_AreTheSameAsFromFreshOnes()
        {
            Field field = GolfBed.Hole(BusiestHole());
            var map = new WalkMap(field);
            ulong first = Fingerprint.Of(field, map);

            Assert.AreEqual(first, Fingerprint.Of(field, map));
            Assert.AreEqual(first, Fingerprint.Of(field, new WalkMap(field)));
        }

        [Test]
        public void Tick_WithPounce_DoesNotAllocate()
        {
            Field field = GolfBed.Hole(BusiestHole());
            var session = new HoleSession(field, new WalkMap(field));
            ShotInput shot = GolfBed.Shot(80, 9);
            TestDelegate stroke = () =>
            {
                session.Restart();
                session.Tap(shot);
                while (session.Tick())
                {
                    if (session.IsRolling && session.Stroke.CanPounce) session.TryPounce(PounceInput.BatToward(0, 1));
                }
            };
            stroke();
            Assert.IsTrue(session.Stroke.HasPounced);

            Assert.That(stroke, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Preview_WhileAiming_DoesNotAllocate()
        {
            Field field = GolfBed.Hole(BusiestHole());
            var preview = new ShotPreview(field, new WalkMap(field));
            TestDelegate aim = () =>
            {
                for (int i = 0; i < 60; i++) preview.Compute(field.Hole.TeeX, field.Hole.TeeY, new ShotInput((ushort)(i * 997), 9000));
            };
            aim();

            Assert.That(aim, Is.Not.AllocatingGCMemory());
        }

        // 장치를 가장 많이 쓰는 홀
        private static string BusiestHole()
        {
            foreach (KeyValuePair<string, string> hole in GolfBed.Holes())
            {
                if (hole.Key.StartsWith("35_", StringComparison.Ordinal)) return hole.Value;
            }

            throw new FileNotFoundException("35번 홀이 없다");
        }
    }
}
