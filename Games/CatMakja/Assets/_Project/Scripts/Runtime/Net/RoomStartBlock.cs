namespace CatGames.CatMakja.Net
{
    /// <summary>지금 경기를 시작하지 못하는 까닭. None 이면 방장이 시작할 수 있다.</summary>
    public enum RoomStartBlock : byte
    {
        None = 0,

        /// <summary>방장이 아니다.</summary>
        NotHost,

        /// <summary>방 단계가 아니다 (경기 중, 결과).</summary>
        WrongPhase,

        /// <summary>사람이 모자란다.</summary>
        NeedPeople,

        /// <summary>아직 열지 않은 모양이다: 지금은 팀마다 사람 하나 (1:1) 만 시작한다. 2:2 와 협동은 뒤에 연다.</summary>
        ModeClosed,

        /// <summary>준비하지 않은 손님이 있다.</summary>
        NotReady,

        /// <summary>손님과의 지연을 아직 재지 못했다 (들어온 직후의 잠깐).</summary>
        Measuring,
    }
}
