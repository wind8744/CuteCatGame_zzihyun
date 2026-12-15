using CatGames.CatMakja.Sim.Ai;

namespace CatGames.CatMakja.Sim.Headless
{
    /// <summary>자리 하나: 어느 고양이가, 어느 난이도로, 두뇌가 있는지, 무슨 소품을 들었는지.</summary>
    public readonly struct Seat
    {
        public Seat(AiPersona persona, AiLevel level, bool idle, ItemKind item = ItemKind.None, int itemUses = 0)
        {
            Persona = persona;
            Level = level;
            Idle = idle;
            Item = item;
            ItemUses = itemUses;
        }

        public AiPersona Persona { get; }
        public AiLevel Level { get; }

        /// <summary>가만히 있는 두뇌를 앉힌다 (몸은 그 고양이의 것).</summary>
        public bool Idle { get; }
        public ItemKind Item { get; }

        /// <summary>한 턴에 쓰는 횟수. 0 이면 그 소품의 표준값이다.</summary>
        public int ItemUses { get; }
    }
}
