using System.Collections.Generic;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Cats;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 주민 오브젝트 하나. Game 씬에 있고 지역 프리팹의 것이 아니다. 자리와 켜짐은 ResidentController 가 정하고, 여기에는 상태가 없다.
    /// 고양이가 옆에서 동작 버튼을 누르면 대화를 요청한다. 꺼져 있으면(다른 지역, 집 안) 대상으로 찾아지지 않는다.
    /// </summary>
    [RequireComponent(typeof(CatMover))]
    public sealed class Resident : Interactable
    {
        [SerializeField] private ResidentDefinition _definition;

        // 꺼진 채로 저장되므로 Awake 가 첫 놓기보다 늦다. 자기 컴포넌트지만 Awake 에서 찾지 않고 빌더가 넣어 둔다.
        [SerializeField] private CatMover _mover;

        // 애니메이션 상태를 정하는 것. 빌더가 넣는다.
        [SerializeField] private CatStateDriver _cat;

        private EventBus _bus;

        // 걷기 한 번의 꼬리표다. 다음 Place, Walk, Hide 가 덮어쓴다.
        private bool _hideOnArrival;

        public ResidentDefinition Definition => _definition;

        /// <summary>주민의 id (고양이의 코드 이름).</summary>
        public string Id => _definition.Id;

        /// <summary>이 주민의 자세 그림 모음 (지도의 얼굴이 선 자세를 자른다).</summary>
        public CatPoseSet Poses => _cat.Animator.Poses;

        /// <summary>갈 길이 남았으면 true. 서 있는 동안(SetPaused)에도 그렇다.</summary>
        public bool IsWalking => _mover.IsMoving;

        /// <summary>대상 표시가 감싸는 그림 (칸보다 크면 머리 쪽까지).</summary>
        public override SpriteRenderer Picture => _cat.Animator.Renderer;

        /// <summary>머리 끝 (월드). 하트가 여기서 떠오른다.</summary>
        public Vector3 HeadTop => new Vector3(transform.position.x, Picture.bounds.max.y, transform.position.z);

        private void Awake()
        {
            // 처음 켜질 때 불린다.
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _mover.Arrived += OnMoverArrived;
        }

        private void OnDisable()
        {
            _mover.Arrived -= OnMoverArrived;
        }

        /// <summary>동작 버튼의 할 일.</summary>
        public override ActionKind ActionKind => ActionKind.Talk;

        public override void Interact()
        {
            _bus.Publish(new TalkRequested(Id));
        }

        /// <summary>말을 건 고양이 쪽으로 몸을 돌린다. 대화 동안 서 있으므로(SetPaused) 창이 닫힐 때까지 그쪽을 본다.</summary>
        public override void TurnToward(Vector3 worldPosition)
        {
            _mover.FaceToward(worldPosition);
        }

        /// <summary>걷던 것을 멈추고 그 자리에 놓는다. isVisible 이 false 면 끈다 (집 안).</summary>
        public void Place(Vector3 position, bool isVisible)
        {
            _hideOnArrival = false;
            _mover.Teleport(position);
            gameObject.SetActive(isVisible);
        }

        /// <summary>켜고 경유지를 따라 걷기 시작한다. hideOnArrival 이면 마지막 경유지에 닿았을 때 스스로 꺼진다 (집에 들어간다).</summary>
        public void Walk(List<Vector3> waypoints, bool hideOnArrival)
        {
            _hideOnArrival = hideOnArrival;
            gameObject.SetActive(true);
            _mover.SetPath(waypoints);
        }

        /// <summary>걷던 것을 멈추고 끈다 (지역을 떠났다).</summary>
        public void Hide()
        {
            _hideOnArrival = false;
            _mover.Stop();
            gameObject.SetActive(false);
        }

        /// <summary>대화를 시작할 때 기쁨을 잠깐 그린다. 꺼져 있으면 아무것도 하지 않는다.</summary>
        public void Cheer()
        {
            if (isActiveAndEnabled)
            {
                _cat.Cheer();
            }
        }

        /// <summary>가까이 온 고양이에게 하는 작은 몸짓: 통 튄다. 걷는 중이어도 걸음이 끊기지 않는다. lift 는 그림의 단위다. 할당이 없다.</summary>
        public void Greet(float lift, float seconds)
        {
            _cat.Animator.Nudge(lift, 0f, seconds);
        }

        /// <summary>true 면 걷던 자리에 서고 갈 길은 기억한다. false 면 이어서 걷는다.</summary>
        public void SetPaused(bool isPaused)
        {
            _mover.enabled = !isPaused;
        }

        private void OnMoverArrived()
        {
            if (!_hideOnArrival)
            {
                return;
            }

            _hideOnArrival = false;
            gameObject.SetActive(false);
        }
    }
}
