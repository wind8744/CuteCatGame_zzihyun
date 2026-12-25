namespace CatGames.CatMakja.AutoDuel
{
    /// <summary>자동 대전에서 이 프로세스가 맡는 일.</summary>
    public enum DuelRole
    {
        /// <summary>방을 만들고 (코드 = 포트) 경기를 시작한다.</summary>
        Host = 0,

        /// <summary>그 코드로 들어가 준비한다.</summary>
        Guest = 1,

        /// <summary>대전하지 않고 이 빌드의 결정성과 비용만 잰다 (DuelProbe).</summary>
        Probe = 2,
    }
}
