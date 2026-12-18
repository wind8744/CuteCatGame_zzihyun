using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Match
{
    /// <summary>경기 하나의 조건: 어디서 누구와 어떤 난이도로. 대회와 리그의 판, 오늘의 골목, 자유 대전, 연습이 만들어 MatchRunner 에 건넨다.</summary>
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

        /// <summary>이 경기에 거는 변형 규칙. 없으면 null.</summary>
        public MutatorAsset Mutator { get; set; }

        /// <summary>이 경기의 씨앗. 0 이면 정하지 않은 것이라 MatchSeeds 의 흐름에서 받는다 (앱을 켜 둔 동안 경기마다 다르다). 오늘의 골목은 그날 하루 같은 판이다.</summary>
        public uint Seed { get; set; }

        /// <summary>순한 맛인가.</summary>
        public bool IsGentle { get; set; }

        /// <summary>
        /// 코스 기록에 남길 수 있는 경기인가. 변형 규칙은 규칙이 다르고 순한 맛은 상대가 존다: 섞으면 그 기록만 남아 다시 깰 수 없게 된다.
        /// </summary>
        public bool CountsForRecords => Mutator == null && !IsGentle;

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
                Mutator = round.Mutator,
                IsGentle = isGentle,
            };
        }

        /// <summary>자유 대전: 고른 그대로.</summary>
        public static MatchPlan ForFree(MatchMenuAsset menu, FreeChoice choice)
        {
            return new MatchPlan
            {
                Course = menu.GetCourse(choice.Course),
                Partner = menu.GetCat(choice.Partner),
                EnemyRunner = menu.GetEnemy(choice.Partner, choice.SwapsEnemies, 0),
                EnemyMate = menu.GetEnemy(choice.Partner, choice.SwapsEnemies, 1),
                EnemyLevel = menu.GetLevel(choice.Level),

                // 순한 맛에서도 짝꿍까지 서툴러지지 않는다 (대회와 같다)
                PartnerLevel = menu.GetLevel(menu.IsGentle(choice.Level) ? menu.NormalLevel : choice.Level),
                PlayerRunsFirst = !choice.BlocksFirst,
                Mutator = menu.GetMutator(choice.Mutator),
                IsGentle = menu.IsGentle(choice.Level),
            };
        }

        /// <summary>그날의 오늘의 골목. 같은 날이면 언제 어느 기기에서 만들어도 같다.</summary>
        public static MatchPlan ForDay(MatchMenuAsset menu, CalendarDay day)
        {
            DailyDraw draw = DailyDraw.For(day.Number, menu.CourseCount, menu.MutatorCount, menu.CatCount);
            return new MatchPlan
            {
                Course = menu.GetCourse(draw.Course),
                Partner = menu.GetCat(draw.Partner),
                EnemyRunner = menu.GetEnemy(draw.Partner, draw.SwapsEnemies, 0),
                EnemyMate = menu.GetEnemy(draw.Partner, draw.SwapsEnemies, 1),
                EnemyLevel = menu.GetLevel(menu.NormalLevel),
                PartnerLevel = menu.GetLevel(menu.NormalLevel),
                PlayerRunsFirst = draw.PlayerRunsFirst,
                Mutator = menu.GetMutator(draw.Mutator),
                Seed = draw.Seed,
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
