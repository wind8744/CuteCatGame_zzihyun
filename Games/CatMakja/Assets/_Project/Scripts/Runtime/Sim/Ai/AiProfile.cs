namespace CatGames.CatMakja.Sim.Ai
{
    /// <summary>성격에 난이도를 얹은, 두뇌 하나가 실제로 쓰는 수치.</summary>
    public sealed class AiProfile
    {
        private const float MaxMistake = 0.6f;

        public AiProfile(AiPersona persona, AiLevel level)
        {
            Persona = persona;
            bool leveled = level != null && !persona.IsHuman;
            React = persona.React + (leveled ? level.ReactAdd : 0f);
            AimSigma = persona.AimSigma * (leveled ? level.AimScale : 1f);
            Eager = persona.Eager * (leveled ? level.EagerScale : 1f);
            float mistake = persona.Mistake * (leveled ? level.MistakeScale : 1f);
            float charge = persona.ChargeLike + (leveled ? level.ChargeAdd : 0f);
            ChargeLike = charge > 1f ? 1f : charge;
            ItemLike = persona.ItemLike * (leveled ? level.ItemScale : 1f);
            HabitScale = leveled ? level.HabitScale : 1f;
            DozeRange = leveled && level.Dozes ? persona.DozeRange : 0f;
            Mistake = mistake > MaxMistake ? MaxMistake : mistake;
        }

        public AiPersona Persona { get; }
        public float React { get; }
        public float AimSigma { get; }
        public float Eager { get; }
        public float Mistake { get; }
        public float ChargeLike { get; }
        public float ItemLike { get; }
        public float HabitScale { get; }
        public float DozeRange { get; }
        public int DelayTicks => (int)(React * SimTuning.TicksPerSecond);
    }
}
