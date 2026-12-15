using CatGames.CatMakja.Sim.Stickers;

namespace CatGames.CatMakja.Core
{
    /// <summary>방금 끝난 경기로 새로 생긴 것. 결과 카드가 알린다. 없으면 전부 비어 있다.</summary>
    public struct MatchNews
    {
        /// <summary>처음 얻은 스티커들.</summary>
        public StickerSet Stickers { get; set; }

        /// <summary>코스 기록을 깼는가. 첫 기록은 알리지 않는다 (견줄 것이 없다).</summary>
        public bool IsRunRecord { get; set; }
        public bool IsHoldRecord { get; set; }

        /// <summary>깬 기록: 뚫은 시간과 막은 시간 (1/60 s).</summary>
        public int RunTicks { get; set; }
        public int HoldTicks { get; set; }

        /// <summary>매운맛 리그를 방금 다 이겼다.</summary>
        public bool IsCrowned { get; set; }

        /// <summary>오늘의 골목에서 그날의 첫 승리로 발도장이 찍혔다.</summary>
        public bool IsStamped { get; set; }

        public bool IsEmpty => Stickers.IsEmpty && !IsRunRecord && !IsHoldRecord && !IsCrowned && !IsStamped;
    }
}
