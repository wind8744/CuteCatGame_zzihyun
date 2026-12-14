using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 넓히기를 사는 곳인 표지판 하나 (M11). Game 씬에 있고 지역 프리팹의 것이 아니다. 상태가 없다: 어느 지역의 어느 칸에 서는지, 보이는지는
    /// 그 줄의 모습을 맡은 쪽이 정한다 (밭은 FarmExpansionScenery, 축사는 RanchController). 고양이가 옆에 오면 그 줄의 넓히기 확인을 요청한다.
    /// 꺼져 있으면(다른 지역, 다 넓힌 뒤) 동작의 대상으로 찾아지지 않는다.
    /// </summary>
    public sealed class ExpansionSign : Interactable
    {
        [Tooltip("Which expansion this sign sells.")]
        [SerializeField] private ExpansionKind _kind;

        // 꺼진 채로 저장되므로 Awake 가 첫 놓기보다 늦다. 그림의 참조는 빌더가 넣어 둔다.
        [SerializeField] private SpriteRenderer _sprite;

        private EventBus _bus;

        /// <summary>이 표지판이 파는 줄.</summary>
        public ExpansionKind Kind => _kind;

        /// <summary>표지판의 그림. 칸보다 커서 대상 표시(꺾쇠)가 칸이 아니라 이 그림을 감싼다.</summary>
        public override SpriteRenderer Picture => _sprite;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        public override void Interact()
        {
            _bus.Publish(new ExpansionRequested(_kind));
        }

        /// <summary>그 자리(칸의 가운데)에 켠다. 그림의 발이 그 자리에 온다.</summary>
        public void Show(Vector3 position)
        {
            transform.position = position;
            gameObject.SetActive(true);
        }

        /// <summary>끈다 (다른 지역이거나 다 넓혔다).</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
