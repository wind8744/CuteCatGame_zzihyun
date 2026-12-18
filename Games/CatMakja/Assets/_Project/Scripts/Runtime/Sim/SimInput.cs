namespace CatGames.CatMakja.Sim
{
    /// <summary>고양이 하나의 한 틱 입력. 사람과 AI 가 같은 것을 낸다 (허브 §10.1).</summary>
    public struct SimInput
    {
        /// <summary>스틱 x (−1..1).</summary>
        public float MoveX { get; set; }

        /// <summary>스틱 y (−1..1, 위가 결승선).</summary>
        public float MoveY { get; set; }

        /// <summary>밀치기 버튼이 눌려 있는가. 누른 틱에 시동이 서고, 길게 누르면 모은다.</summary>
        public bool Shove { get; set; }

        /// <summary>소품 버튼이 눌려 있는가. 누른 틱에 한 번 쓴다 (누르고 있어도 다시 쓰지 않는다).</summary>
        public bool Item { get; set; }

        /// <summary>조준 보정을 쓰는가 (사람만, 허브 §6.1).</summary>
        public bool AimAssist { get; set; }
    }
}
