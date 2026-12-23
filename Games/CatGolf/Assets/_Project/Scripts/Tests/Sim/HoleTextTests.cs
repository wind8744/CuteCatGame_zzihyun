using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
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
                Assert.DoesNotThrow(() => HoleText.Parse(hole.Value, true), hole.Key);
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
        public void Parse_WithoutGimmick_SwapsMarkedLines()
        {
            const string Text = "size 9 13 / tee 1 2 / cup 3 4 / ! wall low 0 5 1 5 / ? wall high 0 5 1 5";

            Assert.IsTrue(HoleText.HasGimmick(Text));
            Assert.IsFalse(HoleText.Parse(Text).Walls.Single().IsHigh);
            Assert.IsTrue(HoleText.Parse(Text, true).Walls.Single().IsHigh);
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
