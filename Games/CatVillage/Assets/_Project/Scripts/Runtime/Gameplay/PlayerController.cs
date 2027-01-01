using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 플레이어 고양이의 두 엄지 조작 (M10d). 월드를 누르는 입력은 없다: 걷기는 Move 액션, 일은 Act 액션 하나다.
    /// 걷기: Move 액션(화면 조이스틱·키보드 WASD·방향키·게임패드)이 0 이 아니면 그 방향(여덟 방향)으로 자유 이동한다 (격자 충돌은 GridBody).
    /// 조종 걸음이 포털 칸에 들어서면 도착으로 알리고, 민 채로 전환이 끝나면 새 지역에서 이어 걷는다.
    /// 바라보는 방향은 넷이고 히스테리시스로 붙든다 (그림은 좌우 뒤집기뿐). 낚시 중에는 ControlSettings.ReelSteerSeconds 넘게 밀어야 줄을 거두고 걷는다.
    /// 잠금(이 컴포넌트를 끄기)이 풀린 뒤에는 Move 가 한 번 0 으로 돌아와야 걷는다 (창이 닫힌 뒤 손가락을 다시 대야 걷는다).
    /// 이 컴포넌트를 끄면 입력이 잠기고 걷기와 누른 채 반복이 멈추고 드리운 줄이 거둬진다.
    /// 동작 버튼의 제안: 매 프레임 끝에 후보 칸(앞, 앞의 앞, 발밑, 이웃 일곱)마다 주인들에게 묻고(FactsAt, 한 곳) ActionPicker 가 할 일 하나(Offer)를 고른다.
    /// 대상 표시·버튼 그림·실행이 이 값 하나를 함께 쓴다. 종류가 바뀌면 버스에 ActionOfferChanged 를 낸다.
    /// Act 액션(화면 동작 버튼·스페이스)은 지난 프레임 끝에 보인 제안을 그 자리에서 한다 (걸어가지 않는다). 누른 프레임에 그 일이 이미 아니면 아무 일도 없다 (표시 = 실행).
    /// 멈추면 대상 (CompanionWait, M11b S15): 멈춰 서서 ControlSettings.CompanionOfferSeconds 동안 아무 제안이 없으면 이웃에 선 함께 다니는 애완동물이 맨 마지막 대상이 되고 고양이 쪽을 본다.
    /// 걷거나 다른 제안이 생기면 바로 내려간다. 버튼을 누르고 있는 동안은 올라오지 않는다.
    /// 앞 칸에 막는 것을 놓아 몸이 걸치면 몸을 선 칸 안으로 민다. 지역이 넓어지거나 공방이 서서 (ExpansionLevelRaised) 선 자리가 막혔을 때도 한 번 민다 (S18).
    /// 공방의 설비 (S18): 곁(가로·세로 이웃)의 설비는 다른 할 일이 없을 때 옅은 돌아서기 (Turn) 로 뜨고 그 누름은 돌아서기만 한다.
    /// 넣기로 시작한 누름을 쥐고 있으면 같은 설비에 ControlSettings.LoadRepeatSeconds 마다 하나씩 더 넣고, 꺼낸 누름은 넣기로 이어지지 않는다 (LoadPace).
    /// 돌아서기는 먹기처럼 걷는(조종) 동안에는 뜨지 않는다. 이어 넣기의 박자는 누른 프레임의 시간을 세지 않고, 긴 프레임은 잘라 흘린다.
    /// 씨앗 고르기 (PickSeed, M10f S1): 앞 칸이나 발밑이 갈린 빈 흙인데 심을 것을 들지 않았으면, 다른 할 일이 없고 멈춰 섰을 때 뜬다. 눌러도 심지 않고 씨앗을 들거나 가방을 펼치기만 한다.
    /// 반복되는 종류가 아니라, 쥔 채 걸어도 이어지지 않고 이어서 심지도 않는다 (다음 누름이 심기다).
    /// 버튼의 그림이 종류만으로 갈리지 않는 것 (애완동물의 하트가 먹이 주기·집에 두기·데려가기인가, 고를 씨앗이 무엇인가, 옅은 제안인가) 도 제안과 함께 알린다 (ActionOfferChanged).
    /// 누른 채 반복 (RepeatLock): 누른 순간 한 일이 반복되는 종류(밭일 넷, 줍기, 산출물 거두기)면 그 종류로 잠그고, 누르는 동안 새로 지나간 앞 칸·발밑 칸 가운데
    /// 같은 종류의 일이 되는 칸마다 한 번 한다. 걷기를 멈추지 않고 칸 사이에 쉬지 않는다 (지나간 칸은 프레임 사이도 이어 본다). 갈고 심기는 그 칸을 FarmTaskSeconds 뒤에 심는다.
    /// 반복하는 동안 제안(Offer)은 잠긴 종류의 지금 할 칸이고, 없으면 방금 한 칸이다. 일이 안 되면(가방 가득, 철 지난 씨앗) 반복을 그친다.
    /// 그림의 좌우는 바라보는 방향을 따른다 (서서 방향만 바꿔도, 시계가 멈춰 있어도). 위·아래를 보면 누른 방향의 가로 성분을 따른다.
    /// 앞 칸에 놓인 가구의 집기는 플레이어가 그쪽을 스스로 본 뒤에만 제안한다 (M10h S8): 씬이 막 떴거나 잠에서 깬 방향은 게임이 정한 것이라, 한 번 걷거나 돌아볼 때까지 그 가구는 대상이 아니다.
    /// </summary>
    [RequireComponent(typeof(CatMover))]
    public sealed class PlayerController : MonoBehaviour
    {
        // 동작 버튼의 후보 칸의 수: 앞, 앞의 앞, 발밑, 나머지 이웃 일곱.
        private const int MaxActionCells = 10;

        // 갈고 심기에서 심기를 기다리는 칸의 상한. 빠른 걸음(요리를 먹은 날 1.3 배, 5.2 칸/초) × FarmTaskSeconds(0.2 초) 보다 넉넉하다.
        private const int RepeatPlantCapacity = 8;

        // 칸 (x, y) 의 가운데는 격자 좌표로 (x + 0.5, y + 0.5) 다.
        private const float HalfCell = 0.5f;

        // 넣기의 박자가 한 프레임에 흘릴 수 있는 것은 이어 넣는 간격의 이만큼까지다. 프레임이 아무리 길어도 (씬 로드, 끊김)
        // 그 프레임 하나가 간격을 채워, 쥔 손이 보지 못한 사이에 하나가 더 들어가지 않는다.
        private const float MaxLoadFrameFraction = 0.5f;

        // 장치 설정이 바뀌어 액션이 다시 묶인 뒤 Move 가 0 으로 읽히는 동안 지난 값을 쓰는 프레임 수 (다시 묶인 액션이 컨트롤 값을 다시 읽기까지).
        private const int RebindGraceFrames = 2;

        [SerializeField] private WorldController _world;
        [SerializeField] private FarmController _farm;
        [SerializeField] private FishingController _fishing;
        [SerializeField] private ForageController _forage;
        [SerializeField] private CookingController _cooking;
        [SerializeField] private DecorController _decor;
        [SerializeField] private PetController _pets;
        [SerializeField] private EconomyController _economy;
        [SerializeField] private GuideController _guide;
        [SerializeField] private GameSettings _settings;
        [SerializeField] private InputActionReference _moveAction;
        [SerializeField] private InputActionReference _actAction;
        [SerializeField] private ControlSettings _controls;

        // 동작 버튼의 후보 칸들. 매 프레임 다시 채운다 (할당이 없다).
        private readonly ActionCell[] _actionCells = new ActionCell[MaxActionCells];

        // 누른 채 반복의 잠금과, 잠근 지역 (지역이 바뀌면 버린다).
        private readonly RepeatLock _repeat = new RepeatLock(RepeatPlantCapacity);
        private Region _repeatRegion;
        private int _repeatCount;

        // 멈춰 서서 할 일 없이 기다린 시간. 다 차면 곁의 동반이 맨 마지막 대상이 된다 (M11b S15).
        private readonly CompanionWait _companionWait = new CompanionWait();

        // 공방의 설비에 넣기의 박자: 누른 채 이어 넣기와, 꺼낸 뒤의 틈 (M11b S18).
        private readonly LoadPace _loadPace = new LoadPace();

        private CatMover _mover;
        private EventBus _bus;

        // 조종 걸음이 바라보는 방향 (넷 가운데 하나). 동작 버튼의 앞 칸이 이것으로 정해진다.
        private Vector2Int _facing = Vector2Int.right;

        // 지금 걷는 여덟 방향 (히스테리시스로 붙든다). 손을 떼면 0 이라 새로 민 방향은 그대로 가까운 쪽이다.
        private Vector2 _heading;

        // 동작 버튼이 눌렸다. 입력 콜백은 표시만 하고 Update 가 조종 걸음 앞에 한다 (지난 프레임에 보인 제안 그대로).
        private bool _actRequested;

        // 지금 보이는 동작 버튼의 제안과, 버스에 마지막으로 알린 것 (종류, 그 안의 갈래, 옅음, 쓸 아이템).
        private ActionOffer _offer;
        private ActionKind _shownKind;
        private ActionDetail _shownDetail;
        private bool _shownSoft;
        private string _shownItemId;

        // 마지막으로 실행한 제안과 실행한 횟수 (대상 표시의 한 번 튐과 시험이 본다).
        private ActionOffer _lastActed;
        private int _actCount;

        // 동작 버튼을 눌렀는데 아무 일도 하지 않은 횟수 (할 일이 없었거나 누른 프레임에 그 일이 아니었다).
        private int _refusedCount;

        // 켜진 뒤 Move 가 아직 0 으로 돌아오지 않았다. 잠금 전부터 민 손가락(키)은 떼었다 다시 대야 걷는다.
        private bool _waitsForMoveRelease;

        // 낚시 중에 조이스틱을 민 시간 (게임 초). 놓으면 0 이다.
        private float _reelSteerSeconds;

        // 마지막으로 읽은 Move 값과, 장치 설정 변경 뒤 그 값을 대신 쓸 남은 프레임 (M10d R2).
        private Vector2 _lastMove;
        private int _rebindGraceFrames;

        // 지금 바라보는 쪽을 플레이어가 골랐다 (스스로 걷거나 돌아봤다). 씬이 뜬 자리와 깨어난 자리의 방향은 게임이 정한 것이라 false 다 (M10h S8).
        // 그동안은 앞 칸에 놓인 가구를 집으라고 하지 않는다: 깨면 방을 보고, 배운 대로 놓은 깔개가 바로 그 앞 칸이라 아침마다 큰 버튼이 "집기" 였다.
        private bool _hasChosenFacing;

        /// <summary>바라보는 방향 (위·아래·왼쪽·오른쪽 가운데 하나의 단위 벡터). 조종이 바꾸고, 동작 버튼의 앞 칸이 이것으로 정해진다.</summary>
        public Vector2Int Facing => _facing;

        /// <summary>조종으로 걷는 중이면 true (벽에 막혀 제자리여도 미는 동안은 true). 멈춰 선 자리에서만 할 말이 본다.</summary>
        public bool IsSteering => _mover.IsSteering;

        /// <summary>동작 버튼의 지금 제안 (M10d). 지난 Update 끝에 고른 값이고, 대상 표시·버튼 그림이 이것을 보인다. 꺼져 있으면 None.</summary>
        public ActionOffer Offer => _offer;

        /// <summary>동작 버튼(Act)이 마지막으로 실행한 제안.</summary>
        public ActionOffer LastActed => _lastActed;

        /// <summary>동작 버튼(Act)이 제안을 실행한 횟수. 늘 때마다 한 번 실행했다.</summary>
        public int ActCount => _actCount;

        /// <summary>동작 버튼(Act 액션)을 눌렀는데 아무 일도 하지 않은 횟수 (빈 누름, 누른 프레임에 보인 일이 이미 아닌 것). 플레이어의 갸웃이 본다.</summary>
        public int RefusedCount => _refusedCount;

        /// <summary>누른 채 반복이 칸의 일을 한 횟수 (누른 순간의 첫 일은 ActCount, 갈고 심기의 심기 포함).</summary>
        public int RepeatCount => _repeatCount;

        /// <summary>누른 채 반복이 새 칸을 받는 중이면 true (동작 버튼을 누르고 있고 반복되는 일로 시작했다).</summary>
        public bool IsRepeating => _repeat.IsHeld;

        private void Awake()
        {
            _mover = GetComponent<CatMover>();
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _actAction.action.performed += OnActPerformed;
            _actAction.action.Enable();
            _moveAction.action.Enable();
            InputSystem.onDeviceChange += OnDeviceChange;
            _bus.Subscribe<ActionOfferRequested>(OnActionOfferRequested);
            _bus.Subscribe<ExpansionLevelRaised>(OnExpansionLevelRaised);
            _waitsForMoveRelease = true;
            _reelSteerSeconds = 0f;
            _heading = Vector2.zero;
            _companionWait.Restart();

            // 잠긴 동안 (넓히기 확인 창) 공방이 서거나 지역이 넓어졌으면 그 알림을 듣지 못했다. 조작이 돌아오는 그 자리에서 몸이 걸쳤는지 한 번 본다.
            SettleBody();
            _bus.Publish(new ControlsLockChanged(false));
        }

        private void Update()
        {
            // 동작은 걷기 전에 한다: 지난 프레임 끝에 보인 제안이 그 자리 그대로의 일이다.
            if (_actRequested)
            {
                _actRequested = false;
                if (!PressOffer())
                {
                    // 빈 누름이거나 보인 일이 이미 아니다. 엄지 밖에서 보이는 반응(갸웃)이 이 수를 본다.
                    _refusedCount++;
                }
            }

            Steer(ReadMove());

            // 걸은 뒤에 한다: 이번 프레임에 지나간 칸까지 본다.
            if (_repeat.IsBusy)
            {
                UpdateRepeat();
            }

            UpdateLoadPace();
            RefreshOffer();
            UpdateCompanionOffer();
        }

        private void OnDisable()
        {
            _actAction.action.performed -= OnActPerformed;
            _actAction.action.Disable();
            _moveAction.action.Disable();
            InputSystem.onDeviceChange -= OnDeviceChange;
            _lastMove = Vector2.zero;
            _rebindGraceFrames = 0;
            _actRequested = false;
            _repeat.Cancel();
            _repeatRegion = null;
            _loadPace.Cancel();
            _bus.Unsubscribe<ActionOfferRequested>(OnActionOfferRequested);
            _bus.Unsubscribe<ExpansionLevelRaised>(OnExpansionLevelRaised);

            // 잠긴 동안은 할 일이 없다. 버튼은 흐린 발바닥이 되고 대상 표시는 사라진다.
            _offer = ActionOffer.None;
            PublishOffer();
            _bus.Publish(new ControlsLockChanged(true));
            _mover.Stop();

            // 어떤 흐름이든 시작되면 이 컴포넌트가 꺼진다. 드리운 줄을 여기서 거둔다. 씬이 내려갈 때는 먼저 파괴됐을 수 있다.
            if (_fishing != null)
            {
                _fishing.Cancel();
            }
        }

        /// <summary>
        /// 동작 버튼 한 번과 같은 일을 지금 한다 (동기. 시계가 멈춰 있어도 된다): 지금 자리와 방향으로 제안을 다시 고르고(Offer) 그것을 그 자리에서 한다.
        /// 걸어가지 않는다. 이 컴포넌트가 꺼져 있거나 전환 중이거나 할 일이 없으면 false.
        /// </summary>
        public bool Act()
        {
            RefreshOffer();
            return PressOffer();
        }

        /// <summary>
        /// 지금 자리와 방향으로 제안을 다시 골라 돌려준다 (동기. 시계가 멈춰 있어도 된다). Update 가 매 프레임 끝에 하는 것과 같고, 하지는 않는다.
        /// 시험이 "이 자리에서 누르면 무엇을 하나"를 누르기 전에 볼 때 쓴다. 꺼져 있거나 전환 중이면 None.
        /// </summary>
        public ActionOffer PickOffer()
        {
            RefreshOffer();
            return _offer;
        }

        /// <summary>
        /// 조종 한 프레임: Update 가 Move 액션의 값으로 부르는 길과 같다. 0 이면 서고, 아니면 그 방향으로 이번 프레임만큼 걷는다.
        /// 꺼져 있거나 전환 중이면 아무 일도 없다. 켜진 뒤 한 번도 0 을 받지 않았으면 걷지 않는다. 할당이 없다.
        /// </summary>
        public void Steer(Vector2 input)
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            if (input.sqrMagnitude <= 0f)
            {
                _waitsForMoveRelease = false;
                _reelSteerSeconds = 0f;
                _heading = Vector2.zero;
                return;
            }

            if (_waitsForMoveRelease)
            {
                return;
            }

            SteerToward(input);
        }

        /// <summary>
        /// 걷지 않고 바라보는 방향만 facing(위·아래·왼쪽·오른쪽 가운데 하나)으로 정한다. 그림의 좌우는 가로면 그쪽을 보고, 위·아래면 그대로다.
        /// 꺼져 있거나 낚시 중이면(조종과 같이 방향을 붙든다) 아무 일도 없다. 시험이 자리를 세운 뒤 방향을 정할 때 쓴다.
        /// 스스로 돌아본 것으로 친다 (앞 칸의 가구를 집을 수 있다).
        /// </summary>
        public void Face(Vector2Int facing)
        {
            if (!isActiveAndEnabled || _fishing.IsActive || facing == Vector2Int.zero)
            {
                return;
            }

            _facing = facing;
            _hasChosenFacing = true;
            if (facing.x != 0)
            {
                _mover.FaceToward(transform.position + new Vector3(facing.x, 0f, 0f));
            }
        }

        /// <summary>
        /// 잠에서 깬 고양이가 facing 을 본다 (Face 와 같다). 다만 이 방향은 플레이어가 고른 것이 아니다:
        /// 스스로 걷거나 돌아볼 때까지 앞 칸에 놓인 가구의 집기를 제안하지 않는다 (놓기는 그대로다. M10h S8). 깨우는 쪽 (DayCycle) 만 부른다.
        /// </summary>
        public void FaceOnWaking(Vector2Int facing)
        {
            Face(facing);
            _hasChosenFacing = false;
        }

        // 동작 버튼 한 번: 보인 제안을 하고, 동반의 기다림에 그 누름을 알린다 (일을 한 자리에서 연달아 누르는 손이 동반에게 가지 않게).
        private bool PressOffer()
        {
            bool isCompanion = _offer.Slot == ActionSlot.Companion;
            bool isDone = ActOnOffer();
            _companionWait.NotePress(isDone && !isCompanion);
            return isDone;
        }

        // 보인 제안(_offer)을 그 자리에서 한다. 누른 프레임에 그 칸의 새 답으로도 같은 일일 때만 한다 (보인 것과 다른 일은 하지 않는다).
        private bool ActOnOffer()
        {
            if (!isActiveAndEnabled || !_offer.HasAction)
            {
                return false;
            }

            Region region = _world.CurrentRegion;
            if (region == null || _world.IsTransitioning)
            {
                return false;
            }

            ActionOffer offer = _offer;
            Vector2Int start = region.WorldToCell(transform.position);
            if (!IsStillOffered(region, start, offer))
            {
                return false;
            }

            Vector2Int cell = offer.Slot == ActionSlot.Self ? start : offer.Cell;
            _lastActed = offer;
            _actCount++;

            // 갈고 심기인지와 씨앗 수는 하기 전에 본다 (갈면 그 칸의 일이 바뀐다). 넣기가 실제로 들어갈지도 하기 전에 본다.
            bool heldSeed = _farm.HoldsSeed;
            int heldCount = _farm.SelectedCount;
            bool loads = offer.Kind == ActionKind.Load && offer.Target is StationProp station && station.CanLoad;
            bool executed = Execute(offer.Kind, cell, offer.Target);

            // 설비에서 꺼낸 누름은 넣기로 이어지지 않고, 넣은 누름을 쥐고 있으면 같은 설비에 이어 넣는다.
            if (offer.Kind == ActionKind.Collect)
            {
                _loadPace.NoteCollected(offer.Target);
            }
            else if (loads && IsActHeld())
            {
                _loadPace.BeginRepeat(offer.Target);
            }

            // 반복되는 일을 누른 채면 그 종류로 잠근다. 일이 됐는지는 그 칸이 아직 같은 일인지로 본다 (가방 가득·철 지난 씨앗이면 그대로다).
            if (executed && RepeatLock.IsRepeatable(offer.Kind) && IsActHeld()
                && !IsStillOffered(region, start, offer))
            {
                _repeat.Begin(
                    offer.Kind, cell, start + _facing, start, heldSeed, heldCount, Time.time, _settings.FarmTaskSeconds);
                _repeatRegion = region;
            }

            return executed;
        }

        // 누른 채 반복 한 프레임: 뗐으면 새 칸을 그만 받고, 때가 된 심기를 하고, 누르는 동안 지난 프레임부터 새로 지나간 발밑 칸·앞 칸을 지나간 순서로 한다. 할당이 없다.
        private void UpdateRepeat()
        {
            Region region = _world.CurrentRegion;
            if (region == null || region != _repeatRegion || _world.IsTransitioning)
            {
                _repeat.Cancel();
                return;
            }

            if (_repeat.IsHeld && !IsActHeld())
            {
                _repeat.Release();
            }

            while (_repeat.TryTakeDuePlant(Time.time, out Vector2Int plantCell))
            {
                // 그사이 든 것을 바꿨으면 심기가 아니다. 건너뛴다.
                if (_farm.GetAction(plantCell) != FarmAction.Plant)
                {
                    continue;
                }

                if (!_farm.UseAt(plantCell))
                {
                    _repeat.Cancel();
                    return;
                }

                _repeat.MarkPlanted(plantCell);
                _repeatCount++;
            }

            if (!_repeat.IsHeld)
            {
                return;
            }

            Vector2Int own = region.WorldToCell(transform.position);
            Vector2Int front = own + _facing;
            Vector2 body = region.WorldToGrid(transform.position);

            // 누른 채 첫 걸음을 뗀 순간(반복이 된 순간) 누를 때 섰던 칸도 잠긴 일이면 한다. 지나간 칸은 그 칸의 다음부터 이으므로 출발 칸은 따로 본다.
            // 짧은 누름(걷기 전에 뗀 것)은 여기 오지 않는다.
            if (_repeat.TryTakeStart(own, out Vector2Int startCell) && !SweepRepeat(region, own, body, startCell, startCell, ActionSlot.Own, true))
            {
                return;
            }

            if (SweepRepeat(region, own, body, _repeat.LastOwn, own, ActionSlot.Own)
                && SweepRepeat(region, own, body, _repeat.LastFront, front, ActionSlot.Front))
            {
                _repeat.Advance(front, own);
            }
        }

        // from 다음 칸부터 to 까지 곧은 줄로 지나간 칸마다 잠긴 일을 한다. 일이 안 되어 반복을 그쳤으면 false.
        // includeFrom 이면 from 칸부터 본다 (출발 칸 하나).
        private bool SweepRepeat(
            Region region, Vector2Int start, Vector2 body, Vector2Int from, Vector2Int to, ActionSlot slot, bool includeFrom = false)
        {
            int steps = RepeatLock.StepCount(from, to);
            for (int step = includeFrom ? 0 : 1; step <= steps; step++)
            {
                Vector2Int cell = RepeatLock.StepAlong(from, to, step);
                ActionCell answer = ReadActionCell(region, start, body, cell, slot);
                ActionKind kind = ActionPicker.KindOf(answer);
                if (!_repeat.Accepts(kind))
                {
                    continue;
                }

                if (!DoRepeatAt(kind, cell, answer.Target))
                {
                    _repeat.Cancel();
                    return false;
                }

                _repeat.MarkDone(cell, Time.time, _settings.FarmTaskSeconds);
                _repeatCount++;
            }

            return true;
        }

        // 넣기의 박자 한 프레임 (실제 시간): 꺼낸 뒤의 틈을 흘리고, 넣기로 시작한 누름을 쥐고 있으면 때가 될 때마다 같은 설비에 하나를 더 넣는다.
        // 지난 프레임에 보인 제안이 그 설비의 넣기 그대로일 때만 넣는다 (표시 = 실행). 재료가 떨어지면 안내 없이 그친다. 할당이 없다.
        private void UpdateLoadPace()
        {
            // 긴 프레임은 잘라 흘린다 (AutoSave, NoticeHud 와 같다).
            Interactable offered = _offer.Kind == ActionKind.Load ? _offer.Target : null;
            float seconds = Mathf.Min(Time.unscaledDeltaTime, _controls.LoadRepeatSeconds * MaxLoadFrameFraction);
            if (!_loadPace.Advance(IsActHeld(), offered, seconds, _controls.LoadRepeatSeconds, _controls.LoadAfterCollectSeconds))
            {
                return;
            }

            Region region = _world.CurrentRegion;
            if (region == null || _world.IsTransitioning || !(offered is StationProp station) || !station.CanLoad
                || !IsStillOffered(region, region.WorldToCell(transform.position), _offer))
            {
                _loadPace.StopRepeat();
                return;
            }

            station.Interact();
            _repeatCount++;
        }

        // 반복되는 일 하나를 그 자리에서 한다. 걷기를 멈추지 않는다. 일이 됐으면 true.
        private bool DoRepeatAt(ActionKind kind, Vector2Int cell, Interactable target)
        {
            switch (kind)
            {
                case ActionKind.Till:
                case ActionKind.Plant:
                case ActionKind.Water:
                case ActionKind.Harvest:
                    return _farm.UseAt(cell);
                case ActionKind.Forage:
                    return _forage.PickAt(cell);
                case ActionKind.Collect:
                    // 주우면 그 대상이 꺼지거나 (산출물) 더는 줍기가 아니다 (다 꺼낸 설비). 그대로면 가방에 들어가지 않은 것이다.
                    if (target == null)
                    {
                        return false;
                    }

                    target.Interact();
                    _loadPace.NoteCollected(target);
                    return !target.isActiveAndEnabled || target.ActionKind != ActionKind.Collect;
                default:
                    return false;
            }
        }

        // 반복하는 동안의 제안: 잠긴 일이 되는 앞 칸, 없으면 발밑 칸, 둘 다 없으면 방금 한 칸 (버튼 그림은 잠긴 종류 그대로다).
        private ActionOffer RepeatOffer(int front, int own)
        {
            if (TryRepeatOfferAt(front, out ActionOffer offer) || TryRepeatOfferAt(own, out offer))
            {
                return offer;
            }

            return new ActionOffer(_repeat.Kind, _repeat.LastDoneCell, ActionSlot.Front, null);
        }

        private bool TryRepeatOfferAt(int index, out ActionOffer offer)
        {
            ActionKind kind = ActionPicker.KindOf(_actionCells[index]);
            offer = _repeat.Accepts(kind)
                ? new ActionOffer(kind, _actionCells[index].Cell, _actionCells[index].Slot, _actionCells[index].Target)
                : ActionOffer.None;
            return offer.HasAction;
        }

        // 그 제안이 지금도 같은 일인가. 칸의 일은 그 칸을 같은 자리로 다시 물어 보고, 고양이 자신의 일은 낚시·든 요리를 본다.
        private bool IsStillOffered(Region region, Vector2Int start, in ActionOffer offer)
        {
            if (offer.Slot == ActionSlot.Self)
            {
                ActionFacts own = FactsAt(region, start, start, out Interactable _);
                return ActionPicker.IsStillSelf(offer, _fishing.IsActive, (own & ActionFacts.HoldsDish) != 0);
            }

            ActionCell fresh = ReadActionCell(region, start, region.WorldToGrid(transform.position), offer.Cell, offer.Slot);
            return ActionPicker.IsStillOffered(offer, fresh);
        }

        // 동작 버튼의 제안을 지금 자리·방향·든 것으로 다시 고른다. 후보 칸마다 주인들에게 묻는다 (FactsAt). 할당이 없다.
        private void RefreshOffer()
        {
            Region region = _world.CurrentRegion;
            if (!isActiveAndEnabled || region == null || _world.IsTransitioning)
            {
                _offer = ActionOffer.None;
                PublishOffer();
                return;
            }

            Vector2Int start = region.WorldToCell(transform.position);
            Vector2 body = region.WorldToGrid(transform.position);
            Vector2Int front = start + _facing;
            int count = 0;
            int frontIndex = count;
            _actionCells[count++] = ReadActionCell(region, start, body, front, ActionSlot.Front);
            _actionCells[count++] = ReadActionCell(region, start, body, front + _facing, ActionSlot.Ahead);
            int own = count;
            _actionCells[count++] = ReadActionCell(region, start, body, start, ActionSlot.Own);
            for (int dy = 1; dy >= -1; dy--)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    var cell = new Vector2Int(start.x + dx, start.y + dy);
                    if (cell != start && cell != front && count < MaxActionCells)
                    {
                        _actionCells[count++] = ReadActionCell(region, start, body, cell, ActionSlot.Neighbor);
                    }
                }
            }

            if (_repeat.IsHeld)
            {
                _offer = RepeatOffer(frontIndex, own);
                PublishOffer();
                return;
            }

            // 낚시와 든 요리는 칸과 무관하다. 발밑 칸의 답에 같이 들어 있다.
            // 걷는(조종) 동안은 먹기를 제안하지 않는다: 지나가며 누른 버튼이 요리를 먹지 않게 한다 (먹기는 멈춰 선 자리의 일이다, M10d R1).
            ActionFacts ownFacts = _actionCells[own].Facts;
            // 곁의 설비로 돌아서기와 씨앗 고르기도 같다: 설비 곁을 지나가며 누른 버튼이 걷던 몸을 돌려세우지 않고, 멈추는 순간 씨앗이 먹기로 바뀌지 않는다.
            bool isStanding = !_mover.IsSteering;
            bool offersEat = (ownFacts & ActionFacts.HoldsDish) != 0 && isStanding;
            _offer = ActionPicker.Pick(
                _actionCells, count, (ownFacts & ActionFacts.Fishing) != 0, _fishing.Phase == FishingPhase.Biting,
                offersEat, _offer, _controls.TargetStickCells, OffersCompanion(), isStanding);

            // 넣을 수확물이 없는 상자는 옅게 보인다. 누르면 전과 같이 묻거나 넣을 것이 없다고 한다.
            if (_offer.Kind == ActionKind.Ship && _economy.IsBoxIdle())
            {
                _offer = new ActionOffer(_offer.Kind, _offer.Cell, _offer.Slot, _offer.Target, true);
            }

            // 방금 꺼낸 설비의 넣기는 손을 떼고 틈이 지날 때까지 제안이 아니다 (보이지 않는 일은 하지 않는다).
            if (_offer.Kind == ActionKind.Load && _loadPace.Blocks(_offer.Target))
            {
                _offer = ActionOffer.None;
            }

            PublishOffer();
        }

        // 곁의 동반을 맨 마지막 대상으로 올려도 되는가: 다 기다렸고 걷지 않는다. 누르고 있는 동안에는 새로 올리지 않는다 (이미 올라온 것은 눌러도 그대로다).
        private bool OffersCompanion()
        {
            return _companionWait.IsReady && !_mover.IsMoving && (_offer.Slot == ActionSlot.Companion || !IsActHeld());
        }

        // 프레임마다 한 번, 제안을 고른 뒤: 동반의 기다림을 흘리고(다 차면 다음 프레임의 고르기가 올린다), 애완동물이 대상이면 그것이 고양이를 본다
        // (대상이 된 순간에는 한 번 고개를 든다. M11c S21). 할당이 없다.
        // RefreshOffer 에 두지 않는 까닭: 누르는 길(Act)과 시험(PickOffer)도 그것을 불러 시간이 두 번 흐른다.
        private void UpdateCompanionOffer()
        {
            bool isCompanion = _offer.Slot == ActionSlot.Companion;
            bool isStanding = !_mover.IsMoving && _world.CurrentRegion != null && !_world.IsTransitioning;
            _companionWait.Advance(
                isStanding, _offer.HasAction && !isCompanion, IsActHeld(), Time.deltaTime, _controls.CompanionOfferSeconds);
            if (_offer.Kind == ActionKind.Pet)
            {
                _pets.Attend(_offer.Cell, transform.position);
            }
            else
            {
                _pets.Unattend();
            }
        }

        // 후보 칸 하나의 답. 거리는 몸의 자리(격자 좌표)에서 칸 가운데까지다.
        private ActionCell ReadActionCell(Region region, Vector2Int start, Vector2 body, Vector2Int cell, ActionSlot slot)
        {
            ActionFacts facts = FactsAt(region, start, cell, out Interactable target);
            FarmAction farm = (facts & ActionFacts.Farm) != 0 ? _farm.GetAction(cell) : FarmAction.None;
            bool takes = (facts & ActionFacts.Decor) != 0 && _decor.TryGetPieceAt(cell, out _);
            ActionKind targetKind = target != null ? target.ActionKind : ActionKind.None;
            var center = new Vector2(cell.x + HalfCell, cell.y + HalfCell);
            Vector2Int offset = cell - start;
            int facingDot = offset.x * _facing.x + offset.y * _facing.y;
            bool onlyDiagonal = slot == ActionSlot.Neighbor && target != null && offset.x != 0 && offset.y != 0
                && !HasOpenSide(region.WalkGrid, cell);
            bool isBeside = Mathf.Abs(offset.x) + Mathf.Abs(offset.y) == 1;
            return new ActionCell(
                cell, slot, facts, farm, target, targetKind, takes, (center - body).sqrMagnitude, facingDot, onlyDiagonal, isBeside);
        }

        // 그 칸의 가로·세로 옆 가운데 걸을 수 있는 칸이 있는가 (대상에 마주 서는 자리가 있는가).
        private static bool HasOpenSide(WalkGrid grid, Vector2Int cell)
        {
            return grid.IsWalkable(new Vector2Int(cell.x, cell.y + 1)) || grid.IsWalkable(new Vector2Int(cell.x, cell.y - 1))
                || grid.IsWalkable(new Vector2Int(cell.x + 1, cell.y)) || grid.IsWalkable(new Vector2Int(cell.x - 1, cell.y));
        }

        // 버튼 그림이 바뀔 때만 버스에 알린다: 종류, 애완동물의 하트가 하는 일과 먹일 아이템, 고를 씨앗과 가방을 펼치는지, 들 낚싯대, 상자가 한 번 더 누르면 팔 것, 옅은 제안인가. 할당이 없다.
        private void PublishOffer()
        {
            string itemId = null;
            ActionDetail detail = ActionDetail.None;
            if (_offer.Kind == ActionKind.Pet)
            {
                detail = _pets.GetDetailAt(_offer.Cell, out itemId);
            }
            else if (_offer.Kind == ActionKind.PickSeed)
            {
                detail = _farm.GetPickSeedDetail(out itemId);
            }
            else if (_offer.Kind == ActionKind.HoldRod)
            {
                _fishing.FindRod(out itemId);
            }
            else if (_offer.Kind == ActionKind.Ship)
            {
                detail = _economy.GetShipDetail(out itemId);
            }

            bool isSoft = _offer.IsSoft;
            if (_offer.Kind == _shownKind && detail == _shownDetail && isSoft == _shownSoft
                && string.Equals(itemId, _shownItemId, System.StringComparison.Ordinal))
            {
                return;
            }

            _shownKind = _offer.Kind;
            _shownDetail = detail;
            _shownSoft = isSoft;
            _shownItemId = itemId;
            PublishShown();
        }

        private void PublishShown()
        {
            _bus.Publish(new ActionOfferChanged(_shownKind, _shownDetail, _shownSoft, _shownItemId));
        }

        // 버튼이 켜지면서 물었다. 지금 값을 다시 알린다.
        private void OnActionOfferRequested(ActionOfferRequested request)
        {
            PublishShown();
        }

        // 지역이 넓어졌거나 공방이 섰다 (넓히는 주인이 걷는 격자를 바꾼 뒤에 알린다). 선 자리가 막혔거나 몸이 새 벽에 걸쳤으면 한 번 민다.
        private void OnExpansionLevelRaised(ExpansionLevelRaised raised)
        {
            SettleBody();
        }

        // 칸 하나에 대해 주인들에게 묻는 한 곳. 동작 버튼의 후보 칸(ReadActionCell)과 누른 프레임의 다시 묻기가 함께 쓴다. 어느 일인지는 ActionPicker 가 정한다.
        // 꾸미기를 애완동물보다 먼저 묻는다 (ActionPicker 의 앞 칸 순서와 같다).
        private ActionFacts FactsAt(Region region, Vector2Int start, Vector2Int cell, out Interactable target)
        {
            ActionFacts facts = _fishing.IsActive ? ActionFacts.Fishing : ActionFacts.None;
            facts |= _farm.CanUseAt(cell) ? ActionFacts.Farm : ActionFacts.None;

            // 심을 씨앗이 있는지는 가방을 다 보므로, 고를 수 있는 두 칸에만 묻는다.
            bool isInReach = cell == start || cell == start + _facing;

            // 첫날 거두는 동안 남은 작물이 있던 칸에는 씨앗을 권하지 않는다 (M10f): 하나 거둔 앞 칸이 빈 흙이 되어, 목표 판은 거두라는데 버튼은 심으라고 했다.
            // 스스로 간 다른 흙에는 권하고, 씨앗을 스스로 든 사람은 어디든 심을 수 있다.
            facts |= isInReach && !_guide.IsHarvestSpot(cell) && _farm.CanPickSeedAt(cell) ? ActionFacts.SeedSpot : ActionFacts.None;
            facts |= _fishing.CanCastAt(cell) ? ActionFacts.Cast : ActionFacts.None;

            // 동반과 함께면 묻지 않는다: 물가에 멈춰 서면 곁의 동반이 대상이 되던 자리를 빼앗지 않는다 (낚싯대를 아는 사람이다).
            bool isAhead = cell == start + _facing || cell == start + _facing + _facing;
            facts |= isAhead && !_pets.IsFollowing && _fishing.CanHoldRodAt(cell) ? ActionFacts.RodSpot : ActionFacts.None;
            facts |= _forage.CanPickAt(cell) ? ActionFacts.Forage : ActionFacts.None;
            facts |= cell == start ? ActionFacts.OwnCell : ActionFacts.None;
            facts |= _cooking.CanEat() ? ActionFacts.HoldsDish : ActionFacts.None;
            bool hasTarget = region.TryGetInteractableAt(cell, out target);
            facts |= hasTarget ? ActionFacts.Interactable : ActionFacts.None;
            facts |= hasTarget && target is StationProp ? ActionFacts.Station : ActionFacts.None;
            facts |= hasTarget && target.IsSettled ? ActionFacts.Settled : ActionFacts.None;

            // 게임이 정한 방향의 앞 칸에 놓인 가구는 묻지 않는다 (깬 아침의 헛집기, M10h S8). 빈 칸에 놓기는 그대로 묻는다: 첫 아침의 "한 번 눌러 놓기" 다.
            // 가구의 일은 앞 칸에서만 고르므로 (ActionPicker) 앞 칸만 가리면 된다. 누른 프레임의 다시 묻기도 이 길이라 보인 것과 하는 것이 같다.
            bool isUnchosenPiece = !_hasChosenFacing && cell == start + _facing && _decor.TryGetPieceAt(cell, out _);
            facts |= !isUnchosenPiece && _decor.CanUseAt(cell) ? ActionFacts.Decor : ActionFacts.None;
            if (_pets.CanUseAt(cell))
            {
                facts |= ActionFacts.Pet;
                facts |= _pets.IsCompanionAt(cell) ? ActionFacts.Companion : ActionFacts.None;
            }

            return facts;
        }

        // 제안 하나를 그 자리에서 한다 (걷지 않는다). 무엇을 할지는 주인이 지금의 선택과 칸의 상태로 다시 판정한다.
        // 결과와 무관하게 한 것으로 친다 (가방이 가득 차 하지 못해도 그렇다). 대상이 없는 대상 일반만 false 다.
        private bool Execute(ActionKind kind, Vector2Int cell, Interactable target)
        {
            switch (kind)
            {
                case ActionKind.Reel:
                case ActionKind.ReelBite:
                    _fishing.Pull();
                    return true;

                case ActionKind.Till:
                case ActionKind.Plant:
                case ActionKind.Water:
                case ActionKind.Harvest:
                    _farm.UseAt(cell);
                    return true;

                case ActionKind.Cast:
                    _fishing.CastAt(cell);
                    return true;

                case ActionKind.Forage:
                    _forage.PickAt(cell);
                    return true;

                case ActionKind.Eat:
                    _cooking.EatSelected();
                    return true;

                case ActionKind.Place:
                case ActionKind.Take:
                    _decor.UseAt(cell);
                    SettleBody();
                    return true;

                case ActionKind.Pet:
                    _pets.UseAt(cell);
                    return true;

                case ActionKind.Turn:
                    // 곁의 설비 쪽으로 돌아서기만 한다 (아무것도 쓰지 않는다). 다음 프레임에 그 설비가 앞 칸이다.
                    Face(cell - _world.CurrentRegion.WorldToCell(transform.position));
                    return true;

                case ActionKind.PickSeed:
                    _farm.PickSeed();
                    return true;

                case ActionKind.HoldRod:
                    return _fishing.HoldRod();

                default:
                    // 그 밖의 종류(말걸기, 열기, 잠, 출하, 산출물…)는 대상 일반이다: 그 대상의 Interact.
                    return UseTargetInPlace(target);
            }
        }

        // 동작 버튼이 고른 대상을 걷지 않고 그 자리에서 실행한다. 대상이 없으면 false.
        private bool UseTargetInPlace(Interactable target)
        {
            if (target == null)
            {
                return false;
            }

            _fishing.Cancel();
            _mover.FaceToward(target.transform.position);
            target.TurnToward(transform.position);
            target.Interact();
            return true;
        }

        // 조종 걸음 한 프레임. 드리운 줄을 버리고(오래 밀었을 때), 격자 충돌을 푼 자리로 옮긴다. 포털 칸에 들어서면 도착으로 알린다. 할당이 없다.
        private void SteerToward(Vector2 input)
        {
            Region region = _world.CurrentRegion;
            if (region == null || _world.IsTransitioning)
            {
                return;
            }

            // 낚시 중에는 잠깐 민 것으로 줄을 거두지 않는다. 그동안은 서서 기다리고 방향도 그대로다.
            if (_fishing.IsActive)
            {
                _reelSteerSeconds += Time.deltaTime;
                if (_reelSteerSeconds <= _controls.ReelSteerSeconds)
                {
                    return;
                }

                _fishing.Cancel();
            }

            // 여덟 방향의 경계 근처에서 엄지가 떨려도 걷는 방향이 지그재그로 바뀌지 않게 지금 방향을 붙든다.
            _heading = SteerRules.NextEightWay(_heading, input, _controls.HeadingHysteresisDegrees);
            Vector2 direction = _heading;
            _facing = SteerRules.NextFacing(_facing, input, _controls.FacingHysteresisDegrees);

            // 벽에 막혀 제자리여도, 같은 쪽을 다시 밀어도 스스로 고른 방향이다.
            _hasChosenFacing = true;

            Vector3 position = transform.position;
            Vector2Int before = region.WorldToCell(position);
            Vector2 next = GridBody.Move(
                region.WalkGrid, region.WorldToGrid(position), direction * _mover.StepLength,
                _controls.BodyRadius, _controls.CornerSlip, _controls.LineAlign);
            // 그림의 좌우는 바라보는 방향을 따른다 (히스테리시스로 붙든 방향과 대각선 입력이 어긋나도 꺾쇠 쪽을 본다). 위·아래를 보면 누른 방향의 가로 성분.
            float headingX = _facing.x != 0 ? _facing.x : direction.x;
            _mover.Steer(region.GridToWorld(next, position.z), headingX);

            Vector2Int after = region.WorldToCell(transform.position);
            if (after != before && region.TryGetPortalAt(after, out RegionPortal _))
            {
                _mover.ArriveBySteering();
            }
        }

        private void OnActPerformed(InputAction.CallbackContext context)
        {
            _actRequested = true;
        }

        // OS 가 장치 설정이 바뀌었다고 알리면(키보드 ConfigurationChanged: 입력기 전환, 하드웨어 키보드 연결) Input System 이 그 장치를 쓰는 액션을 다시 묶으며
        // 진행 중인 단계를 Waiting 으로 되돌린다. 그동안 Move 는 스틱을 민 채여도 0 으로 읽혀 걸음이 한 프레임 선다 (실측). 몇 프레임 지난 값을 쓴다.
        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (change == InputDeviceChange.ConfigurationChanged)
            {
                _rebindGraceFrames = RebindGraceFrames;
            }
        }

        // Move 액션의 값. 장치 설정 변경 직후 다시 묶여 0 으로 읽히는 프레임은 지난 값을 쓴다. 할당이 없다.
        private Vector2 ReadMove()
        {
            InputAction move = _moveAction.action;
            Vector2 value = move.ReadValue<Vector2>();
            if (_rebindGraceFrames > 0)
            {
                _rebindGraceFrames--;
                if (value == Vector2.zero && move.phase == InputActionPhase.Waiting)
                {
                    return _lastMove;
                }
            }

            _lastMove = value;
            return value;
        }

        // 동작 버튼을 쥐고 있는지는 액션의 단계가 아니라 묶인 컨트롤의 값으로 본다 (M10d R2).
        // OS 가 장치 설정을 바꿨다고 알리면(키보드 ConfigurationChanged, 하드웨어 키보드 연결·입력기 전환) Input System 이 액션을 다시 묶으며
        // 진행 중인 단계를 Waiting 으로 되돌린다. 버튼은 그대로 눌려 있으므로 컨트롤 값으로 보면 누른 채 반복이 그치지 않는다. 할당이 없다.
        private bool IsActHeld()
        {
            ReadOnlyArray<InputControl> controls = _actAction.action.controls;
            for (int i = 0; i < controls.Count; i++)
            {
                if (controls[i].IsPressed())
                {
                    return true;
                }
            }

            return false;
        }

        // 몸 곁 칸에 막는 것이 막 놓였으면 몸을 선 칸 안으로 민다. 조종하는 몸은 칸 가운데에 서지 않으므로 걸친 채 남을 수 있다.
        private void SettleBody()
        {
            Region region = _world.CurrentRegion;
            if (region == null)
            {
                return;
            }

            Vector3 position = transform.position;
            Vector2 body = region.WorldToGrid(position);
            Vector2 settled = GridBody.PushOut(region.WalkGrid, body, _controls.BodyRadius);
            if (settled != body)
            {
                _mover.Teleport(region.GridToWorld(settled, position.z));
            }
        }
    }
}
