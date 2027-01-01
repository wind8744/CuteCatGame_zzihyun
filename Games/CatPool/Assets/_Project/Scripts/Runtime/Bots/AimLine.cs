namespace CatGames.CatPool.Bots
{
    /// <summary>공 하나를 한 점으로 보내는 겨눔: 흰 공 → 유령 공 → 공 → 그 점.</summary>
    internal readonly struct AimLine
    {
        public AimLine(double aimX, double aimY, double toX, double toY, double ghostX, double ghostY, double cueDistance, double ballDistance)
        {
            AimX = aimX;
            AimY = aimY;
            ToX = toX;
            ToY = toY;
            GhostX = ghostX;
            GhostY = ghostY;
            CueDistance = cueDistance;
            BallDistance = ballDistance;
        }

        /// <summary>흰 공이 갈 방향 (단위 벡터).</summary>
        public double AimX { get; }
        public double AimY { get; }

        /// <summary>맞은 공이 갈 방향 (단위 벡터).</summary>
        public double ToX { get; }
        public double ToY { get; }
        public double GhostX { get; }
        public double GhostY { get; }

        /// <summary>흰 공에서 유령 공까지.</summary>
        public double CueDistance { get; }

        /// <summary>공에서 그 점까지.</summary>
        public double BallDistance { get; }

        /// <summary>자른 각의 코사인. 1 이면 정면이다.</summary>
        public double Cut => AimX * ToX + AimY * ToY;
    }
}
