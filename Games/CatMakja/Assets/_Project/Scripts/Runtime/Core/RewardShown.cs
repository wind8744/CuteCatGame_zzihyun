using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Core
{
    /// <summary>새 소품을 얻었다. 얻은 카드를 띄운다.</summary>
    public readonly struct RewardShown
    {
        public RewardShown(ItemKind item)
        {
            Item = item;
        }

        public ItemKind Item { get; }
    }
}
