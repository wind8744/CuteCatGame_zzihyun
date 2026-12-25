namespace CatGames.CatMakja.Core
{
    /// <summary>온라인 경기를 끝까지 가지 못하고 접은 까닭. 화면이 한 줄로 알린다.</summary>
    public enum FoldCause
    {
        /// <summary>연결이 끊겼다 (시작하기 전에 방장을 잃은 것도 여기다).</summary>
        Disconnected,

        /// <summary>오래 닿지 않아 내 자리를 AI 가 넘겨받았다.</summary>
        Replaced,

        /// <summary>두 기기의 판이 어긋났다.</summary>
        Desync,

        /// <summary>두 기기의 차림이 달라 시작하지 못했다 (판이 다른 빌드).</summary>
        Mismatch,
    }
}
