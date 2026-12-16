using System;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 글꼴 라이선스의 전문 (크레딧 위에 뜬다). 글은 글꼴과 함께 받은 파일 그대로다: 법의 글이라 옮기지 않고 표에도 넣지 않는다.
    /// 파일은 한 줄을 일흔 자 안팎에서 끊어 두었다. 그대로 그리면 폰에서 줄이 두 번 꺾이므로, 끊긴 줄만 잇는다.
    /// </summary>
    public sealed class LicensePage : MonoBehaviour
    {
        // 이보다 긴 줄은 문단의 가운데에서 끊긴 것이고, 짧은 줄은 제목이거나 문단의 끝이다
        private const int WrappedLength = 60;
        private const char Rule = '-';

        [SerializeField] private GameObject _content;
        [SerializeField] private Button _openButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private ScrollRect _scroll;
        [SerializeField] private TMP_Text _text;
        [SerializeField] private TextAsset[] _licenses = Array.Empty<TextAsset>();

        // 떠 있는 동안 뒤의 크레딧이 키보드를 듣지 않게 한다
        [SerializeField] private KeyMenu _keysBehind;

        // 카드보다 위에 있어 걸쳐 보이는 뒤의 단추
        [SerializeField] private GameObject _skipBehind;

        private bool _isFilled;

        private void OnEnable()
        {
            _openButton.onClick.AddListener(Open);
            _closeButton.onClick.AddListener(Close);
        }

        private void OnDisable()
        {
            _openButton.onClick.RemoveListener(Open);
            _closeButton.onClick.RemoveListener(Close);
            Close();
        }

        private void Open()
        {
            if (!_isFilled)
            {
                _isFilled = true;
                var all = new StringBuilder();
                foreach (TextAsset license in _licenses) AppendJoined(all, license.text);
                _text.text = all.ToString();
            }

            _keysBehind.enabled = false;
            _skipBehind.SetActive(false);
            _content.SetActive(true);
            _scroll.verticalNormalizedPosition = 1f;
        }

        private void Close()
        {
            _content.SetActive(false);
            _keysBehind.enabled = true;
            _skipBehind.SetActive(true);
        }

        private static void AppendJoined(StringBuilder all, string license)
        {
            if (all.Length > 0) all.Append("\n\n\n");
            string[] lines = license.Replace("\r", string.Empty).Trim().Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                // 제목 위아래에 그은 줄은 글이 아니다. 좁은 화면에서는 두 줄로 꺾인다.
                if (lines[i].Length > 0 && lines[i].Trim(Rule).Length == 0) continue;
                all.Append(lines[i]);
                if (i == lines.Length - 1) break;
                bool isWrapped = lines[i].Length >= WrappedLength && lines[i + 1].Trim().Length > 0;
                all.Append(isWrapped ? ' ' : '\n');
            }
        }
    }
}
