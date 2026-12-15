namespace CatGames.CatMakja.Core
{
    /// <summary>경기의 승패가 났다. 결과 카드가 그린다.</summary>
    public readonly struct MatchEnded
    {
        public MatchEnded(bool playerWon, bool isTie, TeamScore ours, TeamScore theirs, RunTrack ourTrack = null, RunTrack theirTrack = null)
        {
            PlayerWon = playerWon;
            IsTie = isTie;
            Ours = ours;
            Theirs = theirs;
            OurTrack = ourTrack;
            TheirTrack = theirTrack;
        }

        /// <summary>우리 팀이 이겼는가.</summary>
        public bool PlayerWon { get; }

        /// <summary>기록이 똑같아 판정으로 갈렸는가.</summary>
        public bool IsTie { get; }
        public TeamScore Ours { get; }
        public TeamScore Theirs { get; }

        /// <summary>두 팀이 달린 길. 결과 카드가 나란히 다시 달린다. 다음 경기가 시작하면 비워진다.</summary>
        public RunTrack OurTrack { get; }
        public RunTrack TheirTrack { get; }
    }
}
