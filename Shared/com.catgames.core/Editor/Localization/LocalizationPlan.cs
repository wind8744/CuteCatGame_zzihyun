using System;
using System.Collections.Generic;

namespace CatGames.Core.Localization.Editor
{
    /// <summary>게임 하나의 현지화 구성: 에셋을 둘 폴더, 표의 이름, 언어와 글꼴. LocalizationProject 가 이대로 만든다.</summary>
    public sealed class LocalizationPlan
    {
        /// <param name="folder">현지화 에셋을 둘 폴더 (Assets/_Project/Localization). 있어야 한다.</param>
        /// <param name="textTable">화면 문구의 String Table Collection 이름.</param>
        /// <param name="assetTable">언어별 글꼴의 Asset Table Collection 이름.</param>
        /// <param name="fontKey">글꼴 표의 키.</param>
        /// <param name="fallbackCode">저장된 언어도 기기 언어도 맞지 않을 때의 언어.</param>
        /// <param name="locales">언어들. fallbackCode 가 들어 있어야 한다.</param>
        public LocalizationPlan(string folder, string textTable, string assetTable, string fontKey, string fallbackCode, params LocaleFont[] locales)
        {
            if (!Array.Exists(locales, locale => locale.LocaleCode == fallbackCode))
            {
                throw new ArgumentException("기본 언어가 언어 목록에 없다: " + fallbackCode, nameof(fallbackCode));
            }

            Folder = folder;
            TextTable = textTable;
            AssetTable = assetTable;
            FontKey = fontKey;
            FallbackCode = fallbackCode;
            Locales = locales;
        }

        /// <summary>현지화 에셋의 폴더.</summary>
        public string Folder { get; }

        /// <summary>문구 표의 이름.</summary>
        public string TextTable { get; }

        /// <summary>글꼴 표의 이름.</summary>
        public string AssetTable { get; }

        /// <summary>글꼴 표의 키.</summary>
        public string FontKey { get; }

        /// <summary>기본 언어.</summary>
        public string FallbackCode { get; }

        /// <summary>언어와 글꼴.</summary>
        public IReadOnlyList<LocaleFont> Locales { get; }

        /// <summary>Localization Settings 에셋의 경로.</summary>
        public string SettingsPath => Folder + "/SO_LocalizationSettings_Main.asset";

        /// <summary>표의 폴더.</summary>
        public string TablesFolder => Folder + "/Tables";

        /// <summary>Locale 에셋의 폴더.</summary>
        public string LocalesFolder => Folder + "/Locales";

        /// <summary>그 언어의 Locale 에셋. 이름이 Addressables 의 그룹 이름에 들어가므로 바꾸지 않는다.</summary>
        public string LocalePath(string localeCode)
        {
            return LocalesFolder + "/Locale_" + localeCode + ".asset";
        }
    }
}
