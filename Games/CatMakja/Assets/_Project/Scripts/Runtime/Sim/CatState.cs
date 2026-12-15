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

        /// <summary>소품을 쓰는 동작: 던지고, 놓고, 올라타는 시동. 이때 맞으면 소품이 날아간다.</summary>
        Use = 9,

        /// <summary>용수철 발판으로 나는 중. 맞지 않고, 고양이와 낮은 장애물을 넘는다.</summary>
        Fly = 10,

        /// <summary>오이에 놀라 뒤로 뛰고 굳은 동안.</summary>
        Startle = 11,

        /// <summary>로봇 청소기를 탔다.</summary>
        Ride = 12,

        /// <summary>청소기로 벽에 박아 어질하다.</summary>
        Dizzy = 13,

        /// <summary>빈 곳으로 떨어졌다가 안전한 자리에 다시 서기까지. 누구와도 닿지 않는다.</summary>
        Fall = 14,
    }
}
