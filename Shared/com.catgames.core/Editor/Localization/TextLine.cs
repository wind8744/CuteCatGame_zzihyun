using System;
using System.Collections.Generic;

namespace CatGames.Core.Localization.Editor
{
    /// <summary>문구 표의 키 하나와 언어마다의 시작 글.</summary>
    public sealed class TextLine
    {
        private readonly Dictionary<string, string> _texts = new Dictionary<string, string>();

        /// <param name="key">표의 키.</param>
        /// <param name="texts">(언어의 코드, 글) 들. 빈 글은 받지 않는다: 화면에 `No translation found` 가 뜬다.</param>
        public TextLine(string key, params (string LocaleCode, string Text)[] texts)
        {
            Key = key;
            foreach ((string code, string text) in texts)
            {
                if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException("글이 비어 있다: " + code + "/" + key, nameof(texts));
                _texts.Add(code, text);
            }
        }

        /// <summary>표의 키.</summary>
        public string Key { get; }

        /// <summary>그 언어의 시작 글. 없으면 KeyNotFoundException.</summary>
        public string Get(string localeCode)
        {
            return _texts.TryGetValue(localeCode, out string text) ? text : throw new KeyNotFoundException("시작 글이 없다: " + localeCode + "/" + Key);
        }
    }
}
