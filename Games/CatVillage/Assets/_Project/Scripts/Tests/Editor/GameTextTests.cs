using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>GameText 의 순수 조회. 메모리에 만든 표로 본다 (LocalizationSettings 를 건드리지 않는다).</summary>
    public sealed class GameTextTests
    {
        private const string PlainKey = "test.plain";
        private const string PairKey = "test.pair";
        private const string SwappedKey = "test.swapped";
        private const string SingleKey = "test.single";

        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _created.Count; i++)
            {
                Object.DestroyImmediate(_created[i]);
            }

            _created.Clear();
        }

        [Test]
        public void Get_WithKnownKey_ReturnsText()
        {
            StringTable table = CreateTable();

            Assert.AreEqual("Hello", GameText.Get(table, PlainKey));
        }

        [Test]
        public void Get_WithMissingKey_ReturnsKeyAndWarns()
        {
            StringTable table = CreateTable();
            LogAssert.Expect(LogType.Warning, new Regex("MissingText"));

            Assert.AreEqual("test.missing", GameText.Get(table, "test.missing"));
        }

        [Test]
        public void Get_WithNullTable_Throws()
        {
            Assert.Throws<System.ArgumentNullException>(() => GameText.Get(null, PlainKey));
        }

        [Test]
        public void Format_WithTwoArguments_FillsInOrder()
        {
            StringTable table = CreateTable();

            Assert.AreEqual("Spring 3", GameText.Format(table, PairKey, "Spring", "3"));
            Assert.AreEqual("Got 5", GameText.Format(table, SingleKey, "5"));
        }

        [Test]
        public void Format_WithSwappedPlaceholders_FollowsPattern()
        {
            StringTable table = CreateTable();

            // 언어에 따라 자리표시의 순서가 바뀌어도 인자의 순서는 같다.
            Assert.AreEqual("day 3 of Spring", GameText.Format(table, SwappedKey, "Spring", "3"));
        }

        [Test]
        public void Format_UnderArabicCulture_KeepsArguments()
        {
            StringTable table = CreateTable();
            CultureInfo previous = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = new CultureInfo("ar-SA");
            try
            {
                Assert.AreEqual("12 34", GameText.Format(table, PairKey, "12", "34"));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
        }

        private StringTable CreateTable()
        {
            var shared = ScriptableObject.CreateInstance<SharedTableData>();
            var table = ScriptableObject.CreateInstance<StringTable>();
            _created.Add(shared);
            _created.Add(table);
            table.SharedData = shared;
            table.LocaleIdentifier = new LocaleIdentifier(TestStrings.EnglishCode);
            table.AddEntry(PlainKey, "Hello");
            table.AddEntry(PairKey, "{0} {1}");
            table.AddEntry(SwappedKey, "day {1} of {0}");
            table.AddEntry(SingleKey, "Got {0}");
            return table;
        }
    }
}
