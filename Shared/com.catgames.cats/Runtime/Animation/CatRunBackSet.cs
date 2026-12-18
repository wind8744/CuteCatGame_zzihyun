using System;
using UnityEngine;

namespace CatGames.Cats
{
    /// <summary>
    /// 고양이 한 마리(털 하나)가 위로 달리는 뒷모습 두 장(왼발, 오른발)과 그 정수리의 자리. 쓰는 게임만 CatAnimator.SetRunBack 으로 꽂는다.
    /// CatPoseSet 에 넣지 않고 따로 둔다: 넣으면 뒷모습을 쓰지 않는 게임의 빌드에도 그림이 딸려 들어간다.
    /// 두 장은 서로의 좌우 거울이 아니다 (나비의 무늬). 그래서 뒤집지 않는다. 런타임에 고치지 않는다.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_CatRunBackSet_New", menuName = "CatGames/Cats/Cat Run Back Set")]
    public sealed class CatRunBackSet : ScriptableObject
    {
        [SerializeField] private Sprite _left;
        [SerializeField] private Sprite _right;
        [Tooltip("Top of the skull between the ears in the Left sprite, in units from the feet pivot.")]
        [SerializeField] private Vector2 _leftCrown;
        [Tooltip("Top of the skull between the ears in the Right sprite, in units from the feet pivot.")]
        [SerializeField] private Vector2 _rightCrown;

        /// <summary>두 걸음에 모두 그림이 있으면 true.</summary>
        public bool IsComplete => _left != null && _right != null;

        /// <summary>그 걸음의 그림. 비어 있으면 null. None 이나 모르는 걸음이면 ArgumentOutOfRangeException.</summary>
        public Sprite GetSprite(CatRunBackStep step)
        {
            switch (step)
            {
                case CatRunBackStep.Left:
                    return _left;
                case CatRunBackStep.Right:
                    return _right;
                default:
                    throw new ArgumentOutOfRangeException(nameof(step), step, "그림이 없는 걸음이다");
            }
        }

        /// <summary>그 걸음 그림의 정수리 (귀 사이, 발바닥 피벗에서 잰 유닛). 모자나 깃발을 여기에 꽂는다. None 이나 모르는 걸음이면 ArgumentOutOfRangeException.</summary>
        public Vector2 GetCrown(CatRunBackStep step)
        {
            switch (step)
            {
                case CatRunBackStep.Left:
                    return _leftCrown;
                case CatRunBackStep.Right:
                    return _rightCrown;
                default:
                    throw new ArgumentOutOfRangeException(nameof(step), step, "그림이 없는 걸음이다");
            }
        }

        // 패키지 빌더(CatPoseSetBuilder)와 테스트만 쓴다 (AssemblyInfo). 런타임에 SO 를 고치지 않는다.
        internal void Set(Sprite left, Sprite right, Vector2 leftCrown, Vector2 rightCrown)
        {
            _left = left;
            _right = right;
            _leftCrown = leftCrown;
            _rightCrown = rightCrown;
        }
    }
}
