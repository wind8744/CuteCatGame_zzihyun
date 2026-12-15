using UnityEngine;
using CatGames.CatMakja.Sim.Ai;

namespace CatGames.CatMakja.Data
{
    /// <summary>AI 두뇌가 함께 쓰는 판단 수치 (허브 §10). 에셋 `SO_AiTuning_Main`. 성격마다 다른 값은 `PersonaAsset` 에 있다.</summary>
    [CreateAssetMenu(menuName = "CatMakja/AiTuning", fileName = "SO_AiTuning_Main")]
    public sealed class AiTuningAsset : ScriptableObject
    {
        // 함께
        [SerializeField] private float _thinkInterval;
        [SerializeField] private float _gapMargin;
        [SerializeField] private float _lapseRate;
        [SerializeField] private float _lapseMin;
        [SerializeField] private float _lapseMax;
        [SerializeField] private float _readyCooldown;

        // 깃발 고양이
        [SerializeField] private float _gapThinkInterval;
        [SerializeField] private float _gapNearWeight;
        [SerializeField] private float _gapWidthWeight;
        [SerializeField] private float _gapBlockedPenalty;
        [SerializeField] private float _gapKeepBonus;
        [SerializeField] private float _gapNoise;
        [SerializeField] private float _gapBlockRangeY;
        [SerializeField] private float _gapBlockMargin;
        [SerializeField] private float _threatRange;
        [SerializeField] private float _threatBehindSlack;
        [SerializeField] private float _dashRange;
        [SerializeField] private float _feintRange;
        [SerializeField] private float _feintRate;
        [SerializeField] private float _feintMin;
        [SerializeField] private float _feintMax;
        [SerializeField] private float _feintCooldownMin;
        [SerializeField] private float _feintCooldownMax;
        [SerializeField] private float _dodgeTime;
        [SerializeField] private float _strikeRange;
        [SerializeField] private float _strikeDelayMax;
        [SerializeField] private float _gapStoppedPenalty;
        [SerializeField] private float _commitSeconds;
        [SerializeField] private float _commitZone;
        [SerializeField] private float _chargeDangerRange;
        [SerializeField] private int _bullGrit;

        // 막는 고양이
        [SerializeField] private float _engageRange;
        [SerializeField] private float _closeRange;
        [SerializeField] private float _closingSpeed;
        [SerializeField] private float _prematureRate;
        [SerializeField] private float _ownGoalMargin;
        [SerializeField] private float _aimLead;
        [SerializeField] private float _chargeTwoGapScale;
        [SerializeField] private float _gapCoverRange;
        [SerializeField] private float _postBehind;
        [SerializeField] private float _flankSide;
        [SerializeField] private float _flankBack;
        [SerializeField] private float _convergeRange;
        [SerializeField] private float _convergeBias;
        [SerializeField] private float _behindSlack;
        [SerializeField] private float _staggerMin;
        [SerializeField] private float _staggerMax;
        [SerializeField] private float _staggerGiveUp;
        [SerializeField] private float _yieldSlack;
        [SerializeField] private float _yieldMax;
        [SerializeField] private float _chargeStartMin;
        [SerializeField] private float _chargeStartMax;
        [SerializeField] private float _chargeMinHold;
        [SerializeField] private float _chargeReleaseRange;
        [SerializeField] private float _followRange;
        [SerializeField] private float _patienceCloseRange;
        [SerializeField] private float _frontHumanBias;
        [SerializeField] private float _finishGuardAhead;

        /// <summary>시뮬레이션에 넘길 복사본. 에셋은 고치지 않는다.</summary>
        public AiTuning ToSim()
        {
            return new AiTuning
            {
                ThinkInterval = _thinkInterval,
                GapMargin = _gapMargin,
                LapseRate = _lapseRate,
                LapseMin = _lapseMin,
                LapseMax = _lapseMax,
                ReadyCooldown = _readyCooldown,
                GapThinkInterval = _gapThinkInterval,
                GapNearWeight = _gapNearWeight,
                GapWidthWeight = _gapWidthWeight,
                GapBlockedPenalty = _gapBlockedPenalty,
                GapKeepBonus = _gapKeepBonus,
                GapNoise = _gapNoise,
                GapBlockRangeY = _gapBlockRangeY,
                GapBlockMargin = _gapBlockMargin,
                ThreatRange = _threatRange,
                ThreatBehindSlack = _threatBehindSlack,
                DashRange = _dashRange,
                FeintRange = _feintRange,
                FeintRate = _feintRate,
                FeintMin = _feintMin,
                FeintMax = _feintMax,
                FeintCooldownMin = _feintCooldownMin,
                FeintCooldownMax = _feintCooldownMax,
                DodgeTime = _dodgeTime,
                StrikeRange = _strikeRange,
                StrikeDelayMax = _strikeDelayMax,
                GapStoppedPenalty = _gapStoppedPenalty,
                CommitSeconds = _commitSeconds,
                CommitZone = _commitZone,
                ChargeDangerRange = _chargeDangerRange,
                BullGrit = _bullGrit,
                EngageRange = _engageRange,
                CloseRange = _closeRange,
                ClosingSpeed = _closingSpeed,
                PrematureRate = _prematureRate,
                OwnGoalMargin = _ownGoalMargin,
                AimLead = _aimLead,
                ChargeTwoGapScale = _chargeTwoGapScale,
                GapCoverRange = _gapCoverRange,
                PostBehind = _postBehind,
                FlankSide = _flankSide,
                FlankBack = _flankBack,
                ConvergeRange = _convergeRange,
                ConvergeBias = _convergeBias,
                BehindSlack = _behindSlack,
                StaggerMin = _staggerMin,
                StaggerMax = _staggerMax,
                StaggerGiveUp = _staggerGiveUp,
                YieldSlack = _yieldSlack,
                YieldMax = _yieldMax,
                ChargeStartMin = _chargeStartMin,
                ChargeStartMax = _chargeStartMax,
                ChargeMinHold = _chargeMinHold,
                ChargeReleaseRange = _chargeReleaseRange,
                FollowRange = _followRange,
                PatienceCloseRange = _patienceCloseRange,
                FrontHumanBias = _frontHumanBias,
                FinishGuardAhead = _finishGuardAhead,
            };
        }
    }
}
