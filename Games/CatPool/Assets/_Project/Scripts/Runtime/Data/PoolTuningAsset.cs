using UnityEngine;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Data
{
    /// <summary>공, 고양이, 미리보기의 수치 (허브 §6.1–6.4). 에셋 `SO_PoolTuning_Main`. 값은 `PoolDataBuilder` 가 `Editor/Data/PoolTuning.txt` 에서 채운다.</summary>
    [CreateAssetMenu(menuName = "CatPool/PoolTuning", fileName = "SO_PoolTuning_Main")]
    public sealed class PoolTuningAsset : ScriptableObject
    {
        // 공
        [SerializeField] private double _ballRadius;
        [SerializeField] private double _rollDecel;
        [SerializeField] private double _minSpeed;
        [SerializeField] private double _maxSpeed;
        [SerializeField] private double _ballBounce;
        [SerializeField] private double _cushionBounce;
        [SerializeField] private double _deadSpeed;
        [SerializeField] private double _ticksPerSecond;

        // 고양이
        [SerializeField] private double _catRadius;
        [SerializeField] private double _catBounce;
        [SerializeField] private double _catSlide;
        [SerializeField] private double _pawReach;

        // 판
        [SerializeField] private double _shotLimit;
        [SerializeField] private double _turnShotLimit;
        [SerializeField] private double _rackJitter;
        [SerializeField] private double _cueSpotStep;

        // 미리보기 (허브 §6.4)
        [SerializeField] private double _previewSplit;
        [SerializeField] private double _previewBounce;

        /// <summary>규칙이 읽는 한 벌로 복사한다.</summary>
        public PoolTuning ToTuning()
        {
            return new PoolTuning
            {
                BallRadius = _ballRadius,
                RollDecel = _rollDecel,
                MinSpeed = _minSpeed,
                MaxSpeed = _maxSpeed,
                BallBounce = _ballBounce,
                CushionBounce = _cushionBounce,
                DeadSpeed = _deadSpeed,
                TicksPerSecond = _ticksPerSecond,
                CatRadius = _catRadius,
                CatBounce = _catBounce,
                CatSlide = _catSlide,
                PawReach = _pawReach,
                ShotLimit = _shotLimit,
                TurnShotLimit = _turnShotLimit,
                RackJitter = _rackJitter,
                CueSpotStep = _cueSpotStep,
                PreviewSplit = _previewSplit,
                PreviewBounce = _previewBounce,
            };
        }
    }
}
