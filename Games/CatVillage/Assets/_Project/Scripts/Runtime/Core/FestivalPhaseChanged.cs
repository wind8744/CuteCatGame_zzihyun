namespace CatGames.CatVillage.Core
{
    /// <summary>축제의 단계가 바뀌었다. 씬이 뜬 뒤의 첫 시계에는 바뀌지 않았어도 한 번 온다.</summary>
    public readonly struct FestivalPhaseChanged
    {
        public FestivalPhaseChanged(FestivalPhase phase)
        {
            Phase = phase;
        }

        public FestivalPhase Phase { get; }
    }
}
