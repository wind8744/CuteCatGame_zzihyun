namespace CatGames.CatVillage.Core
{
    /// <summary>주민 옆에 왔다. 그 주민과 대화(고른 것이 수확물이면 선물)를 시작해 달라는 요청이다.</summary>
    public readonly struct TalkRequested
    {
        public TalkRequested(string residentId)
        {
            ResidentId = residentId;
        }

        /// <summary>주민의 id (CatDefinition 의 코드 이름).</summary>
        public string ResidentId { get; }
    }
}
