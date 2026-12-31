namespace CatGames.CatPool.Sim
{
    /// <summary>난간에 걸쳐 자는 고양이. 앉은 고양이와 같은 푹신한 원이고 깨지 않는다 (허브 §7).</summary>
    public readonly struct SoftBody
    {
        internal SoftBody(double x, double y, double radius)
        {
            X = x;
            Y = y;
            Radius = radius;
        }

        public double X { get; }
        public double Y { get; }
        public double Radius { get; }
    }
}
