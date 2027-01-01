namespace CatGames.CatPool.Bots
{
    /// <summary>옆 당구대의 봇의 버릇 한 벌. 손의 오차와 따로다.</summary>
    public sealed class CaromStyle
    {
        public CaromStyle(bool usesTip, CaromSeatHabit seat, double sees = double.PositiveInfinity)
        {
            UsesTip = usesTip;
            Seat = seat;
            Sees = sees;
        }

        /// <summary>당점을 쓴다. 아니면 늘 한가운데를 친다.</summary>
        public bool UsesTip { get; }
        public CaromSeatHabit Seat { get; }

        /// <summary>첫 공 뒤로 내 공의 길을 이만큼만 정확히 안다. 그 뒤는 곧은 길과 거울 반사로 어림한다 (사람 대역, M2 §3.6).</summary>
        public double Sees { get; }
    }
}
