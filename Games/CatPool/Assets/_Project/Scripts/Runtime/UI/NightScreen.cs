using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.CatPool.View;
using CatGames.Core;
using CatGames.Core.Save;

namespace CatGames.CatPool.UI
{
    /// <summary>
    /// 하룻밤의 길 (허브 §10): 처음 켜면 고양이가 창으로 들어와 첫 한 수를 치고, 그다음은 벽시계 → 수업 → 판 → 결과 → 벽시계를 돌아 7시의 엔딩에 닿는다. 벽시계에서 한 수의 목록으로 들어갔다 나올 수 있다.
    /// 둘이서 치는 판 (§10.3) 은 이 길의 옆이다: 같은 시계에서 골라 치고 시계로 돌아올 뿐, 밤의 어느 것도 바꾸지 않는다.
    /// 어느 화면이 설지만 정한다. 규칙과 저장은 GameTable 과 Progress 가 한다. 하던 판이 저장돼 있으면 시계를 거치지 않고 바로 잇는다.
    /// </summary>
    public sealed class NightScreen : MonoBehaviour
    {
        private const float AfterEnd = 1.3f;
        private const float AfterSolved = 1.1f;

        [SerializeField] private GameTable _table;
        [SerializeField] private BoardLines _board;
        [SerializeField] private ClockPanel _clock;
        [SerializeField] private ShelfPanel _shelf;
        [SerializeField] private ResultBar _result;
        [SerializeField] private SolvedBar _solved;
        [SerializeField] private EndingPanel _ending;
        [SerializeField] private Button _menu;
        [SerializeField] private Button _skipLesson;

        private readonly MatchTale _tale = new MatchTale();
        private NightBook _night;
        private MatchBook _match;
        private DuoBook _duo;
        private OneShotBook _lessons;
        private FirstTips _tips;
        private SaveSystem _saves;
        private SessionNotes _notes;
        private Step _step;
        private float _untilNext = float.PositiveInfinity;
        private int _hour;
        private bool _isHard;

        // 풀고 나서 이을 문제. 오늘의 한 수에는 다음이 없다.
        private OneShotAsset _next;
        private bool _isToday;

        // 수업이 끝나면 판이 아니라 시계로 간다 (첫 실행)
        private bool _isFirstRun;

        // 지금 판이나 방금 떠난 판이 둘이서 친 것이다
        private bool _isDuo;

        private enum Step
        {
            Clock,
            Arrival,
            Lesson,
            Match,
            Shelf,
            OneShot,
            Ending,
            Credits,
        }

        /// <summary>내가 정할 것 없이 저절로 흐르는 중인가 (장면, 이긴 뒤의 잠깐, 도는 바늘).</summary>
        internal bool IsBusy => _step == Step.Arrival || _step == Step.Ending || !float.IsPositiveInfinity(_untilNext) || _clock.IsMoving;

        private void Awake()
        {
            // 이 화면이 GameScreen 보다 먼저 깨어날 수도 있다
            GameServices.EnsureRegistered();
            _night = Services.Get<NightBook>();
            _match = Services.Get<MatchBook>();
            _duo = Services.Get<DuoBook>();
            _lessons = Services.Get<OneShotBook>();
            _tips = Services.Get<FirstTips>();
            _saves = Services.Get<SaveSystem>();
            _notes = Services.Get<SessionNotes>();
        }

        // 당구대가 깨어난 뒤에 시작한다
        private void Start()
        {
            if (FirstRun.IsPending) Arrive();
            else if (_duo.IsOpen) ResumeDuo();
            else if (_match.HasMatch) Resume();
            else ShowClock();
        }

        private void OnEnable()
        {
            _table.Happened += OnHappened;
            _menu.onClick.AddListener(OnMenuClicked);
            _skipLesson.onClick.AddListener(PassLesson);
            _clock.Played += StartHour;
            _clock.Resumed += Resume;
            _clock.DuoPlayed += StartDuo;
            _clock.DuoResumed += ResumeDuo;
            _clock.Skipped += Skip;
            _clock.EndingAsked += PlayEnding;
            _clock.ShelfAsked += ShowShelf;
            _shelf.Picked += StartProblem;
            _shelf.TodayPicked += StartDay;
            _shelf.Left += BackToClock;
            _result.Moved += MoveOn;
            _result.Repeated += PlayAgain;
            _result.Skipped += Skip;
            _result.ClockAsked += BackToClock;
            _ending.Finished += BackToClock;
            _solved.NextAsked += StartNextProblem;
            _solved.ListAsked += ShowShelf;
        }

        private void OnDisable()
        {
            _table.Happened -= OnHappened;
            _menu.onClick.RemoveListener(OnMenuClicked);
            _skipLesson.onClick.RemoveListener(PassLesson);
            _clock.Played -= StartHour;
            _clock.Resumed -= Resume;
            _clock.DuoPlayed -= StartDuo;
            _clock.DuoResumed -= ResumeDuo;
            _clock.Skipped -= Skip;
            _clock.EndingAsked -= PlayEnding;
            _clock.ShelfAsked -= ShowShelf;
            _shelf.Picked -= StartProblem;
            _shelf.TodayPicked -= StartDay;
            _shelf.Left -= BackToClock;
            _result.Moved -= MoveOn;
            _result.Repeated -= PlayAgain;
            _result.Skipped -= Skip;
            _result.ClockAsked -= BackToClock;
            _ending.Finished -= BackToClock;
            _solved.NextAsked -= StartNextProblem;
            _solved.ListAsked -= ShowShelf;
        }

