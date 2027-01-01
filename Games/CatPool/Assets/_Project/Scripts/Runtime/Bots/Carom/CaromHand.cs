using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Bots
{
    /// <summary>옆 당구대의 손: 포켓볼과 같은 손(허브 §6.5)에 당점의 떨림을 더했다.</summary>
    public readonly struct CaromHand
    {
        public CaromHand(Hand hand, double tip)
        {
            Hand = hand;
            Tip = tip;
        }

        /// <summary>겨눔과 세기의 오차.</summary>
        public Hand Hand { get; }

        /// <summary>당점의 오차 (원판의 반지름의 몫).</summary>
        public double Tip { get; }

        /// <summary>오차를 모두 times 배 한 손. 난이도는 이것 하나다.</summary>
        public CaromHand Times(double times) => new CaromHand(Hand.Times(times), Tip * times);

        /// <summary>이 손으로 칠 때 정말 나가는 샷.</summary>
        /// <param name="distance">내 공이 첫 공까지 가는 거리.</param>
        public CaromShot Tremble(in CaromShot shot, double distance, CaromTuning tuning, ref PoolRandom random)
        {
            double sideways = Hand.AimError(distance, tuning.BallRadius) * random.NextGauss();
            double power = Hand.Power * random.NextGauss();
            double tipX = Tip * random.NextGauss();
            double tipY = Tip * random.NextGauss();
            return shot.Trembled(sideways, power, tipX, tipY, tuning);
        }
    }
}
