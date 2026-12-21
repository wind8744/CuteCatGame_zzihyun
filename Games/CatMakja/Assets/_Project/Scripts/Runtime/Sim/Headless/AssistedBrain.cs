using CatGames.CatMakja.Sim.Ai;

namespace CatGames.CatMakja.Sim.Headless
{
    /// <summary>두뇌의 입력에 조준 보정을 켠다. 사람의 기본 설정이다 (허브 §6.1).</summary>
    public sealed class AssistedBrain : IBrain
    {
        private readonly IBrain _inner;

        public AssistedBrain(IBrain inner)
        {
            _inner = inner;
        }

        public void Reset(World world, int catIndex, uint seed)
        {
            _inner.Reset(world, catIndex, seed);
        }

        public void Visit<TV>(ref TV v) where TV : struct, IStateVisitor
        {
            _inner.Visit(ref v);
        }

        public SimInput Think(World world)
        {
            SimInput input = _inner.Think(world);
            input.AimAssist = true;
            return input;
        }
    }
}
