using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using CatGames.CatGolf.Bots;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Tests.Sim
{
    /// <summary>홀의 글과 수치의 글 읽기 (허브 §16.2).</summary>
    public sealed class HoleTextTests
    {
        [Test]
        public void Holes_InRepository_AreThirtySixAndOpen()
        {
            List<KeyValuePair<string, string>> holes = GolfBed.Holes().ToList();

            Assert.AreEqual(36, holes.Count);
            foreach (KeyValuePair<string, string> hole in holes)
            {
                HoleData data = HoleText.Parse(hole.Value);
                Assert.That(data.Par, Is.InRange(2, 5), hole.Key);
                Assert.IsNotEmpty(data.Walls, hole.Key);
                foreach (string gimmick in HoleGimmicks.Of(hole.Value)) Assert.DoesNotThrow(() => HoleText.Parse(HoleGimmicks.Without(hole.Value, gimmick)), hole.Key + " " + gimmick);
            }
        }

        [Test]
        public void Holes_Together_UseEveryGimmick()
        {
            List<HoleData> holes = GolfBed.Holes().Select(hole => HoleText.Parse(hole.Value)).ToList();

            foreach (ZoneKind kind in Enum.GetValues(typeof(ZoneKind)))
            {
                Assert.IsTrue(holes.Any(hole => hole.Zones.Any(zone => zone.Kind == kind)), kind.ToString());
            }

            Assert.IsTrue(holes.Any(hole => hole.Walls.Any(wall => !wall.IsHigh)));
            Assert.IsTrue(holes.Any(hole => hole.Mochis.Length > 0));
            Assert.IsTrue(holes.Any(hole => hole.Nabis.Length > 0));
            Assert.IsTrue(holes.Any(hole => hole.Kkamis.Length > 0));
            Assert.IsTrue(holes.Any(hole => hole.Boxes.Length > 0));
        }

        [Test]
        public void Parse_SlashAndNewLine_AreTheSame()
        {
            HoleData one = HoleText.Parse("size 9 13 / par 3 / tee 1 2 / cup 3 4 / wall high 0 0 1 0 1 1 close");
            HoleData many = HoleText.Parse("size 9 13\npar 3 # 파\ntee 1 2\n\ncup 3 4\nwall high 0 0 1 0 1 1 close\n");

            Assert.AreEqual(3, one.Walls.Length);
            Assert.AreEqual(one.Walls, many.Walls);
            Assert.AreEqual(one.CupY, many.CupY);
        }

        [Test]
        public void Without_TakesOutOneKind_AndTheStandInTakesItsPlace()
        {
            const string Text = "size 9 13 / tee 1 2 / cup 3 4 / ! wall low 0 5 1 5 / ? wall high 0 5 1 5 # 책\nnabi 1 8 0.8 0 5\nnabi 3 8 0.8 0 5";

            CollectionAssert.AreEqual(new[] { HoleGimmicks.LowWall, "nabi" }, HoleGimmicks.Of(Text));
            Assert.IsFalse(HoleText.Parse(Text).Walls.Single().IsHigh);
            HoleData raised = HoleText.Parse(HoleGimmicks.Without(Text, HoleGimmicks.LowWall));
            Assert.IsTrue(raised.Walls.Single().IsHigh);
            Assert.AreEqual(2, raised.Nabis.Length);
            HoleData lonely = HoleText.Parse(HoleGimmicks.Without(Text, "nabi"));
            Assert.IsFalse(lonely.Walls.Single().IsHigh, "내세운 장치가 그대로면 대역은 안 들어온다");
            Assert.IsEmpty(lonely.Nabis);
        }

        [TestCase("tee 1 2 / cup 3 4")]
        [TestCase("size 9 13 / tee 1 2")]
        [TestCase("size 9 13 / tee 1 2 / cup 3 4 / sofa 1 2")]
        [TestCase("size 9 13 / tee 1 / cup 3 4")]
        [TestCase("size 9 13 / tee 1 x / cup 3 4")]
        [TestCase("size 9 13 / tee 1 2 / cup 3 4 / wall high 1 2 3")]
        [TestCase("size 9 13 / tee 1 2 / cup 3 4 / water rect 3 3 1 1")]
        public void Parse_BadText_Throws(string text)
        {
            Assert.Throws<FormatException>(() => HoleText.Parse(text));
        }

        [Test]
        public void Tuning_WithUnknownOrMissingName_Throws()
        {
            Assert.Throws<FormatException>(() => ShotTuningText.Parse("BallRadius = 0.2"));
            Assert.Throws<FormatException>(() => ShotTuningText.Parse("BallColor = 2"));
        }
    }
}
