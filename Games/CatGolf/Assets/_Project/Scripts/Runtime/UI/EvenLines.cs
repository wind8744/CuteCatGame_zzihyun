using UnityEngine;
using TMPro;

namespace CatGames.CatGolf.UI
{
    /// <summary>
    /// 여러 줄이 되는 글의 줄 길이를 고르게 한다: 줄 수와 글자 크기가 그대로인 가장 좁은 폭을 찾아 양옆의 여백으로 준다. 마지막 낱말 하나만 떨어지지 않는다.
    /// 글, 글꼴, 자리의 폭이 바뀔 때만 센다.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class EvenLines : MonoBehaviour
    {
        private const int Steps = 7;
        private const float MostMargin = 0.25f;
        private const float SizeSlack = 0.01f;

        private TMP_Text _text;
        private string _shown;
        private TMP_FontAsset _font;
        private float _width;

        private void Awake()
        {
            _text = GetComponent<TMP_Text>();
        }

        // 글은 표가 늦게 채울 수 있다. 그리기 바로 앞에서 보면 고르지 않은 줄이 한 프레임도 보이지 않는다.
        private void LateUpdate()
        {
            float width = _text.rectTransform.rect.width;
            if (ReferenceEquals(_shown, _text.text) && ReferenceEquals(_font, _text.font) && _width == width) return;
            _shown = _text.text;
            _font = _text.font;
            _width = width;
            Fit();
        }

        private void Fit()
        {
            Lay(0f);
            int lines = _text.textInfo.lineCount;
            if (lines < 2) return;
            float size = _text.fontSize;
            float good = 0f;
            float bad = _width * MostMargin;
            for (int i = 0; i < Steps; i++)
            {
                float margin = (good + bad) * 0.5f;
                Lay(margin);
                if (_text.textInfo.lineCount == lines && _text.fontSize >= size - SizeSlack) good = margin;
                else bad = margin;
            }

            Lay(good);
        }

        private void Lay(float margin)
        {
            _text.margin = new Vector4(margin, 0f, margin, 0f);
            _text.ForceMeshUpdate();
        }
    }
}
