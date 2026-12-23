namespace CatGames.CatGolf.Sim
{
    /// <summary>한 틱의 고양이.</summary>
    public struct CatState
    {
        public double X { get; set; }
        public double Y { get; set; }
        public CatMode Mode { get; set; }

        /// <summary>이번 타에 캣닢을 밟았나.</summary>
        public bool HasCatnip { get; set; }
    }
}
