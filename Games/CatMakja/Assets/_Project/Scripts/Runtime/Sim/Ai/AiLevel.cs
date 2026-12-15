namespace CatGames.CatMakja.Sim.Ai
{
    /// <summary>난이도. 판단의 질만 바꾼다 (허브 §10.3). SO_AiLevel_* 에서 복사해 온다.</summary>
    public sealed class AiLevel
    {
        public string Name { get; set; }
        public float ReactAdd { get; set; }
        public float AimScale { get; set; }
        public float MistakeScale { get; set; }
        public float EagerScale { get; set; }
    }
}
