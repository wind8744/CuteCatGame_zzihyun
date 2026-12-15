using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 넓히기를 사는 곳인 표지판 하나 (M11). Game 씬에 있고 지역 프리팹의 것이 아니다. 어느 지역의 어느 칸에 서는지, 보이는지, 다음 단계의 값은
    /// 그 줄의 모습을 맡은 쪽이 정한다 (밭은 FarmExpansionScenery, 축사는 RanchController). 고양이가 옆에 오면 그 줄의 넓히기 확인을 요청한다.
    /// 꺼져 있으면(다른 지역, 다 넓힌 뒤) 동작의 대상으로 찾아지지 않는다.
    /// 판의 구석의 + 딱지가 살 수 있는지를 말한다 (R1): 지금 살 수 있으면 초록으로 가끔 통통 뛰고, 아니면 회색으로 가만히 있다.
    /// 살 수 있는지는 줄의 주인 (IExpansionOwner) 이 판정한다 (R3): 밭은 재화가 값에 닿아도 덤 씨앗이 가방에 다 들어가지 않으면 사지 못한다.
    /// 딱지의 그림은 켜질 때, 재화·가방이 바뀐 때, 새 날 (덤 씨앗이 계절을 따른다) 에만 고른다. 뛰는 것은 Update 가 자리만 옮기고 할당하지 않는다.
    /// </summary>
    public sealed class ExpansionSign : Interactable
    {
        // 딱지는 한 번에 두 번 통통 뛴다. 둘째 뜀은 첫째의 이 비율만큼만 뜬다.
        private const float HopCount = 2f;
        private const float SecondHopRatio = 0.55f;

        [Tooltip("Which expansion this sign sells.")]
        [SerializeField] private ExpansionKind _kind;

        // 꺼진 채로 저장되므로 Awake 가 첫 놓기보다 늦다. 그림의 참조는 빌더가 넣어 둔다.
        [SerializeField] private SpriteRenderer _sprite;
        [Tooltip("The plus badge on the board's corner. Green and hopping when the next level is affordable, grey and still when not.")]
        [SerializeField] private SpriteRenderer _badge;
        [SerializeField] private Sprite _badgeOn;
        [SerializeField] private Sprite _badgeOff;
        [SerializeField] private ExpansionSettings _settings;

        private EventBus _bus;
        private Vector3 _badgeRest;
        private IExpansionOwner _owner;
        private bool _isAffordable;

        /// <summary>이 표지판이 파는 줄.</summary>
        public ExpansionKind Kind => _kind;

        /// <summary>표지판의 그림. 칸보다 커서 대상 표시(꺾쇠)가 칸이 아니라 이 그림을 감싼다.</summary>
        public override SpriteRenderer Picture => _sprite;

        /// <summary>판의 구석의 + 딱지의 그림.</summary>
        public SpriteRenderer Badge => _badge;

        /// <summary>지금 다음 단계를 살 수 있어 (주인의 CanBuyExpansion) 딱지가 초록이면 true.</summary>
        public bool IsAffordable => _isAffordable;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _badgeRest = _badge.transform.localPosition;
        }

        // 켜질 때마다 구독하므로 처음부터 구독해 둔 주인 (밭의 DayStarted 가 계절을 바꾼다) 보다 늘 뒤에 받는다.
        private void OnEnable()
        {
            _bus.Subscribe<CoinsChanged>(OnCoinsChanged);
            _bus.Subscribe<HotbarSlotChanged>(OnHotbarSlotChanged);
            _bus.Subscribe<DayStarted>(OnDayStarted);
            Refresh();
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<CoinsChanged>(OnCoinsChanged);
            _bus.Unsubscribe<HotbarSlotChanged>(OnHotbarSlotChanged);
            _bus.Unsubscribe<DayStarted>(OnDayStarted);
            _badge.transform.localPosition = _badgeRest;
        }

        // 살 수 있는 동안 딱지가 주기마다 한 번, 두 번 통통 뛴다. 자리만 옮긴다 (할당 없음).
        private void Update()
        {
            if (!_isAffordable)
            {
                return;
            }

            float phase = Mathf.Repeat(Time.time, _settings.BadgeHopPeriod) / _settings.BadgeHopSeconds;
            float lift = 0f;
            if (phase < 1f)
            {
                float hop = phase * HopCount;
                float height = hop < 1f ? 1f : SecondHopRatio;
                lift = _settings.BadgeHopHeight * height * Mathf.Sin((hop - Mathf.Floor(hop)) * Mathf.PI);
            }

            _badge.transform.localPosition = new Vector3(_badgeRest.x, _badgeRest.y + lift, _badgeRest.z);
        }

        public override void Interact()
        {
            _bus.Publish(new ExpansionRequested(_kind));
        }

        /// <summary>그 자리(칸의 가운데)에 켠다. 그림의 발이 그 자리에 온다. owner 는 이 줄의 주인이고 딱지가 그 주인에게 살 수 있는지 묻는다.</summary>
        public void Show(Vector3 position, IExpansionOwner owner)
        {
            _owner = owner;
            transform.position = position;
            if (gameObject.activeSelf)
            {
                Refresh();
                return;
            }

            // 켜지며 OnEnable 이 딱지를 고른다.
            gameObject.SetActive(true);
        }

        /// <summary>끈다 (다른 지역이거나 다 넓혔다).</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void OnCoinsChanged(CoinsChanged message)
        {
            Refresh();
        }

        // 가방의 칸이 바뀌었다 (넣기·빼기 한 번에 칸마다 온다). 주인의 판정은 할당이 없어 칸마다 다시 물어도 된다.
        private void OnHotbarSlotChanged(HotbarSlotChanged message)
        {
            Refresh();
        }

        private void OnDayStarted(DayStarted message)
        {
            Refresh();
        }

        // 딱지의 그림을 고른다. 살 수 없게 되면 뛰던 딱지를 제자리에 돌려 둔다.
        private void Refresh()
        {
            _isAffordable = _owner != null && _owner.CanBuyExpansion();
            _badge.sprite = _isAffordable ? _badgeOn : _badgeOff;
            if (!_isAffordable && _bus != null)
            {
                _badge.transform.localPosition = _badgeRest;
            }
        }
    }
}
