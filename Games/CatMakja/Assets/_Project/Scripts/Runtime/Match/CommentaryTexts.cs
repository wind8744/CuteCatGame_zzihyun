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
    /// 이 경기의 중계 문구: 표의 글에 출전한 고양이들의 이름을 미리 넣어 둔다. 대진 카드가 떠 있는 동안 한 번 만들어,
    /// 달리는 동안에는 표를 읽지도 글을 만들지도 않는다. 초가 들어가는 줄만 턴이 끝난 순간에 만든다.
    /// </summary>
    internal sealed class CommentaryTexts
    {
        private const int Kinds = (int)CommentaryKind.Overtaken + 1;
        private const string SecondsMark = "{1}";

        // 가장 작은 글씨로 한 줄에 들어가는 너비와 글자의 너비 (글자 크기가 1). 두 글꼴에서 잰 값이다: 한글은 0.83, 나머지는 평균 0.46.
        // 크게 잡으면 들어가는 문장도 안 들어가는 줄 알고 낱말 사이에서 끊는다. 작게 잡아 어긋나면 LayoutTests 가 세 줄이 된 것을 잡는다.
        private const float RowWidth = 20.5f;
        private const float WideWidth = 0.83f;
        private const float NarrowWidth = 0.48f;
        private const char FirstWide = '\u1100';

        private readonly CommentarySetAsset _set;
        private readonly string _namePrefix;
        private PersonaAsset[] _cast = Array.Empty<PersonaAsset>();
        private readonly string[][] _lines = new string[Kinds][];
        private Locale _locale;
        private CommentaryTone _tone;

        public CommentaryTexts(CommentarySetAsset set, string namePrefix)
        {
            _set = set;
            _namePrefix = namePrefix;
        }

        /// <summary>출전한 고양이들의 이름으로 그 말투의 글을 만든다. 앞과 같은 고양이들이고 언어와 말투도 같으면 아무 일도 하지 않고 false 다.</summary>
        public bool Prepare(IMatchCast cast, CommentaryTone tone)
        {
            Locale locale = LocalizationSettings.SelectedLocale;
            if (_locale == locale && _tone == tone && IsSame(cast)) return false;
            _locale = locale;
            _tone = tone;
            if (_cast.Length != cast.Count) _cast = new PersonaAsset[cast.Count];
            for (int i = 0; i < _cast.Length; i++) _cast[i] = cast.Get(i);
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

        private bool IsSame(IMatchCast cast)
        {
            if (_cast.Length != cast.Count) return false;
            for (int i = 0; i < _cast.Length; i++)
            {
                if (_cast[i] != cast.Get(i)) return false;
            }

            return true;
        }

        /// <summary>그 줄의 글. who 는 이름이 들어갈 고양이다.</summary>
        public string Get(in CommentaryLine line, PersonaAsset who)
        {
            int cat = Math.Max(0, Array.IndexOf(_cast, who));
            string text = _lines[(int)line.Kind][line.Variant * _cast.Length + cat];
            return text.Contains(SecondsMark) ? text.Replace(SecondsMark, NumberText.Seconds(line.Hundredths)) : text;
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
        /// 문장이 길어 그렇게 되지 않는 글은 줄 바꿀 자리를 글에 직접 적는다: 말 덩어리가 어디서 끊기는지는 글쓴이가 안다 (CommentaryTests 가 빠진 글을 알린다).
        /// </summary>
        internal static string BreakRows(string text)
        {
            if (text.IndexOf('\n') >= 0) return text;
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

            if (best < 0 && !FitsOneRow(text)) best = MiddleSpace(text);
            return best < 0 ? text : text.Substring(0, best) + "\n" + text.Substring(best + 1);
        }

        /// <summary>한 줄에 다 들어가는가.</summary>
        internal static bool FitsOneRow(string text)
        {
            return WidthOf(text, 0, text.Length) <= RowWidth;
        }

        // 적어 둔 자리가 없을 때의 대비책: 두 줄의 길이가 비슷한 낱말 사이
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
            for (int i = from; i < to; i++) width += text[i] >= FirstWide ? WideWidth : NarrowWidth;
            return width;
        }

        private static string Text(string key)
        {
            return LocalizationSettings.StringDatabase.GetLocalizedString(GameText.TableName, key);
        }
    }
}
