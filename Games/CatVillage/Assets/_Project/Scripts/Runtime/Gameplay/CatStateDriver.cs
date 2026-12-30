using UnityEngine;
using CatGames.Cats;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 이 게임에서 고양이(플레이어, 주민)의 애니메이션 상태를 정한다. 패키지의 CatAnimator 는 게임을 모르고, 상태는 여기서 온다.
    /// 걷는 중(CatMover 가 켜져 있고 갈 길이 남고 칸을 기다리지 않음)이면 Walk, 아니면 Idle 이다. 잠든 동안(SetAsleep)은 Sleep 이다.
    /// 가구 위에서 쉬는 동안(SetResting, M10h)도 Sleep 이지만 걷기가 먼저다: 잠은 날을 넘기는 흐름의 것이고, 쉬기는 언제든 깨는 모습일 뿐이다.
    /// 침대에서 자는 동안에는 제 그림을 끈다 (SetPictureHidden): 자는 모습은 침대 쪽의 그림이 그린다.
    /// 잠깐의 상태(대화·선물·구매의 기쁨)는 Cheer 가 한 번만 그린다. 서 있는 동안은 끝까지 그리고, 걷기 시작하면 끊는다 (기쁨 그림인 채로 미끄러지지 않는다).
    /// 매 프레임의 갱신은 할당하지 않는다.
    /// </summary>
    [RequireComponent(typeof(CatMover))]
    public sealed class CatStateDriver : MonoBehaviour
    {
        [SerializeField] private CatAnimator _animator;

        private CatMover _mover;
        private bool _isAsleep;
        private bool _isResting;

        /// <summary>그리는 애니메이터.</summary>
        public CatAnimator Animator => _animator;

        /// <summary>잠든 상태로 두었으면 true.</summary>
        public bool IsAsleep => _isAsleep;

        /// <summary>가구 위에서 쉬는 모습으로 두었으면 true. 하루를 넘기는 잠(IsAsleep)과는 다르다.</summary>
        public bool IsResting => _isResting;

        /// <summary>제 그림을 꺼 두었으면 true (침대의 자는 자리가 대신 그리는 동안).</summary>
        public bool IsPictureHidden => !_animator.Renderer.enabled;

        private void Awake()
        {
            _mover = GetComponent<CatMover>();
        }

        private void Update()
        {
            CatAnimState state = DecideState();
            _animator.SetState(state);
            if (state == CatAnimState.Walk)
            {
                // 잠깐의 상태가 남아 있으면 끊는다 (없으면 아무 일도 없다). 바탕을 먼저 정했으니 바로 걷는 그림이 된다.
                _animator.StopOnce();
            }
        }

        /// <summary>true 면 걷기와 상관없이 잠든 모습이다. false 면 다시 걷기·가만히로 돌아간다. 바로 그림에 반영한다.</summary>
        public void SetAsleep(bool isAsleep)
        {
            _isAsleep = isAsleep;
            if (isActiveAndEnabled)
            {
                _animator.SetState(DecideState());
            }
        }

        /// <summary>true 면 서 있는 동안 웅크려 쉬는 모습이다 (PlayerRest). false 면 걷기·가만히로 돌아간다. 바로 그림에 반영한다. 할당이 없다.</summary>
        public void SetResting(bool isResting)
        {
            _isResting = isResting;
            if (isActiveAndEnabled)
            {
                _animator.SetState(DecideState());
            }
        }

        /// <summary>
        /// true 면 제 그림을 끈다: 고양이의 자리(뿌리)와 상태는 그대로이고 보이지만 않는다. 침대의 자는 자리(BedSleepSpot)가 자는 모습을 대신 그리는 동안 쓴다 (M10h).
        /// false 면 다시 그린다. 같은 값을 다시 주어도 된다.
        /// </summary>
        public void SetPictureHidden(bool isHidden)
        {
            _animator.Renderer.enabled = !isHidden;
        }

        /// <summary>기쁨을 잠깐 그린다 (대화, 선물, 구매). 끝나거나 걷기 시작하면 걷기·가만히로 돌아간다.</summary>
        public void Cheer()
        {
            _animator.PlayOnce(CatAnimState.Happy);
        }

        private CatAnimState DecideState()
        {
            if (_isAsleep)
            {
                return CatAnimState.Sleep;
            }

            // 서 있는 주민(대화 중)은 갈 길이 남아도 CatMover 가 꺼져 있다. 칸이 비기를 기다리는 주민(IsHeld)도 서 있다.
            if (_mover.isActiveAndEnabled && _mover.IsMoving && !_mover.IsHeld)
            {
                return CatAnimState.Walk;
            }

            return _isResting ? CatAnimState.Sleep : CatAnimState.Idle;
        }
    }
}
