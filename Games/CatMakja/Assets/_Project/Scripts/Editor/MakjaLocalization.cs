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
using CatGames.CatMakja.Core;
using CatGames.Core.Localization;
using CatGames.UI.Editor;
using TMPro;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 현지화의 설정, Locale, 표 컬렉션(GameText, GameAssets), 시작 언어 선택기, 글꼴 표를 코드로 만든다.
    /// 전부 없을 때만 만들고 값이 다를 때만 쓴다. 표와 Locale 은 지우지 않는다 (키의 id 가 달라진다).
    /// </summary>
    internal static class MakjaLocalization
    {
        public const string InitializeSynchronouslyField = "m_InitializeSynchronously";

        private const int SelectorCount = 3;

        /// <summary>설정부터 글꼴 표까지 전부. 씬을 열기 전에 부른다.</summary>
        public static void Build()
        {
            MakjaDataBuilder.EnsureFolder(MakjaPaths.LocalesFolder);
            MakjaDataBuilder.EnsureFolder(MakjaPaths.TablesFolder);

            LocalizationSettings settings = EnsureSettingsAsset();
            EnsureLocales();
            ConfigureSettings(settings);
            EnsureAddressablesOptions();
            EnsureTables();
            MakjaStrings.AddMissing();
            EnsureFonts();
            EnsureFontTable();
            AssetDatabase.SaveAssets();
        }

        /// <summary>그 언어의 글꼴 에셋. 한국어는 공통 패키지의 Jua 다.</summary>
        public static string FontPath(string localeCode)
        {
            return localeCode == MakjaStrings.KoreanCode ? JuaFontBuilder.AssetPath : MakjaPaths.EnglishFont;
        }

        private static LocalizationSettings EnsureSettingsAsset()
        {
            var settings = AssetDatabase.LoadAssetAtPath<LocalizationSettings>(MakjaPaths.LocalizationSettings);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<LocalizationSettings>();
                AssetDatabase.CreateAsset(settings, MakjaPaths.LocalizationSettings);
            }

            // ProjectSettings/EditorBuildSettings.asset 에 설정 에셋을 적는다
            if (LocalizationEditorSettings.ActiveLocalizationSettings != settings)
            {
                LocalizationEditorSettings.ActiveLocalizationSettings = settings;
            }

            return settings;
        }

        private static void EnsureLocales()
        {
            foreach (string code in MakjaStrings.LocaleCodes())
            {
                string path = MakjaPaths.Locale(code);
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
            // 비동기(기본)면 언어를 바꾼 뒤 13–15 프레임 동안 옛 글자가 남는다 (.claude/rules/localization.md 의 실측)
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

            bool changed = false;
            LocalizedStringDatabase strings = settings.GetStringDatabase();
            if (strings.AsynchronousBehaviour != AsynchronousBehaviour.ForceSynchronous)
            {
                strings.AsynchronousBehaviour = AsynchronousBehaviour.ForceSynchronous;
                changed = true;
            }

            if (strings.DefaultTable.TableCollectionName != GameText.TableName)
            {
                strings.DefaultTable = GameText.TableName;
                changed = true;
            }

            LocalizedAssetDatabase assets = settings.GetAssetDatabase();
            if (assets.AsynchronousBehaviour != AsynchronousBehaviour.ForceSynchronous)
            {
                assets.AsynchronousBehaviour = AsynchronousBehaviour.ForceSynchronous;
                changed = true;
            }

            // 저장된 언어 → 기기 언어 → 영어
            List<IStartupLocaleSelector> selectors = settings.GetStartupLocaleSelectors();
            if (!HasExpectedSelectors(selectors))
            {
                selectors.Clear();
                selectors.Add(new SavedLanguageSelector());
                selectors.Add(new DeviceLanguageSelector());
                selectors.Add(new SpecificLocaleSelector { LocaleId = new LocaleIdentifier(MakjaStrings.EnglishCode) });
                changed = true;
            }

            if (changed) EditorUtility.SetDirty(settings);
        }

        private static bool HasExpectedSelectors(List<IStartupLocaleSelector> selectors)
        {
            return selectors.Count == SelectorCount
                && selectors[0] is SavedLanguageSelector
                && selectors[1] is DeviceLanguageSelector
                && selectors[2] is SpecificLocaleSelector specific
                && specific.LocaleId.Code == MakjaStrings.EnglishCode;
        }

        private static void EnsureAddressablesOptions()
        {
            // 플레이어를 빌드할 때 표와 글꼴이 함께 묶이게 한다. 기본값은 사람마다 다른 Preferences 를 따른다.
            AddressableAssetSettings addressables = AddressableAssetSettingsDefaultObject.GetSettings(true);
            if (addressables.BuildAddressablesWithPlayerBuild == AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer) return;
            addressables.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;
            EditorUtility.SetDirty(addressables);
        }

        private static void EnsureTables()
        {
            EnsureCollection(
                LocalizationEditorSettings.GetStringTableCollection(GameText.TableName)
                ?? LocalizationEditorSettings.CreateStringTableCollection(GameText.TableName, MakjaPaths.TablesFolder));
            EnsureCollection(
                LocalizationEditorSettings.GetAssetTableCollection(GameText.AssetTableName)
                ?? LocalizationEditorSettings.CreateAssetTableCollection(GameText.AssetTableName, MakjaPaths.TablesFolder));
        }

        // 언어마다 표가 있고 전부 미리 읽기 표시가 있게 한다
        private static void EnsureCollection(LocalizationTableCollection collection)
        {
            foreach (string code in MakjaStrings.LocaleCodes())
            {
                var identifier = new LocaleIdentifier(code);
                LocalizationTable table = collection.GetTable(identifier) ?? collection.AddNewTable(identifier);
                if (!LocalizationEditorSettings.GetPreloadTableFlag(table))
                {
                    LocalizationEditorSettings.SetPreloadTableFlag(table, true);
                }
            }
        }

        private static void EnsureFonts()
        {
            JuaFontBuilder.Ensure();
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(MakjaPaths.EnglishFont) != null) return;

            // 글꼴 표는 Resources 안의 에셋을 가리킬 수 없다 (Addressables 가 하위 에셋을 못 읽는다). TMP 기본 글꼴의 사본을 밖에 둔다.
            TMP_FontAsset original = TMP_Settings.defaultFontAsset;
            if (original == null)
            {
                throw new InvalidOperationException("TMP 기본 글꼴이 없다. CatGames > Setup > Import TMP Essentials 를 먼저 돌린다");
            }

            MakjaDataBuilder.EnsureFolder(MakjaPaths.FontsFolder);
            if (!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(original), MakjaPaths.EnglishFont))
            {
                throw new InvalidOperationException("글꼴 사본을 만들지 못했다: " + MakjaPaths.EnglishFont);
            }
        }

        private static void EnsureFontTable()
        {
            AssetTableCollection fonts = LocalizationEditorSettings.GetAssetTableCollection(GameText.AssetTableName);
            bool changed = false;
            foreach (string code in MakjaStrings.LocaleCodes())
            {
                var table = (AssetTable)fonts.GetTable(new LocaleIdentifier(code));
                string path = FontPath(code);
                AssetTableEntry entry = table.GetEntry(GameText.FontKey);
                if (entry != null && entry.Guid == AssetDatabase.AssetPathToGUID(path)) continue;
                fonts.AddAssetToTable(table, GameText.FontKey, MakjaDataBuilder.LoadRequired<TMP_FontAsset>(path));
                changed = true;
            }

            if (!changed) return;
            EditorUtility.SetDirty(fonts);
            EditorUtility.SetDirty(fonts.SharedData);
            LocalizationEditorSettings.EditorEvents.RaiseCollectionModified(null, fonts);
        }
    }
}
