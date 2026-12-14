using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 화면 탭을 받아 플레이어 고양이를 움직인다. 탭한 칸에 지금 고른 것으로 할 밭일이 있으면 닿는 곳에서는 그 자리에서 하고,
    /// 아니면 닿는 칸까지만 걸어가서 한다. 밭일이 없으면 그 칸까지 걸어가고, 그 칸에 상호작용 대상이 있으면 옆까지 걸어가서 실행한다.
    /// 낚시 중의 탭은 걷지 않고 줄을 당긴다. 낚싯대를 고르고 물 칸을 탭하면 닿는 곳에서는 그 자리에서, 아니면 물가까지 걸어가서 드리운다.
    /// 채집 자리에 난 것이 있는 칸을 탭하면 무엇을 골랐든 닿는 곳에서는 그 자리에서, 아니면 닿는 칸까지 걸어가서 줍는다.
    /// 요리를 고르고 자기 칸을 탭하면 걷지 않고 먹는다.
    /// 집에서 가구를 고르고 빈 바닥을 탭하면 닿는 곳에서는 그 자리에서, 아니면 닿는 칸까지 걸어가서 놓는다. 놓인 것을 탭하면 거둔다.
    /// 애완동물이 선 칸을 탭하면 닿는 곳에서는 그 자리에서, 아니면 닿는 칸까지 걸어가서 먹이를 주거나 쓰다듬는다.
    /// 창을 여는 대상(Interactable.OpensOnTap)은 탭한 그 프레임에 열고, 고양이는 창 뒤에서 대상 옆 칸까지 걸어가 대상을 본다. 몸으로 하는 대상은 걸어가서 한다.
    /// 이 컴포넌트를 끄면 입력이 잠기고 걷던 것이 멈추고 드리운 줄이 거둬진다. 다만 PrepareLock 으로 미리 알린 잠금은 창을 여는 대상 옆으로 걷던 길을 끝까지 간다.
    /// 탭은 손가락마다 받는다. 한 손가락이 화면에 닿아 있어도 다른 손가락이 새로 닿으면 탭이고,
    /// 한 프레임에 여럿이 닿으면 닿은 순서대로 전부 처리한다.
    /// 누르고 걷기: 탭은 닿는 순간 위와 같이 처리하고, 마지막으로 월드를 누른 손가락 하나를 계속 본다. 그 손가락이 머물거나(평소의 이동일 때만)
    /// 끌리면 그때부터 고양이가 손가락이 가리키는 칸 쪽으로 계속 걷고, 걸어가서 하려던 일은 버린다. 떼면 지금 향하는 칸에서 멈춘다.
    /// 뗀다고 탭이 되지 않는다. UI 를 누른 손가락, 낚시 중의 누름, 입력이 잠기거나 지역이 바뀐 뒤의 손가락은 걷게 하지 않는다.
    /// 밭 끌기: 밭일이 있는 칸에서 시작한 누름은 끌어도 걷지 않고, 첫 칸과 같은 동작이 되는 칸을 손가락이 지나간 순서로 예약한다(FarmDragQueue).
    /// 고양이는 예약을 차례로 닿는 곳에서는 그 자리에서, 아니면 닿는 칸까지 걸어가서 한다. 떼도 끝까지 하고, 받아들인 새 탭·누르고 걷기·잠금·지역 전환·가방 가득이면 버린다.
    /// 예약이 남은 동안 고양이 자신을 누르면 예약을 비우고 선다. 씨앗을 든 채 맨흙을 끌면 칸마다 갈고 바로 심는다. 끄는 동안 카메라는 멈춘다.
    /// 두 엄지 조작 (M10d, 탭 길과 함께 있다): Move 액션(화면 조이스틱·키보드 WASD·방향키·게임패드)이 0 이 아니면 그 방향(여덟 방향)으로 자유 이동한다 (격자 충돌은 GridBody).
    /// 걷던 탭 길과 기다리던 일은 버린다. 조종 걸음이 포털 칸에 들어서면 길의 끝과 같은 도착으로 알리고, 민 채로 전환이 끝나면 새 지역에서 이어 걷는다.
    /// 바라보는 방향은 넷이고 히스테리시스로 붙든다 (그림은 좌우 뒤집기뿐). 낚시 중에는 ControlSettings.ReelSteerSeconds 넘게 밀어야 줄을 거두고 걷는다.
    /// 잠금(이 컴포넌트를 끄기)이 풀린 뒤에는 Move 가 한 번 0 으로 돌아와야 걷는다 (창이 닫힌 뒤 손가락을 다시 대야 걷는다).
    /// 동작 버튼의 제안 (M10d S2): 매 프레임 끝에 후보 칸(앞, 앞의 앞, 발밑, 이웃 일곱)마다 주인들에게 묻고(FactsAt, 탭의 갈래와 같은 한 곳) ActionPicker 가 할 일 하나(Offer)를 고른다.
    /// 대상 표시·버튼 그림·실행이 이 값 하나를 함께 쓴다. 종류가 바뀌면 버스에 ActionOfferChanged 를 낸다.
    /// Act 액션(화면 동작 버튼·스페이스)은 지난 프레임 끝에 보인 제안을 그 자리에서 한다 (걸어가지 않는다). 누른 프레임에 그 일이 이미 아니면 아무 일도 없다 (표시 = 실행).
    /// 앞 칸에 막는 것을 놓아 몸이 걸치면 몸을 선 칸 안으로 민다.
    /// 누른 채 반복 (M10d S3, RepeatLock): 누른 순간 한 일이 반복되는 종류(밭일 넷, 줍기, 산출물 거두기)면 그 종류로 잠그고, 누르는 동안 새로 지나간 앞 칸·발밑 칸 가운데
    /// 같은 종류의 일이 되는 칸마다 한 번 한다. 걷기를 멈추지 않고 칸 사이에 쉬지 않는다 (지나간 칸은 프레임 사이도 이어 본다). 갈고 심기는 그 칸을 FarmTaskSeconds 뒤에 심는다.
    /// 반복하는 동안 제안(Offer)은 잠긴 종류의 지금 할 칸이고, 없으면 방금 한 칸이다. 일이 안 되면(가방 가득, 철 지난 씨앗) 반복을 그친다.
    /// 그림의 좌우는 바라보는 방향을 따른다 (서서 방향만 바꿔도, 시계가 멈춰 있어도). 위·아래를 보면 누른 방향의 가로 성분을 따른다.
    /// </summary>
    [RequireComponent(typeof(CatMover))]
    public sealed class PlayerController : MonoBehaviour
    {
        // 상호작용 대상이나 밭 칸에 닿았다고 보는 거리 (칸, 대각선 포함). 길을 자르는 거리와 같다.
        private const int InteractRange = TapPathPlanner.InteractRange;

        // 물 칸에 낚싯대가 닿는 거리 (칸, 대각선 포함). 물은 막힌 칸이라 물가에서 던진다.
        private const int CastRange = 2;

        // 고양이가 경유지 위에 있다고 보는 거리의 제곱 (월드 단위).
        private const float AtPointSqrDistance = 0.000001f;

        // 동작 버튼의 후보 칸의 수: 앞, 앞의 앞, 발밑, 나머지 이웃 일곱.
        private const int MaxActionCells = 10;

        // 갈고 심기에서 심기를 기다리는 칸의 상한. 빠른 걸음(1.5 배, 6 칸/초) × FarmTaskSeconds(0.2 초) 보다 넉넉하다.
        private const int RepeatPlantCapacity = 8;

        // 칸 (x, y) 의 가운데는 격자 좌표로 (x + 0.5, y + 0.5) 다.
        private const float HalfCell = 0.5f;

        // 한 프레임에 기억해 두는 탭의 수. 터치스크린이 함께 다루는 손가락의 수와 같다. 넘치는 탭은 버린다.
        private const int MaxPendingTaps = 10;

        [SerializeField] private WorldController _world;
        [SerializeField] private Camera _camera;
        [SerializeField] private InputActionReference _tapAction;
        [SerializeField] private FarmController _farm;
        [SerializeField] private FishingController _fishing;
        [SerializeField] private ForageController _forage;
        [SerializeField] private CookingController _cooking;
        [SerializeField] private DecorController _decor;
        [SerializeField] private PetController _pets;
        [SerializeField] private GameSettings _settings;
        [SerializeField] private FarmQueueMarks _farmMarks;
        [SerializeField] private InputActionReference _moveAction;
        [SerializeField] private InputActionReference _actAction;
        [SerializeField] private ControlSettings _controls;

        private readonly GridPathfinder _pathfinder = new GridPathfinder();
        private readonly List<Vector2Int> _cellPath = new List<Vector2Int>();

        // 걷는 중의 탭이 두 시작 칸의 길을 견줄 때 쓰는 둘째 버퍼.
        private readonly List<Vector2Int> _sparePath = new List<Vector2Int>();
        private readonly List<Vector3> _worldPath = new List<Vector3>();
        private readonly List<RaycastResult> _uiHits = new List<RaycastResult>();

        // 이번 프레임에 닿은 탭들의 화면 좌표. 입력 콜백이 쌓고 Update 가 닿은 순서대로 처리한다.
        private readonly Vector2[] _pendingTaps = new Vector2[MaxPendingTaps];

        // 탭마다 그 손가락(이나 버튼)의 눌림과 좌표 컨트롤. 누르고 걷기가 그 손가락을 계속 읽는다. 처리한 뒤에는 참조를 비운다.
        private readonly ButtonControl[] _pendingButtons = new ButtonControl[MaxPendingTaps];
        private readonly Vector2Control[] _pendingPositions = new Vector2Control[MaxPendingTaps];

        private readonly PressHoldTracker _press = new PressHoldTracker();

        // 동작 버튼의 후보 칸들. 매 프레임 다시 채운다 (할당이 없다).
        private readonly ActionCell[] _actionCells = new ActionCell[MaxActionCells];

        // 누른 채 반복의 잠금과, 잠근 지역 (지역이 바뀌면 버린다).
        private readonly RepeatLock _repeat = new RepeatLock(RepeatPlantCapacity);
        private Region _repeatRegion;
        private int _repeatCount;

        private CatMover _mover;
        private EventBus _bus;
        private Interactable _pendingInteractable;
        private PointerEventData _uiPointer;
        private int _pendingTapCount;

        // 걸어가서 할 일(밭일, 낚싯대 드리우기, 줍기, 집의 꾸미기, 애완동물). 종류와 칸과, 요청했을 때의 지역 인스턴스를 기억한다. 무엇을 할지는 도착한 순간의 선택으로 정한다.
        private PendingUse _pendingUse;
        private Vector2Int _pendingUseCell;
        private Region _pendingUseRegion;

        // 누르고 걷기가 보는 손가락. 누른 지역이 바뀌면 그만둔다. 손가락이 가리킨 마지막 칸이 바뀔 때만 길을 다시 찾는다.
        private ButtonControl _holdButton;
        private Vector2Control _holdPosition;
        private Region _holdRegion;
        private Vector2Int _holdFingerCell;
        private bool _hasHoldFingerCell;

        // 지금 걷는 길의 마지막 칸과 그 지역. 목적지와 할 일이 같은 탭은 길을 다시 놓지 않는다.
        private Vector2Int _walkGoal;
        private Region _walkRegion;

        // 지금 걷는 길이 창을 연 대상 옆으로 가는 길이면 true. 그 길은 포털에서 끝나지 않는다. 새 길이 놓이면 false 가 된다.
        private bool _isWalkingToOpen;

        // 다음 잠금(이 컴포넌트를 끄기)이 창을 여는 흐름이라 위의 길을 남긴다. 끌 때 한 번 쓰고 지운다.
        private bool _lockKeepsWalkToOpen;

        // 밭 끌기의 예약. 첫 탭은 그 칸의 일을 직접 하고, 끌린 칸은 여기에 쌓인다. 예약을 받은 지역이 바뀌면 버린다.
        private FarmDragQueue _farmQueue;
        private Region _farmQueueRegion;

        // 마지막 탭이 밭일이었으면 그 칸과 그 탭 직전의 동작, 그리고 그때 든 수. 누름이 밭 끌기가 될지 이것으로 정한다.
        private FarmAction _lastTapFarmAction;
        private Vector2Int _lastTapFarmCell;
        private int _lastTapHeldCount;

        // 따라가는 손가락이 밭 끌기다. 끌어도 걷지 않고 칸을 예약한다.
        private bool _isFarmDrag;

        // 밭 끌기의 손가락이 지난 프레임에 있던 화면 좌표. 손가락이 움직인 프레임에만 칸을 더한다 (카메라만 움직이면 더하지 않는다).
        private Vector2 _farmDragScreen;

        // 예약한 다음 일을 시작해도 되는 게임 시각. 한 칸씩 일하는 장면이 보이게 쉰다.
        private float _farmNextTaskTime;

        // 발자국에 마지막으로 그린 예약의 판.
        private int _shownFarmQueueVersion;

        // 마지막 밭일 탭 때 든 것이 씨앗이었으면 true. 그 탭이 맨흙을 갈았고 누름이 끌기가 되면 칸마다 심기까지 한다.
        private bool _lastTapHeldSeed;

        // 이 밭 끌기가 끌기가 되면 갈고 심기로 바뀐다 (씨앗을 든 채 맨흙에서 시작). 끌기가 된 순간 _farmDragPlants 가 된다.
        private bool _farmDragCanPlant;

        // 지금 예약이 갈고 심기다: 맨흙은 갈고, 그 칸이 심을 수 있게 되면 한 박자 쉬고 심는다. 받아들인 새 탭과 새 누름이 끈다.
        private bool _farmDragPlants;

        // 카메라의 따라가기. 밭 끌기 동안 멈춘다 (손가락 밑의 흙이 흘러가지 않게). 없으면 멈추지 않는다.
        private CameraFollow _cameraFollow;

        // 마지막 RequestUseAt 이 닿는 자리에서 한 일이 아무것도 바꾸지 못했으면 true (밭일만 결과를 본다).
        private bool _lastUseFailed;

        // 마지막 탭이 평소의 이동이 아니라 할 일(밭일, 낚시, 줍기, 먹기, 꾸미기, 애완동물, 대상)이었으면 true. 그런 누름은 끌어야만 걷기가 된다.
        private bool _lastTapActed;

        // 조종 걸음이 바라보는 방향 (넷 가운데 하나). 동작 버튼의 앞 칸이 이것으로 정해진다.
        private Vector2Int _facing = Vector2Int.right;

        // 동작 버튼이 눌렸다. 입력 콜백은 표시만 하고 Update 가 조종 걸음 앞에 한다 (지난 프레임에 보인 제안 그대로).
        private bool _actRequested;

        // 지금 보이는 동작 버튼의 제안과, 버스에 마지막으로 알린 종류.
        private ActionOffer _offer;
        private ActionKind _shownKind;

        // 마지막으로 실행한 제안과 실행한 횟수 (대상 표시의 한 번 튐과 시험이 본다).
        private ActionOffer _lastActed;
        private int _actCount;

        // 켜진 뒤 Move 가 아직 0 으로 돌아오지 않았다. 잠금 전부터 민 손가락(키)은 떼었다 다시 대야 걷는다.
        private bool _waitsForMoveRelease;

        // 낚시 중에 조이스틱을 민 시간 (게임 초). 놓으면 0 이다.
        private float _reelSteerSeconds;

        // 걸어가서 할 일의 종류. None 이면 기다리는 일이 없다.
        private enum PendingUse
        {
            None,
            Farm,
            Cast,
            Forage,
            Decor,
            Pet,
        }

        /// <summary>바라보는 방향 (위·아래·왼쪽·오른쪽 가운데 하나의 단위 벡터). 조종이 바꾸고, 동작 버튼의 앞 칸이 이것으로 정해진다.</summary>
        public Vector2Int Facing => _facing;

        /// <summary>동작 버튼의 지금 제안 (M10d). 지난 Update 끝에 고른 값이고, 대상 표시·버튼 그림이 이것을 보인다. 꺼져 있으면 None.</summary>
        public ActionOffer Offer => _offer;

        /// <summary>동작 버튼(Act)이 마지막으로 실행한 제안.</summary>
        public ActionOffer LastActed => _lastActed;

        /// <summary>동작 버튼(Act)이 제안을 실행한 횟수. 늘 때마다 한 번 실행했다.</summary>
        public int ActCount => _actCount;

        /// <summary>누른 채 반복이 칸의 일을 한 횟수 (누른 순간의 첫 일은 ActCount, 갈고 심기의 심기 포함).</summary>
        public int RepeatCount => _repeatCount;

        /// <summary>누른 채 반복이 새 칸을 받는 중이면 true (동작 버튼을 누르고 있고 반복되는 일로 시작했다).</summary>
        public bool IsRepeating => _repeat.IsHeld;

        private void Awake()
        {
            _mover = GetComponent<CatMover>();
            _bus = Services.Get<EventBus>();
            _farmQueue = new FarmDragQueue(_settings.FarmDragMaxCells);
        }

        private void Start()
        {
            _camera.TryGetComponent(out _cameraFollow);
        }

        private void OnEnable()
        {
            _mover.Arrived += OnMoverArrived;
            _tapAction.action.performed += OnTapPerformed;
            _tapAction.action.Enable();
            _actAction.action.performed += OnActPerformed;
            _actAction.action.Enable();
            _moveAction.action.Enable();
            _bus.Subscribe<ActionOfferRequested>(OnActionOfferRequested);
            _waitsForMoveRelease = true;
            _reelSteerSeconds = 0f;
        }

        private void Update()
        {
            if (_pendingTapCount > 0)
            {
                ProcessPendingTaps();
            }

            // 동작은 걷기 전에 한다: 지난 프레임 끝에 보인 제안이 그 자리 그대로의 일이다.
            if (_actRequested)
            {
                _actRequested = false;
                ActOnOffer();
            }

            Steer(_moveAction.action.ReadValue<Vector2>());

            // 걸은 뒤에 한다: 이번 프레임에 지나간 칸까지 본다.
            if (_repeat.IsBusy)
            {
                UpdateRepeat();
            }

            if (_press.IsTracking)
            {
                UpdateHold();
            }

            if (_farmQueue.PendingCount > 0)
            {
                UpdateFarmQueue();
            }

            if (_farmQueue.Version != _shownFarmQueueVersion)
            {
                _shownFarmQueueVersion = _farmQueue.Version;
                ShowFarmMarks();
            }

            RefreshOffer();
        }

        private void OnDisable()
        {
            _mover.Arrived -= OnMoverArrived;
            _tapAction.action.performed -= OnTapPerformed;
            _tapAction.action.Disable();
            _actAction.action.performed -= OnActPerformed;
            _actAction.action.Disable();
            _moveAction.action.Disable();
            _actRequested = false;
            _repeat.Cancel();
            _repeatRegion = null;
            _bus.Unsubscribe<ActionOfferRequested>(OnActionOfferRequested);

            // 잠긴 동안은 할 일이 없다. 버튼은 흐린 발바닥이 되고 대상 표시는 사라진다.
            _offer = ActionOffer.None;
            PublishOffer();
            ClearPendingTaps();
            EndPress();
            _pendingInteractable = null;
            ClearPendingUse();

            // 잠금(창, 잠, 그동안)은 밭의 예약을 버린다. 발자국도 지금 지운다 (꺼진 동안은 Update 가 돌지 않는다).
            _farmQueue.Clear();
            _shownFarmQueueVersion = _farmQueue.Version;
            ShowFarmMarks();

            // 창을 여는 흐름은 입력만 잠근다. 대상 옆으로 걷던 길(포털에서 끝나지 않는다)은 창 뒤에서 끝까지 가고, 끝에서 대상을 본다(CatMover).
            // 그 밖의 잠금(잠, 그동안, 설정, 다른 길을 걷던 중의 창)은 지금처럼 걷기를 멈춘다.
            bool keepsWalk = _lockKeepsWalkToOpen && _isWalkingToOpen;
            _lockKeepsWalkToOpen = false;
            if (!keepsWalk)
            {
                _isWalkingToOpen = false;
                _mover.Stop();
            }

            // 어떤 흐름이든 시작되면 이 컴포넌트가 꺼진다. 드리운 줄을 여기서 거둔다. 씬이 내려갈 때는 먼저 파괴됐을 수 있다.
            if (_fishing != null)
            {
                _fishing.Cancel();
            }
        }

        /// <summary>
        /// 곧 이 컴포넌트를 꺼서 입력을 잠그는 쪽(DayCycle 한 곳)이 부른다. keepsWalkToOpen 이 true 면 그 잠금은 창을 여는 대상 옆으로 걷던 길을 남긴다.
        /// 그 길이 아니면 언제나 지금처럼 멈춘다. 끌 때 한 번 쓰고 지운다.
        /// </summary>
        public void PrepareLock(bool keepsWalkToOpen)
        {
            _lockKeepsWalkToOpen = keepsWalkToOpen;
        }

        /// <summary>
        /// 화면 탭 한 번을 처리한다. 탭한 칸은 그 점에 보이는 대상의 칸이다 (Region.PickTapCell: 그림이 칸보다 큰 대상의 머리 쪽도 그 대상). 그 칸에 지금 고른 것으로 할 일이 있으면, 닿는 곳에서는 그 자리에서 하고 아니면 닿는 칸까지 걸어가서 한다.
        /// 할 일이 없으면 RequestMoveTo 와 같다. 이 컴포넌트가 꺼져 있거나 지역 전환 중이거나 갈 길이 없으면 false 를 돌려주고 아무것도 바꾸지 않는다.
        /// </summary>
        public bool RequestTapAt(Vector3 worldPosition)
        {
            if (!isActiveAndEnabled)
            {
                return false;
            }

            // 아래의 평소의 이동만 false 로 바꾼다.
            _lastTapActed = true;
            _lastTapFarmAction = FarmAction.None;

            // 받아들인 탭만 밭의 예약을 버린다 (AcceptTap). 거절될 탭(전환 중, 갈 길 없음)은 남은 예약을 그대로 둔다.
            // 밭일이 있는 칸이면 이 탭의 누름이 새 끌기를 시작한다 (BeginPress).
            Region region = _world.CurrentRegion;
            if (region == null || _world.IsTransitioning)
            {
                return false;
            }

            // 탭한 칸은 그 점의 칸이 아니라 그 점에 보이는 것의 칸이다: 좌판의 차양, 주민의 머리처럼 그림이 뒤 칸까지 솟은 곳도 그 대상이다 (M10c R3).
            Vector2Int tapped = region.PickTapCell(worldPosition);
            Vector2Int start = region.WorldToCell(transform.position);
            return RouteAt(region, start, tapped, worldPosition);
        }

        /// <summary>
        /// 동작 버튼 한 번과 같은 일을 지금 한다 (동기. 시계가 멈춰 있어도 된다): 지금 자리와 방향으로 제안을 다시 고르고(Offer) 그것을 그 자리에서 한다.
        /// 걸어가지 않는다. 이 컴포넌트가 꺼져 있거나 전환 중이거나 할 일이 없으면 false.
        /// </summary>
        public bool Act()
        {
            RefreshOffer();
            return ActOnOffer();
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

            // 갈고 심기인지와 씨앗 수는 하기 전에 본다 (갈면 그 칸의 일이 바뀐다).
            bool heldSeed = _farm.HoldsSeed;
            int heldCount = _farm.SelectedCount;
            bool executed = Execute(ActionPicker.ToIntent(offer.Kind), region, start, cell, offer.Target, region.CellToWorld(cell), false);

            // 반복되는 일을 누른 채면 그 종류로 잠근다. 일이 됐는지는 그 칸이 아직 같은 일인지로 본다 (가방 가득·철 지난 씨앗이면 그대로다).
            if (executed && RepeatLock.IsRepeatable(offer.Kind) && _actAction.action.IsPressed()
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

            if (_repeat.IsHeld && !_actAction.action.IsPressed())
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
            if (SweepRepeat(region, own, body, _repeat.LastOwn, own, ActionSlot.Own)
                && SweepRepeat(region, own, body, _repeat.LastFront, front, ActionSlot.Front))
            {
                _repeat.Advance(front, own);
            }
        }

        // from 다음 칸부터 to 까지 곧은 줄로 지나간 칸마다 잠긴 일을 한다. 일이 안 되어 반복을 그쳤으면 false.
        private bool SweepRepeat(Region region, Vector2Int start, Vector2 body, Vector2Int from, Vector2Int to, ActionSlot slot)
        {
            int steps = RepeatLock.StepCount(from, to);
            for (int step = 1; step <= steps; step++)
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
                    // 주우면 그 대상이 꺼진다. 켜진 채면 가방에 들어가지 않은 것이다.
                    if (target == null)
                    {
                        return false;
                    }

                    target.Interact();
                    return !target.isActiveAndEnabled;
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
                TapFacts own = FactsAt(region, start, start, out Interactable _);
                return ActionPicker.IsStillSelf(offer, _fishing.IsActive, (own & TapFacts.HoldsDish) != 0);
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
            TapFacts ownFacts = _actionCells[own].Facts;
            _offer = ActionPicker.Pick(
                _actionCells, count, (ownFacts & TapFacts.Fishing) != 0, _fishing.Phase == FishingPhase.Biting,
                (ownFacts & TapFacts.HoldsDish) != 0, _offer, _controls.TargetStickCells);
            PublishOffer();
        }

        // 후보 칸 하나의 답. 거리는 몸의 자리(격자 좌표)에서 칸 가운데까지다.
        private ActionCell ReadActionCell(Region region, Vector2Int start, Vector2 body, Vector2Int cell, ActionSlot slot)
        {
            TapFacts facts = FactsAt(region, start, cell, out Interactable target);
            FarmAction farm = (facts & TapFacts.Farm) != 0 ? _farm.GetAction(cell) : FarmAction.None;
            bool takes = (facts & TapFacts.Decor) != 0 && _decor.TryGetPieceAt(cell, out _);
            ActionKind targetKind = target != null ? target.ActionKind : ActionKind.None;
            var center = new Vector2(cell.x + HalfCell, cell.y + HalfCell);
            Vector2Int offset = cell - start;
            int facingDot = offset.x * _facing.x + offset.y * _facing.y;
            bool onlyDiagonal = slot == ActionSlot.Neighbor && target != null && offset.x != 0 && offset.y != 0
                && !HasOpenSide(region.WalkGrid, cell);
            return new ActionCell(
                cell, slot, facts, farm, target, targetKind, takes, (center - body).sqrMagnitude, facingDot, onlyDiagonal);
        }

        // 그 칸의 가로·세로 옆 가운데 걸을 수 있는 칸이 있는가 (대상에 마주 서는 자리가 있는가).
        private static bool HasOpenSide(WalkGrid grid, Vector2Int cell)
        {
            return grid.IsWalkable(new Vector2Int(cell.x, cell.y + 1)) || grid.IsWalkable(new Vector2Int(cell.x, cell.y - 1))
                || grid.IsWalkable(new Vector2Int(cell.x + 1, cell.y)) || grid.IsWalkable(new Vector2Int(cell.x - 1, cell.y));
        }

        // 버튼 그림이 바뀔 때만 버스에 알린다.
        private void PublishOffer()
        {
            if (_offer.Kind == _shownKind)
            {
                return;
            }

            _shownKind = _offer.Kind;
            _bus.Publish(new ActionOfferChanged(_shownKind));
        }

        // 버튼이 켜지면서 물었다. 지금 값을 다시 알린다.
        private void OnActionOfferRequested(ActionOfferRequested request)
        {
            _bus.Publish(new ActionOfferChanged(_shownKind));
        }

        // 칸 하나에 대해 주인들에게 묻는 한 곳. 탭의 갈래(RouteAt)와 동작 버튼의 후보 칸(ReadActionCell)이 함께 쓴다. 어느 갈래인지는 TapRouter·ActionPicker 가 정한다.
        private TapFacts FactsAt(Region region, Vector2Int start, Vector2Int tapped, out Interactable target)
        {
            TapFacts facts = _fishing.IsActive ? TapFacts.Fishing : TapFacts.None;
            facts |= _farm.CanUseAt(tapped) ? TapFacts.Farm : TapFacts.None;
            facts |= _fishing.CanCastAt(tapped) ? TapFacts.Cast : TapFacts.None;
            facts |= _forage.CanPickAt(tapped) ? TapFacts.Forage : TapFacts.None;
            facts |= tapped == start ? TapFacts.OwnCell : TapFacts.None;
            facts |= _cooking.CanEat() ? TapFacts.HoldsDish : TapFacts.None;
            bool hasTarget = region.TryGetInteractableAt(tapped, out target);
            facts |= hasTarget ? TapFacts.Interactable : TapFacts.None;
            facts |= hasTarget && target.OpensOnTap ? TapFacts.OpensOnTap : TapFacts.None;
            facts |= _decor.CanUseAt(tapped) ? TapFacts.Decor : TapFacts.None;
            facts |= _pets.CanUseAt(tapped) ? TapFacts.Pet : TapFacts.None;
            facts |= _farmQueue.IsActive ? TapFacts.FarmQueued : TapFacts.None;
            return facts;
        }

        // 탭의 갈래 한 곳: 탭한 칸에 대해 묻고(FactsAt) TapRouter 가 정한 갈래를 한다.
        private bool RouteAt(Region region, Vector2Int start, Vector2Int tapped, Vector3 worldPosition)
        {
            TapFacts facts = FactsAt(region, start, tapped, out Interactable target);
            return Execute(TapRouter.Route(facts), region, start, tapped, target, worldPosition, true);
        }

        // 갈래 하나를 한다. tapped 칸에 할 일이 있으면 닿는 곳에서는 그 자리에서, 아니면(walks 일 때만) 걸어가서 한다.
        // walks 가 false 면(동작 버튼) 걷지 않는다: 대상은 그 자리에서 실행하고, 할 일이 없는 칸은 아무 일도 없다.
        private bool Execute(
            TapIntent intent, Region region, Vector2Int start, Vector2Int tapped, Interactable target, Vector3 worldPosition, bool walks)
        {
            // 여기서는 갈래마다 한다.
            switch (intent)
            {
                case TapIntent.Pull:
                    // 낚시 중의 탭은 어디를 누르든 당기기다. 걷지 않고 밭일도 하지 않는다.
                    _fishing.Pull();
                    return AcceptTap(true);

                case TapIntent.CancelFarm:
                    // 예약이 남은 동안 고양이 자신을 눌렀다. 예약을 비우고(AcceptTap) 향하던 칸에 선다. 먹기·자기 칸의 밭일보다 먼저다.
                    StopForAction(region);
                    return AcceptTap(true);

                case TapIntent.Farm:
                {
                    // 하기 전의 동작과 든 수다. 닿는 칸이면 아래에서 바로 하므로 그 칸의 상태가 바뀐다.
                    FarmAction action = _farm.GetAction(tapped);
                    int heldCount = _farm.SelectedCount;
                    bool heldSeed = _farm.HoldsSeed;
                    bool accepted = RequestUseAt(region, start, tapped, PendingUse.Farm);

                    // 바로 한 일이 안 됐으면(가방 가득, 계절이 아닌 씨앗) 끌어도 예약하지 않는다.
                    if (accepted && !_lastUseFailed)
                    {
                        _lastTapFarmAction = action;
                        _lastTapFarmCell = tapped;
                        _lastTapHeldCount = heldCount;
                        _lastTapHeldSeed = heldSeed;
                    }

                    // 닿는 칸의 일을 방금 했다. 끌린 다음 칸은 한 박자 쉬고 한다.
                    _farmNextTaskTime = Time.time + _settings.FarmTaskSeconds;

                    return AcceptTap(accepted);
                }

                case TapIntent.Cast:
                    return AcceptTap(RequestUseAt(region, start, tapped, PendingUse.Cast));

                case TapIntent.Forage:
                    return AcceptTap(RequestUseAt(region, start, tapped, PendingUse.Forage));

                case TapIntent.Eat:
                    // 받아들인 탭이므로 걷던 길과 기다리던 것을 지운다. 결과와 무관하게 탭은 받아들여진 것이다 (오늘 이미 먹었어도 그렇다).
                    StopForAction(region);
                    _cooking.EatSelected();
                    return AcceptTap(true);

                case TapIntent.Decor:
                    return AcceptTap(RequestUseAt(region, start, tapped, PendingUse.Decor));

                case TapIntent.Pet:
                    return AcceptTap(RequestUseAt(region, start, tapped, PendingUse.Pet));

                case TapIntent.Open:
                    if (!walks)
                    {
                        return AcceptTap(UseTargetInPlace(region, target));
                    }

                    OpenOnTap(region, tapped, target);
                    return AcceptTap(true);

                default:
                {
                    if (!walks)
                    {
                        return AcceptTap(UseTargetInPlace(region, target));
                    }

                    // 할 일이 없는 칸은 평소의 이동이다 (침대와 포털 포함). 흙 위로도 그냥 걸어간다.
                    // 대상(침대, 주민, 가게)으로 걸어가는 것은 할 일이다. 누른 채 머물러도 걷기로 바꾸지 않는다.
                    // 그림 위의 탭이면 그 대상의 칸으로 간다 (몸으로 하는 대상: 출하 상자, 동물의 그림이 뒤 칸까지 솟은 곳).
                    if (tapped != region.WorldToCell(worldPosition))
                    {
                        worldPosition = region.CellToWorld(tapped);
                    }

                    bool moved = RequestMoveTo(worldPosition);
                    _lastTapActed = moved && _pendingInteractable != null;
                    return AcceptTap(moved);
                }
            }
        }

        // 동작 버튼이 고른 대상을 걷지 않고 그 자리에서 실행한다. 대상이 없으면 false.
        private bool UseTargetInPlace(Region region, Interactable target)
        {
            if (target == null)
            {
                return false;
            }

            StopForAction(region);
            _fishing.Cancel();
            Vector3 targetPosition = target.transform.position;
            _mover.FaceToward(targetPosition);
            target.TurnToward(transform.position);
            target.Interact();
            return true;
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
                return;
            }

            if (_waitsForMoveRelease)
            {
                return;
            }

            SteerToward(input);
        }

        // 조종 걸음 한 프레임. 걷던 탭 길과 기다리던 일, 드리운 줄을 버리고, 격자 충돌을 푼 자리로 옮긴다. 포털 칸에 들어서면 도착으로 알린다. 할당이 없다.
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

            Vector2 direction = SteerRules.ToEightWay(input);
            _facing = SteerRules.NextFacing(_facing, input, _controls.FacingHysteresisDegrees);

            if (_mover.TryGetSegment(out Vector3 _, out Vector3 _) || _pendingUse != PendingUse.None || _pendingInteractable != null)
            {
                _pendingInteractable = null;
                ClearPendingUse();
                _farmQueue.Clear();
                ForgetWalkGoal();
            }

            // 누르고 걷기와 밭 끌기의 손가락은 조종이 이긴다 (끌기가 멈춘 카메라도 이것으로 다시 따라간다).
            if (_press.IsTracking)
            {
                EndPress();
            }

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

        /// <summary>
        /// 월드 좌표가 가리키는 칸까지 걸어가게 한다. 막힌 칸이면 가장 가까운 걸을 수 있는 칸으로 간다.
        /// 그 칸에 상호작용 대상이 있으면 도착한 뒤 실행한다. 그 칸이 걸을 수 있는 칸이고 대상(주민)이 서 있으면 닿는 칸까지만 간다.
        /// 밭일은 하지 않는다. 갈 수 있는 길이 없거나 이 컴포넌트가 꺼져 있으면
        /// false 를 돌려주고 아무것도 바꾸지 않는다 (걷던 길과 기다리던 상호작용, 기다리던 밭일이 그대로다).
        /// </summary>
        public bool RequestMoveTo(Vector3 worldPosition)
        {
            if (!isActiveAndEnabled)
            {
                return false;
            }

            Region region = _world.CurrentRegion;
            if (region == null || _world.IsTransitioning)
            {
                return false;
            }

            Vector2Int tapped = region.WorldToCell(worldPosition);
            region.TryGetInteractableAt(tapped, out Interactable interactable);
            TapPathGoal goal = interactable != null ? TapPathGoal.WalkToTarget : TapPathGoal.Walk;
            if (!TryPlanPath(region, tapped, goal, out Vector2Int start))
            {
                return false;
            }

            // 같은 곳을 연달아 탭했다. 길을 다시 놓지 않는다.
            if (IsCurrentWalk(region, start, PendingUse.None, default, interactable))
            {
                return true;
            }

            // 받아들인 요청만 걷던 길과 기다리던 것을 바꾼다. 대상이 없는 칸이면 기다리던 상호작용이 지워지고, 기다리던 밭일은 언제나 지워진다.
            // 드리운 줄도 받아들인 요청만 거둔다.
            WalkAlongCellPath(region, start);
            _pendingInteractable = interactable;
            ClearPendingUse();
            _farmQueue.Clear();
            _fishing.Cancel();
            return true;
        }

        // 탭의 결과를 그대로 돌려준다. 받아들인 탭이면 밭의 예약과 갈고 심기를 버린다 (새 탭이 새 일을 정했다).
        private bool AcceptTap(bool accepted)
        {
            if (accepted)
            {
                _farmQueue.Clear();
                _farmDragPlants = false;
            }

            return accepted;
        }

        // 그 일이 닿는 거리 (칸). 낚싯대만 물가에서 두 칸 닿는다.
        private static int ReachOf(PendingUse use)
        {
            return use == PendingUse.Cast ? CastRange : InteractRange;
        }

        // 그 일을 하러 갈 때의 길 모양.
        private static TapPathGoal GoalOf(PendingUse use)
        {
            switch (use)
            {
                case PendingUse.Cast:
                    return TapPathGoal.Shore;
                case PendingUse.Decor:
                case PendingUse.Pet:
                    return TapPathGoal.Beside;
                default:
                    return TapPathGoal.Onto;
            }
        }

        // 할 일(밭일, 드리우기, 줍기, 꾸미기, 애완동물)이 있는 칸을 탭했다. 닿으면 이 호출 안에서 하고, 아니면 그 일의 길 모양대로 걸어가서 한다.
        // 길이 없으면 아무것도 바꾸지 않는다 (걷던 길과 기다리던 것이 그대로다).
        private bool RequestUseAt(Region region, Vector2Int start, Vector2Int tapped, PendingUse use)
        {
            _lastUseFailed = false;
            if (TapPathPlanner.InReach(start, tapped, ReachOf(use)))
            {
                // 이미 닿는다. 걷지 않고 이 호출 안에서 한다. 받아들인 탭이므로 걷던 길과 기다리던 것을 지운다.
                // 가구는 그 칸을 막는다. 고양이가 향하던 칸에 놓이면 그 위에 서서 갇히므로 그 칸으로는 가지 않는다.
                StopForAction(region, use == PendingUse.Decor, tapped);

                // 결과와 무관하게 탭은 받아들여진 것이다 (가방이 가득 차 하지 못해도 그렇다).
                _lastUseFailed = !UseInReach(use, tapped);
                return true;
            }

            if (!TryPlanPath(region, tapped, GoalOf(use), out Vector2Int from))
            {
                return false;
            }

            // 같은 일을 하러 이미 그리로 가는 중이다. 길을 다시 놓지 않는다.
            if (IsCurrentWalk(region, from, use, tapped, null))
            {
                return true;
            }

            // 받아들인 탭만 걷던 길과 기다리던 것을 바꾼다.
            WalkAlongCellPath(region, from);
            _pendingInteractable = null;
            _pendingUse = use;
            _pendingUseCell = tapped;
            _pendingUseRegion = region;
            return true;
        }

        // 창을 여는 대상을 탭했다. 먼저 대상 옆 칸으로 걷기 시작하고, 그다음 이 호출 안에서 Interact 를 부른다 (흐름이 입력을 잠근다).
        // 잠금이 이 길만 남긴다. 길 끝이 포털이면 창 뒤에서 지역이 바뀌므로 그 길은 쓰지 않고 그 자리 일처럼 선다(StopForAction).
        // 갈 길이 없거나 이미 닿으면 몸만 돌린다. 결과와 무관하게 탭은 받아들여진 것이다 (흐름이 요청을 버려도 그렇다).
        private void OpenOnTap(Region region, Vector2Int tapped, Interactable target)
        {
            if (TryPlanPath(region, tapped, TapPathGoal.WalkToTarget, out Vector2Int from) && !EndsOnPortal(region, from))
            {
                WalkAlongCellPath(region, from);
                _pendingInteractable = null;
                ClearPendingUse();
            }
            else
            {
                StopForAction(region);
            }

            // StopForAction 이 남긴 걸음(향하던 칸, 떠난 칸)도 포털이 아니다.
            _isWalkingToOpen = _mover.IsMoving;
            _fishing.Cancel();

            Vector3 targetPosition = target.transform.position;
            _mover.FaceOnArrival(targetPosition);
            target.TurnToward(transform.position);
            target.Interact();
        }

        // 막 찾은 길(_cellPath)의 끝 칸이 포털이면 true. 길이 비었으면 시작 칸이 끝이다 (걷는 중에는 향하던 문 칸일 수 있다).
        private bool EndsOnPortal(Region region, Vector2Int start)
        {
            Vector2Int end = _cellPath.Count > 0 ? _cellPath[_cellPath.Count - 1] : start;
            return region.TryGetPortalAt(end, out RegionPortal _);
        }

        // 그 자리에서 하는 일 앞에서 걷던 것과 기다리던 것을 지운다. 칸 사이에 서지 않고 향하던 칸까지 가서 선다 (누르고 걷기를 뗄 때와 같다).
        // 향하던 칸이 포털이면 도착이 지역 전환을 일으키므로 떠난 칸으로 돌아가 선다. 둘 다 포털이면 그 자리에 선다.
        private void StopForAction(Region region)
        {
            StopForAction(region, false, default);
        }

        // 위와 같고, hasKeepClear 면 keepClear 칸(곧 막힐 칸: 가구를 놓는 칸)도 포털처럼 서지 않는 칸으로 본다.
        private void StopForAction(Region region, bool hasKeepClear, Vector2Int keepClear)
        {
            _pendingInteractable = null;
            ClearPendingUse();
            if (!_mover.TryGetSegment(out Vector3 fromPoint, out Vector3 toPoint))
            {
                return;
            }

            // 이미 향하던 점 위다 (길을 막 받았다). 기다리지 않고 바로 선다. 시계가 멈춘 동안에는 남은 0 거리도 걷지 못한다.
            if ((toPoint - transform.position).sqrMagnitude <= AtPointSqrDistance)
            {
                _mover.Stop();
                return;
            }

            Vector2Int heading = region.WorldToCell(toPoint);
            if (!IsNoStopCell(region, heading, hasKeepClear, keepClear))
            {
                // 길을 향하던 칸에서 잘랐다. 기억한 목적지는 더 이상 이 걸음의 끝이 아니다 (같은 곳을 다시 탭하면 다시 간다).
                _mover.StopAtNextWaypoint();
                ForgetWalkGoal();
                return;
            }

            Vector2Int departed = region.WorldToCell(fromPoint);
            if (departed == heading || IsNoStopCell(region, departed, hasKeepClear, keepClear))
            {
                _mover.Stop();
                return;
            }

            _cellPath.Clear();
            WalkAlongCellPath(region, departed);
        }

        // 그 자리 일 앞에서 서면 안 되는 칸: 포털(도착이 지역 전환), 곧 막힐 칸.
        private static bool IsNoStopCell(Region region, Vector2Int cell, bool hasKeepClear, Vector2Int keepClear)
        {
            return region.TryGetPortalAt(cell, out RegionPortal _) || (hasKeepClear && cell == keepClear);
        }

        // 길을 중간에서 잘랐다. IsCurrentWalk 가 옛 목적지로 같은 탭을 삼키지 않게 기억을 지운다.
        private void ForgetWalkGoal()
        {
            _walkRegion = null;
        }

        // 새 길을 _cellPath 에 담고 시작 칸을 고른다. 서 있으면 선 칸에서, 걷는 중이면 지금 선분의 두 끝 칸 가운데 길이 짧은 쪽에서 시작한다.
        // 지금 칸의 중심으로 되돌아가지 않으므로 연달아 탭해도 고양이가 앞뒤로 떨지 않는다. 누르고 걷기(WalkToward)도 향하는 칸에서 잇는다.
        private bool TryPlanPath(Region region, Vector2Int tapped, TapPathGoal goal, out Vector2Int start)
        {
            Vector2Int heading;
            Vector2Int departed;
            if (_mover.TryGetSegment(out Vector3 fromPoint, out Vector3 toPoint))
            {
                heading = region.WorldToCell(toPoint);
                departed = region.WorldToCell(fromPoint);
            }
            else
            {
                heading = region.WorldToCell(transform.position);
                departed = heading;
            }

            return TapPathPlanner.TryPlan(
                region.WalkGrid, _pathfinder, heading, departed, tapped, goal, _cellPath, _sparePath, out start);
        }

        // 막 찾은 길(_cellPath)이 지금 걷는 길과 목적지·할 일이 같으면 true. 서 있으면 false 다 (제자리 탭은 다시 한다).
        private bool IsCurrentWalk(Region region, Vector2Int start, PendingUse use, Vector2Int useCell, Interactable target)
        {
            Vector2Int goal = _cellPath.Count > 0 ? _cellPath[_cellPath.Count - 1] : start;
            return _mover.IsMoving
                   && region == _walkRegion
                   && goal == _walkGoal
                   && use == _pendingUse
                   && target == _pendingInteractable
                   && (use == PendingUse.None || useCell == _pendingUseCell);
        }

        // 닿는 자리에서 그 일을 주인에게 시킨다. 걸어가 도착한 자리의 일은 OnMoverArrived 가 시킨다.
        // 무엇을 할지는 주인이 지금의 선택과 칸의 상태로 다시 판정한다. 할 일이 없으면 아무 일도 없다.
        // 밭일만 결과를 돌려준다 (밭이 바뀌지 않았으면 false). 나머지는 언제나 true 다.
        private bool UseInReach(PendingUse use, Vector2Int cell)
        {
            switch (use)
            {
                case PendingUse.Farm:
                    return _farm.UseAt(cell);
                case PendingUse.Cast:
                    _fishing.CastAt(cell);
                    break;
                case PendingUse.Forage:
                    _forage.PickAt(cell);
                    break;
                case PendingUse.Decor:
                    _decor.UseAt(cell);
                    SettleBody();
                    break;
                case PendingUse.Pet:
                    _pets.UseAt(cell);
                    break;
            }

            return true;
        }

        // 몸 곁 칸에 막는 것이 막 놓였으면 몸을 선 칸 안으로 민다. 조종하는 몸은 칸 가운데에 서지 않으므로 걸친 채 남을 수 있다.
        // 길을 걷는 중이면(탭 길) 칸 가운데를 지나므로 그대로 둔다.
        private void SettleBody()
        {
            Region region = _world.CurrentRegion;
            if (region == null || _mover.TryGetSegment(out Vector3 _, out Vector3 _))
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

        // _cellPath 의 칸들을 따라 걷기 시작한다. 버퍼를 재사용하므로 할당이 없다.
        private void WalkAlongCellPath(Region region, Vector2Int start)
        {
            // start 는 선 칸이거나 걷던 선분의 한 끝이다. 칸 중심을 거쳐야 장애물 모서리를 스치지 않는다.
            _worldPath.Clear();
            _worldPath.Add(region.CellToWorld(start));
            for (int i = 0; i < _cellPath.Count; i++)
            {
                _worldPath.Add(region.CellToWorld(_cellPath[i]));
            }

            _mover.SetPath(_worldPath);
            _isWalkingToOpen = false;
            _walkGoal = _cellPath.Count > 0 ? _cellPath[_cellPath.Count - 1] : start;
            _walkRegion = region;
        }

        // 이번 프레임에 쌓인 탭을 닿은 순서대로 처리한다. 월드를 누른 마지막 손가락을 누르고 걷기가 이어 본다.
        private void ProcessPendingTaps()
        {
            // 입력 콜백 안에서 밭과 길을 바꾸지 않는다. 좌표만 쌓아 두고 여기서 닿은 순서대로 처리한다.
            int count = _pendingTapCount;
            _pendingTapCount = 0;
            for (int i = 0; i < count; i++)
            {
                Vector2 screenPosition = _pendingTaps[i];
                ButtonControl button = _pendingButtons[i];
                Vector2Control position = _pendingPositions[i];
                _pendingButtons[i] = null;
                _pendingPositions[i] = null;

                // UI 를 누른 손가락은 월드의 탭이 아니다. 같은 프레임의 다른 손가락은 그대로 처리한다.
                // 걷던 손가락도 그대로 둔다 (걸으면서 핫바를 고를 수 있다).
                if (IsOverUi(screenPosition))
                {
                    continue;
                }

                // 낚시 중의 누름은 당기기다. 그 손가락으로는 걷지 않는다.
                bool wasFishing = _fishing.IsActive;
                RequestTapAt(ScreenToWorld(screenPosition));
                BeginPress(button, position, screenPosition, !wasFishing);
            }
        }

        private void ClearPendingTaps()
        {
            _pendingTapCount = 0;
            for (int i = 0; i < MaxPendingTaps; i++)
            {
                _pendingButtons[i] = null;
                _pendingPositions[i] = null;
            }
        }

        // 월드를 누른 손가락을 따라가기 시작한다. 앞의 손가락은 잊는다 (새 탭이 이미 길을 바꿨다).
        // 탭으로 입력이 잠겼거나(흐름이 시작됨), 이미 뗐거나, 지역 전환 중이면 따라가지 않는다.
        private void BeginPress(ButtonControl button, Vector2Control position, Vector2 screenPosition, bool canHold)
        {
            Region region = _world.CurrentRegion;
            if (!canHold || button == null || position == null || !button.isPressed
                || !isActiveAndEnabled || region == null || _world.IsTransitioning)
            {
                EndPress();
                return;
            }

            _press.Begin(screenPosition, Time.unscaledTime, !_lastTapActed);
            _holdButton = button;
            _holdPosition = position;
            _holdRegion = region;
            _hasHoldFingerCell = false;

            // 밭일이 있는 칸에서 시작한 누름은 밭 끌기다. 첫 칸의 동작으로 고정한다. 심기는 든 씨앗 수(첫 칸 포함)까지만 예약한다.
            // 씨앗을 든 채 맨흙에서 시작했으면 끌기가 되는 순간 갈고 심기가 된다. 그것도 씨앗 수까지다.
            _isFarmDrag = _lastTapFarmAction != FarmAction.None;
            _farmDragPlants = false;
            _farmDragCanPlant = _isFarmDrag && _lastTapFarmAction == FarmAction.Till && _lastTapHeldSeed;
            if (_isFarmDrag)
            {
                bool usesSeeds = _lastTapFarmAction == FarmAction.Plant || _farmDragCanPlant;
                int maxCells = usesSeeds
                    ? Mathf.Min(_settings.FarmDragMaxCells, _lastTapHeldCount)
                    : _settings.FarmDragMaxCells;

                // 첫 칸이 닿지 않아 고양이가 하러 걸어가는 중이면 첫 칸도 남은 예약이다 (발자국이 찍힌다).
                bool firstPending = _pendingUse == PendingUse.Farm && _pendingUseCell == _lastTapFarmCell;
                _farmQueue.Begin(_lastTapFarmAction, _lastTapFarmCell, maxCells, firstPending);
                _farmQueueRegion = region;
                _farmDragScreen = screenPosition;
                _holdFingerCell = _lastTapFarmCell;
                _hasHoldFingerCell = true;

                // 손가락이 화면의 칸을 짚는 동안 카메라가 고양이를 따라 움직이면 손가락 밑의 흙이 흘러간다. 떼면 다시 따라간다 (EndPress).
                if (_cameraFollow != null)
                {
                    _cameraFollow.Hold(true);
                }
            }
        }

        // 따라가는 손가락을 매 프레임 본다. 할당이 없다: 컨트롤을 읽고, 칸이 바뀔 때만 기존 버퍼로 길을 찾는다.
        private void UpdateHold()
        {
            // 지역이 바뀌었거나 전환 중이면 그만둔다. 전환이 끝나도 같은 손가락으로는 다시 걷지 않는다.
            Region region = _world.CurrentRegion;
            if (region == null || region != _holdRegion || _world.IsTransitioning || _fishing.IsActive)
            {
                EndPress();
                return;
            }

            if (_isFarmDrag)
            {
                UpdateFarmDrag(region);
                return;
            }

            // 떼면 지금 향하는 칸에서 멈춘다. 탭으로 시작한 걷기(아직 누르고 걷기가 아님)는 그대로 둔다.
            if (!_holdButton.isPressed)
            {
                bool wasHolding = _press.IsHolding;
                EndPress();
                if (wasHolding)
                {
                    _mover.StopAtNextWaypoint();
                    ForgetWalkGoal();
                }

                return;
            }

            // 손가락이 UI(핫바, HUD) 위에 있는 동안은 걷기가 되지 않고 길도 바꾸지 않는다 (걷던 길은 끝까지 간다).
            // 월드를 누르고 핫바로 끌어 뗀 손가락이 그 아래의 월드로 걷게 하지 않는다. 레이캐스트는 판정이 바뀔 때만 한다.
            Vector2 screenPosition = _holdPosition.ReadValue();
            if (!_press.IsHolding)
            {
                float slopPixels = Mathf.Min(Screen.width, Screen.height) * _settings.HoldWalkSlop;
                if (!_press.ShouldHold(screenPosition, Time.unscaledTime, _settings.HoldWalkSeconds, slopPixels)
                    || IsOverUi(screenPosition))
                {
                    return;
                }

                // 누르고 걷기가 된 순간이다. 누르고 걷기는 아무것도 하지 않으므로 걸어가서 하려던 일과 밭의 예약을 버린다.
                _press.MarkHolding();
                _pendingInteractable = null;
                ClearPendingUse();
                _farmQueue.Clear();
            }

            // 카메라가 고양이를 따라 움직이므로 손가락이 머물러도 가리키는 칸은 바뀐다. 칸이 바뀔 때만 길을 다시 찾는다.
            Vector2Int fingerCell = region.WorldToCell(ScreenToWorld(screenPosition));
            if (_hasHoldFingerCell && fingerCell == _holdFingerCell)
            {
                return;
            }

            if (IsOverUi(screenPosition))
            {
                return;
            }

            _holdFingerCell = fingerCell;
            _hasHoldFingerCell = true;
            WalkToward(region, fingerCell);
        }

        // 손가락이 가리키는 칸 쪽으로 길을 바꾼다. 걷는 중이면 지금 향하는 칸에서 이어 간다.
        // 지금 칸의 중심으로 되돌아가지 않으므로 칸마다 길을 바꿔도 멈칫하지 않는다.
        private void WalkToward(Region region, Vector2Int fingerCell)
        {
            Vector2Int from = _mover.TryGetNextWaypoint(out Vector3 next)
                ? region.WorldToCell(next)
                : region.WorldToCell(transform.position);
            if (!HoldWalkTarget.TryFindGoal(region.WalkGrid, _pathfinder, from, fingerCell, _cellPath, out Vector2Int goal))
            {
                return;
            }

            // 손가락이 고양이 칸을 가리키고 이미 서 있다. 길을 새로 주면 제자리 도착(포털 칸이면 전환)이 생긴다.
            if (goal == from && !_mover.IsMoving)
            {
                return;
            }

            WalkAlongCellPath(region, from);
        }

        // 밭 끌기의 손가락을 본다. 끌어도 걷지 않는다. 손가락이 실제로 움직인 프레임에만, 지난 칸에서 지금 칸까지 지나간 칸을 순서대로 예약한다.
        // 떼면 더하기만 그만두고 남은 예약은 끝까지 한다. 할당이 없다.
        private void UpdateFarmDrag(Region region)
        {
            if (!_holdButton.isPressed || !_farmQueue.IsAccepting)
            {
                EndPress();
                _farmQueue.StopAccepting();
                return;
            }

            Vector2 screenPosition = _holdPosition.ReadValue();
            bool fingerMoved = screenPosition != _farmDragScreen;
            _farmDragScreen = screenPosition;
            Vector2Int fingerCell = region.WorldToCell(ScreenToWorld(screenPosition));

            // 손가락이 가만히 있는 동안 카메라가 움직여 가리키는 칸이 바뀐 것은 지나간 것이 아니다. 기준 칸만 옮긴다.
            if (!fingerMoved || fingerCell == _holdFingerCell)
            {
                _holdFingerCell = fingerCell;
                return;
            }

            // 손가락이 탭의 흔들림을 넘어 끌려야 예약을 시작한다. 그 전에는 누른 칸에 머문 것으로 본다.
            if (!_press.IsHolding)
            {
                float slopPixels = Mathf.Min(Screen.width, Screen.height) * _settings.HoldWalkSlop;
                if (!_press.ShouldHold(screenPosition, Time.unscaledTime, _settings.HoldWalkSeconds, slopPixels))
                {
                    return;
                }

                _press.MarkHolding();

                // 씨앗을 든 채 맨흙에서 시작한 끌기다. 탭이 간 첫 칸에도 심도록 첫 칸을 다시 예약의 맨 앞에 둔다 (걸어가는 중이면 이미 맨 앞이다).
                if (_farmDragCanPlant)
                {
                    _farmDragPlants = true;
                    _farmQueue.ReopenFirst();
                }
            }

            Vector2Int previousCell = _holdFingerCell;
            _holdFingerCell = fingerCell;

            // UI(핫바, HUD) 위의 손가락은 칸을 더하지 않는다.
            if (IsOverUi(screenPosition))
            {
                return;
            }

            int steps = FarmDragQueue.StepCount(previousCell, fingerCell);
            for (int step = 1; step <= steps; step++)
            {
                Vector2Int cell = FarmDragQueue.StepAlong(previousCell, fingerCell, step);
                _farmQueue.TryAdd(cell, _farm.GetAction(cell));
            }
        }

        // 남은 예약을 차례로 한다. 고양이가 걷거나 다른 일을 하러 가는 중이면 기다린다. 지금 동작이 달라진 칸(이미 했거나 바뀐 칸)과 길이 없는 칸은 건너뛴다.
        // 닿는 칸은 그 자리에서 하고, 아니면 닿는 칸까지 걷기 시작한다 (도착한 자리의 일은 OnMoverArrived 가 한다). 할당이 없다.
        private void UpdateFarmQueue()
        {
            Region region = _world.CurrentRegion;
            if (region == null || region != _farmQueueRegion || _world.IsTransitioning)
            {
                _farmQueue.Clear();
                return;
            }

            if (_pendingUse != PendingUse.None || _pendingInteractable != null || _mover.IsMoving
                || Time.time < _farmNextTaskTime)
            {
                return;
            }

            // 걸어가는 칸은 도착해 할 때까지 예약에 남는다 (발자국이 그 칸에 남는다). 도착하면 OnMoverArrived 가 꺼낸다.
            while (_farmQueue.TryPeek(out Vector2Int cell))
            {
                if (!IsQueuedAction(_farm.GetAction(cell)))
                {
                    _farmQueue.TryDequeue(out _);
                    continue;
                }

                // 갈고 심기의 칸은 간 뒤에도 남아 한 박자 뒤에 심는다. 끝난 칸만 꺼낸다.
                Vector2Int start = region.WorldToCell(transform.position);
                if (TapPathPlanner.InReach(start, cell, InteractRange))
                {
                    if (DoQueuedFarmTask(cell))
                    {
                        _farmQueue.TryDequeue(out _);
                    }

                    return;
                }

                if (!TryPlanPath(region, cell, TapPathGoal.Onto, out Vector2Int from))
                {
                    _farmQueue.TryDequeue(out _);
                    continue;
                }

                WalkAlongCellPath(region, from);
                _pendingUse = PendingUse.Farm;
                _pendingUseCell = cell;
                _pendingUseRegion = region;
                return;
            }
        }

        // 예약한 칸의 밭일을 한 단계 한다. 하지 못했으면(가방 가득, 계절이 아닌 씨앗) 남은 예약도 같은 까닭으로 못 하므로 버린다.
        // 그 칸에 할 일이 남았으면(갈고 심기의 칸을 막 갈았다) false 이고, 끝났으면 true 다.
        private bool DoQueuedFarmTask(Vector2Int cell)
        {
            _farmNextTaskTime = Time.time + _settings.FarmTaskSeconds;
            if (!_farm.UseAt(cell))
            {
                _farmQueue.Clear();
                return true;
            }

            return !(_farmDragPlants && _farm.GetAction(cell) == FarmAction.Plant);
        }

        // 그 칸의 지금 동작이 이 끌기가 할 일이면 true: 끌기의 동작이거나, 갈고 심기의 심기.
        private bool IsQueuedAction(FarmAction action)
        {
            return action != FarmAction.None
                   && (action == _farmQueue.Action || (_farmDragPlants && action == FarmAction.Plant));
        }

        private void ShowFarmMarks()
        {
            if (_farmMarks != null)
            {
                _farmMarks.Show(_farmQueue, _farmQueue.PendingCount > 0 ? _farmQueueRegion : null);
            }
        }

        private void EndPress()
        {
            if (_isFarmDrag && _cameraFollow != null)
            {
                _cameraFollow.Hold(false);
            }

            _press.End();
            _isFarmDrag = false;
            _holdButton = null;
            _holdPosition = null;
            _holdRegion = null;
            _hasHoldFingerCell = false;
        }

        private Vector3 ScreenToWorld(Vector2 screenPosition)
        {
            return _camera.ScreenToWorldPoint(
                new Vector3(screenPosition.x, screenPosition.y, -_camera.transform.position.z));
        }

        private void ClearPendingUse()
        {
            _pendingUse = PendingUse.None;
            _pendingUseCell = default;
            _pendingUseRegion = null;
        }

        // Tap 은 값을 그대로 넘기는(PassThrough) 액션이라 손가락마다, 그리고 누를 때와 뗄 때 모두 불린다.
        // 좌표는 탭한 그 손가락이나 그 기기에서 읽는다. 포인터 기기가 여럿이어도 다른 기기의 좌표가 섞이지 않는다.
        private void OnTapPerformed(InputAction.CallbackContext context)
        {
            Vector2 screenPosition;
            ButtonControl button;
            Vector2Control position;
            if (context.control.parent is TouchControl touch)
            {
                // 손가락이 새로 닿은 순간만 탭이다. 끌기와 떼기는 버린다 (누르고 걷기는 Update 가 그 손가락을 읽어 본다).
                if (touch.phase.ReadValue() != TouchPhase.Began)
                {
                    return;
                }

                screenPosition = touch.position.ReadValue();
                button = touch.press;
                position = touch.position;
            }
            else if (context.control.device is Pointer pointer)
            {
                // 마우스 버튼과 펜촉은 떼는 순간에도 불린다.
                if (!context.ReadValueAsButton())
                {
                    return;
                }

                screenPosition = pointer.position.ReadValue();
                button = context.control as ButtonControl;
                position = pointer.position;
            }
            else
            {
                return;
            }

            if (_pendingTapCount < MaxPendingTaps)
            {
                _pendingTaps[_pendingTapCount] = screenPosition;
                _pendingButtons[_pendingTapCount] = button;
                _pendingPositions[_pendingTapCount] = position;
                _pendingTapCount++;
            }
        }

        // 탭한 화면 좌표에 레이캐스트를 받는 UI 가 있으면 true.
        // 포인터 하나의 상태가 아니라 좌표로 묻는다. 손가락이 여럿이어도 그 손가락이 닿은 자리를 본다.
        private bool IsOverUi(Vector2 screenPosition)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                return false;
            }

            // 이벤트 데이터는 한 번만 만들고 결과 목록과 함께 재사용한다.
            _uiPointer ??= new PointerEventData(eventSystem);
            _uiPointer.position = screenPosition;
            eventSystem.RaycastAll(_uiPointer, _uiHits);
            bool isOverUi = _uiHits.Count > 0;

            // 맞은 UI 오브젝트의 참조를 다음 탭까지 쥐고 있지 않는다.
            _uiHits.Clear();
            return isOverUi;
        }

        private void OnMoverArrived()
        {
            Interactable target = _pendingInteractable;
            _pendingInteractable = null;
            PendingUse use = _pendingUse;
            Vector2Int useCell = _pendingUseCell;
            Region useRegion = _pendingUseRegion;
            ClearPendingUse();

            Region region = _world.CurrentRegion;
            if (region == null || _world.IsTransitioning)
            {
                return;
            }

            Vector2Int cell = region.WorldToCell(transform.position);
            if (use != PendingUse.None)
            {
                // 요청한 뒤에 지역이 바뀌었으면 하지 않는다. 파괴된 지역은 Unity null 이라 지금 지역과 같지 않다.
                if (useRegion != region)
                {
                    return;
                }

                // 무엇을 할지는 주인이 지금의 선택과 칸의 상태로 다시 판정한다. 할 일이 없으면 아무 일도 없다 (낚싯대를 내려놓았으면 드리우지 않는다).
                // 끌기 중이면 첫 칸의 동작(갈고 심기면 심기도)이 그대로일 때만 한다 (걷는 사이에 다른 일이 된 칸은 건너뛴다).
                if (use == PendingUse.Farm)
                {
                    // 예약한 칸으로 걸어온 것이면 닿았든 아니든 그 예약을 꺼낸다 (같은 칸을 다시 찾아 걷지 않는다).
                    // 다만 갈고 심기의 칸을 막 갈았으면 남겨 두어 한 박자 뒤에 그 자리에서 심는다.
                    bool isHead = _farmQueue.TryPeek(out Vector2Int head) && head == useCell;
                    bool isFinished = true;
                    if (TapPathPlanner.InReach(cell, useCell, InteractRange)
                        && (!_farmQueue.IsActive || IsQueuedAction(_farm.GetAction(useCell))))
                    {
                        isFinished = DoQueuedFarmTask(useCell);
                    }

                    if (isHead && isFinished)
                    {
                        _farmQueue.TryDequeue(out _);
                    }
                }
                else if (use == PendingUse.Cast && TapPathPlanner.InReach(cell, useCell, CastRange))
                {
                    _fishing.CastAt(useCell);
                }
                else if (use == PendingUse.Forage && TapPathPlanner.InReach(cell, useCell, InteractRange))
                {
                    _forage.PickAt(useCell);
                }
                else if (use == PendingUse.Decor && TapPathPlanner.InReach(cell, useCell, InteractRange))
                {
                    _decor.UseAt(useCell);
                }
                else if (use == PendingUse.Pet && TapPathPlanner.InReach(cell, useCell, InteractRange))
                {
                    _pets.UseAt(useCell);
                }

                return;
            }

            // 지역이 바뀌면 대상은 파괴된다.
            if (target == null)
            {
                return;
            }

            Vector2Int targetCell = region.WorldToCell(target.transform.position);
            if (TapPathPlanner.InReach(cell, targetCell, InteractRange))
            {
                target.Interact();
            }
        }
    }
}
