using System;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 혼자 하는 경기의 배역: 나와 짝꿍, 상대의 첫째와 둘째. 누가 어느 자리에 서는지는 MatchDirector 의 줄세우기와 같다:
    /// 달리는 것은 나 아니면 상대의 첫째, 막는 둘은 그 편의 차례대로, 달리는 편의 남은 하나는 결승선 너머에서 응원한다.
    /// </summary>
    public sealed class SoloCast : IMatchCast
    {
        private const int Player = 0;
        private const int Partner = 1;
        private const int EnemyRunner = 2;
        private const int EnemyMate = 3;

        private readonly PersonaAsset[] _cats;
        private readonly CatLookAsset _playerLook;
        private IMatchScene _scene;

        /// <summary>playerLook 은 내 고양이의 그림이다 (고른 털). null 이면 주인공의 기본 그림이다.</summary>
        public SoloCast(PersonaAsset player, CatLookAsset playerLook, PersonaAsset partner, PersonaAsset enemyRunner, PersonaAsset enemyMate)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            _cats = new[] { player, partner, enemyRunner, enemyMate };
            _playerLook = playerLook != null ? playerLook : player.Look;
        }

        public int Count => _cats.Length;

        public CatLookAsset CheerLook => _cats[_scene.PlayerRuns ? Partner : EnemyMate].Look;

        /// <summary>어느 경기의 자리를 답할지 정한다. 누가 달리는 턴인지를 거기서 읽는다.</summary>
        public void Watch(IMatchScene scene)
        {
            _scene = scene ?? throw new ArgumentNullException(nameof(scene));
        }

        public PersonaAsset Get(int index)
        {
            return _cats[index];
        }

        /// <summary>혼자 하는 경기에는 제 이름으로 부르는 고양이뿐이다 (나는 주인공이다).</summary>
        public CastName NameOf(int index)
        {
            return default;
        }

        public int IndexOf(int cat)
        {
            return RoleOf(cat);
        }

        public PersonaAsset PersonaOf(int cat)
        {
            return _cats[RoleOf(cat)];
        }

        public CatLookAsset LookOf(int cat)
        {
            int role = RoleOf(cat);
            return role == Player ? _playerLook : _cats[role].Look;
        }

        private int RoleOf(int cat)
        {
            bool playerRuns = _scene.PlayerRuns;
            switch (cat)
            {
                case World.RunnerIndex:
                    return playerRuns ? Player : EnemyRunner;
                case 1:
                    return playerRuns ? EnemyRunner : Player;
                default:
                    return playerRuns ? EnemyMate : Partner;
            }
        }
    }
}
