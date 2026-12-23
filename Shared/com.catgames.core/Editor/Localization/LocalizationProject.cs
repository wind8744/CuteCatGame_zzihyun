using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using TMPro;

namespace CatGames.Core.Localization.Editor
{
    /// <summary>
    /// 현지화의 설정, Locale, 표 컬렉션 둘, 시작 언어 선택기, 글꼴 표를 코드로 만든다 (.claude/rules/localization.md).
    /// 전부 없을 때만 만들고 값이 다를 때만 쓴다. 표와 Locale 은 지우지 않는다 (키의 id 가 달라진다).
    /// </summary>
    public static class LocalizationProject
    {
        /// <summary>초기화를 동기로 하는 칸. 패키지가 공개하지 않아 이름으로 찾는다.</summary>
        public const string InitializeSynchronouslyField = "m_InitializeSynchronously";

        private const int SelectorCount = 3;

        /// <summary>설정부터 글꼴 표까지 전부. 씬을 열기 전에 부른다. 글꼴 에셋이 먼저 있어야 한다.</summary>
        public static void Ensure(LocalizationPlan plan)
        {
            EnsureFolder(plan.LocalesFolder);
            EnsureFolder(plan.TablesFolder);
            LocalizationSettings settings = EnsureSettingsAsset(plan.SettingsPath);
            foreach (LocaleFont locale in plan.Locales) EnsureLocale(locale.LocaleCode, plan.LocalePath(locale.LocaleCode));
            Configure(settings, plan);
            EnsureAddressablesOptions();
            EnsureTables(plan, LocalizationEditorSettings.GetStringTableCollection(plan.TextTable)
                ?? LocalizationEditorSettings.CreateStringTableCollection(plan.TextTable, plan.TablesFolder));
            EnsureTables(plan, LocalizationEditorSettings.GetAssetTableCollection(plan.AssetTable)
                ?? LocalizationEditorSettings.CreateAssetTableCollection(plan.AssetTable, plan.TablesFolder));
            EnsureFontTable(plan);
            AssetDatabase.SaveAssets();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            AssetDatabase.CreateFolder(Path.GetDirectoryName(path), Path.GetFileName(path));
        }

        private static LocalizationSettings EnsureSettingsAsset(string path)
        {
            var settings = AssetDatabase.LoadAssetAtPath<LocalizationSettings>(path);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<LocalizationSettings>();
                AssetDatabase.CreateAsset(settings, path);
            }

            // ProjectSettings/EditorBuildSettings.asset 에 설정 에셋을 적는다
            if (LocalizationEditorSettings.ActiveLocalizationSettings != settings) LocalizationEditorSettings.ActiveLocalizationSettings = settings;
            return settings;
        }

        private static void EnsureLocale(string code, string path)
        {
            var locale = AssetDatabase.LoadAssetAtPath<Locale>(path);
            if (locale == null)
            {
                locale = Locale.CreateLocale(code);
                AssetDatabase.CreateAsset(locale, path);
            }

            if (LocalizationEditorSettings.GetLocale(new LocaleIdentifier(code)) == null) LocalizationEditorSettings.AddLocale(locale);
        }

        private static void Configure(LocalizationSettings settings, LocalizationPlan plan)
        {
            // 비동기(기본)면 언어를 바꾼 뒤 13–15 프레임 동안 옛 글자가 남는다 (실측)
            var serialized = new SerializedObject(settings);
            SerializedProperty synchronously = serialized.FindProperty(InitializeSynchronouslyField)
                ?? throw new InvalidOperationException("LocalizationSettings 에 직렬화 필드가 없다: " + InitializeSynchronouslyField);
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

            if (strings.DefaultTable.TableCollectionName != plan.TextTable)
            {
                strings.DefaultTable = plan.TextTable;
                changed = true;
            }

            LocalizedAssetDatabase assets = settings.GetAssetDatabase();
            if (assets.AsynchronousBehaviour != AsynchronousBehaviour.ForceSynchronous)
            {
                assets.AsynchronousBehaviour = AsynchronousBehaviour.ForceSynchronous;
                changed = true;
            }

            // 저장된 언어 → 기기 언어 → 기본 언어
            List<IStartupLocaleSelector> selectors = settings.GetStartupLocaleSelectors();
            if (!HasExpectedSelectors(selectors, plan.FallbackCode))
            {
                selectors.Clear();
                selectors.Add(new SavedLanguageSelector());
                selectors.Add(new DeviceLanguageSelector());
                selectors.Add(new SpecificLocaleSelector { LocaleId = new LocaleIdentifier(plan.FallbackCode) });
                changed = true;
            }

            if (changed) EditorUtility.SetDirty(settings);
        }

        private static bool HasExpectedSelectors(List<IStartupLocaleSelector> selectors, string fallbackCode)
        {
            return selectors.Count == SelectorCount
                && selectors[0] is SavedLanguageSelector
                && selectors[1] is DeviceLanguageSelector
                && selectors[2] is SpecificLocaleSelector specific
                && specific.LocaleId.Code == fallbackCode;
        }

        private static void EnsureAddressablesOptions()
        {
            // 플레이어를 빌드할 때 표와 글꼴이 함께 묶이게 한다. 기본값은 사람마다 다른 Preferences 를 따른다.
            AddressableAssetSettings addressables = AddressableAssetSettingsDefaultObject.GetSettings(true);
            if (addressables.BuildAddressablesWithPlayerBuild == AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer) return;
            addressables.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;
            EditorUtility.SetDirty(addressables);
        }

        // 언어마다 표가 있고 전부 미리 읽기 표시가 있게 한다
        private static void EnsureTables(LocalizationPlan plan, LocalizationTableCollection collection)
        {
            foreach (LocaleFont locale in plan.Locales)
            {
                var identifier = new LocaleIdentifier(locale.LocaleCode);
                LocalizationTable table = collection.GetTable(identifier) ?? collection.AddNewTable(identifier);
                if (!LocalizationEditorSettings.GetPreloadTableFlag(table)) LocalizationEditorSettings.SetPreloadTableFlag(table, true);
            }
        }

        private static void EnsureFontTable(LocalizationPlan plan)
        {
            AssetTableCollection fonts = LocalizationEditorSettings.GetAssetTableCollection(plan.AssetTable);
            bool changed = false;
            foreach (LocaleFont locale in plan.Locales)
            {
                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(locale.FontPath);
                if (font == null) throw new FileNotFoundException("글꼴 에셋이 없다: " + locale.FontPath);
                var table = (AssetTable)fonts.GetTable(new LocaleIdentifier(locale.LocaleCode));
                AssetTableEntry entry = table.GetEntry(plan.FontKey);

                // 글꼴 에셋을 지우고 다시 만들면 표는 맞아도 Addressables 의 등록이 빠져 있을 수 있다. 그러면 게임에서 글꼴을 찾지 못한다.
                string guid = AssetDatabase.AssetPathToGUID(locale.FontPath);
                bool isAddressable = AddressableAssetSettingsDefaultObject.Settings.FindAssetEntry(guid) != null;
                if (entry != null && entry.Guid == guid && isAddressable) continue;
                fonts.AddAssetToTable(table, plan.FontKey, font);
                changed = true;
            }

            if (!changed) return;
            EditorUtility.SetDirty(fonts);
            EditorUtility.SetDirty(fonts.SharedData);
            LocalizationEditorSettings.EditorEvents.RaiseCollectionModified(null, fonts);
        }
    }
}
