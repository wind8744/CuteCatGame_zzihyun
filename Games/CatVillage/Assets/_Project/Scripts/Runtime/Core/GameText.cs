using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine.Localization.Pseudo;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using CatGames.Core;

namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 화면 문구의 표 이름과 조회. 언어 상태는 갖지 않는다 (지금 언어는 패키지의 LocalizationSettings.SelectedLocale 이 전부다).
    /// 표 조회는 호출마다 할당이 있으므로 Update 계열에서 부르지 않는다.
    /// </summary>
    public static class GameText
    {
        /// <summary>화면 문구의 String Table Collection 이름.</summary>
        public const string TableName = "GameText";

        /// <summary>언어별 글꼴의 Asset Table Collection 이름.</summary>
        public const string AssetTableName = "GameAssets";

        /// <summary>글꼴 표의 키.</summary>
        public const string FontKey = "font.ui";

        /// <summary>지금 언어의 표. 받은 자리에서 쓰고 필드에 담지 않는다 (언어가 바뀌면 낡는다).</summary>
        public static StringTable CurrentTable()
        {
            return LocalizationSettings.StringDatabase.GetTable(TableName);
        }

        /// <summary>표의 글자. 키가 없거나 값이 비었으면 키를 그대로 돌려주고 경고를 남긴다. table 이 null 이면 ArgumentNullException.</summary>
        public static string Get(StringTable table, string key)
        {
            return Read(table, key, null);
        }

        /// <summary>자리표시 {0} 을 채운 글자. 인자는 글자만 받는다 (수는 부르는 쪽이 InvariantCulture 로 바꾼다).</summary>
        public static string Format(StringTable table, string key, string arg0)
        {
            return Read(table, key, new object[] { arg0 });
        }

        /// <summary>자리표시 {0} {1} 을 채운 글자.</summary>
        public static string Format(StringTable table, string key, string arg0, string arg1)
        {
            return Read(table, key, new object[] { arg0, arg1 });
        }

        private static string Read(StringTable table, string key, IList<object> args)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            StringTableEntry entry = table.GetEntry(key);

            // 문화권을 고정해 LocalizationSettings 를 건드리지 않는다 (표 에셋만으로 EditMode 에서 부를 수 있다).
            string text = entry?.GetLocalizedString(CultureInfo.InvariantCulture, args, (PseudoLocale)null);
            if (string.IsNullOrEmpty(text))
            {
                CatLog.Warn("[GameText] MissingText: 표에 글자가 없다: " + key);
                return key;
            }

            return text;
        }
    }
}
