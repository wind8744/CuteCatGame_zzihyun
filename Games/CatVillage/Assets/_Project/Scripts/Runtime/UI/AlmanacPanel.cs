using System;
using System.Globalization;
using System.Text;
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
    /// 도감 창. 제목, 진행, 기념품의 그림과 Claim, Close, 탭 버튼들, 칸들(그림, 이름, 자세한 줄, 작은 표시들)을 둔다.
    /// 내용은 주인이 넣어 준다 (이 창은 그림, 글자, 참·거짓만 받는다). 이 컴포넌트는 늘 켜져 있고 창의 내용만 켰다 끈다. 버튼은 탭 번호나 받기 요청만 낸다.
    /// </summary>
    public sealed class AlmanacPanel : MonoBehaviour
    {
        private const string CountSeparator = "/";
        private const char NameSeparator = ' ';

        [SerializeField] private GameObject _content;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _progressLabel;
        [SerializeField] private Image _trophyIcon;
        [SerializeField] private Button _claimButton;
        [SerializeField] private TMP_Text _claimLabel;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Button[] _tabButtons;
        [SerializeField] private Image[] _tabImages;
        [SerializeField] private TMP_Text[] _tabLabels;
        [SerializeField] private GameObject[] _cells;
        [SerializeField] private Image[] _cellIcons;
        [SerializeField] private TMP_Text[] _cellNames;
        [SerializeField] private TMP_Text[] _cellDetails;
        [Tooltip("Marks of every cell in one list: cell * marksPerCell + mark.")]
        [SerializeField] private Image[] _marks;
        [SerializeField] private Color _tabColor = new Color32(255, 250, 240, 255);
        [SerializeField] private Color _selectedTabColor = new Color32(255, 214, 102, 255);
        [SerializeField] private Color _silhouetteColor = new Color32(0, 0, 0, 255);

        private EventBus _bus;
        private UnityAction[] _tabActions;
        private bool[] _cellKnown;
        private bool[] _markKnown;
        private int _tabCount;
        private int _selectedTab;
        private int _cellCount;
        private AlmanacClaimState _claimState = AlmanacClaimState.Hidden;
        private Sprite _trophySprite;
        private bool _isOpen;
        private bool _isCloseRequested;

        /// <summary>창이 떠 있으면 true.</summary>
        public bool IsOpen => _isOpen;

        /// <summary>창이 가진 탭 버튼의 수 (켜져 있든 아니든).</summary>
        public int TabCapacity => _tabButtons.Length;

        /// <summary>켜져 있는 탭의 수.</summary>
        public int TabCount => _tabCount;

        /// <summary>고른 탭의 번호.</summary>
        public int SelectedTab => _selectedTab;

        /// <summary>창이 가진 칸의 수 (켜져 있든 아니든).</summary>
        public int CellCapacity => _cells.Length;

        /// <summary>켜져 있는 칸의 수.</summary>
        public int CellCount => _cellCount;

        /// <summary>칸 하나의 표시 수 (표시의 수 / 칸의 수). 칸이 없으면 0.</summary>
        public int MarksPerCell => _cells.Length == 0 ? 0 : _marks.Length / _cells.Length;

        /// <summary>제목의 글자.</summary>
        public string TitleText => _title.text;

        /// <summary>진행의 글자 ("3/6").</summary>
        public string ProgressText => _progressLabel.text;

        /// <summary>받기의 상태.</summary>
        public AlmanacClaimState ClaimState => _claimState;

        /// <summary>받기 버튼의 글자.</summary>
        public string ClaimText => _claimLabel.text;

        /// <summary>받기 버튼이 보이고 누를 수 있으면 true.</summary>
        public bool IsClaimEnabled => _claimState != AlmanacClaimState.Hidden && _claimButton.interactable;

        /// <summary>기념품의 그림이 제 색으로 보이면 (받을 수 있거나 이미 가졌으면) true.</summary>
        public bool IsTrophyKnown => _claimState == AlmanacClaimState.Ready || _claimState == AlmanacClaimState.Owned;

        /// <summary>넣어 준 기념품의 그림. 숨겨져 있으면 null.</summary>
        public Sprite TrophySprite => _trophySprite;

        /// <summary>기념품 그림의 실제 색.</summary>
        public Color TrophyColor => _trophyIcon.color;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();

            int capacity = _tabButtons.Length;
            _tabActions = new UnityAction[capacity];
            for (int i = 0; i < capacity; i++)
            {
                // 핸들러는 여기서 한 번만 만든다. 람다가 루프 변수가 아니라 이 탭의 번호를 잡게 지역 변수에 담는다.
                int tab = i;
                _tabActions[i] = () => OnTabButtonClicked(tab);
            }

            _cellKnown = new bool[_cells.Length];
            _markKnown = new bool[_marks.Length];
        }

        private void OnEnable()
        {
            _closeButton.onClick.AddListener(OnCloseButtonClicked);
            _claimButton.onClick.AddListener(OnClaimButtonClicked);
            for (int i = 0; i < _tabButtons.Length; i++)
            {
                _tabButtons[i].onClick.AddListener(_tabActions[i]);
            }
        }

        private void OnDisable()
        {
            _closeButton.onClick.RemoveListener(OnCloseButtonClicked);
            _claimButton.onClick.RemoveListener(OnClaimButtonClicked);
            for (int i = 0; i < _tabButtons.Length; i++)
            {
                _tabButtons[i].onClick.RemoveListener(_tabActions[i]);
            }
        }

        /// <summary>id 를 화면의 이름으로 바꾼다: 첫 글자 뒤의 대문자 앞마다 빈칸 하나 ("CatnipCookie" 는 "Catnip Cookie"). null 이나 빈 글자면 빈 글자.</summary>
        public static string FormatName(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return string.Empty;
            }

            int spaces = 0;
            for (int i = 1; i < id.Length; i++)
            {
                if (char.IsUpper(id[i]))
                {
                    spaces++;
                }
            }

            if (spaces == 0)
            {
                return id;
            }

            var builder = new StringBuilder(id.Length + spaces);
            builder.Append(id[0]);
            for (int i = 1; i < id.Length; i++)
            {
                if (char.IsUpper(id[i]))
                {
                    builder.Append(NameSeparator);
                }

                builder.Append(id[i]);
            }

            return builder.ToString();
        }

        /// <summary>"3/6". 숫자는 불변 문화권의 아라비아 숫자다.</summary>
        public static string FormatProgress(int have, int total)
        {
            return have.ToString(CultureInfo.InvariantCulture)
                + CountSeparator
                + total.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>"Hearts 2/5" (표의 글자). key 는 단계와 최고 단계를 받는 문구의 키다. 숫자는 불변 문화권의 아라비아 숫자다.</summary>
        public static string FormatLevel(StringTable table, string key, int value, int max)
        {
            return GameText.Format(
                table,
                key,
                value.ToString(CultureInfo.InvariantCulture),
                max.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>그 탭 버튼의 글자. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public string GetTabText(int tab)
        {
            RequireTab(tab);
            return _tabLabels[tab].text;
        }

        /// <summary>그 탭 바탕의 실제 색. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public Color GetTabColor(int tab)
        {
            RequireTab(tab);
            return _tabImages[tab].color;
        }

        /// <summary>그 칸의 이름 (모르는 칸은 "???"). 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public string GetCellName(int cell)
        {
            RequireCell(cell);
            return _cellNames[cell].text;
        }

        /// <summary>그 칸의 자세한 줄. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public string GetCellDetail(int cell)
        {
            RequireCell(cell);
            return _cellDetails[cell].text;
        }

        /// <summary>그 칸이 아는 것으로 채워졌으면 true (넣어 준 값 그대로다). 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public bool IsCellKnown(int cell)
        {
            RequireCell(cell);
            return _cellKnown[cell];
        }

        /// <summary>그 칸의 그림. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public Sprite GetCellSprite(int cell)
        {
            RequireCell(cell);
            return _cellIcons[cell].sprite;
        }

        /// <summary>그 칸 그림의 실제 색. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public Color GetCellColor(int cell)
        {
            RequireCell(cell);
            return _cellIcons[cell].color;
        }

        /// <summary>그 칸에서 켜져 있는 표시의 수. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetMarkCount(int cell)
        {
            RequireCell(cell);
            int marksPerCell = MarksPerCell;
            int count = 0;
            for (int k = 0; k < marksPerCell; k++)
            {
                if (_marks[cell * marksPerCell + k].gameObject.activeSelf)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>그 표시가 아는 것이면 true (넣어 준 값 그대로다). 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public bool IsMarkKnown(int cell, int mark)
        {
            return _markKnown[RequireMark(cell, mark)];
        }

        /// <summary>그 표시의 그림. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public Sprite GetMarkSprite(int cell, int mark)
        {
            return _marks[RequireMark(cell, mark)].sprite;
        }

        /// <summary>그 표시 그림의 실제 색. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public Color GetMarkColor(int cell, int mark)
        {
            return _marks[RequireMark(cell, mark)].color;
        }

        /// <summary>앞의 count 탭을 켜고 나머지를 끈다 (꺼진 탭은 누를 수 없다). 탭보다 많으면 탭 수까지만 켜고 오류를 남긴다.</summary>
        public void SetTabCount(int count)
        {
            int capacity = TabCapacity;
            _tabCount = Mathf.Clamp(count, 0, capacity);
            for (int i = 0; i < capacity; i++)
            {
                _tabButtons[i].gameObject.SetActive(i < _tabCount);
            }

            if (count > capacity)
            {
                CatLog.Error("[Almanac] TabsMissing: 도감 창의 탭이 넣을 것보다 적다: " + (count - capacity).ToString(CultureInfo.InvariantCulture), this);
            }
        }

        /// <summary>그 탭 버튼의 글자를 넣는다. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public void SetTab(int tab, string title)
        {
            RequireTab(tab);
            _tabLabels[tab].text = title;
        }

        /// <summary>고른 탭의 바탕을 강조색으로, 나머지를 평소의 색으로 칠한다. 켜져 있는 탭의 번호가 아니면 ArgumentOutOfRangeException.</summary>
        public void SetSelectedTab(int tab)
        {
            if (tab < 0 || tab >= _tabCount)
            {
                throw new ArgumentOutOfRangeException(nameof(tab));
            }

            _selectedTab = tab;
            for (int i = 0; i < _tabImages.Length; i++)
            {
                _tabImages[i].color = i == tab ? _selectedTabColor : _tabColor;
            }
        }

        /// <summary>진행의 글자를 넣는다 ("3/6").</summary>
        public void SetProgress(int have, int total)
        {
            _progressLabel.text = FormatProgress(have, total);
        }

        /// <summary>
        /// 기념품의 그림과 받기 버튼을 상태대로 보인다. Hidden 이면 둘 다 끈다. Locked 는 실루엣과 꺼진 Claim, Ready 는 제 색과 켜진 Claim, Owned 는 제 색과 꺼진 Claimed 다.
        /// </summary>
        public void SetClaim(Sprite trophyIcon, AlmanacClaimState state)
        {
            _claimState = state;
            bool isShown = state != AlmanacClaimState.Hidden;
            _trophySprite = isShown ? trophyIcon : null;
            _trophyIcon.gameObject.SetActive(isShown);
            _claimButton.gameObject.SetActive(isShown);
            _trophyIcon.sprite = _trophySprite;
            _trophyIcon.color = state == AlmanacClaimState.Locked ? _silhouetteColor : Color.white;
            _claimButton.interactable = state == AlmanacClaimState.Ready;
            _claimLabel.text = GameText.Get(
                GameText.CurrentTable(), state == AlmanacClaimState.Owned ? TextKeys.AlmanacClaimed : TextKeys.AlmanacClaim);
        }

        /// <summary>앞의 count 칸을 켜고 나머지를 끈다. 칸보다 많으면 칸 수까지만 켜고 오류를 남긴다.</summary>
        public void SetCellCount(int count)
        {
            int capacity = CellCapacity;
            _cellCount = Mathf.Clamp(count, 0, capacity);
            for (int i = 0; i < capacity; i++)
            {
                _cells[i].SetActive(i < _cellCount);
            }

            if (count > capacity)
            {
                CatLog.Error("[Almanac] CellsMissing: 도감 창의 칸이 넣을 것보다 적다: " + (count - capacity).ToString(CultureInfo.InvariantCulture), this);
            }
        }

        /// <summary>
        /// 그 칸의 그림, 이름, 자세한 줄, 켤 표시의 수를 넣는다. nameKey 는 이름의 표 키다. 아는 칸은 제 색의 그림과 그 키의 이름, 모르는 칸은 실루엣과 "???" 이고 자세한 줄이 비어 있다.
        /// 표시보다 많으면 표시 수까지만 켜고 오류를 남긴다. 범위 밖이면 ArgumentOutOfRangeException.
        /// </summary>
        public void SetCell(int cell, Sprite picture, string nameKey, string detail, bool isKnown, int markCount)
        {
            RequireCell(cell);
            _cellKnown[cell] = isKnown;
            _cellIcons[cell].sprite = picture;
            _cellIcons[cell].enabled = picture != null;
            _cellIcons[cell].color = isKnown ? Color.white : _silhouetteColor;
            _cellNames[cell].text = GameText.Get(GameText.CurrentTable(), isKnown ? nameKey : TextKeys.AlmanacUnknown);
            _cellDetails[cell].text = isKnown && detail != null ? detail : string.Empty;

            int marksPerCell = MarksPerCell;
            int shown = Mathf.Clamp(markCount, 0, marksPerCell);
            for (int k = 0; k < marksPerCell; k++)
            {
                _marks[cell * marksPerCell + k].gameObject.SetActive(k < shown);
            }

            if (markCount > marksPerCell)
            {
                CatLog.Error("[Almanac] MarksMissing: 도감 창의 표시가 넣을 것보다 적다: " + (markCount - marksPerCell).ToString(CultureInfo.InvariantCulture), this);
            }
        }

        /// <summary>그 표시의 그림을 넣는다. 아는 것은 제 색, 모르는 것은 실루엣이다. 켜고 끄는 것은 SetCell 이 한다. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public void SetMark(int cell, int mark, Sprite icon, bool isKnown)
        {
            int index = RequireMark(cell, mark);
            _markKnown[index] = isKnown;
            _marks[index].sprite = icon;
            _marks[index].color = isKnown ? Color.white : _silhouetteColor;
        }

        /// <summary>창을 띄우고 Close 가 눌릴 때까지 기다린다. 이미 떠 있으면 InvalidOperationException, 취소되면 OperationCanceledException 이다. 어느 경우든 끝나면 창을 끈다.</summary>
        public async Awaitable ShowAsync(CancellationToken cancellationToken)
        {
            if (_isOpen)
            {
                throw new InvalidOperationException("도감 창이 이미 떠 있다: " + name);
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
                // 넣어 둔 글자와 그림과 고른 탭은 그대로 둔다. 다음에 열 때 주인이 다시 채운다.
                _isOpen = false;
                if (this != null)
                {
                    _content.SetActive(false);
                    WindowAnnouncer.Closed();
                }
            }
        }

        private void RequireTab(int tab)
        {
            if (tab < 0 || tab >= _tabButtons.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(tab));
            }
        }

        private void RequireCell(int cell)
        {
            if (cell < 0 || cell >= _cells.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(cell));
            }
        }

        // 칸과 표시의 번호를 확인하고 한 목록 안의 번호(칸 * 칸 하나의 표시 수 + 표시)를 돌려준다. 켜져 있는가는 보지 않는다.
        private int RequireMark(int cell, int mark)
        {
            RequireCell(cell);
            int marksPerCell = MarksPerCell;
            if (mark < 0 || mark >= marksPerCell)
            {
                throw new ArgumentOutOfRangeException(nameof(mark));
            }

            return cell * marksPerCell + mark;
        }

        // 닫혀 있거나 꺼진 탭이면 아무 일도 없다. 번호가 맞는가는 버스 건너편의 주인이 다시 본다.
        private void OnTabButtonClicked(int tab)
        {
            if (_isOpen && tab < _tabCount)
            {
                _bus.Publish(new AlmanacTabRequested(tab));
            }
        }

        // 닫혀 있거나 받을 수 없는 상태면 아무 일도 없다. 받을 수 있는가는 주인이 다시 본다 (꺼진 버튼도 코드로는 눌릴 수 있다).
        private void OnClaimButtonClicked()
        {
            if (_isOpen && _claimState == AlmanacClaimState.Ready)
            {
                _bus.Publish(new AlmanacClaimRequested());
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
