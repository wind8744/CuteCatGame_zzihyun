using UnityEngine;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Data
{
    /// <summary>공, 고양이, 덮치기, 미리보기의 수치 (허브 §6.1–6.4). 에셋 `SO_ShotTuning_Main`. 값은 `GolfDataBuilder` 가 시작값 글에서 채운다.</summary>
    [CreateAssetMenu(menuName = "CatGolf/ShotTuning", fileName = "SO_ShotTuning_Main")]
    public sealed class ShotTuningAsset : ScriptableObject
    {
        // 공
        [SerializeField] private double _ballRadius;
        [SerializeField] private double _rollDecel;
        [SerializeField] private double _sandDecel;
        [SerializeField] private double _minRange;
        [SerializeField] private double _maxRange;
        [SerializeField] private double _pullExponent;
        [SerializeField] private double _stuckTime;

        // 벽과 컵
        [SerializeField] private double _wallHalfThickness;
        [SerializeField] private double _wallBounce;
        [SerializeField] private double _cupRadius;
        [SerializeField] private double _cupSpeed;
        [SerializeField] private double _cupEdgeSpeed;

        // 고양이
        [SerializeField] private double _catSpeed;
        [SerializeField] private double _catStartDelay;
        [SerializeField] private double _catStanceDistance;
        [SerializeField] private double _catStopDistance;
        [SerializeField] private double _catnipBoost;

        // 덮치기
        [SerializeField] private double _pounceReadyTime;
        [SerializeField] private double _pounceReach;
        [SerializeField] private double _pounceLeapTime;
        [SerializeField] private double _batMinSpeed;
        [SerializeField] private double _batAirTime;

        // 다른 고양이와 상자
        [SerializeField] private double _mochiHoldTime;
        [SerializeField] private double _nabiRestTime;
        [SerializeField] private double _boxRadius;
        [SerializeField] private double _boxRestTime;

        // 미리보기 (허브 §6.4)
        [SerializeField] private double _previewLength;
        [SerializeField] private double _previewAfterBounce;

        /// <summary>시뮬레이션이 읽는 한 벌로 복사한다.</summary>
        public ShotTuning ToTuning()
        {
            return new ShotTuning
            {
                BallRadius = _ballRadius,
                RollDecel = _rollDecel,
                SandDecel = _sandDecel,
                MinRange = _minRange,
                MaxRange = _maxRange,
                PullExponent = _pullExponent,
                StuckTime = _stuckTime,
                WallHalfThickness = _wallHalfThickness,
                WallBounce = _wallBounce,
                CupRadius = _cupRadius,
                CupSpeed = _cupSpeed,
                CupEdgeSpeed = _cupEdgeSpeed,
                CatSpeed = _catSpeed,
                CatStartDelay = _catStartDelay,
                CatStanceDistance = _catStanceDistance,
                CatStopDistance = _catStopDistance,
                CatnipBoost = _catnipBoost,
                PounceReadyTime = _pounceReadyTime,
                PounceReach = _pounceReach,
                PounceLeapTime = _pounceLeapTime,
                BatMinSpeed = _batMinSpeed,
                BatAirTime = _batAirTime,
                MochiHoldTime = _mochiHoldTime,
                NabiRestTime = _nabiRestTime,
                BoxRadius = _boxRadius,
                BoxRestTime = _boxRestTime,
                PreviewLength = _previewLength,
                PreviewAfterBounce = _previewAfterBounce,
            };
        }
    }
}
