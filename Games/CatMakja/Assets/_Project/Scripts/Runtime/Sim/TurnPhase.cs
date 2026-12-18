namespace CatGames.CatMakja.Sim
{
    /// <summary>턴의 단계. 준비 동안 깃발 고양이는 묶여 있고 시계가 서 있다 (허브 §4.2).</summary>
    public enum TurnPhase : byte
    {
        Prep = 0,
        Run = 1,
        Done = 2,
    }
}
