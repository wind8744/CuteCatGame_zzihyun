using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Bots
{
    /// <summary>옆 당구대의 봇이 고른 샷. 손이 떨리기 전의 것이다.</summary>
    public readonly struct CaromBotShot
    {
        internal CaromBotShot(CaromShot shot, double distance, double chance, int first = CaromBalls.None, int second = CaromBalls.None)
        {
            Shot = shot;
            Distance = distance;
            Chance = chance;
            First = first;
            Second = second;
        }

        public CaromShot Shot { get; }

        /// <summary>내 공이 그 쪽의 첫 공까지 가는 거리. 겨눔의 오차가 여기에 달렸다.</summary>
        public double Distance { get; }

        /// <summary>제 눈에 점수가 될 비율 (0–1). 되는 길을 못 찾은 샷이면 0 이다.</summary>
        public double Chance { get; }

        /// <summary>떨지 않고 치면 처음, 둘째로 맞힐 공. 상대의 눈길이 이것을 보여 준다 (M2 §5.6). 없으면 None 이다.</summary>
        public int First { get; }
        public int Second { get; }

        /// <summary>되는 길을 찾은 샷인가.</summary>
        public bool IsFound => Chance > 0.0;
    }
}
