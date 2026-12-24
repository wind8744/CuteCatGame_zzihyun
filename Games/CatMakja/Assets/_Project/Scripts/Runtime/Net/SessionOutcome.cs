namespace CatGames.CatMakja.Net
{
    /// <summary>세션이 끝난 까닭.</summary>
    public enum SessionOutcome : byte
    {
        None = 0,

        /// <summary>턴이 끝났고 방장이 확정한 기록이 Result 에 있다.</summary>
        Finished,

        /// <summary>방장과 끊겨 혼자 끝냈다. Result 는 이 기기만의 것이다.</summary>
        FinishedAlone,

        /// <summary>내 자리를 AI 가 넘겨받았다 (끊긴 것으로 판정됐다). 방으로 돌아간다.</summary>
        Replaced,

        /// <summary>확정 해시가 어긋났다. Desync 에 프레임과 두 해시가 있다. 모든 기기가 이 경기를 접는다.</summary>
        Desync,

        /// <summary>프레임 0 해시가 달라 시작하지 않았다 (차림이나 데이터가 다르다).</summary>
        SetupMismatch,

        /// <summary>시작하기 전에 방장과 끊겼다.</summary>
        HostLost,

        /// <summary>내가 나갔다.</summary>
        Left,
    }
}
