using CatGames.CatMakja.Net;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>장난감 시뮬의 공장. 기기 하나만 다르게 만들 수 있다: 중간에 틀어지게 (GlitchFrame), 처음부터 다르게 (Salt), 만들지 못하게 (IsBroken).</summary>
    internal sealed class ToySimFactory : INetSimFactory
    {
        public int Goal { get; set; } = 420;
        public int LimitTicks { get; set; } = 700;
        public int GlitchFrame { get; set; } = -1;
        public uint Salt { get; set; }
        public bool IsBroken { get; set; }

        public INetSim Create(TurnSetup setup)
        {
            return IsBroken ? null : new ToySim(setup, Goal, LimitTicks, GlitchFrame, Salt);
        }
    }
}
