using System;
using CatGames.CatMakja.Sim.Ai;

namespace CatGames.CatMakja.Match
{
    /// <summary>경기 하나에 나오는 넷과 상대의 난이도 (허브 §4.1). 플레이어는 늘 깃발을 물고 달리고, 상대 팀은 정해진 고양이가 달린다.</summary>
    public sealed class MatchLineup
    {
        /// <summary>bringsItems 가 거짓이면 아무도 소품을 가져오지 않는다 (재미 관문의 임시 판이 그렇다).</summary>
        public MatchLineup(AiPersona player, AiPersona partner, AiPersona enemyRunner, AiPersona enemyMate, AiLevel level, bool bringsItems = false)
        {
            Player = player ?? throw new ArgumentNullException(nameof(player));
            Partner = partner ?? throw new ArgumentNullException(nameof(partner));
            EnemyRunner = enemyRunner ?? throw new ArgumentNullException(nameof(enemyRunner));
            EnemyMate = enemyMate ?? throw new ArgumentNullException(nameof(enemyMate));
            Level = level ?? throw new ArgumentNullException(nameof(level));
            BringsItems = bringsItems;
        }

        public AiPersona Player { get; }
        public AiPersona Partner { get; }
        public AiPersona EnemyRunner { get; }
        public AiPersona EnemyMate { get; }
        public AiLevel Level { get; }

        /// <summary>저마다 소품을 하나씩 가져오는 경기인가. 두뇌가 맡은 셋은 성격의 대표 소품이다.</summary>
        public bool BringsItems { get; }
    }
}
