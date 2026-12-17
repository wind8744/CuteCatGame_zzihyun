namespace CatGames.CatMakja.Sim.Ai
{
    /// <summary>모든 두뇌가 함께 쓰는 판단 수치. SO_AiTuning_Main 에서 복사해 온다.</summary>
    public sealed class AiTuning
    {
        // 함께
        public float ThinkInterval { get; set; }
        public float GapMargin { get; set; }
        public float LapseRate { get; set; }
        public float LapseMin { get; set; }
        public float LapseMax { get; set; }

        /// <summary>헛손질하는 동안 밀치기를 거는 거리에 곱한다.</summary>
        public float WhiffReach { get; set; }

        /// <summary>속임에 넘어간 동안 앞을 어림하는 시간 (초).</summary>
        public float FooledLook { get; set; }

        /// <summary>제 소품을 깜빡하는 시간 (초).</summary>
        public float ForgetSeconds { get; set; }
        public float ReadyCooldown { get; set; }

        // 깃발 고양이
        public float GapThinkInterval { get; set; }
        public float GapNearWeight { get; set; }
        public float GapWidthWeight { get; set; }
        public float GapBlockedPenalty { get; set; }
        public float GapKeepBonus { get; set; }
        public float GapNoise { get; set; }
        public float GapBlockRangeY { get; set; }
        public float GapBlockMargin { get; set; }
        public float ThreatRange { get; set; }
        public float ThreatBehindSlack { get; set; }
        public float DashRange { get; set; }
        public float FeintRange { get; set; }
        public float FeintRate { get; set; }
        public float FeintMin { get; set; }
        public float FeintMax { get; set; }
        public float FeintCooldownMin { get; set; }
        public float FeintCooldownMax { get; set; }
        public float DodgeTime { get; set; }
        public float StrikeRange { get; set; }
        public float StrikeDelayMax { get; set; }
        public float GapStoppedPenalty { get; set; }
        public float CommitSeconds { get; set; }
        public float CommitZone { get; set; }
        public float ChargeDangerRange { get; set; }
        public int BullGrit { get; set; }

        // 막는 고양이
        public float EngageRange { get; set; }
        public float CloseRange { get; set; }

        /// <summary>깃발 고양이가 헛친 빈틈(돌진과 그 뒤의 굳음)을 받아치러 나가는 거리 (u). 성급함을 곱하고, 돌진이 닿는 거리를 넘지 않는다.</summary>
        public float PunishRange { get; set; }
        public float ClosingSpeed { get; set; }
        public float PrematureRate { get; set; }
        public float OwnGoalMargin { get; set; }
        public float AimLead { get; set; }
        public float ChargeTwoGapScale { get; set; }
        public float GapCoverRange { get; set; }
        public float PostBehind { get; set; }
        public float FlankSide { get; set; }
        public float FlankBack { get; set; }
        public float ConvergeRange { get; set; }
        public float ConvergeBias { get; set; }
        public float BehindSlack { get; set; }
        public float StaggerMin { get; set; }
        public float StaggerMax { get; set; }
        public float StaggerGiveUp { get; set; }
        public float YieldSlack { get; set; }
        public float YieldMax { get; set; }
        public float ChargeStartMin { get; set; }
        public float ChargeStartMax { get; set; }
        public float ChargeMinHold { get; set; }
        public float ChargeReleaseRange { get; set; }
        public float FollowRange { get; set; }
        public float PatienceCloseRange { get; set; }
        public float FrontHumanBias { get; set; }
        public float FinishGuardAhead { get; set; }
        public float DozeWakeSeconds { get; set; }

        // 소품 앞에서
        public float HazardGapPenalty { get; set; }
        public float BoxedGapPenalty { get; set; }

        /// <summary>오이와 발판을 이만큼 앞에서부터 돌아간다 (u).</summary>
        public float HazardLook { get; set; }

        /// <summary>화살이 이보다 위를 보는 발판은 깃발 고양이가 피하지 않는다.</summary>
        public float PadGoodDirY { get; set; }

        /// <summary>털실과 청소기가 닿기 몇 초 전부터 반응하는가.</summary>
        public float YarnNotice { get; set; }
        public float YarnReturnRange { get; set; }
        public float YarnChaseRange { get; set; }
        public float VacuumNotice { get; set; }

        /// <summary>지나가는 청소기의 옆구리를 노리며 기다리는 거리 (u).</summary>
        public float VacuumAmbush { get; set; }

        /// <summary>옆구리를 칠 때의 어긋남 (초). 조준 오차에 곱한다.</summary>
        public float VacuumTimingError { get; set; }
        public float BoxFlankRange { get; set; }
        public float BoxFlankStand { get; set; }

        /// <summary>상자의 옆이라고 볼 각의 코사인 (정면 60° 보다 조금 넉넉하게).</summary>
        public float BoxSideCos { get; set; }

        // 소품을 쓸 때
        /// <summary>두 번째를 쓰기까지 아끼는 시간 (초).</summary>
        public float ItemSpacing { get; set; }
        public float YarnThrowMin { get; set; }
        public float YarnThrowMax { get; set; }
        public float BoxWearMin { get; set; }
        public float BoxWearRange { get; set; }
        public float SpringJumpMin { get; set; }
        public float SpringJumpMax { get; set; }
        public float PadPlaceMin { get; set; }
        public float PadPlaceMax { get; set; }
        public float CucumberDropAfter { get; set; }
        public float CucumberChaseMin { get; set; }
        public float CucumberChaseMax { get; set; }
        public float CucumberPlanStart { get; set; }
        public float CucumberPlanStop { get; set; }
        public float CucumberPlanBelow { get; set; }
        public float CucumberPlanSeconds { get; set; }
        public float VacuumRideRange { get; set; }
        public float VacuumChargeMin { get; set; }
        public float VacuumChargeMax { get; set; }

        /// <summary>깃발 고양이가 소품 앞에서 제자리걸음을 참는 시간 (초).</summary>
        public float HazardPatience { get; set; }

        // 맵의 장치 (허브 §9)
        /// <summary>지나다니는 것과 부딪칠지 내다보는 시간 (초).</summary>
        public float MoverLook { get; set; }
        public float MoverMargin { get; set; }

        /// <summary>생선 좌판에 눈이 가는 거리와, 막을 때 그러는 깃발 고양이의 거리.</summary>
        public float StallRange { get; set; }
        public float StallNotice { get; set; }
    }
}
