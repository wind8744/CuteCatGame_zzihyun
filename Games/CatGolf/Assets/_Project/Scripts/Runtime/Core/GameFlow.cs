using System;
using System.Collections.Generic;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Progress;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Core
{
    /// <summary>
    /// 게임이 도는 차례 (허브 §9.1): 타이틀 → 이어 하기 홀 → 다음 홀 → 코스 사이의 그림 → 엔딩 → 타이틀. 저장된 진행을 보고 다음 단계를 정한다.
    /// 화면은 이것을 부르고 Step 이 가리키는 것을 보인다. 씬도 화면도 모른다. 홀 중간은 저장하지 않으므로 다시 켜면 그 홀의 처음이다.
    /// </summary>
    public sealed class GameFlow
    {
        private readonly CourseProgress _course;
        private readonly Rulebook _rules;
        private readonly GolfLedger _ledger;
        private readonly DayClock _clock;

        // 크레딧이 시작될 때 적은 엔딩의 소식. 타이틀로 갈 때 함께 간다.
        private HoleNews _endingNews;

        public GameFlow(CourseProgress course, Rulebook rules, GolfLedger ledger, DayClock clock)
        {
            _course = course ?? throw new ArgumentNullException(nameof(course));
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }

        /// <summary>지금 보일 것.</summary>
        public FlowStep Step { get; private set; } = FlowStep.Title;

        /// <summary>지금 할 홀. 코스 사이의 그림이면 그 뒤에 열릴 홀이다. 오늘의 홀에서는 쓰지 않는다 (DailyDay 가 정한다).</summary>
        public int HoleNumber { get; private set; } = HoleNumbers.First;

        /// <summary>오늘의 홀을 하고 있다.</summary>
        public bool IsDaily { get; private set; }

        /// <summary>오늘의 홀을 시작한 날. 자정을 넘겨도 나갈 때까지 그대로다: 기록은 시작한 날에 속한다.</summary>
        public int DailyDay { get; private set; }

        /// <summary>Step 이 Story 일 때의 그림.</summary>
        public StoryPage Story { get; private set; }

        /// <summary>타이틀에 이름을 보일 이어 하기 홀. 엔딩을 본 뒤에는 발바닥 도장이 빈 홀이다: 하던 홀이 비었으면 그 홀, 아니면 그다음으로 빈 홀. 다 채웠으면 하던 홀이다.</summary>
        public int ResumeHole
        {
            get
            {
                int last = _course.LastHole;
                int chased = IsEndingSeen ? FindWithoutTrick(last) : CourseProgress.NoHole;
                if (chased != CourseProgress.NoHole) return chased;
                return ShouldAdvance(last) ? last + 1 : Math.Max(last, HoleNumbers.First);
            }
        }

        /// <summary>오늘의 홀이 열렸는가 (거실을 마쳤다).</summary>
        public bool IsDailyOpen => ProgressRules.IsDailyOpen(_course.Marks);

        /// <summary>당겨서 톡 쳐 보았다. 다음 저장 때 함께 저장된다.</summary>
        public bool HasLearnedTap
        {
            get => _rules.HasLearnedTap;
            set => _rules.HasLearnedTap = value;
        }

        /// <summary>당겨서 덮쳐 쳐 보았다 (잡기는 세지 않는다).</summary>
        public bool HasLearnedPounce
        {
            get => _rules.HasLearnedPounce;
            set => _rules.HasLearnedPounce = value;
        }

        /// <summary>그 홀의 발바닥 도장(고양이의 한 수)을 받았다.</summary>
        public bool HasTrick(int number)
        {
            return _course.MarkOf(number).HasTrick;
        }

        /// <summary>그 홀의 카드와 일시정지 판이 보일 조문의 키. 마지막 조는 집사가 엔딩에서 쓰므로 그 전에는 아직 쓰지 않은 조문이다.</summary>
        public string RuleKeyOf(int number)
        {
            return number == HoleNumbers.Last && !IsEndingSeen ? GameText.BookUnwritten : GameText.Rule(number);
        }

        /// <summary>엔딩을 본 적이 있다: 규칙서에서 다시 볼 수 있다.</summary>
        public bool IsEndingSeen => _course.IsEndingSeen;

        /// <summary>오늘의 홀이나 엔딩을 막 끝내고 타이틀로 왔다. 타이틀이 한 번 읽고 지운다 (TakeArrival).</summary>
        public TitleArrival Arrival { get; private set; }

        /// <summary>저장을 읽을 때 생긴 일을 이미 말했다. 켠 뒤 한 번이면 되므로 저장하지 않는다.</summary>
        public bool IsLoadProblemTold { get; set; }

        private bool IsEndingDue => !_course.IsEndingSeen && ProgressRules.IsEveryHolePassed(_course.Marks);

        /// <summary>규칙서에서 그 홀을 고를 수 있는가.</summary>
        public bool IsOpen(int number)
        {
            return ProgressRules.IsOpen(_course.Marks, number);
        }

        /// <summary>타이틀의 톡: 마지막 홀에서 잇는다. 처음이면 첫 그림부터고, 다 하고 엔딩을 못 봤으면 엔딩이다.</summary>
        public void Continue()
        {
            int last = _course.LastHole;
            if (last == CourseProgress.NoHole) Tell(StoryPage.Start);
            else if (IsEndingDue) Step = FlowStep.Ending;
            else if (ResumeHole != last) Advance(ResumeHole);
            else Enter(last);
        }

        /// <summary>규칙서에서 고른 홀로 간다. 새 코스의 첫 홀이면 그 그림이 먼저다. 아직 안 열린 홀이면 false 이고 그대로다.</summary>
        public bool TryPick(int number)
        {
            if (!IsOpen(number)) return false;

            // 하던 홀이면 그림은 이미 보았다 (Continue 와 같다)
            if (number == _course.LastHole) Enter(number);
            else Advance(number);
            return true;
        }

        /// <summary>오늘의 홀로 간다. 아직 안 열렸으면 false 이고 그대로다.</summary>
        public bool TryStartDaily()
        {
            if (!IsDailyOpen) return false;
            Arrival = default;
            IsDaily = true;
            _clock.Refresh();
            DailyDay = _clock.Today;
            Step = FlowStep.Hole;
            return true;
        }

        /// <summary>엔딩을 다시 본다. 아직 못 봤으면 false 이고 그대로다.</summary>
        public bool TryReplayEnding()
        {
            if (!IsEndingSeen) return false;
            IsDaily = false;
            Step = FlowStep.Ending;
            return true;
        }

        /// <summary>타이틀에 어떻게 왔는지 꺼내고 지운다.</summary>
        public TitleArrival TakeArrival()
        {
            TitleArrival arrival = Arrival;
            Arrival = default;
            return arrival;
        }

        /// <summary>그 판의 strokes 번째 톡을 쳤다.</summary>
        public void CountTap(int strokes)
        {
            if (IsDaily) _ledger.CountDailyTap(DailyDay, strokes);
            else _ledger.CountTap(strokes);
        }

        /// <summary>공이 물에 빠졌다.</summary>
        public void CountSplash()
        {
            _ledger.CountSplash();
        }

        /// <summary>지금 홀을 넣었다. 적고 저장하고, 새로 얻은 것을 돌려준다. 단계는 Next 를 부를 때 바뀐다. 홀을 하는 중이 아니면 던진다: 떠난 판이 다음 홀의 기록이 되면 안 된다.</summary>
        public HoleNews Finish(in HoleResult result, string stamp, IReadOnlyList<StrokeRecord> records)
        {
            if (Step != FlowStep.Hole) throw new InvalidOperationException("홀을 하는 중이 아니다: " + Step);
            if (IsDaily) Arrival = TitleArrival.FromDaily(DailyDay);
            return IsDaily ? _ledger.FinishDaily(DailyDay, result) : _ledger.FinishHole(HoleNumber, result, stamp, records);
        }

        /// <summary>"이 홀은 나중에" 를 보일 때인가. 오늘의 홀에는 없다.</summary>
        public bool CanSkip(int strokes)
        {
            return !IsDaily && ProgressRules.CanSkip(strokes);
        }

        /// <summary>지금 홀을 넘어간다. 적고 저장하고, 새로 얻은 것을 돌려준다. 이어서 Next 를 부른다.</summary>
        public HoleNews Skip(int strokes)
        {
            if (!CanSkip(strokes)) throw new InvalidOperationException("아직 넘어갈 수 없다: " + strokes + "타");
            return _ledger.SkipHole(HoleNumber);
        }

        /// <summary>끝낸 홀의 다음으로 간다. 오늘의 홀과 마지막 홀 뒤는 타이틀이고, 엔딩을 아직 못 봤으면 엔딩이 먼저다.</summary>
        public void Next()
        {
            if (Step != FlowStep.Hole) return;
            if (IsDaily) GoToTitle();
            else if (!_course.MarkOf(HoleNumber).IsPassed) return;
            else if (HoleNumber < HoleNumbers.Last) Advance(HoleNumber + 1);
            else if (IsEndingDue) Step = FlowStep.Ending;
            else GoToTitle();
        }

        /// <summary>코스 사이의 그림을 다 보았다. 다음 홀로 간다.</summary>
        public void EndStory()
        {
            if (Step == FlowStep.Story) Enter(HoleNumber);
        }

        /// <summary>크레딧이 시작됐다: 마지막 장면을 보았다. 적고 저장한다. 크레딧을 넘기다 꺼도 엔딩과 골프공이 남는다.</summary>
        public void SeeEnding()
        {
            if (Step != FlowStep.Ending) throw new InvalidOperationException("엔딩이 아니다: " + Step);
            _endingNews ??= _ledger.FinishEnding();
        }

        /// <summary>엔딩을 다 보았다. 타이틀로 간다. 새로 얻은 것(골프공)을 돌려준다.</summary>
        public HoleNews EndEnding()
        {
            SeeEnding();
            HoleNews news = _endingNews;
            _endingNews = null;
            GoToTitle();
            Arrival = TitleArrival.FromEnding(news);
            return news;
        }

        /// <summary>하던 홀을 두고 타이틀로 간다.</summary>
        public void GoToTitle()
        {
            IsDaily = false;
            Step = FlowStep.Title;
        }

        /// <summary>잠긴 홀이라도 연다 (개발 도구와 테스트).</summary>
        internal void GoTo(int number)
        {
            Enter(number);
        }

        // 끝낸 홀의 다음이 아직이면 거기가 이을 자리다. 다음도 했으면 전에 한 홀을 다시 하던 것이라 그 홀에 머문다.
        private bool ShouldAdvance(int last)
        {
            return last != CourseProgress.NoHole && last < HoleNumbers.Last && _course.MarkOf(last).IsPassed && !_course.MarkOf(last + 1).IsPassed;
        }

        // 하던 홀부터 찾는다. 마지막 홀은 게임을 끝낸 자리라 하던 홀로 치지 않고 처음부터 찾는다. 다 찼으면 NoHole 이다.
        private int FindWithoutTrick(int last)
        {
            int from = last == CourseProgress.NoHole || last == HoleNumbers.Last ? HoleNumbers.First : last;
            for (int i = 0; i < ProgressRules.HoleCount; i++)
            {
                int number = HoleNumbers.Step(from, i);
                if (!HasTrick(number)) return number;
            }

            return CourseProgress.NoHole;
        }

        // 코스를 막 넘었으면 그림이 먼저다. 이미 해 본 홀로 가는 길이면 다시 보이지 않는다.
        private void Advance(int number)
        {
            if (ProgressRules.IsCourseEnd(number - 1) && !_course.MarkOf(number).IsPassed) Tell((StoryPage)HoleNumbers.CourseOf(number));
            else Enter(number);
        }

        private void Tell(StoryPage page)
        {
            IsDaily = false;
            Story = page;
            HoleNumber = HoleNumbers.First + (int)page * HoleNumbers.CourseLength;
            Step = FlowStep.Story;
        }

        private void Enter(int number)
        {
            _course.SetLastHole(number);
            Arrival = default;
            IsDaily = false;
            HoleNumber = number;
            Step = FlowStep.Hole;
        }
    }
}
