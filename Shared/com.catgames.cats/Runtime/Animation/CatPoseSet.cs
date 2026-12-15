using System;
using UnityEngine;

namespace CatGames.Cats
{
    /// <summary>
    /// 고양이 한 마리(털 색이 여럿이면 털 하나)의 자세 그림 다섯 장. 그림은 발바닥 가운데가 피벗이다 (게임의 들여오기 규칙).
    /// 게임이 만들고 CatAnimator 가 읽는다. 런타임에 고치지 않는다.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_CatPoseSet_New", menuName = "CatGames/Cats/Cat Pose Set")]
    public sealed class CatPoseSet : ScriptableObject
    {
        [SerializeField] private Sprite _stand;
        [SerializeField] private Sprite _walk;
        [SerializeField] private Sprite _happy;
        [SerializeField] private Sprite _sad;
        [SerializeField] private Sprite _sleep;
        [Tooltip("Square around the head in the Stand sprite, normalized (0..1, origin bottom-left). Used to crop round portraits.")]
        [SerializeField] private Rect _face = new Rect(0f, 0f, 1f, 1f);

        // 자세 그림마다 그림 속 고양이가 보는 옆쪽. 그림마다 꼬리의 자리가 달라 데이터로 둔다 (걷기는 오른쪽, 꼬리가 오른쪽에 나온 선 자세는 왼쪽).
        [Tooltip("Side the cat faces in the Stand sprite (head side, opposite the tail).")]
        [SerializeField] private CatFacing _standFacing;
        [Tooltip("Side the cat faces in the Walk sprite.")]
        [SerializeField] private CatFacing _walkFacing;
        [Tooltip("Side the cat faces in the Happy sprite.")]
        [SerializeField] private CatFacing _happyFacing;
        [Tooltip("Side the cat faces in the Sad sprite.")]
        [SerializeField] private CatFacing _sadFacing;
        [Tooltip("Side the cat faces in the Sleep sprite.")]
        [SerializeField] private CatFacing _sleepFacing;

        /// <summary>다섯 자세에 모두 그림이 있으면 true.</summary>
        public bool IsComplete => _stand != null && _walk != null && _happy != null && _sad != null && _sleep != null;

        /// <summary>
        /// 선 자세 그림에서 머리를 감싸는 사각형. 그림의 크기에 대한 비율이고 원점은 왼쪽 아래다. 동그란 얼굴 그림을 자를 때 쓴다.
        /// 고양이마다 머리의 자리가 달라 데이터로 둔다. 정하지 않았으면 그림 전체다.
        /// </summary>
        public Rect Face => _face;

        // 패키지 빌더(CatPoseSetBuilder)와 테스트만 쓴다 (AssemblyInfo). 런타임에 SO 를 고치지 않는다.
        internal void SetSprites(Sprite stand, Sprite walk, Sprite happy, Sprite sad, Sprite sleep)
        {
            _stand = stand;
            _walk = walk;
            _happy = happy;
            _sad = sad;
            _sleep = sleep;
        }

        // 패키지 빌더(CatPoseSetBuilder)와 테스트만 쓴다 (AssemblyInfo).
        internal void SetFace(Rect face)
        {
            _face = face;
        }

        // 패키지 빌더(CatPoseSetBuilder)와 테스트만 쓴다 (AssemblyInfo).
        internal void SetFacing(CatPose pose, CatFacing facing)
        {
            switch (pose)
            {
                case CatPose.Stand:
                    _standFacing = facing;
                    break;
                case CatPose.Walk:
                    _walkFacing = facing;
                    break;
                case CatPose.Happy:
                    _happyFacing = facing;
                    break;
                case CatPose.Sad:
                    _sadFacing = facing;
                    break;
                case CatPose.Sleep:
                    _sleepFacing = facing;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(pose), pose, "모르는 자세다");
            }
        }

        /// <summary>
        /// 그 자세 그림 속 고양이가 보는 옆쪽 (머리 쪽, 꼬리의 반대). 정하지 않았으면 오른쪽이다. 모르는 자세면 ArgumentOutOfRangeException.
        /// CatAnimator 는 바라볼 쪽이 이것과 다르면 그림을 뒤집는다.
        /// </summary>
        public CatFacing GetFacing(CatPose pose)
        {
            switch (pose)
            {
                case CatPose.Stand:
                    return _standFacing;
                case CatPose.Walk:
                    return _walkFacing;
                case CatPose.Happy:
                    return _happyFacing;
                case CatPose.Sad:
                    return _sadFacing;
                case CatPose.Sleep:
                    return _sleepFacing;
                default:
                    throw new ArgumentOutOfRangeException(nameof(pose), pose, "모르는 자세다");
            }
        }

        /// <summary>그 자세의 그림. 비어 있으면 null. 모르는 자세면 ArgumentOutOfRangeException.</summary>
        public Sprite GetSprite(CatPose pose)
        {
            switch (pose)
            {
                case CatPose.Stand:
                    return _stand;
                case CatPose.Walk:
                    return _walk;
                case CatPose.Happy:
                    return _happy;
                case CatPose.Sad:
                    return _sad;
                case CatPose.Sleep:
                    return _sleep;
                default:
                    throw new ArgumentOutOfRangeException(nameof(pose), pose, "모르는 자세다");
            }
        }
    }
}
