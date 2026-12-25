namespace CatGames.CatMakja.AutoDuel
{
    /// <summary>자동 대전의 지금 단계.</summary>
    public enum DuelPhase
    {
        /// <summary>이 빌드의 목록과 지문을 읽는 중.</summary>
        Preparing = 0,

        /// <summary>방을 만들거나 들어가는 중.</summary>
        Entering,

        /// <summary>방에서 준비와 시작을 기다린다.</summary>
        Lobby,

        /// <summary>경기를 차리는 중 (씬이 열린다).</summary>
        Opening,

        /// <summary>경기 중.</summary>
        Playing,

        /// <summary>결과에서 다음 판을 기다린다.</summary>
        Result,

        /// <summary>끝났다. 판정이 정해졌다.</summary>
        Done,
    }
}
