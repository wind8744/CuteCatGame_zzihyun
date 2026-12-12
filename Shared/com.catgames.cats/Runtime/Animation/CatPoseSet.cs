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

        /// <summary>다섯 자세에 모두 그림이 있으면 true.</summary>
        public bool IsComplete => _stand != null && _walk != null && _happy != null && _sad != null && _sleep != null;

        // 테스트만 쓴다 (AssemblyInfo). 게임의 빌더는 직렬화 필드로 넣는다. 런타임에 SO 를 고치지 않는다.
        internal void SetSprites(Sprite stand, Sprite walk, Sprite happy, Sprite sad, Sprite sleep)
        {
            _stand = stand;
            _walk = walk;
            _happy = happy;
            _sad = sad;
            _sleep = sleep;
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
