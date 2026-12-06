namespace CatGames.CatVillage.Data
{
    /// <summary>도감의 분류가 칸을 채우는 방식. 값이 에셋에 적힌다. 지우거나 번호를 바꾸지 않고 끝에만 붙인다.</summary>
    public enum AlmanacCategoryKind
    {
        /// <summary>아이템의 목록. 가방에 한 번이라도 들어온 것이 채워진다.</summary>
        Items = 0,

        /// <summary>애완동물의 종. 친구가 된 것이 채워진다.</summary>
        Pets = 1,

        /// <summary>주민. 만난 주민과 알아낸 좋아하는 선물이 채워진다.</summary>
        Residents = 2,
    }
}
