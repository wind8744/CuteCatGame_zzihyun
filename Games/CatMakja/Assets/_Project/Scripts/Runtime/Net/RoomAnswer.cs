namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 방의 일을 청한 결과. Ok 부터 Invalid 까지와 Busy 는 방장이 손님에게 답하는 값이라 (선으로 나간다) 번호를 바꾸지 않는다.
    /// Sent 는 이 기기 안에서만 쓴다.
    /// </summary>
    public enum RoomAnswer : byte
    {
        /// <summary>됐다 (방장이 받아 방의 상태에 넣었다).</summary>
        Ok = 0,

        /// <summary>방 안에 있지 않다.</summary>
        NotJoined = 1,

        /// <summary>방장만 하는 일이다.</summary>
        NotHost = 2,

        /// <summary>지금 단계에서는 못 한다 (경기 중에 자리 옮기기, 방에서 한 판 더).</summary>
        WrongPhase = 3,

        /// <summary>준비한 뒤라 바꾸지 못한다. 준비를 풀고 바꾼다.</summary>
        Locked = 4,

        /// <summary>그 자리에 이미 사람이 있다.</summary>
        SeatTaken = 5,

        /// <summary>그 고양이는 다른 사람의 짝꿍이다.</summary>
        MateTaken = 6,

        /// <summary>내 것이 아니다 (남의 팀의 짝꿍, 사람이 앉은 자리).</summary>
        NotYours = 7,

        /// <summary>내가 본 설정이 옛것이다 (준비하는 사이 설정이 바뀌었다). 새 상태를 보고 다시 준비한다.</summary>
        Stale = 8,

        /// <summary>값이 범위 밖이다.</summary>
        Invalid = 9,

        /// <summary>방장에게 보냈다. 답은 Room.Answered 와 방의 상태로 온다.</summary>
        Sent = 10,

        /// <summary>
        /// 지금은 못 받는다. 조금 뒤에 다시 한다. 이 기기의 보내는 줄이 찼을 때 (보내지 못했다) 와, 방장이 너무 잦은 청을 넣지 않았을 때 (S7c 부터
        /// 방장의 답으로 선을 건너온다) 둘 다 이 값이다.
        /// </summary>
        Busy = 11,
    }
}
