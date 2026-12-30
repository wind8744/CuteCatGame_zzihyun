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
using CatGames.Cats;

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
        /// <summary>한국어 대사 한 줄의 최대 글자 수 (확정. 초안의 최장 대사는 23자).</summary>
        internal const int MaxKoreanDialogueLength = 28;

        internal const string EnglishCode = "en";
        internal const string KoreanCode = "ko";

        private const char FirstPrintableAscii = ' ';
        private const char LastPrintableAscii = '~';
        private const string KeyPattern = @"^[a-z][A-Za-z0-9]*(\.[A-Za-z0-9]+)+$";
        private const string NoticePrefix = "notice.";
        private const string SummaryLinePrefix = "summary.line.";
        private const string DialoguePrefix = "dialogue.";
        private const string LovedGiftSuffix = ".gift.2";
        private const string CatNamePrefix = "name.cat.";
        private const string ItemNamePrefix = "name.item.";
        private const string SeasonNamePrefix = "season.";
        private const string SeasonComeKey = "summary.seasonCome";
        private const string RetiredExpandPriceKey = "expand.price";
        private const string ParticlePattern = @"\}(은|는|이|가|을|를|와|과|으로|로)";
        private const string LatinPattern = "[A-Za-z]";
        private const string PlaceholderPattern = @"\{\d\}";
        private const int MaxPlaceholderIndex = 1;
        private const int MinItemNameLengthInGift = 2;
        private const int FirstHangulSyllable = 0xAC00;
        private const int LastHangulSyllable = 0xD7A3;
        private const int FinalConsonantCycle = 28;

        /// <summary>표를 가질 언어 하나. FontAssetPath 는 그 언어의 글꼴 에셋 경로다.</summary>
        internal readonly struct LanguageSpec
        {
            internal LanguageSpec(string code, string fontAssetPath)
            {
                Code = code;
                FontAssetPath = fontAssetPath;
            }

            /// <summary>Locale 의 코드 ("en", "ko").</summary>
            internal string Code { get; }

            /// <summary>그 언어의 글꼴 에셋 경로.</summary>
            internal string FontAssetPath { get; }
        }

        /// <summary>표를 만들 언어의 목록 (이 한 곳). 첫 언어가 기준이다 (키의 집합과 자리표시).</summary>
        internal static LanguageSpec[] CreateLanguages()
        {
            return new[]
            {
                new LanguageSpec(EnglishCode, UiStyle.Current.EnglishFontAssetPath),
                new LanguageSpec(KoreanCode, PlaceholderFonts.JuaAssetPath),
            };
        }

        /// <summary>줄을 모으고 검증한 뒤 GameText 의 언어별 표를 채운다. 값이 같으면 쓰지 않는다. 표에만 있는 키가 있으면 던진다 (없애기로 정한 키 CreateRetiredKeys 만 지운다).</summary>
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

            // 없애기로 정한 키를 먼저 지운다. 그래야 아래의 "표에만 있는 키" 검사가 그 밖의 것만 잡는다.
            bool changed = RemoveRetiredKeys(collection, linesByLanguage[languages[0].Code]);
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

        /// <summary>
        /// 없애기로 정한 키. 사람이 정한 것만 근거와 함께 적는다. 빌더는 표와 공유 데이터에서 이 키만 지우고, 그 밖의 "표에만 있는 키"에는 여전히 던진다.
        /// 표를 지우고 다시 만들지 않으므로 다른 키의 id 는 그대로다.
        /// </summary>
        internal static string[] CreateRetiredKeys()
        {
            // M11 (§9 171, 사용자 결정): 괭이와 물뿌리개 아이템을 없앴다. 그 이름은 화면 어디에도 닿지 않는다.
            string[] itemIds = PlaceholderFarming.CreateRetiredItemIds();
            var keys = new string[itemIds.Length + 1];
            for (int i = 0; i < itemIds.Length; i++)
            {
                keys[i] = TextKeys.ItemName(itemIds[i]);
            }

            // M11 R1: 넓히기 확인 창의 값은 동전 그림과 숫자로 그린다 ("값: {0}" 줄이 없어졌다).
            keys[itemIds.Length] = RetiredExpandPriceKey;
            return keys;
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
        /// 자리표시 {0} {1} 의 집합이 언어마다 같음, 영어는 인쇄 가능한 ASCII, 안내와 정산 줄의 글자가 서로 다름,
        /// 한국어는 영문자 없음·Jua 에 있는 글자·조사·고양이 이름·대사의 길이와 겹침.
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

                // 글꼴이 Jua 인 언어는 모든 글자가 Jua 에 있어야 한다 (UI 키트 B 에서 영어도 Jua 다).
                if (code != KoreanCode && languages[i].FontAssetPath == PlaceholderFonts.JuaAssetPath)
                {
                    RequireGlyphsInJua(code, texts);
                }

                RequireDistinct(code, texts, NoticePrefix, true);
                RequireDistinct(code, texts, SummaryLinePrefix, false);
                if (code == KoreanCode)
                {
                    ValidateKorean(texts);
                }
            }
        }

        // 한국어의 규칙 (명세 4.3 의 4-9). 7 (안내와 정산 줄이 서로 다름)은 위의 언어 공통 검사가 한다.
        private static void ValidateKorean(Dictionary<string, string> texts)
        {
            RequireNoLatinLetters(texts);
            RequireGlyphsInJua(KoreanCode, texts);
            RequireNoParticleAfterPlaceholder(texts);
            RequireSeasonNamesWithFinalConsonant(texts);
            RequireCatNamesFromRoster(texts);
            RequireDialogueRules(texts);
        }

        // 4. 영문자가 없다 (자리표시는 뺀다). 허용 목록은 키보드 글쇠의 이름뿐이다.
        private static void RequireNoLatinLetters(Dictionary<string, string> texts)
        {
            var latin = new Regex(LatinPattern);
            var allowed = new HashSet<string>(KoreanLatinAllowedKeys());
            foreach (KeyValuePair<string, string> pair in texts)
            {
                string withoutPlaceholders = Regex.Replace(pair.Value, PlaceholderPattern, string.Empty);
                if (!allowed.Contains(pair.Key) && latin.IsMatch(withoutPlaceholders))
                {
                    throw Invalid("ko 에 영문자가 있다: " + pair.Key + " = " + pair.Value);
                }
            }
        }

        // 5. 모든 글자가 Jua 의 TTF 에 있다. 없는 글자 하나라도 있으면 그 글자와 키를 적고 던진다.
        private static void RequireGlyphsInJua(string code, Dictionary<string, string> texts)
        {
            var all = new StringBuilder();
            foreach (string text in texts.Values)
            {
                all.Append(text);
            }

            List<char> missing = PlaceholderFonts.FindMissingGlyphs(all.ToString());
            if (missing.Count == 0)
            {
                return;
            }

            var owners = new List<string>();
            foreach (KeyValuePair<string, string> pair in texts)
            {
                foreach (char glyph in missing)
                {
                    if (pair.Value.IndexOf(glyph) >= 0)
                    {
                        owners.Add(glyph + " -> " + pair.Key);
                    }
                }
            }

            throw Invalid(code + " 에 글꼴(Jua)에 없는 글자가 있다: " + PlaceholderFonts.Describe(missing) + " / " + string.Join(", ", owners));
        }

        // 6. 자리표시 바로 뒤에 받침에 따라 달라지는 조사를 두지 않는다. 예외는 계절 이름이 오는 한 키다.
        private static void RequireNoParticleAfterPlaceholder(Dictionary<string, string> texts)
        {
            var particle = new Regex(ParticlePattern);
            var allowed = new HashSet<string>(KoreanParticleAllowedKeys());
            foreach (KeyValuePair<string, string> pair in texts)
            {
                if (!allowed.Contains(pair.Key) && particle.IsMatch(pair.Value))
                {
                    throw Invalid("ko 에서 자리표시 바로 뒤에 조사가 온다: " + pair.Key + " = " + pair.Value);
                }
            }
        }

        // 6 의 전제: 예외 키가 "{0}이" 로 쓰려면 계절 이름 넷의 마지막 글자에 받침이 있어야 한다.
        private static void RequireSeasonNamesWithFinalConsonant(Dictionary<string, string> texts)
        {
            foreach (Season season in Enum.GetValues(typeof(Season)))
            {
                string key = SeasonNamePrefix + season;
                if (!texts.TryGetValue(key, out string name) || string.IsNullOrEmpty(name))
                {
                    throw Invalid("ko 에 계절 이름이 없다: " + key);
                }

                int last = name[name.Length - 1];
                bool hasFinalConsonant = last >= FirstHangulSyllable && last <= LastHangulSyllable
                    && (last - FirstHangulSyllable) % FinalConsonantCycle != 0;
                if (!hasFinalConsonant)
                {
                    throw Invalid("ko 의 계절 이름이 받침 있는 글자로 끝나지 않는다 (" + SeasonComeKey + " 의 조사 이): " + key + " = " + name);
                }
            }
        }

        // 8. 고양이 이름은 공통 패키지의 정의(CatDefinition.DisplayName)와 같다.
        private static void RequireCatNamesFromRoster(Dictionary<string, string> texts)
        {
            foreach (KeyValuePair<string, string> pair in texts)
            {
                if (!pair.Key.StartsWith(CatNamePrefix, StringComparison.Ordinal))
                {
                    continue;
                }

                string id = pair.Key.Substring(CatNamePrefix.Length);
                var cat = AssetDatabase.LoadAssetAtPath<CatDefinition>(PlaceholderResidents.GetCatAssetPath(id));
                if (cat == null)
                {
                    throw Invalid("ko 의 고양이 이름의 정의 에셋이 없다: " + id);
                }

                if (cat.DisplayName != pair.Value)
                {
                    throw Invalid("ko 의 고양이 이름이 공통 패키지의 DisplayName 과 다르다: " + pair.Key + " = " + pair.Value + " / " + cat.DisplayName);
                }
            }
        }

        // 9. 대사: 주민 안에서 겹치지 않고, 길이가 한도 안이고, 아주 좋아하는 선물의 대사에 아이템 이름(두 글자 이상)이 들어 있지 않다.
        private static void RequireDialogueRules(Dictionary<string, string> texts)
        {
            var itemNames = new List<string>();
            foreach (KeyValuePair<string, string> pair in texts)
            {
                if (pair.Key.StartsWith(ItemNamePrefix, StringComparison.Ordinal) && pair.Value.Length >= MinItemNameLengthInGift)
                {
                    itemNames.Add(pair.Value);
                }
            }

            foreach (KeyValuePair<string, string> pair in texts)
            {
                if (!pair.Key.StartsWith(CatNamePrefix, StringComparison.Ordinal))
                {
                    continue;
                }

                string id = pair.Key.Substring(CatNamePrefix.Length);
                string prefix = DialoguePrefix + id + ".";
                var seen = new Dictionary<string, string>();
                foreach (KeyValuePair<string, string> line in texts)
                {
                    if (!line.Key.StartsWith(prefix, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (!seen.TryAdd(line.Value, line.Key))
                    {
                        throw Invalid("ko 의 대사가 같은 주민 안에서 겹친다: " + seen[line.Value] + ", " + line.Key);
                    }

                    if (line.Value.Length > MaxKoreanDialogueLength)
                    {
                        throw Invalid("ko 의 대사가 너무 길다 (" + line.Value.Length + " > " + MaxKoreanDialogueLength + "): " + line.Key);
                    }

                    if (line.Key == DialoguePrefix + id + LovedGiftSuffix)
                    {
                        foreach (string itemName in itemNames)
                        {
                            if (line.Value.Contains(itemName))
                            {
                                throw Invalid("ko 의 아주 좋아하는 선물의 대사에 아이템 이름이 들어 있다: " + line.Key + " / " + itemName);
                            }
                        }
                    }
                }
            }
        }

        // 영문자를 써도 되는 키: 키보드 글쇠의 이름 (한국어 자판에도 영문자로 찍혀 있다, M10d S6b). 호출마다 새 배열.
        private static string[] KoreanLatinAllowedKeys()
        {
            return new[] { "key.bag", "key.map" };
        }

        // 자리표시 바로 뒤에 조사를 써도 되는 키. 계절 이름이 오는 한 키뿐이고 받침 전제를 따로 검사한다. 호출마다 새 배열.
        private static string[] KoreanParticleAllowedKeys()
        {
            return new[] { SeasonComeKey };
        }

        // ------------------------------------------------------------------ 줄 모으기

        private static List<KeyValuePair<string, string>> CreateLines(string localeCode)
        {
            if (localeCode == EnglishCode)
            {
                return CreateEnglishLines();
            }

            if (localeCode == KoreanCode)
            {
                return PlaceholderStringsKorean.CreateLines();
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

            // 목장의 동물의 종의 이름 (축사 넓히기 확인 창이 오는 동물을 종류와 수로 말한다).
            PlaceholderRanch.AnimalSpec[] animals = PlaceholderRanch.CreateAnimals();
            for (int i = 0; i < animals.Length; i++)
            {
                lines.Add(new KeyValuePair<string, string>(TextKeys.AnimalName(animals[i].Id), AlmanacPanel.FormatName(animals[i].Id)));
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
            ("common.back", "Back"),
            ("title.game", "Cat Village"),
            ("title.continue", "Continue"),
            ("title.start", "Start"),
            ("title.newGame", "New Game"),
            ("title.confirmNew", "Start a new game?"),
            ("fur.title", "Which cat are you?"),
            ("name.fur.CheeseTabby", "Cheese Tabby"),
            ("name.fur.Tuxedo", "Tuxedo"),
            ("name.fur.GreyTabby", "Grey Tabby"),
            ("sleep.confirm", "Sleep until morning?"),
            ("expand.confirm", "Expand"),
            ("expand.later", "Later"),
            ("expand.bagFull", "No bag room for the seeds"),
            ("expand.farm.title", "Bigger Field"),
            ("expand.ranch.title", "Bigger Barn"),
            ("expand.build", "Build"),
            ("expand.atelier.buildTitle", "Build a Workshop"),
            ("expand.atelier.buildOpens", "Adds a cheese vat and a pickle jar"),
            ("expand.atelier.gift", "Housewarming gift: ripening cheese"),
            ("expand.atelier.title", "Bigger Workshop"),
            ("expand.atelier.opens", "More room and an aging shelf"),
            ("expand.atelier.byHand", "You stock the aging shelf yourself"),
            ("summary.hint", "Tap to continue"),
            ("shop.title", "Seed Shop"),
            ("shop.buyOne", "x1"),
            ("quest.title", "Barn"),
            ("quest.deliver", "Deliver"),
            ("quest.restored", "Restored!"),
            ("quest.coinsLast", "Last"),
            ("kitchen.title", "Kitchen"),
            ("kitchen.cook", "Cook"),
            ("kitchen.eat", "Eat"),
            ("work.title", "Workers"),
            ("work.take", "Take"),
            ("work.fill", "Fill open jobs"),
            ("work.maxPay", "Max pay/day"),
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
            ("work.status.NoAtelier", "Not built"),
            ("work.status.NoRancher", "Needs Animals"),
            ("work.status.NoIngredients", "No supplies"),
            ("work.status.NoOneFree", "No one free"),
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
            ("notice.shipPick", "Pick what goes in the box"),
            ("notice.seedPick", "Pick a seed to plant"),
            ("notice.outOfSeason", "Out of season"),
            ("notice.fishCaught", "Caught a fish!"),
            ("notice.fishEscaped", "It got away"),
            ("notice.delivered", "Delivered!"),
            ("notice.nothingToDeliver", "Nothing to deliver"),
            ("notice.coinsLast", "Items first, then coins"),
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
            ("notice.farmExpanded", "Field expanded!"),
            ("notice.ranchExpanded", "New friends moved in!"),
            ("notice.atelierBuilt", "The workshop is ready!"),
            ("notice.atelierHire", "Hire at the home board"),
            ("notice.atelierExpanded", "Workshop expanded!"),
            ("notice.atelierUses", "Workshop uses all milk, eggs"),
            ("notice.atelierBusy.tomorrow", "Ready tomorrow morning"),
            ("notice.atelierBusy.nights", "Ready in {0} nights"),
            ("notice.atelierNeeds.CheeseVat", "Add milk to make cheese"),
            ("notice.atelierNeeds.PickleJar", "Add an egg to pickle it"),
            ("notice.atelierNeeds.AgingShelf", "Add cheese to age it"),
            ("notice.guide.walk", "Drag the paw to walk"),
            ("notice.guide.away", "Not here! Follow the mark"),
            ("notice.guide.harvest", "Face a crop and press"),
            ("notice.guide.plant", "Pick seeds, then plant"),
            ("notice.guide.water", "Press again on the sprout"),
            ("notice.guide.box", "The box is by your house"),
            ("notice.guide.sleep", "Cats may sleep any time"),
            ("notice.guide.shop", "The shop is in the village"),
            ("notice.guide.neighbor", "The map shows neighbors"),
            ("notice.guide.gift", "Pick a gift, then say hi"),
            ("notice.guide.board", "It is above the seed shop"),
            ("notice.guide.crop", "Plant and water it daily"),
            ("notice.guide.forage", "Pick it up in the grass"),
            ("notice.guide.fish", "Hold the rod by the water"),
            ("notice.guide.place", "Face open floor and press"),
            ("notice.guide.pickFurniture", "Pick furniture in your bag"),
            ("notice.line.sleep", "Coins come after you sleep"),
            ("notice.line.map", "The map takes you there"),
            ("notice.line.repeat", "Hold and walk to go on"),
            ("notice.line.offline", "Watered crops grow offline"),
            ("notice.line.neighbor", "Say hi daily to get closer"),
            ("notice.line.gift", "You can gift what you hold"),
            ("notice.line.board", "Fix the barn, meet animals"),
            ("notice.line.forage", "Wild finds change every day"),
            ("notice.line.fishing", "Press when the ! pops up"),
            ("notice.line.pet", "Feed it to make a friend"),
            ("notice.line.almanac", "New finds go on the shelf"),
            ("notice.line.kitchen", "Eating a dish speeds you up"),
            ("notice.line.furniture", "Place it inside your home"),
            ("notice.line.rearrange", "Pick it up again to move it"),
            ("notice.line.craft", "Make furniture from finds"),
            ("notice.line.ranch", "Care today, gift tomorrow"),
            ("notice.line.worker", "Close friends help you work"),
            ("notice.line.festival", "Keep one thing for the fair"),
            ("notice.line.rain", "Rain waters the field"),
            ("notice.line.seasonEnd", "It won't ripen this season"),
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
            ("notice.shipConfirm", "Press again to sell {0}"),
            ("notice.shippedKept", "{0} shipped, {1} left to give"),
            ("notice.shipKept", "Kept {0} for the board"),
            ("notice.shipQuest", "Quest item! Still sell {0}?"),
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
            ("summary.rest", "A restful day."),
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
            ("summary.line.foraged", "Foraged"),
            ("summary.line.gift", "A neighbor left you a welcome rug."),
            ("summary.line.atelierReady", "Waiting at the workshop"),
            ("dialogue.friendship", "Friendship {0} / {1}"),
            ("dialogue.give", "Give"),
            ("work.hint", "Friendship {0}+"),
            ("work.crate", "Box {0}/{1}"),
            ("festival.count", "x{0}"),
            ("shop.buyMany", "x{0}"),
            ("expand.short", "{0} short"),
            ("expand.farm.opens", "Opens {0} more plots"),
            ("expand.farm.bonus", "Bonus: {0} x{1}"),
            ("expand.ranch.opens", "New friends: {0}"),
            ("expand.ranch.kind", "{0} x{1}"),
            ("expand.ranch.pair", "{0}, {1}"),
            ("settings.title", "Settings"),
            ("settings.language", "Language"),
            ("settings.hand", "Controls"),
            ("settings.hand.right", "Right hand"),
            ("settings.hand.left", "Left hand"),
            ("settings.music", "Music"),
            ("settings.sfx", "Effects"),
            ("settings.vibration", "Vibration"),
            ("settings.guide", "Guide"),
            ("settings.toTitle", "To Title"),
            ("settings.toTitleConfirm", "Save and go to the title?"),
            ("language.name", "English"),
            ("map.title", "Map"),
            ("map.here", "Here"),
            ("map.locked", "Restore the barn to open"),
            ("guide.goal.harvest", "Pick catnip {0}"),
            ("guide.goal.plant", "Plant seeds {0}"),
            ("guide.goal.water", "Water crops {0}"),
            ("guide.goal.ship", "Fill the shipping box"),
            ("guide.goal.sleep", "Sleep in your bed"),
            ("guide.goal.buySeeds", "Buy {0} {1}"),
            ("guide.goal.greet", "Say hi to a neighbor"),
            ("guide.goal.gift", "Give a neighbor a gift"),
            ("guide.goal.furnish", "Place your furniture"),
            ("guide.goal.seeBoard", "See the village board"),
            ("guide.goal.deliver", "Take it to the board"),
            ("guide.goal.pickCrops", "Pick crops {0}"),
            ("guide.goal.forage", "Pick {0} {1}"),
            ("guide.goal.fish", "Catch {0} {1}"),
            ("guide.goal.visitRanch", "Visit the ranch"),
            ("guide.goal.tendAnimal", "Care for an animal"),
            ("guide.goal.makeRoom", "Make room in the bag"),
            ("guide.goal.findGoods", "Gather things to sell"),
            ("guide.goal.farewell", "Enjoy! Ranch gifts tomorrow"),
            ("guide.quest", "Barn {0}"),

            // 이제 쓰지 않는 세 글 (번 돈은 정산 판의 재화 줄이 되었다, M10h S4). 표에서 키를 지우는 일은 사람이 정한다 (UpdateTable 이 막는다).
            ("guide.goal.gatherItem", "Barn: {0} {1}"),
            ("guide.goal.gatherCoins", "Barn: {0} coins"),
            ("summary.line.earned", "Earned"),
            ("key.act", "Space"),
            ("key.bag", "I"),
            ("key.map", "M"),
            ("region.Village", "Village"),
            ("region.Farm", "Farm"),
            ("region.Home", "Home"),
            ("region.Ranch", "Ranch"),
            };
        }

        // ------------------------------------------------------------------ 표 채우기

        // 없애기로 정한 키를 모든 언어의 표와 공유 데이터에서 지운다. 이미 없으면 아무 일도 없다 (두 번 돌려도 같다).
        // 없앤 키가 원천의 줄에 있으면 던진다 (지웠다가 다시 넣어 키 id 가 바뀌는 일을 막는다).
        private static bool RemoveRetiredKeys(StringTableCollection collection, List<KeyValuePair<string, string>> lines)
        {
            string[] retired = CreateRetiredKeys();
            bool changed = false;
            for (int i = 0; i < retired.Length; i++)
            {
                for (int line = 0; line < lines.Count; line++)
                {
                    if (lines[line].Key == retired[i])
                    {
                        throw Invalid("없애기로 정한 키가 원천에 있다: " + retired[i]);
                    }
                }

                if (!collection.SharedData.Contains(retired[i]))
                {
                    continue;
                }

                collection.RemoveEntry(retired[i]);
                changed = true;
            }

            if (changed)
            {
                foreach (StringTable table in collection.StringTables)
                {
                    EditorUtility.SetDirty(table);
                }

                EditorUtility.SetDirty(collection.SharedData);
            }

            return changed;
        }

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
