using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using CatGames.CatGolf.Bots;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Editor;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>오늘의 홀 (허브 §9.2, §16.4): 날짜로 고르기, 변형 120개의 도장과 합격 기준, 에셋.</summary>
    public sealed class DailyHoleTests
    {
        private const int Count = 120;

        // 같은 방이 다시 나오기까지의 날
        private const int LeastDaysApart = 7;

        [Test]
        public void Day_IsTheDateOnThePhone_NotTheDateInGreenwich()
        {
            var now = new DateTimeOffset(2026, 12, 31, 16, 30, 0, TimeSpan.Zero);
            TimeZoneInfo seoul = Zone(9);
            TimeZoneInfo hawaii = Zone(-10);

            Assert.AreEqual(DailyCalendar.DayOf(new DateTime(2027, 1, 1)), DailyCalendar.DayOf(now, seoul));
            Assert.AreEqual(DailyCalendar.DayOf(new DateTime(2026, 12, 31)), DailyCalendar.DayOf(now, hawaii));
            Assert.AreEqual(DailyCalendar.DayOf(now, seoul), DailyCalendar.DayOf(now.ToOffset(TimeSpan.FromHours(-3)), seoul), "같은 순간은 어떻게 적어도 같은 날이다");
        }

        [Test]
        public void Day_ChangesAtMidnightOnly()
        {
            TimeZoneInfo zone = Zone(9);
            var last = new DateTimeOffset(2026, 6, 1, 23, 59, 59, TimeSpan.FromHours(9));

            Assert.AreEqual(DailyCalendar.DayOf(last.AddHours(-23), zone), DailyCalendar.DayOf(last, zone));
            Assert.AreEqual(DailyCalendar.DayOf(last, zone) + 1, DailyCalendar.DayOf(last.AddSeconds(1), zone));
        }

        [Test]
        public void Day_OverTheNewYearAndALeapDay_GoesUpByOne()
        {
            foreach (DateTime date in new[] { new DateTime(2026, 12, 31), new DateTime(2028, 2, 28), new DateTime(2028, 2, 29), new DateTime(2099, 12, 31) })
            {
                Assert.AreEqual(DailyCalendar.DayOf(date) + 1, DailyCalendar.DayOf(date.AddDays(1)), date.ToString("yyyy-MM-dd"));
            }
        }

        [Test]
        public void Index_GoesThroughAll_ThenStartsOver()
        {
            int today = DailyCalendar.DayOf(new DateTime(2026, 12, 24));
            int[] indices = Enumerable.Range(today, Count).Select(day => DailyCalendar.IndexOf(day, Count)).ToArray();

            CollectionAssert.AreEquivalent(Enumerable.Range(0, Count), indices);
            Assert.AreEqual(indices[0], DailyCalendar.IndexOf(today + Count, Count));
            Assert.AreEqual(indices[0], DailyCalendar.IndexOf(DailyCalendar.DayOf(new DateTime(2026, 12, 24)), Count), "시계를 되돌리면 그날의 홀이 다시 나온다");
            Assert.That(DailyCalendar.IndexOf(DailyCalendar.DayOf(new DateTime(1970, 1, 1)), Count), Is.InRange(0, Count - 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => DailyCalendar.IndexOf(today, 0));
        }

        [Test]
        public void Line_WithNegativeZero_SaysZero()
        {
            Assert.AreEqual("08 same tee 0 3.4 cup -3 9.6 par 3", new DailyHole(new HoleVariant(8, false, -0.0, 3.4, -3.0, 9.6, 3)).Line);
        }

        [Test]
        public void Holes_AreAllSolvedAsTheyAreNow_AndPass()
        {
            CollectionAssert.IsEmpty(DailySource.FindFaults(Daily(), HoleSource.ReadAll(), Stamps(), File.ReadAllText(GolfPaths.ShotTuningText)));
            CollectionAssert.AreEquivalent(Daily().Select(hole => hole.Name), Stamps().Names);
        }

        [Test]
        public void Holes_AreAHundredAndTwenty_AndARoomRestsForAWeek()
        {
            List<DailyHole> holes = Daily();
            Assert.AreEqual(Count, holes.Count);
            CollectionAssert.AllItemsAreUnique(holes.Select(hole => hole.Name));
            for (int i = 0; i < Count; i++)
            {
                for (int apart = 1; apart < LeastDaysApart; apart++)
                {
                    Assert.AreNotEqual(holes[i].Variant.Number, holes[(i + apart) % Count].Variant.Number, i + "일째와 " + apart + "일 뒤");
                }
            }
        }

        [Test]
        public void Asset_HasTheHolesOfTheFileInOrder()
        {
            var asset = AssetDatabase.LoadAssetAtPath<DailySetAsset>(GolfPaths.DailySet);
            Assert.IsNotNull(asset, "에셋이 없다. 빌더를 돌린다");
            CollectionAssert.AreEqual(Daily().Select(hole => hole.Line), Enumerable.Range(0, asset.Count).Select(i => new DailyHole(asset.GetVariant(i)).Line));
            Assert.AreEqual(asset.GetVariant(3).CupX, asset.VariantOf(Count + 3).CupX);
        }

        private static List<DailyHole> Daily()
        {
            return DailyHole.Parse(File.ReadAllText(GolfPaths.DailyHoles));
        }

        private static StampBook Stamps()
        {
            return StampBook.Parse(File.ReadAllText(GolfPaths.DailyStamps));
        }

        private static TimeZoneInfo Zone(int hours)
        {
            return TimeZoneInfo.CreateCustomTimeZone("Test" + hours, TimeSpan.FromHours(hours), null, null);
        }
    }
}
