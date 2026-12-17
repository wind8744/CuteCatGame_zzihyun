using UnityEngine;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Data
{
    /// <summary>몸싸움과 규칙의 수치 (허브 §7.2). 에셋 `SO_SimTuning_Main`. 값은 `MakjaDataBuilder` 가 시작값 파일에서 채운다.</summary>
    [CreateAssetMenu(menuName = "CatMakja/SimTuning", fileName = "SO_SimTuning_Main")]
    public sealed class SimTuningAsset : ScriptableObject
    {
        // 고양이
        [SerializeField] private float _catRadius;
        [SerializeField] private float _walkSpeed;

        // 밀치기
        [SerializeField] private float _shoveWindup;
        [SerializeField] private float _shoveLungeTime;
        [SerializeField] private float _shoveLungeSpeed;
        [SerializeField] private float _shoveRecover;
        [SerializeField] private float _shoveRecoverOnHit;
        [SerializeField] private float _shoveRecoverShort;
        [SerializeField] private float _shoveCooldown;
        [SerializeField] private float _hitRange;

        // 모아 치기
        [SerializeField] private float _chargeMinHold;
        [SerializeField] private float _chargeMaxHold;
        [SerializeField] private float _chargeMoveScale;
        [SerializeField] private float _chargeLungeTime;
        [SerializeField] private float _chargeLungeSpeed;
        [SerializeField] private float _chargePowerMin;
        [SerializeField] private float _chargePowerMax;
        [SerializeField] private float _chargeRecover;
        [SerializeField] private float _chargeRecoverOnHit;
        [SerializeField] private float _chargeCooldown;

        // 날아감
        [SerializeField] private float _launchSpeed;
        [SerializeField] private float _airTimeBase;
        [SerializeField] private float _airTimePerPower;
        [SerializeField] private float _rollDecel;
        [SerializeField] private float _rollStopSpeed;
        [SerializeField] private float _getUpTime;
        [SerializeField] private float _getUpImmunity;
        [SerializeField] private float _wallBounce;
        [SerializeField] private float _counterScale;
        [SerializeField] private float _clashDot;
        [SerializeField] private float _clashPower;
        [SerializeField] private float _bowlMinSpeed;
        [SerializeField] private float _bowlTransfer;
        [SerializeField] private float _bowlKeep;

        // 근성
        [SerializeField] private float _gritPerStack;
        [SerializeField] private int _gritMax;
        [SerializeField] private float _armorSeconds;
        [SerializeField] private float _armorBouncePower;
        [SerializeField] private int _gritAfterArmor;
        [SerializeField] private float _stuckSeconds;
        [SerializeField] private float _stuckZone;

        // 추격 본능
        [SerializeField] private float _chaseBehind;
        [SerializeField] private float _chaseScale;

        // 턴
        [SerializeField] private float _timeLimit;
        [SerializeField] private float _prepSeconds;
        [SerializeField] private float _runnerStartY;
        [SerializeField] private float _blockerStartY;
        [SerializeField] private float _blockerStartSpread;
        [SerializeField] private float _endWallMargin;

        // 감시 장치 (집사의 손)
        [SerializeField] private float _progressStep;
        [SerializeField] private float _watchdogSeconds;
        [SerializeField] private float _watchdogShift;
        [SerializeField] private float _watchdogZone;
        [SerializeField] private float _watchdogCarrySeconds;

        // 상자 더미
        [SerializeField] private int _boxHitsToCollapse;
        [SerializeField] private float _boxHitGap;

        // 조준 보정
        [SerializeField] private float _aimAssistDegrees;
        [SerializeField] private float _aimAssistRange;

        /// <summary>시뮬레이션에 넘길 복사본. 에셋은 고치지 않는다.</summary>
        public SimTuning ToSim()
        {
            return new SimTuning
            {
                CatRadius = _catRadius,
                WalkSpeed = _walkSpeed,
                ShoveWindup = _shoveWindup,
                ShoveLungeTime = _shoveLungeTime,
                ShoveLungeSpeed = _shoveLungeSpeed,
                ShoveRecover = _shoveRecover,
                ShoveRecoverOnHit = _shoveRecoverOnHit,
                ShoveRecoverShort = _shoveRecoverShort,
                ShoveCooldown = _shoveCooldown,
                HitRange = _hitRange,
                ChargeMinHold = _chargeMinHold,
                ChargeMaxHold = _chargeMaxHold,
                ChargeMoveScale = _chargeMoveScale,
                ChargeLungeTime = _chargeLungeTime,
                ChargeLungeSpeed = _chargeLungeSpeed,
                ChargePowerMin = _chargePowerMin,
                ChargePowerMax = _chargePowerMax,
                ChargeRecover = _chargeRecover,
                ChargeRecoverOnHit = _chargeRecoverOnHit,
                ChargeCooldown = _chargeCooldown,
                LaunchSpeed = _launchSpeed,
                AirTimeBase = _airTimeBase,
                AirTimePerPower = _airTimePerPower,
                RollDecel = _rollDecel,
                RollStopSpeed = _rollStopSpeed,
                GetUpTime = _getUpTime,
                GetUpImmunity = _getUpImmunity,
                WallBounce = _wallBounce,
                CounterScale = _counterScale,
                ClashDot = _clashDot,
                ClashPower = _clashPower,
                BowlMinSpeed = _bowlMinSpeed,
                BowlTransfer = _bowlTransfer,
                BowlKeep = _bowlKeep,
                GritPerStack = _gritPerStack,
                GritMax = _gritMax,
                ArmorSeconds = _armorSeconds,
                ArmorBouncePower = _armorBouncePower,
                GritAfterArmor = _gritAfterArmor,
                StuckSeconds = _stuckSeconds,
                StuckZone = _stuckZone,
                ChaseBehind = _chaseBehind,
                ChaseScale = _chaseScale,
                TimeLimit = _timeLimit,
                PrepSeconds = _prepSeconds,
                RunnerStartY = _runnerStartY,
                BlockerStartY = _blockerStartY,
                BlockerStartSpread = _blockerStartSpread,
                EndWallMargin = _endWallMargin,
                ProgressStep = _progressStep,
                WatchdogSeconds = _watchdogSeconds,
                WatchdogShift = _watchdogShift,
                WatchdogZone = _watchdogZone,
                WatchdogCarrySeconds = _watchdogCarrySeconds,
                BoxHitsToCollapse = _boxHitsToCollapse,
                BoxHitGap = _boxHitGap,
                AimAssistDegrees = _aimAssistDegrees,
                AimAssistRange = _aimAssistRange,
            };
        }
    }
}
