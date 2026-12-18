using CatGames.CatMakja.Core;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Stickers;

namespace CatGames.CatMakja.Match
{
    /// <summary>승패가 정해진 경기 하나: 조건과 두 기록. MatchLedger 가 적는다.</summary>
    public struct MatchReport
    {
        public MatchPlan Plan { get; set; }
        public TurnRecord Ours { get; set; }
        public TurnRecord Theirs { get; set; }
        public bool PlayerWon { get; set; }

        /// <summary>내가 들고 있던 소품.</summary>
        public ItemKind Item { get; set; }

        /// <summary>이 경기에서 한 솜씨와 사고.</summary>
        public StickerSet Stickers { get; set; }

        /// <summary>오늘의 골목이면 그 경기를 시작한 날. 아니면 없음이다. 자정을 넘겨 끝나도 시작한 날의 것이다.</summary>
        public CalendarDay Day { get; set; }
    }
}
