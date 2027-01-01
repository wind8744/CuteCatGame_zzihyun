namespace CatGames.CatPool.Sim
{
    /// <summary>옆 당구대의 샷 하나의 셈 (M2 §3.3, §3.4).</summary>
    public readonly struct CaromOutcome
    {
        internal CaromOutcome(int shooter, CaromMiss miss, int first, int second, int cushions, int run, int ticks, double decidedAt)
        {
            Shooter = shooter;
            Miss = miss;
            First = first;
            Second = second;
            Cushions = cushions;
            Run = run;
            Ticks = ticks;
            DecidedAt = decidedAt;
        }

        public int Shooter { get; }

        /// <summary>점수가 아닌 까닭. 점수면 None 이다.</summary>
        public CaromMiss Miss { get; }
        public bool IsPoint => Miss == CaromMiss.None;

        /// <summary>친 공이 처음, 둘째로 맞힌 공. 사구의 상대 공은 세지 않는다. 없으면 CaromBalls.None 이다.</summary>
        public int First { get; }
        public int Second { get; }

        /// <summary>둘째 공에 닿기 전에 센 쿠션 (고양이의 앞은 둘). 둘째 공에 못 닿았으면 센 만큼이다.</summary>
        public int Cushions { get; }

        /// <summary>이 샷까지 이 차례에 이어서 낸 점수.</summary>
        public int Run { get; }

        /// <summary>공이 구른 틱의 수.</summary>
        public int Ticks { get; }

        /// <summary>득점이나 실패가 더 바뀌지 않게 된 때 (초). 상대의 샷은 여기서부터 빨리 흐른다 (M2 §5.7).</summary>
        public double DecidedAt { get; }
    }
}
