using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Localization;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Editor;
using CatGames.Core.Localization;
using CatGames.Core.Localization.Editor;
using CatGames.UI.Editor;
using TMPro;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>현지화의 설정, 표, 글꼴. 화면 문구는 표가 원천이고 (시작 글과 달라도 된다), 게임의 이름은 GameName 이 원천이다.</summary>
    public sealed class LocalizationTests
    {
        private static IEnumerable<string> Codes => PoolLocalization.Plan.Locales.Select(locale => locale.LocaleCode);

        [Test]
        public void Settings_AreSynchronousWithSavedThenDeviceThenEnglish()
        {
            LocalizationSettings settings = LocalizationEditorSettings.ActiveLocalizationSettings;
            Assert.AreEqual(PoolLocalization.Plan.SettingsPath, AssetDatabase.GetAssetPath(settings));
            Assert.IsTrue(new SerializedObject(settings).FindProperty(LocalizationProject.InitializeSynchronouslyField).boolValue);
            Assert.AreEqual(AsynchronousBehaviour.ForceSynchronous, settings.GetStringDatabase().AsynchronousBehaviour);
            Assert.AreEqual(AsynchronousBehaviour.ForceSynchronous, settings.GetAssetDatabase().AsynchronousBehaviour);

            List<IStartupLocaleSelector> selectors = settings.GetStartupLocaleSelectors();
            CollectionAssert.AreEqual(
                new[] { typeof(SavedLanguageSelector), typeof(DeviceLanguageSelector), typeof(SpecificLocaleSelector) },
                selectors.Select(selector => selector.GetType()));
            Assert.AreEqual(PoolStrings.EnglishCode, ((SpecificLocaleSelector)selectors[2]).LocaleId.Code);
        }

        [Test]
        public void Locales_AreKoreanAndEnglish()
        {
            CollectionAssert.AreEquivalent(new[] { "ko", "en" }, LocalizationEditorSettings.GetLocales().Select(locale => locale.Identifier.Code));
            foreach (string code in Codes) Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Locale>(PoolLocalization.Plan.LocalePath(code)), code);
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
            foreach (TextLine line in PoolStrings.Lines())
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

        /// <summary>표의 키는 모두 시작 글이 있는 것이고, 이름 붙은 키는 모두 화면이나 데이터가 쓴다: 지운 화면의 글이 남지 않는다.</summary>
        [Test]
        public void Tables_HaveNoKeyThatNothingShows()
        {
            string[] known = PoolStrings.Lines().Select(line => line.Key).ToArray();
            CollectionAssert.AreEquivalent(known, Strings().SharedData.Entries.Select(entry => entry.Key).ToArray());

            string code = string.Concat(Directory.GetFiles(PoolPaths.ScriptsFolder, "*.cs", SearchOption.AllDirectories)
                .Where(path => !path.Contains("/Tests/") && !path.EndsWith("/GameText.cs") && !path.EndsWith("/PoolStrings.cs")).Select(File.ReadAllText));
            var night = AssetDatabase.LoadAssetAtPath<NightAsset>(PoolPaths.Night);
            string[] inData = night.Rivals.Select(rival => rival.LineKey).ToArray();
            foreach (FieldInfo field in typeof(GameText).GetFields().Where(field => field.IsLiteral && known.Contains((string)field.GetRawConstantValue())))
            {
                Assert.IsTrue(inData.Contains((string)field.GetRawConstantValue()) || Regex.IsMatch(code, @"GameText\." + field.Name + @"\b"), "아무 데서도 보이지 않는 글: GameText." + field.Name);
            }
        }

        /// <summary>이름은 그림에 굽는다: GameName 만 고치고 로고를 다시 굽지 않으면 여기서 걸린다.</summary>
        [Test]
        public void Logos_CarryTheNameOfTheGame_AndTheTablePointsAtThem()
        {
            var names = new Dictionary<string, string> { { PoolStrings.KoreanCode, GameName.Korean }, { PoolStrings.EnglishCode, GameName.English } };
            AssetTableCollection assets = LocalizationEditorSettings.GetAssetTableCollection(GameText.AssetTableName);
            foreach (string code in Codes)
            {
                string path = PoolPaths.Logo(code);
                PoolArtEntry entry = PoolArtManifest.Load().Sprites.Single(one => one.Path == path);
                Assert.AreEqual(names[code], entry.Text, "pool_build.py 를 다시 돌린다: " + path);
                var table = (AssetTable)assets.GetTable(new LocaleIdentifier(code));
                Assert.AreEqual(AssetDatabase.AssetPathToGUID(path), table.GetEntry(GameText.LogoKey)?.Guid, code);
            }
        }

        [Test]
        public void Builder_OnFilledTable_ChangesNothing()
        {
            Assert.IsFalse(TextTables.AddMissing(GameText.TableName, PoolStrings.Lines()));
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
        }

        [Test]
        public void FontTable_ForEveryLanguage_PointsToItsRegisteredFont()
        {
            AssetTableCollection fonts = LocalizationEditorSettings.GetAssetTableCollection(GameText.AssetTableName);
            foreach (LocaleFont locale in PoolLocalization.Plan.Locales)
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
            string[] fonts = PoolLocalization.Plan.Locales.Select(locale => locale.FontPath).ToArray();
            foreach (string scene in ProjectSetup.GameScenes())
            {
                CollectionAssert.IsEmpty(AssetDatabase.GetDependencies(scene, false).Intersect(fonts), scene);
            }
        }

        private static List<char> Missing(string code, string text)
        {
            return code == PoolStrings.KoreanCode ? JuaFontBuilder.FindMissingGlyphs(text) : FredokaFontBuilder.FindMissingGlyphs(text);
        }

        private static StringTableCollection Strings()
        {
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(GameText.TableName);
            Assert.IsNotNull(collection, "표가 없다. CatGames > Pool > Rebuild World 를 돌린다");
            return collection;
        }

        private static StringTable Table(string code)
        {
            return (StringTable)Strings().GetTable(new LocaleIdentifier(code));
        }
    }
}
