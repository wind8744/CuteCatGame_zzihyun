using CatGames.CatMakja.Data;

namespace CatGames.CatMakja.Match
{
    /// <summary>경기 하나의 조건: 어디서 누구와 어떤 난이도로. 대회의 판과 연습이 만들어 MatchRunner 에 건넨다. 자유롭게 고르는 판에는 없다.</summary>
    public sealed class MatchPlan
    {
        public CourseAsset Course { get; set; }
        public PersonaAsset Partner { get; set; }

        /// <summary>상대의 달리는 쪽과 그 짝.</summary>
        public PersonaAsset EnemyRunner { get; set; }
        public PersonaAsset EnemyMate { get; set; }
        public AiLevelAsset EnemyLevel { get; set; }
        public AiLevelAsset PartnerLevel { get; set; }
        public bool PlayerRunsFirst { get; set; } = true;

        /// <summary>소품이 있는 경기인가, 상대도 가져오는가, 상대가 한 턴에 몇 번 쓰는가 (0 이면 표준값).</summary>
        public bool HasItems { get; set; } = true;
        public bool EnemiesBringItems { get; set; } = true;
        public int EnemyItemUses { get; set; }

        /// <summary>대회의 그 판, 그 가운데 몇째 경기 (0 부터). isGentle 은 상대만 순하게 한다.</summary>
        public static MatchPlan ForRound(CupRoundAsset round, int game, bool isGentle)
        {
            bool swaps = round.SwapsEnemiesIn(game);
            return new MatchPlan
            {
                Course = round.Course,
                Partner = round.Partner,
                EnemyRunner = swaps ? round.EnemyMate : round.EnemyRunner,
                EnemyMate = swaps ? round.EnemyRunner : round.EnemyMate,
                EnemyLevel = isGentle ? round.GentleLevel : round.Level,
                PartnerLevel = round.Level,
                PlayerRunsFirst = round.RunsFirstIn(game),
                EnemiesBringItems = round.EnemiesBringItems,
                EnemyItemUses = round.EnemyItemUses,
            };
        }

        /// <summary>연습의 골목. 소품도 카드도 없다.</summary>
        public static MatchPlan ForPractice(PracticeAsset practice)
        {
            return new MatchPlan
            {
                Course = practice.Course,
                Partner = practice.Partner,
                EnemyRunner = practice.Runner,
                EnemyMate = practice.Mate,
                EnemyLevel = practice.Level,
                PartnerLevel = practice.Level,
                HasItems = false,
                EnemiesBringItems = false,
            };
        }
    }
}
