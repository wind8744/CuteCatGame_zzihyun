namespace CatGames.CatMakja.Sim
{
    /// <summary>체급 (허브 §7.2 의 몸무게와 걷기 배율). SO_CatClass_* 에서 복사해 온다.</summary>
    public sealed class CatSpec
    {
        public string Name { get; set; }
        public float Weight { get; set; }
        public float SpeedScale { get; set; }
    }
}
