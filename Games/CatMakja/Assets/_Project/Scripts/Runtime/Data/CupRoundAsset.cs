using UnityEngine;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Data
{
    /// <summary>대회나 매운맛 리그의 판 하나 (허브 §11.1, §11.2). 에셋 `SO_CupRound_<이름>` 은 시작값 글(`[Round.*]`, `[League.*]`)에서 빌더가 만든다. 뜻은 CupRoundData 에 적혀 있다.</summary>
    public sealed class CupRoundAsset : ScriptableObject
    {
        [SerializeField] private string _roundName;
        [SerializeField] private CourseAsset _course;
        [SerializeField] private PersonaAsset _partner;
        [SerializeField] private PersonaAsset _enemyRunner;
        [SerializeField] private PersonaAsset _enemyMate;
        [SerializeField] private AiLevelAsset _level;
        [SerializeField] private AiLevelAsset _gentleLevel;

        // 매운맛 리그의 판에만 있다
        [SerializeField] private MutatorAsset _mutator;
        [SerializeField] private bool _playerRunsFirst;
        [SerializeField] private bool _enemiesBringItems;
        [SerializeField] private int _enemyItemUses;
        [SerializeField] private int _games = 1;
        [SerializeField] private ItemKind _reward;

        private CupRoundData _data;

        /// <summary>판의 id. 저장 파일에 적힌다.</summary>
        public string RoundName => _roundName;
        public CourseAsset Course => _course;
        public PersonaAsset Partner => _partner;
        public PersonaAsset EnemyRunner => _enemyRunner;
        public PersonaAsset EnemyMate => _enemyMate;
        public AiLevelAsset Level => _level;
        public AiLevelAsset GentleLevel => _gentleLevel;

        /// <summary>이 판에 거는 변형 규칙. 없으면 null.</summary>
        public MutatorAsset Mutator => _mutator;
        public bool EnemiesBringItems => _enemiesBringItems;
        public int EnemyItemUses => _enemyItemUses;
        public int Games => _games;
        public ItemKind Reward => _reward;
        public int WinsNeeded => Data.WinsNeeded;

        // 순서의 규칙은 승률 보고와 같은 한 곳(CupRoundData)에 있다
        private CupRoundData Data => _data ??= ToSim();

        private void OnEnable()
        {
            _data = null;
        }

        public bool RunsFirstIn(int game)
        {
            return Data.RunsFirstIn(game);
        }

        public bool SwapsEnemiesIn(int game)
        {
            return CupRoundData.SwapsEnemiesIn(game);
        }

        /// <summary>승률 보고에 넘길 복사본.</summary>
        public CupRoundData ToSim()
        {
            return new CupRoundData
            {
                Name = _roundName,
                Course = _course.CourseName,
                Partner = _partner.PersonaName,
                EnemyRunner = _enemyRunner.PersonaName,
                EnemyMate = _enemyMate.PersonaName,
                Level = _level.LevelName,
                GentleLevel = _gentleLevel.LevelName,
                Mutator = _mutator != null ? _mutator.MutatorName : string.Empty,
                PlayerRunsFirst = _playerRunsFirst,
                EnemiesBringItems = _enemiesBringItems,
                EnemyItemUses = _enemyItemUses,
                Games = _games,
                Reward = _reward,
            };
        }
    }
}
