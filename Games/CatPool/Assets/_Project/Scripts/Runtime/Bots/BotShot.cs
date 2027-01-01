using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Bots
{
    /// <summary>봇이 고른 샷. 손이 떨리기 전의 것이다.</summary>
    public readonly struct BotShot
    {
        internal BotShot(ShotKind kind, Shot shot, int ball, int pocket, double cueDistance, double value)
        {
            Kind = kind;
            Shot = shot;
            Ball = ball;
            Pocket = pocket;
            CueDistance = cueDistance;
            Value = value;
        }

        public ShotKind Kind { get; }
        public Shot Shot { get; }

        /// <summary>칠 공: 떨지 않고 치면 흰 공이 처음 맞는 색 공이다. 아무것도 안 맞는 샷이면 None 이다.</summary>
        public int Ball { get; }

        /// <summary>노리는 구멍. 노리는 데가 없으면 None 이다.</summary>
        public int Pocket { get; }

        /// <summary>흰 공이 첫 공까지 가는 거리. 겨눔의 오차가 여기에 달렸다.</summary>
        public double CueDistance { get; }

        /// <summary>봇이 매긴 값. 같은 봇의 샷끼리만 견준다.</summary>
        public double Value { get; }
    }
}
