using System;
using System.Globalization;
using System.Threading;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.UI;
using TMPro;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 하루의 정산과 "그동안" 의 크림 판 (M10h S4). 위에서부터 제목, 첫 줄(잠든 시각, 억지 잠, 지난 날 수), 번 재화(번 날에만), 줄들, 받은 선물(그림과 한 줄, 받은 밤에만), 닫는 법이다.
    /// 뜨고 기다리고 닫히는 일은 같은 오브젝트의 ModalPanel 이 하고 (화면 어디든 누르면 닫힌다), 여기는 글을 채우고 판의 높이를 내용에 맞춘다.
    /// 판이 Safe Area 의 높이를 넘으면 줄들과 선물의 글자만 줄인다. 세는 줄이 하나도 없는 날은 문장 (쉰 날, 계절) 을 가운데에 두고, 문장도 없으면 첫 줄로 끝난다.
    /// 요소들의 폭, 고정된 높이, 글자 크기는 빌더가 정하고 (씬), 여기는 세로 자리와 높이만 쓴다.
    /// 하나만 가로로 옮긴다: 그림이 없는 선물의 글은 그림 뒤 (씬이 정한 자리) 가 아니라 0 에서 시작해 가운데에 온다 (M10h S8d).
    /// </summary>
    [RequireComponent(typeof(ModalPanel))]
    public sealed class DaySummaryPanel : MonoBehaviour
    {
        private const string EarnedPrefix = "+";
        private const float FontStep = 1f;
        private const float GapStep = 1f;

        // 글의 폭을 올림한 값에 더하는 여유. 딱 맞춘 칸에서는 마지막 낱말이 다음 줄로 넘어가기도 한다.
        private const float LabelSlack = 2f;

        [SerializeField] private ModalPanel _panel;
        [Tooltip("Gives the insets of the safe area. The window never gets taller than what is left.")]
        [SerializeField] private SafeAreaFitter _safeArea;
        [Tooltip("The cream window and its shadow. Both are centred on the same point and only their heights change.")]
        [SerializeField] private RectTransform _window;
        [SerializeField] private RectTransform _shadow;
        [SerializeField] private RectTransform _title;
        [SerializeField] private TMP_Text _lead;
        [Tooltip("The row with the coin picture. Its width follows the number so that the pair stays centred.")]
        [SerializeField] private RectTransform _coins;
        [SerializeField] private TMP_Text _coinsLabel;
        [SerializeField] private RectTransform _divider;
        [SerializeField] private TMP_Text _lines;
        [Tooltip("The row of a gift left overnight: its picture and one sentence, kept apart from the counted lines. Its width follows the sentence so that the pair stays centred.")]
        [SerializeField] private RectTransform _gift;
        [SerializeField] private Image _giftIcon;
        [SerializeField] private TMP_Text _giftLabel;
        [SerializeField] private RectTransform _hint;

        [Tooltip("Space kept clear above and below the window inside the safe area.")]
        [SerializeField, Min(0f)] private float _screenMargin = 24f;
        [SerializeField, Min(0f)] private float _topPadding = 44f;
        [SerializeField, Min(0f)] private float _bottomPadding = 40f;
        [Tooltip("Space between two neighbouring rows.")]
        [SerializeField, Min(0f)] private float _gap = 24f;
        [Tooltip("When the lines are at their smallest and the window still would not fit, the rows move closer, down to this much.")]
        [SerializeField, Min(0f)] private float _minGap = 12f;
        [Tooltip("The lines shrink from the first size to the second when the window would not fit.")]
        [SerializeField, Min(1f)] private float _linesMaxFontSize = 36f;
        [SerializeField, Min(1f)] private float _linesMinFontSize = 28f;

        // 선물의 글이 시작하는 자리 (씬의 값: 그림의 폭과 틈). 그림이 없는 선물은 글이 0 에서 시작하므로 적어 둔다.
        private float _giftLabelLeft;

        /// <summary>제목 아래의 첫 줄.</summary>
        public string LeadText => _lead.text;

        /// <summary>번 재화의 글자 ("+320"). 번 것이 없으면 빈 문자열이고 그 자리도 없다.</summary>
        public string CoinsText => _coins.gameObject.activeSelf ? _coinsLabel.text : string.Empty;

        /// <summary>받은 선물의 한 줄. 선물이 없으면 빈 문자열이고 그 자리도 없다.</summary>
        public string GiftText => _gift.gameObject.activeSelf ? _giftLabel.text : string.Empty;

        /// <summary>받은 선물의 그림. 선물이 없거나 그림이 없으면 null.</summary>
        public Sprite GiftIcon => _gift.gameObject.activeSelf && _giftIcon.enabled ? _giftIcon.sprite : null;

        /// <summary>판의 자리.</summary>
        public RectTransform Window => _window;

        private void Awake()
        {
            _giftLabelLeft = _giftLabel.rectTransform.anchoredPosition.x;
        }

        private void OnRectTransformDimensionsChange()
        {
            // 떠 있는 사이 화면의 크기가 바뀌었다. 켜지기 전에도 불린다.
            if (_panel != null && _panel.IsOpen)
            {
                Layout();
            }
        }

        /// <summary>
        /// 정산을 채워 띄우고 닫힐 때까지 기다린다. stepMinutes 는 시계의 표시 단위, daysPerSeason 은 계절의 길이다.
        /// 이미 떠 있으면 InvalidOperationException, 취소되면 OperationCanceledException 이다 (ModalPanel.ShowAsync 와 같다).
        /// </summary>
        public async Awaitable ShowAsync(DaySummary summary, int stepMinutes, int daysPerSeason, CancellationToken cancellationToken)
        {
            StringTable table = GameText.CurrentTable();
            string title = DaySummaryFormatter.FormatTitle(table, summary, daysPerSeason);
            string lines = DaySummaryFormatter.FormatLines(table, summary, daysPerSeason);
            _lead.text = DaySummaryFormatter.FormatLead(table, summary, stepMinutes);
            _lines.alignment = DaySummaryFormatter.HasCounts(summary) ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Top;

            bool hasEarned = summary.CoinsEarned > 0;
            _coins.gameObject.SetActive(hasEarned);
            _coinsLabel.text = hasEarned ? EarnedPrefix + summary.CoinsEarned.ToString(CultureInfo.InvariantCulture) : string.Empty;

            // 선물은 수 줄들에 섞지 않는다: 무엇을 받았는지 그림이 말한다.
            bool hasGift = summary.HasGift;
            _gift.gameObject.SetActive(hasGift);
            _giftLabel.text = hasGift ? summary.GiftLabel : string.Empty;
            _giftIcon.sprite = hasGift ? summary.GiftIcon : null;
            _giftIcon.enabled = hasGift && summary.GiftIcon != null;

            // 켜지는 것은 이 호출 안이다. 글꼴이 언어의 것으로 바뀐 뒤에 재야 하므로 켠 다음, 그리기 전에 맞춘다.
            Awaitable<bool> closed = _panel.ShowAsync(title, lines, cancellationToken);
            try
            {
                Layout();
            }
            catch (Exception exception)
            {
                // 판은 이미 떠 있다. 여기서 나가면 닫히기를 기다리지 않은 채 흐름이 끝나, 뜬 판이 남고 다음 정산이 "이미 떠 있다" 로 막힌다.
                // 씬에 저장된 자리 그대로 보이고, 누르면 닫힌다.
                CatLog.Exception(exception, this);
            }

            await closed;
        }

        // 위에서 아래로 한 줄씩 쌓고 판의 높이를 정한다. 넘치면 줄들의 글자를 줄여 다시 재고, 그래도 넘치면 (줄이 전부 있고 선물도 받은 날의
        // 가장 낮은 화면) 줄 사이의 틈을 좁힌다. 띄울 때 한 번이라 프레임마다 돌지 않는다.
        private void Layout()
        {
            Canvas root = GetComponentInParent<Canvas>().rootCanvas;
            Vector4 insets = _safeArea.AppliedInsets;
            float available = ((RectTransform)root.transform).rect.height - insets.y - insets.w - _screenMargin * 2f;
            bool hasLines = _lines.text.Length > 0;

            // 가름줄은 세는 줄들의 위에만 있다. 가운데에 놓인 문장은 가르지 않는다.
            _divider.gameObject.SetActive(hasLines && _lines.alignment == TextAlignmentOptions.TopLeft);
            _lines.gameObject.SetActive(hasLines);

            float size = _linesMaxFontSize;
            float gap = _gap;
            float height = Stack(size, gap);
            while (height > available && size > _linesMinFontSize)
            {
                size = Mathf.Max(_linesMinFontSize, size - FontStep);
                height = Stack(size, gap);
            }

            while (height > available && gap > _minGap)
            {
                gap = Mathf.Max(_minGap, gap - GapStep);
                height = Stack(size, gap);
            }

            _shadow.sizeDelta = new Vector2(_shadow.sizeDelta.x, _shadow.sizeDelta.y + height - _window.sizeDelta.y);
            _window.sizeDelta = new Vector2(_window.sizeDelta.x, height);
        }

        // 요소들을 놓고 판의 높이를 돌려준다.
        private float Stack(float linesFontSize, float gap)
        {
            float y = _topPadding;
            y = PlaceRow(_title, y, _title.sizeDelta.y, gap);
            y = PlaceRow(_lead.rectTransform, y, TextHeight(_lead), gap);
            if (_coins.gameObject.activeSelf)
            {
                // 그림과 수를 한 덩어리로 가운데에 둔다. 수의 칸은 그림 다음에서 시작한다.
                float width = _coinsLabel.rectTransform.anchoredPosition.x + Mathf.Ceil(_coinsLabel.preferredWidth);
                _coins.sizeDelta = new Vector2(width, _coins.sizeDelta.y);
                y = PlaceRow(_coins, y, _coins.sizeDelta.y, gap);
            }

            if (_divider.gameObject.activeSelf)
            {
                y = PlaceRow(_divider, y, _divider.sizeDelta.y, gap);
            }

            if (_lines.gameObject.activeSelf)
            {
                _lines.fontSize = linesFontSize;
                y = PlaceRow(_lines.rectTransform, y, TextHeight(_lines), gap);
            }

            if (_gift.gameObject.activeSelf)
            {
                // 그림과 글을 한 덩어리로 가운데에 둔다 (번 재화의 줄과 같다). 글은 줄들과 같은 크기이고, 줄들의 폭을 넘으면 줄을 바꾼다.
                // 그림이 없는 선물은 글만이 그 덩어리다: 그림의 자리를 비워 두면 글이 그만큼 오른쪽으로 치우친다.
                _giftLabel.fontSize = linesFontSize;
                RectTransform label = _giftLabel.rectTransform;
                bool hasIcon = _giftIcon.enabled;
                float left = hasIcon ? _giftLabelLeft : 0f;
                label.anchoredPosition = new Vector2(left, label.anchoredPosition.y);
                float room = _lines.rectTransform.sizeDelta.x - left;
                float width = Mathf.Min(Mathf.Ceil(_giftLabel.GetPreferredValues(_giftLabel.text, float.PositiveInfinity, float.PositiveInfinity).x) + LabelSlack, room);
                float textHeight = Mathf.Ceil(_giftLabel.GetPreferredValues(_giftLabel.text, width, float.PositiveInfinity).y);
                label.sizeDelta = new Vector2(width, textHeight);
                _gift.sizeDelta = new Vector2(left + width, _gift.sizeDelta.y);
                y = PlaceRow(_gift, y, hasIcon ? Mathf.Max(_giftIcon.rectTransform.sizeDelta.y, textHeight) : textHeight, gap);
            }

            y = PlaceRow(_hint, y, _hint.sizeDelta.y, gap);
            return Mathf.Ceil(y - gap + _bottomPadding);
        }

        // 판의 윗변에서 y 만큼 아래에 놓고, 다음 것의 자리를 돌려준다. 요소의 앵커와 피벗은 윗변의 가운데다.
        private float PlaceRow(RectTransform row, float y, float height, float gap)
        {
            row.anchoredPosition = new Vector2(row.anchoredPosition.x, -y);
            row.sizeDelta = new Vector2(row.sizeDelta.x, height);
            return y + height + gap;
        }

        // 그 칸의 폭에서 줄을 바꿔 가며 드는 높이.
        private static float TextHeight(TMP_Text text)
        {
            return Mathf.Ceil(text.GetPreferredValues(text.text, text.rectTransform.sizeDelta.x, float.PositiveInfinity).y);
        }
    }
}
