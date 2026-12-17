using System;
using UnityEngine;
using CatGames.Cats;

namespace CatGames.CatMakja.Data
{
    /// <summary>
    /// 고양이 하나의 그림: 공통 패키지의 자세 모음·뒷모습·몸싸움 자세와, 이 게임이 깃발·근성 표시를 붙일 자리. 에셋 `SO_CatLook_<이름>` 은 빌더가 만든다.
    /// 이 게임은 표준 자세의 걷기와 시무룩 그림을 쓰지 않는다: 옆으로 달리는 그림과 눈물 고인 시무룩이 그 자리에 선다 (GetPicture).
    /// </summary>
    public sealed class CatLookAsset : ScriptableObject
    {
        /// <summary>받침 그림의 수: 표준 자세 다섯, 뒷모습 둘, 몸싸움 자세 다섯.</summary>
        public const int BackingCount = 12;

        private const int BackingRunBacks = 5;
        private const int BackingActions = 7;

        [SerializeField] private CatPoseSet _poses;

        // CatPose 의 번호 순서
        [SerializeField] private PoseAnchor[] _anchors = Array.Empty<PoseAnchor>();

        // 위로 달리는 뒷모습과 두 걸음(왼발, 오른발)의 자리
        [SerializeField] private CatRunBackSet _runBack;
        [SerializeField] private PoseAnchor[] _runBackAnchors = Array.Empty<PoseAnchor>();
        [SerializeField] private float _runBackReach;

        // 몸싸움 자세 (옆 달리기 둘, 옆·위 밀치기, 눈물 고인 시무룩)와 그 자리. CatActionPose 의 번호 − 1 순서
        [SerializeField] private CatActionSet _actions;
        [SerializeField] private PoseAnchor[] _actionAnchors = Array.Empty<PoseAnchor>();
        [SerializeField] private float _sideReach;

        // 내 고양이의 몸 뒤에 까는 흰 스티커 테두리. 주인공만 있다: 표준 자세 다섯(CatPose 의 순서. 걷기와 시무룩의 칸은 GetPicture 의 그림 것이다),
        // 뒷모습 둘(왼발, 오른발), 몸싸움 자세 다섯
        [SerializeField] private Sprite[] _backings = Array.Empty<Sprite>();

        public CatPoseSet Poses => _poses;

        /// <summary>위로 달리는 뒷모습.</summary>
        public CatRunBackSet RunBack => _runBack;

        /// <summary>뒷모습이 발바닥 가운데에서 옆으로 가장 멀리 나간 거리 (꼬리 끝, u). 표시가 이 밖에 선다.</summary>
        public float RunBackReach => _runBackReach;

        /// <summary>몸싸움 자세 그림.</summary>
        public CatActionSet Actions => _actions;

        /// <summary>옆모습(달리기, 밀치기)이 발바닥 가운데에서 뒤쪽으로 가장 멀리 나간 거리 (꼬리 끝, u). 표시가 이 밖에 선다.</summary>
        public float SideReach => _sideReach;

        /// <summary>내 고양이의 받침(흰 스티커 테두리)이 있는가. 주인공만 있다.</summary>
        public bool HasBackings => _backings.Length > 0;

        /// <summary>그 몸싸움 자세 그림의 자리. 정수리의 x 는 귀 사이다 (꼬리와 주먹이 머리보다 높아 픽셀로 잴 수 없다).</summary>
        public PoseAnchor GetActionAnchor(CatActionPose pose)
        {
            return _actionAnchors[(int)pose - 1];
        }

        /// <summary>이 게임이 그 표준 자세로 보이는 그림: 걷기는 옆으로 달리는 그림, 시무룩은 눈물 고인 그림이고 나머지는 표준 그림이다 (카드와 메뉴가 쓴다).</summary>
        public Sprite GetPicture(CatPose pose)
        {
            CatActionPose action = ActionOf(pose);
            return action == CatActionPose.None ? _poses.GetSprite(pose) : _actions.GetSprite(action);
        }

        /// <summary>GetPicture 의 그림 속 고양이가 보는 옆쪽.</summary>
        public CatFacing GetPictureFacing(CatPose pose)
        {
            CatActionPose action = ActionOf(pose);
            return action == CatActionPose.None ? _poses.GetFacing(pose) : _actions.GetFacing(action);
        }

        /// <summary>그 그림의 받침 (같은 캔버스, 같은 피벗). action 이 None 이 아니면 그것, 아니고 step 이 None 이 아니면 뒷모습, 둘 다 아니면 표준 자세의 것이다.</summary>
        public Sprite GetBacking(CatPose pose, CatRunBackStep step, CatActionPose action)
        {
            if (action != CatActionPose.None) return _backings[BackingActions + (int)action - 1];
            if (step != CatRunBackStep.None) return _backings[BackingRunBacks + (step == CatRunBackStep.Left ? 0 : 1)];
            return _backings[(int)pose];
        }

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

        // 이 게임이 표준 그림 대신 쓰는 몸싸움 자세. 없으면 None.
        private static CatActionPose ActionOf(CatPose pose)
        {
            switch (pose)
            {
                case CatPose.Walk:
                    return CatActionPose.RunSideA;
                case CatPose.Sad:
                    return CatActionPose.Tearful;
                default:
                    return CatActionPose.None;
            }
        }
    }
}
