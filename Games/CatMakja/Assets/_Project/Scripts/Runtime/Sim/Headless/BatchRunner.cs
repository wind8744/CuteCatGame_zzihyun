using CatGames.CatMakja.Sim.Ai;

namespace CatGames.CatMakja.Sim.Headless
{
    /// <summary>같은 자리 배치로 여러 턴, 여러 경기를 돌린다 (씨앗 고정).</summary>
    public sealed class BatchRunner
    {
        private readonly SimConfig _config;
        private readonly TurnRunner _runner;
        private readonly TurnRunner _second;
        private readonly TurnStats _stats = new TurnStats();
        private readonly Seat[] _blockers = new Seat[World.MaxBlockers];

        public BatchRunner(SimConfig config)
        {
            _config = config;
            _runner = new TurnRunner(config);
            _second = new TurnRunner(config);
        }

        /// <summary>깃발 고양이 하나 대 막는 고양이들로 turns 턴.</summary>
        public BatchResult Turns(Seat runner, Seat blockerA, Seat? blockerB, int turns, uint seed)
        {
            int count = Fill(blockerA, blockerB);
            _runner.Setup(runner, _blockers, count);
            var result = new BatchResult();
            for (int i = 0; i < turns; i++)
            {
                _runner.Run(seed + (uint)i, null, _stats);
                result.Add(_stats, _config.Tuning.TimeLimit);
            }

            return result;
        }

        /// <summary>
        /// 두 팀의 경기 matches 판. 전반은 first 팀이 달리고 second 팀이 막는다. 돌려주는 값은 first 팀의 승률이다.
        /// 동률은 first 가 도전자일 때 first 의 승리다.
        /// </summary>
        public float Matches(Seat firstRunner, Seat firstMate, Seat secondRunner, Seat secondMate, bool challengerRunsFirst, int matches, uint seed)
        {
            int count = Fill(secondRunner, secondMate);
            _runner.Setup(firstRunner, _blockers, count);
            count = Fill(firstRunner, firstMate);
            _second.Setup(secondRunner, _blockers, count);
            int wins = 0;
            for (int i = 0; i < matches; i++)
            {
                TurnRecord first = _runner.Run(seed + (uint)i * 2u, null, null);
                TurnRecord second = _second.Run(seed + (uint)i * 2u + 1u, first, null);
                if (MatchRules.FirstTeamWins(first, second, challengerRunsFirst)) wins++;
            }

            return matches == 0 ? 0f : (float)wins / matches;
        }

        private int Fill(Seat a, Seat? b)
        {
            _blockers[0] = a;
            if (!b.HasValue) return 1;
            _blockers[1] = b.Value;
            return 2;
        }
    }
}
