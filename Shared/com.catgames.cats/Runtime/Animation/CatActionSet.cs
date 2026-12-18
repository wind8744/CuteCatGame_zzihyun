using System;
using UnityEngine;

namespace CatGames.Cats
{
    /// <summary>
    /// 고양이 한 마리(털 하나)의 몸싸움 자세 그림 다섯 장과 그 정수리의 자리. 쓰는 게임만 CatAnimator.SetActions 로 꽂는다.
    /// CatPoseSet 에 넣지 않고 따로 둔다: 넣으면 이 그림을 쓰지 않는 게임의 빌드에도 딸려 들어간다 (CatRunBackSet 과 같은 까닭).
    /// 옆모습 셋은 오른쪽을 본다. 위로 밀치기는 뒷모습이라 뒤집지 않는다. 런타임에 고치지 않는다.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_CatActionSet_New", menuName = "CatGames/Cats/Cat Action Set")]
    public sealed class CatActionSet : ScriptableObject
    {
        [SerializeField] private Sprite _runSideA;
        [SerializeField] private Sprite _runSideB;
        [SerializeField] private Sprite _shoveSide;
        [SerializeField] private Sprite _shoveBack;
        [SerializeField] private Sprite _tearful;

        // 정수리: 귀 사이의 두개골 맨 위 (발바닥 피벗에서 잰 유닛, 그림이 뒤집히지 않았을 때)
        [Tooltip("Top of the skull between the ears, in units from the feet pivot (unflipped).")]
        [SerializeField] private Vector2 _runSideACrown;
        [SerializeField] private Vector2 _runSideBCrown;
        [SerializeField] private Vector2 _shoveSideCrown;
        [SerializeField] private Vector2 _shoveBackCrown;
        [SerializeField] private Vector2 _tearfulCrown;

        // 앞을 보고 앉은 그림이라 옆쪽은 꼬리와 무늬로만 갈린다. 선 자세 그림과 같은 쪽으로 두어야 서다가 울 때 무늬가 뒤바뀌지 않는다.
        [Tooltip("Side the cat faces in the Tearful sprite. Keep it the same as the Stand sprite of the pose set.")]
        [SerializeField] private CatFacing _tearfulFacing;

        /// <summary>다섯 자세에 모두 그림이 있으면 true.</summary>
        public bool IsComplete => _runSideA != null && _runSideB != null && _shoveSide != null && _shoveBack != null && _tearful != null;

        /// <summary>그 자세의 그림. 비어 있으면 null. None 이나 모르는 자세면 ArgumentOutOfRangeException.</summary>
        public Sprite GetSprite(CatActionPose pose)
        {
            switch (pose)
            {
                case CatActionPose.RunSideA:
                    return _runSideA;
                case CatActionPose.RunSideB:
                    return _runSideB;
                case CatActionPose.ShoveSide:
                    return _shoveSide;
                case CatActionPose.ShoveBack:
                    return _shoveBack;
                case CatActionPose.Tearful:
                    return _tearful;
                default:
                    throw new ArgumentOutOfRangeException(nameof(pose), pose, "그림이 없는 자세다");
            }
        }

        /// <summary>그 자세 그림의 정수리 (귀 사이, 발바닥 피벗에서 잰 유닛, 뒤집히지 않았을 때). 모자나 깃발을 여기에 꽂는다. None 이나 모르는 자세면 ArgumentOutOfRangeException.</summary>
        public Vector2 GetCrown(CatActionPose pose)
        {
            switch (pose)
            {
                case CatActionPose.RunSideA:
                    return _runSideACrown;
                case CatActionPose.RunSideB:
                    return _runSideBCrown;
                case CatActionPose.ShoveSide:
                    return _shoveSideCrown;
                case CatActionPose.ShoveBack:
                    return _shoveBackCrown;
                case CatActionPose.Tearful:
                    return _tearfulCrown;
                default:
                    throw new ArgumentOutOfRangeException(nameof(pose), pose, "그림이 없는 자세다");
            }
        }

        /// <summary>
        /// 그 자세 그림 속 고양이가 보는 옆쪽. 옆모습과 위로 밀치기(오른쪽으로 기운다)는 오른쪽이고, 눈물 고인 시무룩은 고양이마다 다르다.
        /// None 이나 모르는 자세면 ArgumentOutOfRangeException.
        /// </summary>
        public CatFacing GetFacing(CatActionPose pose)
        {
            switch (pose)
            {
                case CatActionPose.RunSideA:
                case CatActionPose.RunSideB:
                case CatActionPose.ShoveSide:
                case CatActionPose.ShoveBack:
                    return CatFacing.Right;
                case CatActionPose.Tearful:
                    return _tearfulFacing;
                default:
                    throw new ArgumentOutOfRangeException(nameof(pose), pose, "그림이 없는 자세다");
            }
        }

        // 패키지 빌더(CatPoseSetBuilder)와 테스트만 쓴다 (AssemblyInfo). 런타임에 SO 를 고치지 않는다.
        internal void SetSprites(Sprite runSideA, Sprite runSideB, Sprite shoveSide, Sprite shoveBack, Sprite tearful)
        {
            _runSideA = runSideA;
            _runSideB = runSideB;
            _shoveSide = shoveSide;
            _shoveBack = shoveBack;
            _tearful = tearful;
        }

        // 패키지 빌더(CatPoseSetBuilder)와 테스트만 쓴다 (AssemblyInfo).
        internal void SetCrown(CatActionPose pose, Vector2 crown)
        {
            switch (pose)
            {
                case CatActionPose.RunSideA:
                    _runSideACrown = crown;
                    break;
                case CatActionPose.RunSideB:
                    _runSideBCrown = crown;
                    break;
                case CatActionPose.ShoveSide:
                    _shoveSideCrown = crown;
                    break;
                case CatActionPose.ShoveBack:
                    _shoveBackCrown = crown;
                    break;
                case CatActionPose.Tearful:
                    _tearfulCrown = crown;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(pose), pose, "그림이 없는 자세다");
            }
        }

        // 패키지 빌더(CatPoseSetBuilder)와 테스트만 쓴다 (AssemblyInfo).
        internal void SetTearfulFacing(CatFacing facing)
        {
            _tearfulFacing = facing;
        }
    }
}
