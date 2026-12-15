using System;
using CatGames.CatMakja.Sim.Ai;

namespace CatGames.CatMakja.Match
{
    /// <summary>경기 하나에 나오는 넷과 상대의 난이도 (허브 §4.1). 플레이어는 늘 깃발을 물고 달리고, 상대 팀은 정해진 고양이가 달린다.</summary>
    public sealed class MatchLineup
    {
        public MatchLineup(AiPersona player, AiPersona partner, AiPersona enemyRunner, AiPersona enemyMate, AiLevel level)
        {
            Player = player ?? throw new ArgumentNullException(nameof(player));
            Partner = partner ?? throw new ArgumentNullException(nameof(partner));
            EnemyRunner = enemyRunner ?? throw new ArgumentNullException(nameof(enemyRunner));
            EnemyMate = enemyMate ?? throw new ArgumentNullException(nameof(enemyMate));
            Level = level ?? throw new ArgumentNullException(nameof(level));
        }

        public AiPersona Player { get; }
        public AiPersona Partner { get; }
        public AiPersona EnemyRunner { get; }
        public AiPersona EnemyMate { get; }
        public AiLevel Level { get; }
    }
}
