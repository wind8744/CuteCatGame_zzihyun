using CatGames.Core;

namespace CatGames.CatPool.Progress
{
    /// <summary>
    /// 지금 화면에 보일 털, 초크, 천. 고른 것 (LooksChoice) 에서 아직 얻지 않은 색을 뺀 것이다: 밤의 저장만 잃은 기기에서도 못 얻은 색이 보이지 않는다.
    /// 고른 것은 고치지 않으므로 다시 얻으면 돌아온다.
    /// </summary>
    public readonly struct WornLooks
    {
        public WornLooks(FurChoice fur, ChalkChoice chalk, ClothChoice cloth)
        {
            Fur = fur;
            Chalk = chalk;
            Cloth = cloth;
        }

        public FurChoice Fur { get; }
        public ChalkChoice Chalk { get; }
        public ClothChoice Cloth { get; }

        public static WornLooks Of(LooksChoice choice, NightBook night, OneShotBook oneShots)
        {
            return new WornLooks(
                choice.Fur,
                EarnedLooks.Has(choice.Chalk, night) ? choice.Chalk : ChalkChoice.Blue,
                EarnedLooks.Has(choice.Cloth, night, oneShots) ? choice.Cloth : ClothChoice.Green);
        }

        /// <summary>등록된 저장에서 읽는다.</summary>
        public static WornLooks Now()
        {
            return Of(Services.Get<LooksChoice>(), Services.Get<NightBook>(), Services.Get<OneShotBook>());
        }
    }
}
