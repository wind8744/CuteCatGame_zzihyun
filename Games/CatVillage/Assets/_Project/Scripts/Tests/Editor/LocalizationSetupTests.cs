using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Localization;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using CatGames.Core.Localization;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 빌더가 만든 Localization 설정(Locale, 시작 언어 선택기, 동기 읽기, 미리 읽기, Addressables 옵션)이 명세와 맞는지 본다.
    /// 여기가 깨지면 에셋이 아니라 빌더(PlaceholderLocalization)를 고치고 다시 돌린다.
    /// </summary>
    public sealed class LocalizationSetupTests
    {
        private const string InitializeSynchronouslyField = "m_InitializeSynchronously";

        [Test]
        public void Settings_IsActiveAndAtProjectPath()
        {
            var atPath = AssetDatabase.LoadAssetAtPath<LocalizationSettings>(TestStrings.LocalizationSettingsPath);

            Assert.IsNotNull(atPath, "설정 에셋이 없다: " + TestStrings.LocalizationSettingsPath);
            Assert.AreSame(atPath, LocalizationEditorSettings.ActiveLocalizationSettings, "프로젝트의 설정으로 지정돼 있지 않다");
        }

        [Test]
        public void Locales_InSettings_MatchBuildList()
        {
            var actual = new HashSet<string>();
            foreach (Locale locale in LocalizationEditorSettings.GetLocales())
            {
                actual.Add(locale.Identifier.Code);
            }

            CollectionAssert.AreEquivalent(TestStrings.LocaleCodes(), actual);
        }

        [Test]
        public void StartupSelectors_AreSavedThenDeviceThenEnglish()
        {
            List<IStartupLocaleSelector> selectors = LoadSettings().GetStartupLocaleSelectors();

            Assert.AreEqual(3, selectors.Count);
            Assert.AreEqual(typeof(SavedLanguageSelector), selectors[0].GetType());
            Assert.AreEqual(typeof(DeviceLanguageSelector), selectors[1].GetType());
            var fallback = selectors[2] as SpecificLocaleSelector;
            Assert.IsNotNull(fallback, "셋째 선택기가 SpecificLocaleSelector 가 아니다");
            Assert.AreEqual(TestStrings.EnglishCode, fallback.LocaleId.Code);
        }

        [Test]
        public void Settings_InitializeSynchronously_IsTrue()
        {
            var serialized = new SerializedObject(LoadSettings());

            Assert.IsTrue(serialized.FindProperty(InitializeSynchronouslyField).boolValue);
        }

        [Test]
        public void Databases_AsynchronousBehaviour_IsForceSynchronous()
        {
            LocalizationSettings settings = LoadSettings();

            Assert.AreEqual(AsynchronousBehaviour.ForceSynchronous, settings.GetStringDatabase().AsynchronousBehaviour);
            Assert.AreEqual(AsynchronousBehaviour.ForceSynchronous, settings.GetAssetDatabase().AsynchronousBehaviour);
        }

        [Test]
        public void Tables_ForEveryLocale_ArePreloaded()
        {
            LocalizationTableCollection[] collections =
            {
                LocalizationEditorSettings.GetStringTableCollection(TestStrings.TableName),
                LocalizationEditorSettings.GetAssetTableCollection(TestStrings.AssetTableName),
            };
            foreach (LocalizationTableCollection collection in collections)
            {
                Assert.IsNotNull(collection, "표 컬렉션이 없다");
                foreach (string code in TestStrings.LocaleCodes())
                {
                    LocalizationTable table = collection.GetTable(new LocaleIdentifier(code));
                    Assert.IsNotNull(table, collection.TableCollectionName + " 에 " + code + " 표가 없다");
                    Assert.IsTrue(
                        LocalizationEditorSettings.GetPreloadTableFlag(table),
                        collection.TableCollectionName + " / " + code + " 에 미리 읽기 표시가 없다");
                }
            }
        }

        [Test]
        public void Addressables_WithPlayerBuild_AreBuilt()
        {
            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.GetSettings(false);

            Assert.IsNotNull(settings, "Addressables 설정이 없다");
            Assert.AreEqual(
                AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer,
                settings.BuildAddressablesWithPlayerBuild);
        }

        [Test]
        public void StringDatabase_DefaultTable_IsGameText()
        {
            Assert.AreEqual(TestStrings.TableName, LoadSettings().GetStringDatabase().DefaultTable.TableCollectionName);
        }

        private static LocalizationSettings LoadSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<LocalizationSettings>(TestStrings.LocalizationSettingsPath);
            Assert.IsNotNull(settings, "설정 에셋이 없다: " + TestStrings.LocalizationSettingsPath);
            return settings;
        }
    }
}
