namespace CatGames.CatMakja.Core
{
    /// <summary>온라인 경기 도중에 사람에게 생긴 일. 중계가 알린다.</summary>
    public enum MatchNotice
    {
        /// <summary>다른 사람 (상대든 같은 편이든) 이 나갔거나 끊겨 AI 가 그 자리를 이어받았다. 사람마다 한 번 온다.</summary>
        RivalGone,

        /// <summary>방장과 끊겨 남은 경기를 이 기기에서 혼자 끝낸다.</summary>
        HostGone,
    }
}
