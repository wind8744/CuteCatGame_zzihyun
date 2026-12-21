using System;
using UnityEngine;
using CatGames.Core;

namespace CatGames.Cats
{
    /// <summary>
    /// 고양이 한 마리를 표준 상태 열로 그린다: 상태의 자세 그림(CatPoseSet)을 SpriteRenderer 에 넣고 트윈(CatMotion)을 그 Transform 에 건다.
    /// 그림은 이 오브젝트의 자식이어야 한다. 트윈은 자식만 움직이므로 이 오브젝트의 자리(이동, 충돌, 정렬의 발바닥)는 그대로다.
    /// 상태는 쓰는 쪽(게임)이 정한다: SetState 는 되풀이하는 바탕 상태, PlayOnce 는 잠깐 그린 뒤 바탕으로 돌아가는 상태다. 잠깐의 상태를 끝나기 전에 끊는 것은 StopOnce 다 (걷기 시작할 때).
    /// 바라보는 좌우(SetFacingLeft)는 쓰는 쪽이 정하고, 자세 그림마다 원래 보는 쪽(CatPoseSet.GetFacing)과 견주어 그림을 뒤집는다 (SpriteRenderer.flipX).
    /// 위로 달리는 뒷모습(CatRunBackSet)은 선택이다: 꽂은 게임만 SetRunBackStep 으로 걸음마다 켠다. 걷는 자세의 상태에서만 보인다.
    /// 몸싸움 자세(CatActionSet)도 선택이다: 꽂은 게임만 SetActionPose 로 켜고, 켠 동안은 상태와 상관없이 그 그림이다 (트윈은 상태의 것 그대로).
    /// 매 프레임의 갱신(Update, Tick)은 할당하지 않는다. 그림의 쉬는 자세는 자리 0, 크기 1, 회전 0 이다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CatAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private CatPoseSet _poses;
        [SerializeField] private CatMotion _motion;

        private CatAnimState _baseState;
        private CatAnimState _state;
        private float _time;
        private float _onceLeft;
        private float _onceLength;
        private bool _isReady;
        private bool _isFacingLeft;
        private CatRunBackSet _runBack;
        private CatRunBackStep _runBackStep;
        private CatActionSet _actions;
        private CatActionPose _actionPose;

        // 지금 상태 위에 더하는 짧은 트윈 (Nudge): 남은 시간, 전체 시간, 가장 높이 뜨는 거리, 가장 크게 기우는 각.
        private float _nudgeLeft;
        private float _nudgeLength;
        private float _nudgeLift;
        private float _nudgeDegrees;

        /// <summary>지금 그리는 상태 (한 번만 그리는 중이면 그 상태).</summary>
        public CatAnimState State => _state;

        /// <summary>되풀이하는 바탕 상태. 한 번만 그리는 상태가 끝나면 여기로 돌아온다.</summary>
        public CatAnimState BaseState => _baseState;

        /// <summary>PlayOnce 로 시작한 상태를 그리는 중이면 true.</summary>
        public bool IsPlayingOnce => _onceLeft > 0f;

        /// <summary>지금 쓰는 자세 그림 모음.</summary>
        public CatPoseSet Poses => _poses;

        /// <summary>고양이가 왼쪽을 보면 true. 그림이 뒤집혔는지(flipX)가 아니라 고양이가 보는 쪽이다.</summary>
        public bool IsFacingLeft => _isFacingLeft;

        /// <summary>지금 뒷모습 그림을 그리고 있으면 true.</summary>
        public bool IsShowingRunBack =>
            _isReady && !IsShowingAction && _runBackStep != CatRunBackStep.None && _runBack != null && _motion.Get(_state).Pose == CatPose.Walk;

        /// <summary>지금 몸싸움 자세 그림을 그리고 있으면 true.</summary>
        public bool IsShowingAction => _isReady && _actionPose != CatActionPose.None && _actions != null;

        /// <summary>지금 그리는 몸싸움 자세. 그리고 있지 않으면 None 이다 (켰어도 꽂은 모음이 없으면 None).</summary>
        public CatActionPose ActionPose => IsShowingAction ? _actionPose : CatActionPose.None;

        /// <summary>Nudge 로 더한 짧은 트윈이 아직 남아 있으면 true.</summary>
        public bool IsNudging => _nudgeLeft > 0f;

