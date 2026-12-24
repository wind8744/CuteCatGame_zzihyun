namespace CatGames.CatMakja.Net
{
    /// <summary>턴 하나의 세션이 지나는 구간.</summary>
    public enum SessionPhase : byte
    {
        /// <summary>아직 Host 나 Join 을 부르지 않았다.</summary>
        Idle = 0,

        /// <summary>턴 장벽: 차림을 주고받고 프레임 0 해시를 견주고 시작 순간을 기다린다.</summary>
        Barrier,

        /// <summary>프레임이 흐른다 (시작 순간 전의 기다림, 끝난 뒤 방장의 확정을 기다리는 동안 포함).</summary>
        Running,

        /// <summary>끝났다. Outcome 이 까닭이다.</summary>
        Ended,
    }
}
