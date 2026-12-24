using System;
using System.Globalization;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;
using TMPro;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 의뢰 게시판 창. 줄마다 아이콘과 "낸 수 / 필요 수", 재화의 줄, Deliver 와 Close 를 둔다. 내용은 주인이 넣어 준다 (이 창은 진행을 모른다).
    /// 이 컴포넌트는 늘 켜져 있고 창의 내용만 켰다 끈다. Deliver 는 요청만 낸다.
    /// </summary>
    public sealed class QuestBoardPanel : MonoBehaviour
    {
        private const string ProgressSeparator = " / ";

        // 아직 차례가 아닌 재화 줄의 판의 진하기. 숫자와 동전은 흐리게 하지 않는다: 얼마인지는 미리 읽을 수 있어야 한다.
        private const float WaitingAlpha = 0.45f;

        [SerializeField] private GameObject _content;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Button _deliverButton;
        [SerializeField] private GameObject _status;
        [SerializeField] private GameObject[] _rows;
        [SerializeField] private Image[] _rowIcons;
        [SerializeField] private TMP_Text[] _rowCounts;
        [SerializeField] private TMP_Text _coinsCount;
        [Tooltip("The coins row's plate. Only the plate fades while the coins wait; the number stays readable.")]
        [SerializeField] private Image _coinsPlate;
        [Tooltip("The small tag on the coins row: coins are taken last.")]
        [SerializeField] private GameObject _coinsTag;
        [Tooltip("Paw stamps, one per row, shown once the row is fully delivered.")]
        [SerializeField] private GameObject[] _rowStamps;
        [SerializeField] private GameObject _coinsStamp;

        private EventBus _bus;
        private int _rowCount;
        private bool _isOpen;
        private bool _isCloseRequested;

        /// <summary>창이 떠 있으면 true.</summary>
        public bool IsOpen => _isOpen;

        /// <summary>켜져 있는 줄의 수.</summary>
        public int RowCount => _rowCount;

        /// <summary>재화의 줄에 보이는 글자 ("0 / 500").</summary>
        public string CoinsText => _coinsCount.text;

        /// <summary>재화의 줄이 흐리면 true: 재료를 다 낸 뒤에 받는다.</summary>
        public bool IsCoinsWaiting => _coinsTag.activeSelf;

        /// <summary>재화의 줄에 다 냈다는 도장이 찍혀 있으면 true.</summary>
        public bool IsCoinsStamped => _coinsStamp.activeSelf;

        /// <summary>완수 표시가 떠 있으면 true (Deliver 는 꺼져 있다).</summary>
        public bool IsCompletedShown => _status.activeSelf;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _closeButton.onClick.AddListener(OnCloseButtonClicked);
            _deliverButton.onClick.AddListener(OnDeliverButtonClicked);
        }

        private void OnDisable()
        {
            _closeButton.onClick.RemoveListener(OnCloseButtonClicked);
            _deliverButton.onClick.RemoveListener(OnDeliverButtonClicked);
        }

        /// <summary>"3 / 10". 숫자는 불변 문화권의 아라비아 숫자다.</summary>
        public static string FormatProgress(int delivered, int required)
        {
            return delivered.ToString(CultureInfo.InvariantCulture)
                + ProgressSeparator
                + required.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>그 줄에 보이는 글자 ("3 / 10"). 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public string GetRowText(int row)
        {
            RequireRow(row);
            return _rowCounts[row].text;
        }

        /// <summary>그 줄에 다 냈다는 도장이 찍혀 있으면 true. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public bool IsRowStamped(int row)
        {
            RequireRow(row);
            return _rowStamps[row].activeSelf;
        }

        /// <summary>앞의 count 줄을 켜고 나머지를 끈다. 줄보다 많으면 줄 수까지만 켜고 오류를 남긴다.</summary>
        public void SetRowCount(int count)
        {
            int capacity = _rows.Length;
            _rowCount = Mathf.Clamp(count, 0, capacity);
            for (int i = 0; i < capacity; i++)
            {
                _rows[i].SetActive(i < _rowCount);
            }

            if (count > capacity)
            {
                CatLog.Error("[Quest] RowsMissing: 게시판 창의 줄이 의뢰의 줄보다 적다: " + (count - capacity).ToString(CultureInfo.InvariantCulture), this);
            }
        }

        /// <summary>그 줄의 아이콘과 "낸 수 / 필요 수"를 넣고, 다 냈으면 도장을 찍는다. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public void SetRow(int row, Sprite icon, int delivered, int required)
        {
            RequireRow(row);
            _rowIcons[row].sprite = icon;
            _rowCounts[row].text = FormatProgress(delivered, required);
            _rowStamps[row].SetActive(delivered >= required);
        }

        /// <summary>재화의 줄에 "낸 재화 / 필요 재화"를 넣는다. isTheirTurn 이 false 면 줄의 판을 흐리게 하고 "마지막에" 표를 붙인다: 재화는 재료를 다 낸 뒤에 받는다 (결정 202).</summary>
        public void SetCoins(int delivered, int required, bool isTheirTurn)
        {
            Color plate = _coinsPlate.color;
            plate.a = isTheirTurn ? 1f : WaitingAlpha;
            _coinsPlate.color = plate;
            _coinsTag.SetActive(!isTheirTurn);
            _coinsStamp.SetActive(delivered >= required);
            _coinsCount.text = FormatProgress(delivered, required);
        }

        /// <summary>true 면 Deliver 를 끄고 완수 표시를 켠다. false 면 반대다.</summary>
        public void SetCompleted(bool isCompleted)
        {
            _deliverButton.gameObject.SetActive(!isCompleted);
            _status.SetActive(isCompleted);
        }

        /// <summary>창을 띄우고 Close 가 눌릴 때까지 기다린다. 이미 떠 있으면 InvalidOperationException, 취소되면 OperationCanceledException 이다. 어느 경우든 끝나면 창을 끈다.</summary>
        public async Awaitable ShowAsync(CancellationToken cancellationToken)
        {
            if (_isOpen)
            {
                throw new InvalidOperationException("게시판 창이 이미 떠 있다: " + name);
            }

            _isOpen = true;

            // 앞번의 Close 가 남아 있으면 다시 연 창이 열자마자 닫힌다.
            _isCloseRequested = false;
            _content.SetActive(true);
            WindowAnnouncer.Opened();
            try
            {
                while (!_isCloseRequested)
                {
                    await Awaitable.NextFrameAsync(cancellationToken);
                }
            }
            finally
            {
                _isOpen = false;
                if (this != null)
                {
                    _content.SetActive(false);
                    WindowAnnouncer.Closed();
                }
            }
        }

        private void RequireRow(int row)
        {
            if (row < 0 || row >= _rows.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(row));
            }
        }

        // 닫혀 있으면 아무 일도 없다. 무엇이 나가는지는 버스 건너편의 주인이 정한다 (꺼진 버튼도 코드로는 눌릴 수 있다).
        private void OnDeliverButtonClicked()
        {
            if (_isOpen)
            {
                _bus.Publish(new QuestDeliverRequested());
            }
        }

        private void OnCloseButtonClicked()
        {
            if (_isOpen)
            {
                _isCloseRequested = true;
            }
        }
    }
}