        /// <summary>그림을 그리는 SpriteRenderer (트윈이 걸리는 자식).</summary>
        public SpriteRenderer Renderer => _renderer;

        private void Awake()
        {
            _isReady = Validate();
            if (!_isReady)
            {
                enabled = false;
                return;
            }

            Enter(_baseState);
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        private void OnDisable()
        {
            // 꺼진 채로 공중에 멈춰 있지 않게 쉬는 자세로 둔다.
            _nudgeLeft = 0f;
            if (_renderer != null)
            {
                ApplyFrame(CatTweenFrame.Rest);
            }
        }

        /// <summary>
        /// 되풀이하는 바탕 상태를 정한다. 같은 상태면 아무것도 하지 않는다 (매 프레임 불러도 되고 할당이 없다). 한 번만 그리는 중이면 그것이 끝난 뒤에 바뀐다 (바로 바꾸려면 이어서 StopOnce).
        /// Awake 전에 불러도 된다.
        /// </summary>
        public void SetState(CatAnimState state)
        {
            ThrowIfUnknown(state);
            _baseState = state;

            // 켜지기 전이면 Awake 가 바탕 상태로 시작한다.
            if (!_isReady || _onceLeft > 0f || state == _state)
            {
                return;
            }

            Enter(state);
        }

        /// <summary>
        /// 그 상태를 표의 길이(OnceSeconds)만큼 그린 뒤 바탕 상태로 돌아간다. 이미 한 번만 그리는 중이면 새로 시작한다.
        /// 표의 길이가 0 인 상태(되풀이만 하는 상태)면 ArgumentException.
        /// </summary>
        public void PlayOnce(CatAnimState state)
        {
            ThrowIfUnknown(state);
            RequireReady();
            float seconds = _motion.Get(state).OnceSeconds;
            if (seconds <= 0f)
            {
                throw new ArgumentException(state + " 은 한 번만 그리는 길이가 없다 (CatMotion 의 OnceSeconds)", nameof(state));
            }

            Enter(state);
            _onceLeft = seconds;
            _onceLength = seconds;
        }

        /// <summary>
        /// 한 번만 그리던 것(PlayOnce)을 끝나기 전에 끊고 바탕 상태로 돌아간다: 그림과 트윈이 바탕 상태의 처음부터 시작한다. 끊었으면 true 다.
        /// 한 번만 그리는 중이 아니면 아무것도 바꾸지 않고 false 다 (되풀이하는 트윈도 끊기지 않으니 매 프레임 불러도 된다). Awake 전에 불러도 된다.
        /// 더해 둔 짧은 트윈(Nudge), 볼 쪽, 뒷모습의 걸음, 몸싸움 자세는 그대로다. 할당이 없다.
        /// </summary>
        public bool StopOnce()
        {
            // 한 번만 그리는 중이면 이미 켜진 뒤다 (PlayOnce 는 켜지기 전에 던진다).
            if (_onceLeft <= 0f)
            {
                return false;
            }

            Enter(_baseState);
            return true;
        }

        /// <summary>
        /// 지금 상태와 자세 그림은 그대로 두고 그 위에 짧은 트윈 하나를 seconds 초 동안 더한다: 그림이 lift 만큼 떴다가(통 튐) 내려오고, degrees 만큼 기울었다가(갸웃) 돌아온다.
        /// 세기는 반 사인(0 → 1 → 0)이라 끝에서 쉬는 자세의 트윈으로 이어진다. 걷는 중에 불러도 걷기 그림과 트윈이 끊기지 않는다. 이미 하는 중이면 새로 시작한다.
        /// seconds 가 0 이하면 ArgumentOutOfRangeException. 할당이 없다.
        /// </summary>
        public void Nudge(float lift, float degrees, float seconds)
        {
            if (seconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "짧은 트윈의 시간은 0 보다 커야 한다");
            }

            _nudgeLift = lift;
            _nudgeDegrees = degrees;
            _nudgeLeft = seconds;
            _nudgeLength = seconds;
        }

        /// <summary>자세 그림 모음을 바꾼다 (털 색 바꾸기). 그리는 그림이 그 자리에서 바뀐다. Awake 전에 불러도 된다.</summary>
        public void SetPoses(CatPoseSet poses)
        {
            if (poses == null)
            {
                throw new ArgumentNullException(nameof(poses));
            }

            _poses = poses;
            if (_isReady)
            {
                ShowPose();
            }
        }

