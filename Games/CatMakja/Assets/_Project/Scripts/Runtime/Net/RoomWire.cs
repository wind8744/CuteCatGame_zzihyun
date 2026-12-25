namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 방 층의 메시지 (M2 §3.7). 모두 신뢰 길로 간다. 방장이 진실을 쥔다: 손님은 청하고 (Ask), 방장은 검사해 상태를 통째로 돌린다 (State).
    /// <para>Hello (손님 → 방장): 규약 번호 1, 시뮬 지문 4, 목록 지문 4, 소수 부류 4, 빌드 번호 4, 털 1.</para>
    /// <para>Ask (손님 → 방장): 청 번호 1, 일 1 (RoomAsk), 값 둘 1 + 1.</para>
    /// <para>State (방장 → 손님): 그 손님의 마지막 청 번호 1, 그 답 1 (RoomAnswer), 방의 상태 (RoomState.Write).</para>
    /// <para>Refuse (방장 → 손님): 까닭 1 (RoomEnd), 방장의 빌드 번호 4.</para>
    /// </summary>
    internal static class RoomWire
    {
        /// <summary>방 규약의 번호. 메시지의 모양이나 규칙이 바뀌면 올린다: 다른 번호끼리는 방에서 만나지 않는다.</summary>
        public const int Version = 2;

        public const int Hello = 1;
        public const int Ask = 2;
        public const int State = 3;
        public const int Refuse = 4;

        /// <summary>선 위에서 "없음" (AI 의 자리, 사람 자리의 짝꿍).</summary>
        public const int Nobody = 255;
    }
}
