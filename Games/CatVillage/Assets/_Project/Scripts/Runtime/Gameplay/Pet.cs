using UnityEngine;
using CatGames.Cats;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 애완동물 오브젝트 하나. Game 씬에 있고 지역 프리팹의 것이 아니다. 상태가 없다: 자리와 그림과 표시는 PetController 가 정한다.
    /// 상호작용 대상이 아니다 (지역이 동작의 대상으로 찾아 주지 않는다). 걸을 수 있는 칸 판정을 바꾸지 않는다.
    /// 몸은 뿌리 → 틀(크기와 발의 자리) → 그림이다. 그림은 CatAnimator 가 움직인다 (M11c S21): 서 있으면 숨, 옮겨지는 동안은 걷기, 시무룩한 날은 시무룩이고,
    /// 먹이를 받으면 기뻐하고, 동작 버튼의 대상이 되면 고양이를 보며 고개를 든다. 볼 쪽은 CatAnimator 가 그림마다 뒤집는다 (그림의 뒤집기를 여기서 직접 쓰지 않는다).
    /// 머리 위의 표시는 그림에 붙어 몸이 튀면 함께 튄다.
    /// </summary>
    public sealed class Pet : MonoBehaviour
    {
        // 칸의 절반. 뿌리는 칸의 가운데에 있고 발의 자리는 칸의 아랫변에서 잰다.
        private const float HalfCell = 0.5f;

        // 가로로 이보다 적게 움직이면 보는 쪽을 바꾸지 않는다.
        private const float FacingThreshold = 0.001f;

        // 갈 자리가 이보다 가까우면 걷는 것이 아니다 (닿아 서 있다).
        private const float ArriveDistance = 0.001f;

        // 꺼진 채로 저장되므로 Awake 가 첫 놓기보다 늦다. 참조는 전부 빌더가 넣어 둔다.
        [SerializeField] private SpriteRenderer _sprite;
        [SerializeField] private CreatureBody _body;
        [SerializeField] private SpriteRenderer _badge;

        // 그림의 배율. 고양이의 몸과 같은 배율이라 겉선의 굵기가 고양이와 같다 (그림은 고양이와 같은 256² 규격이고 발이 피벗이다).
        [SerializeField] private float _bodyScale = 1f;

        // 발이 칸의 아랫변에서 올라온 높이 (칸). 몸이 칸의 가운데쯤에 온다.
        [SerializeField] private float _feetLift;

        // 표시의 발(그림의 맨 아래)이 머리 끝에서 뜨는 높이 (칸).
        [SerializeField] private float _badgeLift;

        // 보이는 키 (칸). 놓을 때 종에서 받는다.
        private float _height;
        private bool _isSulky;
        private bool _isWalking;

        /// <summary>켜져 있으면 true.</summary>
        public bool IsShown => gameObject.activeSelf;

        /// <summary>몸의 그림 (동작 버튼의 대상 표시가 이 그림의 범위를 감싼다).</summary>
        public SpriteRenderer Picture => _sprite;

        /// <summary>그림의 틀. 숨·걸음의 트윈이 걸리지 않아 대상 표시가 몸을 따라 흔들리지 않는다.</summary>
        public Transform PictureFrame => _body.Frame;

        /// <summary>몸 (트윈과 꼼지락).</summary>
        public CreatureBody Body => _body;

        /// <summary>머리 위에 떠 있는 표시의 그림. 표시가 꺼져 있으면 null.</summary>
        public Sprite BadgeSprite => _badge.gameObject.activeSelf ? _badge.sprite : null;

        /// <summary>쉬는 자세의 머리 끝 (월드). 몸이 튀어도 그대로다.</summary>
        public Vector3 HeadTop => transform.position + new Vector3(0f, _feetLift - HalfCell + _height, 0f);

        /// <summary>머리 위의 표시가 떠 있으면 그 맨 위가 머리 끝에서 올라간 높이 (칸, 쉬는 자세). 없으면 0 이다. 먹이 말풍선이 이 위에 뜬다.</summary>
        public float BadgeRise =>
            _badge.gameObject.activeSelf && _badge.sprite != null ? _badgeLift + _badge.sprite.bounds.max.y : 0f;

        /// <summary>
        /// 그 자리(칸의 가운데)에 그 종의 그림으로 켠다. 그림은 고양이의 몸과 같은 배율로 그리고 발을 칸의 아랫변에서 조금 위에 둔다.
        /// height 는 보이는 키 (칸) 다. badge 가 null 이면 표시를 끈다. isSulky 면 서 있는 동안 시무룩한 그림이다. 걷던 것은 선 것으로 돌아간다.
        /// </summary>
        public void Show(Vector3 position, CatPoseSet poses, float height, Sprite badge, bool isSulky)
        {
            transform.position = position;
            _height = height;
            CatAnimator animator = _body.Animator;
            if (animator.Poses != poses)
            {
                animator.SetPoses(poses);
            }

            Transform frame = _body.Frame;
            frame.localScale = new Vector3(_bodyScale, _bodyScale, 1f);
            frame.localPosition = new Vector3(0f, _feetLift - HalfCell, 0f);

            // 표시는 그림의 자식이라 그림의 단위로 놓는다 (발이 원점이고 틀의 배율만큼 작다).
            _badge.transform.localPosition = new Vector3(0f, (height + _badgeLift) / _bodyScale, 0f);
            _isWalking = false;
            SetMood(badge, isSulky);
            gameObject.SetActive(true);
        }

        /// <summary>표시와 기분만 바꾼다. badge 가 null 이면 표시를 끈다. isSulky 면 서 있는 동안 시무룩한 그림이다.</summary>
        public void SetMood(Sprite badge, bool isSulky)
        {
            _badge.sprite = badge;
            _badge.gameObject.SetActive(badge != null);
            _isSulky = isSulky;
            ApplyState();
        }

        /// <summary>
        /// target 쪽으로 maxDistance 만큼 (넘지 않게) 옮긴다. 가로로 움직이면 그쪽을 본다. 갈 길이 남았으면 걷는 그림이고 닿아 있으면 선 그림이다.
        /// maxDistance 가 0 이하면 아무것도 하지 않는다. 할당이 없다.
        /// </summary>
        public void StepToward(Vector3 target, float maxDistance)
        {
            // NaN 은 어떤 비교에도 false 라서 이 모양이어야 함께 걸러진다.
            if (!(maxDistance > 0f))
            {
                return;
            }

            _isWalking = (target - transform.position).sqrMagnitude > ArriveDistance * ArriveDistance;
            ApplyState();
            if (!_isWalking)
            {
                return;
            }

            FaceToward(target);
            transform.position = Vector3.MoveTowards(transform.position, target, maxDistance);
        }

        /// <summary>움직이지 않고 그 점이 있는 옆(왼쪽이나 오른쪽)을 본다. 바로 위나 아래면 그대로다.</summary>
        public void FaceToward(Vector3 point)
        {
            float dx = point.x - transform.position.x;
            if (Mathf.Abs(dx) > FacingThreshold)
            {
                _body.Animator.SetFacingLeft(dx < 0f);
            }
        }

        /// <summary>기쁨을 잠깐 그린다 (먹이를 받았다). 끝나거나 걷기 시작하면 서 있는 모습으로 돌아간다.</summary>
        public void Cheer()
        {
            _body.Animator.PlayOnce(CatAnimState.Happy);
        }

        /// <summary>
        /// 그 점(고양이)을 보며 작게 통 튀고 고개를 든다 (동작 버튼의 대상이 됐다). 자세는 그대로다. lift 는 그림의 단위, degrees 는 고개를 드는 각이다.
        /// </summary>
        public void Perk(Vector3 point, float lift, float degrees, float seconds)
        {
            FaceToward(point);

            // 발을 축으로 뒤로 젖히면 보는 쪽의 머리가 들린다: 오른쪽을 보면 반시계(양수)다.
            CatAnimator animator = _body.Animator;
            animator.Nudge(lift, animator.IsFacingLeft ? -degrees : degrees, seconds);
        }

        /// <summary>제자리에서 작게 통 튄다 (쓰다듬을 받았다). 자세는 그대로다.</summary>
        public void Hop(float lift, float seconds)
        {
            _body.Animator.Nudge(lift, 0f, seconds);
        }

        /// <summary>끈다. 자리와 그림은 그대로 둔다 (다음에 켤 때 덮는다).</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }

        // 바탕 상태를 정한다: 걷는 중이면 걷기, 아니면 시무룩이나 가만히. 걷기 시작하면 잠깐의 기쁨을 끊는다 (기쁨 그림인 채로 미끄러지지 않는다).
        private void ApplyState()
        {
            CatAnimator animator = _body.Animator;
            if (_isWalking)
            {
                animator.SetState(CatAnimState.Walk);
                animator.StopOnce();
                return;
            }

            animator.SetState(_isSulky ? CatAnimState.Sad : CatAnimState.Idle);
        }
    }
}
