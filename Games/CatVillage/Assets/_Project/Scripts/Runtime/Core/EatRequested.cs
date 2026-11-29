using CatGames.CatVillage.Data;

namespace CatGames.CatVillage.Core
{
    /// <summary>요리 창의 줄 하나에서 Eat 이 눌렸다. 가방의 그 요리 하나를 먹게 해 달라는 요청이다.</summary>
    public readonly struct EatRequested
    {
        public EatRequested(ItemDefinition dish)
        {
            Dish = dish;
        }

        /// <summary>먹으려는 요리의 아이템.</summary>
        public ItemDefinition Dish { get; }
    }
}
