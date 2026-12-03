namespace CatGames.CatVillage.Gameplay
{
    /// <summary>먹이 하나의 결과.</summary>
    public enum PetFeedResult
    {
        /// <summary>그날 이미 먹였다. 아무것도 바뀌지 않았다.</summary>
        AlreadyFed = 0,

        /// <summary>야생의 것이 먹었다. 아직 친구가 아니다.</summary>
        Liked = 1,

        /// <summary>이 먹이로 친구가 됐다.</summary>
        Befriended = 2,

        /// <summary>친구가 먹었다.</summary>
        Fed = 3,
    }
}
