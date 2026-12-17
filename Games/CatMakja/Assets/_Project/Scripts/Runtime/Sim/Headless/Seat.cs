using CatGames.CatMakja.Sim.Ai;

namespace CatGames.CatMakja.Sim.Headless
{
    /// <summary>자리 하나: 어느 고양이가, 어느 난이도로, 어떤 손으로, 무슨 소품을 들었는지.</summary>
    public readonly struct Seat
    {
        public Seat(AiPersona persona, AiLevel level, bool idle, ItemKind item = ItemKind.None, int itemUses = 0, Yardstick hand = Yardstick.Brain)
        {
            Persona = persona;
            Level = level;
            Idle = idle;
            Item = item;
            ItemUses = itemUses;
            Hand = hand;
        }

        public AiPersona Persona { get; }
        public AiLevel Level { get; }

        /// <summary>가만히 있는 두뇌를 앉힌다 (몸은 그 고양이의 것).</summary>
        public bool Idle { get; }
        public ItemKind Item { get; }

        /// <summary>한 턴에 쓰는 횟수. 0 이면 그 소품의 표준값이다.</summary>
        public int ItemUses { get; }

        /// <summary>사람 자리의 잣대. Brain 이면 성격의 두뇌 그대로다.</summary>
        public Yardstick Hand { get; }

        /// <summary>사람 자리에 잣대를 앉힌다. 소품은 때를 재는 손만 쓴다.</summary>
        public static Seat Player(AiPersona human, Yardstick hand, ItemKind item)
        {
            return new Seat(human, null, false, hand == Yardstick.Timed || hand == Yardstick.Brain ? item : ItemKind.None, 0, hand);
        }

        /// <summary>그 자리의 두뇌를 만든다.</summary>
        public IBrain MakeBrain(AiTuning ai, TeamBoard board, bool runs)
        {
            if (Idle) return new IdleBrain();
            var profile = new AiProfile(Persona, Level);
            switch (Hand)
            {
                case Yardstick.Mash:
                    return new AssistedBrain(runs ? (IBrain)new YardstickRunner(ai, profile, true) : new YardstickBlocker(ai, profile, true));
                case Yardstick.Walk:
                    return new AssistedBrain(runs ? (IBrain)new YardstickRunner(ai, profile, false) : new YardstickBlocker(ai, profile, false));
                case Yardstick.Still:
                    return runs ? (IBrain)new YardstickRunner(ai, profile, false) : new IdleBrain();
                case Yardstick.Timed:
                    return new AssistedBrain(runs ? (IBrain)new RunnerBrain(ai, profile) : new BlockerBrain(ai, profile, board));
                default:
                    return runs ? (IBrain)new RunnerBrain(ai, profile) : new BlockerBrain(ai, profile, board);
            }
        }
    }
}
