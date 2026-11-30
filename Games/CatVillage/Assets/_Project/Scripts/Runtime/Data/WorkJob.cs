namespace CatGames.CatVillage.Data
{
    /// <summary>맡길 수 있는 일의 종류. 값이 에셋에 적힌다. 지우거나 번호를 바꾸지 않고 끝에만 붙인다.</summary>
    public enum WorkJob
    {
        /// <summary>밭에 물 주기.</summary>
        Water = 0,

        /// <summary>동물 돌보기.</summary>
        Ranch = 1,

        /// <summary>낚시와 채집.</summary>
        Gather = 2,
    }
}
