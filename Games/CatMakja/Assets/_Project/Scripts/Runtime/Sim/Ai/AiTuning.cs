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
    }
}
