using CatGames.CatMakja.Data;

namespace CatGames.CatMakja.View
{
    /// <summary>경기에 나오는 넷의 그림. MatchLineup 과 같은 순서다 (성격과 실력은 거기에, 모습은 여기에).</summary>
    public sealed class MatchCast
    {
        public MatchCast(CatLookAsset player, CatLookAsset partner, CatLookAsset enemyRunner, CatLookAsset enemyMate)
        {
            Player = player;
            Partner = partner;
            EnemyRunner = enemyRunner;
            EnemyMate = enemyMate;
        }

        public CatLookAsset Player { get; }
        public CatLookAsset Partner { get; }
        public CatLookAsset EnemyRunner { get; }
        public CatLookAsset EnemyMate { get; }
    }
}
