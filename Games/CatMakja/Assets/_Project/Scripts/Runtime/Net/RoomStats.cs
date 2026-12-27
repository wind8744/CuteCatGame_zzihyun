namespace CatGames.CatMakja.Net
{
    /// <summary>방 하나의 통계. 화면에 닿지 않는다: 조용히 버린 것이 보이게 센다.</summary>
    public sealed class RoomStats
    {
        /// <summary>읽을 수 없어 버린 메시지: 모자람, 남는 바이트, 범위 밖의 값이 든 상태.</summary>
        public int Broken { get; internal set; }

        /// <summary>모르는 종류, 이 역할이 받지 않는 종류.</summary>
        public int Unknown { get; internal set; }

        /// <summary>방 안에 없는 기기의 청, 거절한 기기가 더 보낸 것, 두 번째 인사.</summary>
        public int Unwelcome { get; internal set; }

        /// <summary>방장이 받지 않은 청 (답은 보냈다): 찬 자리, 남의 것, 방장만 하는 일, 범위 밖의 값.</summary>
        public int Rejected { get; internal set; }

        /// <summary>이미 본 것보다 옛 상태.</summary>
        public int Stale { get; internal set; }

        /// <summary>방장이 보낸 상태와 손님이 받아 넣은 상태.</summary>
        public int StatesSent { get; internal set; }
        public int StatesApplied { get; internal set; }

        /// <summary>방장이 받지 않은 인사, 오래 말이 없어 자리를 비운 손님, 나간 손님.</summary>
        public int TurnedAway { get; internal set; }
        public int Dropped { get; internal set; }
        public int Departed { get; internal set; }

        /// <summary>너무 잦아 넣지 않은 청, 끊은 연결 (받지 않았거나 내보낸 기기).</summary>
        public int Throttled { get; internal set; }
        public int Kicked { get; internal set; }

        /// <summary>인사 없이 (또는 읽을 수 없는 인사만 보내고) 이어져 있다가 기한이 지나 끊은 연결.</summary>
        public int Unmet { get; internal set; }
    }
}
