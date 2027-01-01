using UnityEngine;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Data
{
    /// <summary>옆 당구대의 공, 고양이, 여는 배치, 미리보기의 수치 (M2 §3). 에셋 `SO_CaromTuning_Main`. 값은 `CaromDataBuilder` 가 `Editor/Data/Carom/CaromTuning.txt` 에서 채운다.</summary>
    [CreateAssetMenu(menuName = "CatPool/CaromTuning", fileName = "SO_CaromTuning_Main")]
    public sealed class CaromTuningAsset : ScriptableObject
    {
        // 공과 천
        [SerializeField] private double _ballRadius;
        [SerializeField] private double _topSpeed;
        [SerializeField] private double _leastPower;
        [SerializeField] private double _gravity;
        [SerializeField] private double _slideFriction;
        [SerializeField] private double _rollFriction;
        [SerializeField] private double _sideFade;
        [SerializeField] private double _stopSpeed;
        [SerializeField] private double _tipReach;

        // 부딪힘
        [SerializeField] private double _ballBounce;
        [SerializeField] private double _ballFriction;
        [SerializeField] private double _deadSpeed;
        [SerializeField] private double _cushionBounce;
        [SerializeField] private double _cushionFriction;
        [SerializeField] private double _cushionRollKept;
        [SerializeField] private double _ticksPerSecond;

        // 고양이 (M2 §3.2, §3.4)
        [SerializeField] private double _pawReach;
        [SerializeField] private double _pawHold;
        [SerializeField] private double _pawLeast;
        [SerializeField] private double _pawGap;
        [SerializeField] private double _frontReach;
        [SerializeField] private double _frontWorth;

        // 여는 배치 (M2 §3.5)
        [SerializeField] private double _openGrid;
        [SerializeField] private double _openApart;
        [SerializeField] private double _openAside;
        [SerializeField] private double _fourCueLeast;
        [SerializeField] private double _fourCueMost;
        [SerializeField] private double _fourRedAside;
        [SerializeField] private double _fourRedAlong;
        [SerializeField] private double _threeCueLeast;
        [SerializeField] private double _threeCueMost;
        [SerializeField] private double _threeRestLeast;
        [SerializeField] private double _threeRestMost;

        // 미리보기 (M2 §5.5)
        [SerializeField] private double _previewCushions;
        [SerializeField] private double _previewAfter;
        [SerializeField] private double _previewBounce;
        [SerializeField] private double _previewArrow;
        [SerializeField] private double _previewStep;

        /// <summary>규칙이 읽는 한 벌로 복사한다.</summary>
        public CaromTuning ToTuning()
        {
            return new CaromTuning
            {
                BallRadius = _ballRadius,
                TopSpeed = _topSpeed,
                LeastPower = _leastPower,
                Gravity = _gravity,
                SlideFriction = _slideFriction,
                RollFriction = _rollFriction,
                SideFade = _sideFade,
                StopSpeed = _stopSpeed,
                TipReach = _tipReach,
                BallBounce = _ballBounce,
                BallFriction = _ballFriction,
                DeadSpeed = _deadSpeed,
                CushionBounce = _cushionBounce,
                CushionFriction = _cushionFriction,
                CushionRollKept = _cushionRollKept,
                TicksPerSecond = _ticksPerSecond,
                PawReach = _pawReach,
                PawHold = _pawHold,
                PawLeast = _pawLeast,
                PawGap = _pawGap,
                FrontReach = _frontReach,
                FrontWorth = _frontWorth,
                OpenGrid = _openGrid,
                OpenApart = _openApart,
                OpenAside = _openAside,
                FourCueLeast = _fourCueLeast,
                FourCueMost = _fourCueMost,
                FourRedAside = _fourRedAside,
                FourRedAlong = _fourRedAlong,
                ThreeCueLeast = _threeCueLeast,
                ThreeCueMost = _threeCueMost,
                ThreeRestLeast = _threeRestLeast,
                ThreeRestMost = _threeRestMost,
                PreviewCushions = _previewCushions,
                PreviewAfter = _previewAfter,
                PreviewBounce = _previewBounce,
                PreviewArrow = _previewArrow,
                PreviewStep = _previewStep,
            };
        }
    }
}
