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
        private const int Kinds = (int)CommentaryKind.AllyGone + 1;
        private const string SecondsMark = "{1}";

        // 가장 작은 글씨로 한 줄에 들어가는 너비와 글자의 너비 (글자 크기가 1). 두 글꼴에서 잰 값이다: 한글은 0.83, 나머지는 평균 0.46.
        // 크게 잡으면 들어가는 문장도 안 들어가는 줄 알고 낱말 사이에서 끊는다. 작게 잡아 어긋나면 LayoutTests 가 세 줄이 된 것을 잡는다.
        private const float RowWidth = 20.5f;
        private const float HumanNameSlack = 1.5f;
        private const float WideWidth = 0.83f;
        private const float NarrowWidth = 0.48f;
        private const char FirstWide = '\u1100';

        private readonly CommentarySetAsset _set;
        private readonly string _namePrefix;
        private readonly HumanNaming _naming;
        private PersonaAsset[] _cast = Array.Empty<PersonaAsset>();
        private CastName[] _who = Array.Empty<CastName>();
        private readonly string[][] _lines = new string[Kinds][];
        private Locale _locale;
        private CommentaryTone _tone;

        /// <summary>naming 은 사람이 모는 고양이를 부르는 법이다 (CastNames.Scheme).</summary>
        public CommentaryTexts(CommentarySetAsset set, string namePrefix, HumanNaming naming)
        {
            _set = set;
            _namePrefix = namePrefix;
            _naming = naming;
        }

        /// <summary>출전한 고양이들의 이름으로 그 말투의 글을 만든다. 앞과 같은 고양이들이고 언어와 말투도 같으면 아무 일도 하지 않고 false 다.</summary>
        public bool Prepare(IMatchCast cast, CommentaryTone tone)
        {
            Locale locale = LocalizationSettings.SelectedLocale;
            if (_locale == locale && _tone == tone && IsSame(cast)) return false;
            _locale = locale;
            _tone = tone;
            if (_cast.Length != cast.Count)
            {
                _cast = new PersonaAsset[cast.Count];
                _who = new CastName[cast.Count];
            }

            var names = new string[_cast.Length];
            var isHuman = new bool[_cast.Length];
            for (int i = 0; i < _cast.Length; i++)
            {
                _cast[i] = cast.Get(i);
                _who[i] = cast.NameOf(i);
                names[i] = CastNames.Resolve(_who[i], _cast[i], _namePrefix, _naming);
                isHuman[i] = CastNames.HumanKey(_who[i], _naming) != null;
            }

            for (int kind = 0; kind < Kinds; kind++)
            {
                int count = _set.GetRule((CommentaryKind)kind).LineCount;
                var lines = new string[count * _cast.Length];
                for (int i = 0; i < count; i++)
                {
                    string text = Text(CommentarySetAsset.KeyOf((CommentaryKind)kind, i, tone));
                    for (int cat = 0; cat < names.Length; cat++)
                    {
                        lines[i * names.Length + cat] = BreakRows(text.Replace("{0}", names[cat]), isHuman[cat]);
                    }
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
                if (_cast[i] != cast.Get(i) || !_who[i].Equals(cast.NameOf(i))) return false;
            }

            return true;
        }

        /// <summary>그 줄의 글. who 는 이름이 들어갈 고양이가 배역 (IMatchCast.Get) 의 몇째인가다.</summary>
        public string Get(in CommentaryLine line, int who)
        {
            int cat = who >= 0 && who < _cast.Length ? who : 0;
            string text = _lines[(int)line.Kind][line.Variant * _cast.Length + cat];
            return text.Contains(SecondsMark) ? text.Replace(SecondsMark, NumberText.Seconds(line.Hundredths)) : text;
        }

        /// <summary>
        /// 사람에게 생긴 일을 알리는 사건인가 (상대나 같은 편이 자리를 비움, 방장을 잃음). 남이 없는 경기에는 나오지 않는 말이라,
        /// 혼자 하는 경기는 그 주머니도 글자도 차리지 않는다 (혼자 하는 경기의 글 고르기와 글꼴의 그림이 전과 같다).
        /// </summary>
        public static bool IsNotice(CommentaryKind kind)
        {
            return kind == CommentaryKind.RivalGone || kind == CommentaryKind.HostGone || kind == CommentaryKind.AllyGone;
        }

        /// <summary>이 경기에 나올 수 있는 모든 글자 (글꼴이 미리 그려 둔다).</summary>
        public string AllLetters()
        {
            bool hasOthers = false;
            foreach (CastName who in _who) hasOthers |= who.Side == CastSide.Rival || who.Side == CastSide.Ally;
            var all = new StringBuilder();
            for (int kind = 0; kind < _lines.Length; kind++)
            {
                if (!hasOthers && IsNotice((CommentaryKind)kind)) continue;
                foreach (string line in _lines[kind]) all.Append(line);
            }

            return all.ToString();
        }

        /// <summary>
        /// 문장 사이에서 줄을 바꾼다: 앞줄이 깔고 뒷줄이 받는다. 낱말로 흘리면 받는 말의 첫마디가 윗줄 끝에 먼저 보인다.
        /// 문장이 길어 그렇게 되지 않는 글은 줄 바꿀 자리를 글에 직접 적는다: 말 덩어리가 어디서 끊기는지는 글쓴이가 안다 (CommentaryTests 가 빠진 글을 알린다).
        /// </summary>
        internal static string BreakRows(string text)
        {
            return BreakRows(text, false);
        }

        /// <summary>
        /// hasHumanName (사람이 모는 고양이를 부르는 이름이 들어갔다) 이면 한 줄에 든다고 보는 폭을 조금 줄인다: 그 이름은 AI 의 이름보다 길고 넓은 글자가 많아,
        /// 글자 수로 잰 폭이 빠듯한 줄은 화면에서 끝 낱말 하나만 아랫줄로 떨어진다. 그런 줄은 미리 두 줄로 나눈다.
        /// </summary>
        internal static string BreakRows(string text, bool hasHumanName)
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

            bool fits = hasHumanName ? WidthOf(text, 0, text.Length) <= RowWidth - HumanNameSlack : FitsOneRow(text);
            if (best < 0 && !fits)
            {
                // 긴 이름 (사람이 모는 고양이) 이 들어가 문장 사이에서는 끊을 수 없다: 쉼표 뒤가 다음으로 자연스럽다 ("○○ 선수, / …")
                best = AfterComma(text);
                if (best < 0) best = MiddleSpace(text);
            }

            return best < 0 ? text : text.Substring(0, best) + "\n" + text.Substring(best + 1);
        }

        // 두 줄이 다 들어가는 쉼표 뒤의 자리 가운데 두 줄의 길이가 가장 비슷한 곳. 없으면 −1.
        private static int AfterComma(string text)
        {
            int best = -1;
            float bestWidth = RowWidth;
            for (int i = 1; i < text.Length - 1; i++)
            {
                if (text[i] != ' ' || text[i - 1] != ',') continue;
                float width = Math.Max(WidthOf(text, 0, i), WidthOf(text, i + 1, text.Length));
                if (width > bestWidth) continue;
                best = i;
                bestWidth = width;
            }

            return best;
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
