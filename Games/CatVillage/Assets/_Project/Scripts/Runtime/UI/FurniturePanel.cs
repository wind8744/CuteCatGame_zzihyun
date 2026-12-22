using System;
using System.Globalization;
using System.Threading;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;
using TMPro;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 가구 창. 제목, 가진 재화, Close 와, 줄마다 아이콘, 값 칸(그림과 글자) 몇 개, 버튼 하나를 둔다. 가게와 작업대가 이 창 하나를 두 모양으로 쓴다.
    /// 내용은 주인이 넣어 준다 (이 창은 가구도 레시피도 재화도 모른다). 이 컴포넌트는 늘 켜져 있고 창의 내용만 켰다 끈다. 버튼은 줄 번호 하나만 요청으로 낸다.
    /// </summary>
    public sealed class FurniturePanel : MonoBehaviour
    {
        private const string CountSeparator = "/";
        private const int MaxShownCount = 99;

        [SerializeField] private GameObject _content;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _coinsLabel;
        [SerializeField] private Button _closeButton;
        [SerializeField] private GameObject[] _rows;
        [SerializeField] private Image[] _rowIcons;
        [SerializeField] private Button[] _rowButtons;
        [SerializeField] private TMP_Text[] _rowButtonLabels;
        [Tooltip("Cost slots of every row in one list: row * slotsPerRow + slot.")]
        [SerializeField] private GameObject[] _costSlots;
        [SerializeField] private Image[] _costIcons;
        [SerializeField] private TMP_Text[] _costLabels;
        [SerializeField] private Color _enoughColor = Color.black;
        [SerializeField] private Color _lackingColor = Color.red;

        private EventBus _bus;
        private UnityAction[] _orderActions;
        private int _rowCount;
        private bool _isOpen;
        private bool _isCloseRequested;

        /// <summary>창이 떠 있으면 true.</summary>
        public bool IsOpen => _isOpen;

        /// <summary>켜져 있는 줄의 수.</summary>
        public int RowCount => _rowCount;

        /// <summary>창이 가진 줄의 수 (켜져 있든 아니든).</summary>
        public int RowCapacity => _rows.Length;

        /// <summary>한 줄의 값 칸 수 (값 칸의 수 / 줄의 수). 줄이 없으면 0.</summary>
        public int CostSlotsPerRow => _rows.Length == 0 ? 0 : _costSlots.Length / _rows.Length;

        /// <summary>제목의 글자.</summary>
        public string TitleText => _title.text;

        /// <summary>가진 재화의 글자.</summary>
        public string CoinsText => _coinsLabel.text;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();

            int capacity = _rowButtons.Length;
            _orderActions = new UnityAction[capacity];
            for (int i = 0; i < capacity; i++)
            {
                // 핸들러는 여기서 한 번만 만든다. 람다가 루프 변수가 아니라 이 줄의 번호를 잡게 지역 변수에 담는다.
                int row = i;
                _orderActions[i] = () => OnOrderButtonClicked(row);
            }
        }

        private void OnEnable()
        {
            _closeButton.onClick.AddListener(OnCloseButtonClicked);
            for (int i = 0; i < _rowButtons.Length; i++)
            {
                _rowButtons[i].onClick.AddListener(_orderActions[i]);
            }
        }

        private void OnDisable()
        {
            _closeButton.onClick.RemoveListener(OnCloseButtonClicked);
            for (int i = 0; i < _rowButtons.Length; i++)
            {
                _rowButtons[i].onClick.RemoveListener(_orderActions[i]);
            }
        }

        /// <summary>"2/3". 가진 수는 0 과 99 사이로 잘라 적는다. 숫자는 불변 문화권의 아라비아 숫자다.</summary>
        public static string FormatCount(int have, int need)
        {
            return Mathf.Clamp(have, 0, MaxShownCount).ToString(CultureInfo.InvariantCulture)
                + CountSeparator
                + need.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>값의 글자. 숫자는 불변 문화권의 아라비아 숫자다.</summary>
        public static string FormatPrice(int price)
        {
            return price.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>그 줄에서 켜져 있는 값 칸의 수. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetCostCount(int row)
        {
            RequireRow(row);
            int slotsPerRow = CostSlotsPerRow;
            int count = 0;
            for (int k = 0; k < slotsPerRow; k++)
            {
                if (_costSlots[row * slotsPerRow + k].activeSelf)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>그 줄의 그 값 칸에 보이는 글자 ("150", "2/3"). 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public string GetCostText(int row, int slot)
        {
            return _costLabels[RequireSlot(row, slot)].text;
        }

        /// <summary>그 값 칸의 글자가 모자람의 색이면 true. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public bool IsCostLacking(int row, int slot)
        {
            return _costLabels[RequireSlot(row, slot)].color == _lackingColor;
        }

        /// <summary>그 줄의 버튼이 켜져 있으면 true. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public bool IsRowEnabled(int row)
        {
            RequireRow(row);
            return _rowButtons[row].interactable;
        }

        /// <summary>그 줄의 버튼의 글자. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public string GetButtonText(int row)
        {
            RequireRow(row);
            return _rowButtonLabels[row].text;
        }

        /// <summary>제목을 넣는다.</summary>
        public void SetTitle(string title)
        {
            _title.text = title;
        }

        /// <summary>가진 재화를 넣는다.</summary>
        public void SetCoins(int coins)
        {
            _coinsLabel.text = FormatPrice(coins);
        }

        /// <summary>앞의 count 줄을 켜고 나머지를 끈다 (꺼진 줄의 버튼은 누를 수 없다). 줄보다 많으면 줄 수까지만 켜고 오류를 남긴다.</summary>
        public void SetRowCount(int count)
        {
            int capacity = RowCapacity;
            _rowCount = Mathf.Clamp(count, 0, capacity);
            for (int i = 0; i < capacity; i++)
            {
                _rows[i].SetActive(i < _rowCount);
            }

            if (count > capacity)
            {
                CatLog.Error("[Furniture] RowsMissing: 가구 창의 줄이 넣을 것보다 적다: " + (count - capacity).ToString(CultureInfo.InvariantCulture), this);
            }
        }

        /// <summary>그 줄의 아이콘, 켤 값 칸의 수, 버튼의 글자, 버튼을 누를 수 있는가를 넣는다. 값 칸보다 많으면 칸 수까지만 켜고 오류를 남긴다. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public void SetRow(int row, Sprite icon, int costCount, string buttonText, bool canPress)
        {
            RequireRow(row);
            _rowIcons[row].sprite = icon;

            int slotsPerRow = CostSlotsPerRow;
            int shown = Mathf.Clamp(costCount, 0, slotsPerRow);
            for (int k = 0; k < slotsPerRow; k++)
            {
                _costSlots[row * slotsPerRow + k].SetActive(k < shown);
            }

            _rowButtonLabels[row].text = buttonText;
            _rowButtons[row].interactable = canPress;
            if (costCount > slotsPerRow)
            {
                CatLog.Error("[Furniture] SlotsMissing: 가구 창의 값 칸이 넣을 것보다 적다: " + (costCount - slotsPerRow).ToString(CultureInfo.InvariantCulture), this);
            }
        }

        /// <summary>그 값 칸의 그림과 글자를 넣는다. 넉넉하지 않으면 글자가 모자람의 색이다. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public void SetCost(int row, int slot, Sprite icon, string text, bool isEnough)
        {
            int index = RequireSlot(row, slot);
            _costIcons[index].sprite = icon;
            _costLabels[index].text = text;
            _costLabels[index].color = isEnough ? _enoughColor : _lackingColor;
        }

        /// <summary>창을 띄우고 Close 가 눌릴 때까지 기다린다. 이미 떠 있으면 InvalidOperationException, 취소되면 OperationCanceledException 이다. 어느 경우든 끝나면 창을 끈다.</summary>
        public async Awaitable ShowAsync(CancellationToken cancellationToken)
        {
            if (_isOpen)
            {
                throw new InvalidOperationException("가구 창이 이미 떠 있다: " + name);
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

        // 줄과 칸의 번호를 확인하고 한 목록 안의 번호(줄 * 한 줄의 칸 수 + 칸)를 돌려준다. 켜져 있는가는 보지 않는다.
        private int RequireSlot(int row, int slot)
        {
            RequireRow(row);
            int slotsPerRow = CostSlotsPerRow;
            if (slot < 0 || slot >= slotsPerRow)
            {
                throw new ArgumentOutOfRangeException(nameof(slot));
            }

            return row * slotsPerRow + slot;
        }

        // 닫혀 있거나 꺼진 줄이면 아무 일도 없다. 값과 자리와 재료는 버스 건너편의 주인이 다시 본다 (꺼진 버튼도 코드로는 눌릴 수 있다).
        private void OnOrderButtonClicked(int row)
        {
            if (_isOpen && row < _rowCount)
            {
                _bus.Publish(new FurnitureOrderRequested(row));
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
