using System;
using System.Collections.Generic;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Sim;
using CatGames.Core.Save;

namespace CatGames.CatGolf.Progress
{
    /// <summary>
    /// 한 판의 결과를 저장 섹션들에 나눠 적고, 새로 얻은 것을 HoleNews 하나로 돌려준다. 홀을 끝낸 순간 한 번에 저장한다: 섹션끼리 어긋난 저장이 남지 않는다.
    /// </summary>
    public sealed class GolfLedger
    {
        private readonly SaveSystem _saves;
        private readonly CourseProgress _course;
        private readonly Rulebook _rules;
        private readonly GhostBook _ghosts;
        private readonly DailyDiary _diary;

        // 홀을 하는 동안 얻은 부칙. 다음 소식에 함께 싣는다.
        private readonly List<RuleExtra> _newExtras = new List<RuleExtra>();

        public GolfLedger(SaveSystem saves, CourseProgress course, Rulebook rules, GhostBook ghosts, DailyDiary diary)
        {
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _course = course ?? throw new ArgumentNullException(nameof(course));
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _ghosts = ghosts ?? throw new ArgumentNullException(nameof(ghosts));
            _diary = diary ?? throw new ArgumentNullException(nameof(diary));
        }

        /// <summary>그 판의 strokes 번째 톡을 쳤다.</summary>
        public void CountTap(int strokes)
        {
            if (strokes >= ProgressRules.SkipStrokes) AddExtra(RuleExtra.EighthStroke);
        }

        /// <summary>공이 물에 빠졌다.</summary>
        public void CountSplash()
        {
            AddExtra(RuleExtra.FirstSplash);
        }

        /// <summary>오늘의 홀의 strokes 번째 톡을 쳤다. 첫 톡이 판 하나다.</summary>
        public void CountDailyTap(int day, int strokes)
        {
            if (strokes == 1) _diary.CountTry(day);
            CountTap(strokes);
        }

        /// <summary>홀을 넣었다. 적고 저장한다.</summary>
        /// <param name="stamp">그 홀의 배치와 수치의 해시 (HoleAsset.Stamp).</param>
        /// <param name="records">그 판의 입력. 가장 좋은 판이면 어제의 나가 된다.</param>
        public HoleNews FinishHole(int number, in HoleResult result, string stamp, IReadOnlyList<StrokeRecord> records)
        {
            HoleMark before = _course.MarkOf(number);
            HoleMark after = before.With(result);
            _ghosts.Offer(number, stamp, records);
            HoleNews news = Change(() => _course.SetMark(number, after));
            news.IsFirstTime = !before.IsHoled;
            news.IsNewBest = !before.IsHoled || after.BestStrokes < before.BestStrokes;
            news.Stamps = NewStamps(before, after);
            news.Article = _rules.Add(number) ? number : 0;
            _saves.Save();
            return news;
        }

        /// <summary>못 넣고 넘어간다. 적고 저장한다.</summary>
        public HoleNews SkipHole(int number)
        {
            HoleMark after = _course.MarkOf(number).WithSkip();
            HoleNews news = Change(() => _course.SetMark(number, after));
            _saves.Save();
            return news;
        }

        /// <summary>그날의 홀을 넣었다. 적고 저장한다. 본 홀의 기록과 도장은 그대로다.</summary>
        public HoleNews FinishDaily(int day, in HoleResult result)
        {
            _diary.TryGet(day, out DailyMark before);
            bool isNewBest = _diary.Offer(day, result.Strokes);
            AddExtra(RuleExtra.FirstDaily);
            var news = new HoleNews { IsFirstTime = !before.IsHoled, IsNewBest = isNewBest, Extras = TakeExtras() };
            _saves.Save();
            return news;
        }

        /// <summary>엔딩을 보았다. 적고 저장한다.</summary>
        public HoleNews FinishEnding()
        {
            HoleNews news = Change(_course.SeeEnding);
            _saves.Save();
            return news;
        }

        // 진행을 바꾸고, 그래서 새로 생긴 공과 끝난 코스를 앞뒤로 견주어 찾는다
        private HoleNews Change(Action change)
        {
            bool wasDailyOpen = ProgressRules.IsDailyOpen(_course.Marks);
            List<BallKind> hadBalls = OwnedBalls();
            var wasDone = new bool[ProgressRules.CourseCount];
            for (int i = 0; i < wasDone.Length; i++) wasDone[i] = ProgressRules.IsCourseDone(_course.Marks, i);

            change();
            if (ProgressRules.HasEveryStamp(_course.Marks)) AddExtra(RuleExtra.EveryStamp);
            var news = new HoleNews
            {
                Extras = TakeExtras(),
                Balls = OwnedBalls().FindAll(ball => !hadBalls.Contains(ball)),
                OpensDaily = !wasDailyOpen && ProgressRules.IsDailyOpen(_course.Marks),
            };
            for (int i = 0; i < wasDone.Length; i++)
            {
                if (!wasDone[i] && ProgressRules.IsCourseDone(_course.Marks, i)) news.FinishedCourse = i;
            }

            return news;
        }

        private List<BallKind> OwnedBalls()
        {
            var balls = new List<BallKind>();
            for (BallKind ball = BallKind.Bell; ball <= BallKind.Moon; ball++)
            {
                if (_course.Owns(ball)) balls.Add(ball);
            }

            return balls;
        }

        private void AddExtra(RuleExtra extra)
        {
            if (_rules.Add(extra)) _newExtras.Add(extra);
        }

        private RuleExtra[] TakeExtras()
        {
            RuleExtra[] extras = _newExtras.ToArray();
            _newExtras.Clear();
            return extras;
        }

        private static List<StampKind> NewStamps(HoleMark before, HoleMark after)
        {
            var stamps = new List<StampKind>();
            for (StampKind stamp = StampKind.In; stamp <= StampKind.Trick; stamp++)
            {
                if (after.Has(stamp) && !before.Has(stamp)) stamps.Add(stamp);
            }

            return stamps;
        }
    }
}
