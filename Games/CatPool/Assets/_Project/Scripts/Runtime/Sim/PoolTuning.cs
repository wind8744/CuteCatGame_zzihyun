namespace CatGames.CatPool.Sim
{
    /// <summary>공, 고양이, 미리보기의 수치 한 벌 (허브 §6.1–6.4). 값은 SO_PoolTuning_Main 에서 복사해 온다. 길이는 당구대 안쪽 폭이 1, 시간은 초다.</summary>
    public sealed class PoolTuning
    {
        // 공
        public double BallRadius { get; set; }
        public double RollDecel { get; set; }
        public double MinSpeed { get; set; }
        public double MaxSpeed { get; set; }
        public double BallBounce { get; set; }

        /// <summary>쿠션에 수직인 빠르기만 이만큼 남는다.</summary>
        public double CushionBounce { get; set; }

        /// <summary>두 공이 이보다 느리게 다가오면 튕기지 않는다. 맞닿은 공이 끝없이 떨지 않게 한다.</summary>
        public double DeadSpeed { get; set; }
        public double TicksPerSecond { get; set; }

        // 고양이
        public double CatRadius { get; set; }

        /// <summary>푹신한 몸에 닿은 공의 정면 빠르기가 되튀는 몫.</summary>
        public double CatBounce { get; set; }

        /// <summary>푹신한 몸에 닿은 공의 옆 빠르기가 남는 몫.</summary>
        public double CatSlide { get; set; }

        /// <summary>앞발이 닿는 거리 (구멍 중심에서 공 중심까지). 상대마다 다른 값은 상대의 데이터에 있다.</summary>
        public double PawReach { get; set; }

        // 판
        public double ShotLimit { get; set; }

        /// <summary>한 차례에 칠 수 있는 가장 많은 샷 (허브 §6.3). 바로 넣어도 이만큼 쳤으면 차례가 끝난다.</summary>
        public double TurnShotLimit { get; set; }

        /// <summary>여는 그림의 공을 좌우와 위아래로 흩는 가장 큰 거리.</summary>
        public double RackJitter { get; set; }

        /// <summary>흰 공의 시작 점이 막혔을 때 한 번에 올라가 보는 거리.</summary>
        public double CueSpotStep { get; set; }

        // 미리보기 (허브 §6.4)

        /// <summary>공에 맞은 뒤 갈라지는 두 선의 길이의 합.</summary>
        public double PreviewSplit { get; set; }

        /// <summary>쿠션이나 고양이에 튕긴 뒤를 보여 주는 길이.</summary>
        public double PreviewBounce { get; set; }
    }
}
