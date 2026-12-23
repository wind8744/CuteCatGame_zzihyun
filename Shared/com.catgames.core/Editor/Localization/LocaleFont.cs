using System;

namespace CatGames.Core.Localization.Editor
{
    /// <summary>언어 하나와 그 언어의 글꼴 에셋.</summary>
    public readonly struct LocaleFont
    {
        /// <param name="localeCode">언어의 코드 ("ko", "en").</param>
        /// <param name="fontPath">TMP 글꼴 에셋의 경로.</param>
        public LocaleFont(string localeCode, string fontPath)
        {
            if (string.IsNullOrEmpty(localeCode)) throw new ArgumentException("언어의 코드가 비어 있다", nameof(localeCode));
            if (string.IsNullOrEmpty(fontPath)) throw new ArgumentException("글꼴의 경로가 비어 있다: " + localeCode, nameof(fontPath));
            LocaleCode = localeCode;
            FontPath = fontPath;
        }

        /// <summary>언어의 코드.</summary>
        public string LocaleCode { get; }

        /// <summary>TMP 글꼴 에셋의 경로.</summary>
        public string FontPath { get; }
    }
}
