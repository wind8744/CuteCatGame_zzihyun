using UnityEngine;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 동물이 낸 산출물 하나. Game 씬에 있고 지역 프리팹의 것이 아니다. 상태가 없다: 자리와 그림은 RanchController 가 정한다.
    /// 켜져 있는 동안만 탭으로 찾아진다. 고양이가 옆에 오면 줍기를 알린다.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class AnimalProduct : Interactable
    {
        // 꺼진 채로 저장되므로 Awake 가 첫 놓기보다 늦다. 자기 컴포넌트지만 Awake 에서 찾지 않고 빌더가 넣어 둔다.
        [SerializeField] private RanchController _ranch;
        [SerializeField] private int _index;
        [SerializeField] private SpriteRenderer _sprite;

        /// <summary>탭을 받는 그림 (칸보다 크면 머리 쪽의 탭도 이 대상이다).</summary>
        public override SpriteRenderer Picture => _sprite;

        /// <summary>동작 버튼의 할 일.</summary>
        public override ActionKind ActionKind => ActionKind.Collect;

        public override void Interact()
        {
            _ranch.Collect(_index);
        }

        /// <summary>그 자리(칸의 가운데)에 그 그림을 scale 배로 켠다. 탭은 칸과 그 그림(Picture)으로 찾는다.</summary>
        public void Show(Vector3 position, Sprite sprite, float scale)
        {
            transform.position = position;
            transform.localScale = new Vector3(scale, scale, 1f);
            _sprite.sprite = sprite;
            gameObject.SetActive(true);
        }

        /// <summary>끈다 (주웠거나, 놓인 것이 없거나, 목장을 떠났다).</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
