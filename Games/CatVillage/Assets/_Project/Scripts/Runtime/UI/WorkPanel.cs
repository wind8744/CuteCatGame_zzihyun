using System;
using System.Globalization;
using System.Threading;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;
using TMPro;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 일꾼 창. 줄마다 일의 이름과 일당, 주민의 버튼들, 오늘의 상태를 두고, 머리줄에 맡길 수 있는 호감도와 받는 상자의 수와 Take, Close 를,
    /// 발치 줄에 하루에 나갈 수 있는 가장 많은 일당과 "빈 자리 채우기" 버튼을 둔다.
    /// 내용은 주인이 넣어 준다 (이 창은 일도 주민도 상자도 모른다). 이 컴포넌트는 늘 켜져 있고 창의 내용만 켰다 끈다. 버튼은 요청만 낸다.
    /// </summary>
    public sealed class WorkPanel : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private Button _closeButton;
        [SerializeField] private TMP_Text _hintLabel;
        [SerializeField] private GameObject _crate;
        [SerializeField] private TMP_Text _crateLabel;
        [SerializeField] private Button _takeButton;
        [SerializeField] private TMP_Text _maxPayLabel;
        [SerializeField] private Button _fillButton;
        [SerializeField] private GameObject[] _rows;
        [SerializeField] private TMP_Text[] _rowWages;
        [SerializeField] private TMP_Text[] _rowStatuses;
        [Tooltip("Buttons of every row in one list: row * columns + column.")]
        [SerializeField] private Button[] _cellButtons;
        [SerializeField] private Image[] _cellImages;
        [SerializeField] private TMP_Text[] _cellLabels;
        [SerializeField] private Color _idleColor = Color.white;
        [SerializeField] private Color _assignedColor = Color.yellow;

        private EventBus _bus;
        private UnityAction[] _cellActions;
        private UnityAction _takeAction;
        private UnityAction _fillAction;
        private UnityAction _closeAction;
        private bool _isOpen;
        private bool _isCloseRequested;
        private int _rowCount;

        /// <summary>창이 떠 있으면 true.</summary>
        public bool IsOpen => _isOpen;

        /// <summary>켜져 있는 줄의 수.</summary>
        public int RowCount => _rowCount;

        /// <summary>창이 가진 줄의 수 (켜져 있든 아니든).</summary>
        public int RowCapacity => _rows.Length;

        /// <summary>한 줄의 버튼 수 (버튼의 수 / 줄의 수). 줄이 없으면 0.</summary>
        public int ColumnCount => RowCapacity == 0 ? 0 : _cellButtons.Length / RowCapacity;

        /// <summary>머리줄의 호감도 글자.</summary>
        public string HintText => _hintLabel.text;

        /// <summary>머리줄의 상자 글자.</summary>
        public string CrateText => _crateLabel.text;

        /// <summary>상자의 수와 Take 가 보이면 true.</summary>
        public bool IsCrateShown => _crate.activeSelf;

        /// <summary>Take 가 보이고 누를 수 있으면 true.</summary>
        public bool IsTakeEnabled => _crate.activeSelf && _takeButton.interactable;

        /// <summary>발치 줄의 하루에 나갈 수 있는 가장 많은 일당의 글자.</summary>
        public string MaxPayText => _maxPayLabel.text;

        /// <summary>"빈 자리 채우기"를 누를 수 있으면 true.</summary>
        public bool IsFillEnabled => _fillButton.interactable;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();

            int capacity = _cellButtons.Length;
            _cellActions = new UnityAction[capacity];
            for (int i = 0; i < capacity; i++)
            {
                // 핸들러는 여기서 한 번만 만든다. 람다가 루프 변수가 아니라 이 버튼의 번호를 잡게 지역 변수에 담는다.
                int index = i;
                _cellActions[i] = () => OnCellButtonClicked(index);
            }

            _takeAction = OnTakeButtonClicked;
            _fillAction = OnFillButtonClicked;
            _closeAction = OnCloseButtonClicked;

            // 씬에 저장된 모습은 모든 줄이 켜져 있다. 주인이 처음 채울 때 맞춘다.
            _rowCount = RowCapacity;
        }

        private void OnEnable()
        {
            _closeButton.onClick.AddListener(_closeAction);
            _takeButton.onClick.AddListener(_takeAction);
            _fillButton.onClick.AddListener(_fillAction);
            for (int i = 0; i < _cellButtons.Length; i++)
            {
                _cellButtons[i].onClick.AddListener(_cellActions[i]);
            }
        }

        private void OnDisable()
        {
            _closeButton.onClick.RemoveListener(_closeAction);
            _takeButton.onClick.RemoveListener(_takeAction);
            _fillButton.onClick.RemoveListener(_fillAction);
            for (int i = 0; i < _cellButtons.Length; i++)
            {
                _cellButtons[i].onClick.RemoveListener(_cellActions[i]);
            }
        }

        /// <summary>"Friendship 2+" (표의 글자). 수는 불변 문화권의 아라비아 숫자다.</summary>
        public static string FormatHint(StringTable table, int level)
        {
            return GameText.Format(table, TextKeys.WorkHint, level.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>"Box 12/60" (표의 글자). 수는 불변 문화권의 아라비아 숫자다.</summary>
        public static string FormatCrate(StringTable table, int count, int capacity)
        {
            return GameText.Format(
                table,
                TextKeys.WorkCrate,
                count.ToString(CultureInfo.InvariantCulture),
                capacity.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>그 상태의 글자 (표의 글자). None 은 빈 글자다.</summary>
        public static string FormatStatus(StringTable table, WorkStatus status)
        {
            string key = TextKeys.WorkStatusText(status);
            return key == null ? string.Empty : GameText.Get(table, key);
        }

        /// <summary>그 줄의 일당 글자. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public string GetWageText(int row)
        {
            RequireRow(row);
            return _rowWages[row].text;
        }

        /// <summary>그 줄의 상태 글자. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public string GetStatusText(int row)
        {
            RequireRow(row);
            return _rowStatuses[row].text;
        }

        /// <summary>그 버튼에 적힌 주민의 이름. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public string GetCellText(int row, int column)
        {
            return _cellLabels[RequireCell(row, column)].text;
        }

        /// <summary>그 버튼이 맡은 주민의 색이면 true. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public bool IsCellAssigned(int row, int column)
        {
            return _cellImages[RequireCell(row, column)].color == _assignedColor;
        }

        /// <summary>그 버튼을 누를 수 있으면 true. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public bool IsCellEnabled(int row, int column)
        {
            return _cellButtons[RequireCell(row, column)].interactable;
        }

        /// <summary>머리줄에 맡길 수 있는 호감도의 단계를 적는다.</summary>
        public void SetRequiredLevel(int level)
        {
            _hintLabel.text = FormatHint(GameText.CurrentTable(), level);
        }

        /// <summary>앞의 count 줄을 켜고 나머지를 끈다. 줄보다 많으면 줄 수까지만 켜고 오류를 남긴다.</summary>
        public void SetRowCount(int count)
        {
            int capacity = RowCapacity;
            int shown = Mathf.Clamp(count, 0, capacity);
            for (int i = 0; i < capacity; i++)
            {
                _rows[i].SetActive(i < shown);
            }

            _rowCount = shown;
            if (count > capacity)
            {
                CatLog.Error("[Work] RowsMissing: 일꾼 창의 줄이 일보다 적다: " + (count - capacity).ToString(CultureInfo.InvariantCulture), this);
            }
        }

        /// <summary>그 열의 버튼 전부(모든 줄)에 주민의 이름을 적는다. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public void SetColumn(int column, string workerName)
        {
            int columns = ColumnCount;
            if (column < 0 || column >= columns)
            {
                throw new ArgumentOutOfRangeException(nameof(column));
            }

            int capacity = RowCapacity;
            for (int row = 0; row < capacity; row++)
            {
                _cellLabels[row * columns + column].text = workerName ?? string.Empty;
            }
        }

        /// <summary>그 줄의 일당과 상태를 적는다. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public void SetRow(int row, int wage, WorkStatus status)
        {
            RequireRow(row);
            _rowWages[row].text = wage.ToString(CultureInfo.InvariantCulture);
            _rowStatuses[row].text = FormatStatus(GameText.CurrentTable(), status);
        }

        /// <summary>그 버튼의 색(맡았는가)과 누를 수 있는가를 정한다. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public void SetCell(int row, int column, bool isAssigned, bool canPress)
        {
            int index = RequireCell(row, column);
            _cellImages[index].color = isAssigned ? _assignedColor : _idleColor;
            _cellButtons[index].interactable = canPress;
        }

        /// <summary>상자의 수를 적고 Take 를 든 것이 있을 때만 켠다. capacity 가 0 이하면 상자의 수와 Take 를 통째로 숨긴다.</summary>
        public void SetCrate(int count, int capacity)
        {
            _crate.SetActive(capacity > 0);
            _crateLabel.text = FormatCrate(GameText.CurrentTable(), count, capacity);
            _takeButton.interactable = count > 0;
        }

        /// <summary>발치 줄에 하루에 나갈 수 있는 가장 많은 일당을 적고, "빈 자리 채우기"를 채울 것이 있을 때만 켠다.</summary>
        public void SetFooter(int maxDailyWages, bool canFill)
        {
            _maxPayLabel.text = maxDailyWages.ToString(CultureInfo.InvariantCulture);
            _fillButton.interactable = canFill;
        }

        /// <summary>창을 띄우고 Close 가 눌릴 때까지 기다린다. 이미 떠 있으면 InvalidOperationException, 취소되면 OperationCanceledException 이다. 어느 경우든 끝나면 창을 끈다.</summary>
        public async Awaitable ShowAsync(CancellationToken cancellationToken)
        {
            if (_isOpen)
            {
                throw new InvalidOperationException("일꾼 창이 이미 떠 있다: " + name);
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
            if (row < 0 || row >= RowCapacity)
            {
                throw new ArgumentOutOfRangeException(nameof(row));
            }
        }

        // 줄과 열의 번호를 확인하고 한 목록 안의 번호(줄 * 한 줄의 버튼 수 + 열)를 돌려준다. 켜져 있는가는 보지 않는다.
        private int RequireCell(int row, int column)
        {
            RequireRow(row);
            int columns = ColumnCount;
            if (column < 0 || column >= columns)
            {
                throw new ArgumentOutOfRangeException(nameof(column));
            }

            return row * columns + column;
        }

        // 닫혀 있거나 꺼진 줄이면 아무 일도 없다. 맡길 수 있는가는 버스 건너편의 주인이 다시 본다 (꺼진 버튼도 코드로는 눌릴 수 있다).
        private void OnCellButtonClicked(int index)
        {
            int columns = ColumnCount;
            if (columns == 0)
            {
                return;
            }

            if (_isOpen && index / columns < _rowCount)
            {
                _bus.Publish(new WorkAssignRequested(index / columns, index % columns));
            }
        }

        private void OnTakeButtonClicked()
        {
            if (_isOpen)
            {
                _bus.Publish(new WorkTakeRequested());
            }
        }

        // 채울 것이 있는가는 버스 건너편의 주인이 다시 본다 (꺼진 버튼도 코드로는 눌릴 수 있다).
        private void OnFillButtonClicked()
        {
            if (_isOpen)
            {
                _bus.Publish(new WorkAutoFillRequested());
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
