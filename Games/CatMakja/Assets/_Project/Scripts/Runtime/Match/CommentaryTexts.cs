using System;
using System.Text;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.UI;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 이 경기의 중계 문구: 표의 글에 출전한 넷의 이름을 미리 넣어 둔다. 대진 카드가 떠 있는 동안 한 번 만들어,
    /// 달리는 동안에는 표를 읽지도 글을 만들지도 않는다. 초가 들어가는 줄만 턴이 끝난 순간에 만든다.
    /// </summary>
    internal sealed class CommentaryTexts
    {
        private const int Kinds = (int)CommentaryKind.Tie + 1;
        private const string SecondsMark = "{1}";

        // 가장 작은 글씨로 한 줄에 들어가는 너비 (한글 한 자가 1). 어긋나면 LayoutTests 가 세 줄이 된 것을 잡는다.
        private const float RowWidth = 20f;
        private const float NarrowWidth = 0.54f;
        private const char FirstWide = '\u1100';

        private readonly CommentarySetAsset _set;
        private readonly string _namePrefix;
        private readonly PersonaAsset[] _cast = new PersonaAsset[4];
        private readonly string[][] _lines = new string[Kinds][];
        private Locale _locale;
        private CommentaryTone _tone;

        public CommentaryTexts(CommentarySetAsset set, string namePrefix)
        {
            _set = set;
            _namePrefix = namePrefix;
        }

        /// <summary>넷의 이름으로 그 말투의 글을 만든다. 앞과 같은 넷이고 언어와 말투도 같으면 아무 일도 하지 않고 false 다.</summary>
        public bool Prepare(PersonaAsset a, PersonaAsset b, PersonaAsset c, PersonaAsset d, CommentaryTone tone)
        {
            Locale locale = LocalizationSettings.SelectedLocale;
            if (_locale == locale && _tone == tone && _cast[0] == a && _cast[1] == b && _cast[2] == c && _cast[3] == d) return false;
            _locale = locale;
            _tone = tone;
            (_cast[0], _cast[1], _cast[2], _cast[3]) = (a, b, c, d);
            string[] names = Array.ConvertAll(_cast, persona => Text(_namePrefix + persona.PersonaName));
            for (int kind = 0; kind < Kinds; kind++)
            {
                int count = _set.GetRule((CommentaryKind)kind).LineCount;
                var lines = new string[count * _cast.Length];
                for (int i = 0; i < count; i++)
                {
                    string text = Text(CommentarySetAsset.KeyOf((CommentaryKind)kind, i, tone));
                    for (int cat = 0; cat < names.Length; cat++) lines[i * names.Length + cat] = BreakRows(text.Replace("{0}", names[cat]));
                }

                _lines[kind] = lines;
            }

            return true;
        }

        /// <summary>그 줄의 글. who 는 이름이 들어갈 고양이다.</summary>
        public string Get(in CommentaryLine line, PersonaAsset who)
        {
            int cat = Math.Max(0, Array.IndexOf(_cast, who));
            string text = _lines[(int)line.Kind][line.Variant * _cast.Length + cat];
            return line.Hundredths > 0 ? text.Replace(SecondsMark, NumberText.Seconds(line.Hundredths)) : text;
        }

        /// <summary>이 경기에 나올 수 있는 모든 글자 (글꼴이 미리 그려 둔다).</summary>
        public string AllLetters()
        {
            var all = new StringBuilder();
            foreach (string[] lines in _lines)
            {
                foreach (string line in lines) all.Append(line);
            }

            return all.ToString();
        }

        /// <summary>
        /// 문장 사이에서 줄을 바꾼다: 앞줄이 깔고 뒷줄이 받는다. 낱말로 흘리면 받는 말의 첫마디가 윗줄 끝에 먼저 보인다.
        /// 그래서는 한 줄에 다 들어가지 않으면 두 줄의 길이가 비슷한 낱말 사이에서 바꾼다.
        /// </summary>
        internal static string BreakRows(string text)
        {
            int best = -1;
            float bestWidth = RowWidth;
            for (int i = 1; i < text.Length - 1; i++)
            {
                bool isEnd = text[i] == ' ' && (text[i - 1] == '.' || text[i - 1] == '!' || text[i - 1] == '?');
                if (!isEnd || (i > 1 && text[i - 2] == '.')) continue;
                float width = Math.Max(WidthOf(text, 0, i), WidthOf(text, i + 1, text.Length));
                if (width > bestWidth) continue;
                best = i;
                bestWidth = width;
            }

            if (best < 0 && WidthOf(text, 0, text.Length) > RowWidth) best = MiddleSpace(text);
            return best < 0 ? text : text.Substring(0, best) + "\n" + text.Substring(best + 1);
        }

        private static int MiddleSpace(string text)
        {
            int best = -1;
            float bestWidth = float.MaxValue;
            for (int i = 1; i < text.Length - 1; i++)
            {
                if (text[i] != ' ') continue;
                float width = Math.Max(WidthOf(text, 0, i), WidthOf(text, i + 1, text.Length));
                if (width >= bestWidth) continue;
                best = i;
                bestWidth = width;
            }

            return best;
        }

        private static float WidthOf(string text, int from, int to)
        {
            float width = 0f;
            for (int i = from; i < to; i++) width += text[i] >= FirstWide ? 1f : NarrowWidth;
            return width;
        }

        private static string Text(string key)
        {
            return LocalizationSettings.StringDatabase.GetLocalizedString(GameText.TableName, key);
        }
    }
}
