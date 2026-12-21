using UnityEngine;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Data
{
    /// <summary>소품 다섯의 규칙 수치 (허브 §8). 에셋 `SO_ItemTuning_Main`. 뜻은 `ItemTuning` 에 적혀 있다.</summary>
    [CreateAssetMenu(menuName = "CatMakja/ItemTuning", fileName = "SO_ItemTuning_Main")]
    public sealed class ItemTuningAsset : ScriptableObject
    {
        // 함께
        [SerializeField] private int _usesPerTurn;
        [SerializeField] private int _vacuumUsesPerTurn;
        [SerializeField] private float _reuseSeconds;
        [SerializeField] private float _pressBufferSeconds;
        [SerializeField] private float _frontDegrees;

        // 털실 뭉치
        [SerializeField] private float _yarnThrowSeconds;
        [SerializeField] private float _yarnSpeed;
        [SerializeField] private float _yarnRadius;
        [SerializeField] private float _yarnPower;
        [SerializeField] private int _yarnMaxBounces;
        [SerializeField] private float _yarnLifeSeconds;
        [SerializeField] private float _yarnAimRange;

        // 상자
        [SerializeField] private float _boxSeconds;
        [SerializeField] private float _boxMoveScale;
        [SerializeField] private int _boxFrontHits;
        [SerializeField] private float _boxBouncePower;

        // 용수철 발판
        [SerializeField] private float _springPlaceSeconds;
        [SerializeField] private float _springPlaceAhead;
        [SerializeField] private float _springRadius;
        [SerializeField] private float _springDistance;
        [SerializeField] private float _springFlySeconds;
        [SerializeField] private float _springLandRadius;
        [SerializeField] private float _springLandPower;
        [SerializeField] private float _springLandRecover;
        [SerializeField] private float _springLifeSeconds;
        [SerializeField] private int _springUses;
        [SerializeField] private float _springRearmSeconds;

        // 오이
        [SerializeField] private float _cucumberArmSeconds;
        [SerializeField] private float _cucumberRollAhead;
        [SerializeField] private float _cucumberRadius;
        [SerializeField] private float _cucumberJump;
        [SerializeField] private float _cucumberJumpSeconds;
        [SerializeField] private float _cucumberStunSeconds;
        [SerializeField] private float _cucumberLifeSeconds;
        [SerializeField] private float _cucumberBody;

        // 로봇 청소기
        [SerializeField] private float _vacuumMountSeconds;
        [SerializeField] private float _vacuumStepOffSeconds;
        [SerializeField] private float _vacuumSeconds;
        [SerializeField] private float _vacuumSpeed;
        [SerializeField] private float _vacuumTurnDegrees;
        [SerializeField] private float _vacuumRadius;
        [SerializeField] private float _vacuumPower;
        [SerializeField] private float _vacuumCrashDegrees;
        [SerializeField] private float _vacuumDizzySeconds;

        /// <summary>시뮬레이션에 넘길 복사본.</summary>
        public ItemTuning ToSim()
        {
            return new ItemTuning
            {
                UsesPerTurn = _usesPerTurn,
                VacuumUsesPerTurn = _vacuumUsesPerTurn,
                ReuseSeconds = _reuseSeconds,
                PressBufferSeconds = _pressBufferSeconds,
                FrontDegrees = _frontDegrees,
                YarnThrowSeconds = _yarnThrowSeconds,
                YarnSpeed = _yarnSpeed,
                YarnRadius = _yarnRadius,
                YarnPower = _yarnPower,
                YarnMaxBounces = _yarnMaxBounces,
                YarnLifeSeconds = _yarnLifeSeconds,
                YarnAimRange = _yarnAimRange,
                BoxSeconds = _boxSeconds,
                BoxMoveScale = _boxMoveScale,
                BoxFrontHits = _boxFrontHits,
                BoxBouncePower = _boxBouncePower,
                SpringPlaceSeconds = _springPlaceSeconds,
                SpringPlaceAhead = _springPlaceAhead,
                SpringRadius = _springRadius,
                SpringDistance = _springDistance,
                SpringFlySeconds = _springFlySeconds,
                SpringLandRadius = _springLandRadius,
                SpringLandPower = _springLandPower,
                SpringLandRecover = _springLandRecover,
                SpringLifeSeconds = _springLifeSeconds,
                SpringUses = _springUses,
                SpringRearmSeconds = _springRearmSeconds,
                CucumberArmSeconds = _cucumberArmSeconds,
                CucumberRollAhead = _cucumberRollAhead,
                CucumberRadius = _cucumberRadius,
                CucumberJump = _cucumberJump,
                CucumberJumpSeconds = _cucumberJumpSeconds,
                CucumberStunSeconds = _cucumberStunSeconds,
                CucumberLifeSeconds = _cucumberLifeSeconds,
                CucumberBody = _cucumberBody,
                VacuumMountSeconds = _vacuumMountSeconds,
                VacuumStepOffSeconds = _vacuumStepOffSeconds,
                VacuumSeconds = _vacuumSeconds,
                VacuumSpeed = _vacuumSpeed,
                VacuumTurnDegrees = _vacuumTurnDegrees,
                VacuumRadius = _vacuumRadius,
                VacuumPower = _vacuumPower,
                VacuumCrashDegrees = _vacuumCrashDegrees,
                VacuumDizzySeconds = _vacuumDizzySeconds,
            };
        }
    }
}
