namespace CatGames.CatPool.Editor
{
    /// <summary>한 수 하나에서 잰 것 (허브 §9 의 합격 기준마다 하나). 도장에 이대로 적힌다.</summary>
    internal sealed class OneShotMeasure
    {
        /// <summary>손으로 되는 답 (이웃 아홉 칸이 모두 답) 인가.</summary>
        public bool IsRobust { get; set; }

        /// <summary>손으로 되는 답이 있는 자리의 수.</summary>
        public int Seats { get; set; }

        /// <summary>답을 아는 손 (0.4도, 6 %) 이 풀 %.</summary>
        public double Hand { get; set; }

        /// <summary>자리, 각도, 세기를 아무렇게나 골라 풀 %.</summary>
        public double Blind { get; set; }

        /// <summary>보이는 대로 치는 봇이 풀 %. 처음 앉은 자리와 봇의 눈에 가장 좋은 자리 가운데 큰 쪽이다.</summary>
        public double Naive { get; set; }

        /// <summary>내 고양이 없이 손으로 되는 답의 수. "받기" 는 손으로 되는 바로 넣기의 수다.</summary>
        public int WithoutCat { get; set; }

        /// <summary>답의 길이 그 묶음의 것을 쓰나.</summary>
        public bool UsesKind { get; set; }

        /// <summary>답의 길에서 공끼리 부딪힌 수.</summary>
        public int Knocks { get; set; }

        /// <summary>흰 공이 처음 맞히기 전에 닿은 쿠션. 미리보기의 선이 첫 쿠션까지라 하나만 있어도 눈으로 이어야 한다. 기준은 없고 고를 때 본다.</summary>
        public int CueCushions { get; set; }

        /// <summary>색 공이 닿은 쿠션. 기준은 없고 고를 때 본다.</summary>
        public int BallCushions { get; set; }

        /// <summary>멎기까지의 초.</summary>
        public double Seconds { get; set; }
    }
}
