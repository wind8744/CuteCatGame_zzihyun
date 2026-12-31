namespace CatGames.CatPool.View
{
    /// <summary>그리는 차례. 공은 늘 고양이보다 앞이다 (허브 §12). 앞발은 떨어뜨리는 공을 덮어야 하므로 공보다 앞이다. 한 차례에는 한 아틀라스의 그림만 둔다: 섞이면 묶어 그리지 못한다.</summary>
    internal static class ViewOrder
    {
        /// <summary>당구대의 뒤: 마루, 창밖, 창턱.</summary>
        public const int Floor = -70;
        public const int Sky = -60;

        /// <summary>창밖에 있는 고양이.</summary>
        public const int Outside = -50;

        /// <summary>창살. 창밖의 고양이보다 앞이다.</summary>
        public const int Mullion = -40;
        public const int Sill = -30;
        public const int SillTop = -20;
        public const int Table = 0;
        public const int TablePatch = 10;

        /// <summary>천에 남은 발자국. 표시는 모두 이 위에 있다.</summary>
        public const int Print = 20;
        public const int ArcFill = 30;
        public const int ArcRim = 40;
        public const int HoleGlow = 50;
        public const int Hole = 60;
        public const int HoleRim = 70;

        /// <summary>앉을 수 있다는 고리와 옅은 고양이. 내 고양이의 얼굴을 가리지 않는다.</summary>
        public const int SeatHint = 80;
        public const int SeatFace = 82;

        /// <summary>자는 고양이와 방석.</summary>
        public const int Nap = 84;
        public const int Sleeper = 86;

        /// <summary>떨어뜨릴 공으로 뻗어 기다리는 옅은 앞다리. 고양이의 몸 밑에서 나온다.</summary>
        public const int WaitingLeg = 90;
        public const int Tail = 90;

        /// <summary>앉은 고양이의 몸, 목걸이, 방울의 세 겹. 상대는 그 위의 세 겹이다: 저마다의 창이 제 몸만 자른다.</summary>
        public const int Cat = 100;
        public const int CatLayers = 3;

        /// <summary>구멍의 앞 테: 내려가는 고양이를 가린다.</summary>
        public const int Lip = 160;

        /// <summary>흰 공 뒤로 뛰어나온 고양이.</summary>
        public const int CueCat = 170;

        /// <summary>옆으로 돌아 선 고양이의 위팔. 몸 뒤에서 나온다.</summary>
        public const int CueUpperLeg = 160;

        /// <summary>상대의 눈길과 흰 공을 치는 앞다리. 공보다 뒤라 공을 덮지 않는다.</summary>
        public const int CueLeg = 180;
        public const int CueCuff = 190;
        public const int Look = 200;
        public const int Line = 210;
        public const int Falling = 240;
        public const int BallShadow = 250;
        public const int DropRing = 260;
        public const int Ball = 270;

        /// <summary>흰 공이 가서 닿을 자리. 흰 공 바로 곁이면 공에 겹치므로 공보다 앞이다.</summary>
        public const int Ghost = 280;

        /// <summary>맞은 공이 가는 쪽. 짧을 때도, 앞이 다른 공에 막혔을 때도 보여야 한다.</summary>
        public const int Arrow = 290;

        /// <summary>앉은 고양이에 막힌다는 가위표. 앞발이 떨어뜨릴 공의 고리보다 앞이다.</summary>
        public const int Bar = 300;
        public const int Arm = 310;

        /// <summary>흰 공과 함께 한 번 더를 잃는다는 가위표.</summary>
        public const int Loss = 340;
        public const int Spark = 360;

        /// <summary>칠판과 띠.</summary>
        public const int Panel = 500;
        public const int PanelFill = 510;
        public const int PanelTick = 520;
        public const int PanelMark = 530;
        public const int PanelTop = 540;

        /// <summary>칠판으로 날아가는 점수.</summary>
        public const int Pip = 560;

        /// <summary>잃은 차례의 발자국으로 날아가는 가위표.</summary>
        public const int PipLoss = 570;

        /// <summary>손짓을 가르치는 앞발.</summary>
        public const int Coach = 580;

        /// <summary>불 꺼진 방과 아침 볕 (첫 장면과 엔딩).</summary>
        public const int Sun = 280;
        public const int Dark = 400;
    }
}
