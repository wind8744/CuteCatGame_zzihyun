using CatGames.CatPool.Bots;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Editor
{
    /// <summary>옆 당구대에서 잴 짝들 (M2 §3.6, §4).</summary>
    internal static class CaromSurvey
    {
        // 손이 같은 둘의 판 (M2 §3.6): 사구 다섯 점, 삼구 세 점에 쿠션 셋
        private const int FourTarget = 5;
        private const int ThreeTarget = 3;
        private const int Cushions = 3;

        /// <summary>손과 눈이 같고 자리 버릇만 다른 둘. 길은 둘 다 끝까지 안다.</summary>
        /// <param name="series">씨앗의 묶음. 도장은 1 이고, 같은 짝을 다른 판들로 다시 잴 때 바꾼다.</param>
        public static CaromStats Seats(CaromData data, CaromGame game, CaromHand hand, CaromSeatHabit seatOfA, CaromSeatHabit seatOfB, int games, ulong series = 1)
        {
            int target = game == CaromGame.Four ? FourTarget : ThreeTarget;
            var setup = new CaromSetup(data.Tuning, data.Table, game, target, target, Cushions);
            var eye = new CaromStyle(true, CaromSeatHabit.Stay);
            return CaromPlayer.Many(
                setup,
                () => new CaromBot(setup, new CaromStyle(true, seatOfA), hand, hand, eye),
                () => new CaromBot(setup, new CaromStyle(true, seatOfB), hand, hand, eye),
                games,
                series);
        }

        /// <summary>사람 대역이 그 상대의 그 칸을 친 판들.</summary>
        public static CaromStats Against(CaromData data, CaromPerson person, CaromRival rival, CaromGame game, int step, int games)
        {
            CaromSetup setup = data.Setup(rival, game, step);
            CaromHand normal = data.Normal;
            return CaromPlayer.Many(setup, () => new CaromBot(setup, person.StyleIn(game), person.Hand, normal), () => CaromBot.Of(rival, setup, normal), games);
        }
    }
}
