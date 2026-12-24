using UnityEngine;
using CatGames.Cats;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 목장의 동물 오브젝트 하나. Game 씬에 있고 지역 프리팹의 것이 아니다. 상태가 없다: 자리와 그림은 RanchController 가 정한다.
    /// 고양이가 옆에 오면 돌봄을 알린다. 꺼져 있으면(목장 밖, 닫힌 축사) 동작의 대상으로 찾아지지 않는다.
    /// 몸은 뿌리 → 틀(크기와 발의 자리) → 그림이다. 그림은 CatAnimator 가 숨과 기쁨의 트윈으로 움직이고 (M11c S21), 머리 위의 하트는 그림에 붙어 몸이 튀면 함께 튄다.
    /// 동작 버튼으로 누르면 고양이 쪽을 보고, 고양이의 오늘 첫 손길이면 기뻐한다 (일꾼이 먼저 돌봤어도). 그 뒤의 누름에는 작게 통 튄다. 오는 연출 중에는 돌봄만 받는다.
    /// 오늘 첫 손길까지 받은 동물은 할 일이 남지 않은 대상이다 (IsSettled): 제안이 옅고, 안 돌본 이웃과 산출물이 먼저 잡힌다.
    /// 축사를 넓힌 순간 새로 온 동물은 축사 문에서 튀어나와 제 자리까지 뛰어온다 (M11 S8, R1). 그 트윈은 ExpansionCues 가 틀에 돌리고 (PoseArrival), 그동안 그림의 트윈은 쉰다.
    /// 프레임마다 도는 메시지는 두지 않는다.
    /// </summary>
    public sealed class Animal : Interactable
    {
        // 칸의 절반. 뿌리는 칸의 가운데에 있고 발의 자리는 칸의 아랫변에서 잰다.
        private const float HalfCell = 0.5f;

        // 가로로 이보다 가까운 점은 옆이 아니다 (바로 위나 아래). 보는 쪽을 바꾸지 않는다.
        private const float FacingThreshold = 0.001f;

        // 꺼진 채로 저장되므로 Awake 가 첫 놓기보다 늦다. 참조는 전부 빌더가 넣어 둔다.
        [SerializeField] private RanchController _ranch;
        [SerializeField] private int _index;
        [SerializeField] private SpriteRenderer _sprite;
        [SerializeField] private CreatureBody _body;
        [SerializeField] private GameObject _heart;

        // 하트의 발(그림의 맨 아래)이 동물의 머리 끝에서 뜨는 높이 (칸). 동물마다 키가 달라 하트를 그 머리 위에 둔다.
        [SerializeField] private float _heartLift;

        // 그림의 배율. 고양이의 몸과 같은 배율이라 겉선의 굵기가 고양이와 같다 (그림은 고양이와 같은 256² 규격이고 발이 피벗이다).
        [SerializeField] private float _bodyScale = 1f;

        // 발이 칸의 아랫변에서 올라온 높이 (칸). 몸이 칸의 가운데쯤에 온다.
        [SerializeField] private float _feetLift;

        /// <summary>목장의 몇째 자리인가 (RanchSettings 의 번호).</summary>
        public int Index => _index;

        /// <summary>오늘 돌봤다는 하트가 켜져 있으면 true.</summary>
        public bool IsHeartShown => _heart.activeSelf;

        /// <summary>뿌리(칸의 가운데)에서 발까지의 높이 (칸. 발이 가운데보다 아래라 음수다). 오는 연출이 발밑의 먼지를 여기에 놓는다.</summary>
        public float FeetY => _feetLift - HalfCell;

        /// <summary>대상의 그림 (칸보다 크면 머리 쪽 칸에서도 이 대상을 고른다).</summary>
        public override SpriteRenderer Picture => _sprite;

        /// <summary>그림의 틀. 숨·통 튐의 트윈이 걸리지 않아 대상 표시가 몸을 따라 흔들리지 않는다. 오는 연출은 이 틀을 움직인다.</summary>
        public override Transform PictureFrame => _body.Frame;

        /// <summary>몸 (트윈과 꼼지락).</summary>
        public CreatureBody Body => _body;

        /// <summary>동작 버튼의 할 일.</summary>
        public override ActionKind ActionKind => ActionKind.Animal;

        /// <summary>오늘 고양이의 손길을 이미 받았으면 true (돌봄은 그보다 먼저거나 함께다). 또 눌러도 반길 뿐이다.</summary>
        public override bool IsSettled => _ranch.IsTouchedToday(_index);

        /// <summary>그 점(고양이)이 있는 옆을 본다. 바로 위나 아래면 그대로다. 이미 돌본 동물도 누르면 돌아본다.</summary>
        public override void TurnToward(Vector3 worldPosition)
        {
            FaceAlong(worldPosition.x - transform.position.x);
        }

        public override void Interact()
        {
            // 오는 연출 중이면 뛰지 않는다: 그동안은 연출이 그림의 크기와 자리를 정한다 (뛰어오는 것이 이미 기쁨이다). 첫 손길은 닿은 뒤로 남겨 둔다.
            // 돌보기 전에 읽는다: 돌봄은 목장을 다시 그리고, 그때 틀이 잠깐 제 모습으로 돌아와 연출 중이 아닌 것으로 보인다.
            if (!_body.IsAnimating)
            {
                _ranch.Tend(_index);
                return;
            }

            CatAnimator animator = _body.Animator;
            if (_ranch.Touch(_index))
            {
                animator.PlayOnce(CatAnimState.Happy);
            }
            else if (!animator.IsPlayingOnce)
            {
                _body.Hop();
            }
        }

        /// <summary>
        /// 그 자리(칸의 가운데)에 그 종의 그림으로 켠다. 그림은 고양이의 몸과 같은 배율로 그리고 발을 칸의 아랫변에서 조금 위에 둔다.
        /// height 는 그 동물의 보이는 키 (칸), headOffset 은 머리의 가운데가 몸의 가운데에서 보는 쪽으로 나간 거리 (칸) 다.
        /// isTended 면 하트를 그 머리 위에 켠다 (발이 칸의 윗변보다 높이 뜨지 않는다).
        /// 이미 켜져 있으면 하던 움직임(숨, 기쁨, 보는 쪽)은 그대로다.
        /// </summary>
        public void Show(Vector3 position, CatPoseSet poses, float height, float headOffset, bool isTended)
        {
            transform.position = position;
            CatAnimator animator = _body.Animator;
            if (animator.Poses != poses)
            {
                animator.SetPoses(poses);
            }

            ApplyPicture(1f, Vector2.zero);

            // 하트의 발은 자기 칸의 윗변을 넘지 않는다: 키 큰 동물(소)의 하트가 위 칸에 놓인 것(다른 소의 우유)을 덮지 않고 두 뿔 사이의 이마에 걸친다.
            // 하트는 그림의 자식이라 그림의 단위로 놓는다 (발이 원점이고 틀의 배율만큼 작다).
            float aboveFeet = Mathf.Min(height + _heartLift, HalfCell - FeetY);
            _body.SetMark(_heart.transform, headOffset / _bodyScale, aboveFeet / _bodyScale);
            _heart.SetActive(isTended);
            gameObject.SetActive(true);
        }

        /// <summary>
        /// 오는 모습으로 그린다: 그림을 제 크기의 size 배로, 제 자리에서 offset (월드 단위) 만큼 옮겨서. (1, 0) 이 제 모습이다. ExpansionCues 가 오는 동안 프레임마다 부른다.
        /// 틀만 움직인다 (자리, 돌봄은 그대로다). 제 모습이 아닌 동안은 그림의 트윈이 쉰다: 크기와 자리를 연출만 정한다. 할당이 없다.
        /// </summary>
        public void PoseArrival(float size, Vector2 offset)
        {
            ApplyPicture(size, offset);
        }

        /// <summary>오는 동안 가는 쪽을 본다. dx 는 갈 길의 가로 거리다. 바로 위나 아래로 가면 그대로다. ExpansionCues 가 오는 동안 프레임마다 부른다. 할당이 없다.</summary>
        public void FaceAlong(float dx)
        {
            if (Mathf.Abs(dx) > FacingThreshold)
            {
                _body.SetFacingLeft(dx < 0f);
            }
        }

        /// <summary>제 자리에 닿았다. 처음 놓였을 때 보는 쪽을 본다.</summary>
        public void FaceHome()
        {
            _body.SetFacingLeft(_body.StartsFacingLeft);
        }

        /// <summary>끈다 (목장을 떠났거나 축사가 닫혀 있다). 하던 기쁨은 끊는다: 다음에 켜질 때 남은 기쁨을 이어 그리지 않는다.</summary>
        public void Hide()
        {
            _body.Animator.StopOnce();
            gameObject.SetActive(false);
        }

        // 틀을 제 배율의 size 배로 놓고 offset 만큼 옮긴다. 그림의 피벗이 발이라 커지고 작아져도 발은 제자리다 (size 1, offset 0 이 Show 의 자리다).
        private void ApplyPicture(float size, Vector2 offset)
        {
            float scale = _bodyScale * size;
            Transform frame = _body.Frame;
            frame.localScale = new Vector3(scale, scale, 1f);
            frame.localPosition = new Vector3(offset.x, FeetY + offset.y, 0f);
            _body.SetPosed(size != 1f || offset != Vector2.zero);
        }
    }
}
