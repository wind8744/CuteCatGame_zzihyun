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
    /// 축제 창. 머리(이름, 표, Close), 왼쪽(출품 칸들과 Enter, 또는 결과의 줄들), 오른쪽(가게의 줄들).
    /// 내용은 주인이 넣어 준다 (이 창은 설정도 가방도 아이템의 id 도 모른다). 이 컴포넌트는 늘 켜져 있고 창의 내용만 켰다 끈다. 버튼은 요청만 낸다.
    /// </summary>
    public sealed class FestivalPanel : MonoBehaviour
    {
        /// <summary>고른 칸이 없다는 값.</summary>
        public const int NoSelection = -1;

        private const string RewardPrefix = "+";

        [SerializeField] private GameObject _content;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _ticketsLabel;
        [SerializeField] private Button _closeButton;
        [Tooltip("Parent of the entry cells, the hint and the Enter button.")]
        [SerializeField] private GameObject _entryRoot;
        [SerializeField] private Button[] _entryButtons;
        [SerializeField] private Image[] _entryPlates;
        [SerializeField] private Image[] _entryIcons;
        [SerializeField] private TMP_Text[] _entryPoints;
        [SerializeField] private TMP_Text[] _entryCounts;
        [SerializeField] private TMP_Text _hint;
        [SerializeField] private Button _enterButton;
        [Tooltip("Parent of the result rows.")]
        [SerializeField] private GameObject _resultRoot;
        [SerializeField] private Image[] _resultPlates;
        [SerializeField] private TMP_Text[] _resultNames;
        [SerializeField] private TMP_Text[] _resultScores;
        [Tooltip("Parent of the ticket icon and the reward label of each result row.")]
        [SerializeField] private GameObject[] _resultRewards;
        [SerializeField] private TMP_Text[] _resultRewardLabels;
        [SerializeField] private GameObject[] _prizeRows;
        [SerializeField] private Image[] _prizeIcons;
        [SerializeField] private TMP_Text[] _prizeNames;
        [SerializeField] private TMP_Text[] _prizeCosts;
        [SerializeField] private Button[] _prizeButtons;
        [SerializeField] private Color _plateColor = new Color32(255, 250, 240, 255);
        [Tooltip("Plate color of the player's result row.")]
        [SerializeField] private Color _selectedColor = new Color32(255, 214, 102, 255);
        [Tooltip("Plate color of the picked entry cell. Differs from the Buy and Enter buttons.")]
        [SerializeField] private Color _pickedColor = new Color32(184, 230, 196, 255);
        [SerializeField] private Color _missingIconColor = new Color(1f, 1f, 1f, 0.35f);

        private EventBus _bus;
        private UnityAction[] _entryActions;
        private UnityAction[] _prizeActions;
        private int _entryCount;
        private int _prizeCount;
        private int _selectedEntry = NoSelection;
        private bool _isOpen;
        private bool _isCloseRequested;

        /// <summary>창이 떠 있으면 true.</summary>
        public bool IsOpen => _isOpen;

        /// <summary>창이 가진 출품 칸의 수 (켜져 있든 아니든).</summary>
        public int EntryCapacity => _entryButtons.Length;

        /// <summary>켜져 있는 출품 칸의 수.</summary>
        public int EntryCount => _entryCount;

        /// <summary>창이 가진 결과 줄의 수.</summary>
        public int ResultCapacity => _resultPlates.Length;

        /// <summary>창이 가진 가게 줄의 수 (켜져 있든 아니든).</summary>
        public int PrizeCapacity => _prizeRows.Length;

        /// <summary>켜져 있는 가게 줄의 수.</summary>
        public int PrizeCount => _prizeCount;

        /// <summary>고른 출품 칸. 없으면 NoSelection.</summary>
        public int SelectedEntry => _selectedEntry;

        /// <summary>왼쪽에 결과의 줄들이 보이면 true, 출품 칸들이 보이면 false.</summary>
        public bool IsShowingResults => _resultRoot.activeSelf;

        /// <summary>출품 쪽이 보이고 Enter 가 켜져 있으면 true.</summary>
        public bool IsEnterEnabled => !IsShowingResults && _enterButton.interactable;

        /// <summary>제목의 글자.</summary>
        public string TitleText => _title.text;

        /// <summary>가진 표의 글자.</summary>
        public string TicketsText => _ticketsLabel.text;

        /// <summary>힌트의 글자.</summary>
        public string HintText => _hint.text;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();

            _entryActions = new UnityAction[_entryButtons.Length];
            for (int i = 0; i < _entryActions.Length; i++)
            {
                // 핸들러는 여기서 한 번만 만든다. 람다가 루프 변수가 아니라 이 칸의 번호를 잡게 지역 변수에 담는다.
                int entry = i;
                _entryActions[i] = () => OnEntryButtonClicked(entry);
            }

            _prizeActions = new UnityAction[_prizeButtons.Length];
            for (int i = 0; i < _prizeActions.Length; i++)
            {
                int row = i;
                _prizeActions[i] = () => OnBuyButtonClicked(row);
            }

            _content.SetActive(false);
        }

        private void OnEnable()
        {
            _closeButton.onClick.AddListener(OnCloseButtonClicked);
            _enterButton.onClick.AddListener(OnEnterButtonClicked);
            for (int i = 0; i < _entryButtons.Length; i++)
            {
                _entryButtons[i].onClick.AddListener(_entryActions[i]);
            }

            for (int i = 0; i < _prizeButtons.Length; i++)
            {
                _prizeButtons[i].onClick.AddListener(_prizeActions[i]);
            }
        }

        private void OnDisable()
        {
            _closeButton.onClick.RemoveListener(OnCloseButtonClicked);
            _enterButton.onClick.RemoveListener(OnEnterButtonClicked);
            for (int i = 0; i < _entryButtons.Length; i++)
            {
                _entryButtons[i].onClick.RemoveListener(_entryActions[i]);
            }

            for (int i = 0; i < _prizeButtons.Length; i++)
            {
                _prizeButtons[i].onClick.RemoveListener(_prizeActions[i]);
            }
        }

        /// <summary>제목을 넣는다. null 이면 빈 글자다.</summary>
        public void SetTitle(string title)
        {
            _title.text = title ?? string.Empty;
        }

        /// <summary>가진 표를 넣는다.</summary>
        public void SetTickets(int tickets)
        {
            _ticketsLabel.text = tickets.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>앞의 count 칸을 켜고 나머지를 끈다. 0 보다 작으면 0 이다. 칸보다 많으면 칸 수까지만 켜고 오류를 남긴다.</summary>
        public void SetEntryCount(int count)
        {
            int capacity = EntryCapacity;
            _entryCount = Mathf.Clamp(count, 0, capacity);
            for (int i = 0; i < capacity; i++)
            {
                _entryButtons[i].gameObject.SetActive(i < _entryCount);
            }

            if (count > capacity)
            {
                CatLog.Error("[Festival] EntriesMissing: 축제 창의 칸이 넣을 것보다 적다: " + (count - capacity).ToString(CultureInfo.InvariantCulture), this);
            }
        }

        /// <summary>그 칸의 그림, 점수, 가진 수를 넣는다. 가진 것이 없으면 칸이 꺼지고 그림이 흐려진다. 범위 밖이면 아무것도 하지 않는다.</summary>
        public void SetEntry(int index, Sprite icon, int points, int count)
        {
            if (index < 0 || index >= EntryCapacity)
            {
                return;
            }

            bool has = count > 0;
            _entryIcons[index].sprite = icon;
            _entryIcons[index].color = has ? Color.white : _missingIconColor;
            _entryPoints[index].text = points.ToString(CultureInfo.InvariantCulture);
            _entryCounts[index].text = GameText.Format(
                GameText.CurrentTable(), TextKeys.FestivalCount, count.ToString(CultureInfo.InvariantCulture));
            _entryButtons[index].interactable = has;
        }

        /// <summary>그 칸의 판만 고른 칸의 색으로 칠한다 (Buy·Enter 의 강조색과 다른 색이다). 범위 밖(NoSelection 포함)이면 전부 판의 색이고 고른 칸이 없다.</summary>
        public void SetSelectedEntry(int index)
        {
            _selectedEntry = index >= 0 && index < EntryCapacity ? index : NoSelection;
            for (int i = 0; i < _entryPlates.Length; i++)
            {
                _entryPlates[i].color = i == _selectedEntry ? _pickedColor : _plateColor;
            }
        }

        /// <summary>힌트의 글자를 넣는다. null 이면 빈 글자다.</summary>
        public void SetHint(string text)
        {
            _hint.text = text ?? string.Empty;
        }

        /// <summary>Enter 를 누를 수 있는가를 넣는다.</summary>
        public void SetEnterEnabled(bool isEnabled)
        {
            _enterButton.interactable = isEnabled;
        }

        /// <summary>왼쪽에 출품 칸들을 보인다 (결과의 줄들은 숨는다).</summary>
        public void ShowEntries()
        {
            _resultRoot.SetActive(false);
            _entryRoot.SetActive(true);
        }

        /// <summary>왼쪽에 결과의 줄들을 보인다 (출품 칸들은 숨는다).</summary>
        public void ShowResults()
        {
            _entryRoot.SetActive(false);
            _resultRoot.SetActive(true);
        }

        /// <summary>결과의 그 줄에 이름, 점수, 보상을 넣는다. 플레이어의 줄만 강조색이고 보상이 보인다. 범위 밖이면 아무것도 하지 않는다.</summary>
        public void SetResult(int row, string name, int score, bool isPlayer, int reward)
        {
            if (row < 0 || row >= ResultCapacity)
            {
                return;
            }

            _resultPlates[row].color = isPlayer ? _selectedColor : _plateColor;
            _resultNames[row].text = name ?? string.Empty;
            _resultScores[row].text = score.ToString(CultureInfo.InvariantCulture);
            _resultRewards[row].SetActive(isPlayer);
            _resultRewardLabels[row].text = RewardPrefix + reward.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>가게의 앞의 count 줄을 켜고 나머지를 끈다. 0 보다 작으면 0 이다. 줄보다 많으면 줄 수까지만 켜고 오류를 남긴다.</summary>
        public void SetPrizeCount(int count)
        {
            int capacity = PrizeCapacity;
            _prizeCount = Mathf.Clamp(count, 0, capacity);
            for (int i = 0; i < capacity; i++)
            {
                _prizeRows[i].SetActive(i < _prizeCount);
            }

            if (count > capacity)
            {
                CatLog.Error("[Festival] PrizesMissing: 축제 창의 줄이 넣을 것보다 적다: " + (count - capacity).ToString(CultureInfo.InvariantCulture), this);
            }
        }

        /// <summary>가게의 그 줄의 그림, 이름, 값, 살 수 있는가를 넣는다. 이름이 null 이면 빈 글자다. 범위 밖이면 아무것도 하지 않는다.</summary>
        public void SetPrize(int row, Sprite icon, string name, int cost, bool canBuy)
        {
            if (row < 0 || row >= PrizeCapacity)
            {
                return;
            }

            _prizeIcons[row].sprite = icon;
            _prizeNames[row].text = name ?? string.Empty;
            _prizeCosts[row].text = cost.ToString(CultureInfo.InvariantCulture);
            _prizeButtons[row].interactable = canBuy;
        }

        /// <summary>그 출품 칸이 켜져 있고 누를 수 있으면 true. 범위 밖은 false.</summary>
        public bool IsEntryEnabled(int index)
        {
            return index >= 0 && index < _entryCount && _entryButtons[index].interactable;
        }

        /// <summary>가게의 그 줄이 켜져 있고 살 수 있으면 true. 범위 밖은 false.</summary>
        public bool IsPrizeEnabled(int row)
        {
            return row >= 0 && row < _prizeCount && _prizeButtons[row].interactable;
        }

        /// <summary>창을 띄우고 Close 가 눌릴 때까지 기다린다. 이미 떠 있으면 InvalidOperationException, 취소되면 OperationCanceledException 이다. 어느 경우든 끝나면 창을 끈다.</summary>
        public async Awaitable ShowAsync(CancellationToken cancellationToken)
        {
            if (_isOpen)
            {
                throw new InvalidOperationException("축제 창이 이미 떠 있다: " + name);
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

        // 닫혀 있거나 꺼진 칸이면 아무 일도 없다. 가진 것이 있는가는 버스 건너편의 주인이 다시 본다 (꺼진 버튼도 코드로는 눌릴 수 있다).
        private void OnEntryButtonClicked(int entry)
        {
            if (_isOpen && entry < _entryCount)
            {
                _bus.Publish(new FestivalPickRequested(entry));
            }
        }

        private void OnEnterButtonClicked()
        {
            if (_isOpen)
            {
                _bus.Publish(new FestivalEnterRequested());
            }
        }

        // 닫혀 있거나 꺼진 줄이면 아무 일도 없다. 표와 자리는 버스 건너편의 주인이 다시 본다.
        private void OnBuyButtonClicked(int row)
        {
            if (_isOpen && row < _prizeCount)
            {
                _bus.Publish(new FestivalBuyRequested(row));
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
