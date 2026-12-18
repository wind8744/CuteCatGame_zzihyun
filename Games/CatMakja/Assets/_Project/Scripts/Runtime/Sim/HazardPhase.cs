namespace CatGames.CatMakja.Sim
{
    /// <summary>되풀이하는 장치의 때: 쉼, 예고, 작동.</summary>
    public enum HazardPhase : byte
    {
        Idle = 0,
        Warn = 1,
        Active = 2,
    }
}
