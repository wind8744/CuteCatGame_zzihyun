using System;
using System.Globalization;
using System.Threading;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;
using TMPro;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 가게 창. 지금 계절에 파는 아이템을 카탈로그 순서대로 줄마다 아이콘, 값, Buy 버튼과 여러 개 버튼으로 보이고, 가진 재화와 Close 버튼을 둔다.
    /// Buy 는 값 하나를, 여러 개 버튼은 값 × GameSettings.ShopBulkCount 를 낼 수 있을 때만 켜진다. 가방의 자리는 보지 않는다:
    /// 자리가 모자라면 주인이 "가방이 가득" 안내를 내고 아무것도 바꾸지 않는다 (꺼진 버튼은 까닭을 말하지 못한다).
    /// 이 컴포넌트는 늘 켜져 버스를 듣고(닫혀 있어도 재화를 안다) 창의 내용만 켰다 끈다. ShowAsync 로 떠서 Close 가 눌릴 때까지 기다린다.
    /// 구매는 요청만 낸다. 재화와 가방은 버스 건너편의 주인이 바꾼다.
    /// </summary>
    public sealed class ShopPanel : MonoBehaviour
    {
        // 첫 CoinsChanged 가 오기 전의 재화. 그때까지 모든 줄의 Buy 가 꺼져 있다.
        private const int CoinsBeforeFirstEvent = 0;

        // 아직 어느 계절의 줄도 채우지 않았다.
        private const int NoSeasonShown = -1;

        [SerializeField] private ItemCatalog _catalog;
        [SerializeField] private GameObject _content;
        [SerializeField] private TMP_Text _coinsLabel;
        [SerializeField] private Button _closeButton;
        [SerializeField] private GameObject[] _rows;
        [SerializeField] private Image[] _rowIcons;
        [SerializeField] private TMP_Text[] _rowPrices;
        [SerializeField] private Button[] _rowBuyButtons;
        [SerializeField] private Button[] _rowBuyManyButtons;
        [SerializeField] private TMP_Text[] _rowBuyManyLabels;
        [SerializeField] private SeasonSettings _seasons;
        [SerializeField] private GameSettings _settings;

        private EventBus _bus;
        private UnityAction[] _rowBuyActions;
        private UnityAction[] _rowBuyManyActions;
        private string[] _rowItemIds;
        private int[] _rowBuyPrices;
        private int _rowCount;

        // 줄에 채워 둔 계절의 번호.
        private int _shownSeason = NoSeasonShown;
        private int _coins;
        private bool _isOpen;
        private bool _isCloseRequested;

        /// <summary>창이 떠 있으면 true.</summary>
        public bool IsOpen => _isOpen;

        /// <summary>파는 아이템이 놓인 줄의 수.</summary>
        public int RowCount => _rowCount;

        /// <summary>창에 보이는 가진 재화의 글자.</summary>
        public string CoinsText => _coinsLabel.text;

        /// <summary>여러 개 버튼이 한 번에 사는 수.</summary>
        public int BulkCount => _settings.ShopBulkCount;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();

            int capacity = _rows.Length;
            _rowBuyActions = new UnityAction[capacity];
            _rowBuyManyActions = new UnityAction[capacity];
            _rowItemIds = new string[capacity];
            _rowBuyPrices = new int[capacity];
            for (int i = 0; i < capacity; i++)
            {
                // 핸들러는 여기서 한 번만 만든다. 람다가 루프 변수가 아니라 이 줄의 번호를 잡게 지역 변수에 담는다.
                int row = i;
                _rowBuyActions[i] = () => OnBuyButtonClicked(row);
                _rowBuyManyActions[i] = () => OnBuyManyButtonClicked(row);
                _rowItemIds[i] = string.Empty;
            }

            // 첫 ClockChanged 가 오기 전에는 첫날의 계절로 채워 둔다.
            ShowSeason(_seasons.GetSeason(GameCalendar.FirstDay));

            // 씬에 든 버튼은 켜져 있다. 첫 CoinsChanged 가 오기 전에도 살 수 없는 줄이 꺼져 있게 한 번 돌린다.
            _coins = CoinsBeforeFirstEvent;
            Refresh();
            WriteBuyManyLabels();
        }

        private void OnEnable()
        {
            _bus.Subscribe<CoinsChanged>(OnCoinsChanged);
            _bus.Subscribe<ClockChanged>(OnClockChanged);
            _closeButton.onClick.AddListener(OnCloseButtonClicked);
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            for (int i = 0; i < _rowBuyButtons.Length; i++)
            {
                _rowBuyButtons[i].onClick.AddListener(_rowBuyActions[i]);
                _rowBuyManyButtons[i].onClick.AddListener(_rowBuyManyActions[i]);
            }
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<CoinsChanged>(OnCoinsChanged);
            _bus.Unsubscribe<ClockChanged>(OnClockChanged);
            _closeButton.onClick.RemoveListener(OnCloseButtonClicked);
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
            for (int i = 0; i < _rowBuyButtons.Length; i++)
            {
                _rowBuyButtons[i].onClick.RemoveListener(_rowBuyActions[i]);
                _rowBuyManyButtons[i].onClick.RemoveListener(_rowBuyManyActions[i]);
            }
        }

        /// <summary>그 줄의 아이템 id. 쓰지 않는 줄은 빈 문자열. 줄 번호가 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public string GetRowItemId(int row)
        {
            RequireRow(row);
            return _rowItemIds[row];
        }

        /// <summary>그 줄에 보이는 값의 글자. 줄 번호가 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public string GetRowPriceText(int row)
        {
            RequireRow(row);
            return _rowPrices[row].text;
        }

        /// <summary>그 줄의 Buy 버튼이 켜져 있으면 true. 줄 번호가 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public bool IsRowBuyable(int row)
        {
            RequireRow(row);
            return _rowBuyButtons[row].interactable;
        }

        /// <summary>그 줄의 여러 개 버튼이 켜져 있으면 true. 줄 번호가 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public bool IsRowBuyManyable(int row)
        {
            RequireRow(row);
            return _rowBuyManyButtons[row].interactable;
        }

        /// <summary>그 줄의 여러 개 버튼에 보이는 글자. 줄 번호가 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public string GetRowBuyManyText(int row)
        {
            RequireRow(row);
            return _rowBuyManyLabels[row].text;
        }

        /// <summary>창을 띄우고 Close 가 눌릴 때까지 기다린다. 이미 떠 있으면 InvalidOperationException, 취소되면 OperationCanceledException 이다. 어느 경우든 끝나면 창을 끈다.</summary>
        public async Awaitable ShowAsync(CancellationToken cancellationToken)
        {
            if (_isOpen)
            {
                throw new InvalidOperationException("가게 창이 이미 떠 있다: " + name);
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

        // 그 계절에 가게가 파는 것으로 줄을 다시 채운다: "카탈로그의 순서대로, 그 계절에 파는 아이템"이다. 목록을 따로 두지 않는다.
        private void ShowSeason(Season season)
        {
            _shownSeason = (int)season;
            _rowCount = 0;
            int capacity = _rows.Length;
            int unplaced = 0;
            int itemCount = _catalog.ItemCount;
            for (int i = 0; i < itemCount; i++)
            {
                ItemDefinition item = _catalog.GetItem(i);

                // 카탈로그의 찾기와 같은 규칙이다: 빈 자리와 id 가 없는 아이템은 건너뛴다.
                if (item == null || string.IsNullOrEmpty(item.Id) || !item.IsSoldIn(season))
                {
                    continue;
                }

                if (_rowCount >= capacity)
                {
                    unplaced++;
                    continue;
                }

                _rowItemIds[_rowCount] = item.Id;
                _rowBuyPrices[_rowCount] = item.BuyPrice;
                _rowIcons[_rowCount].sprite = item.Icon;
                _rowPrices[_rowCount].text = item.BuyPrice.ToString(CultureInfo.InvariantCulture);
                _rows[_rowCount].SetActive(true);
                _rowCount++;
            }

            // 쓰지 않는 줄: 꺼지고, 비고, 살 수 없다.
            for (int i = _rowCount; i < capacity; i++)
            {
                _rows[i].SetActive(false);
                _rowItemIds[i] = string.Empty;
                _rowBuyPrices[i] = 0;
                _rowBuyButtons[i].interactable = false;
                _rowBuyManyButtons[i].interactable = false;
            }

            if (unplaced > 0)
            {
                CatLog.Error("[Shop] RowsMissing: 가게 창의 줄이 파는 아이템보다 적다: " + unplaced.ToString(CultureInfo.InvariantCulture), this);
            }
        }

        // 기억한 재화로 글자와 줄마다의 Buy 를 다시 정한다. 값이 그대로여도 매번 다시 정한다:
        // "다를 때만"으로 거르면 재화 0 으로 시작한 창의 줄이 씬에 든 그대로 전부 켜져 보인다.
        private void Refresh()
        {
            _coinsLabel.text = _coins.ToString(CultureInfo.InvariantCulture);
            long bulk = _settings.ShopBulkCount;
            for (int i = 0; i < _rowCount; i++)
            {
                _rowBuyButtons[i].interactable = _coins >= _rowBuyPrices[i];

                // 전부 살 수 있을 때만 켠다 (주인도 몇 개만 사지 않는다). 곱은 int 를 넘을 수 있다.
                _rowBuyManyButtons[i].interactable = _coins >= _rowBuyPrices[i] * bulk;
            }
        }

        // 여러 개 버튼의 글자 ("10개", "x10"). 수는 수치 에셋의 것이라 씬에 묶지 않고 여기서 쓴다. 표 조회는 할당이 있어 Awake 와 언어가 바뀐 때만 부른다.
        private void WriteBuyManyLabels()
        {
            string text = GameText.Format(
                GameText.CurrentTable(), TextKeys.ShopBuyMany, _settings.ShopBulkCount.ToString(CultureInfo.InvariantCulture));
            for (int i = 0; i < _rowBuyManyLabels.Length; i++)
            {
                _rowBuyManyLabels[i].text = text;
            }
        }

        private void OnLocaleChanged(Locale locale)
        {
            WriteBuyManyLabels();
        }

        // 프레임마다 오는 이벤트가 아니다 (씬의 시작, 판매, 구매).
        private void OnCoinsChanged(CoinsChanged message)
        {
            _coins = message.Coins;
            Refresh();
        }

        // 분마다 오는 이벤트다. 계절이 같으면 정수 비교 하나로 끝난다.
        private void OnClockChanged(ClockChanged message)
        {
            Season season = _seasons.GetSeason(message.Day);
            if ((int)season == _shownSeason)
            {
                return;
            }

            ShowSeason(season);
            Refresh();
        }

        // 닫혀 있으면 아무 일도 없다. 값과 자리는 버스 건너편의 주인이 다시 본다 (꺼진 버튼도 코드로는 눌릴 수 있다).
        private void OnBuyButtonClicked(int row)
        {
            if (!_isOpen || row >= _rowCount)
            {
                return;
            }

            _bus.Publish(new ShopBuyRequested(_rowItemIds[row]));
        }

        // Buy 와 같은 규칙이다. 값과 자리는 버스 건너편의 주인이 다시 보고, 전부 아니면 하나도 사지 않는다.
        private void OnBuyManyButtonClicked(int row)
        {
            if (!_isOpen || row >= _rowCount)
            {
                return;
            }

            _bus.Publish(new ShopBuyRequested(_rowItemIds[row], _settings.ShopBulkCount));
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
