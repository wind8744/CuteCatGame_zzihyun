using System;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.Core;
using CatGames.Core.Events;
using TMPro;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 결과 카드 (허브 §4.2): 이겼는지, 두 팀의 기록과 그 차이, 중계 한 줄, 그리고 단추들. 큰 단추가 이어지는 길이다
    /// 중계 한 줄은 이 경기의 가장 큰 장면을 말한 그 줄이다 (CommentaryRecalled): 달리는 동안에는 읽을 틈이 없던 것을 여기서 읽는다.
    /// 말할 장면이 없던 경기에는 결과마다 정해 둔 한마디가 선다.
    /// (지면 다시 하기, 이기면 다음으로). 대회에서 같은 판을 두 번 지면 "순한 맛으로" 가 함께 선다.
    /// 이겼는지는 카드가 뜨는 순간 보인다: 끝 장면에서 이미 본 것을 감추면 떨리지 않고 기쁨만 늦는다. 그 아래에서 두 기록이 나란히 다시 달리고
    /// (RecordRace), 다 달리면 아직 모르던 것, 곧 얼마나 차이 났는지와 나머지가 나온다. 누르면 달리기를 건너뛴다.
    /// 단추는 그보다 조금 뒤에 살아난다: 막판에 밀치기를 두드리던 손이 결과를 넘겨 버리지 않게. Enter 는 큰 단추다 (KeyMenu).
    /// </summary>
    public sealed class ResultPanel : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private GameObject _win;

        // 진 모습은 차이에 따라 셋이다: 간발, 그다음, 크게
        [SerializeField] private GameObject _loseClose;
        [SerializeField] private GameObject _lose;
        [SerializeField] private GameObject _loseFar;

        [SerializeField] private RecordRace _race;
        [SerializeField] private LocalizeStringEvent _difference;
        [SerializeField] private CanvasGroup _buttons;
        [SerializeField] private Button _rematchButton;
        [SerializeField] private Button _titleButton;
        [SerializeField] private Button _gentleButton;
        [SerializeField] private LineupFace[] _faces = Array.Empty<LineupFace>();

        // 3판 2선승이면 중계 한 줄의 자리에 승수가 선다
        [SerializeField] private GameObject[] _notes = Array.Empty<GameObject>();

        // 이 경기의 큰 장면을 말한 줄. 글은 MatchCommentary 가 보낸다.
        [SerializeField] private TMP_Text _quote;
        [SerializeField] private LocalizeStringEvent _series;

        // 승수의 글: 결승의 것, 방의 시리즈의 도중 ({2} 가 몇째 판), 방의 시리즈가 끝난 것 (이겼다, 졌다). 끝난 것은 금빛 판 위에 선다:
        // 한 판이 끝난 결과와 시리즈가 끝난 결과가 한눈에 갈린다 (M2 S7b).
        [SerializeField] private string _seriesKey;
        [SerializeField] private string _roomSeriesKey;
        [SerializeField] private string _seriesWonKey;
        [SerializeField] private string _seriesLostKey;
        [SerializeField] private GameObject _seriesOverPlate;

        [Header("Button labels")]
        [SerializeField] private LocalizeStringEvent _rematchLabel;

        // ResultNext 의 번호 순서
        [SerializeField] private string[] _nextKeys = Array.Empty<string>();
        [SerializeField] private LocalizeStringEvent _leaveLabel;

        // MatchMode 의 번호 순서: 나가면 그것을 고른 화면이다
        [SerializeField] private string[] _leaveKeys = Array.Empty<string>();

        // 온라인 경기의 결과에 붙는 한마디 (ResultNote 의 차례, None 의 자리는 비어 있다). 작은 단추의 자리에 선다.
        [SerializeField] private LocalizeStringEvent _onlineNote;
        [SerializeField] private string[] _onlineNoteKeys = Array.Empty<string>();

        // 작은 단추 둘이 그 자리에 서는 결과 (한 판 더를 할 수 있다) 에서는 한마디가 카드의 아래 가장자리에 매달린다 (S7c):
        // 누가 나가 AI 가 이어 뛴 판이었는지가 단추에 밀려 사라지지 않는다. 온라인 경기에는 그 자리에 설 소식이 없다.
        [SerializeField] private GameObject _hungNote;
        [SerializeField] private LocalizeStringEvent _hungNoteLabel;

        // 방에서 한 경기의 결과 (M2 S6b): 작은 단추 둘이 방으로와 나가기다. 한 판 더는 모두가 눌러야 열려서, 누른 뒤와 친구가 먼저 누른 때의 글이 따로 있다.
        [SerializeField] private Button _quitButton;
        [SerializeField] private string _toRoomKey;
        [SerializeField] private string _waitingKey;
        [SerializeField] private string _friendWaitingKey;
        [SerializeField] private string _friendNextKey;

        // 방장이 세지 않은 판을 다시 하려는데 (S7d) 친구가 먼저 눌렀을 때의 글
        [SerializeField] private string _friendRetryKey;

        // 순한 맛 단추가 옆에 서면 나가는 단추가 비켜선다
        [SerializeField] private float _asideX = 210f;

        // 단추가 하나뿐이면 카드의 아래를 접는다. 소식은 카드의 아래 가장자리를 따라간다.
        [SerializeField] private RectTransform _skin;
        [SerializeField] private RectTransform _newsPlace;
        [SerializeField] private NewsBoard _news;
        [SerializeField] private float _fold = 128f;

        // 다 편 판의 아랫변 (카드의 틀보다 이만큼 아래다: 중계 한 줄이 두 줄이 되며 단추가 내려왔다)
        [SerializeField] private float _open = -30f;

        // 두 기록이 달리는 동안에는 아직 빈 아래쪽을 접어 두고, 다 달리면 편다
        [SerializeField] private float _raceFold = 440f;
        [SerializeField] private float _unfoldSeconds = 0.18f;

        [Header("Timing")]
        [SerializeField] private float _buttonDelay = 1f;

        // 달리기가 끝난 뒤에는 이만큼만 더 쉬고 단추가 살아난다
        [SerializeField] private float _revealDelay = 0.4f;

        [Header("How close a loss is (seconds, or the share of the course)")]
        [SerializeField] private float _closeSeconds = 2f;
        [SerializeField] private float _farSeconds = 8f;
        [SerializeField] private float _closeShare = 0.05f;
        [SerializeField] private float _farShare = 0.25f;

        [Header("Keys of the difference line")]
        [SerializeField] private string _secondsKey;
        [SerializeField] private string _percentKey;
        [SerializeField] private string _closeKey;
        [SerializeField] private string _shortKey;
        [SerializeField] private string _passedKey;
        [SerializeField] private string _passedUsKey;
        [SerializeField] private string _tieKey;

        // 온라인의 동률은 먼저 달린 편이 이긴다: "도전자" 가 기기마다 다른 사람이라 글이 따로다
        [SerializeField] private string _onlineTieKey;

        private EventBus _bus;
        private MatchEnded _result;
        private bool _isSeries;
        private bool _isSeriesOver;
        private bool _isOnline;
        private bool _hasQuote;
        private bool _isRevealed;
        private float _age;
        private float _sinceReveal;
        private float _restFold;

        private bool IsReady => !_race.IsRunning && _age >= _buttonDelay && _sinceReveal >= _revealDelay;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<MatchBegan>(OnMatchBegan);
            _bus.Subscribe<MatchEnded>(OnMatchEnded);
            _race.Finished += OnRaceFinished;
            _rematchButton.onClick.AddListener(OnRematchButtonClicked);
            _titleButton.onClick.AddListener(OnTitleButtonClicked);
            _gentleButton.onClick.AddListener(OnGentleButtonClicked);
            _quitButton.onClick.AddListener(OnQuitButtonClicked);
            _bus.Subscribe<RoomResultChanged>(OnRoomResultChanged);
            _bus.Subscribe<LineupReady>(OnLineupReady);
            _bus.Subscribe<ResultReady>(OnResultReady);
            _bus.Subscribe<RewardShown>(OnRewardShown);
            _bus.Subscribe<CommentaryRecalled>(OnCommentaryRecalled);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<MatchBegan>(OnMatchBegan);
            _bus.Unsubscribe<MatchEnded>(OnMatchEnded);
            _race.Finished -= OnRaceFinished;
            _rematchButton.onClick.RemoveListener(OnRematchButtonClicked);
            _titleButton.onClick.RemoveListener(OnTitleButtonClicked);
            _gentleButton.onClick.RemoveListener(OnGentleButtonClicked);
            _quitButton.onClick.RemoveListener(OnQuitButtonClicked);
            _bus.Unsubscribe<RoomResultChanged>(OnRoomResultChanged);
            _bus.Unsubscribe<LineupReady>(OnLineupReady);
            _bus.Unsubscribe<ResultReady>(OnResultReady);
            _bus.Unsubscribe<RewardShown>(OnRewardShown);
            _bus.Unsubscribe<CommentaryRecalled>(OnCommentaryRecalled);
        }

        private void Update()
        {
            if (!_content.activeSelf || _buttons.interactable) return;
            _age += ScreenClock.Delta;
            if (!_race.IsRunning)
            {
                _sinceReveal += ScreenClock.Delta;
                FoldTo(Mathf.SmoothStep(_raceFold, _restFold, _sinceReveal / _unfoldSeconds));
            }

            if (IsReady) SetButtons(true);
        }

        private void FoldTo(float fold)
        {
            _skin.offsetMin = new Vector2(0f, fold);
        }

        private void SetButtons(bool isReady)
        {
            _buttons.alpha = isReady ? 1f : 0f;
            _buttons.interactable = isReady;
            _buttons.blocksRaycasts = isReady;
        }

        private void ShowDifference(in MatchEnded result)
        {
            MatchMargin margin = MarginOf(result);
            switch (margin.Kind)
            {
                case MarginKind.Tie:
                    Write(_isOnline ? _onlineTieKey : _tieKey, null);
                    break;
                case MarginKind.FinishTime:
                    Write(_secondsKey, NumberText.Seconds(margin.Hundredths));
                    break;
                case MarginKind.TimeLeft:
                    Write(result.PlayerWon ? _passedKey : _passedUsKey, NumberText.Seconds(margin.Hundredths));
                    break;
                case MarginKind.ShortOfLine:
                    Write(_shortKey, NumberText.Whole(margin.Percent));
                    break;
                default:
                    if (margin.Percent == 0) Write(_closeKey, null);
                    else Write(_percentKey, NumberText.Whole(margin.Percent));
                    break;
            }
        }

        private GameObject LoseFor(in MatchEnded result)
        {
            MatchMargin margin = MarginOf(result);
            float gap = margin.IsTimed ? margin.Seconds : margin.Share;
            if (gap <= (margin.IsTimed ? _closeSeconds : _closeShare)) return _loseClose;
            return gap >= (margin.IsTimed ? _farSeconds : _farShare) ? _loseFar : _lose;
        }

        private static MatchMargin MarginOf(in MatchEnded result)
        {
            return MatchMargin.Between(result.Ours, result.Theirs, result.IsTie);
        }

        private void Write(string key, string value)
        {
            _difference.StringReference.Arguments = new object[] { value };
            _difference.SetEntry(key);
            _difference.RefreshString();
        }

        private void OnMatchBegan(MatchBegan message)
        {
            _content.SetActive(false);
            _hasQuote = false;
        }

        // 카드보다 먼저 올 수도 나중에 올 수도 있다 (둘 다 경기의 끝에 난다)
        private void OnCommentaryRecalled(CommentaryRecalled line)
        {
            _quote.text = line.Text;
            _hasQuote = true;
            if (_content.activeSelf) SetRevealed(_isRevealed);
        }

        // 소품을 얻는 카드가 이 자리에 선다
        private void OnRewardShown(RewardShown message)
        {
            _content.SetActive(false);
        }

        private void OnLineupReady(LineupReady lineup)
        {
            if (lineup.Mode == MatchMode.Practice) return;
            foreach (LineupFace face in _faces) face.Show(lineup);
        }

        // 단추와 글을 먼저 차려 두고, 카드는 바로 뒤에 오는 MatchEnded 가 켠다
        private void OnResultReady(ResultReady ready)
        {
            _rematchLabel.SetEntry(_nextKeys[(int)ready.Next]);
            _gentleButton.gameObject.SetActive(ready.OffersGentle);

            // 판을 이겼으면 길이 하나뿐이다 (큰 단추가 대진표로 간다). 방이 없는 온라인 경기도 나가기 하나뿐이고, 작은 단추의 자리에는 결과의 한마디가 선다.
            bool isOnline = ready.Next == ResultNext.Leave || ready.Next == ResultNext.Room || IsVote(ready.Next);
            bool hasNote = ready.Note != ResultNote.None;
            bool isWon = ready.Next == ResultNext.Advance || ready.Next == ResultNext.Ending || (ready.Next == ResultNext.Leave && !hasNote);
            _isOnline = isOnline;
            _titleButton.gameObject.SetActive(!isWon && !isOnline);
            _quitButton.gameObject.SetActive(false);
            ShowNote(ready.Note, false);
            var leave = (RectTransform)_titleButton.transform;
            leave.anchoredPosition = new Vector2(ready.OffersGentle ? _asideX : 0f, leave.anchoredPosition.y);
            _leaveLabel.SetEntry(_leaveKeys[(int)ready.Mode]);
            if (IsVote(ready.Next)) ShowRoomButtons(ready.Next, ready.Note, false, false);
            _restFold = isWon ? _fold : _open;
            _newsPlace.anchoredPosition = new Vector2(0f, _restFold);
            _news.Show(ready.News);
            _isSeries = ready.IsSeries;
            _isSeriesOver = ready.RoomGame > 0 && ready.IsSeriesOver;
            if (!ready.IsSeries) return;
            if (ready.RoomGame == 0) SeriesText.Write(_series, _seriesKey, ready.OurWins, ready.TheirWins);
            else if (!ready.IsSeriesOver) SeriesText.Write(_series, _roomSeriesKey, ready.OurWins, ready.TheirWins, ready.RoomGame);
            else SeriesText.Write(_series, ready.OurWins > ready.TheirWins ? _seriesWonKey : _seriesLostKey, ready.OurWins, ready.TheirWins);
        }

        // 모두가 눌러야 열리는 큰 단추인가: 한 판 더, 시리즈의 다음 판, 세지 않은 판을 다시
        private static bool IsVote(ResultNext next)
        {
            return next == ResultNext.OnlineAgain || next == ResultNext.OnlineNext || next == ResultNext.OnlineRetry;
        }

        private void OnMatchEnded(MatchEnded message)
        {
            _result = message;
            _age = 0f;
            _sinceReveal = 0f;
            SetButtons(false);
            ShowOutcome();
            SetRevealed(false);
            FoldTo(_raceFold);
            _content.SetActive(true);
            _race.Begin(message);
        }

        private void OnRaceFinished()
        {
            SetRevealed(true);
            ShowDifference(_result);
            _bus.Publish(new ResultRevealed());
        }

        private void ShowOutcome()
        {
            GameObject lose = _result.PlayerWon ? null : LoseFor(_result);
            _win.SetActive(_result.PlayerWon);
            _loseClose.SetActive(lose == _loseClose);
            _lose.SetActive(lose == _lose);
            _loseFar.SetActive(lose == _loseFar);
        }

        // 두 기록이 다 달린 뒤에 나오는 것들
        private void SetRevealed(bool isRevealed)
        {
            _isRevealed = isRevealed;
            bool hasLine = isRevealed && !_isSeries;
            foreach (GameObject note in _notes) note.SetActive(hasLine && !_hasQuote);
            _quote.gameObject.SetActive(hasLine && _hasQuote);
            _difference.gameObject.SetActive(isRevealed);
            _series.gameObject.SetActive(isRevealed && _isSeries);
            _seriesOverPlate.SetActive(isRevealed && _isSeries && _isSeriesOver);
            _newsPlace.gameObject.SetActive(isRevealed);
        }

        private void OnRematchButtonClicked()
        {
            _bus.Publish(new RematchRequested());
        }

        private void OnGentleButtonClicked()
        {
            _bus.Publish(new GentleRematchRequested());
        }

        private void OnTitleButtonClicked()
        {
            _bus.Publish(new LeaveMatchRequested());
        }

        // 결과의 한마디는 작은 단추의 자리에 선다. 그 자리에 단추가 서면 (isHung) 카드의 아래에 매달린다.
        private void ShowNote(ResultNote note, bool isHung)
        {
            bool hasNote = note != ResultNote.None;
            _onlineNote.gameObject.SetActive(hasNote && !isHung);
            _hungNote.SetActive(hasNote && isHung);
            if (!hasNote) return;
            if (isHung) _hungNoteLabel.SetEntry(_onlineNoteKeys[(int)note]);
            else _onlineNote.SetEntry(_onlineNoteKeys[(int)note]);
        }

        private void OnQuitButtonClicked()
        {
            _bus.Publish(new QuitRoomRequested());
        }

        // 결과를 보는 사이 방의 사정이 바뀌었다. 카드의 접힘은 그대로다: 방에서 한 경기의 카드는 늘 두 줄이다 (작은 단추 둘이나 한마디).
        private void OnRoomResultChanged(RoomResultChanged changed)
        {
            ShowRoomButtons(changed.Next, changed.Note, changed.IsWaiting, changed.IsFriendWaiting);
        }

        // 한 판 더를 할 수 있으면 큰 단추가 그것이고 작은 단추 둘이 방으로와 나가기다. 못 하면 큰 단추가 갈 곳 (방으로, 나가기) 이고 까닭의 한마디가 선다.
        private void ShowRoomButtons(ResultNext next, ResultNote note, bool isWaiting, bool isFriendWaiting)
        {
            bool canAgain = IsVote(next);
            string friendKey = next == ResultNext.OnlineNext ? _friendNextKey : (next == ResultNext.OnlineRetry ? _friendRetryKey : _friendWaitingKey);
            _rematchLabel.SetEntry(isWaiting && canAgain ? _waitingKey : (isFriendWaiting && canAgain ? friendKey : _nextKeys[(int)next]));
            _gentleButton.gameObject.SetActive(false);
            _titleButton.gameObject.SetActive(canAgain);
            _quitButton.gameObject.SetActive(canAgain);
            ShowNote(note, canAgain);
            var leave = (RectTransform)_titleButton.transform;
            leave.anchoredPosition = new Vector2(_asideX, leave.anchoredPosition.y);
            _leaveLabel.SetEntry(_toRoomKey);
        }
    }
}
