using CatGames.CatMakja.Sim.Ai;

namespace CatGames.CatMakja.Sim.Headless
{
    /// <summary>자리 하나: 어느 고양이가, 어느 난이도로, 두뇌가 있는지, 무슨 소품을 들었는지.</summary>
    public readonly struct Seat
    {
        public Seat(AiPersona persona, AiLevel level, bool idle, ItemKind item = ItemKind.None)
        {
            Persona = persona;
            Level = level;
            Idle = idle;
            Item = item;
        }

        public AiPersona Persona { get; }
        public AiLevel Level { get; }

        /// <summary>가만히 있는 두뇌를 앉힌다 (몸은 그 고양이의 것).</summary>
        public bool Idle { get; }
        public ItemKind Item { get; }
    }
}
