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
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Editor;
using CatGames.Core.Localization;
using CatGames.Core.Localization.Editor;
using CatGames.UI.Editor;
using TMPro;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>현지화의 설정, 표, 글꼴. 화면 문구는 표가 원천이고 (시작 글과 달라도 된다), 게임과 홀의 이름은 GameName 과 홀의 글이 원천이다.</summary>
    public sealed class LocalizationTests
    {
        private static IEnumerable<string> Codes => GolfLocalization.Plan.Locales.Select(locale => locale.LocaleCode);

        [Test]
        public void Settings_AreSynchronousWithSavedThenDeviceThenEnglish()
        {
            LocalizationSettings settings = LocalizationEditorSettings.ActiveLocalizationSettings;
            Assert.AreEqual(GolfLocalization.Plan.SettingsPath, AssetDatabase.GetAssetPath(settings));
            Assert.IsTrue(new SerializedObject(settings).FindProperty(LocalizationProject.InitializeSynchronouslyField).boolValue);
            Assert.AreEqual(AsynchronousBehaviour.ForceSynchronous, settings.GetStringDatabase().AsynchronousBehaviour);
            Assert.AreEqual(AsynchronousBehaviour.ForceSynchronous, settings.GetAssetDatabase().AsynchronousBehaviour);

            List<IStartupLocaleSelector> selectors = settings.GetStartupLocaleSelectors();
            CollectionAssert.AreEqual(
                new[] { typeof(SavedLanguageSelector), typeof(DeviceLanguageSelector), typeof(SpecificLocaleSelector) },
                selectors.Select(selector => selector.GetType()));
            Assert.AreEqual(GolfStrings.EnglishCode, ((SpecificLocaleSelector)selectors[2]).LocaleId.Code);
        }

        [Test]
        public void Locales_AreKoreanAndEnglish()
        {
            CollectionAssert.AreEquivalent(new[] { "ko", "en" }, LocalizationEditorSettings.GetLocales().Select(locale => locale.Identifier.Code));
            foreach (string code in Codes) Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Locale>(GolfLocalization.Plan.LocalePath(code)), code);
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
            foreach (TextLine line in GolfStrings.Lines().Concat(GolfStrings.Names()))
            {
                Assert.IsTrue(collection.SharedData.Contains(line.Key), "표에 키가 없다. 빌더를 돌린다: " + line.Key);
            }

            foreach (string code in Codes)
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
        public void Names_InTheTable_AreTheNamesOfTheirSources()
        {
            foreach (string code in Codes)
            {
                foreach (TextLine line in GolfStrings.Names()) Assert.AreEqual(line.Get(code), Table(code).GetEntry(line.Key).Value, "빌더를 다시 돌린다: " + line.Key);
            }
        }

        [Test]
        public void Builder_OnFilledTable_ChangesNothing()
        {
            Assert.IsFalse(TextTables.AddMissing(GameText.TableName, GolfStrings.Lines()));
            Assert.IsFalse(TextTables.Write(GameText.TableName, GolfStrings.Names()));
        }

        [Test]
        public void Texts_InEveryLanguage_AreInTheFontThatShowsThem()
        {
            foreach (string code in Codes)
            {
                foreach (SharedTableData.SharedTableEntry shared in Strings().SharedData.Entries)
                {
                    string text = Table(code).GetEntry(shared.Id).Value;
                    // 줄 바꿈은 그리는 글자가 아니다
                    Assert.IsEmpty(Missing(code, text.Replace("\n", string.Empty)), code + "/" + shared.Key + " 의 글자가 글꼴에 없다: " + text);
                }
            }

            // 숫자 라벨은 어느 언어에서나 한국어 글꼴이다
            Assert.IsEmpty(Missing(GolfStrings.KoreanCode, "0123456789/"));
        }

        [Test]
        public void FontTable_ForEveryLanguage_PointsToItsRegisteredFont()
        {
            AssetTableCollection fonts = LocalizationEditorSettings.GetAssetTableCollection(GameText.AssetTableName);
            foreach (LocaleFont locale in GolfLocalization.Plan.Locales)
            {
                var table = (AssetTable)fonts.GetTable(new LocaleIdentifier(locale.LocaleCode));
                string guid = table.GetEntry(GameText.FontKey).Guid;
                Assert.AreEqual(locale.FontPath, AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(locale.FontPath));
                Assert.IsNotNull(AddressableAssetSettingsDefaultObject.Settings.FindAssetEntry(guid), locale.FontPath + " 이 Addressables 에 없어 게임이 찾지 못한다");
            }
        }

        // 씬이 언어별 글꼴을 직접 가리키면 플레이어와 Addressables 묶음에 두 번 실린다
        [Test]
        public void Scenes_DoNotReferenceLocalizedFontsDirectly()
        {
            string[] fonts = GolfLocalization.Plan.Locales.Select(locale => locale.FontPath).ToArray();
            foreach (string scene in ProjectSetup.GameScenes())
            {
                CollectionAssert.IsEmpty(AssetDatabase.GetDependencies(scene, false).Intersect(fonts), scene);
            }
        }

        private static List<char> Missing(string code, string text)
        {
            return code == GolfStrings.KoreanCode ? JuaFontBuilder.FindMissingGlyphs(text) : FredokaFontBuilder.FindMissingGlyphs(text);
        }

        private static StringTableCollection Strings()
        {
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(GameText.TableName);
            Assert.IsNotNull(collection, "표가 없다. CatGames > Golf > Rebuild World 를 돌린다");
            return collection;
        }

        private static StringTable Table(string code)
        {
            return (StringTable)Strings().GetTable(new LocaleIdentifier(code));
        }
    }
}
