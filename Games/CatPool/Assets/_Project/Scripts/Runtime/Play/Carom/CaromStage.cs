namespace CatGames.CatPool.Play
{
    /// <summary>옆 당구대의 한 판의 때 (M2 §5.7).</summary>
    public enum CaromStage
    {
        Opening = 0,

        /// <summary>사람이 겨누고 당점을 고르고 친다. 끝나는 때가 없다.</summary>
        Aim = 1,
        Roll = 2,

        /// <summary>다 멎었다. 앞발이 나오기 전의 정적.</summary>
        Hush = 3,

        /// <summary>놓친 사람이 자리를 고른다. 끝나는 때가 없다.</summary>
        Seat = 4,
        RivalSeat = 5,

        /// <summary>두 고양이가 공을 끌어온다.</summary>
        Paws = 6,

        /// <summary>상대의 답을 기다린다. 보통은 구르는 동안 끝나 있다.</summary>
        RivalThink = 7,
        RivalAim = 8,
        Over = 9,

        /// <summary>둘이서만 있다: 차례가 넘어갔고, 폰을 받은 쪽이 누르기를 기다린다. 끝나는 때가 없다.</summary>
        Pass = 10,
    }
}
