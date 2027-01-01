using System;

namespace CatGames.CatPool.Sim
{
    /// <summary>연습에서 손대는 것 (M2 §5.8). 나머지는 잠근다.</summary>
    [Flags]
    public enum CaromControl
    {
        None = 0,
        Aim = 1,
        Power = 2,
        Tip = 4,
        Seat = 8,
    }
}
