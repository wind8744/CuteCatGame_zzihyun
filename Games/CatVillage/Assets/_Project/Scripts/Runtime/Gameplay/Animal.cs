using UnityEngine;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 목장의 동물 오브젝트 하나. Game 씬에 있고 지역 프리팹의 것이 아니다. 상태가 없다: 자리와 그림은 RanchController 가 정한다.
    /// 고양이가 옆에 오면 돌봄을 알린다. 꺼져 있으면(목장 밖, 닫힌 축사) 동작의 대상으로 찾아지지 않는다.
    /// </summary>
    public sealed class Animal : Interactable
    {
        // 칸의 절반. 배율이 바뀐 그림의 발이 칸의 아랫변에 닿게 옮기는 데 쓴다.
        private const float HalfCell = 0.5f;

        // 꺼진 채로 저장되므로 Awake 가 첫 놓기보다 늦다. 참조는 전부 빌더가 넣어 둔다.
        [SerializeField] private RanchController _ranch;
        [SerializeField] private int _index;
        [SerializeField] private SpriteRenderer _sprite;
        [SerializeField] private GameObject _heart;

        // 하트의 가운데가 그림의 윗변에서 뜨는 높이 (칸). 동물마다 키가 달라 하트를 그 머리 위에 둔다.
        [SerializeField] private float _heartLift;

        /// <summary>오늘 돌봤다는 하트가 켜져 있으면 true.</summary>
        public bool IsHeartShown => _heart.activeSelf;

        /// <summary>대상의 그림 (칸보다 크면 머리 쪽 칸에서도 이 대상을 고른다).</summary>
        public override SpriteRenderer Picture => _sprite;

        /// <summary>동작 버튼의 할 일.</summary>
        public override ActionKind ActionKind => ActionKind.Animal;

        public override void Interact()
        {
            _ranch.Tend(_index);
        }

        /// <summary>그 자리에 그 그림으로 켠다. 그림은 scale 배로 그리고 발이 칸의 아랫변에 닿게 놓는다. isTended 면 하트를 그 머리 위에 켠다.</summary>
        public void Show(Vector3 position, Sprite sprite, float scale, bool isTended)
        {
            transform.position = position;
            _sprite.sprite = sprite;
            _sprite.transform.localScale = new Vector3(scale, scale, 1f);
            _sprite.transform.localPosition = new Vector3(0f, (scale - 1f) * HalfCell, 0f);
            _heart.transform.localPosition = new Vector3(0f, scale - HalfCell + _heartLift, 0f);
            _heart.SetActive(isTended);
            gameObject.SetActive(true);
        }

        /// <summary>끈다 (목장을 떠났거나 축사가 닫혀 있다).</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
