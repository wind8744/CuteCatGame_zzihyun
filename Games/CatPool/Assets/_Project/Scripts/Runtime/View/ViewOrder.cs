namespace CatGames.CatPool.View
{
    /// <summary>그리는 차례. 공은 늘 고양이보다 앞이다 (허브 §12). 앞발은 떨어뜨리는 공을 덮어야 하므로 공보다 앞이다.</summary>
    internal static class ViewOrder
    {
        /// <summary>당구대의 뒤: 마루, 창밖, 창턱.</summary>
        public const int Floor = -7;
        public const int Sky = -6;

        /// <summary>창밖에 있는 고양이.</summary>
        public const int Outside = -5;

        /// <summary>창살. 창밖의 고양이보다 앞이다.</summary>
        public const int Mullion = -4;
        public const int Sill = -3;
        public const int SillTop = -2;
        public const int Table = 0;
        public const int TablePatch = 1;

        /// <summary>천에 남은 발자국. 표시는 모두 이 위에 있다.</summary>
        public const int Print = 2;
        public const int ArcFill = 3;
        public const int ArcRim = 4;
        public const int HoleGlow = 5;
        public const int Hole = 6;
        public const int HoleRim = 7;

        /// <summary>앉을 수 있다는 고리와 옅은 고양이. 내 고양이의 얼굴을 가리지 않는다.</summary>
        public const int SeatHint = 8;

        /// <summary>자는 고양이와 방석.</summary>
        public const int Nap = 8;
        public const int Sleeper = 9;

        /// <summary>떨어뜨릴 공으로 뻗어 기다리는 옅은 앞다리. 고양이의 몸 밑에서 나온다.</summary>
        public const int WaitingLeg = 9;
        public const int Tail = 9;

        /// <summary>앉은 고양이의 몸, 목걸이, 방울의 세 겹. 상대는 그 위의 세 겹이다: 저마다의 창이 제 몸만 자른다.</summary>
        public const int Cat = 10;
        public const int CatLayers = 3;

        /// <summary>구멍의 앞 테: 내려가는 고양이를 가린다.</summary>
        public const int Lip = 16;

        /// <summary>흰 공 뒤로 뛰어나온 고양이.</summary>
        public const int CueCat = 17;

        /// <summary>옆으로 돌아 선 고양이의 위팔. 몸 뒤에서 나온다.</summary>
        public const int CueUpperLeg = 16;

        /// <summary>상대의 눈길과 흰 공을 치는 앞다리. 공보다 뒤라 공을 덮지 않는다.</summary>
        public const int CueLeg = 18;
        public const int CueCuff = 19;
        public const int Look = 20;
        public const int Line = 21;
        public const int Falling = 24;
        public const int BallShadow = 25;
        public const int DropRing = 26;
        public const int Ball = 27;

        /// <summary>흰 공이 가서 닿을 자리. 흰 공 바로 곁이면 공에 겹치므로 공보다 앞이다.</summary>
        public const int Ghost = 28;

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

        /// <summary>손짓을 가르치는 앞발.</summary>
        public const int Coach = 58;

        /// <summary>불 꺼진 방과 아침 볕 (첫 장면과 엔딩).</summary>
        public const int Sun = 28;
        public const int Dark = 40;
    }
}
