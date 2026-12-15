namespace CatGames.CatMakja.Sim
{
    /// <summary>어느 틱의 고양이 모습. AI 는 반응 시간만큼 지난 것을 본다 (허브 §10.1).</summary>
    public struct CatSnapshot
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Vx { get; set; }
        public float Vy { get; set; }
        public CatState State { get; set; }
        public float HoldTime { get; set; }
        public float Cooldown { get; set; }
        public float Immune { get; set; }
        public float FaceX { get; set; }
        public float FaceY { get; set; }

        /// <summary>상자를 쓰고 있는가.</summary>
        public bool Boxed { get; set; }
    }
}
