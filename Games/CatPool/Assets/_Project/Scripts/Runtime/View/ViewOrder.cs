namespace CatGames.CatPool.View
{
    /// <summary>그리는 차례. 공은 늘 고양이보다 앞이다 (허브 §12). 앞발은 떨어뜨리는 공을 덮어야 하므로 공보다 앞이다. 한 차례에는 한 아틀라스의 그림만 둔다: 섞이면 묶어 그리지 못한다.</summary>
    internal static class ViewOrder
    {
        /// <summary>당구대의 뒤: 마루, 창밖, 창턱.</summary>
        public const int Floor = -70;
        public const int Sky = -60;
        public const int Moon = -55;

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

        /// <summary>당구대에 든 아침 볕 (엔딩). 구멍은 볕 속에서도 검다.</summary>
        public const int Beam = 45;
        public const int HoleGlow = 50;

        /// <summary>떨어뜨릴 공으로 뻗어 기다리는 옅은 앞다리. 구멍의 테 밑에서 나온다: 테와 고양이에 비치지 않는다.</summary>
        public const int WaitingLeg = 55;
        public const int Hole = 60;
        public const int HoleRim = 70;

        /// <summary>한 수의 힌트: 앉을 구멍을 두른 고리. 앉은 고양이의 뒤다.</summary>
        public const int HintSeat = 78;

        /// <summary>앉을 수 있다는 고리와 옅은 고양이. 내 고양이의 얼굴을 가리지 않는다.</summary>
        public const int SeatHint = 80;
        public const int SeatFace = 82;

        /// <summary>자는 고양이와 방석.</summary>
        public const int Nap = 84;
        public const int Sleeper = 86;

        /// <summary>구멍으로 굴러 떨어지는 공. 앉은 고양이의 몸 뒤로 사라진다.</summary>
        public const int Falling = 88;
        public const int Tail = 90;

        /// <summary>앉은 고양이의 몸, 앞 테, 편의 표시의 세 겹. 상대는 그 위의 세 겹이다: 저마다의 창이 제 몸만 자른다.</summary>
        public const int Cat = 100;
        public const int CatLayers = 3;

        /// <summary>흰 공 뒤로 뛰어나온 고양이.</summary>
        public const int CueCat = 170;

        /// <summary>앞을 보고 선 고양이의 앞다리와 그 위의 고개. 공보다 뒤라 공을 덮지 않는다.</summary>
        public const int CueLeg = 180;
        public const int CueJaw = 184;
        public const int CueHead = 185;
        public const int Dust = 190;

        /// <summary>상대의 눈길.</summary>
        public const int Look = 200;
        public const int Line = 210;

        /// <summary>첫 공 뒤로 내 공이 가는 길 (옆 당구대). 온 길을 되밟을 때 그 위에 보인다.</summary>
        public const int LineTop = 215;
        public const int BallShadow = 250;
        public const int DropRing = 260;
        public const int Ball = 270;

        /// <summary>옆 당구대의 공에 붙어 도는 무늬.</summary>
        public const int BallDot = 272;

        /// <summary>흰 공이 가서 닿을 자리. 흰 공 바로 곁이면 공에 겹치므로 공보다 앞이다.</summary>
        public const int Ghost = 280;

        /// <summary>맞은 공이 가는 쪽. 짧을 때도, 앞이 다른 공에 막혔을 때도 보여야 한다.</summary>
        public const int Arrow = 290;

        /// <summary>앉은 고양이에 막힌다는 가위표. 앞발이 떨어뜨릴 공의 고리보다 앞이다.</summary>
        public const int Bar = 300;

        /// <summary>뻗은 앞다리. 편마다 한 차례다: 저마다의 가리개가 제 앞다리만 가린다.</summary>
        public const int Arm = 310;

        /// <summary>먼저와 둘째로 맞힐 공의 초크 숫자 (옆 당구대). 앞발에 가리지 않는다.</summary>
        public const int Digit = 330;

        /// <summary>흰 공과 함께 한 번 더를 잃는다는 가위표.</summary>
        public const int Loss = 340;
        public const int Spark = 360;

        /// <summary>칠판과 띠.</summary>
        public const int Panel = 500;

        /// <summary>당점을 고르는 공 (옆 당구대). 점은 그 위의 차례에 있다.</summary>
        public const int TipBall = 505;
        public const int PanelFill = 510;
        public const int PanelTick = 520;
        public const int PanelMark = 530;
        public const int PanelTop = 540;

        /// <summary>엔딩에서 창턱에 돌아와 앉은 고양이. 칠판보다 앞이다.</summary>
        public const int SillCat = 550;

        /// <summary>칠판으로 날아가는 점수.</summary>
        public const int Pip = 560;

        /// <summary>잃은 차례의 발자국으로 날아가는 가위표.</summary>
        public const int PipLoss = 570;

        /// <summary>손짓을 가르치는 앞발.</summary>
        public const int Coach = 580;

        /// <summary>불 꺼진 방 (첫 장면과 엔딩).</summary>
        public const int Dark = 400;
    }
}
