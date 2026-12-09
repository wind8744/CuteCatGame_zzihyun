using System.Collections.Generic;
using UnityEditor.Localization;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// EditMode 테스트가 화면 문구의 표(GameText)를 읽는 도우미. 빌더(Placeholder*)는 internal 이라 부르지 않는다:
    /// 경로·언어 목록·한도는 여기에 자기 상수로 둔다. 표는 LocalizationEditorSettings 로 읽는다.
    /// </summary>
    internal static class TestStrings
    {
        internal const string TableName = "GameText";
        internal const string AssetTableName = "GameAssets";
        internal const string LocalizationSettingsPath = "Assets/_Project/Localization/SO_LocalizationSettings_Main.asset";
        internal const string EnglishCode = "en";

        /// <summary>빌더가 만드는 Locale 의 코드 (S1 은 영어 하나. S4 에 ko 가 더해진다). 호출마다 새 배열.</summary>
        internal static string[] LocaleCodes()
        {
            return new[] { EnglishCode };
        }

        /// <summary>GameText 의 String Table Collection. 없으면 실패한다 (빌더를 돌리지 않았다).</summary>
        internal static StringTableCollection Collection()
        {
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(TableName);
            Assert.IsNotNull(collection, "문구의 표가 없다: " + TableName + ". 빌더(Rebuild Placeholder World)를 돌린다.");
            return collection;
        }

        /// <summary>그 언어의 표.</summary>
        internal static StringTable Table(string code)
        {
            var table = Collection().GetTable(new LocaleIdentifier(code)) as StringTable;
            Assert.IsNotNull(table, "그 언어의 표가 없다: " + code);
            return table;
        }

        /// <summary>영어 표.</summary>
        internal static StringTable English()
        {
            return Table(EnglishCode);
        }

        /// <summary>그 언어의 표 전체를 키 -> 글자로 읽는다.</summary>
        internal static Dictionary<string, string> Texts(string code)
        {
            StringTable table = Table(code);
            var texts = new Dictionary<string, string>();
            foreach (StringTableEntry entry in table.Values)
            {
                texts.Add(entry.Key, entry.Value);
            }

            return texts;
        }
    }
}
