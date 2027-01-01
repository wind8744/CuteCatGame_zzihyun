using CatGames.CatPool.Bots;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Editor
{
    /// <summary>사람 대역 하나 (M2 §3.6, §4): 손, 당점을 쓰나, 첫 공 뒤로 아는 길, 놀이마다의 자리 버릇.</summary>
    internal sealed class CaromPerson
    {
        private readonly CaromSeatHabit _four;
        private readonly CaromSeatHabit _three;
        private readonly bool _usesTip;
        private readonly double _sees;

        private CaromPerson(string name, CaromHand hand, bool usesTip, double sees, CaromSeatHabit four, CaromSeatHabit three)
        {
            Name = name;
            Hand = hand;
            _usesTip = usesTip;
            _sees = sees;
            _four = four;
            _three = three;
        }

        public string Name { get; }
        public CaromHand Hand { get; }

        public CaromStyle StyleIn(CaromGame game) => new CaromStyle(_usesTip, game == CaromGame.Four ? _four : _three, _sees);

        /// <summary>처음 만지는 사람.</summary>
        public static CaromPerson First(CaromData data)
        {
            const double Trembles = 3.0;
            return new CaromPerson("First", data.Normal.Times(Trembles), false, 0.34, CaromSeatHabit.Stay, CaromSeatHabit.Stay);
        }

        public static CaromPerson Novice(CaromData data)
        {
            return new CaromPerson("Novice", data.Hand("Novice"), false, 0.7, CaromSeatHabit.Stay, CaromSeatHabit.Stay);
        }

        public static CaromPerson Normal(CaromData data)
        {
            return new CaromPerson("Normal", data.Normal, true, 1.2, CaromSeatHabit.Claim, CaromSeatHabit.Best);
        }

        public static CaromPerson Expert(CaromData data)
        {
            return new CaromPerson("Expert", data.Hand("Expert"), true, double.PositiveInfinity, CaromSeatHabit.Claim, CaromSeatHabit.Best);
        }
    }
}
