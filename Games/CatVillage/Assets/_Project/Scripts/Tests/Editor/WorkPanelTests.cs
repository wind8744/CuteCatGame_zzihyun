using System;
using System.Collections.Generic;
using System.Globalization;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>일꾼 창이 머리줄과 줄에 찍는 글자를 확인한다: 맡길 수 있는 호감도, 받는 상자의 수, 일의 상태.</summary>
    public sealed class WorkPanelTests
    {
        // 숫자를 아라비아 숫자가 아닌 글자로 적는 문화권.
        private const string OtherDigitsCultureName = "ar-SA";

        private const int StatusCount = 10;

        [Test]
        public void FormatHint_Level_IsFriendshipLevelPlus()
        {
            Assert.AreEqual("Friendship 2+", WorkPanel.FormatHint(TestStrings.English(), 2));
        }

        [Test]
        public void FormatCrate_CountAndCapacity_IsBoxSlash()
        {
            Assert.AreEqual("Box 12/60", WorkPanel.FormatCrate(TestStrings.English(), 12, 60));
            Assert.AreEqual("Box 0/60", WorkPanel.FormatCrate(TestStrings.English(), 0, 60));
        }

        [Test]
        public void FormatStatus_EveryStatus_HasItsOwnText()
        {
            Assert.AreEqual(string.Empty, WorkPanel.FormatStatus(TestStrings.English(), WorkStatus.None));
            Assert.AreEqual("Day off", WorkPanel.FormatStatus(TestStrings.English(), WorkStatus.DayOff));
            Assert.AreEqual("Worked", WorkPanel.FormatStatus(TestStrings.English(), WorkStatus.Worked));
            Assert.AreEqual("No coins", WorkPanel.FormatStatus(TestStrings.English(), WorkStatus.Unpaid));
            Assert.AreEqual("No barn", WorkPanel.FormatStatus(TestStrings.English(), WorkStatus.NoBarn));
            Assert.AreEqual("Box full", WorkPanel.FormatStatus(TestStrings.English(), WorkStatus.BoxFull));
            Assert.AreEqual("Not built", WorkPanel.FormatStatus(TestStrings.English(), WorkStatus.NoAtelier));
            Assert.AreEqual("Needs Animals", WorkPanel.FormatStatus(TestStrings.English(), WorkStatus.NoRancher));
            Assert.AreEqual("No one free", WorkPanel.FormatStatus(TestStrings.English(), WorkStatus.NoOneFree));
            Assert.AreEqual("일꾼 부족", WorkPanel.FormatStatus(TestStrings.Korean(), WorkStatus.NoOneFree));
            Assert.AreEqual("No supplies", WorkPanel.FormatStatus(TestStrings.English(), WorkStatus.NoIngredients));

            // 상태가 늘면 여기서 걸린다: None 말고는 글자가 있고 서로 다르다.
            Array statuses = Enum.GetValues(typeof(WorkStatus));
            Assert.AreEqual(StatusCount, statuses.Length, "상태의 수");
            var seen = new HashSet<string>();
            foreach (WorkStatus status in statuses)
            {
                if (status == WorkStatus.None)
                {
                    continue;
                }

                string text = WorkPanel.FormatStatus(TestStrings.English(), status);
                Assert.IsNotEmpty(text, status + " 의 글자가 비어 있다");
                Assert.IsTrue(seen.Add(text), status + " 의 글자가 다른 상태와 같다: " + text);
            }
        }

        [Test]
        public void FormatCrate_UsesInvariantDigits()
        {
            CultureInfo previous = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo(OtherDigitsCultureName);
            try
            {
                Assert.AreEqual("Box 12/60", WorkPanel.FormatCrate(TestStrings.English(), 12, 60));
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }
    }
}