        private void Update()
        {
            if (_table.IsSceneOver)
            {
                if (_step == Step.Arrival) FinishArrival();
                else if (_step == Step.Ending) FinishEnding();
            }

            _untilNext -= Time.deltaTime;
            if (_untilNext > 0f) return;
            _untilNext = float.PositiveInfinity;
            if (_step == Step.Lesson) FinishLesson();
            else if (_step == Step.OneShot && _isToday) ShowShelf();
            else if (_step == Step.OneShot) OfferNext();
            else if (_step == Step.Match) ShowResult();
        }

        /// <summary>수업을 거치지 않고 그 시각의 판을 새로 연다. 하던 판은 접는다. 없는 시각이면 false 다.</summary>
        internal bool Open(int hour, ulong seed, bool isHard = false)
        {
            if (!_table.Night.TryGet(hour, out _)) return false;
            OpenMatch(hour, isHard, seed);
            return true;
        }

        /// <summary>그 시각의 당구대에서 둘이서 치는 판을 새로 연다. 하던 밤 판은 그대로 있다. 없는 시각이면 false 다.</summary>
        internal bool OpenDuo(int hour, ulong seed)
        {
            if (!_table.Night.TryGet(hour, out _)) return false;
            Clear(Step.Match);
            _isDuo = true;
            _hour = hour;
            _isHard = false;
            _board.BeginMatch(GameText.Find(GameText.TipFillSlots), false, NightHours.None);
            return _table.OpenDuo(hour, seed);
        }

        private void StartDuo(int hour) => OpenDuo(hour, NewSeed());

        private void ResumeDuo()
        {
            _hour = _duo.Hour;
            _isHard = false;
            Clear(Step.Match);
            _isDuo = true;
            _board.BeginMatch(GameText.Find(GameText.TipFillSlots), false, NightHours.None);
            if (!_table.TryResumeDuo()) ShowClock();
        }

        private void PlayAgain()
        {
            if (_isDuo) OpenDuo(_hour, NewSeed());
            else OpenMatch(_hour, _isHard, NewSeed());
        }

        private static ulong NewSeed() => (ulong)DateTime.UtcNow.Ticks;

        private void Clear(Step step)
        {
            _step = step;
            _untilNext = float.PositiveInfinity;
            _board.Clear();
            _clock.Close();
            _shelf.Close();
            _result.Hide();
            _solved.Hide();
            _ending.Close();
            _skipLesson.gameObject.SetActive(false);
            _menu.gameObject.SetActive(step == Step.Match || step == Step.Lesson || step == Step.OneShot);
        }

        /// <param name="from">방금 지나온 시각. 바늘이 거기서부터 돈다.</param>
        private void ShowClock(int from = NightHours.None)
        {
            _table.Close();
            Clear(Step.Clock);
            _isFirstRun = false;
            bool isDuo = _isDuo;
            _isDuo = false;
            _clock.Open(from, isDuo);
        }

        private void BackToClock() => ShowClock();

        private void OnMenuClicked()
        {
            if (_step == Step.OneShot) ShowShelf();
            else ShowClock();
        }

        private void ShowShelf()
        {
            _table.Close();
            Clear(Step.Shelf);
            _shelf.Open();
        }

        private void StartProblem(OneShotAsset problem)
        {
            Clear(Step.OneShot);
            _isToday = false;
            _board.Write(GameText.Find(problem.LineKey));
            _table.Pose(problem);
        }

        private void StartNextProblem() => StartProblem(_next);

        private void OfferNext()
        {
            _next = ShelfPath.FindNext(_table.Shelf, _table.Play.Problem.Number, _night, _lessons);
            _solved.Show(_next != null);
        }

        private void StartDay(int day)
        {
            Clear(Step.OneShot);
            _isToday = true;
            _board.Write(GameText.Find(_shelf.LineOf(OneShotDays.KindOf(OneShotDays.IndexOf(day)))));
            _table.PoseDay(day);
        }

        private void Arrive()
        {
            Clear(Step.Arrival);
            _table.PlayArrival();
        }

        private void FinishArrival()
        {
            _tips.Tell(FirstTip.CameIn);
            _saves.Save();
            _isFirstRun = true;
            StartLesson(NightHours.First, false);
        }

        // 시계에서 골랐다: 하던 판을 접고, 아직 안 푼 수업이 있으면 그것부터
        private void StartHour(int hour, bool isHard)
        {
            if (_match.IsUnfinished) _table.Fold();
            if (isHard || !NeedsLesson(hour)) OpenMatch(hour, isHard, NewSeed());
            else StartLesson(hour, isHard);
        }

