using CatGames.CatGolf.Data;
using CatGames.CatGolf.Progress;

namespace CatGames.CatGolf.Core
{
    /// <summary>화면 문구와 글꼴의 표 이름, 그리고 코드가 만드는 키. 지금 언어는 패키지의 LocalizationSettings.SelectedLocale 이 전부다 (여기에 상태를 두지 않는다).</summary>
    public static class GameText
    {
        /// <summary>화면 문구의 String Table Collection 이름.</summary>
        public const string TableName = "GameText";

        /// <summary>언어별 글꼴의 Asset Table Collection 이름.</summary>
        public const string AssetTableName = "GameAssets";

        /// <summary>글꼴 표의 키.</summary>
        public const string FontKey = "font.ui";

        public const string LogoKey = "art.logo";

        public const string TitleStart = "title.start";

        public const string DateForm = "daily.form";
        public const string DateLine = "daily.date";
        public const string DailyDone = "daily.done";
        public const string DailyTried = "daily.tried";
        public const string DailyFresh = "daily.fresh";

        public const string BookStamps = "book.stamps";
        public const string BookRules = "book.rules";
        public const string BookExtras = "book.extras";
        public const string BookBalls = "book.balls";
        public const string BookCredits = "book.credits";
        public const string BookLicensePage = "book.licensepage";
        public const string BookUnwritten = "book.unwritten";
        public const string BookArticle = "book.article";
        public const string BookExtra = "book.extra";

        public const string BallOwned = "balls.owned";
        public const string BallNext = "balls.next";
        public const string BallNextStamps = "balls.next.stamps";
        public const string BallNextCourse = "balls.next.course";
        public const string BallLater = "balls.later";
        public const string BallGolf = "balls.golf";
        public const string BallMoon = "balls.moon";

        public const string NewsBest = "news.best";
        public const string NewsBall = "news.ball";
        public const string NewsRule = "news.rule";
        public const string NewsDaily = "news.daily";

        public const string SaveUsedBackup = "save.backup";
        public const string SaveDamaged = "save.damaged";
        public const string SaveNewer = "save.newer";
        public const string SaveFailed = "save.failed";

        private const string HolePrefix = "hole.";
        private const string RulePrefix = "rule.";
        private const string ScorePrefix = "score.";
        private const string BallPrefix = "ball.";
        private const string CoursePrefix = "course.";
        private const string ExtraPrefix = "extra.";
        private const string StoryPrefix = "story.";
        private const string CreditPrefix = "credit.";

        /// <summary>홀 이름의 키 ("hole.07").</summary>
        public static string HoleName(int number)
        {
            return HolePrefix + number.ToString("00");
        }

        /// <summary>규칙서에서 그 홀의 조문의 키 ("rule.07").</summary>
        public static string Rule(int number)
        {
            return RulePrefix + number.ToString("00");
        }

        /// <summary>타수의 이름의 키 ("score.birdie").</summary>
        public static string Score(ScoreName name)
        {
            return ScorePrefix + name.ToString().ToLowerInvariant();
        }

        /// <summary>공 이름의 키 ("ball.yarn").</summary>
        public static string Ball(BallKind ball)
        {
            return BallPrefix + ball.ToString().ToLowerInvariant();
        }

        /// <summary>코스 이름의 키 ("course.0"). 0 거실 … 3 골프장.</summary>
        public static string Course(int course)
        {
            return CoursePrefix + course;
        }

        /// <summary>규칙서의 부칙의 키 ("extra.0").</summary>
        public static string Extra(RuleExtra extra)
        {
            return ExtraPrefix + (int)extra;
        }

        /// <summary>코스 사이의 그림에 붙는 글의 키 ("story.0").</summary>
        public static string Story(StoryPage page)
        {
            return StoryPrefix + (int)page;
        }

        /// <summary>크레딧 한 장의 제목과 글의 키 ("credit.1.title", "credit.1.body").</summary>
        public static string Credit(int page, bool isTitle)
        {
            return CreditPrefix + page + (isTitle ? ".title" : ".body");
        }
    }
}
