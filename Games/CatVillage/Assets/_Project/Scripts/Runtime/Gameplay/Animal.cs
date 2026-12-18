using UnityEngine;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 목장의 동물 오브젝트 하나. Game 씬에 있고 지역 프리팹의 것이 아니다. 상태가 없다: 자리와 그림은 RanchController 가 정한다.
    /// 고양이가 옆에 오면 돌봄을 알린다. 꺼져 있으면(목장 밖, 닫힌 축사) 동작의 대상으로 찾아지지 않는다.
    /// 축사를 넓힌 순간 새로 온 동물은 축사 문에서 튀어나와 제 자리까지 뛰어온다 (M11 S8, R1). 그 트윈은 ExpansionCues 가 돌리고 여기는 그림을 그 모습으로 그리기만 한다 (PoseArrival).
    /// 프레임마다 도는 메시지는 두지 않는다.
    /// </summary>
    public sealed class Animal : Interactable
    {
        // 칸의 절반. 뿌리는 칸의 가운데에 있고 발의 자리는 칸의 아랫변에서 잰다.
        private const float HalfCell = 0.5f;

        // 꺼진 채로 저장되므로 Awake 가 첫 놓기보다 늦다. 참조는 전부 빌더가 넣어 둔다.
        [SerializeField] private RanchController _ranch;
        [SerializeField] private int _index;
        [SerializeField] private SpriteRenderer _sprite;
        [SerializeField] private GameObject _heart;

        // 하트의 발(그림의 맨 아래)이 동물의 머리 끝에서 뜨는 높이 (칸). 동물마다 키가 달라 하트를 그 머리 위에 둔다.
        [SerializeField] private float _heartLift;

        // 그림의 배율. 고양이의 몸과 같은 배율이라 겉선의 굵기가 고양이와 같다 (그림은 고양이와 같은 256² 규격이고 발이 피벗이다).
        [SerializeField] private float _bodyScale = 1f;

        // 발이 칸의 아랫변에서 올라온 높이 (칸). 몸이 칸의 가운데쯤에 온다.
        [SerializeField] private float _feetLift;

        /// <summary>오늘 돌봤다는 하트가 켜져 있으면 true.</summary>
        public bool IsHeartShown => _heart.activeSelf;

        /// <summary>뿌리(칸의 가운데)에서 발까지의 높이 (칸. 발이 가운데보다 아래라 음수다). 오는 연출이 발밑의 먼지를 여기에 놓는다.</summary>
        public float FeetY => _feetLift - HalfCell;

        /// <summary>대상의 그림 (칸보다 크면 머리 쪽 칸에서도 이 대상을 고른다).</summary>
        public override SpriteRenderer Picture => _sprite;

        /// <summary>동작 버튼의 할 일.</summary>
        public override ActionKind ActionKind => ActionKind.Animal;

        public override void Interact()
        {
            _ranch.Tend(_index);
        }

        /// <summary>
        /// 그 자리(칸의 가운데)에 그 그림으로 켠다. 그림은 고양이의 몸과 같은 배율로 그리고 발을 칸의 아랫변에서 조금 위에 둔다.
        /// height 는 그 동물의 보이는 키 (칸) 다. isTended 면 하트를 그 머리 위에 켠다 (칸의 윗변보다 높이 뜨지 않는다).
        /// </summary>
        public void Show(Vector3 position, Sprite sprite, float height, bool isTended)
        {
            transform.position = position;
            _sprite.sprite = sprite;
            ApplyPicture(1f, Vector2.zero);

            // 하트의 발은 자기 칸의 윗변을 넘지 않는다: 키 큰 동물(소)의 하트가 위 칸에 놓인 것(다른 소의 우유)을 덮지 않고 그 이마에 걸친다.
            _heart.transform.localPosition = new Vector3(0f, Mathf.Min(FeetY + height + _heartLift, HalfCell), 0f);
            _heart.SetActive(isTended);
            gameObject.SetActive(true);
        }

        /// <summary>
        /// 오는 모습으로 그린다: 그림을 제 크기의 size 배로, 제 자리에서 offset (월드 단위) 만큼 옮겨서. (1, 0) 이 제 모습이다. ExpansionCues 가 오는 동안 프레임마다 부른다.
        /// 그림만 움직인다 (자리, 하트, 돌봄은 그대로다). 할당이 없다.
        /// </summary>
        public void PoseArrival(float size, Vector2 offset)
        {
            ApplyPicture(size, offset);
        }

        /// <summary>끈다 (목장을 떠났거나 축사가 닫혀 있다).</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }

        // 그림을 제 배율의 size 배로 그리고 offset 만큼 옮긴다. 그림의 피벗이 발이라 커지고 작아져도 발은 제자리다 (size 1, offset 0 이 Show 의 자리다).
        private void ApplyPicture(float size, Vector2 offset)
        {
            float scale = _bodyScale * size;
            _sprite.transform.localScale = new Vector3(scale, scale, 1f);
            _sprite.transform.localPosition = new Vector3(offset.x, FeetY + offset.y, 0f);
        }
    }
}
