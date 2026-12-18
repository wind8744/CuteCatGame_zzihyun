using UnityEngine;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Data
{
    /// <summary>맵 장치의 수치 (허브 §4.4, §9). 에셋 `SO_HazardTuning_Main`. 뜻은 `HazardTuning` 에 적혀 있다.</summary>
    [CreateAssetMenu(menuName = "CatMakja/HazardTuning", fileName = "SO_HazardTuning_Main")]
    public sealed class HazardTuningAsset : ScriptableObject
    {
        [SerializeField] private float _fallRunnerSeconds;
        [SerializeField] private float _fallBlockerSeconds;
        [SerializeField] private float _fallDropSeconds;
        [SerializeField] private float _fallInset;
        [SerializeField] private float _windPeriodSeconds;
        [SerializeField] private float _windWarnSeconds;
        [SerializeField] private float _windBlowSeconds;
        [SerializeField] private float _windSpeed;
        [SerializeField] private float _windTumbleScale;
        [SerializeField] private float _wetRollScale;
        [SerializeField] private float _bootPeriodSeconds;
        [SerializeField] private float _bootWarnSeconds;
        [SerializeField] private float _bootSpeed;
        [SerializeField] private float _bootRadius;
        [SerializeField] private float _bootPower;
        [SerializeField] private float _patrolSpeed;
        [SerializeField] private float _patrolRadius;
        [SerializeField] private float _patrolPower;
        [SerializeField] private float _patrolTurnSeconds;

        /// <summary>시뮬레이션에 넘길 복사본.</summary>
        public HazardTuning ToSim()
        {
            return new HazardTuning
            {
                FallRunnerSeconds = _fallRunnerSeconds,
                FallBlockerSeconds = _fallBlockerSeconds,
                FallDropSeconds = _fallDropSeconds,
                FallInset = _fallInset,
                WindPeriodSeconds = _windPeriodSeconds,
                WindWarnSeconds = _windWarnSeconds,
                WindBlowSeconds = _windBlowSeconds,
                WindSpeed = _windSpeed,
                WindTumbleScale = _windTumbleScale,
                WetRollScale = _wetRollScale,
                BootPeriodSeconds = _bootPeriodSeconds,
                BootWarnSeconds = _bootWarnSeconds,
                BootSpeed = _bootSpeed,
                BootRadius = _bootRadius,
                BootPower = _bootPower,
                PatrolSpeed = _patrolSpeed,
                PatrolRadius = _patrolRadius,
                PatrolPower = _patrolPower,
                PatrolTurnSeconds = _patrolTurnSeconds,
            };
        }
    }
}
