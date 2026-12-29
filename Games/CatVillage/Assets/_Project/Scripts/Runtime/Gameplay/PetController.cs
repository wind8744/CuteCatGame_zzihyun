using System;
using System.Globalization;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Save;
using CatGames.Core.Settings;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "pets" 의 주인. 야생에 나타난 것, 집에 있는 친구, 함께 다니는 하나의 자리와 표시를 정하고, 먹이와 고르기의 동작을 받는다.
    /// 위치는 저장하지 않는다. 걸을 수 있는 칸 판정을 바꾸지 않는다. 칸 예약(WorldController.Occupancy)에 자리를 적어 주민의 걸음이 피하게 하고,
    /// 고양이가 자리에 서면 비켜 선다. 머물기 금지 칸(Region.NoStayCells)에는 쉬거나 앉지 않는다.
    /// 따라오기 시작하는 것(첫 친구, 화해한 동반, 데려가기)은 선 자리가 고양이의 이웃이면 그대로 거기서 시작한다 (M11c S22).
    /// 집으로 가는 새 친구는 장부가 바뀐 그 프레임부터 놓인 것이 아니고, 그림만 잠깐 남아 기뻐하고 떠난다 (Pet.Leave).
    /// 손길의 답은 크기가 다르다: 쓰다듬기 < 먹이 < 좋아하는 먹이·하트 오름 < 친구가 됨. 집에 들어오면 친한 친구가 차례로 뛰어 반긴다.
    /// </summary>
    public sealed class PetController : MonoBehaviour, ISaveable
    {
        private const string SaveSectionId = "pets";
        private const int SaveSectionVersion = 1;

        // 먹이 한 번에 고른 칸에서 주는 수. 가방의 TryConsumeSelected 가 하나를 뺀다.
        private const int ConsumedPerFeed = 1;

        // 아직 날짜를 듣지 못했다.
        private const int NoDay = 0;

        // 아직 동작으로 먹이를 주거나 함께 다니는 것을 바꾼 적이 없다.
        private const int NoFrame = -1;

        // 집의 친구가 전부 앉아 있다 (자리를 못 찾아 숨은 것이 없다).
        private const int NoSeatless = -1;

        // 반길 차례가 없다.
        private const float NoGreeting = -1f;

        [SerializeField] private PetSettings _settings;
        [SerializeField] private CreatureFeelSettings _feel;
        [SerializeField] private WorldDefinition _worldDefinition;
        [SerializeField] private WorldController _world;
        [SerializeField] private InventoryController _inventory;
        [SerializeField] private DecorController _decor;
        [SerializeField] private CatMover _player;
        [SerializeField] private Pet[] _pets;
        [Tooltip("Hearts that float up from a pet that was patted, fed a favorite or befriended.")]
        [SerializeField] private HeartPops _hearts;

        private readonly FollowTrail _trail = new FollowTrail();
        private EventBus _bus;
        private SaveSystem _saves;
        private DeviceSettings _device;
        private PetRoster _roster;

        // 오브젝트마다 지금 놓인 역할. Hidden 이면 그 오브젝트는 꺼져 있고, 아니면 켜져 있다 (언제나 함께 바꾼다).
        // 예외 하나: 집으로 떠나는 새 친구의 그림 (Pet.IsLeaving) 은 Hidden 인 채로 잠깐 켜져 있다. 대상도, 칸의 주인도 아니다.
        private Role[] _roles;

        // Wild·Home 으로 놓인 칸 (Companion 은 오브젝트의 위치에서 읽는다). 제자리다.
        private Vector2Int[] _cells;

        // Wild·Home 이 지금 서는 칸. 고양이가 제자리에 서거나 그리로 가면 빈 이웃 칸으로 비켰다가, 고양이가 떠나면 제자리로 돌아온다.
        private Vector2Int[] _standCells;

        // 칸 예약(WorldController.Occupancy)에서 받은 종마다의 번호. 주민의 걸음이 이 칸들을 피한다.
        private int[] _occupants;

        // 마지막으로 들은 날짜. 아직 못 들었으면 NoDay.
        private int _day = NoDay;

        // 동작으로 먹이를 줬거나 함께 다니는 것을 바꾼 마지막 프레임. 같은 프레임의 먹이 없는 동작을 받지 않는다
        // (마지막 먹이를 준 뒤 빈손의 동작으로 넘어가지 않게. 탭 길(M10c)에서는 두 손가락이 한 프레임에 닿았다. 동작 버튼은 프레임에 한 번이라 지금은 방어다).
        private int _chooseFrame = NoFrame;

        // 집의 친구가 앉을 칸을 못 찾았을 때의 조각의 수. 그 수가 달라졌을 때만 다시 앉혀 본다 (자리가 없는 동안 프레임마다 격자를 돌지 않는다).
        // 숨은 것이 없으면 NoSeatless.
        private int _seatlessPieceCount = NoSeatless;

        // 지금 동작 버튼의 대상인 종. 없으면 NoPet. 대상이 된 순간에만 한 번 반응한다 (Attend).
        private int _attended = PetRoster.NoPet;

        // 종마다 다시 반응해도 되는 때 (Time.time). 섰다 걸었다를 되풀이해도 그때마다 튀지 않는다.
        private float[] _perkReadyTimes;

        // 종마다 집에 들어온 고양이를 반기기까지 남은 시간 (초). 반길 차례가 없으면 NoGreeting.
        private float[] _greetWaits;

        // "집에 두기" 를 다시 받기까지 남은 시간 (초). 동반에게 먹이를 줬거나 데려가기로 한 손이 연달아 누른 것이 그 자리에서 떼어 놓지 않게.
        private float _keepHomeGuard;

        // 종마다 떠오르는 하트가 사라지기까지 남은 시간 (초). 그동안 오늘 먹은 하트를 숨긴다 (머리 위에서 하트끼리 겹치지 않는다, M11c S22b).
        private float[] _heartPopWaits;

        // 방금 먹은 동반의 하트가 머리 위에 남을 시간 (초). 곁에 붙어 다니는 것이라 그날 내내 떠 있지 않다.
        private float _companionFedWait;

        // 함께 다니는 것이 쉴 칸에 닿은 뒤의 시간 (초). 고양이가 걷는 동안 이 잠깐은 걷는 그림을 이어 간다.
        private float _companionRestSeconds;

        /// <summary>동작 버튼의 대상이 된 애완동물이 고개를 든 횟수 (시험이 본다).</summary>
        public int PerkCount { get; private set; }

        // 오브젝트 하나가 지금 놓인 모양.
        private enum Role
        {
            Hidden,
            Wild,
            Home,
            Companion,
        }

        // 그 칸의 애완동물을 지금 누르면 일어날 일. 실행(UseAt), 버튼의 그림(GetDetailAt), 먹이 말풍선(TryGetFeedPreview)이 Decide 하나에서 읽는다.
        private enum Use
        {
            // 그 칸에 동작이 없다.
            None,

            // 고른 수확물을 그 종이 먹지 않는다.
            NotFood,

            // 고른 수확물을 먹지만 오늘 이미 먹였다.
            AlreadyFed,

            // 고른 수확물 하나를 먹인다.
            Feed,

            // 먹이 없이 야생의 것을 눌렀다.
            Hungry,

            // 먹이 없이 야생의 것을 눌렀지만 오늘 이미 먹였다 (마지막 먹이를 준 뒤의 빈손이 흔하다).
            WildFed,

            // 함께 다니는 것을 집 밖에서 쓰다듬는다.
            Pat,

            // 함께 다니는 것을 집에 둔다.
            KeepHome,

            // 집의 친구가 시무룩해서 따라오지 않는다.
            Sulking,

            // 집의 친구를 데려간다.
            TakeAlong,
        }

        /// <summary>종의 수.</summary>
        public int PetCount => _roster.Count;

        /// <summary>index 번째 종의 id.</summary>
        public string GetPetId(int index)
        {
            return _roster.GetId(index);
        }

        /// <summary>함께 다니도록 고른 종의 id. 없으면 빈 글자. 시무룩해서 집에 있어도 그 id 다.</summary>
        public string CompanionId =>
            _roster.CompanionIndex == PetRoster.NoPet ? string.Empty : _roster.GetId(_roster.CompanionIndex);

        /// <summary>지금 고양이를 따라다니는 것이 놓여 있으면 true.</summary>
        public bool IsFollowing
        {
            get
            {
                for (int i = 0; i < _roles.Length; i++)
                {
                    if (_roles[i] == Role.Companion)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public string SaveId => SaveSectionId;

        public int SaveVersion => SaveSectionVersion;

        // 그리는 수. 오브젝트가 종보다 적으면 있는 만큼만 그린다.
        private int DrawnCount => Mathf.Min(_pets.Length, _roster.Count);

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _saves = Services.Get<SaveSystem>();
            Services.TryGet(out _device);
            _roster = CreateRoster();
            _roles = new Role[_roster.Count];
            _cells = new Vector2Int[_roster.Count];
            _standCells = new Vector2Int[_roster.Count];
            _occupants = new int[_roster.Count];
            _perkReadyTimes = new float[_roster.Count];
            _greetWaits = new float[_roster.Count];
            _heartPopWaits = new float[_roster.Count];
            // 이어진 번호를 받는다 (IsTakenByOthers 가 범위로 뺀다).
            for (int i = 0; i < _occupants.Length; i++)
            {
                _occupants[i] = _world.Occupancy.Register();
            }

            HideAll();

            // 등록하는 이 호출 안에서 RestoreState 가 불려 장부를 바꿔 끼운다. 그래서 맨 끝이다. 그리지 않는다: 지역이 아직 없다.
            _saves.Register(this);
        }

        private void OnEnable()
        {
            _bus.Subscribe<RegionEntered>(OnRegionEntered);
            _bus.Subscribe<ClockChanged>(OnClockChanged);
            _bus.Subscribe<DayStarted>(OnDayStarted);
        }

        private void LateUpdate()
        {
            // 고양이가 움직인 뒤에 본다.
            Advance(Time.deltaTime);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<RegionEntered>(OnRegionEntered);
            _bus.Unsubscribe<ClockChanged>(OnClockChanged);
            _bus.Unsubscribe<DayStarted>(OnDayStarted);
        }

        private void OnDestroy()
        {
            _saves.Unregister(this);
        }

        /// <summary>그 id 의 종의 번호. 없으면 -1.</summary>
        public int IndexOf(string petId)
        {
            return _roster.IndexOf(petId);
        }

        /// <summary>그 종이 친구면 true. 모르는 id 는 false.</summary>
        public bool IsFriend(string petId)
        {
            int index = _roster.IndexOf(petId);
            return index != PetRoster.NoPet && _roster.IsFriend(index);
        }

        /// <summary>그 종을 길들인 진행. 모르는 id 는 0.</summary>
        public int GetTameCount(string petId)
        {
            int index = _roster.IndexOf(petId);
            return index != PetRoster.NoPet ? _roster.GetTameCount(index) : 0;
        }

        /// <summary>그 종의 친밀도. 모르는 id 는 0.</summary>
        public int GetBond(string petId)
        {
            int index = _roster.IndexOf(petId);
            return index != PetRoster.NoPet ? _roster.GetBond(index) : 0;
        }

        /// <summary>그 종의 하트의 수. 모르는 id 는 0.</summary>
        public int GetHearts(string petId)
        {
            int index = _roster.IndexOf(petId);
            return index != PetRoster.NoPet ? _roster.GetHearts(index) : 0;
        }

        /// <summary>그 종에게 마지막으로 먹이를 준 날. 먹인 적이 없거나 모르는 id 는 0.</summary>
        public int GetLastFedDay(string petId)
        {
            int index = _roster.IndexOf(petId);
            return index != PetRoster.NoPet ? _roster.GetLastFedDay(index) : 0;
        }

        /// <summary>그 종이 오늘 시무룩하면 true (친구이고 어제 먹이를 못 받았다). 모르는 id 는 false.</summary>
        public bool IsSulky(string petId)
        {
            int index = _roster.IndexOf(petId);
            return index != PetRoster.NoPet && _day != NoDay && _roster.IsSulkyOn(index, _day);
        }

        /// <summary>그 종의 오브젝트가 켜져 있으면 true. 모르는 id 는 false.</summary>
        public bool IsShown(string petId)
        {
            int index = _roster.IndexOf(petId);
            return index != PetRoster.NoPet && index < _roles.Length && _roles[index] != Role.Hidden;
        }

        /// <summary>그 종의 오브젝트가 켜져 있으면 지금 지역에서의 칸을 준다. 아니면 false 와 (0, 0).</summary>
        public bool TryGetCell(string petId, out Vector2Int cell)
        {
            cell = default;
            int index = _roster.IndexOf(petId);
            if (index == PetRoster.NoPet || index >= _roles.Length || _roles[index] == Role.Hidden)
            {
                return false;
            }

            if (_roles[index] != Role.Companion)
            {
                cell = _standCells[index];
                return true;
            }

            Region region = _world.CurrentRegion;
            if (region == null)
            {
                return false;
            }

            cell = region.WorldToCell(_pets[index].transform.position);
            return true;
        }

        /// <summary>그 종의 그림이 집으로 떠나는 중이면 true (방금 친구가 됐다). 그동안 놓인 것이 아니다 (IsShown 은 false). 모르는 id 는 false.</summary>
        public bool IsLeaving(string petId)
        {
            int index = _roster.IndexOf(petId);
            return index != PetRoster.NoPet && index < DrawnCount && _pets[index].IsLeaving;
        }

        /// <summary>
        /// 지금 지역의 그 칸에 애완동물의 동작이 있으면 true: 그 칸에 애완동물이 서 있고, 그 칸이 포털이 아니고, 다른 대상(주민)이 없다.
        /// 아무것도 바꾸지 않고 할당이 없다.
        /// </summary>
        public bool CanUseAt(Vector2Int cell)
        {
            Region region = _world.CurrentRegion;
            return region != null
                && !_world.IsTransitioning
                && FindPetAt(region, cell, PetRoster.NoPet) >= 0
                && !region.TryGetPortalAt(cell, out _)
                && !region.TryGetInteractableAt(cell, out _);
        }

        /// <summary>지금 지역의 그 칸에 서 있는 것이 아직 친구가 아닌 야생의 것이면 true (안내의 한 줄이 묻는다, M10f S6). 할당이 없다.</summary>
        public bool IsWildAt(Vector2Int cell)
        {
            Region region = _world.CurrentRegion;
            int index = region == null ? PetRoster.NoPet : FindPetAt(region, cell, PetRoster.NoPet);
            return index != PetRoster.NoPet && _roles[index] == Role.Wild;
        }

        /// <summary>
        /// 지금 그 칸의 애완동물을 누르면 (UseAt) 하트가 실제로 무엇을 하는가 (S18, 버튼의 그림이 이것을 보인다): 고른 수확물을 먹이는가 (Feed, itemId 가 그 아이템),
        /// 함께 다니는 것을 집에 두는가 (KeepHome), 집의 친구를 데려가는가 (TakeAlong), 먹이가 없어 안내만 뜨는가 (배고픔·시무룩함은 WantsFood, 안 먹는 것은 NotFood. M11c S22b).
        /// 그 밖 (쓰다듬기, 오늘 이미 먹임, 동작이 없음) 은 None 이다.
        /// UseAt 과 같은 판정이다 (Decide). 아무것도 바꾸지 않고 할당이 없다.
        /// </summary>
        public ActionDetail GetDetailAt(Vector2Int cell, out string itemId)
        {
            itemId = null;
            switch (Decide(cell, out _, out ItemDefinition food))
            {
                case Use.Feed:
                    itemId = food.Id;
                    return ActionDetail.Feed;
                case Use.KeepHome:
                    return ActionDetail.KeepHome;
                case Use.TakeAlong:
                    return ActionDetail.TakeAlong;
                case Use.Hungry:
                case Use.Sulking:
                    return ActionDetail.WantsFood;
                case Use.NotFood:
                    return ActionDetail.NotFood;
                default:
                    return ActionDetail.None;
            }
        }

        /// <summary>
        /// 지금 그 칸의 애완동물을 누르면 (UseAt) 먹을 것이 있으면 true: 그 아이템과, 말풍선에 담을 그 작은 그림 (없으면 아이콘), 그 애완동물.
        /// 먹이 말풍선이 이것을 보인다 (M11c S21). 먹이 주기가 아니면 (빈손, 안 먹는 것, 오늘 이미 먹임) false 다. UseAt 과 같은 판정이다. 아무것도 바꾸지 않고 할당이 없다.
        /// </summary>
        public bool TryGetFeedPreview(Vector2Int cell, out ItemDefinition food, out Sprite picture, out Pet pet)
        {
            picture = null;
            pet = null;
            if (Decide(cell, out int index, out food) != Use.Feed)
            {
                food = null;
                return false;
            }

            pet = _pets[index];
            picture = _settings.GetPet(index).GetFoodPicture(food.Id);
            if (picture == null)
            {
                picture = food.Icon;
            }

            return true;
        }

        /// <summary>
        /// 그 칸에서 동작을 받을 애완동물(CanUseAt 이 고르는 것)이 함께 다니는 것이면 true. 동반은 늘 고양이 곁에 있으므로
        /// 동작 버튼은 그것을 이웃 물러서기로 고르지 않는다 (요리·수확물을 든 채 곁의 동반에 손이 가지 않게, M10d R1).
        /// 멈춰 서서 다른 할 일이 없을 때만 맨 마지막으로 고른다 (M11b S15). 할당이 없다.
        /// </summary>
        public bool IsCompanionAt(Vector2Int cell)
        {
            Region region = _world.CurrentRegion;
            if (region == null || _world.IsTransitioning)
            {
                return false;
            }

            int index = FindPetAt(region, cell, PetRoster.NoPet);
            return index >= 0 && _roles[index] == Role.Companion;
        }

        /// <summary>
        /// 그 칸의 애완동물이 동작 버튼의 대상인 동안 플레이어가 프레임마다 부른다 (M11b S15, M11c S21). 그 애완동물이 그 점(고양이)이 있는 옆을 보고,
        /// 대상이 된 순간에는 한 번 작게 통 튀며 고개를 든다. 같은 종은 CreatureFeelSettings.PerkCooldownSeconds 안에 다시 튀지 않는다 (섰다 걸었다를 되풀이해도 조용하다).
        /// 아직 걷는 중이면 LateUpdate 의 걸음이 다시 가는 쪽을 본다. 그 칸에 놓인 것이 없으면 Unattend 와 같다. 할당이 없다.
        /// </summary>
        public void Attend(Vector2Int cell, Vector3 point)
        {
            Region region = _world.CurrentRegion;
            int index = region == null || _world.IsTransitioning ? PetRoster.NoPet : FindPetAt(region, cell, PetRoster.NoPet);
            if (index < 0)
            {
                _attended = PetRoster.NoPet;
                return;
            }

            bool isNew = index != _attended;
            _attended = index;
            if (isNew && Time.time >= _perkReadyTimes[index])
            {
                _perkReadyTimes[index] = Time.time + _feel.PerkCooldownSeconds;
                PerkCount++;
                _pets[index].Perk(point, _feel.PerkLift, _feel.PerkDegrees, _feel.PerkSeconds);
                return;
            }

            _pets[index].FaceToward(point);
        }

        /// <summary>동작 버튼의 대상이 애완동물이 아니게 됐다. 다음에 대상이 되면 다시 반응한다. 할당이 없다.</summary>
        public void Unattend()
        {
            _attended = PetRoster.NoPet;
        }

        /// <summary>
        /// 지금 지역의 그 칸에 선 애완동물의 그림과 그 틀 (동작 버튼의 대상 표시). 틀은 숨·걸음의 트윈이 걸리지 않는 부모라 그 자리로 재면 표시가 몸을 따라 흔들리지 않는다.
        /// 없으면 false. 할당이 없다.
        /// </summary>
        public bool TryGetPictureAt(Vector2Int cell, out SpriteRenderer picture, out Transform frame)
        {
            picture = null;
            frame = null;
            Region region = _world.CurrentRegion;
            if (region == null || _world.IsTransitioning)
            {
                return false;
            }

            int index = FindPetAt(region, cell, PetRoster.NoPet);
            if (index < 0)
            {
                return false;
            }

            picture = _pets[index].Picture;
            frame = _pets[index].PictureFrame;
            return true;
        }

        /// <summary>
        /// 그 칸의 애완동물에게 먹이를 주거나, 고르거나, 쓰다듬는다. 거리는 보지 않는다. 장부가 바뀌었으면 true.
        /// 그 종이 먹는 것을 골랐고 오늘 아직 안 먹였을 때만 고른 칸에서 하나가 줄고 장부가 바뀐다.
        /// 먹이 없이 집의 친구를 누르면 데리고 나가고, 함께 다니는 것을 집에서 누르면 집에 둔다. 그 밖에는 안내만 낸다.
        /// </summary>
        public bool UseAt(Vector2Int cell)
        {
            // 판정부터 그리기까지 await 가 없다. 준 먹이와 장부가 반쯤 바뀐 채로 저장될 틈이 없다.
            Use use = Decide(cell, out int index, out ItemDefinition food);
            switch (use)
            {
                case Use.None:
                    return false;

                // 수확물을 골랐으면 언제나 먹이 주기다. 먹지 않는 것과 오늘 이미 먹인 것은 줄지 않는다.
                case Use.NotFood:
                    _pets[index].Body.ShakeHead();
                    Publish(index, PetNoticeKind.NotFood, 0, 0);
                    return false;
                case Use.AlreadyFed:
                    Publish(index, PetNoticeKind.AlreadyFed, 0, 0);
                    return false;
                case Use.Feed:
                    return Feed(index, food);
            }

            // 먹이를 고르지 않았다 (빈손, 도구, 씨앗, 가구). 먹이를 줬거나 함께 다니는 것을 바꾼 프레임의 먹이 없는 동작은 받지 않는다:
            // 아무것도 바꾸지 않고 안내도 덮지 않는다.
            if (Time.frameCount == _chooseFrame)
            {
                return false;
            }

            switch (use)
            {
                case Use.Hungry:
                    Publish(index, PetNoticeKind.Hungry, 0, 0);
                    return false;
                case Use.WildFed:
                    Publish(index, PetNoticeKind.AlreadyFed, 0, 0);
                    return false;

                // 지금 따라다니는 것이다. 집 밖에서는 쓰다듬을 뿐이고 (짧은 기쁨과 하트 하나), 집에서는 집에 둔다 (제 자리에서 끄덕인다).
                case Use.Pat:
                    _pets[index].Pat();
                    PopHearts(index, 1, 1f);
                    Publish(index, PetNoticeKind.Hearts, _roster.GetHearts(index), _roster.MaxHearts);
                    _bus.Publish(new PetPatted(_roster.GetId(index), _pets[index].transform.position));
                    return false;
                case Use.KeepHome:
                    _roster.SetCompanion(PetRoster.NoPet);
                    _chooseFrame = Time.frameCount;
                    PaintAll();
                    if (_roles[index] != Role.Hidden)
                    {
                        _pets[index].FaceToward(_player.transform.position);
                        _pets[index].Body.Nod();
                    }

                    Publish(index, PetNoticeKind.Stays, 0, 0);
                    return true;

                // 집에 있는 친구다 (집에서만 보인다). 시무룩하면 따라오지 않는다.
                case Use.Sulking:
                    Publish(index, PetNoticeKind.Sulking, 0, 0);
                    return false;
                default:
                    _roster.SetCompanion(index);
                    _companionFedWait = 0f;
                    _chooseFrame = Time.frameCount;
                    _keepHomeGuard = _feel.KeepHomeGuardSeconds;
                    PaintAll();
                    _pets[index].Cheer();
                    Publish(index, PetNoticeKind.Follows, 0, 0);
                    return true;
            }
        }

        /// <summary>
        /// 실제 시간을 흘린다 (LateUpdate 와 같은 경로. 테스트가 시간을 넣을 때도 쓴다). 0, 음수, NaN 이어도 자리의 확인은 한다.
        /// 집의 친구가 앉은 칸에 가구가 놓였거나 그 칸이 가구에 갇혔으면 다른 빈 칸으로 옮기고,
        /// 앉을 칸이 없어 숨었던 친구는 조각의 수가 달라지면 다시 앉혀 본다. 함께 다니는 것은 고양이가 방금 떠난 칸으로 걷고,
        /// 고양이가 이웃이 아닌 칸으로 옮겨졌거나 쉴 칸이 막혔으면 고양이 옆에 다시 놓인다. 할당이 없다.
        /// </summary>
        public void Advance(float seconds)
        {
            // NaN 은 비교가 거짓이라 걸리지 않는다.
            if (seconds > 0f)
            {
                // 떠나는 그림은 지역을 묻지 않는다 (지역이 바뀌면 OnRegionEntered 가 끈다).
                AdvanceLeaving(seconds);
                _keepHomeGuard = Mathf.Max(0f, _keepHomeGuard - seconds);
                AdvanceFedMarks(seconds);
            }

            Region region = _world.CurrentRegion;
            if (region == null || _world.IsTransitioning)
            {
                return;
            }

            // 집의 자리: 집이 아니면 Home 역할이 없어 아무것도 하지 않는다.
            int count = DrawnCount;
            if (_seatlessPieceCount != NoSeatless && _decor.PieceCount != _seatlessPieceCount)
            {
                // 앉을 칸이 없어 숨은 친구가 있고 그 뒤로 조각이 놓이거나 거둬졌다. 빈 칸이 생겼으면 앉는다.
                PaintAll();
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    if (_roles[i] == Role.Home && !IsFreeHomeCell(region, _cells[i], i))
                    {
                        PaintAll();
                        break;
                    }
                }
            }

            // 고양이가 차지하려는 칸: 서 있으면 선 칸, 걸으면 갈 칸. Wild·Home 은 그 칸을 비켜 선다.
            // 차지했는지는 칸 예약의 플레이어 자리로 본다 (CellTraffic 의 규칙: 조종하는 동안과 멈춘 직후는 지나가는 것이라 비키지 않는다, M10d R1).
            Vector2Int playerCell = region.WorldToCell(_player.transform.position);
            bool hasPlayerClaim = _world.Occupancy.TryGetCells(_world.PlayerOccupant, out _, out _);
            Vector2Int playerClaim = _player.TryGetDestination(out Vector3 destination)
                ? region.WorldToCell(destination)
                : playerCell;
            for (int i = 0; i < count; i++)
            {
                if (_roles[i] == Role.Wild || _roles[i] == Role.Home)
                {
                    AdvanceStanding(region, i, playerCell, hasPlayerClaim, playerClaim, seconds);
                }
            }

            AdvanceGreetings(seconds);
            WriteOccupancy(region);

            // 함께 다니는 것. 많아야 하나다.
            int companion = PetRoster.NoPet;
            for (int i = 0; i < count; i++)
            {
                if (_roles[i] == Role.Companion)
                {
                    companion = i;
                    break;
                }
            }

            if (companion == PetRoster.NoPet)
            {
                return;
            }

            if (!_trail.IsSet)
            {
                PlaceCompanion(region, companion);
                return;
            }

            // 고양이의 칸이 한 번에 이웃보다 멀리 달라졌으면 걸음이 아니다. 쉴 칸에 막는 가구가 놓였어도 다시 놓는다.
            FollowStep step = _trail.Observe(region.WorldToCell(_player.transform.position));
            if (step == FollowStep.Jumped || !IsRestable(region, _trail.RestCell))
            {
                PlaceCompanion(region, companion);
                return;
            }

            // 고양이가 멈췄는데 쉴 칸이 머물기 금지이거나 남(주민, 다른 동물)의 칸이면 고양이 옆의 다른 빈 칸에서 쉰다. 걷는 동안은 지나갈 뿐이라 그대로 따른다.
            if (!_player.IsMoving && !IsGoodRest(region, _trail.RestCell, companion)
                && TryPickRestCell(region, _trail.LeaderCell, companion, out Vector2Int rest))
            {
                _trail.Reset(_trail.LeaderCell, rest);
            }

            // NaN 은 비교가 거짓이라 걸리지 않는다.
            if (seconds > 0f)
            {
                // 고양이보다 조금 빨라 칸마다 먼저 닿는다. 고양이가 다음 칸으로 넘어가기까지의 잠깐은 걷던 그림을 잇는다 (칸마다 멈칫하지 않는다).
                // 오래 걸리면 (벽을 밀고 있다) 선다.
                Pet pet = _pets[companion];
                Vector3 target = region.CellToWorld(_trail.RestCell);
                _companionRestSeconds = pet.IsAt(target) ? _companionRestSeconds + seconds : 0f;
                pet.StepToward(
                    target, _settings.FollowSpeed * _player.SpeedMultiplier * seconds,
                    _player.IsMoving && _companionRestSeconds <= _feel.WalkGraceSeconds);
            }
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(PetSaveCodec.Capture(_roster));
        }

        public void RestoreState(int version, string json)
        {
            // 여기서 던지면 SaveSystem.Register 가 기록하고, 장부는 빈 채로 남고, 원본 파일은 덮어쓰기 전에 보존된다.
            PetsSaveData data = JsonUtility.FromJson<PetsSaveData>(json);

            // 새 장부에 읽은 뒤 끝에서 바꿔 끼운다. 코덱이 던져도 지금 장부는 건드려지지 않는다.
            // 다시 그리지 않는다: 복원은 Awake 의 Register 안에서 일어나고 그때는 지역이 없다.
            PetRoster restored = CreateRoster();
            int adjusted = PetSaveCodec.Restore(data, restored);
            _roster = restored;

            // 다른 장부의 것이 됐다. 옛 장부에서 떠나던 그림과 기다리던 시간을 남기지 않는다.
            StopLeaving();
            _keepHomeGuard = 0f;
            ClearFedMarks();

            if (adjusted > 0)
            {
                CatLog.Warn("[Pets] RestoreAdjusted: 저장된 애완동물의 기록에서 쓸 수 없는 값을 건너뛰거나 고쳤다: " + adjusted.ToString(CultureInfo.InvariantCulture), this);
            }
        }

        // 그 칸의 애완동물을 지금 누르면 일어날 일을 정한다 (아무것도 바꾸지 않는다). 실행과 버튼의 그림과 말풍선이 이 하나를 읽으므로 보이는 것과 하는 것이 어긋나지 않는다.
        // index 는 그 칸의 종 (동작이 없으면 NoPet), food 는 먹일 아이템이다 (Feed 일 때만. 아니면 null). 할당이 없다.
        private Use Decide(Vector2Int cell, out int index, out ItemDefinition food)
        {
            index = PetRoster.NoPet;
            food = null;
            if (!CanUseAt(cell))
            {
                return Use.None;
            }

            Region region = _world.CurrentRegion;
            index = FindPetAt(region, cell, PetRoster.NoPet);
            ItemDefinition held = _inventory.SelectedItem;
            if (held != null && held.Kind == ItemKind.Produce)
            {
                // 수확물을 골랐으면 언제나 먹이 주기다 (쓰다듬기나 데려가기로 넘어가지 않는다).
                if (!_settings.GetPet(index).Eats(held.Id))
                {
                    return Use.NotFood;
                }

                if (_roster.IsFedOn(index, _day))
                {
                    // 집 밖의 동반은 먹이를 든 채로도 쓰다듬는다 (오늘 먹였으니 시무룩하지 않다).
                    return index == _roster.CompanionIndex && !IsHome(region) ? Use.Pat : Use.AlreadyFed;
                }

                food = held;
                return Use.Feed;
            }

            // 먹이를 고르지 않았다 (빈손, 도구, 씨앗, 가구).
            if (!_roster.IsFriend(index))
            {
                // 오늘 먹였으면 머리 위의 하트가 "오늘은 됐다" 고 한다. 버튼과 안내도 배고프다고 하지 않는다.
                return _roster.IsFedOn(index, _day) ? Use.WildFed : Use.Hungry;
            }

            bool isSulky = _roster.IsSulkyOn(index, _day);
            if (index == _roster.CompanionIndex && !isSulky)
            {
                // 방금 먹였거나 데려가기로 했으면 집에서도 잠깐은 쓰다듬기다 (버튼의 그림도 그렇다).
                return IsHome(region) && _keepHomeGuard <= 0f ? Use.KeepHome : Use.Pat;
            }

            return isSulky ? Use.Sulking : Use.TakeAlong;
        }

        // 고른 칸에서 먹이 하나를 줄이고 장부에 적는다. 줄지 않았으면 false 다. 먹은 것은 그 자리에서 기뻐한다 (React).
        private bool Feed(int index, ItemDefinition food)
        {
            // 줄기 전에 읽는다 (마지막 하나면 고른 칸이 빈다).
            bool isFavorite = _settings.GetPet(index).IsFavorite(food.Id);
            if (!_inventory.TryConsumeSelected())
            {
                return false;
            }

            int heartsBefore = _roster.GetHearts(index);
            PetFeedResult result = _roster.Feed(index, _day, _settings.GetFeedBond(isFavorite));

            // 마지막 하나를 줬으면 고른 칸이 비어, 같은 프레임의 다음 동작이 먹이 없는 동작이 된다. 그것을 받지 않는다.
            _chooseFrame = Time.frameCount;

            // 함께 다니는 것이 없을 때의 새 친구는 그 자리에서 따라온다.
            if (result == PetFeedResult.Befriended && _roster.CompanionIndex == PetRoster.NoPet)
            {
                _roster.SetCompanion(index);
            }

            if (index == _roster.CompanionIndex)
            {
                _keepHomeGuard = _feel.KeepHomeGuardSeconds;
                _companionFedWait = _feel.CompanionFedSeconds;
            }

            if (result == PetFeedResult.Befriended && RoleOf(index) == Role.Hidden)
            {
                // 집으로 가는 새 친구: 이 프레임부터 놓인 것이 아니다. 그림만 남아 기뻐하고 떠난다.
                _roles[index] = Role.Hidden;
                _world.Occupancy.Remove(_occupants[index]);
                _pets[index].Leave(_player.transform.position, _feel.LeaveDistance);
                _hearts.Pop(_pets[index].HeadTop, _feel.BefriendHearts, 1f);
            }

            PaintAll();
            if (_roles[index] != Role.Hidden)
            {
                React(index, result, isFavorite, _roster.GetHearts(index) > heartsBefore);
            }

            if (result == PetFeedResult.Liked)
            {
                Publish(index, PetNoticeKind.Liked, _roster.GetTameCount(index), _roster.TameFeeds);
            }
            else if (result == PetFeedResult.Befriended)
            {
                Publish(
                    index,
                    _roles[index] == Role.Companion ? PetNoticeKind.Befriended : PetNoticeKind.BefriendedHome, 0, 0);
            }
            else if (result == PetFeedResult.Fed)
            {
                Publish(index, PetNoticeKind.Fed, _roster.GetHearts(index), _roster.MaxHearts);
            }

            return true;
        }

        // 먹이를 받은 것의 답. 크기의 순서: 먹이 < 좋아하는 먹이·하트 오름 < 친구가 됨. 하트가 오른 것은 큰 하트 하나로 톡 알린다 (좋아하는 먹이가 올렸으면 여럿이 크게).
        private void React(int index, PetFeedResult result, bool isFavorite, bool gainedHeart)
        {
            Pet pet = _pets[index];
            if (result == PetFeedResult.Befriended)
            {
                pet.CheerAsNewFriend();
                PopHearts(index, _feel.BefriendHearts, 1f);
                return;
            }

            if (!isFavorite && !gainedHeart)
            {
                pet.Cheer();
                return;
            }

            pet.CheerBig();
            PopHearts(index, isFavorite ? _feel.FavoriteHearts : 1, gainedHeart ? _feel.HeartUpScale : 1f);
        }

        // 놓인 것의 머리에서 하트를 띄운다. 마지막 하트가 사라질 때까지 오늘 먹은 하트를 숨긴다. 할당이 없다.
        private void PopHearts(int index, int count, float scale)
        {
            _hearts.Pop(_pets[index].HeadTop, count, scale);
            _heartPopWaits[index] = Mathf.Max(
                _heartPopWaits[index], _feel.HeartSeconds + _feel.HeartStaggerSeconds * (count - 1));
            RefreshBadge(index);
        }

        // 먹은 하트의 시간을 흘린다. 떠오르는 하트가 사라졌거나 동반의 하트가 다 머문 순간에만 표시를 바꾼다. 할당이 없다.
        private void AdvanceFedMarks(float seconds)
        {
            int companion = _roster.CompanionIndex;
            int count = DrawnCount;
            for (int i = 0; i < count; i++)
            {
                bool hasChanged = false;
                if (_heartPopWaits[i] > 0f)
                {
                    _heartPopWaits[i] -= seconds;
                    hasChanged = _heartPopWaits[i] <= 0f;
                }
                else if (i == companion && _companionFedWait > 0f)
                {
                    _companionFedWait -= seconds;
                    hasChanged = _companionFedWait <= 0f;
                }

                if (hasChanged)
                {
                    RefreshBadge(i);
                }
            }
        }

        private void RefreshBadge(int index)
        {
            if (_roles[index] != Role.Hidden)
            {
                _pets[index].SetMood(BadgeOf(index), _roster.IsSulkyOn(index, _day));
            }
        }

        // 떠오르는 하트를 기다리던 것과 동반의 하트를 걷는다 (지역이 바뀌었거나, 날이 바뀌었거나, 저장을 불러왔다).
        private void ClearFedMarks()
        {
            _companionFedWait = 0f;
            Array.Clear(_heartPopWaits, 0, _heartPopWaits.Length);
        }

        // 떠나는 그림마다 시간을 흘린다. 다 사라지면 스스로 꺼진다. 할당이 없다.
        private void AdvanceLeaving(float seconds)
        {
            int count = DrawnCount;
            for (int i = 0; i < count; i++)
            {
                if (_pets[i].IsLeaving)
                {
                    _pets[i].AdvanceLeaving(seconds, _feel.LeaveCheerSeconds, _feel.LeaveRunSeconds);
                }
            }
        }

        // 떠나던 그림을 바로 끈다 (지역을 떠났거나, 날이 바뀌었거나, 저장을 불러왔다).
        private void StopLeaving()
        {
            int count = DrawnCount;
            for (int i = 0; i < count; i++)
            {
                if (_pets[i] != null && _pets[i].IsLeaving)
                {
                    _pets[i].Hide();
                }
            }
        }

        // 집에 들어왔다: 하트가 넉넉하고 시무룩하지 않은 집의 친구가 번호 순서로 차례를 받는다. 화면이 걷힌 뒤에 시간이 흐른다 (Advance).
        private void StartGreetings(Region region)
        {
            int count = DrawnCount;
            float wait = _feel.GreetDelaySeconds;
            for (int i = 0; i < count; i++)
            {
                _greetWaits[i] = NoGreeting;
                if (IsHome(region) && _roles[i] == Role.Home && !_roster.IsSulkyOn(i, _day) && _roster.GetHearts(i) >= _feel.GreetMinHearts)
                {
                    _greetWaits[i] = wait;
                    wait += _feel.GreetStaggerSeconds;
                }
            }
        }

        // 차례가 된 친구가 고양이를 보며 뛴다. 하트가 다 찬 친구는 기쁨 얼굴이다. 그사이 먹이나 손길을 받아 기뻐하는 것은 건너뛴다. 할당이 없다.
        private void AdvanceGreetings(float seconds)
        {
            int count = DrawnCount;
            for (int i = 0; i < count; i++)
            {
                if (_greetWaits[i] < 0f || !(seconds > 0f))
                {
                    continue;
                }

                _greetWaits[i] -= seconds;
                if (_greetWaits[i] > 0f)
                {
                    continue;
                }

                _greetWaits[i] = NoGreeting;
                Pet pet = _pets[i];
                if (_roles[i] != Role.Home || pet.Body.Animator.IsPlayingOnce)
                {
                    continue;
                }

                pet.FaceToward(_player.transform.position);
                if (_roster.GetHearts(i) >= _roster.MaxHearts)
                {
                    pet.Cheer();
                }
                else
                {
                    pet.Body.Nudge(_feel.GreetLift, 0f, _feel.GreetSeconds);
                }
            }
        }

        private bool IsHome(Region region)
        {
            return string.Equals(region.Id, _worldDefinition.HomeRegion.Id, StringComparison.Ordinal);
        }

        // 설정의 종을 순서대로 등록한 빈 장부.
        private PetRoster CreateRoster()
        {
            var roster = new PetRoster(
                _settings.TameFeeds, _settings.StartBond, _settings.MaxBond, _settings.BondPerHeart, _settings.MissCap);
            for (int i = 0; i < _settings.PetCount; i++)
            {
                roster.Register(_settings.GetPet(i).Id);
            }

            return roster;
        }

        // 그 종의 안내. 목소리가 종을 고르도록 id 를 싣는다.
        private void Publish(int index, PetNoticeKind kind, int value, int max)
        {
            _bus.Publish(new PetNotice(kind, value, max, _roster.GetId(index)));
        }

        // 그 종이 지금 지역에서 맡을 역할. 지역과 날짜와 장부의 함수다.
        private Role RoleOf(int index)
        {
            Region region = _world.CurrentRegion;
            if (_day == NoDay || region == null)
            {
                return Role.Hidden;
            }

            if (_roster.IsFriend(index))
            {
                // 함께 다니도록 고른 것은 어디서나 고양이 곁에 있다. 시무룩하면 따라오지 않고 집에 머문다.
                if (index == _roster.CompanionIndex && !_roster.IsSulkyOn(index, _day))
                {
                    return Role.Companion;
                }

                // 그 밖의 친구는 야생에 나타나지 않는다. 집에서만 보인다.
                return IsHome(region) ? Role.Home : Role.Hidden;
            }

            PetDefinition definition = _settings.GetPet(index);
            if (!string.Equals(region.Id, definition.RegionId, StringComparison.Ordinal))
            {
                return Role.Hidden;
            }

            // 한 번이라도 먹이를 받은 종은 친해질 때까지 매일 온다.
            return _roster.GetTameCount(index) > 0 || _settings.AppearsOn(index, _day) ? Role.Wild : Role.Hidden;
        }

        // 머리 위의 표시: 시무룩이 먼저고, 아니면 오늘 먹였는가다. 떠오르는 하트가 있는 동안은 먹은 하트를 켜지 않고,
        // 함께 다니는 것은 방금 먹은 잠깐만 켠다 (집의 친구와 야생의 것은 그날 내내 켜 둔다: 누구를 먹였는지 한눈에 보인다).
        private Sprite BadgeOf(int index)
        {
            if (_roster.IsSulkyOn(index, _day))
            {
                return _settings.SulkBadge;
            }

            bool isShown = _roster.IsFedOn(index, _day)
                && _heartPopWaits[index] <= 0f
                && (index != _roster.CompanionIndex || _companionFedWait > 0f);
            return isShown ? _settings.FedBadge : null;
        }

        // 그 종의 오브젝트를 그 자리에 그 종의 그림·키·표시·기분으로 켠다.
        private void ShowPet(int index, Vector3 position)
        {
            PetDefinition definition = _settings.GetPet(index);
            _pets[index].Show(
                position, definition.Poses, definition.Height, definition.HeadOffset, BadgeOf(index), _roster.IsSulkyOn(index, _day));
        }

        // 씬이 내려갈 때는 오브젝트가 먼저 파괴됐을 수 있어서 null 을 본다.
        private void HideAll()
        {
            int count = DrawnCount;
            for (int i = 0; i < count; i++)
            {
                if (_pets[i] != null)
                {
                    _pets[i].Hide();
                }

                _roles[i] = Role.Hidden;
                _greetWaits[i] = NoGreeting;
                _world.Occupancy.Remove(_occupants[i]);
            }
        }

        // 지금 지역과 날짜와 장부대로 놓는다. 같은 역할로 이미 놓인 것은 옮기지 않는다 (먹이를 줘도 자리가 그대로다). 할당이 없다.
        // 지역 전환 여부를 보지 않는다: 걸어서 들어올 때 RegionEntered 는 전환 도중에 온다.
        private void PaintAll()
        {
            Region region = _world.CurrentRegion;
            _seatlessPieceCount = NoSeatless;
            if (region == null)
            {
                HideAll();
                return;
            }

            // 역할이 바뀐 것과 자리를 잃은 집의 친구를 먼저 치운다. 뒤의 자리 고르기가 떠나는 것의 칸을 빈 칸으로 본다.
            // 이 지역에 이미 서 있다가 함께 다니게 된 것은 끄지 않고 선 자리에서 시작할 수 있는지 본다 (아래).
            int count = DrawnCount;
            int joining = PetRoster.NoPet;
            for (int i = 0; i < count; i++)
            {
                Role role = RoleOf(i);
                bool keep = role != Role.Hidden
                    && role == _roles[i]
                    && (role != Role.Home || IsFreeHomeCell(region, _cells[i], i));
                if (keep)
                {
                    _pets[i].SetMood(BadgeOf(i), _roster.IsSulkyOn(i, _day));
                }
                else
                {
                    if (role == Role.Companion && _roles[i] != Role.Hidden)
                    {
                        joining = i;
                    }
                    else if (role != Role.Hidden || !_pets[i].IsLeaving)
                    {
                        // 이미 꺼져 있어도 부른다. 집으로 떠나는 그림만 남긴다.
                        _pets[i].Hide();
                    }

                    _roles[i] = Role.Hidden;
                }
            }

            // 따라오기 시작하는 것이 선 자리에 그대로 있으면 먼저 놓는다. 뒤의 집의 친구가 그 칸에 앉지 않는다 (TryPickHomeCell).
            if (joining != PetRoster.NoPet && !TryStayBeside(region, joining))
            {
                _pets[joining].Hide();
            }

            // 야생과 집을 번호 순서로 놓는다.
            for (int i = 0; i < count; i++)
            {
                if (_roles[i] != Role.Hidden)
                {
                    continue;
                }

                PetDefinition definition = _settings.GetPet(i);
                Role role = RoleOf(i);
                if (role == Role.Wild)
                {
                    _cells[i] = definition.WildCell;
                    _standCells[i] = _cells[i];
                    ShowPet(i, region.CellToWorld(_cells[i]));
                    _roles[i] = Role.Wild;
                }
                else if (role == Role.Home)
                {
                    if (TryPickHomeCell(region, i, out Vector2Int cell))
                    {
                        _cells[i] = cell;
                        _standCells[i] = cell;
                        ShowPet(i, region.CellToWorld(cell));
                        _roles[i] = Role.Home;
                    }
                    else
                    {
                        // 바닥이 조각으로 다 덮였다. 숨은 채로 두고, 조각의 수가 달라지면 Advance 가 다시 앉혀 본다.
                        _seatlessPieceCount = _decor.PieceCount;
                    }
                }
            }

            // 함께 다니는 것을 맨 뒤에 놓는다. 야생과 집의 것이 놓인 뒤라야 그 칸들을 피한다.
            for (int i = 0; i < count; i++)
            {
                if (_roles[i] == Role.Hidden && RoleOf(i) == Role.Companion)
                {
                    PlaceCompanion(region, i);
                }
            }
        }

        // 함께 다니는 것이 걸어가 닿을 수 있는 칸인가: 걸을 수 있는 칸이면 된다 (쉴 칸에 막는 가구가 놓였는가만 본다. 아니면 고양이 옆에 다시 놓는다).
        // 머물기 금지 칸과 남의 칸은 고양이가 멈췄을 때만 피한다 (IsGoodRest). 걷는 동안은 지나갈 뿐이다.
        private static bool IsRestable(Region region, Vector2Int cell)
        {
            return region.WalkGrid.IsWalkable(cell);
        }

        // 이미 이 지역에 켜져 있는 것이 선 칸이 고양이의 이웃이고 곁에 설 수 있는 칸이면, 옮기지 않고 거기서 함께 다니기 시작한다 (튀지 않는다). 아니면 아무것도 바꾸지 않고 false.
        private bool TryStayBeside(Region region, int index)
        {
            Vector2Int leader = region.WorldToCell(_player.transform.position);
            Vector3 position = _pets[index].transform.position;
            Vector2Int cell = region.WorldToCell(position);
            Vector2Int offset = cell - leader;
            if (Mathf.Max(Mathf.Abs(offset.x), Mathf.Abs(offset.y)) != 1 || !IsFreeSideCell(region, cell, index, IsHome(region)))
            {
                return false;
            }

            ShowPet(index, position);
            _roles[index] = Role.Companion;
            _trail.Reset(leader, cell);
            return true;
        }

        // 함께 다니는 것을 고양이 옆에 놓는다. 지금 선 칸이 고양이의 이웃이고 설 수 있으면 그대로다 (TryStayBeside).
        // 아니면 걷지 않고 바로 놓는다: 이웃의 순서로, 걸을 수 있고 문·다른 대상·다른 애완동물·조각이 없는 첫 칸.
        // 그런 이웃이 없으면 고양이의 칸에 겹쳐 놓는다. 자기가 지금 선 칸은 남의 칸으로 보지 않는다. 할당이 없다.
        private void PlaceCompanion(Region region, int index)
        {
            if (_roles[index] != Role.Hidden && TryStayBeside(region, index))
            {
                return;
            }

            Vector2Int leader = region.WorldToCell(_player.transform.position);
            bool isHome = IsHome(region);
            Vector2Int rest = leader;
            for (int n = 0; n < FollowTrail.NeighborCount; n++)
            {
                Vector2Int cell = FollowTrail.NeighborOf(leader, n);
                if (IsFreeSideCell(region, cell, index, isHome))
                {
                    rest = cell;
                    break;
                }
            }

            ShowPet(index, region.CellToWorld(rest));
            _roles[index] = Role.Companion;
            _trail.Reset(leader, rest);
        }

        // 집의 친구가 앉을 수 있는 칸: 걸을 수 있고, 조각도 문도 없고, 다른 친구가 앉아 있지 않고, 문에서 걸어서 닿는다
        // (가구에 둘러싸인 빈 칸에는 앉지 않는다. 거기 앉으면 고양이가 다가가 먹이를 줄 수 없다). 집에서만 부른다
        // (조각의 장부는 집이 떠 있지 않아도 답하므로 다른 지역의 칸에 쓰면 안 된다).
        // 격자와 함께 조각의 장부를 본다: 집에 들어서는 순간에는 가구가 아직 격자에 칠해지지 않았을 수 있다.
        private bool IsFreeHomeCell(Region region, Vector2Int cell, int self)
        {
            if (!region.WalkGrid.IsWalkable(cell)
                || _decor.TryGetPieceAt(cell, out _)
                || region.TryGetPortalAt(cell, out _)
                || region.NoStayCells.Contains(cell))
            {
                return false;
            }

            int count = DrawnCount;
            for (int i = 0; i < count; i++)
            {
                if (i != self && _roles[i] == Role.Home && _cells[i] == cell)
                {
                    return false;
                }
            }

            // 맨 끝에 본다 (문에서부터 바닥을 한 번 훑는다).
            return _decor.IsReachable(cell);
        }

        // 후보 칸의 순서로 빈 첫 칸을 고른다. 후보가 전부 찼으면 격자의 순서로 앉지 않는 칸을 뺀 빈 첫 칸이다. 그래도 없으면 false.
        // 함께 다니는 것이 지금 선 칸도 피한다 (방금까지 거기 앉아 있다가 그 자리에서 따라오기 시작했을 수 있다). 이미 앉은 자리는 동반이 지나가도 그대로다.
        // 후보의 차례는 조작 손을 따른다 (M10g 고침. PetSettings.GetHomeSpot): 고를 때의 손만 본다. 이미 앉은 친구는 PaintAll 이 옮기지 않으므로
        // 집 안에서 손을 바꿔도 눈앞에서 옮겨 앉지 않고, 다음에 집에 들 때 새 차례로 앉는다. 자리는 저장하지 않는다.
        // 왼손의 차례는 처음 집에서만 쓴다 (PetSettings.HomeSpotsLeftWidth): 넓힌 집의 서쪽 아래는 버튼 밑이다.
        private bool TryPickHomeCell(Region region, int self, out Vector2Int cell)
        {
            int spotCount = _settings.HomeSpotCount;
            bool isLeftHanded = _device != null && _device.IsLeftHanded && region.WalkGrid.Width <= _settings.HomeSpotsLeftWidth;
            for (int i = 0; i < spotCount; i++)
            {
                Vector2Int spot = _settings.GetHomeSpot(i, isLeftHanded);
                if (IsFreeHomeCell(region, spot, self) && FindPetAt(region, spot, self) < 0)
                {
                    cell = spot;
                    return true;
                }
            }

            WalkGrid grid = region.WalkGrid;
            int cellCount = grid.CellCount;
            for (int i = 0; i < cellCount; i++)
            {
                Vector2Int candidate = grid.FromIndex(i);
                if (!_settings.IsHomeAvoidCell(candidate) && IsFreeHomeCell(region, candidate, self) && FindPetAt(region, candidate, self) < 0)
                {
                    cell = candidate;
                    return true;
                }
            }

            cell = default;
            return false;
        }

        // 곁에 설 수 있는 칸: 걸을 수 있고, 머물기 금지가 아니고, 문·다른 대상(주민)·다른 애완동물·조각이 없고, 칸 예약에서 남(주민)의 칸이 아니다.
        private bool IsFreeSideCell(Region region, Vector2Int cell, int self, bool isHome)
        {
            return region.WalkGrid.IsWalkable(cell)
                && !region.NoStayCells.Contains(cell)
                && !region.TryGetPortalAt(cell, out _)
                && !region.TryGetInteractableAt(cell, out _)
                && FindPetAt(region, cell, self) < 0
                && !IsTakenByOthers(cell)
                && !(isHome && _decor.TryGetPieceAt(cell, out _));
        }

        // 함께 다니는 것이 멈춘 고양이 곁에서 쉬어도 되는 칸: 머물기 금지가 아니고, 다른 동물과 남(주민)의 칸이 아니다.
        private bool IsGoodRest(Region region, Vector2Int cell, int self)
        {
            return !region.NoStayCells.Contains(cell)
                && FindPetAt(region, cell, self) < 0
                && !IsTakenByOthers(cell);
        }

        // 칸 예약에서 이 주인의 것도 플레이어도 아닌 누군가(주민)가 그 칸을 차지했으면 true. 애완동물끼리는 FindPetAt 이, 플레이어는 부르는 쪽이 따로 본다.
        // 이 주인의 예약은 프레임마다 다시 적으므로 같은 프레임에 옮긴 자리가 남아 있을 수 있어 보지 않는다.
        private bool IsTakenByOthers(Vector2Int cell)
        {
            return _occupants.Length > 0
                && _world.Occupancy.IsTakenByOthers(cell, _occupants[0], _occupants.Length, _world.PlayerOccupant);
        }

        // 고양이 옆의 이웃을 PlaceCompanion 과 같은 순서로 돌며 곁에 설 수 있는 첫 칸. 없으면 false.
        private bool TryPickRestCell(Region region, Vector2Int leader, int self, out Vector2Int rest)
        {
            bool isHome = IsHome(region);
            for (int n = 0; n < FollowTrail.NeighborCount; n++)
            {
                Vector2Int cell = FollowTrail.NeighborOf(leader, n);
                if (IsFreeSideCell(region, cell, self, isHome))
                {
                    rest = cell;
                    return true;
                }
            }

            rest = leader;
            return false;
        }

        // Wild·Home 하나: 고양이가 그 칸에 서 있거나 그 칸으로 가면 (지나가기만 하면 그대로) 빈 이웃 칸으로 비키고, 고양이가 떠났고 제자리가 비었으면 돌아온다.
        // 서는 칸으로 함께 다니는 것의 걸음으로 옮긴다.
        // hasPlayerClaim 이 거짓이면(고양이가 걷는 중이거나 막 멈췄다) 비키지 않는다. 제자리로 돌아갈 때는 고양이가 선 칸을 피한다.
        private void AdvanceStanding(
            Region region, int index, Vector2Int playerCell, bool hasPlayerClaim, Vector2Int playerClaim, float seconds)
        {
            Vector2Int stand = _standCells[index];
            Vector2Int home = _cells[index];
            if (hasPlayerClaim && stand == playerClaim)
            {
                bool isHome = _roles[index] == Role.Home;
                for (int n = 0; n < FollowTrail.NeighborCount; n++)
                {
                    Vector2Int side = FollowTrail.NeighborOf(stand, n);
                    if (side != playerClaim && side != playerCell && IsFreeSideCell(region, side, index, isHome))
                    {
                        _standCells[index] = side;
                        break;
                    }
                }
            }
            else if (stand != home
                && home != playerClaim
                && home != playerCell
                && FindPetAt(region, home, index) < 0
                && !IsTakenByOthers(home))
            {
                _standCells[index] = home;
            }

            // NaN 은 비교가 거짓이라 걸리지 않는다.
            if (seconds > 0f)
            {
                _pets[index].StepToward(
                    region.CellToWorld(_standCells[index]), _settings.FollowSpeed * _player.SpeedMultiplier * seconds);
            }
        }

        // 켜진 것마다 칸 예약에 적는다: 선 칸과 가는 칸 (Wild·Home 은 서는 칸, 함께 다니는 것은 쉴 칸). 꺼진 것은 지운다.
        private void WriteOccupancy(Region region)
        {
            CellOccupancy occupancy = _world.Occupancy;
            int count = DrawnCount;
            for (int i = 0; i < count; i++)
            {
                if (_roles[i] == Role.Hidden)
                {
                    occupancy.Remove(_occupants[i]);
                    continue;
                }

                Vector2Int at = region.WorldToCell(_pets[i].transform.position);
                Vector2Int to = _roles[i] == Role.Companion
                    ? (_trail.IsSet ? _trail.RestCell : at)
                    : _standCells[i];
                occupancy.Set(_occupants[i], at, to);
            }
        }

        // 그 칸에 선 것의 번호 (except 는 뺀다). 없으면 -1. 둘이 한 칸이면 함께 다니는 것이 아닌 쪽이 먼저다.
        private int FindPetAt(Region region, Vector2Int cell, int except)
        {
            int count = DrawnCount;
            for (int i = 0; i < count; i++)
            {
                if (i != except && (_roles[i] == Role.Wild || _roles[i] == Role.Home) && _standCells[i] == cell)
                {
                    return i;
                }
            }

            for (int i = 0; i < count; i++)
            {
                if (i != except
                    && _roles[i] == Role.Companion
                    && region.WorldToCell(_pets[i].transform.position) == cell)
                {
                    return i;
                }
            }

            return PetRoster.NoPet;
        }

        // 걸어서 들어올 때 이 이벤트는 지역 전환 도중에 온다. 옛 지역의 자리는 새 지역에서 뜻이 없으므로 전부 끄고 다시 놓는다.
        private void OnRegionEntered(RegionEntered message)
        {
            HideAll();
            ClearFedMarks();
            _trail.Clear();
            PaintAll();
            if (_world.CurrentRegion != null)
            {
                StartGreetings(_world.CurrentRegion);
            }
        }

        // 분마다 온다. 날짜가 같으면 첫 줄에서 돌아간다 (할당 없음). 날짜만 바뀌었으면 정산 없이 다시 그린다 (시무룩은 날짜의 함수다).
        private void OnClockChanged(ClockChanged message)
        {
            if (message.Day == _day)
            {
                return;
            }

            _day = message.Day;
            StopLeaving();
            ClearFedMarks();
            PaintAll();
        }

        // 날마다 한 번 온다 (잠, 강제 취침, 비운 날마다). 자기 장부와 그 날짜만 읽으므로 다른 구독자와의 순서에 기대지 않는다.
        private void OnDayStarted(DayStarted message)
        {
            _roster.StartDay(message.Day);
            _day = message.Day;
            StopLeaving();
            ClearFedMarks();
            PaintAll();
        }
    }
}
