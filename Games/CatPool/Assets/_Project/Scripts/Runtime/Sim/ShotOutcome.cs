namespace CatGames.CatPool.Sim
{
    /// <summary>샷 하나의 셈 (허브 §6.3). "내" 는 친 쪽이다.</summary>
    public readonly struct ShotOutcome
    {
        internal ShotOutcome(int shooter, int direct, int ownPawBall, int rivalPawBall, CueLoss cueLoss, int firstHit, bool isAgain, bool isAgainLost, int ticks)
        {
            Shooter = shooter;
            Direct = direct;
            OwnPawBall = ownPawBall;
            RivalPawBall = rivalPawBall;
            CueLoss = cueLoss;
            FirstHit = firstHit;
            IsAgain = isAgain;
            IsAgainLost = isAgainLost;
            Ticks = ticks;
        }

        public int Shooter { get; }

        /// <summary>열린 구멍에 바로 넣은 색 공의 수.</summary>
        public int Direct { get; }

        /// <summary>친 쪽 고양이가 떨어뜨린 공. 흰 공(0)일 수도 있고, 없으면 None 이다.</summary>
        public int OwnPawBall { get; }

        /// <summary>상대 고양이가 떨어뜨린 공.</summary>
        public int RivalPawBall { get; }
        public CueLoss CueLoss { get; }

        /// <summary>흰 공이 처음 맞힌 공. 아무것도 못 맞혔으면 None 이다.</summary>
        public int FirstHit { get; }

        /// <summary>같은 쪽이 한 번 더 친다.</summary>
        public bool IsAgain { get; }

        /// <summary>바로 넣고도 흰 공을 잃어 한 번 더가 없어졌다. 흰 공을 잃어 정말 손해인 것은 이때뿐이다: 다른 때는 어차피 차례가 끝난다.</summary>
        public bool IsAgainLost { get; }

        /// <summary>공이 구른 틱의 수.</summary>
        public int Ticks { get; }

        /// <summary>이 샷으로 친 쪽이 얻은 점수.</summary>
        public int OwnPoints => Direct + (OwnPawBall > BallSet.Cue ? 1 : 0);

        /// <summary>이 샷으로 상대가 얻은 점수 (찜).</summary>
        public int RivalPoints => RivalPawBall > BallSet.Cue ? 1 : 0;
    }
}
