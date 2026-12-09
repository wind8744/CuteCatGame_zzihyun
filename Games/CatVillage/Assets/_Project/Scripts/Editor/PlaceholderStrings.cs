using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.UI;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 화면 문구의 원천과 검증, 그리고 GameText 표 채우기. 빌더 상수가 진실의 원천이다.
    /// 영어는 세 갈래를 모은다: (1) 이 파일의 UI 문구 표 (2) 이미 빌더에 있는 영어 (대사, 축제 제목, 도감 탭, 일의 이름)
    /// (3) 아이템·애완동물·주민의 이름. 표를 지우거나 다시 만들지 않는다 (키의 id 가 달라진다).
    /// 테스트는 이 클래스의 멤버를 부르지 않는다 (internal).
    /// </summary>
    internal static class PlaceholderStrings
    {
        /// <summary>한국어 대사 한 줄의 최대 글자 수. 번역 초안의 폭을 잰 뒤 확정한다 (S4).</summary>
        internal const int MaxKoreanDialogueLength = 28;

        internal const string EnglishCode = "en";

        private const char FirstPrintableAscii = ' ';
        private const char LastPrintableAscii = '~';
        private const string KeyPattern = @"^[a-z][A-Za-z0-9]*(\.[A-Za-z0-9]+)+$";
        private const string NoticePrefix = "notice.";
        private const string SummaryLinePrefix = "summary.line.";
        private const int MaxPlaceholderIndex = 1;

        /// <summary>표를 가질 언어 하나. FontAssetPath 는 S4 에서 채운다.</summary>
        internal readonly struct LanguageSpec
        {
            internal LanguageSpec(string code, string fontAssetPath)
            {
                Code = code;
                FontAssetPath = fontAssetPath;
            }

            /// <summary>Locale 의 코드 ("en", "ko").</summary>
            internal string Code { get; }

            /// <summary>그 언어의 글꼴 에셋 경로. 아직 없으면 null.</summary>
            internal string FontAssetPath { get; }
        }

        /// <summary>표를 만들 언어의 목록 (이 한 곳). 첫 언어가 기준이다 (키의 집합과 자리표시).</summary>
        internal static LanguageSpec[] CreateLanguages()
        {
            return new[]
            {
                new LanguageSpec(EnglishCode, null),
            };
        }

        /// <summary>줄을 모으고 검증한 뒤 GameText 의 언어별 표를 채운다. 값이 같으면 쓰지 않는다. 표에만 있는 키가 있으면 던진다.</summary>
        internal static void Build()
        {
            LanguageSpec[] languages = CreateLanguages();
            var linesByLanguage = new Dictionary<string, List<KeyValuePair<string, string>>>();
            for (int i = 0; i < languages.Length; i++)
            {
                linesByLanguage.Add(languages[i].Code, CreateLines(languages[i].Code));
            }

            Validate(languages, linesByLanguage);

            StringTableCollection collection = PlaceholderLocalization.GetStringCollection();
            bool changed = false;
            for (int i = 0; i < languages.Length; i++)
            {
                changed |= FillTable(collection, languages[i].Code, linesByLanguage[languages[i].Code]);
            }

            if (changed)
            {
                EditorUtility.SetDirty(collection);
                EditorUtility.SetDirty(collection.SharedData);
                LocalizationEditorSettings.EditorEvents.RaiseCollectionModified(null, collection);
            }

            AssetDatabase.SaveAssets();
        }

        /// <summary>씬 빌더가 굽는 영어 글자. 없는 키면 던진다.</summary>
        internal static string English(string key)
        {
            return Text(EnglishCode, key);
        }

        /// <summary>그 언어의 글자. 언어나 키가 없으면 던진다.</summary>
        internal static string Text(string localeCode, string key)
        {
            // 자주 부르는 UI 문구는 다른 빌더의 표를 읽지 않고 바로 찾는다.
            if (localeCode == EnglishCode)
            {
                (string Key, string Text)[] ui = CreateEnglishUiLines();
                for (int i = 0; i < ui.Length; i++)
                {
                    if (ui[i].Key == key)
                    {
                        return ui[i].Text;
                    }
                }
            }

            List<KeyValuePair<string, string>> lines = CreateLines(localeCode);
            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i].Key == key)
                {
                    return lines[i].Value;
                }
            }

            throw Invalid("문구의 표에 없는 키다: " + localeCode + " / " + key);
        }

        /// <summary>
        /// 줄의 집합이 맞는지 확인한다 (어기면 던진다): 키의 꼴과 유일성, 모든 언어가 같은 키를 갖고 비지 않았음,
        /// 자리표시 {0} {1} 의 집합이 언어마다 같음, 영어는 인쇄 가능한 ASCII, 안내와 정산 줄의 글자가 서로 다름.
        /// </summary>
        internal static void Validate(
            LanguageSpec[] languages, Dictionary<string, List<KeyValuePair<string, string>>> linesByLanguage)
        {
            if (languages == null || languages.Length == 0)
            {
                throw Invalid("언어가 없다");
            }

            string baseCode = languages[0].Code;
            Dictionary<string, string> baseTexts = ToDictionary(baseCode, linesByLanguage);
            var keyPattern = new Regex(KeyPattern);
            foreach (string key in baseTexts.Keys)
            {
                if (!keyPattern.IsMatch(key))
                {
                    throw Invalid("키의 꼴이 틀렸다: " + key);
                }
            }

            for (int i = 0; i < languages.Length; i++)
            {
                string code = languages[i].Code;
                Dictionary<string, string> texts = ToDictionary(code, linesByLanguage);
                RequireSameKeys(baseCode, baseTexts, code, texts);
                foreach (KeyValuePair<string, string> pair in texts)
                {
                    if (string.IsNullOrWhiteSpace(pair.Value))
                    {
                        throw Invalid(code + " 의 글자가 비었다: " + pair.Key);
                    }

                    int placeholders = ReadPlaceholders(code, pair.Key, pair.Value);
                    int expected = ReadPlaceholders(baseCode, pair.Key, baseTexts[pair.Key]);
                    if (placeholders != expected)
                    {
                        throw Invalid(code + " 의 자리표시가 " + baseCode + " 와 다르다: " + pair.Key);
                    }

                    if (code == EnglishCode)
                    {
                        RequirePrintableAscii(code, pair.Key, pair.Value);
                    }
                }

                RequireDistinct(code, texts, NoticePrefix, true);
                RequireDistinct(code, texts, SummaryLinePrefix, false);
            }
        }

        // ------------------------------------------------------------------ 줄 모으기

        private static List<KeyValuePair<string, string>> CreateLines(string localeCode)
        {
            if (localeCode == EnglishCode)
            {
                return CreateEnglishLines();
            }

            throw Invalid("줄이 없는 언어다: " + localeCode);
        }

        private static List<KeyValuePair<string, string>> CreateEnglishLines()
        {
            var lines = new List<KeyValuePair<string, string>>();
            (string Key, string Text)[] ui = CreateEnglishUiLines();
            for (int i = 0; i < ui.Length; i++)
            {
                lines.Add(new KeyValuePair<string, string>(ui[i].Key, ui[i].Text));
            }

            // 대사: 키의 색인은 주민 정의의 _lines, _giftLines 의 색인이다.
            PlaceholderResidents.ResidentSpec[] residents = PlaceholderResidents.CreateSpecs();
            for (int r = 0; r < residents.Length; r++)
            {
                PlaceholderResidents.ResidentSpec resident = residents[r];
                lines.Add(new KeyValuePair<string, string>(TextKeys.CatName(resident.Id), resident.Id));
                for (int i = 0; i < resident.Lines.Length; i++)
                {
                    lines.Add(new KeyValuePair<string, string>(TextKeys.Dialogue(resident.Id, i), resident.Lines[i]));
                }

                for (int i = 0; i < resident.GiftLines.Length; i++)
                {
                    lines.Add(new KeyValuePair<string, string>(TextKeys.GiftLine(resident.Id, i), resident.GiftLines[i]));
                }
            }

            // 축제 제목은 계절의 순서 (봄, 여름, 가을, 겨울).
            PlaceholderFestival.FestivalSpec[] festivals = PlaceholderFestival.CreateFestivals();
            for (int i = 0; i < festivals.Length; i++)
            {
                lines.Add(new KeyValuePair<string, string>(TextKeys.FestivalTitle((Season)i), festivals[i].Title));
            }

            // 도감 탭은 분류의 순서.
            PlaceholderAlmanac.CategorySpec[] categories = PlaceholderAlmanac.CreateCategories();
            for (int i = 0; i < categories.Length; i++)
            {
                lines.Add(new KeyValuePair<string, string>(TextKeys.AlmanacTab(i), categories[i].Title));
            }

            PlaceholderWork.JobSpec[] jobs = PlaceholderWork.CreateAllJobs();
            for (int i = 0; i < jobs.Length; i++)
            {
                lines.Add(new KeyValuePair<string, string>(TextKeys.WorkJob(jobs[i].Job.ToString()), jobs[i].Label));
            }

            // 화면에 닿지 않는 아이템도 이름을 가진다 (도구, 씨앗 등).
            PlaceholderFarming.ItemSpec[] items = PlaceholderFarming.CreateItemSpecs();
            for (int i = 0; i < items.Length; i++)
            {
                lines.Add(new KeyValuePair<string, string>(TextKeys.ItemName(items[i].Id), AlmanacPanel.FormatName(items[i].Id)));
            }

            PlaceholderPets.PetSpec[] pets = PlaceholderPets.CreateSpecs();
            for (int i = 0; i < pets.Length; i++)
            {
                lines.Add(new KeyValuePair<string, string>(TextKeys.PetName(pets[i].Id), AlmanacPanel.FormatName(pets[i].Id)));
            }

            return lines;
        }

        // 지금 화면의 글자 그대로다 (영어 문구는 이번에 바꾸지 않는다). 같은 영어라도 자리가 다르면 키가 다르다.
        private static (string Key, string Text)[] CreateEnglishUiLines()
        {
            return new (string Key, string Text)[]
            {
            ("common.yes", "Yes"),
            ("common.no", "No"),
            ("common.close", "Close"),
            ("common.buy", "Buy"),
            ("title.game", "Cat Village"),
            ("title.continue", "Continue"),
            ("title.start", "Start"),
            ("title.newGame", "New Game"),
            ("title.confirmNew", "Start a new game?"),
            ("sleep.confirm", "Sleep until morning?"),
            ("summary.hint", "Tap to continue"),
            ("shop.title", "Seed Shop"),
            ("quest.title", "Barn"),
            ("quest.deliver", "Deliver"),
            ("quest.restored", "Restored!"),
            ("kitchen.title", "Kitchen"),
            ("kitchen.cook", "Cook"),
            ("kitchen.eat", "Eat"),
            ("work.title", "Workers"),
            ("work.take", "Take"),
            ("almanac.title", "Almanac"),
            ("festival.enter", "Enter"),
            ("festival.footer", "Today only"),
            ("festival.rank.1", "1st"),
            ("festival.rank.2", "2nd"),
            ("festival.rank.3", "3rd"),
            ("festival.rank.4", "4th"),
            ("almanac.claim", "Claim"),
            ("almanac.claimed", "Claimed"),
            ("almanac.unknown", "???"),
            ("work.status.DayOff", "Day off"),
            ("work.status.Worked", "Worked"),
            ("work.status.Unpaid", "No coins"),
            ("work.status.NoBarn", "No barn"),
            ("work.status.BoxFull", "Box full"),
            ("furniture.shopTitle", "Furniture"),
            ("furniture.craftTitle", "Craft"),
            ("furniture.make", "Make"),
            ("festival.you", "You"),
            ("festival.hint.pick", "Pick an entry"),
            ("festival.hint.empty", "Nothing to enter"),
            ("almanac.hearts", "Hearts {0}/{1}"),
            ("almanac.friendship", "Friendship {0}/{1}"),
            ("notice.bagFull", "Bag is full"),
            ("notice.nothingToShip", "Nothing to ship"),
            ("notice.outOfSeason", "Out of season"),
            ("notice.fishCaught", "Caught a fish!"),
            ("notice.fishEscaped", "It got away"),
            ("notice.delivered", "Delivered!"),
            ("notice.nothingToDeliver", "Nothing to deliver"),
            ("notice.questCompleted", "Barn restored!"),
            ("notice.cooked", "Cooked!"),
            ("notice.eaten", "Yum! Speed up"),
            ("notice.alreadyFed", "Already ate today"),
            ("notice.eatConfirm", "Tap again to eat"),
            ("notice.workerHired", "Starts tomorrow"),
            ("notice.cantPlace", "Can't place here"),
            ("notice.bought", "Bought!"),
            ("notice.crafted", "Crafted!"),
            ("notice.expandConfirm", "Tap again to expand"),
            ("notice.homeExpanded", "Home expanded!"),
            ("notice.pet.hungry", "It looks hungry"),
            ("notice.pet.befriended", "New friend!"),
            ("notice.pet.befriendedHome", "New friend! At home"),
            ("notice.pet.alreadyFed", "Already fed today"),
            ("notice.pet.notFood", "It won't eat that"),
            ("notice.pet.sulking", "Sulking. Feed it"),
            ("notice.pet.follows", "Follows you now"),
            ("notice.pet.stays", "Stays home now"),
            ("notice.keepsake", "Got a keepsake!"),
            ("notice.festival.over", "Fair is over"),
            ("notice.festival.noTickets", "Not enough tickets"),
            ("notice.shipped", "Shipped {0}"),
            ("notice.crateTaken", "Got {0}"),
            ("notice.pet.liked", "It likes that! {0}/{1}"),
            ("notice.pet.fed", "Nom! Hearts {0}/{1}"),
            ("notice.pet.hearts", "Hearts {0}/{1}"),
            ("notice.newEntry", "New: {0}"),
            ("notice.newEntryMore", "New: {0} +{1}"),
            ("notice.festival.next", "Next fair: {0}"),
            ("notice.festival.opensAt", "Opens at {0}"),
            ("notice.festival.eve", "{0} tomorrow"),
            ("season.Spring", "Spring"),
            ("season.Summer", "Summer"),
            ("season.Autumn", "Autumn"),
            ("season.Winter", "Winter"),
            ("clock.date", "{0} {1}"),
            ("clock.hud", "{0}  {1}"),
            ("summary.title", "{0}, Year {1}"),
            ("summary.awayTitle", "While you were away"),
            ("summary.slept", "Fell asleep at {0}."),
            ("summary.forced", "Dozed off. A neighbor carried you home."),
            ("summary.awayOne", "1 day passed."),
            ("summary.awayDays", "{0} days passed."),
            ("summary.seasonCome", "{0} has come."),
            ("summary.line", "{0}: {1}"),
            ("summary.line.harvested", "Harvested"),
            ("summary.line.grew", "Crops grew"),
            ("summary.line.outOfSeason", "Out of season"),
            ("summary.line.questCompleted", "Barn restored!"),
            ("summary.line.collected", "Collected"),
            ("summary.line.brought", "Workers brought"),
            ("summary.line.wages", "Wages"),
            ("summary.line.skipped", "Skipped (no coins)"),
            ("summary.line.caught", "Fish caught"),
            ("summary.line.shipped", "Shipped"),
            ("summary.line.earned", "Earned"),
            ("summary.line.foraged", "Foraged"),
            ("dialogue.friendship", "Friendship {0} / {1}"),
            ("work.hint", "Friendship {0}+"),
            ("work.crate", "Box {0}/{1}"),
            ("festival.count", "x{0}"),
            ("settings.title", "Settings"),
            ("settings.language", "Language"),
            ("language.name", "English"),
            };
        }

        // ------------------------------------------------------------------ 표 채우기

        private static bool FillTable(StringTableCollection collection, string code, List<KeyValuePair<string, string>> lines)
        {
            var table = collection.GetTable(new LocaleIdentifier(code)) as StringTable;
            if (table == null)
            {
                throw Invalid("표에 그 언어의 표가 없다: " + code + ". PlaceholderLocalization.EnsureSettings 를 먼저 부른다.");
            }

            // 표에만 있고 원천에 없는 키는 지우지 않고 던진다. 키를 없애는 일은 사람이 정한다.
            var sourceKeys = new HashSet<string>();
            for (int i = 0; i < lines.Count; i++)
            {
                sourceKeys.Add(lines[i].Key);
            }

            var orphans = new List<string>();
            foreach (StringTableEntry entry in table.Values)
            {
                if (!sourceKeys.Contains(entry.Key))
                {
                    orphans.Add(entry.Key);
                }
            }

            if (orphans.Count > 0)
            {
                throw Invalid(code + " 표에만 있고 원천에 없는 키가 있다 (지우려면 사람이 정한다): " + string.Join(", ", orphans));
            }

            bool changed = false;
            for (int i = 0; i < lines.Count; i++)
            {
                StringTableEntry entry = table.GetEntry(lines[i].Key);
                if (entry == null)
                {
                    table.AddEntry(lines[i].Key, lines[i].Value);
                    changed = true;
                }
                else if (entry.Value != lines[i].Value)
                {
                    entry.Value = lines[i].Value;
                    changed = true;
                }
            }

            if (changed)
            {
                EditorUtility.SetDirty(table);
                EditorUtility.SetDirty(table.SharedData);
            }

            return changed;
        }

        // ------------------------------------------------------------------ 검증 도우미

        private static Dictionary<string, string> ToDictionary(
            string code, Dictionary<string, List<KeyValuePair<string, string>>> linesByLanguage)
        {
            if (!linesByLanguage.TryGetValue(code, out List<KeyValuePair<string, string>> lines))
            {
                throw Invalid("줄이 없는 언어다: " + code);
            }

            var texts = new Dictionary<string, string>();
            for (int i = 0; i < lines.Count; i++)
            {
                if (!texts.TryAdd(lines[i].Key, lines[i].Value))
                {
                    throw Invalid(code + " 에서 키가 겹친다: " + lines[i].Key);
                }
            }

            return texts;
        }

        private static void RequireSameKeys(
            string baseCode, Dictionary<string, string> baseTexts, string code, Dictionary<string, string> texts)
        {
            foreach (string key in baseTexts.Keys)
            {
                if (!texts.ContainsKey(key))
                {
                    throw Invalid(code + " 에 " + baseCode + " 의 키가 없다: " + key);
                }
            }

            foreach (string key in texts.Keys)
            {
                if (!baseTexts.ContainsKey(key))
                {
                    throw Invalid(code + " 에만 있는 키가 있다: " + key);
                }
            }
        }

        // {0} {1} 만 허용한다. 읽은 자리표시를 비트 집합으로 돌려준다 (서식 {0:00}, 이스케이프, 짝 없는 중괄호는 던진다).
        private static int ReadPlaceholders(string code, string key, string text)
        {
            int found = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '}')
                {
                    throw Invalid(code + " 의 짝 없는 } 이다: " + key);
                }

                if (c != '{')
                {
                    continue;
                }

                bool isWellFormed = i + 2 < text.Length
                    && text[i + 1] >= '0' && text[i + 1] <= '0' + MaxPlaceholderIndex
                    && text[i + 2] == '}';
                if (!isWellFormed)
                {
                    throw Invalid(code + " 의 자리표시는 {0} {1} 만 쓴다: " + key);
                }

                found |= 1 << (text[i + 1] - '0');
                i += 2;
            }

            return found;
        }

        private static void RequirePrintableAscii(string code, string key, string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] < FirstPrintableAscii || text[i] > LastPrintableAscii)
                {
                    throw Invalid(code + " 의 글자가 인쇄 가능한 ASCII 가 아니다: " + key);
                }
            }
        }

        // 안내는 같은 글자가 두 키에 있으면 NoticeHud 가 어느 안내인지 가를 수 없고, 정산 줄은 글자가 같으면 DaySummary 가 합친다.
        private static void RequireDistinct(string code, Dictionary<string, string> texts, string prefix, bool onlyWithoutPlaceholders)
        {
            var seen = new Dictionary<string, string>();
            foreach (KeyValuePair<string, string> pair in texts)
            {
                if (!pair.Key.StartsWith(prefix, StringComparison.Ordinal))
                {
                    continue;
                }

                if (onlyWithoutPlaceholders && ReadPlaceholders(code, pair.Key, pair.Value) != 0)
                {
                    continue;
                }

                if (!seen.TryAdd(pair.Value, pair.Key))
                {
                    throw Invalid(code + " 에서 " + prefix + "* 의 글자가 겹친다: " + seen[pair.Value] + ", " + pair.Key);
                }
            }
        }

        private static InvalidOperationException Invalid(string message)
        {
            return new InvalidOperationException("[PlaceholderStrings] " + message);
        }
    }
}
