using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Localization;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Editor;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;
using CatGames.CatMakja.Sim.Stickers;
using CatGames.Core.Localization;
using CatGames.Net;
using CatGames.UI.Editor;
using TMPro;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>현지화의 설정, 표, 글꼴. 표의 글은 표가 원천이다: 시작 글과 달라도 되지만 비어서는 안 되고 글꼴에 있어야 한다.</summary>
    public sealed class LocalizationTests
    {
        [Test]
        public void Locales_InSettings_AreKoreanAndEnglish()
        {
            CollectionAssert.AreEquivalent(
                MakjaStrings.LocaleCodes(), LocalizationEditorSettings.GetLocales().Select(locale => locale.Identifier.Code));
            foreach (string code in MakjaStrings.LocaleCodes())
            {
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Locale>(MakjaPaths.Locale(code)), MakjaPaths.Locale(code));
            }
        }

        [Test]
        public void Settings_AreSynchronousWithSavedThenDeviceThenEnglish()
        {
            LocalizationSettings settings = LocalizationEditorSettings.ActiveLocalizationSettings;
            Assert.AreEqual(MakjaPaths.LocalizationSettings, AssetDatabase.GetAssetPath(settings));
            Assert.IsTrue(new SerializedObject(settings).FindProperty(MakjaLocalization.InitializeSynchronouslyField).boolValue);
            Assert.AreEqual(AsynchronousBehaviour.ForceSynchronous, settings.GetStringDatabase().AsynchronousBehaviour);
            Assert.AreEqual(AsynchronousBehaviour.ForceSynchronous, settings.GetAssetDatabase().AsynchronousBehaviour);

            List<IStartupLocaleSelector> selectors = settings.GetStartupLocaleSelectors();
            CollectionAssert.AreEqual(
                new[] { typeof(SavedLanguageSelector), typeof(DeviceLanguageSelector), typeof(SpecificLocaleSelector) },
                selectors.Select(selector => selector.GetType()));
            Assert.AreEqual(MakjaStrings.EnglishCode, ((SpecificLocaleSelector)selectors[2]).LocaleId.Code);
        }

        [Test]
        public void Addressables_AreBuiltWithThePlayer()
        {
            Assert.AreEqual(
                AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer,
                AddressableAssetSettingsDefaultObject.GetSettings(false).BuildAddressablesWithPlayerBuild);
        }

        [Test]
        public void Tables_EveryKey_HasTextInEveryLanguageAndIsPreloaded()
        {
            StringTableCollection collection = Strings();
            Assert.IsNotEmpty(collection.SharedData.Entries);
            foreach (MakjaLine line in MakjaStrings.Lines())
            {
                Assert.IsTrue(collection.SharedData.Contains(line.Key), "표에 키가 없다. 빌더를 돌린다: " + line.Key);
            }

            foreach (string code in MakjaStrings.LocaleCodes())
            {
                StringTable table = Table(code);
                Assert.IsTrue(LocalizationEditorSettings.GetPreloadTableFlag(table), code + " 표에 미리 읽기 표시가 없다");
                foreach (SharedTableData.SharedTableEntry entry in collection.SharedData.Entries)
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(table.GetEntry(entry.Id)?.Value), code + " 표가 비었다: " + entry.Key);
                }
            }
        }

        [Test]
        public void Tables_KeysMadeFromAPrefixAndAName_ExistForEveryName()
        {
            // 화면이 접두어에 이름을 붙여 키를 만든다. 이름(코스, 판, 소품, 스티커…)을 더하고 글을 빠뜨리면 그 화면을 열 때에야 드러난다.
            SimConfig config = MakjaDataBuilder.ReadStartValues();
            var menu = MakjaDataBuilder.LoadRequired<MatchMenuAsset>(MakjaPaths.MatchMenu);
            var furs = MakjaDataBuilder.LoadRequired<HeroFursAsset>(MakjaPaths.HeroFurs);
            var keys = new List<string> { MakjaStrings.CatPrefix + BalanceReport.Hero };
            for (int i = 0; i < menu.CatCount; i++) keys.Add(MakjaStrings.CatPrefix + menu.GetCat(i).PersonaName);
            for (int i = 0; i < menu.LevelCount; i++) keys.Add(MakjaStrings.LevelPrefix + menu.GetLevel(i).LevelName);
            for (int i = 0; i < furs.Count; i++) keys.Add(MakjaStrings.FurPrefix + furs.GetId(i));
            foreach (string code in MakjaStrings.LocaleCodes()) keys.Add(MakjaStrings.LanguagePrefix + code);
            foreach (MapKind map in Enum.GetValues(typeof(MapKind))) keys.Add(MakjaStrings.MapPrefix + map);
            foreach (ItemKind item in Enum.GetValues(typeof(ItemKind)))
            {
                if (item == ItemKind.None) continue;
                keys.Add(MakjaStrings.ItemPrefix + item);
                keys.Add(MakjaStrings.ItemNotePrefix + item);
            }

            foreach (CupRoundData round in config.Rounds.Concat(config.League))
            {
                keys.Add(MakjaStrings.RoundPrefix + round.Name);
                keys.Add(MakjaStrings.StoryPrefix + round.Name + ".1");
                keys.Add(MakjaStrings.StoryPrefix + round.Name + ".2");
            }

            foreach (MutatorData mutator in config.Mutators)
            {
                keys.Add(MakjaStrings.MutatorPrefix + mutator.Name);
                keys.Add(MakjaStrings.MutatorNotePrefix + mutator.Name);
            }

            foreach (StickerId sticker in Enum.GetValues(typeof(StickerId)))
            {
                keys.Add(MakjaStrings.StickerPrefix + sticker);
                keys.Add(MakjaStrings.StickerHowPrefix + sticker);
            }

            foreach (StickerKind kind in Enum.GetValues(typeof(StickerKind))) keys.Add(MakjaStrings.StickerKindPrefix + kind);

            StringTableCollection collection = Strings();
            CollectionAssert.IsEmpty(keys.Where(key => !collection.SharedData.Contains(key)).ToArray(), "이름은 있는데 글이 없다");
            Assert.Greater(keys.Count, 60, "전제: 이름을 다 모았다");
        }

        [Test]
        public void Builder_OnFilledTable_AddsNothingAndKeepsEditedText()
        {
            Assert.IsFalse(MakjaStrings.AddMissing(), "커밋된 표에 빠진 키가 있다. 빌더를 돌린다");

            StringTableEntry entry = Table(MakjaStrings.EnglishCode).GetEntry(MakjaStrings.TitleStart);
            string original = entry.Value;
            try
            {
                // 메모리에서만 바꾼다 (저장하지 않는다)
                entry.Value = "Go";
                Assert.IsFalse(MakjaStrings.AddMissing());
                Assert.AreEqual("Go", entry.Value, "사람이 고친 글을 빌더가 덮어썼다");
            }
            finally
            {
                entry.Value = original;
            }
        }

        [Test]
        public void Texts_InEveryLanguage_AreInTheFontThatShowsThem()
        {
            foreach (string code in MakjaStrings.LocaleCodes())
            {
                foreach (SharedTableData.SharedTableEntry shared in Strings().SharedData.Entries)
                {
                    // 언어 단추의 글은 지금 언어가 아니라 그 언어의 글꼴로 보인다
                    string shownIn = shared.Key.StartsWith(MakjaStrings.LanguagePrefix)
                        ? shared.Key.Substring(MakjaStrings.LanguagePrefix.Length)
                        : code;

                    // 중계의 줄 바꿀 자리는 그리는 글자가 아니다
                    string text = Table(code).GetEntry(shared.Id).Value.Replace("\n", string.Empty);
                    Assert.IsEmpty(Missing(shownIn, text), code + "/" + shared.Key + " 의 글자가 " + shownIn + " 글꼴에 없다: " + text);
                }
            }
        }

        // 첫 실행의 연습은 장면마다 낱말 넷을 넘지 않는다 (M1 §4)
        [Test]
        public void PracticeTexts_InEveryLanguage_HaveFourWordsAtMost()
        {
            string[] keys =
            {
                MakjaStrings.PracticeMove, MakjaStrings.PracticeBreak, MakjaStrings.PracticePass, MakjaStrings.PracticeCharge,
                MakjaStrings.PracticeBlock, MakjaStrings.PracticeArmored, MakjaStrings.PracticePraise, MakjaStrings.PracticeSkip,
                MakjaStrings.PracticeWait, MakjaStrings.PracticeNow, MakjaStrings.PracticePassed,
            };
            foreach (string code in MakjaStrings.LocaleCodes())
            {
                foreach (string key in keys)
                {
                    string text = Table(code).GetEntry(key).Value;
                    Assert.LessOrEqual(text.Split(' ').Length, 4, code + " " + text);
                }
            }
        }

        [Test]
        public void FontCheck_OnGlyphsTheFontLacks_ReportsThem()
        {
            // 검사가 늘 통과하는 것은 아닌지 본다 (Font.HasCharacter 는 OS 글꼴로 넘어가 전부 있다고 답한다)
            Assert.IsNotEmpty(Missing(MakjaStrings.EnglishCode, "뚫"));
            Assert.IsNotEmpty(Missing(MakjaStrings.KoreanCode, "漢"));
        }

        [Test]
        public void FontTable_ForEveryLanguage_PointsToItsFontOutsideResources()
        {
            AssetTableCollection fonts = LocalizationEditorSettings.GetAssetTableCollection(GameText.AssetTableName);
            foreach (string code in MakjaStrings.LocaleCodes())
            {
                var table = (AssetTable)fonts.GetTable(new LocaleIdentifier(code));
                string path = AssetDatabase.GUIDToAssetPath(table.GetEntry(GameText.FontKey).Guid);
                Assert.AreEqual(MakjaLocalization.FontPath(code), path);
                StringAssert.DoesNotContain("/Resources/", path);
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path));
                Assert.IsNotNull(
                    AddressableAssetSettingsDefaultObject.Settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(path)), path + " 이 Addressables 에 없어 게임이 찾지 못한다");
            }
        }

        // 씬이 언어별 글꼴을 직접 가리키면 플레이어와 Addressables 묶음에 두 번 실린다
        [Test]
        public void Scenes_DoNotReferenceLocalizedFontsDirectly()
        {
            string[] fonts = MakjaStrings.LocaleCodes().Select(MakjaLocalization.FontPath).ToArray();
            foreach (string scene in ProjectSetup.GameScenes())
            {
                CollectionAssert.IsEmpty(AssetDatabase.GetDependencies(scene, false).Intersect(fonts), scene);
            }
        }

        // 공유 창에 건네는 초대 문장 (S6c): 받은 사람이 문장을 통째로 붙여 넣어도 코드가 하나만 찾아진다. 표의 글을 고쳐 숫자나 대문자뿐인
        // 낱말이 들어가면 (코드처럼 보이는 것이 둘이 된다) 여기서 걸린다. 코드의 모양 둘: 영문자와 숫자 여섯 (가짜와 릴레이), 숫자 다섯 (개발용 포트).
        [Test]
        public void ShareSentence_InEveryLanguage_CarriesExactlyOneCode()
        {
            var shapes = new[] { (new RoomCodeShape(6, 6, false), new[] { "KREEBY", "W8W8W8", "AAAAAA", "123456" }), (new RoomCodeShape(5, 5, true), new[] { "54321", "07007" }) };
            foreach (string code in MakjaStrings.LocaleCodes())
            {
                string sentence = Table(code).GetEntry(MakjaStrings.RoomShareText).Value;
                StringAssert.Contains("{0}", sentence, code + ": 코드의 자리가 없다");
                foreach ((RoomCodeShape shape, string[] samples) in shapes)
                {
                    Assert.IsNull(shape.Find(string.Format(sentence, string.Empty)), code + ": 코드가 없는 문장에서 코드를 찾았다");
                    foreach (string sample in samples)
                    {
                        string sent = string.Format(sentence, sample);
                        Assert.AreEqual(sample, shape.Find(sent), code + ": " + sent);
                        Assert.AreEqual(sample, shape.Find("\n" + sent + "\n"), code + ": 앞뒤의 줄바꿈");
                        Assert.AreEqual(sample, shape.Find("[오후 9:41] " + sent), code + ": 메신저가 붙인 시각 (콜론으로 끊긴 수는 코드가 아니다)");
                    }
                }
            }
        }

        private static List<char> Missing(string languageCode, string text)
        {
            if (languageCode == MakjaStrings.KoreanCode) return JuaFontBuilder.FindMissingGlyphs(text);

            // 영어 글꼴은 고정 아틀라스다. 에셋에 구워진 글자만 본다 (fallback 으로 넘어가지 않는다).
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(MakjaPaths.EnglishFont);
            return text.Where(c => c != ' ' && !font.characterLookupTable.ContainsKey(c)).ToList();
        }

        private static StringTableCollection Strings()
        {
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(GameText.TableName);
            Assert.IsNotNull(collection, "표가 없다. CatGames > Makja > Rebuild World 를 돌린다");
            return collection;
        }

        private static StringTable Table(string code)
        {
            return (StringTable)Strings().GetTable(new LocaleIdentifier(code));
        }
    }
}
