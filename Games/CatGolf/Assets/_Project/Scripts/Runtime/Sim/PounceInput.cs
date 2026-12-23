namespace CatGames.CatGolf.Sim
{
    /// <summary>덮치기 한 번의 입력. 세기는 고르지 않는다.</summary>
    public readonly struct PounceInput
    {
        private PounceInput(PounceKind kind, ushort directionStep)
        {
            Kind = kind;
            DirectionStep = directionStep;
        }

        public static PounceInput Catch => new PounceInput(PounceKind.Catch, 0);
        public PounceKind Kind { get; }
        public ushort DirectionStep { get; }

        /// <summary>눈금에 맞춘 방향으로 친다. 기록을 다시 굴릴 때 쓴다.</summary>
        public static PounceInput Bat(ushort directionStep)
        {
            return new PounceInput(PounceKind.Bat, directionStep);
        }

        /// <summary>공을 보낼 방향 벡터로 친다.</summary>
        public static PounceInput BatToward(double directionX, double directionY)
        {
            return Bat(AimGrid.DirectionOf(directionX, directionY));
        }

        /// <summary>각도(라디안)로 친다.</summary>
        public static PounceInput BatAtAngle(double radians)
        {
            return Bat(AimGrid.DirectionOfRadians(radians));
        }

        public void GetDirection(out double x, out double y)
        {
            AimGrid.GetDirection(DirectionStep, out x, out y);
        }
    }
}
