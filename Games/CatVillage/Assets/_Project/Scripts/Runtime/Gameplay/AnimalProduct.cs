using UnityEngine;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 동물이 낸 산출물 하나. Game 씬에 있고 지역 프리팹의 것이 아니다. 상태가 없다: 자리와 그림은 RanchController 가 정한다.
    /// 켜져 있는 동안만 동작의 대상으로 찾아진다. 고양이가 옆에 오면 줍기를 알린다.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class AnimalProduct : Interactable
    {
        // 꺼진 채로 저장되므로 Awake 가 첫 놓기보다 늦다. 자기 컴포넌트지만 Awake 에서 찾지 않고 빌더가 넣어 둔다.
        [SerializeField] private RanchController _ranch;
        [SerializeField] private int _index;
        [SerializeField] private SpriteRenderer _sprite;

        /// <summary>그림 (대상 표시의 꺾쇠가 이 범위를 감싼다).</summary>
        public override SpriteRenderer Picture => _sprite;

        /// <summary>동작 버튼의 할 일.</summary>
        public override ActionKind ActionKind => ActionKind.Collect;

        public override void Interact()
        {
            _ranch.Collect(_index);
        }

        /// <summary>
        /// 그 자리(칸의 가운데)에 그 그림을 그대로 켠다: 그림의 가운데가 그 자리에 온다 (피벗이 발이어도 같다). 동작은 칸으로 찾고, 꺾쇠는 그 그림(Picture)을 감싼다.
        /// </summary>
        public void Show(Vector3 position, Sprite sprite)
        {
            Vector3 middle = sprite != null ? sprite.bounds.center : Vector3.zero;
            transform.position = new Vector3(position.x - middle.x, position.y - middle.y, position.z);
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
