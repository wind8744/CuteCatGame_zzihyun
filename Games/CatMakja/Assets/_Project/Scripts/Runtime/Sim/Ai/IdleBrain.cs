namespace CatGames.CatMakja.Sim.Ai
{
    /// <summary>가만히 있는 두뇌. 솜씨 민감도의 바닥을 잰다 (허브 §14.4).</summary>
    public sealed class IdleBrain : IBrain
    {
        public void Reset(World world, int catIndex, uint seed)
        {
        }

        public SimInput Think(World world)
        {
            return default;
        }

        public void Visit<TV>(ref TV v) where TV : struct, IStateVisitor
        {
        }
    }
}
