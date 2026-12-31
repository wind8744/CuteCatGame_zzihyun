namespace CatGames.CatPool.Play
{
    /// <summary>한 판의 때 (허브 §4.1).</summary>
    public enum PlayStage
    {
        Opening = 0,

        /// <summary>내가 겨누고 친다. 끝나는 때가 없다.</summary>
        Aim = 1,
        Roll = 2,

        /// <summary>다 멎었다. 앞발이 나오기 전의 정적.</summary>
        Hush = 3,
        Tap = 4,

        /// <summary>내가 자리를 고른다. 끝나는 때가 없다.</summary>
        Seat = 5,
        RivalThink = 6,
        RivalAim = 7,
        RivalSeat = 8,
        Over = 9,

        /// <summary>둘이서만 있다: 차례가 넘어갔고, 폰을 받은 쪽이 누르기를 기다린다. 끝나는 때가 없다.</summary>
        Pass = 10,
    }
}
