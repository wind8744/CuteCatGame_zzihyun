namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 방에서 할 수 있는 일. Seat 부터 Vote 까지는 각자가 제 것에 하는 일이라 손님이 방장에게 청한다 (번호가 선에 실린다: 바꾸지 않는다).
    /// Course 부터는 방장만 하는 일이다: 손님이 청해도 방장이 받지 않는다 (RoomAnswer.NotHost).
    /// </summary>
    public enum RoomAsk : byte
    {
        None = 0,

        /// <summary>자리를 옮긴다 (a = 자리). 사람이 없는 자리로만 간다.</summary>
        Seat = 1,

        /// <summary>내 털을 고른다 (a = 털).</summary>
        Fur = 2,

        /// <summary>AI 짝꿍을 고른다 (a = 그 AI 의 자리, b = 고양이). 내 팀의 AI 만, 사람이 없는 팀의 AI 는 방장만.</summary>
        Mate = 3,

        /// <summary>준비했다·풀었다 (a = 1·0, b = 내가 본 설정의 도장). 방장에게는 준비가 없다: 시작이 방장의 준비다.</summary>
        Ready = 4,

        /// <summary>결과 뒤의 뜻 (a = RoomVote).</summary>
        Vote = 5,

        /// <summary>코스를 고른다 (a = 코스 번호나 RoomState.AnyCourse). 방장만.</summary>
        Course = 6,

        /// <summary>경기를 시작한다. 방장만.</summary>
        Start = 7,

        /// <summary>경기가 끝났다고 알린다 (a = 이긴 팀 0·1, 이긴 팀 없이 끝났으면 RoomMatch.Voided). 결과로 넘어간다. 방장만.</summary>
        EndMatch = 8,

        /// <summary>
        /// 시작한 경기를 이 기기가 다 열었다 (a = 그 경기 번호의 아래 여덟 비트). 사람이 모두 열어야 경기가 흐른다 (RoomState.IsLive):
        /// 로드가 느린 기기를 두고 먼저 시작하지 않는다.
        /// </summary>
        Loaded = 9,

        /// <summary>협동 (사람들이 AI 팀과 겨루는 경기) 의 AI 를 순한 수준으로 둔다·푼다 (a = 1·0). 방장만.</summary>
        Gentle = 10,
    }
}
