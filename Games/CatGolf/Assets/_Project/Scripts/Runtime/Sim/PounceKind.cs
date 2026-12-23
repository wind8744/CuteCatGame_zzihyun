namespace CatGames.CatGolf.Sim
{
    /// <summary>덮치기의 두 가지.</summary>
    public enum PounceKind
    {
        /// <summary>안 썼다.</summary>
        None,

        /// <summary>그냥 놓았다. 공이 그 자리에 선다.</summary>
        Catch,

        /// <summary>당겼다 놓았다. 그 순간의 빠르기로 방향만 바꾼다.</summary>
        Bat,
    }
}
