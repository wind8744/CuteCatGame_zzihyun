using System;

namespace CatGames.CatGolf.Sim
{
    /// <summary>한 틱에 공에 닿은 것. 소리와 연출, 미리보기의 "튕김" 이 읽는다.</summary>
    [Flags]
    public enum BallTouch
    {
        None = 0,
        HighWall = 1,
        LowWall = 2,
        Mochi = 4,
        Nabi = 8,
        Kkami = 16,
        Box = 32,

        /// <summary>내 고양이가 덮쳤다.</summary>
        Paw = 64,
    }
}
