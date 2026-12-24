namespace CatGames.CatGolf.View
{
    /// <summary>
    /// 그리는 차례. 바닥과 컵은 어둠 아래, 길의 표시와 고양이와 공은 위다. 공은 늘 고양이보다 앞이다 (허브 §11).
    /// 상자의 앞면은 그 안에 든 고양이와 공보다 앞이고, 밖에서 구르는 공보다는 뒤다.
    /// </summary>
    internal static class ViewOrder
    {
        public const int Backdrop = -10;
        public const int Floor = -1;
        public const int Zone = 0;
        public const int ZoneMark = 1;
        public const int Mat = 2;

        /// <summary>어제의 나. 바닥에 배어 있는 것처럼, 읽어야 하는 것 모두의 아래다.</summary>
        public const int Yesterday = 3;
        public const int Cup = 4;
        public const int Box = 5;
        public const int BoxArrow = 6;
        public const int CatGlow = 7;

        /// <summary>앞 타의 길. 이웃 고양이의 얼굴을 지나가지 않게 그 아래다.</summary>
        public const int Trail = 8;
        public const int OtherCat = 9;
        public const int Dim = 10;
        public const int Foot = 13;
        public const int Dot = 14;
        public const int Mark = 15;
        public const int Wand = 16;

        /// <summary>닿는 테두리. 이웃 고양이와 겹치는 토막은 NeighborMask 가 숨긴다.</summary>
        public const int Reach = 17;
        public const int CatShadow = 18;
        public const int Ghost = 19;
        public const int Cat = 20;
        public const int BoxedBall = 21;
        public const int BoxFront = 22;
        public const int Arrow = 23;

        /// <summary>고양이에게 붙는 표시: 숨방울, 털 고르는 선. 공보다는 뒤다.</summary>
        public const int CatMark = 24;
        public const int BallShadow = 25;
        public const int BallGhost = 26;
        public const int Ball = 27;
        public const int Ring = 28;
        public const int Effect = 29;
        public const int Finger = 31;
    }
}
