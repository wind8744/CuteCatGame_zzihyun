using UnityEngine;
using UnityEngine.UI;

namespace CatGames.CatMakja.Proto
{
    /// <summary>
    /// 임시 HUD 의 숫자 한 줄 (S1). 자리마다 글자 하나짜리 Text 를 두고 미리 만든 문자열만 갈아 끼워서, 매 프레임 바뀌어도 할당하지 않는다.
    /// 화면에는 숫자와 소수점만 나온다. 정식 HUD 는 S2 에서 TextMeshPro 로 만든다.
    /// </summary>
    public sealed class ProtoDigits
    {
        private const int Base = 10;
        private const int FractionDigits = 2;
        private const int Hundred = 100;
        private const float AdvanceScale = 0.58f;
        private const float DotAdvanceScale = 0.3f;
        private const float HeightScale = 1.25f;

        private readonly string[] _glyphs = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };
        private readonly Text[] _digits;
        private readonly Text _dot;
        private readonly RectTransform _root;
        private readonly float _advance;
        private readonly float _dotAdvance;
        private int _shown = int.MinValue;
        private bool _fraction;
        private Color _color = Color.white;

        /// <summary>parent 아래에 자리 수만큼의 숫자 칸을 만든다. 가운데가 root 의 원점이다.</summary>
        public ProtoDigits(string name, RectTransform parent, Font font, int digitCount, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform));
            _root = (RectTransform)go.transform;
            _root.SetParent(parent, false);
            _advance = fontSize * AdvanceScale;
            _dotAdvance = fontSize * DotAdvanceScale;
            _digits = new Text[digitCount];
            for (int i = 0; i < digitCount; i++)
            {
                _digits[i] = Glyph("Digit" + i, font, fontSize);
            }

            _dot = Glyph("Dot", font, fontSize);
            _dot.text = ".";
        }

        public RectTransform Root => _root;

        public Color Color
        {
            get => _color;
            set
            {
                if (_color == value) return;
                _color = value;
                for (int i = 0; i < _digits.Length; i++)
                {
                    _digits[i].color = value;
                }

                _dot.color = value;
            }
        }

        public void SetVisible(bool visible)
        {
            if (_root.gameObject.activeSelf != visible) _root.gameObject.SetActive(visible);
        }

        /// <summary>초를 0.01 단위로 보인다 (자리 수를 넘치면 가장 큰 수).</summary>
        public void ShowSeconds(float seconds)
        {
            Show(Mathf.Max(0, Mathf.FloorToInt(seconds * Hundred + 0.5f)), true);
        }

        /// <summary>정수를 보인다 (소수점 없이).</summary>
        public void ShowWhole(int value)
        {
            Show(Mathf.Max(0, value), false);
        }

        private void Show(int value, bool fraction)
        {
            SetVisible(true);
            if (value == _shown && fraction == _fraction) return;
            _shown = value;
            _fraction = fraction;

            int max = 1;
            for (int i = 0; i < _digits.Length; i++)
            {
                max *= Base;
            }

            if (value >= max) value = max - 1;

            // 보일 자리 수: 소수는 적어도 0.00, 정수는 적어도 한 자리
            int keep = fraction ? FractionDigits + 1 : 1;
            int count = 0;
            for (int rest = value; rest > 0; rest /= Base)
            {
                count++;
            }

            if (count < keep) count = keep;

            float width = count * _advance + (fraction ? _dotAdvance : 0f);
            float x = width * 0.5f;
            _dot.enabled = fraction;
            for (int place = 0; place < _digits.Length; place++)
            {
                Text digit = _digits[_digits.Length - 1 - place];
                bool visible = place < count;
                digit.enabled = visible;
                if (!visible) continue;
                if (fraction && place == FractionDigits)
                {
                    x -= _dotAdvance;
                    _dot.rectTransform.anchoredPosition = new Vector2(x + _dotAdvance * 0.5f, 0f);
                }

                x -= _advance;
                digit.rectTransform.anchoredPosition = new Vector2(x + _advance * 0.5f, 0f);
                digit.text = _glyphs[value % Base];
                value /= Base;
            }
        }

        private Text Glyph(string name, Font font, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(_root, false);
            rect.sizeDelta = new Vector2(_advance, fontSize * HeightScale);
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.color = _color;
            return text;
        }
    }
}
