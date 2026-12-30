using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.UI;
using CatGames.Cats;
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
        private const string FurNamePrefix = "name.fur.";
        private const string FurSettingsAssetPath = DataFolder + "/SO_PlayerFurSettings_Main.asset";
        private const string NoticePrefix = "notice.";
        private const string SummaryLinePrefix = "summary.line.";
        private const int SummaryLineCount = 13;
        private const int ResidentCount = 3;

        // 주민 한 명의 대사: 단계별 열둘과 선물 셋 (영어 표와 같은 수).
        private const int ExpectedDialogueCount = 15;
        private const string KeyPattern = @"^[a-z][A-Za-z0-9]*(\.[A-Za-z0-9]+)+$";
        private const string FamilyPattern =
            @"^(name\.(item|pet|animal|cat|fur)\.[A-Za-z]+|dialogue\.[A-Z][A-Za-z]+(\.gift)?\.\d+|almanac\.tab\.\d+|work\.job\.[A-Za-z]+|notice\.atelierNeeds\.[A-Za-z]+|notice\.line\.[A-Za-z]+)$";
        private const string PlaceholderPattern = @"\{\d+\}";
        private const string RosterFolder = "Packages/com.catgames.cats/Runtime/Roster";
        private const string LatinPattern = "[A-Za-z]";
        private const string ParticlePattern = @"\}(은|는|이|가|을|를|와|과|으로|로)";
        private const string LanguageNameKey = "language.name";
        private const string SeasonNamePrefix = "season.";
        private const string DialoguePrefix = "dialogue.";
        private const string LovedGiftSuffix = ".gift.2";
        private const string EnglishNativeName = "English";
        private const string KoreanNativeName = "한국어";
        private const int FirstHangulSyllable = 0xAC00;
        private const int LastHangulSyllable = 0xD7A3;
        private const int FinalConsonantCycle = 28;
        private const int MinItemNameLength = 2;

        // 쓰지 않게 됐지만 표에 남은 키. 표에서 지우는 일은 사람이 정한다 (PlaceholderStrings 가 막는다). 지우면 여기서도 뺀다.
        private static readonly string[] s_retiredKeys = { "guide.goal.gatherItem", "guide.goal.gatherCoins", "summary.line.earned" };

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
                Assert.IsTrue(constants.Contains(key) || family.IsMatch(key) || Array.IndexOf(s_retiredKeys, key) >= 0, "TextKeys 에도 알려진 무리에도 없는 키다: " + key);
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
        public void FurNames_InEveryLocale_CoverEveryFurAndOnlyThose()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PlayerFurSettings>(FurSettingsAssetPath);
            Assert.IsNotNull(settings, "털 설정이 없다: " + FurSettingsAssetPath);
            foreach (string code in TestStrings.LocaleCodes())
            {
                Dictionary<string, string> texts = TestStrings.Texts(code);
                Assert.AreEqual(settings.Count, CountKeys(texts, FurNamePrefix), code + ": 털의 수와 이름 키의 수가 다르다");
                for (int i = 0; i < settings.Count; i++)
                {
                    string id = settings.GetFurId(i);
                    Assert.IsTrue(texts.TryGetValue(TextKeys.FurName(id), out string text), code + ": 털의 이름이 없다: " + id);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(text), code + ": 털의 이름이 비었다: " + id);
                }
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

        [Test]
        public void Korean_Texts_HaveNoLatinLettersOutsideAllowList()
        {
            var allowed = new HashSet<string>(TestStrings.KoreanLatinAllowedKeys());
            var latin = new Regex(LatinPattern);
            foreach (KeyValuePair<string, string> pair in TestStrings.Texts(TestStrings.KoreanCode))
            {
                string withoutPlaceholders = Regex.Replace(pair.Value, PlaceholderPattern, string.Empty);
                Assert.IsTrue(allowed.Contains(pair.Key) || !latin.IsMatch(withoutPlaceholders), "한국어에 영문자가 있다: " + pair.Key + " = " + pair.Value);
            }
        }

        [Test]
        public void Korean_Texts_HaveNoForbiddenSymbols()
        {
            // Jua 에 없는 기호다. 말줄임은 "..." 로 쓴다.
            char[] forbidden = { '\u2026', '\u00B7', '\u00D7', '\u2192', '\u300C', '\u300D' };
            foreach (KeyValuePair<string, string> pair in TestStrings.Texts(TestStrings.KoreanCode))
            {
                Assert.AreEqual(-1, pair.Value.IndexOfAny(forbidden), "한국어에 글꼴에 없는 기호가 있다: " + pair.Key + " = " + pair.Value);
            }
        }

        [Test]
        public void Korean_Placeholders_AreNotFollowedByParticles()
        {
            // 받침에 따라 달라지는 조사는 자리표시 바로 뒤에 두지 않는다 (이름이 바뀌면 틀린다). 예외는 받침 있는 계절 이름이 오는 키뿐이다.
            var allowed = new HashSet<string>(TestStrings.KoreanParticleAllowedKeys());
            var particle = new Regex(ParticlePattern);
            foreach (KeyValuePair<string, string> pair in TestStrings.Texts(TestStrings.KoreanCode))
            {
                Assert.IsTrue(allowed.Contains(pair.Key) || !particle.IsMatch(pair.Value), "자리표시 바로 뒤에 조사가 있다: " + pair.Key + " = " + pair.Value);
            }
        }

        [Test]
        public void Korean_SeasonNames_EndWithFinalConsonant()
        {
            // 예외 키 summary.seasonCome 이 "{0}이" 로 쓰는 전제다.
            Dictionary<string, string> korean = TestStrings.Texts(TestStrings.KoreanCode);
            foreach (Season season in Enum.GetValues(typeof(Season)))
            {
                string name = korean[SeasonNamePrefix + season];
                int last = name[name.Length - 1];
                Assert.IsTrue(last >= FirstHangulSyllable && last <= LastHangulSyllable, "계절 이름이 한글로 끝나지 않는다: " + name);
                Assert.AreNotEqual(0, (last - FirstHangulSyllable) % FinalConsonantCycle, "계절 이름의 마지막 글자에 받침이 없다: " + name);
            }
        }

        [Test]
        public void Korean_CatNames_MatchRosterDisplayNames()
        {
            Dictionary<string, string> korean = TestStrings.Texts(TestStrings.KoreanCode);
            foreach (string id in ResidentIds())
            {
                string path = RosterFolder + "/SO_Cat_" + id + AssetExtension;
                var cat = AssetDatabase.LoadAssetAtPath<CatDefinition>(path);
                Assert.IsNotNull(cat, "공통 패키지에 고양이 정의가 없다: " + path);
                Assert.AreEqual(cat.DisplayName, korean[TextKeys.CatName(id)], id + " 의 한국어 이름");
            }
        }

        [Test]
        public void Korean_DialogueLines_AreUniquePerResidentAndWithinLength()
        {
            Dictionary<string, string> korean = TestStrings.Texts(TestStrings.KoreanCode);
            foreach (string id in ResidentIds())
            {
                var seen = new Dictionary<string, string>();
                string prefix = DialoguePrefix + id + ".";
                foreach (KeyValuePair<string, string> pair in korean)
                {
                    if (!pair.Key.StartsWith(prefix, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    Assert.IsTrue(seen.TryAdd(pair.Value, pair.Key), id + " 의 대사가 겹친다: " + Owner(seen, pair.Value) + ", " + pair.Key);
                    Assert.LessOrEqual(pair.Value.Length, TestStrings.MaxKoreanDialogueLength, pair.Key + " 의 대사가 너무 길다: " + pair.Value);
                }

                Assert.AreEqual(ExpectedDialogueCount, seen.Count, id + " 의 대사의 수");
            }
        }

        [Test]
        public void Korean_LovedGiftLines_NameNoItem()
        {
            // 아주 좋아하는 선물의 대사는 어떤 선물이든 맞게 들리도록 아이템 이름을 말하지 않는다.
            Dictionary<string, string> korean = TestStrings.Texts(TestStrings.KoreanCode);
            foreach (string id in ResidentIds())
            {
                string line = korean[DialoguePrefix + id + LovedGiftSuffix];
                foreach (KeyValuePair<string, string> pair in korean)
                {
                    if (pair.Key.StartsWith(ItemNamePrefix, StringComparison.Ordinal) && pair.Value.Length >= MinItemNameLength)
                    {
                        Assert.IsFalse(line.Contains(pair.Value), id + " 의 대사에 아이템 이름이 있다: " + pair.Value + " / " + line);
                    }
                }
            }
        }

        [Test]
        public void LanguageName_InEachLocale_IsNativeName()
        {
            // 언어의 이름은 그 언어의 글자로 쓴다 (설정 창의 버튼이 어느 언어에서도 같은 글자다).
            Assert.AreEqual(EnglishNativeName, TestStrings.Texts(TestStrings.EnglishCode)[LanguageNameKey]);
            Assert.AreEqual(KoreanNativeName, TestStrings.Texts(TestStrings.KoreanCode)[LanguageNameKey]);
        }

        [Test]
        public void Locales_InSettings_AreEnglishThenKorean()
        {
            // Locale 은 이름순으로 정렬돼 돌아온다 ("English (en)" 다음 "Korean (ko)").
            var codes = new List<string>();
            foreach (Locale locale in LocalizationEditorSettings.GetLocales())
            {
                codes.Add(locale.Identifier.Code);
            }

            CollectionAssert.AreEqual(new[] { TestStrings.EnglishCode, TestStrings.KoreanCode }, codes);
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
