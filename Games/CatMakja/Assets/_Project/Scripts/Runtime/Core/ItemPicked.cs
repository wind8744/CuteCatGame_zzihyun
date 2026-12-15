using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Core
{
    /// <summary>대진 카드에서 가져갈 소품을 눌렀다.</summary>
    public readonly struct ItemPicked
    {
        public ItemPicked(ItemKind kind)
        {
            Kind = kind;
        }

        public ItemKind Kind { get; }
    }
}
