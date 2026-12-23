namespace CatGames.CatGolf.Sim
{
    /// <summary>공, 고양이, 덮치기, 미리보기의 수치 한 벌 (허브 §6.1–6.4). 값은 SO_ShotTuning_Main 에서 복사해 온다. 길이는 u, 시간은 초, 빠르기는 u/s.</summary>
    public sealed class ShotTuning
    {
        // 공
        public double BallRadius { get; set; }
        public double RollDecel { get; set; }
        public double SandDecel { get; set; }
        public double MinRange { get; set; }
        public double MaxRange { get; set; }

        /// <summary>당긴 정도에서 세기로 가는 곡선의 지수. 약한 쪽의 눈금을 넓힌다.</summary>
        public double PullExponent { get; set; }

        /// <summary>떨며 끼인 공을 멈춘 것으로 치기까지의 시간.</summary>
        public double StuckTime { get; set; }

        // 벽과 컵
        public double WallHalfThickness { get; set; }
        public double WallBounce { get; set; }
        public double CupRadius { get; set; }

        /// <summary>컵 한가운데를 지나며 떨어질 수 있는 가장 빠른 빠르기.</summary>
        public double CupSpeed { get; set; }

        /// <summary>컵 가장자리에 걸치며 떨어질 수 있는 가장 빠른 빠르기.</summary>
        public double CupEdgeSpeed { get; set; }

        // 고양이
        public double CatSpeed { get; set; }
        public double CatStartDelay { get; set; }

        /// <summary>톡을 칠 때 고양이가 공 뒤에 떨어져 선 거리.</summary>
        public double CatStanceDistance { get; set; }

        /// <summary>공을 따라잡은 고양이가 멈춰 서는 거리.</summary>
        public double CatStopDistance { get; set; }
        public double CatnipBoost { get; set; }

        // 덮치기
        public double PounceReadyTime { get; set; }
        public double PounceReach { get; set; }
        public double PounceLeapTime { get; set; }

        /// <summary>덮쳐 친 공의 가장 느린 빠르기.</summary>
        public double BatMinSpeed { get; set; }
        public double BatAirTime { get; set; }

        // 다른 고양이와 상자
        public double MochiHoldTime { get; set; }
        public double NabiRestTime { get; set; }
        public double BoxRadius { get; set; }
        public double BoxRestTime { get; set; }

        // 미리보기 (허브 §6.4)
        public double PreviewLength { get; set; }

        /// <summary>첫 튕김 뒤로 더 보여 주는 거리.</summary>
        public double PreviewAfterBounce { get; set; }
    }
}
