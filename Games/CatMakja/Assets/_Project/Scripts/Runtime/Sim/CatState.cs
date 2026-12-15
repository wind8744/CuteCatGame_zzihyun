namespace CatGames.CatMakja.Sim
{
    /// <summary>고양이의 몸 상태.</summary>
    public enum CatState : byte
    {
        Free = 0,
        Windup = 1,
        Charge = 2,
        Lunge = 3,
        Recover = 4,
        Air = 5,
        Roll = 6,
        GetUp = 7,
        Carried = 8,
    }
}
