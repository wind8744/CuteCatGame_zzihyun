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
        [SerializeField] private float _punishRange;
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

        // 실수와 소품
        [SerializeField] private float _whiffReach;
        [SerializeField] private float _fooledLook;
        [SerializeField] private float _forgetSeconds;
        [SerializeField] private float _dozeWakeSeconds;
        [SerializeField] private float _hazardGapPenalty;
        [SerializeField] private float _boxedGapPenalty;
        [SerializeField] private float _hazardLook;
        [SerializeField] private float _padGoodDirY;
        [SerializeField] private float _yarnNotice;
        [SerializeField] private float _yarnReturnRange;
        [SerializeField] private float _yarnChaseRange;
        [SerializeField] private float _vacuumNotice;
        [SerializeField] private float _vacuumAmbush;
        [SerializeField] private float _vacuumTimingError;
        [SerializeField] private float _boxFlankRange;
        [SerializeField] private float _boxFlankStand;
        [SerializeField] private float _boxSideCos;
        [SerializeField] private float _itemSpacing;
        [SerializeField] private float _yarnThrowMin;
        [SerializeField] private float _yarnThrowMax;
        [SerializeField] private float _boxWearMin;
        [SerializeField] private float _boxWearRange;
        [SerializeField] private float _springJumpMin;
        [SerializeField] private float _springJumpMax;
        [SerializeField] private float _padPlaceMin;
        [SerializeField] private float _padPlaceMax;
        [SerializeField] private float _cucumberDropAfter;
        [SerializeField] private float _cucumberChaseMin;
        [SerializeField] private float _cucumberChaseMax;
        [SerializeField] private float _cucumberPlanStart;
        [SerializeField] private float _cucumberPlanStop;
        [SerializeField] private float _cucumberPlanBelow;
        [SerializeField] private float _cucumberPlanSeconds;
        [SerializeField] private float _vacuumRideRange;
        [SerializeField] private float _vacuumChargeMin;
        [SerializeField] private float _vacuumChargeMax;
        [SerializeField] private float _hazardPatience;
        [SerializeField] private float _moverLook;
        [SerializeField] private float _moverMargin;
        [SerializeField] private float _stallRange;
        [SerializeField] private float _stallNotice;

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
                PunishRange = _punishRange,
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
                WhiffReach = _whiffReach,
                FooledLook = _fooledLook,
                ForgetSeconds = _forgetSeconds,
                DozeWakeSeconds = _dozeWakeSeconds,
                HazardGapPenalty = _hazardGapPenalty,
                BoxedGapPenalty = _boxedGapPenalty,
                HazardLook = _hazardLook,
                PadGoodDirY = _padGoodDirY,
                YarnNotice = _yarnNotice,
                YarnReturnRange = _yarnReturnRange,
                YarnChaseRange = _yarnChaseRange,
                VacuumNotice = _vacuumNotice,
                VacuumAmbush = _vacuumAmbush,
                VacuumTimingError = _vacuumTimingError,
                BoxFlankRange = _boxFlankRange,
                BoxFlankStand = _boxFlankStand,
                BoxSideCos = _boxSideCos,
                ItemSpacing = _itemSpacing,
                YarnThrowMin = _yarnThrowMin,
                YarnThrowMax = _yarnThrowMax,
                BoxWearMin = _boxWearMin,
                BoxWearRange = _boxWearRange,
                SpringJumpMin = _springJumpMin,
                SpringJumpMax = _springJumpMax,
                PadPlaceMin = _padPlaceMin,
                PadPlaceMax = _padPlaceMax,
                CucumberDropAfter = _cucumberDropAfter,
                CucumberChaseMin = _cucumberChaseMin,
                CucumberChaseMax = _cucumberChaseMax,
                CucumberPlanStart = _cucumberPlanStart,
                CucumberPlanStop = _cucumberPlanStop,
                CucumberPlanBelow = _cucumberPlanBelow,
                CucumberPlanSeconds = _cucumberPlanSeconds,
                VacuumRideRange = _vacuumRideRange,
                VacuumChargeMin = _vacuumChargeMin,
                VacuumChargeMax = _vacuumChargeMax,
                HazardPatience = _hazardPatience,
                MoverLook = _moverLook,
                MoverMargin = _moverMargin,
                StallRange = _stallRange,
                StallNotice = _stallNotice,
            };
        }
    }
}
