using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Core
{
    /// <summary>가져갈 소품을 골랐다: 대진 카드의 소품 줄, 또는 결과 카드의 소품 칩.</summary>
    public readonly struct ItemPicked
    {
        public ItemPicked(ItemKind kind)
        {
            Kind = kind;
        }

        public ItemKind Kind { get; }
    }
}
