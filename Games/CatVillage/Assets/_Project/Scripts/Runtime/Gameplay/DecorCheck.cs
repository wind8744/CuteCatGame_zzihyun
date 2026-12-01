namespace CatGames.CatVillage.Gameplay
{
    /// <summary>가구를 그 칸에 놓을 수 있는가의 답. 앞의 것부터 본다.</summary>
    public enum DecorCheck
    {
        /// <summary>놓을 수 있다.</summary>
        Ok = 0,

        /// <summary>가구가 아니다 (null, 빈 글자, 모르는 id).</summary>
        UnknownItem = 1,

        /// <summary>격자 밖이거나 바닥이 아니다 (벽, 시설, 넓히기 전의 새 방).</summary>
        NotFloor = 2,

        /// <summary>비워 두는 칸이다.</summary>
        KeepClear = 3,

        /// <summary>이미 조각이 있다.</summary>
        Occupied = 4,

        /// <summary>놓으면 문에서 닿던 칸이 닿지 않게 된다.</summary>
        BlocksPath = 5,
    }
}