        private bool NeedsLesson(int hour)
        {
            return _table.Night.TryGetLesson(hour, out OneShotAsset lesson) && !_notes.PassedLessons.Contains(hour) && !_lessons.MarkOf(lesson.ToOneShot().Number).IsSolved;
        }

        private void StartLesson(int hour, bool isHard)
        {
            Clear(Step.Lesson);
            _hour = hour;
            _isHard = isHard;
            if (_table.Night.TryGetLesson(hour, out OneShotAsset lesson)) _board.Write(GameText.Find(lesson.LineKey));
            _table.Pose(hour);
            OfferPass();
        }

        private void PassLesson()
        {
            _notes.PassedLessons.Add(_hour);
            FinishLesson();
        }

        private void FinishLesson()
        {
            if (_isFirstRun) ShowClock();
            else OpenMatch(_hour, _isHard, NewSeed());
        }

        // 귀띔이 나올 만큼 못 풀었으면 넘길 수도 있다
        private void OfferPass()
        {
            _skipLesson.gameObject.SetActive(_lessons.MarkOf(_table.Play.Problem.Number).Tries >= LessonView.TriesToSeat);
        }

        private void OpenMatch(int hour, bool isHard, ulong seed)
        {
            _table.Night.TryGet(hour, out RivalAsset rival);
            Clear(Step.Match);
            _isDuo = false;
            _hour = hour;
            _isHard = isHard;
            _tale.Begin(true);
            _board.BeginMatch(LineOf(rival, isHard), _night.FirstOf(hour, isHard) == MatchPlay.Rival, isHard ? NightHours.None : hour);
            _table.Open(hour, seed, isHard);
            _board.PointAtSlots();
        }

        /// <summary>저장된 판을 잇는다. 되살릴 수 없으면 시계가 그렇다고 말한다.</summary>
        private void Resume()
        {
            MatchState state = _match.State;
            _hour = _match.Hour;
            _isHard = _match.IsHard;
            Clear(Step.Match);
            _isDuo = false;
            _tale.Begin(false);

            // 되살린 판에서도 상대가 먼저 치는 까닭은 첫 샷까지 서 있다
            if (_table.Night.TryGet(_hour, out RivalAsset rival)) _board.BeginMatch(LineOf(rival, _isHard), state.ShotCount == 0 && state.Shooter == MatchPlay.Rival, _isHard ? NightHours.None : _hour);
            if (!_table.TryResume()) ShowClock();
            else if (state.ShotCount == 0 && state.Shooter == MatchPlay.Me) _board.PointAtSlots();
        }

        private static string LineOf(RivalAsset rival, bool isHard)
        {
            return GameText.Find(isHard ? GameText.ClockHardLine : rival.LineKey);
        }

        private void ShowResult()
        {
            MatchPlay play = _table.Play;
            _menu.gameObject.SetActive(false);
            if (_isDuo)
            {
                _board.Write(GameText.Find(GameText.DuoAfter));
                _result.ShowDuo(play.Match.Winner, play.ScoreOf(MatchPlay.Me), play.ScoreOf(MatchPlay.Rival));
                return;
            }

            bool isWon = play.Match.Winner == MatchPlay.Me;
            if (_table.Night.TryGet(_hour, out RivalAsset rival)) _board.Write(GameText.Find(_tale.Choose(play, rival.ToRival().Cat, _isHard)));
            _result.Show(isWon, play.ScoreOf(MatchPlay.Me), play.ScoreOf(MatchPlay.Rival), _match.HasMoved, !_isHard && _night.CanSkip && _night.Now == _hour);
        }

        private void Skip()
        {
            int from = _night.Now;
            if (!_night.Skip()) return;
            _saves.Save();
            Leave(from);
        }

        private void MoveOn()
        {
            Leave(_hour);
        }

        // 6시를 지났으면 시계가 7시를 가리키는 엔딩이다. 이어서 진 사람도 같은 엔딩을 본다.
        private void Leave(int from)
        {
            if (_night.Now == NightHours.None && !_night.IsEndingSeen) PlayEnding();
            else ShowClock(from);
        }

        private void PlayEnding()
        {
            IReadOnlyList<Footprint> prints = _night.Prints;
            Clear(Step.Ending);
            _table.PlayEnding(prints);
            _ending.Open();
        }

        private void FinishEnding()
        {
            _step = Step.Credits;
            _night.SeeEnding();
            _saves.Save();
            _ending.ShowCredits();
        }

        private void OnHappened(PlayMoment moment)
        {
            if (_step == Step.Match && !_isDuo) _tale.Note(_table.Play, moment);
            switch (moment.Kind)
            {
                case PlayMomentKind.Won:
                    _untilNext = AfterEnd;
                    break;
                case PlayMomentKind.Solved:
                    _board.Write(GameText.Find(GameText.LessonSolved));
                    _skipLesson.gameObject.SetActive(false);
                    _untilNext = AfterSolved;
                    break;
                case PlayMomentKind.Unsolved:
                    if (_step == Step.Lesson) OfferPass();
                    break;
            }
        }
    }
}
