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
        internal const string KoreanCode = "ko";

        // 글꼴 에셋 (빌더의 PlaceholderFonts 와 같은 경로. Jua 는 공통 패키지 com.catgames.ui 에 있다). 테스트는 빌더를 부르지 않으므로 자기 상수를 둔다.
        internal const string JuaAssetPath = "Packages/com.catgames.ui/Runtime/Fonts/FNT_Jua_SDF.asset";
        // 영어의 글꼴 표가 가리키는 에셋. UI 키트 B (M10b S5) 에서 Jua 다. 시안 A·C 면 FNT_LiberationSans_SDF.asset 으로 돌린다.
        internal const string EnglishFontAssetPath = "Packages/com.catgames.ui/Runtime/Fonts/FNT_Jua_SDF.asset";
        internal const string JuaFontFilePath = "Packages/com.catgames.ui/Runtime/Fonts/FNT_Jua.ttf";
        internal const string FontKey = "font.ui";

        /// <summary>한국어 대사 한 줄의 최대 글자 수 (빌더의 한도와 같다. 초안의 최장 대사는 23자).</summary>
        internal const int MaxKoreanDialogueLength = 28;

        /// <summary>글꼴 에셋의 줄 높이 비율 (em). Jua 의 원래 1.25 em 를 정산 본문이 들어가는 1.15 em 로 맞춘다.</summary>
        internal const float JuaLineHeightEm = 1.15f;

        /// <summary>빌더가 만드는 Locale 의 코드 (영어, 한국어). 호출마다 새 배열.</summary>
        internal static string[] LocaleCodes()
        {
            return new[] { EnglishCode, KoreanCode };
        }

        /// <summary>한국어에서 영문자를 써도 되는 키: 키보드 글쇠의 이름 (M10d S6b). 호출마다 새 배열.</summary>
        internal static string[] KoreanLatinAllowedKeys()
        {
            return new[] { "key.bag", "key.map" };
        }

        /// <summary>한국어에서 자리표시 바로 뒤에 조사를 써도 되는 키 (계절 이름이 오는 한 키). 호출마다 새 배열.</summary>
        internal static string[] KoreanParticleAllowedKeys()
        {
            return new[] { "summary.seasonCome" };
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

        /// <summary>한국어 표.</summary>
        internal static StringTable Korean()
        {
            return Table(KoreanCode);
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
