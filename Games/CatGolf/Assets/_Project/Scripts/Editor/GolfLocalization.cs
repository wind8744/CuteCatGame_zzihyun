using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using CatGames.CatGolf.Core;
using CatGames.Core.Localization.Editor;
using CatGames.UI.Editor;

namespace CatGames.CatGolf.Editor
{
    /// <summary>이 게임의 현지화: 한국어와 영어, 문구 표와 글꼴 표. 만드는 절차는 공통 패키지의 LocalizationProject 가 맡는다. 씬을 열기 전에 부른다.</summary>
    internal static class GolfLocalization
    {
        public static LocalizationPlan Plan => new LocalizationPlan(
            GolfPaths.LocalizationFolder,
            GameText.TableName,
            GameText.AssetTableName,
            GameText.FontKey,
            GolfStrings.EnglishCode,
            new LocaleFont(GolfStrings.KoreanCode, JuaFontBuilder.AssetPath),
            new LocaleFont(GolfStrings.EnglishCode, FredokaFontBuilder.AssetPath));

        public static void Build()
        {
            JuaFontBuilder.Ensure();
            FredokaFontBuilder.Ensure();
            LocalizationProject.Ensure(Plan);
            TextTables.AddMissing(GameText.TableName, GolfStrings.Lines());
            TextTables.Write(GameText.TableName, GolfStrings.Names());
            foreach (LocaleFont locale in Plan.Locales) EnsureLogo(locale.LocaleCode);
        }

        // 로고는 언어마다 다른 그림이다. 표가 가리키고, 타이틀이 지금 언어의 것만 읽는다.
        private static void EnsureLogo(string code)
        {
            AssetTableCollection assets = LocalizationEditorSettings.GetAssetTableCollection(GameText.AssetTableName);
            var table = (AssetTable)assets.GetTable(new LocaleIdentifier(code));
            string guid = AssetDatabase.AssetPathToGUID(GolfPaths.Logo(code));
            AssetTableEntry entry = table.GetEntry(GameText.LogoKey);
            if (entry != null && entry.Guid == guid && AddressableAssetSettingsDefaultObject.Settings.FindAssetEntry(guid) != null) return;
            assets.AddAssetToTable(table, GameText.LogoKey, GolfArtBuilder.Load<Sprite>(GolfPaths.Logo(code)));
            EditorUtility.SetDirty(table);
            EditorUtility.SetDirty(assets);
            EditorUtility.SetDirty(assets.SharedData);
        }
    }
}
