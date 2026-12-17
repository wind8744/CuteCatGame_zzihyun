namespace CatGames.CatMakja.Sim.Ai
{
    /// <summary>난이도. 판단의 질만 바꾼다 (허브 §10.3). SO_AiLevel_* 에서 복사해 온다.</summary>
    public sealed class AiLevel
    {
        public string Name { get; set; }
        public float ReactAdd { get; set; }
        public float AimScale { get; set; }
        public float MistakeScale { get; set; }
        public float EagerScale { get; set; }

        /// <summary>모아 치기를 더 고르는 정도. 성격의 ChargeLike 에 더한다 (0..1). 어려운 판일수록 예고가 보이는 큰 한 방이 는다.</summary>
        public float ChargeAdd { get; set; }

        /// <summary>쓰기 좋은 때를 알아보고 소품을 쓰는 정도. 성격의 ItemLike 에 곱한다 (횟수는 같다).</summary>
        public float ItemScale { get; set; }

        /// <summary>버릇이 나오는 정도 (0..1).</summary>
        public float HabitScale { get; set; }

        /// <summary>조는 버릇이 나오는가 (예선의 모찌).</summary>
        public bool Dozes { get; set; }
    }
}
