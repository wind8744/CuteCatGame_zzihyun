using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using CatGames.CatVillage.Core;
using CatGames.Core.Localization;
using TMPro;
using static CatGames.CatVillage.Editor.EditorAssetUtil;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// Unity Localization 의 설정, Locale 에셋, 표 컬렉션(GameText, GameAssets), 시작 언어 선택기, Addressables 옵션을 코드로 만든다.
    /// 전부 없을 때만 만들고 값이 다를 때만 쓴다: 두 번 돌려도 에셋이 같다. 표와 Locale 은 지우지 않는다
    /// (키의 id 가 시각으로 발급돼 지웠다 다시 만들면 달라진다). 표의 내용은 PlaceholderStrings 가 채운다.
    /// </summary>
    internal static class PlaceholderLocalization
    {
        internal const string LocalizationFolder = PlaceholderWorldBuilder.ProjectRoot + "/Localization";
        internal const string LocalesFolder = LocalizationFolder + "/Locales";
        internal const string TablesFolder = LocalizationFolder + "/Tables";
        internal const string SettingsAssetPath = LocalizationFolder + "/SO_LocalizationSettings_Main.asset";

        private const string LocaleAssetPrefix = "/Locale_";
        private const string AssetExtension = ".asset";
        private const string InitializeSynchronouslyField = "m_InitializeSynchronously";
        private const string FallbackLanguageCode = "en";
        private const int StartupSelectorCount = 3;

        /// <summary>그 언어의 Locale 에셋 경로. 에셋의 이름은 Addressables 그룹 이름에 들어가므로 만든 뒤에 바꾸지 않는다.</summary>
        internal static string GetLocaleAssetPath(string code)
        {
            return LocalesFolder + LocaleAssetPrefix + code + AssetExtension;
        }

        /// <summary>설정, Locale, 표 컬렉션, 선택기, Addressables 옵션을 만들거나 맞춘다. 씬을 열기 전에 부른다.</summary>
        internal static void EnsureSettings()
        {
            EnsureFolder(LocalesFolder);
            EnsureFolder(TablesFolder);

            LocalizationSettings settings = EnsureSettingsAsset();
            EnsureLocales();
            ConfigureSettings(settings);
            EnsureAddressablesOptions();
            EnsureTables();
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// 글꼴 표(GameAssets)의 font.ui 에 언어마다의 글꼴을 넣는다 (Addressables 에도 등록된다). 같은 글꼴이 이미 들어 있으면 아무것도 하지 않는다.
        /// PlaceholderFonts.EnsureFonts 다음에 부른다.
        /// </summary>
        internal static void EnsureFontTable()
        {
            AssetTableCollection fonts = LocalizationEditorSettings.GetAssetTableCollection(GameText.AssetTableName);
            if (fonts == null)
            {
                throw new InvalidOperationException("글꼴의 표가 없다: " + GameText.AssetTableName + ". PlaceholderLocalization.EnsureSettings 를 먼저 부른다.");
            }

            bool changed = false;
            PlaceholderStrings.LanguageSpec[] languages = PlaceholderStrings.CreateLanguages();
            for (int i = 0; i < languages.Length; i++)
            {
                var table = fonts.GetTable(new LocaleIdentifier(languages[i].Code)) as AssetTable;
                if (table == null)
                {
                    throw new InvalidOperationException("글꼴의 표에 그 언어의 표가 없다: " + languages[i].Code);
                }

                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(languages[i].FontAssetPath);
                if (font == null)
                {
                    throw new InvalidOperationException("글꼴 에셋이 없다: " + languages[i].FontAssetPath + ". PlaceholderFonts.EnsureFonts 를 먼저 부른다.");
                }

                AssetTableEntry entry = table.GetEntry(GameText.FontKey);
                if (entry != null && entry.Guid == AssetDatabase.AssetPathToGUID(languages[i].FontAssetPath))
                {
                    continue;
                }

                fonts.AddAssetToTable(table, GameText.FontKey, font);
                changed = true;
            }

            if (changed)
            {
                EditorUtility.SetDirty(fonts);
                EditorUtility.SetDirty(fonts.SharedData);
                LocalizationEditorSettings.EditorEvents.RaiseCollectionModified(null, fonts);
            }

            AssetDatabase.SaveAssets();
        }

        /// <summary>문구의 String Table Collection. 없으면 InvalidOperationException (EnsureSettings 를 먼저 부른다).</summary>
        internal static StringTableCollection GetStringCollection()
        {
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(GameText.TableName);
            if (collection == null)
            {
                throw new InvalidOperationException("문구의 표가 없다: " + GameText.TableName + ". PlaceholderLocalization.EnsureSettings 를 먼저 부른다.");
            }

            return collection;
        }

        // ------------------------------------------------------------------ 설정

        private static LocalizationSettings EnsureSettingsAsset()
        {
            var settings = AssetDatabase.LoadAssetAtPath<LocalizationSettings>(SettingsAssetPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<LocalizationSettings>();
                AssetDatabase.CreateAsset(settings, SettingsAssetPath);
            }

            // 이 한 줄이 ProjectSettings/EditorBuildSettings.asset 에 설정 에셋을 적는다.
            if (LocalizationEditorSettings.ActiveLocalizationSettings != settings)
            {
                LocalizationEditorSettings.ActiveLocalizationSettings = settings;
            }

            return settings;
        }

        private static void EnsureLocales()
        {
            PlaceholderStrings.LanguageSpec[] languages = PlaceholderStrings.CreateLanguages();
            for (int i = 0; i < languages.Length; i++)
            {
                string code = languages[i].Code;
                string path = GetLocaleAssetPath(code);
                var locale = AssetDatabase.LoadAssetAtPath<Locale>(path);
                if (locale == null)
                {
                    locale = Locale.CreateLocale(code);
                    AssetDatabase.CreateAsset(locale, path);
                }

                if (LocalizationEditorSettings.GetLocale(new LocaleIdentifier(code)) == null)
                {
                    LocalizationEditorSettings.AddLocale(locale);
                }
            }
        }

        private static void ConfigureSettings(LocalizationSettings settings)
        {
            // 기본(비동기)이면 언어를 바꾼 뒤 13-15 프레임 동안 옛 글자가 남는다 (S0 실측).
            var serialized = new SerializedObject(settings);
            SerializedProperty synchronously = serialized.FindProperty(InitializeSynchronouslyField);
            if (synchronously == null)
            {
                throw new InvalidOperationException("LocalizationSettings 에 직렬화 필드가 없다: " + InitializeSynchronouslyField);
            }

            if (!synchronously.boolValue)
            {
                synchronously.boolValue = true;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            // 꺼져 있던 창을 켤 때 글자와 글꼴이 그 프레임에 들어오도록 두 데이터베이스의 읽기를 동기로 둔다.
            bool changed = false;
            LocalizedStringDatabase stringDatabase = settings.GetStringDatabase();
            if (stringDatabase.AsynchronousBehaviour != AsynchronousBehaviour.ForceSynchronous)
            {
                stringDatabase.AsynchronousBehaviour = AsynchronousBehaviour.ForceSynchronous;
                changed = true;
            }

            if (stringDatabase.DefaultTable.TableCollectionName != GameText.TableName)
            {
                stringDatabase.DefaultTable = GameText.TableName;
                changed = true;
            }

            LocalizedAssetDatabase assetDatabase = settings.GetAssetDatabase();
            if (assetDatabase.AsynchronousBehaviour != AsynchronousBehaviour.ForceSynchronous)
            {
                assetDatabase.AsynchronousBehaviour = AsynchronousBehaviour.ForceSynchronous;
                changed = true;
            }

            changed |= ConfigureStartupSelectors(settings.GetStartupLocaleSelectors());
            if (changed)
            {
                EditorUtility.SetDirty(settings);
            }
        }

        // 저장된 언어 -> 기기 언어 -> en. 패키지 기본의 명령줄·시스템 선택기는 뺀다.
        private static bool ConfigureStartupSelectors(List<IStartupLocaleSelector> selectors)
        {
            if (HasExpectedSelectors(selectors))
            {
                return false;
            }

            selectors.Clear();
            selectors.Add(new SavedLanguageSelector());
            selectors.Add(new DeviceLanguageSelector());
            selectors.Add(new SpecificLocaleSelector { LocaleId = new LocaleIdentifier(FallbackLanguageCode) });
            return true;
        }

        private static bool HasExpectedSelectors(List<IStartupLocaleSelector> selectors)
        {
            if (selectors.Count != StartupSelectorCount
                || selectors[0] == null || selectors[0].GetType() != typeof(SavedLanguageSelector)
                || selectors[1] == null || selectors[1].GetType() != typeof(DeviceLanguageSelector))
            {
                return false;
            }

            return selectors[2] is SpecificLocaleSelector specific && specific.LocaleId.Code == FallbackLanguageCode;
        }

        private static void EnsureAddressablesOptions()
        {
            // 플레이어를 빌드할 때 표·글꼴 콘텐츠가 함께 빌드되게 한다. 기본값은 사람마다 다른 Preferences 를 따른다.
            AddressableAssetSettings addressables = AddressableAssetSettingsDefaultObject.GetSettings(true);
            if (addressables == null)
            {
                throw new InvalidOperationException("Addressables 설정을 만들 수 없다");
            }

            if (addressables.BuildAddressablesWithPlayerBuild != AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer)
            {
                addressables.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;
                EditorUtility.SetDirty(addressables);
            }
        }

        // ------------------------------------------------------------------ 표

        private static void EnsureTables()
        {
            StringTableCollection strings = LocalizationEditorSettings.GetStringTableCollection(GameText.TableName)
                ?? LocalizationEditorSettings.CreateStringTableCollection(GameText.TableName, TablesFolder);
            EnsureCollection(strings);

            AssetTableCollection assets = LocalizationEditorSettings.GetAssetTableCollection(GameText.AssetTableName)
                ?? LocalizationEditorSettings.CreateAssetTableCollection(GameText.AssetTableName, TablesFolder);
            EnsureCollection(assets);
        }

        // 언어마다 표가 있고 전부 미리 읽기 표시가 있게 한다 (언어를 더하면 그 언어의 표를 더한다).
        private static void EnsureCollection(LocalizationTableCollection collection)
        {
            PlaceholderStrings.LanguageSpec[] languages = PlaceholderStrings.CreateLanguages();
            for (int i = 0; i < languages.Length; i++)
            {
                var identifier = new LocaleIdentifier(languages[i].Code);
                LocalizationTable table = collection.GetTable(identifier) ?? collection.AddNewTable(identifier);
                if (!LocalizationEditorSettings.GetPreloadTableFlag(table))
                {
                    LocalizationEditorSettings.SetPreloadTableFlag(table, true);
                }
            }
        }
    }
}
