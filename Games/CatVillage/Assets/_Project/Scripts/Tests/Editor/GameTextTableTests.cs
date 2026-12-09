using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Tables;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 빌더가 채운 GameText 표가 구조와 원천(에셋)과 맞는지 본다. 영어의 기대값은 에셋에서, 키는 TextKeys 에서 온다.
    /// 값이 틀리면 표가 아니라 빌더(PlaceholderStrings)를 고치고 다시 돌린다.
    /// </summary>
    public sealed class GameTextTableTests
    {
        private const string DataFolder = "Assets/_Project/Data";
        private const string CatalogAssetPath = DataFolder + "/SO_ItemCatalog_Main.asset";
        private const string FestivalSettingsAssetPath = DataFolder + "/SO_FestivalSettings_Main.asset";
        private const string AlmanacSettingsAssetPath = DataFolder + "/SO_AlmanacSettings_Main.asset";
        private const string ResidentAssetPrefix = DataFolder + "/SO_Resident_";
        private const string AssetExtension = ".asset";
        private const string ItemNamePrefix = "name.item.";
        private const string PetNamePrefix = "name.pet.";
        private const string CatNamePrefix = "name.cat.";
        private const string NoticePrefix = "notice.";
        private const string SummaryLinePrefix = "summary.line.";
        private const int SummaryLineCount = 12;
        private const int ResidentCount = 3;
        private const string KeyPattern = @"^[a-z][A-Za-z0-9]*(\.[A-Za-z0-9]+)+$";
        private const string FamilyPattern =
            @"^(name\.(item|pet|cat)\.[A-Za-z]+|dialogue\.[A-Z][A-Za-z]+(\.gift)?\.\d+|almanac\.tab\.\d+|work\.job\.[A-Za-z]+)$";
        private const string PlaceholderPattern = @"\{\d+\}";

        [Test]
        public void Keys_InTable_MatchKeyPattern()
        {
            var pattern = new Regex(KeyPattern);
            foreach (SharedTableData.SharedTableEntry entry in TestStrings.Collection().SharedData.Entries)
            {
                Assert.IsTrue(pattern.IsMatch(entry.Key), "키의 꼴이 틀렸다: " + entry.Key);
            }
        }

        [Test]
        public void Entries_InEveryLocale_AreNotEmpty()
        {
            // 빈 값은 패키지가 화면에 "No translation found ..." 로 그린다 (예외가 아니다).
            foreach (string code in TestStrings.LocaleCodes())
            {
                StringTable table = TestStrings.Table(code);
                foreach (SharedTableData.SharedTableEntry shared in table.SharedData.Entries)
                {
                    StringTableEntry entry = table.GetEntry(shared.Key);
                    Assert.IsNotNull(entry, code + " 표에 키가 없다: " + shared.Key);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(entry.Value), code + " 표의 글자가 비었다: " + shared.Key);
                }
            }
        }

        [Test]
        public void Placeholders_InEveryLocale_MatchEnglish()
        {
            Dictionary<string, string> english = TestStrings.Texts(TestStrings.EnglishCode);
            foreach (string code in TestStrings.LocaleCodes())
            {
                foreach (KeyValuePair<string, string> pair in TestStrings.Texts(code))
                {
                    CollectionAssert.AreEquivalent(
                        PlaceholdersOf(english[pair.Key]),
                        PlaceholdersOf(pair.Value),
                        code + " 의 자리표시가 영어와 다르다: " + pair.Key);

                    // {0} {1} 말고 남는 중괄호가 없다 (서식·이스케이프를 쓰지 않는다).
                    string rest = Regex.Replace(pair.Value, PlaceholderPattern, string.Empty);
                    Assert.AreEqual(-1, rest.IndexOfAny(new[] { '{', '}' }), code + " 에 짝 없는 중괄호가 있다: " + pair.Key);
                }
            }
        }

        [Test]
        public void English_Texts_ArePrintableAscii()
        {
            foreach (KeyValuePair<string, string> pair in TestStrings.Texts(TestStrings.EnglishCode))
            {
                foreach (char c in pair.Value)
                {
                    Assert.IsTrue(c >= ' ' && c <= '~', "영어 글자가 인쇄 가능한 ASCII 가 아니다: " + pair.Key);
                }
            }
        }

        [Test]
        public void TextKeys_Constants_AreAllInTable()
        {
            Dictionary<string, string> english = TestStrings.Texts(TestStrings.EnglishCode);
            foreach (string key in ConstantKeys())
            {
                Assert.IsTrue(english.ContainsKey(key), "TextKeys 의 키가 표에 없다: " + key);
            }
        }

        [Test]
        public void Table_Keys_AreConstantsOrKnownFamilies()
        {
            var constants = new HashSet<string>(ConstantKeys());
            var family = new Regex(FamilyPattern);
            foreach (string key in TestStrings.Texts(TestStrings.EnglishCode).Keys)
            {
                Assert.IsTrue(constants.Contains(key) || family.IsMatch(key), "TextKeys 에도 알려진 무리에도 없는 키다: " + key);
            }
        }

        [Test]
        public void English_ItemNames_MatchFormatNameOfEveryItemAsset()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogAssetPath);
            Assert.IsNotNull(catalog, "카탈로그가 없다: " + CatalogAssetPath);
            Dictionary<string, string> english = TestStrings.Texts(TestStrings.EnglishCode);

            int itemKeys = 0;
            foreach (string key in english.Keys)
            {
                if (key.StartsWith(ItemNamePrefix, StringComparison.Ordinal))
                {
                    itemKeys++;
                }
            }

            Assert.AreEqual(catalog.ItemCount, itemKeys, "아이템의 수와 이름 키의 수가 다르다");
            for (int i = 0; i < catalog.ItemCount; i++)
            {
                string id = catalog.GetItem(i).Id;
                Assert.IsTrue(english.TryGetValue(TextKeys.ItemName(id), out string text), "이름이 없다: " + id);
                Assert.AreEqual(AlmanacPanel.FormatName(id), text, "이름이 FormatName 과 다르다: " + id);
            }
        }

        [Test]
        public void English_PetAndCatNames_MatchIds()
        {
            Dictionary<string, string> english = TestStrings.Texts(TestStrings.EnglishCode);
            var almanac = AssetDatabase.LoadAssetAtPath<AlmanacSettings>(AlmanacSettingsAssetPath);
            Assert.IsNotNull(almanac, "도감 설정이 없다");
            Assert.AreEqual(almanac.PetCount, CountKeys(english, PetNamePrefix), "애완동물의 수와 이름 키의 수가 다르다");
            for (int i = 0; i < almanac.PetCount; i++)
            {
                string id = almanac.GetPet(i).Id;
                Assert.IsTrue(english.TryGetValue(TextKeys.PetName(id), out string text), "이름이 없다: " + id);
                Assert.AreEqual(AlmanacPanel.FormatName(id), text);
            }

            Assert.AreEqual(ResidentCount, CountKeys(english, CatNamePrefix), "주민의 수와 이름 키의 수가 다르다");
            foreach (string id in ResidentIds())
            {
                Assert.IsTrue(english.TryGetValue(TextKeys.CatName(id), out string text), "이름이 없다: " + id);
                Assert.AreEqual(id, text, "주민의 영어 이름은 id 다");
            }
        }

        [Test]
        public void English_DialogueLines_MatchResidentAssets()
        {
            Dictionary<string, string> english = TestStrings.Texts(TestStrings.EnglishCode);
            foreach (string id in ResidentIds())
            {
                var resident = AssetDatabase.LoadAssetAtPath<ResidentDefinition>(ResidentAssetPrefix + id + AssetExtension);
                Assert.IsNotNull(resident, "주민 에셋이 없다: " + id);
                Assert.AreEqual(id, resident.Id);

                var serialized = new SerializedObject(resident);
                SerializedProperty lines = serialized.FindProperty("_lines");
                SerializedProperty gifts = serialized.FindProperty("_giftLines");
                for (int i = 0; i < lines.arraySize; i++)
                {
                    Assert.AreEqual(lines.GetArrayElementAtIndex(i).stringValue, english[TextKeys.Dialogue(id, i)], id + " 대사 " + i);
                }

                for (int i = 0; i < gifts.arraySize; i++)
                {
                    Assert.AreEqual(gifts.GetArrayElementAtIndex(i).stringValue, english[TextKeys.GiftLine(id, i)], id + " 선물 대사 " + i);
                }

                // 표에 에셋에 없는 대사가 남아 있지 않다.
                string prefix = "dialogue." + id + ".";
                Assert.AreEqual(lines.arraySize + gifts.arraySize, CountKeys(english, prefix), id + " 의 대사 키의 수");
            }
        }

        [Test]
        public void English_FestivalTitles_MatchFestivalAsset()
        {
            var settings = AssetDatabase.LoadAssetAtPath<FestivalSettings>(FestivalSettingsAssetPath);
            Assert.IsNotNull(settings, "축제 설정이 없다");
            Dictionary<string, string> english = TestStrings.Texts(TestStrings.EnglishCode);
            foreach (Season season in Enum.GetValues(typeof(Season)))
            {
                Assert.AreEqual(settings.GetFestival(season).Title, english[TextKeys.FestivalTitle(season)], season.ToString());
            }
        }

        [Test]
        public void English_AlmanacTabs_MatchAlmanacAsset()
        {
            var settings = AssetDatabase.LoadAssetAtPath<AlmanacSettings>(AlmanacSettingsAssetPath);
            Assert.IsNotNull(settings, "도감 설정이 없다");
            Dictionary<string, string> english = TestStrings.Texts(TestStrings.EnglishCode);
            Assert.AreEqual(settings.CategoryCount, CountKeys(english, "almanac.tab."), "분류의 수와 탭 키의 수가 다르다");
            for (int i = 0; i < settings.CategoryCount; i++)
            {
                Assert.AreEqual(settings.GetCategory(i).Title, english[TextKeys.AlmanacTab(i)], "탭 " + i);
            }
        }

        [Test]
        public void Notices_InEveryLocale_AreDistinct()
        {
            // 자리표시 없는 안내가 서로 달라야 NoticeHud 가 글자로 어느 안내인지 가를 수 있다 (둘 이상의 키가 같은 글자면 안 된다).
            foreach (string code in TestStrings.LocaleCodes())
            {
                var seen = new Dictionary<string, string>();
                foreach (KeyValuePair<string, string> pair in TestStrings.Texts(code))
                {
                    if (!pair.Key.StartsWith(NoticePrefix, StringComparison.Ordinal) || Regex.IsMatch(pair.Value, PlaceholderPattern))
                    {
                        continue;
                    }

                    Assert.IsTrue(seen.TryAdd(pair.Value, pair.Key), code + " 에서 안내의 글자가 겹친다: " + Owner(seen, pair.Value) + ", " + pair.Key);
                }
            }
        }

        [Test]
        public void SummaryLines_InEveryLocale_AreDistinct()
        {
            // DaySummary 는 글자가 같은 줄을 합친다.
            foreach (string code in TestStrings.LocaleCodes())
            {
                var seen = new Dictionary<string, string>();
                foreach (KeyValuePair<string, string> pair in TestStrings.Texts(code))
                {
                    if (pair.Key.StartsWith(SummaryLinePrefix, StringComparison.Ordinal))
                    {
                        Assert.IsTrue(seen.TryAdd(pair.Value, pair.Key), code + " 에서 정산 줄의 글자가 겹친다: " + Owner(seen, pair.Value) + ", " + pair.Key);
                    }
                }

                Assert.AreEqual(SummaryLineCount, seen.Count, code + " 의 정산 줄의 수");
            }
        }

        // 주민의 id 는 로스터의 순서다 (Docs/cat-roster.md). 호출마다 새 배열.
        private static string[] ResidentIds()
        {
            return new[] { "Mochi", "Nabi", "Kkami" };
        }

        private static List<string> ConstantKeys()
        {
            var keys = new List<string>();
            foreach (FieldInfo field in typeof(TextKeys).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (field.IsLiteral && field.FieldType == typeof(string))
                {
                    keys.Add((string)field.GetRawConstantValue());
                }
            }

            return keys;
        }

        private static string Owner(Dictionary<string, string> seen, string text)
        {
            return seen.TryGetValue(text, out string owner) ? owner : string.Empty;
        }

        private static List<string> PlaceholdersOf(string text)
        {
            var found = new List<string>();
            foreach (Match match in Regex.Matches(text, PlaceholderPattern))
            {
                found.Add(match.Value);
            }

            return found;
        }

        private static int CountKeys(Dictionary<string, string> texts, string prefix)
        {
            int count = 0;
            foreach (string key in texts.Keys)
            {
                if (key.StartsWith(prefix, StringComparison.Ordinal))
                {
                    count++;
                }
            }

            return count;
        }
    }
}
