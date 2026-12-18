namespace CatGames.CatMakja.Sim
{
    /// <summary>골목을 스스로 지나다니는 것. 누구의 편도 아니다.</summary>
    public enum MoverKind : byte
    {
        /// <summary>생선 시장의 장화.</summary>
        Boot = 0,

        /// <summary>거실의 순찰 청소기.</summary>
        Patrol = 1,

        /// <summary>변형 규칙 "거대 털실".</summary>
        GiantYarn = 2,
    }
}
