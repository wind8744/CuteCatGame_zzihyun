namespace CatGames.CatPool.Bots
{
    /// <summary>옆 당구대의 자리 버릇 (M2 §4). 사구는 놓친 뒤에, 삼구는 샷마다 치기 전에 한 번 고른다.</summary>
    public enum CaromSeatHabit
    {
        /// <summary>안 옮긴다.</summary>
        Stay = 0,

        /// <summary>시계 방향으로 한 칸. 상대의 자리는 건너뛴다.</summary>
        Clockwise = 1,

        /// <summary>사구: 상대가 둘째로 맞힐 공을 찜하는 가장 가까운 자리. 없으면 그대로.</summary>
        Claim = 2,

        /// <summary>삼구: 제가 칠 샷이 가장 잘 되는 자리.</summary>
        Best = 3,

        /// <summary>되는 대로. 자리의 힘을 재는 데만 쓴다.</summary>
        Random = 4,

        /// <summary>사구: 자리마다 상대의 다음 샷과 그 뒤의 제 샷까지 내다본다. 자리의 힘을 재는 데만 쓴다.</summary>
        LookAhead = 5,
    }
}
