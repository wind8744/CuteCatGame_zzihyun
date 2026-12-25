namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 링크를 지나는 메시지의 첫 바이트 (M2 §3.6): 위 두 비트가 층, 아래 여섯 비트가 그 층 안의 종류다.
    /// 층이 받는 주인을 가른다: 링크의 것은 링크가 스스로 쓰고, 경기의 것은 그 턴의 세션에, 방의 것은 방에 간다.
    /// 비신뢰 길로 온 메시지는 첫 바이트 뒤에 시각 머리 (PeerClock.HeaderBytes) 가 있고, 경기의 메시지는 그 뒤에 턴 번호 한 바이트가 있다.
    /// </summary>
    internal static class Wire
    {
        public const int LayerShift = 6;
        public const int KindMask = 0x3F;

        /// <summary>링크: 살아 있음과 시계 (Probe), 이모트 (Emote), 소품 고르기 (Pick). 세션과 방이 없어도 링크가 사는 동안 오간다.</summary>
        public const int LinkLayer = 0;

        /// <summary>경기: 턴 안의 규약 (MessageKind). 턴 번호를 싣는다.</summary>
        public const int MatchLayer = 1;

        /// <summary>방: 자리, 준비 (S6). 턴 중에도 방에 닿는다.</summary>
        public const int RoomLayer = 2;

        /// <summary>링크 층의 종류: 시각 머리만 있는 빈 묶음 (비신뢰).</summary>
        public const int LinkProbe = 1;

        /// <summary>링크 층의 종류: 이모트 (비신뢰). 시각 머리 뒤에 보낸 기기와 이모트가 한 바이트씩 있다 (EmoteLine).</summary>
        public const int LinkEmote = 2;

        /// <summary>링크 층의 종류: 소품 고르기의 상태 (비신뢰). 시각 머리 뒤에 판 번호, 사람, 상태, 고른 것, 차례 번호가 있다 (PickLine).</summary>
        public const int LinkPick = 3;

        public static int Head(int layer, int kind)
        {
            return (layer << LayerShift) | (kind & KindMask);
        }
    }
}
