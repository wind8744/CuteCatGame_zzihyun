namespace CatGames.CatMakja.Sim
{
    /// <summary>맵 장치의 수치 한 벌. 값은 SO_HazardTuning_Main 에서 복사해 온다 (허브 §4.4, §9).</summary>
    public sealed class HazardTuning
    {
        // 떨어짐: 사라졌다가 안전한 자리에 다시 서기까지
        public float FallRunnerSeconds { get; set; }
        public float FallBlockerSeconds { get; set; }

        /// <summary>떨어진 자리에서 사라지는 시간. 남은 시간은 다시 설 자리 위에서 내려온다.</summary>
        public float FallDropSeconds { get; set; }

        /// <summary>다시 서는 자리가 가장자리에서 떨어진 거리.</summary>
        public float FallInset { get; set; }

        // 실외기 바람
        public float WindPeriodSeconds { get; set; }
        public float WindWarnSeconds { get; set; }
        public float WindBlowSeconds { get; set; }
        public float WindSpeed { get; set; }

        /// <summary>날거나 구르는 몸이 더 밀리는 정도.</summary>
        public float WindTumbleScale { get; set; }

        /// <summary>젖은 바닥에서 구르는 몸이 느려지는 정도 (0.5 면 거리가 두 배).</summary>
        public float WetRollScale { get; set; }

        // 장화
        public float BootPeriodSeconds { get; set; }
        public float BootWarnSeconds { get; set; }
        public float BootSpeed { get; set; }
        public float BootRadius { get; set; }
        public float BootPower { get; set; }

        // 순찰 청소기
        public float PatrolSpeed { get; set; }
        public float PatrolRadius { get; set; }
        public float PatrolPower { get; set; }

        /// <summary>길 끝에서 돌아서는 시간. 이때가 예고다.</summary>
        public float PatrolTurnSeconds { get; set; }
    }
}
