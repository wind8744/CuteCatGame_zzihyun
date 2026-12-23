using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Localization.Tables;
using Object = UnityEngine.Object;

namespace CatGames.Core.Localization.Editor.Tests
{
    /// <summary>문구 표 채우기의 두 가지: 빠진 키만 더하기와 원천에 맞추기. 에셋으로 저장하지 않은 표로 본다.</summary>
    public sealed class TextTablesTests
    {
        private SharedTableData _shared;
        private StringTable _table;

        private static TextLine[] Lines => new[] { new TextLine("a", ("ko", "가"), ("en", "A")), new TextLine("b", ("ko", "나"), ("en", "B")) };

        [SetUp]
        public void SetUp()
        {
            _shared = ScriptableObject.CreateInstance<SharedTableData>();
            _shared.TableCollectionName = "TextTablesTests";
            _table = ScriptableObject.CreateInstance<StringTable>();
            _table.SharedData = _shared;
            _table.LocaleIdentifier = "ko";
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_table);
            Object.DestroyImmediate(_shared);
        }

        [Test]
        public void Fill_AddsMissingKeysAndKeepsEditedText()
        {
            _table.AddEntry("a", "고친 글");
            var kept = new List<string>();

            Assert.IsTrue(TextTables.Fill(_table, Lines, kept));

            Assert.AreEqual("고친 글", _table.GetEntry("a").Value);
            Assert.AreEqual("나", _table.GetEntry("b").Value);
            CollectionAssert.AreEqual(new[] { "ko/a" }, kept);
            Assert.IsFalse(TextTables.Fill(_table, Lines, new List<string>()), "다시 채우면 바뀌는 것이 없다");
        }

        [Test]
        public void Overwrite_FollowsTheLinesAndKeepsTheKeyIds()
        {
            long id = _table.AddEntry("a", "옛 글").KeyId;

            Assert.IsTrue(TextTables.Overwrite(_table, Lines));

            Assert.AreEqual("가", _table.GetEntry("a").Value);
            Assert.AreEqual(id, _table.GetEntry("a").KeyId);
            Assert.IsFalse(TextTables.Overwrite(_table, Lines), "이미 맞으면 바뀌는 것이 없다");
        }

        [Test]
        public void Tables_ThatDoNotExist_Throw()
        {
            Assert.Throws<InvalidOperationException>(() => TextTables.AddMissing("NoSuchTable", Lines));
            Assert.Throws<InvalidOperationException>(() => TextTables.Write("NoSuchTable", Lines));
        }

        [Test]
        public void Line_WithBlankOrMissingText_Throws()
        {
            Assert.Throws<ArgumentException>(() => new TextLine("a", ("ko", " ")));
            Assert.Throws<KeyNotFoundException>(() => new TextLine("a", ("ko", "가")).Get("en"));
        }

        [Test]
        public void Plan_WithoutItsFallbackLanguage_Throws()
        {
            var korean = new LocaleFont("ko", "Assets/None.asset");

            Assert.Throws<ArgumentException>(() => new LocalizationPlan("Assets/L", "T", "A", "font.ui", "en", korean));
            Assert.AreEqual("Assets/L/Locales/Locale_ko.asset", new LocalizationPlan("Assets/L", "T", "A", "font.ui", "ko", korean).LocalePath("ko"));
        }
    }
}
