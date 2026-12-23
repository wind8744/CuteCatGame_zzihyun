using CatGames.CatGolf.Data;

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
        private const string HolePrefix = "hole.";
        private const string RulePrefix = "rule.";
        private const string ScorePrefix = "score.";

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
    }
}
