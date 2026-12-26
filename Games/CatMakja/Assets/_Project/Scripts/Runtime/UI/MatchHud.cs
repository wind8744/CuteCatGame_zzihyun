using UnityEngine;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.Core;
using CatGames.Core.Events;
using TMPro;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 경기 중의 화면 (허브 §6.3): 내 역할, 시계, 두 팀의 기록, 진행 막대, 일시정지, 가운데의 역할 알림과 출발 신호.
    /// EventBus 의 MatchFrame 만 읽는다. 경기 중에 켜고 끄는 것은 CanvasGroup 의 투명도다: 오브젝트를 켜면 현지화가 표를 다시 읽어 할당한다.
    /// 쉬는 턴 (M2 S7b, MatchFrame.IsResting: 같은 편의 다른 사람이 달린다) 에는 역할 딱지와 훑기의 알림이 "응원" 이 되고,
    /// 달리는 동안 화면 아래에 다음에 언제 뛰는지의 한 줄이 선다 (조작의 그림은 MatchControls 가 감춘다).
    /// </summary>
    public sealed class MatchHud : MonoBehaviour
    {
        private const int Unset = -1;

        // 연습에는 없는 것들: 시계, 기록, 전후반, 진행 막대
        [SerializeField] private CanvasGroup[] _matchOnly;

        // HUD 의 캔버스 전체 (조작도 함께): 시작 전의 기다림 동안 감춘다
        [SerializeField] private CanvasGroup _whole;

        [Header("Top")]
        [SerializeField] private CanvasGroup _runBadge;
        [SerializeField] private CanvasGroup _blockBadge;
        [SerializeField] private CanvasGroup _restBadge;
        [SerializeField] private CanvasGroup _firstHalf;
        [SerializeField] private CanvasGroup _secondHalf;
        [SerializeField] private TMP_Text _clockSeconds;
        [SerializeField] private TMP_Text _clockHundredths;
        [SerializeField] private Transform _clock;
        [SerializeField] private ScoreLabel _ours;
        [SerializeField] private ScoreLabel _theirs;
        [SerializeField] private Button _pauseButton;

        [Header("Progress")]
        [SerializeField] private RectTransform _bar;
        [SerializeField] private RectTransform _fill;
        [SerializeField] private RectTransform _runnerMark;
        [SerializeField] private RectTransform _ghostMark;
        [SerializeField] private CanvasGroup _ghostGroup;

        // 후반에 넘어야 할(지켜야 할) 거리의 선
        [SerializeField] private RectTransform _recordLine;
        [SerializeField] private CanvasGroup _recordGroup;

        // 막는 둘의 표식: 우리 색과 상대 색이 한 쌍씩
        [SerializeField] private RectTransform[] _allyMarks;
        [SerializeField] private RectTransform[] _enemyMarks;
        [SerializeField] private CanvasGroup _allyMarkGroup;
        [SerializeField] private CanvasGroup _enemyMarkGroup;

        [Header("Middle")]
        [SerializeField] private CanvasGroup _runBanner;
        [SerializeField] private CanvasGroup _blockBanner;
        [SerializeField] private CanvasGroup _restBanner;

        // 쉬는 턴에 달리는 동안 서는 한 줄 셋 (겹쳐 두고 하나만 보인다): 다음 턴에 막는다, 다음 판에 달린다, 이 턴이 마지막이다
        [SerializeField] private CanvasGroup _restThenBlock;
        [SerializeField] private CanvasGroup _restThenRun;
        [SerializeField] private CanvasGroup _restLast;
        [SerializeField] private CanvasGroup _ready;
        [SerializeField] private CanvasGroup _go;
        [SerializeField] private CanvasGroup _recordBroken;
        [SerializeField] private CanvasGroup _recordHeld;
        [SerializeField] private CanvasGroup _recordTied;
        [SerializeField] private CanvasGroup _count;
        [SerializeField] private TMP_Text _countText;

        [Header("Feel")]
        [SerializeField] private Color _clockColor = Color.black;
        [SerializeField] private Color _rushColor = Color.red;
        [SerializeField] private float _rushPulse = 0.12f;
        [SerializeField] private float _goSeconds = 0.6f;
        [SerializeField] private float _popSeconds = 0.18f;
        [SerializeField] private float _popFrom = 0.6f;
        [SerializeField] private int _countFrom = 3;
        [SerializeField] private float _lineFlashSeconds = 0.5f;
        [SerializeField] private float _lineFlashScale = 0.7f;

        private EventBus _bus;
        private int _shownHundredths = Unset;
        private int _shownCount = Unset;
        private float _countAge;
        private bool _wasRush;

        // 이 판으로 시리즈가 끝날 수 있는가 (한 판짜리이거나 누가 한 판만 더 이기면 된다): 후반을 쉬는 사람에게 다음 판을 약속하지 않는다
        private bool _mayEndSeries = true;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<MatchFrame>(OnMatchFrame);
            _bus.Subscribe<MatchHeld>(OnMatchHeld);
            _bus.Subscribe<MatchBegan>(OnMatchBegan);
            _bus.Subscribe<LineupReady>(OnLineupReady);
            _pauseButton.onClick.AddListener(OnPauseButtonClicked);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<MatchFrame>(OnMatchFrame);
            _bus.Unsubscribe<MatchHeld>(OnMatchHeld);
            _bus.Unsubscribe<MatchBegan>(OnMatchBegan);
            _bus.Unsubscribe<LineupReady>(OnLineupReady);
            _pauseButton.onClick.RemoveListener(OnPauseButtonClicked);
        }

        // 방에서 온 경기가 다른 기기를 기다린다: 아직 시작하지 않은 경기의 HUD (빈 점수판, 멈춤 단추, 조작) 를 통째로 감춘다. 시작하면 돌아온다.
        private void OnMatchHeld(MatchHeld held)
        {
            ShowWhole(false);
        }

        private void OnMatchBegan(MatchBegan message)
        {
            ShowWhole(true);
        }

        private void OnLineupReady(LineupReady lineup)
        {
            // 다음 판이 꼭 있는가: 이 판으로 시리즈가 끝날 수 있으면 (누가 한 판만 더 이기면 된다) 다음 판을 약속하지 않는다
            int need = (lineup.RoomGames / 2) + 1;
            _mayEndSeries = Mathf.Max(lineup.OurWins, lineup.TheirWins) + 1 >= need;
        }

        private void ShowWhole(bool isShown)
        {
            _whole.alpha = isShown ? 1f : 0f;
            _whole.blocksRaycasts = isShown;
        }

        private void OnMatchFrame(MatchFrame frame)
        {
            // 결과 카드에서는 두 기록이 다시 달린다: 그 뒤에 끝난 숫자가 먼저 보이면 안 된다.
            // 대진 카드에서는 아직 0 인 숫자가 카드 위의 규칙 띠 밑에 깔린다.
            bool isPlaying = frame.Stage != MatchStage.Lineup && frame.Stage != MatchStage.Replay && frame.Stage != MatchStage.Result;
            for (int i = 0; i < _matchOnly.Length; i++) Show(_matchOnly[i], !frame.IsPractice && isPlaying);
            Show(_runBadge, frame.PlayerRuns && !frame.IsResting && !frame.IsPractice);
            Show(_blockBadge, !frame.PlayerRuns && !frame.IsPractice);
            Show(_restBadge, frame.IsResting);
            bool isRestTurn = frame.IsResting && (frame.Stage == MatchStage.Prep || frame.Stage == MatchStage.Run);
            Show(_restThenBlock, isRestTurn && frame.Half == 0);
            Show(_restThenRun, isRestTurn && frame.Half != 0 && !_mayEndSeries);
            Show(_restLast, isRestTurn && frame.Half != 0 && _mayEndSeries);
            Show(_firstHalf, frame.Half == 0);
            Show(_secondHalf, frame.Half == 1);
            bool isFinal = frame.Verdict != RecordVerdict.None;
            _ours.Show(frame.Ours, frame.Theirs, isFinal);
            _theirs.Show(frame.Theirs, frame.Ours, isFinal);
            ShowClock(frame);
            ShowProgress(frame);
            ShowMiddle(frame);
        }

        private void ShowClock(in MatchFrame frame)
        {
            int hundredths = NumberText.ToHundredths(frame.ClockSeconds);
            if (hundredths != _shownHundredths)
            {
                _shownHundredths = hundredths;
                _clockSeconds.text = NumberText.Whole(hundredths / NumberText.PerSecond);
                _clockHundredths.text = NumberText.Hundredths(hundredths);
            }

            if (frame.IsRush != _wasRush)
            {
                _wasRush = frame.IsRush;
                Color color = frame.IsRush ? _rushColor : _clockColor;
                _clockSeconds.color = color;
                _clockHundredths.color = color;
            }

            // 막판에는 1 초마다 한 번 뛴다
            float beat = frame.IsRush ? frame.SecondsLeft - Mathf.Floor(frame.SecondsLeft) : 0f;
            _clock.localScale = Vector3.one * (1f + _rushPulse * beat * beat * beat);
        }

        private void ShowProgress(in MatchFrame frame)
        {
            float height = _bar.rect.height;
            Place(_runnerMark, frame.RunnerPlace, height);
            _fill.sizeDelta = new Vector2(_fill.sizeDelta.x, Mathf.Max(_fill.sizeDelta.x, frame.Progress * height));
            Show(_ghostGroup, frame.HasGhost);
            Place(_ghostMark, frame.GhostPlace, height);

            // 승패가 난 순간 선이 커졌다 돌아온다: 무엇이 경기를 끝냈는지 막대에서도 보인다
            Show(_recordGroup, frame.HasRecordPlace);
            Place(_recordLine, frame.RecordPlace, height);
            float flash = frame.Verdict != RecordVerdict.None && frame.Stage == MatchStage.MatchEnd ? Mathf.Clamp01(1f - frame.StageTime / _lineFlashSeconds) : 0f;
            _recordLine.localScale = Vector3.one * (1f + _lineFlashScale * flash);

            // 내가 달리면 막는 둘은 상대고, 내가 막으면 우리다
            Show(_enemyMarkGroup, frame.PlayerRuns);
            Show(_allyMarkGroup, !frame.PlayerRuns);
            RectTransform[] marks = frame.PlayerRuns ? _enemyMarks : _allyMarks;
            Place(marks[0], frame.BlockerPlaceA, height);
            Place(marks[1], frame.BlockerPlaceB, height);
        }

        private void ShowMiddle(in MatchFrame frame)
        {
            bool isResuming = frame.ResumeSecondsLeft > 0f;
            bool isSweeping = frame.Stage == MatchStage.Sweep;
            bool isPrep = frame.Stage == MatchStage.Prep && !isResuming;
            bool isGo = frame.Stage == MatchStage.Run && frame.StageTime < _goSeconds && !isResuming && !frame.IsPractice;
            Pop(_runBanner, isSweeping && frame.PlayerRuns && !frame.IsResting, frame.StageTime);
            Pop(_restBanner, isSweeping && frame.IsResting, frame.StageTime);
            Pop(_blockBanner, isSweeping && !frame.PlayerRuns, frame.StageTime);
            Pop(_ready, isPrep, frame.StageTime);
            Pop(_go, isGo, frame.StageTime);

            bool isOver = frame.Stage == MatchStage.MatchEnd;
            Pop(_recordBroken, isOver && frame.Verdict == RecordVerdict.Broken, frame.StageTime);
            Pop(_recordHeld, isOver && frame.Verdict == RecordVerdict.Held, frame.StageTime);
            Pop(_recordTied, isOver && frame.Verdict == RecordVerdict.Tied, frame.StageTime);

            int count = isResuming ? Mathf.CeilToInt(frame.ResumeSecondsLeft / frame.ResumeSeconds * _countFrom) : 0;
            if (count != _shownCount)
            {
                _shownCount = count;
                _countAge = 0f;
                if (count > 0) _countText.text = NumberText.Whole(count);
            }

            _countAge += ScreenClock.Delta;
            Pop(_count, isResuming, _countAge);
        }

        private void Pop(CanvasGroup group, bool isShown, float age)
        {
            Show(group, isShown);
            if (isShown) group.transform.localScale = Vector3.one * Mathf.SmoothStep(_popFrom, 1f, age / _popSeconds);
        }

        private static void Show(CanvasGroup group, bool isShown)
        {
            float alpha = isShown ? 1f : 0f;
            if (group.alpha != alpha) group.alpha = alpha;
        }

        private static void Place(RectTransform mark, float place, float height)
        {
            mark.anchoredPosition = new Vector2(mark.anchoredPosition.x, place * height);
        }

        private void OnPauseButtonClicked()
        {
            _bus.Publish(new PauseRequested());
        }
    }
}
