using System;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.Cats;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Progress;
using CatGames.Core;
using TMPro;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 오늘의 골목 (허브 §11.2): 그날의 판, 그날의 가장 좋은 결과, 28일의 달력. 며칠 이었는지는 세지 않는다.
    /// 보이는 판이 치르는 판이다: 시작할 때 화면의 날을 넘긴다. 켜 둔 채 날이 바뀌면 앱으로 돌아올 때 새 날로 바꾼다.
    /// </summary>
    public sealed class DailyPage : MonoBehaviour
    {
        [SerializeField] private MatchMenuAsset _menu;

        [Header("Match of the day")]
        [SerializeField] private LocalizeStringEvent _map;
        [SerializeField] private TMP_Text _courseNumber;
        [SerializeField] private LocalizeStringEvent _mutator;
        [SerializeField] private LocalizeStringEvent _mutatorNote;
        [SerializeField] private Image _partner;
        [SerializeField] private Image _enemyRunner;
        [SerializeField] private Image _enemyMate;
        [SerializeField] private GameObject _runFirst;
        [SerializeField] private GameObject _blockFirst;

        [Header("Best of the day and the calendar")]
        [SerializeField] private GameObject _noResult;
        [SerializeField] private LocalizeStringEvent _result;

        // 마지막 칸이 오늘이다
        [SerializeField] private CalendarCell[] _cells = Array.Empty<CalendarCell>();

        [Header("Keys")]
        [SerializeField] private string _mapPrefix;
        [SerializeField] private string _mutatorPrefix;
        [SerializeField] private string _mutatorNotePrefix;
        [SerializeField] private string _noMutator;
        [SerializeField] private string _wonSeconds;
        [SerializeField] private string _wonPercent;
        [SerializeField] private string _lostSeconds;
        [SerializeField] private string _lostPercent;

        [Header("Buttons")]
        [SerializeField] private Button _startButton;
        [SerializeField] private Button _backButton;

        private ITodaySource _calendar;
        private DailyDiary _diary;

        public event Action<CalendarDay> StartRequested;
        public event Action Closed;

        /// <summary>화면에 보이는 날.</summary>
        public CalendarDay Day { get; private set; }

        private void Awake()
        {
            _calendar = Services.Get<ITodaySource>();
            _diary = Services.Get<DailyDiary>();
        }

        private void OnEnable()
        {
            _startButton.onClick.AddListener(OnStartButtonClicked);
            _backButton.onClick.AddListener(OnBackButtonClicked);
            Show(_calendar.Today);
        }

        private void OnDisable()
        {
            _startButton.onClick.RemoveListener(OnStartButtonClicked);
            _backButton.onClick.RemoveListener(OnBackButtonClicked);
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (!isPaused) Refresh();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus) Refresh();
        }

        /// <summary>그사이 날이 바뀌었으면 새 날을 보인다.</summary>
        public void Refresh()
        {
            if (_calendar == null || !isActiveAndEnabled) return;
            CalendarDay today = _calendar.Today;
            if (!today.Equals(Day)) Show(today);
        }

        private void Show(CalendarDay day)
        {
            Day = day;
            MatchPlan plan = MatchPlan.ForDay(_menu, day);
            LineText.Write(_map, _mapPrefix + plan.Course.Map);
            _courseNumber.text = NumberText.Whole(_menu.NumberInMap(plan.Course));
            bool hasMutator = plan.Mutator != null;
            LineText.Write(_mutator, hasMutator ? _mutatorPrefix + plan.Mutator.MutatorName : _noMutator);
            _mutatorNote.gameObject.SetActive(hasMutator);
            if (hasMutator) LineText.Write(_mutatorNote, _mutatorNotePrefix + plan.Mutator.MutatorName);
            _partner.sprite = FaceOf(plan.Partner);
            _enemyRunner.sprite = FaceOf(plan.EnemyRunner);
            _enemyMate.sprite = FaceOf(plan.EnemyMate);
            _runFirst.SetActive(plan.PlayerRunsFirst);
            _blockFirst.SetActive(!plan.PlayerRunsFirst);
            ShowResult(day);
            for (int i = 0; i < _cells.Length; i++)
            {
                CalendarDay each = day.AddDays(i - (_cells.Length - 1));
                bool isTried = _diary.TryGet(each, out DailyResult result);
                _cells[i].Show(each, i == _cells.Length - 1, isTried, isTried && result.IsWon);
            }
        }

        private void ShowResult(CalendarDay day)
        {
            bool hasResult = _diary.TryGet(day, out DailyResult result);
            _noResult.SetActive(!hasResult);
            _result.gameObject.SetActive(hasResult);
            if (!hasResult) return;
            if (result.Ticks > 0) LineText.Write(_result, result.IsWon ? _wonSeconds : _lostSeconds, LineText.Seconds(result.Ticks));
            else LineText.Write(_result, result.IsWon ? _wonPercent : _lostPercent, NumberText.Whole(result.Reach / HoldRecord.ReachPerPercent));
        }

        private static Sprite FaceOf(PersonaAsset cat)
        {
            return cat.Look.Poses.GetSprite(CatPose.Stand);
        }

        private void OnStartButtonClicked()
        {
            StartRequested?.Invoke(Day);
        }

        private void OnBackButtonClicked()
        {
            Closed?.Invoke();
        }
    }
}
