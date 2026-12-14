namespace CatGames.CatVillage.Core
{
    /// <summary>애완동물에게 한 동작이 낸 안내의 종류. 화면의 글자는 UI 가 정한다.</summary>
    public enum PetNoticeKind
    {
        /// <summary>야생의 것을 먹이 없이 동작했다.</summary>
        Hungry = 0,

        /// <summary>야생의 것이 먹었다 (Value = 진행, Max = 필요한 수).</summary>
        Liked = 1,

        /// <summary>친구가 됐고 따라온다.</summary>
        Befriended = 2,

        /// <summary>친구가 됐고 집으로 갔다.</summary>
        BefriendedHome = 3,

        /// <summary>친구가 먹었다 (Value = 하트, Max = 하트의 상한).</summary>
        Fed = 4,

        /// <summary>오늘 이미 먹였다. 아무것도 바뀌지 않았다.</summary>
        AlreadyFed = 5,

        /// <summary>그 종이 먹지 않는 것을 골랐다. 아무것도 바뀌지 않았다.</summary>
        NotFood = 6,

        /// <summary>시무룩해서 따라오지 않는다.</summary>
        Sulking = 7,

        /// <summary>이제 따라온다.</summary>
        Follows = 8,

        /// <summary>이제 집에 있는다.</summary>
        Stays = 9,

        /// <summary>쓰다듬었다 (Value = 하트, Max = 하트의 상한).</summary>
        Hearts = 10,
    }
}
