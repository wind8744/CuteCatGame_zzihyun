using System;
using UnityEngine;
using CatGames.Cats;

namespace CatGames.CatMakja.Data
{
    /// <summary>고양이 하나의 그림: 공통 패키지의 자세 모음과, 이 게임이 깃발·근성 표시를 붙일 자리. 에셋 `SO_CatLook_<이름>` 은 빌더가 만든다.</summary>
    public sealed class CatLookAsset : ScriptableObject
    {
        [SerializeField] private CatPoseSet _poses;

        // CatPose 의 번호 순서
        [SerializeField] private PoseAnchor[] _anchors = Array.Empty<PoseAnchor>();

        // 위로 달리는 뒷모습과 두 걸음(왼발, 오른발)의 자리
        [SerializeField] private CatRunBackSet _runBack;
        [SerializeField] private PoseAnchor[] _runBackAnchors = Array.Empty<PoseAnchor>();
        [SerializeField] private float _runBackReach;

        public CatPoseSet Poses => _poses;

        /// <summary>위로 달리는 뒷모습.</summary>
        public CatRunBackSet RunBack => _runBack;

        /// <summary>뒷모습이 발바닥 가운데에서 옆으로 가장 멀리 나간 거리 (꼬리 끝, u). 표시가 이 밖에 선다.</summary>
        public float RunBackReach => _runBackReach;

        /// <summary>그 자세 그림의 자리.</summary>
        public PoseAnchor GetAnchor(CatPose pose)
        {
            return _anchors[(int)pose];
        }

        /// <summary>그 걸음의 뒷모습 그림의 자리. 걸음은 Left 나 Right 다.</summary>
        public PoseAnchor GetRunBackAnchor(CatRunBackStep step)
        {
            return _runBackAnchors[step == CatRunBackStep.Left ? 0 : 1];
        }
    }
}
