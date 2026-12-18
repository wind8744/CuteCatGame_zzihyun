using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Match
{
    /// <summary>연습 장면 하나의 배치: 내 자리와, 있으면 다른 고양이 하나.</summary>
    public struct PracticeSetup
    {
        /// <summary>내가 깃발을 들고 달리는 장면인가. 아니면 다른 고양이가 달리고 내가 막는다.</summary>
        public bool PlayerRuns { get; set; }
        public float PlayerX { get; set; }
        public float PlayerY { get; set; }

        /// <summary>함께 나오는 고양이의 체급. 혼자 하는 장면이면 null 이다.</summary>
        public CatSpec Other { get; set; }
        public float OtherX { get; set; }
        public float OtherY { get; set; }

        /// <summary>다른 고양이가 졸고 있는가 (맞을 때까지 서 있다).</summary>
        public bool IsOtherAsleep { get; set; }

        /// <summary>다른 고양이가 움직이기까지 서 있는 시간 (초).</summary>
        public float OtherWaits { get; set; }
        public uint Seed { get; set; }
    }
}