        /// <summary>
        /// 고양이가 볼 옆쪽을 정한다. 자세 그림마다 원래 보는 쪽이 달라, 그림을 뒤집을지는 지금 자세와 함께 정한다 (자세가 바뀌어도 보는 쪽은 그대로다).
        /// Awake 전에 불러도 된다. 할당이 없다.
        /// </summary>
        public void SetFacingLeft(bool isFacingLeft)
        {
            _isFacingLeft = isFacingLeft;
            if (_isReady)
            {
                ApplyFlip();
            }
        }

        /// <summary>
        /// 위로 달리는 뒷모습을 꽂는다. null 이면 뺀다. 털을 바꿀 때 SetPoses 와 함께 부른다. Awake 전에 불러도 된다.
        /// 그림이 모자란 모음이면 ArgumentException.
        /// </summary>
        public void SetRunBack(CatRunBackSet runBack)
        {
            if (runBack != null && !runBack.IsComplete)
            {
                throw new ArgumentException("뒷모습 그림이 모자란다: " + runBack.name, nameof(runBack));
            }

            _runBack = runBack;
            if (_isReady)
            {
                ShowPose();
            }
        }

        /// <summary>
        /// 뒷모습의 걸음을 정한다. None 이면 표준 자세로 돌아간다. 걷는 자세(Walk, Run 상태)일 때만 보이고, 꽂은 뒷모습이 없으면 아무것도 바뀌지 않는다.
        /// 상태와 트윈은 그대로다. 뒷모습은 좌우로 뒤집지 않는다. 같은 걸음이면 아무것도 하지 않는다. 할당이 없다.
        /// </summary>
        public void SetRunBackStep(CatRunBackStep step)
        {
            if (step < CatRunBackStep.None || step > CatRunBackStep.Right)
            {
                throw new ArgumentOutOfRangeException(nameof(step), step, "모르는 걸음이다");
            }

            if (_runBackStep == step)
            {
                return;
            }

            _runBackStep = step;
            if (_isReady)
            {
                ShowPose();
            }
        }

        /// <summary>
        /// 몸싸움 자세 그림을 꽂는다. null 이면 뺀다. 털을 바꿀 때 SetPoses 와 함께 부른다. Awake 전에 불러도 된다.
        /// 그림이 모자란 모음이면 ArgumentException.
        /// </summary>
        public void SetActions(CatActionSet actions)
        {
            if (actions != null && !actions.IsComplete)
            {
                throw new ArgumentException("몸싸움 자세 그림이 모자란다: " + actions.name, nameof(actions));
            }

            _actions = actions;
            if (_isReady)
            {
                ShowPose();
            }
        }

        /// <summary>
        /// 몸싸움 자세를 정한다. None 이면 표준 자세(와 뒷모습)로 돌아간다. 켠 동안은 어느 상태에서나 그 그림이고 뒷모습보다 먼저다. 꽂은 모음이 없으면 아무것도 바뀌지 않는다.
        /// 상태와 트윈은 그대로다. 옆모습과 시무룩은 볼 쪽(SetFacingLeft)에 맞춰 뒤집고, 위로 밀치기는 뒷모습이라 뒤집지 않는다. 같은 자세면 아무것도 하지 않는다. 할당이 없다.
        /// </summary>
        public void SetActionPose(CatActionPose pose)
        {
            if (pose < CatActionPose.None || pose > CatActionPose.Tearful)
            {
                throw new ArgumentOutOfRangeException(nameof(pose), pose, "모르는 자세다");
            }

            if (_actionPose == pose)
            {
                return;
            }

            _actionPose = pose;
            if (_isReady)
            {
                ShowPose();
            }
        }

