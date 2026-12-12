using System;
using UnityEngine;

namespace CatGames.Cats
{
    /// <summary>
    /// 상태 하나를 그리는 법: 어느 자세 그림에 어떤 트윈을 얹는가. 길이는 유닛, 빠르기는 초당 횟수, 늘이기는 비율(0.1 = 10 %)이다.
    /// 트윈은 발바닥(피벗)을 중심으로 그림만 움직인다. 위로 띄우는 것(통통 튀기, 띄우기) 말고는 발바닥이 제자리다.
    /// 값의 원본은 CatMotion 에셋이고 그 에셋은 패키지의 CatMotionBuilder 가 만든다.
    /// </summary>
    [Serializable]
    public struct CatStateMotion
    {
        [SerializeField] private CatAnimState _state;
        [SerializeField] private CatPose _pose;

        [Tooltip("Height of each hop in units. 0 for no hopping.")]
        [SerializeField] private float _hopHeight;
        [Tooltip("Hops per second.")]
        [SerializeField] private float _hopsPerSecond;
        [Tooltip("Squash ratio when the feet touch the ground between hops.")]
        [SerializeField] private float _squash;

        [Tooltip("Constant lift in units (held in the air).")]
        [SerializeField] private float _lift;
        [Tooltip("Constant vertical stretch ratio. Negative squashes.")]
        [SerializeField] private float _stretch;

        [Tooltip("Breathing scale ratio.")]
        [SerializeField] private float _breath;
        [Tooltip("Breaths per second.")]
        [SerializeField] private float _breathsPerSecond;

        [Tooltip("Sway angle in degrees around the feet.")]
        [SerializeField] private float _swayDegrees;
        [Tooltip("Sways per second.")]
        [SerializeField] private float _swaysPerSecond;

        [Tooltip("Sideways shake in units.")]
        [SerializeField] private float _shake;
        [Tooltip("Shakes per second.")]
        [SerializeField] private float _shakesPerSecond;

        [Tooltip("Length in seconds when played once (CatAnimator.PlayOnce). 0 if the state only loops.")]
        [SerializeField] private float _onceSeconds;
        [Tooltip("When played once, the tween fades out to rest by the end.")]
        [SerializeField] private bool _fadesOut;

        public CatStateMotion(
            CatAnimState state,
            CatPose pose,
            float hopHeight = 0f,
            float hopsPerSecond = 0f,
            float squash = 0f,
            float lift = 0f,
            float stretch = 0f,
            float breath = 0f,
            float breathsPerSecond = 0f,
            float swayDegrees = 0f,
            float swaysPerSecond = 0f,
            float shake = 0f,
            float shakesPerSecond = 0f,
            float onceSeconds = 0f,
            bool fadesOut = false)
        {
            _state = state;
            _pose = pose;
            _hopHeight = hopHeight;
            _hopsPerSecond = hopsPerSecond;
            _squash = squash;
            _lift = lift;
            _stretch = stretch;
            _breath = breath;
            _breathsPerSecond = breathsPerSecond;
            _swayDegrees = swayDegrees;
            _swaysPerSecond = swaysPerSecond;
            _shake = shake;
            _shakesPerSecond = shakesPerSecond;
            _onceSeconds = onceSeconds;
            _fadesOut = fadesOut;
        }

        /// <summary>이 줄이 그리는 상태. CatMotion 의 표에서 자기 번호의 자리에 있어야 한다.</summary>
        public CatAnimState State => _state;

        /// <summary>쓰는 자세 그림.</summary>
        public CatPose Pose => _pose;

        /// <summary>한 번 튈 때의 높이 (유닛).</summary>
        public float HopHeight => _hopHeight;

        /// <summary>초당 튀는 횟수.</summary>
        public float HopsPerSecond => _hopsPerSecond;

        /// <summary>발이 닿을 때 눌리는 비율.</summary>
        public float Squash => _squash;

        /// <summary>계속 띄워 두는 높이 (유닛).</summary>
        public float Lift => _lift;

        /// <summary>계속 세로로 늘이는 비율. 음수면 누른다.</summary>
        public float Stretch => _stretch;

        /// <summary>숨쉬기의 크기 비율.</summary>
        public float Breath => _breath;

        /// <summary>초당 숨 쉬는 횟수.</summary>
        public float BreathsPerSecond => _breathsPerSecond;

        /// <summary>발바닥을 중심으로 흔드는 각 (도).</summary>
        public float SwayDegrees => _swayDegrees;

        /// <summary>초당 흔드는 횟수.</summary>
        public float SwaysPerSecond => _swaysPerSecond;

        /// <summary>옆으로 떠는 폭 (유닛).</summary>
        public float Shake => _shake;

        /// <summary>초당 떠는 횟수.</summary>
        public float ShakesPerSecond => _shakesPerSecond;

        /// <summary>한 번만 그릴 때의 길이 (초). 0 이면 되풀이만 하는 상태다.</summary>
        public float OnceSeconds => _onceSeconds;

        /// <summary>한 번만 그릴 때 끝으로 갈수록 트윈이 잦아드는가.</summary>
        public bool FadesOut => _fadesOut;
    }
}
