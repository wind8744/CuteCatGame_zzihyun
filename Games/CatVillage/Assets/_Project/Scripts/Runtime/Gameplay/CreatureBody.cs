using UnityEngine;
using CatGames.Cats;
using CatGames.CatVillage.Data;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 목장 동물과 애완동물의 몸 (M11c S21). 그림(SpriteRenderer)과 같은 오브젝트에 붙고, 뿌리의 CatAnimator 가 이 그림을 숨·걸음·기쁨의 트윈으로 움직인다.
    /// 여기서 하는 일은 넷이다: 여럿이 같은 박자로 숨 쉬지 않게 처음의 때를 어긋나게 하고, 가만히 있는 동안 가끔 혼자 꼼지락거리고 (끄덕임, 작은 통 튐, 돌아보기),
    /// 볼 필요가 없을 때 트윈을 멈추고 (화면 밖, 그리고 오는 연출이 그림의 틀을 움직이는 동안),
    /// 머리 위의 표시를 보는 쪽의 머리 위에 둔다 (SetFacingLeft. 머리가 몸의 가운데에 없는 소·닭·다람쥐는 돌아볼 때 표시도 함께 옮겨 간다, M11c S22b).
    /// 그림의 부모(틀)가 크기와 발의 자리를 갖고 트윈은 그 안의 그림만 움직인다. 그래서 크기·자리를 재는 것(대상 표시, 배치 시험)은 틀에서 잰다.
    /// 화면 밖인가는 카메라의 사각형으로 스스로 본다. Unity 의 OnBecameInvisible 을 쓰지 않는 까닭: 배치 모드의 시험에서는 카메라가 캡처 때만 그려,
    /// 찍은 다음 프레임에 "안 보임" 이 와서 찍을 때마다 움직임이 멈춘다 (실측).
    /// 상태는 주인(Animal, Pet)이 CatAnimator 에 정한다. 짧은 답(통 튐, 끄덕임, 고개 젓기)은 자세를 바꾸지 않고 여기서 더한다. 매 프레임의 갱신은 할당하지 않는다.
    /// 움직임 표의 상태 가운데 동물이 제 뜻으로 쓰지 않는 자리에 반응을 담았다 (표는 상태마다 한 줄이다): 쓰다듬기 PatState, 큰 기쁨 BigCheerState, 친구가 됨 BefriendState, 떠나는 달리기 LeaveState.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class CreatureBody : MonoBehaviour
    {
        /// <summary>쓰다듬을 받은 짧은 기쁨의 줄 (움직임 표에서 착지의 자리).</summary>
        public const CatAnimState PatState = CatAnimState.Land;

        /// <summary>좋아하는 먹이와 하트가 오른 순간의 큰 기쁨의 줄 (점프의 자리).</summary>
        public const CatAnimState BigCheerState = CatAnimState.Jump;

        /// <summary>친구가 된 순간의 가장 큰 기쁨의 줄 (떨어지기의 자리).</summary>
        public const CatAnimState BefriendState = CatAnimState.Fall;

        /// <summary>새 친구가 집으로 달려가는 줄 (달리기의 자리). 되풀이한다.</summary>
        public const CatAnimState LeaveState = CatAnimState.Run;

        // 씨앗을 0..1 로 흩는 걸음 (황금비의 소수부). 이웃한 번호가 고르게 떨어진다.
        private const float PhaseStep = 0.61803399f;

        // 난수 (LCG, Numerical Recipes 의 상수) 와 그것을 0..1 로 줄이는 값. 씨앗이 같으면 같은 차례다.
        private const uint RandomMultiplier = 1664525u;
        private const uint RandomIncrement = 1013904223u;
        private const float RandomScale = 1f / 16777216f;
        private const int RandomShift = 8;

        // 꼼지락의 종류를 가르는 문턱: 돌아보기가 아닐 때 이 아래면 끄덕임, 아니면 통 튐.
        private const float NodShare = 0.6f;

        // 화면의 가장자리에서 이만큼 (칸) 더 나가야 화면 밖이다: 몸의 반과 통 튐, 머리 위의 표시가 넉넉히 든다.
        private const float ViewMargin = 1f;

        // 꺼진 채로 저장되므로 참조는 전부 빌더가 넣어 둔다.
        [SerializeField] private CatAnimator _animator;
        [SerializeField] private CreatureFeelSettings _feel;
        [Tooltip("The camera that shows the world. Off its view the tween rests.")]
        [SerializeField] private Camera _view;
        [Tooltip("Differs per creature: where its looping tween starts and when it fidgets.")]
        [SerializeField] private int _seed;
        [Tooltip("May look the other way on its own while idle (ranch animals). Pets are turned by their owner.")]
        [SerializeField] private bool _turns;

        private uint _random;
        private float _untilFidget;
        private bool _isPosed;
        private bool _isOffscreen;
        private bool _hasStarted;

        // 머리 위의 표시와 그 자리: 보는 쪽으로 나간 거리와 발에서의 높이 (그림의 단위).
        private Transform _mark;
        private Vector2 _markPlace;

        // 고개 젓기에서 아직 남은 기울기의 수. 짧은 트윈 하나가 끝날 때마다 반대쪽으로 하나를 더한다.
        private int _swingsLeft;

        /// <summary>이 몸을 그리는 애니메이터 (뿌리에 있다).</summary>
        public CatAnimator Animator => _animator;

        /// <summary>그림의 틀: 크기와 발의 자리를 갖는 부모. 트윈이 걸리지 않아 쉬는 자세의 자리다.</summary>
        public Transform Frame => transform.parent;

        /// <summary>트윈이 돌고 있으면 true (화면 안이고, 연출이 틀을 움직이고 있지 않다).</summary>
        public bool IsAnimating => !_isPosed && !_isOffscreen;

        /// <summary>처음 놓였을 때 왼쪽을 보면 true. 줄지어 선 목장 동물이 모두 한쪽만 보지 않게 번호로 가른다.</summary>
        public bool StartsFacingLeft => _turns && (_seed & 1) != 0;

        /// <summary>고개를 젓는 중이면 true.</summary>
        public bool IsShakingHead => _swingsLeft > 0;

        /// <summary>혼자 꼼지락거린 횟수 (시험이 본다).</summary>
        public int FidgetCount { get; private set; }

        private void Start()
        {
            // 뿌리의 CatAnimator 가 깨어난 뒤다. 처음의 때를 씨앗만큼 흘려 두면 함께 켜진 여럿이 다른 박자로 숨 쉰다.
            _random = (uint)_seed * RandomMultiplier + RandomIncrement;
            _untilFidget = NextPause();
            _hasStarted = true;
            if (StartsFacingLeft)
            {
                SetFacingLeft(true);
            }

            // 켜진 프레임에 이미 한 번만 그리는 것(기쁨)이 걸렸으면 그것을 흘려 버리지 않는다.
            if (!_animator.IsPlayingOnce)
            {
                float phase = _seed * PhaseStep;
                _animator.Tick((phase - Mathf.Floor(phase)) * _feel.PhaseSpanSeconds);
            }

            _isOffscreen = IsOutOfView();
            Apply();
        }

        private void Update()
        {
            // 화면 밖이면 여기서 끝난다 (사각형 하나를 견줄 뿐이다). 트윈은 Apply 가 꺼 둔다.
            bool isOffscreen = IsOutOfView();
            if (isOffscreen != _isOffscreen)
            {
                _isOffscreen = isOffscreen;
                Apply();
            }

            if (_swingsLeft > 0 && IsAnimating && !_animator.IsNudging)
            {
                Swing();
            }

            // 걷거나, 기뻐하거나, 시무룩하거나, 이미 짧은 트윈을 하는 동안은 꼼지락거리지 않는다 (틈도 흐르지 않는다).
            if (!IsAnimating || _animator.BaseState != CatAnimState.Idle || _animator.IsPlayingOnce || _animator.IsNudging)
            {
                return;
            }

            _untilFidget -= Time.deltaTime;
            if (_untilFidget > 0f)
            {
                return;
            }

            _untilFidget = NextPause();
            Fidget();
        }

        private void OnDisable()
        {
            _swingsLeft = 0;
        }

        /// <summary>볼 쪽을 정한다 (그림마다의 뒤집기는 CatAnimator 가 한다). 머리 위의 표시도 같은 프레임에 그쪽 머리 위로 옮긴다. 할당이 없다.</summary>
        public void SetFacingLeft(bool isLeft)
        {
            _animator.SetFacingLeft(isLeft);
            PlaceMark();
        }

        /// <summary>그림의 자식인 표시를 머리 위에 놓는다: ahead 는 발에서 보는 쪽으로 나간 거리, aboveFeet 은 발에서의 높이 (그림의 단위). 돌아보면 따라 옮긴다.</summary>
        public void SetMark(Transform mark, float ahead, float aboveFeet)
        {
            _mark = mark;
            _markPlace = new Vector2(ahead, aboveFeet);
            PlaceMark();
        }

        /// <summary>제자리에서 작게 통 튄다. 자세는 그대로다. 할당이 없다.</summary>
        public void Hop()
        {
            Nudge(_feel.HopLift, 0f, _feel.HopSeconds);
        }

        /// <summary>보는 쪽으로 한 번 끄덕인다. 자세는 그대로다. 할당이 없다.</summary>
        public void Nod()
        {
            // 보는 쪽으로 숙인다: 오른쪽을 보면 시계 방향(음수)이다.
            Nudge(0f, _animator.IsFacingLeft ? _feel.NodDegrees : -_feel.NodDegrees, _feel.NodSeconds);
        }

        /// <summary>고개를 젓는다 (양쪽으로 번갈아 짧게 기운다). 자세는 그대로라 시무룩한 것은 시무룩한 채로 젓는다. 할당이 없다.</summary>
        public void ShakeHead()
        {
            _swingsLeft = _feel.ShakeSwings;
            Swing();
        }

        /// <summary>자세는 그대로 두고 짧은 트윈 하나를 더한다 (CatAnimator.Nudge). 젓던 고개는 그친다. 할당이 없다.</summary>
        public void Nudge(float lift, float degrees, float seconds)
        {
            _swingsLeft = 0;
            _animator.Nudge(lift, degrees, seconds);
        }

        /// <summary>
        /// 연출이 틀을 움직이는 동안이면 true 로 둔다 (새 식구가 오는 연출). 그동안은 트윈과 꼼지락이 멈추고 그림은 쉬는 자세라, 크기와 자리를 연출만 정한다.
        /// 같은 값이면 아무것도 하지 않는다 (프레임마다 불러도 된다). 할당이 없다.
        /// </summary>
        public void SetPosed(bool isPosed)
        {
            if (_isPosed == isPosed)
            {
                return;
            }

            _isPosed = isPosed;
            Apply();
        }

        private void PlaceMark()
        {
            if (_mark != null)
            {
                _mark.localPosition = new Vector3(_animator.IsFacingLeft ? -_markPlace.x : _markPlace.x, _markPlace.y, 0f);
            }
        }

        // 트윈(애니메이터)을 켜고 끈다. 애니메이터는 꺼질 때 그림을 쉬는 자세로 돌려 두고, 다시 켜지면 멈춘 데서 잇는다.
        private void Apply()
        {
            if (!_hasStarted)
            {
                // 아직 처음의 때를 흘리지 않았다. Start 가 끝에서 다시 부른다.
                return;
            }

            _animator.enabled = IsAnimating;
        }

        // 몸의 자리가 카메라가 비추는 사각형에서 ViewMargin 보다 멀리 벗어났는가. 할당이 없다.
        private bool IsOutOfView()
        {
            Vector3 eye = _view.transform.position;
            Vector3 at = transform.position;
            float halfHeight = _view.orthographicSize + ViewMargin;
            float halfWidth = _view.orthographicSize * _view.aspect + ViewMargin;
            return Mathf.Abs(at.x - eye.x) > halfWidth || Mathf.Abs(at.y - eye.y) > halfHeight;
        }

        private void Fidget()
        {
            FidgetCount++;
            float roll = NextRandom();
            if (_turns && roll < _feel.TurnChance)
            {
                // 돌아보며 살짝 튄다.
                SetFacingLeft(!_animator.IsFacingLeft);
                Hop();
                return;
            }

            if (NextRandom() < NodShare)
            {
                Nod();
            }
            else
            {
                Hop();
            }
        }

        // 고개 젓기의 한 번: 남은 수가 짝수와 홀수로 번갈아 반대쪽으로 기운다.
        private void Swing()
        {
            _swingsLeft--;
            _animator.Nudge(0f, (_swingsLeft & 1) == 0 ? _feel.ShakeDegrees : -_feel.ShakeDegrees, _feel.ShakeSeconds);
        }

        private float NextPause()
        {
            return Mathf.Lerp(_feel.FidgetMinSeconds, _feel.FidgetMaxSeconds, NextRandom());
        }

        // 0 이상 1 미만.
        private float NextRandom()
        {
            _random = _random * RandomMultiplier + RandomIncrement;
            return (_random >> RandomShift) * RandomScale;
        }
    }
}
