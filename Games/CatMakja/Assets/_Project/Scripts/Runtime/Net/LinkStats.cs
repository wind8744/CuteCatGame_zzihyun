namespace CatGames.CatMakja.Net
{
    /// <summary>링크 하나의 통계. 화면에 닿지 않는다: 진짜 전송에 붙였을 때 (S3b) 조용히 버려지는 것이 보이게 센다.</summary>
    public sealed class LinkStats
    {
        /// <summary>전송에 넘긴 묶음과 바이트 (두 길 모두).</summary>
        public int PacketsSent { get; internal set; }
        public long BytesSent { get; internal set; }

        /// <summary>받은 묶음, 그 가운데 읽을 수 없던 것 (모자람, 모르는 층이나 종류), 별 모양이 아닌 곳에서 온 것.</summary>
        public int PacketsReceived { get; internal set; }
        public int Broken { get; internal set; }
        public int Stray { get; internal set; }

        /// <summary>받을 세션이 없어 든 신뢰 메시지, 뒤에 세션에 넘긴 것, 기한이 지나 버린 것, 한도를 넘어 버린 것.</summary>
        public int Held { get; internal set; }
        public int HeldDelivered { get; internal set; }
        public int HeldExpired { get; internal set; }
        public int HeldEvicted { get; internal set; }

        /// <summary>받을 세션이 없어 버린 것: 다른 턴의 비신뢰 묶음, 방금 끝난 턴의 늦은 메시지, 들을 방이 없는 방의 메시지.</summary>
        public int OffTurnDropped { get; internal set; }
        public int StaleDropped { get; internal set; }
        public int RoomDropped { get; internal set; }

        /// <summary>신뢰 줄: 창이 차서 다시 보낸 횟수, 다시 보내도 소용없어 버린 것 (너무 큼, 받는 쪽 없음), 한도를 넘어 받지 않은 것, 가장 길었던 줄.</summary>
        public int ReliableRetries { get; internal set; }
        public int ReliableDropped { get; internal set; }
        public int ReliableOverflowed { get; internal set; }
        public int LongestQueue { get; internal set; }

        /// <summary>신뢰 줄: 새 상태에 밀려 보내지 않은 옛 상태, 몫이 차서 잃은 것으로 본 상대.</summary>
        public int ReliableReplaced { get; internal set; }
        public int Clogged { get; internal set; }

        /// <summary>링크가 스스로 보낸 빈 묶음 (살아 있음).</summary>
        public int KeepAlives { get; internal set; }

        /// <summary>이모트: 이 기기가 낸 것, 받아서 알린 것, 방장으로서 넘긴 것, 버린 것 (너무 잦음, 모르는 값, 있을 수 없는 보낸 이).</summary>
        public int EmotesSent { get; internal set; }
        public int EmotesHeard { get; internal set; }
        public int EmotesRelayed { get; internal set; }
        public int EmotesDropped { get; internal set; }

        /// <summary>
        /// 소품 고르기: 보낸 묶음 (되풀이까지), 표를 바꾼 것, 버린 것 (모르는 값, 있을 수 없는 보낸 이, 잠근 뒤의 번복),
        /// 닫힌 뒤나 다른 경기의 것 (되풀이하던 상대가 아직 모르고 보낸 것이라 흔하다).
        /// </summary>
        public int PicksSent { get; internal set; }
        public int PicksHeard { get; internal set; }
        public int PicksDropped { get; internal set; }
        public int PicksLate { get; internal set; }
    }
}
