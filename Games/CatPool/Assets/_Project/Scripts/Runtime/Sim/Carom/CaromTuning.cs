namespace CatGames.CatPool.Sim
{
    /// <summary>옆 당구대의 수치 한 벌 (M2 §3). 값은 SO_CaromTuning_Main 에서 복사해 온다. 길이는 당구대 안쪽 폭이 1, 시간은 초, 세기는 가장 센 것이 1 이다.</summary>
    public sealed class CaromTuning
    {
        // 공과 천
        public double BallRadius { get; set; }

        /// <summary>세기 1 의 빠르기.</summary>
        public double TopSpeed { get; set; }

        /// <summary>이보다 약하게는 치지 않는다 (세기).</summary>
        public double LeastPower { get; set; }
        public double Gravity { get; set; }

        /// <summary>미끄러질 때의 마찰. 끌기와 밀기가 살아나는 거리를 정한다.</summary>
        public double SlideFriction { get; set; }
        public double RollFriction { get; set; }

        /// <summary>옆회전이 천에서 죽는 빠르기 (rad/s²).</summary>
        public double SideFade { get; set; }

        /// <summary>이보다 느리게 구르면 멎는다.</summary>
        public double StopSpeed { get; set; }

        /// <summary>당점 원판의 끝 (반지름의 몫).</summary>
        public double TipReach { get; set; }

        // 부딪힘
        public double BallBounce { get; set; }
        public double BallFriction { get; set; }

        /// <summary>두 공이 이보다 느리게 다가오면 튕기지 않는다.</summary>
        public double DeadSpeed { get; set; }
        public double CushionBounce { get; set; }
        public double CushionFriction { get; set; }

        /// <summary>난간으로 구르던 회전이 난간에 맞고 남는 몫.</summary>
        public double CushionRollKept { get; set; }
        public double TicksPerSecond { get; set; }

        // 고양이 (M2 §3.2, §3.4)

        /// <summary>앞발이 닿는 거리 (자리 한가운데에서 공 한가운데까지).</summary>
        public double PawReach { get; set; }

        /// <summary>끌어온 공을 놓는 거리.</summary>
        public double PawHold { get; set; }

        /// <summary>끌 거리가 이보다 짧으면 그대로 둔다.</summary>
        public double PawLeast { get; set; }

        /// <summary>가는 길의 공 앞에서 이만큼 떨어져 멈춘다.</summary>
        public double PawGap { get; set; }

        /// <summary>치는 쪽 고양이의 앞 난간: 자리 한가운데에서 난간을 따라 양쪽으로 잰 길이.</summary>
        public double FrontReach { get; set; }

        /// <summary>그 난간을 몇 쿠션으로 세나.</summary>
        public double FrontWorth { get; set; }

        // 여는 배치 (M2 §3.5)
        public double OpenGrid { get; set; }

        /// <summary>어느 두 공이든 이보다 멀다.</summary>
        public double OpenApart { get; set; }

        /// <summary>두 편의 공이 한가운데 세로줄에서 벗어나는 가장 큰 거리 (e).</summary>
        public double OpenAside { get; set; }

        /// <summary>사구: 두 편의 공이 한가운데 가로줄에서 떨어진 거리 (d).</summary>
        public double FourCueLeast { get; set; }
        public double FourCueMost { get; set; }

        /// <summary>사구: 빨간 공이 벗어나는 가장 큰 거리, 가로(a)와 세로(h).</summary>
        public double FourRedAside { get; set; }
        public double FourRedAlong { get; set; }

        /// <summary>삼구: 먼저 치는 쪽의 공과 나머지 공의 높이.</summary>
        public double ThreeCueLeast { get; set; }
        public double ThreeCueMost { get; set; }
        public double ThreeRestLeast { get; set; }
        public double ThreeRestMost { get; set; }

        // 미리보기 (M2 §5.5)

        /// <summary>첫 공까지 그리는 쿠션의 수. 그다음 쿠션에서 선이 끝난다.</summary>
        public double PreviewCushions { get; set; }

        /// <summary>첫 공 뒤 내 공의 길을 보여 주는 가장 긴 길이.</summary>
        public double PreviewAfter { get; set; }

        /// <summary>첫 공 뒤의 첫 쿠션을 지나 보여 주는 길이.</summary>
        public double PreviewBounce { get; set; }

        /// <summary>맞은 공의 화살의 길이.</summary>
        public double PreviewArrow { get; set; }

        /// <summary>선의 점과 점 사이의 가장 짧은 거리.</summary>
        public double PreviewStep { get; set; }
    }
}
