using CatGames.CatMakja.Sim.Ai;

namespace CatGames.CatMakja.Sim.Headless
{
    /// <summary>보고의 한 묶음에서 누가 무슨 소품을 드는가: 플레이어 자리의 소품 하나, 나머지는 대표 소품이거나 빈손.</summary>
    public readonly struct Loadout
    {
        private readonly bool _othersBring;

        public Loadout(string label, ItemKind player, bool othersBring)
        {
            Label = label;
            Player = player;
            _othersBring = othersBring;
        }

        /// <summary>지표 이름의 앞에 붙는다. 소품 없는 묶음은 비어 있다.</summary>
        public string Label { get; }
        public ItemKind Player { get; }

        /// <summary>그 자리가 드는 소품. 플레이어 자리는 주인공과 사람 흉내 두뇌다.</summary>
        public ItemKind For(AiPersona persona)
        {
            if (persona.Name == BalanceReport.Hero || persona.IsHuman) return Player;
            return _othersBring ? persona.Item : ItemKind.None;
        }
    }
}
