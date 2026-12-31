namespace CatGames.CatPool.View
{
    /// <summary>그리는 차례. 공은 늘 고양이보다 앞이다 (허브 §12). 앞발은 떨어뜨리는 공을 덮어야 하므로 공보다 앞이다.</summary>
    internal static class ViewOrder
    {
        public const int Rail = 0;
        public const int Cloth = 1;
        public const int ArcFill = 2;
        public const int ArcRim = 3;
        public const int HoleGlow = 4;
        public const int Hole = 5;
        public const int HoleRim = 6;

        /// <summary>앉을 수 있다는 고리와 옅은 고양이. 내 고양이의 얼굴을 가리지 않는다.</summary>
        public const int SeatHint = 8;

        /// <summary>떨어뜨릴 공으로 뻗어 기다리는 옅은 앞다리. 고양이의 몸 밑에서 나온다.</summary>
        public const int WaitingLeg = 9;
        public const int Cat = 10;
        public const int Badge = 12;
        public const int BadgeMark = 13;
        /// <summary>상대의 눈길과 흰 공을 치는 앞다리. 공보다 뒤라 공을 덮지 않는다.</summary>
        public const int CueLeg = 14;
        public const int CueCuff = 15;
        public const int Look = 18;
        public const int Line = 20;
        public const int Ghost = 21;
        public const int Falling = 24;
        public const int BallShadow = 25;
        public const int DropRing = 26;
        public const int Ball = 27;

        /// <summary>맞은 공이 가는 쪽. 짧을 때도, 앞이 다른 공에 막혔을 때도 보여야 한다.</summary>
        public const int Arrow = 29;
        public const int Arm = 31;

        /// <summary>흰 공과 함께 한 번 더를 잃는다는 가위표.</summary>
        public const int Loss = 34;
        public const int Spark = 36;

        /// <summary>칠판과 띠.</summary>
        public const int Panel = 50;
        public const int PanelFill = 51;
        public const int PanelTick = 52;
        public const int PanelMark = 53;
        public const int PanelTop = 54;

        /// <summary>칠판으로 날아가는 점수.</summary>
        public const int Pip = 56;

        /// <summary>잃은 차례의 발자국으로 날아가는 가위표.</summary>
        public const int PipLoss = 57;
    }
}