        /// <summary>시간을 deltaTime 초 흘리고 그림과 트윈을 갱신한다. Update 가 매 프레임 부르는 것과 같은 길이고 테스트가 시간을 넘길 때도 쓴다. 할당이 없다.</summary>
        public void Tick(float deltaTime)
        {
            if (!_isReady)
            {
                return;
            }

            _time += deltaTime;
            float envelope = 1f;
            if (_onceLeft > 0f)
            {
                _onceLeft -= deltaTime;
                if (_onceLeft <= 0f)
                {
                    _onceLeft = 0f;
                    Enter(_baseState);
                }
                else if (_motion.Get(_state).FadesOut)
                {
                    envelope = _onceLeft / _onceLength;
                }
            }

            CatStateMotion motion = _motion.Get(_state);
            CatTweenFrame frame = CatTween.Evaluate(motion, _time, envelope);
            if (_nudgeLeft > 0f)
            {
                _nudgeLeft = Mathf.Max(0f, _nudgeLeft - deltaTime);
                float weight = Mathf.Sin((1f - _nudgeLeft / _nudgeLength) * Mathf.PI);
                frame = new CatTweenFrame(
                    frame.Offset + new Vector2(0f, _nudgeLift * weight), frame.Scale, frame.Angle + _nudgeDegrees * weight);
            }

            ApplyFrame(frame);
        }

        // 테스트만 쓴다 (AssemblyInfo). 게임은 빌더가 직렬화 필드로 넣는다. Awake 전에만 부른다.
        internal void SetReferences(SpriteRenderer renderer, CatPoseSet poses, CatMotion motion)
        {
            _renderer = renderer;
            _poses = poses;
            _motion = motion;
        }

        // 참조와 표를 확인한다. 틀리면 기록하고 이 컴포넌트를 쓰지 않는다.
        private bool Validate()
        {
            if (_renderer == null || _poses == null || _motion == null)
            {
                CatLog.Error("[CatAnimator] MissingReference: 그림·자세 모음·표 중 비어 있는 것이 있다", this);
                return false;
            }

            if (_renderer.transform == transform || !_renderer.transform.IsChildOf(transform))
            {
                // 이 오브젝트 자신을 움직이면 발바닥(이동·정렬의 기준)이 함께 움직인다.
                CatLog.Error("[CatAnimator] RendererNotChild: 그림은 이 오브젝트의 자식이어야 한다", this);
                return false;
            }

            if (!_motion.IsValid(out string error))
            {
                CatLog.Error("[CatAnimator] InvalidMotion: " + error, this);
                return false;
            }

            return true;
        }

        private void Enter(CatAnimState state)
        {
            _state = state;
            _time = 0f;
            _onceLeft = 0f;
            ShowPose();
            ApplyFrame(CatTween.Evaluate(_motion.Get(state), 0f, 1f));
        }

        private void ShowPose()
        {
            if (IsShowingAction)
            {
                _renderer.sprite = _actions.GetSprite(_actionPose);
            }
            else
            {
                _renderer.sprite = IsShowingRunBack ? _runBack.GetSprite(_runBackStep) : _poses.GetSprite(_motion.Get(_state).Pose);
            }

            ApplyFlip();
        }

        // 그림이 원래 보는 쪽과 볼 쪽이 다르면 뒤집는다. 뒷모습은 뒤집으면 무늬의 자리가 바뀌므로 그대로 둔다.
        private void ApplyFlip()
        {
            if (IsShowingAction)
            {
                bool actionFacesLeft = _actions.GetFacing(_actionPose) == CatFacing.Left;
                _renderer.flipX = _actionPose != CatActionPose.ShoveBack && _isFacingLeft != actionFacesLeft;
                return;
            }

            if (IsShowingRunBack)
            {
                _renderer.flipX = false;
                return;
            }

            bool spriteFacesLeft = _poses.GetFacing(_motion.Get(_state).Pose) == CatFacing.Left;
            _renderer.flipX = _isFacingLeft != spriteFacesLeft;
        }

        private void ApplyFrame(CatTweenFrame frame)
        {
            Transform body = _renderer.transform;
            body.localPosition = new Vector3(frame.Offset.x, frame.Offset.y, 0f);
            body.localScale = new Vector3(frame.Scale.x, frame.Scale.y, 1f);
            body.localRotation = Quaternion.Euler(0f, 0f, frame.Angle);
        }

        private void RequireReady()
        {
            if (!_isReady)
            {
                throw new InvalidOperationException("CatAnimator 가 준비되지 않았다 (켜진 적이 없거나 참조가 비어 있다)");
            }
        }

        private static void ThrowIfUnknown(CatAnimState state)
        {
            if (state < CatAnimState.Idle || state > CatAnimState.Hurt)
            {
                throw new ArgumentOutOfRangeException(nameof(state), state, "모르는 상태다");
            }
        }
    }
}
