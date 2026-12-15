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

        public CatPoseSet Poses => _poses;

        /// <summary>그 자세 그림의 자리.</summary>
        public PoseAnchor GetAnchor(CatPose pose)
        {
            return _anchors[(int)pose];
        }
    }
}
