using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Save;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "guide" 의 주인 (M10f). 다른 주인들의 상태를 읽어 사실을 모으고, 지금 보일 목표와 가리킬 곳이 바뀌면 알린다 (GuideGoalChanged, GuidePointerChanged).
    /// 막힌 사람을 알아보는 것도 여기다 (S4): 진전 없는 시간과 빈 누름을 재어 늦은 힌트 (GuideHint) 를, 첫 누름과 첫 걸음 전에는 글 없는 알림 (GuideNudge) 을 낸다.
    /// 읽기만 하고 고치지 않는다. 판정은 GuideRules 가, 복원 검증은 GuideSaveCodec 이 갖고, 모양과 시간은 듣는 쪽(UI)의 몫이다.
    /// 타이틀에서 시작한 새 게임에서만 저절로 켜진다. 한 번도 켜지 않은 저장에는 섹션을 만들지 않는다. 한 번 켰으면 꺼 둔 동안에도 이룬 목표를 조용히 적는다.
    /// 목표는 조작이 풀려 있을 때만 바꾼다: 가게를 연 순간이나 정산이 뜨기 전에 바뀌면 도장이 창 뒤에서 찍힌다.
    /// 다른 주인보다 먼저 깨어나 먼저 듣는다: 가게와 게시판의 요청을 들은 뒤, 같은 호출 안에서 조작이 잠기면 그 창이 정말 열린 것이다 (버려진 요청은 잠그지 않는다).
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class GuideController : MonoBehaviour, ISaveable
    {
        private const string SaveSectionId = "guide";
        private const int SaveSectionVersion = 1;
        private const int NoDay = 0;

        // 칸의 번호는 왼쪽 아래 모서리이고 고양이의 자리는 연속 좌표다. 칸의 가운데끼리 재려고 뺀다.
        private const float HalfCell = 0.5f;

        [SerializeField] private GuideSettings _settings;
        [SerializeField] private NewGameSettings _newGame;
        [SerializeField] private QuestDefinition _quest;
        [SerializeField] private ItemCatalog _catalog;
        [SerializeField] private SeasonSettings _seasons;
        [SerializeField] private WildSettings _wild;
        [SerializeField] private RanchSettings _ranchSettings;
        [SerializeField] private WorldDefinition _worldDefinition;

        [Header("Owners it reads")]
        [SerializeField] private WorldController _world;
        [SerializeField] private FarmController _farm;
        [SerializeField] private InventoryController _inventory;
        [SerializeField] private EconomyController _economy;
        [SerializeField] private QuestController _quests;
        [SerializeField] private ResidentController _residents;
        [SerializeField] private RanchController _ranch;
        [SerializeField] private ForageController _forage;
        [SerializeField] private DecorController _decor;
        [SerializeField] private PlayerController _player;
        [SerializeField] private CatMover _playerMover;

        private EventBus _bus;
        private SaveSystem _saves;
        private GuideLedger _ledger;
        private GuideRules _rules;
        private GuideFacts _facts;
        private EntrySource[] _sources;

        // 낚을 수 있는 모든 물고기 (의뢰의 것이 아니어도).
        private readonly List<EntrySource> _fish = new List<EntrySource>();
        private GuideTally _tally;

        // 지역마다 (WorldDefinition 의 순서) 빈 흙의 수와, 거기에 무엇이 자라는지. 읽을 때마다 값만 갈아 끼운다.
        private int[] _freeSoil;
        private bool[] _isFieldInUse;

        // 게시판과 출하 상자가 있는 지역. 지역 프리팹에서 한 번만 찾는다.
        private string _boardRegionId;
        private string _boxRegionId;

        // 마지막 ClockChanged 의 날짜와 분. 아직 받지 못했으면 날짜가 NoDay 다.
        private int _day = NoDay;
        private int _minute;

        // 사실이 바뀌었을 수 있다. 다음 Update 에서 한 번 읽는다 (한 동작이 사건을 여럿 내므로 사건마다 읽지 않는다).
        private bool _isDirty = true;

        // 읽은 사실을 아직 보이지 않았다 (조작이 잠겨 있었다).
        private bool _isStale;

        // 지내던 저장에서 처음 켰다. 첫날이 지났으면 처음 며칠의 줄을 끝난 것으로 친다.
        private bool _isJoining;

        private bool _hasShownDay;
        private bool _isLocked;

        // 방금 요청된 창. 같은 호출 안에서 조작이 잠겨야 열린 것이다.
        private GuideGoalKind _requestedWindow;

        // 저장되지 않는 사실. 이 씬이 뜬 뒤에 일어난 일이고, 장부에 적힌 뒤에는 쓰이지 않는다.
        private bool _hasShipped;
        private bool _hasOpenedShop;
        private bool _hasOpenedBoard;
        private bool _hasVisitedRanch;

        // 게시판이 있는 지역에 마지막으로 들어간 날. 그날은 다른 지역의 채집 자리로 보내지 않는다: 주워도 내러 다시 와야 한다.
        private int _errandDay = NoDay;

        private GuidePick _shown = GuidePick.None;
        private int _finishedWhenShown;
        private int _questDone;
        private int _questTotal;

        // 지난번에 가리킨 칸이나 이웃. 비슷하게 가까운 둘 사이를 오가지 않게 한다.
        private GuideTarget _pointedKind;
        private string _pointedRegionId;
        private Vector2Int _pointedCell;
        private int _pointedNeighbor = GuidePick.NoIndex;

        private GuidePointerChanged _pointer;

        // 할 일의 번호와 그때 가리킨 것의 종류.
        private int _step;
        private GuideTarget _stepTarget;

        // 그 번호 동안 가리킨 것이 있던 지역. 같은 일이라도 다른 지역의 것이 되면 번호가 는다.
        private string _stepRegionId;

        // 막힌 때를 재는 시계와, 지난 프레임에 본 플레이어의 횟수. 준 힌트를 아직 거두지 않았으면 _isHintGiven 이다.
        private GuideHintTimer _hintTimer;
        private int _seenActs;
        private int _seenRefusals;
        private bool _isHintGiven;
        private string _hintKey;

        // 가방 판을 펼치기만 한 누름의 수 (아직 _seenActs 에 넣지 않은 것). 고르기 전에는 한 일이 없다.
        private int _newChoices;

        // 아직 해 보지 않은 조작을 알리기까지 흐른 시간 (초).
        private float _nudgeWait;

        /// <summary>지내던 저장에서 처음 켰다 (첫날이 지났다). 이미 해 본 일의 한 줄을 본 것으로 치라는 뜻이다. 껐다 다시 켠 것은 알리지 않는다 (다시 보기).</summary>
        public event Action JoinedLate;

        /// <summary>안내가 켜져 있으면 true.</summary>
        public bool IsOn => _ledger.IsOn;

        /// <summary>
        /// 의뢰를 아는 사람의 장부면 true: 게시판을 봤다고 적혀 있거나 (꺼 둔 동안에도 적힌다), 안내가 생기기 전의 저장이다 (IsFromBeforeGuide).
        /// 출하 상자의 규칙이 안내를 켰는지에 따라 달라지지 않게 QuestController 가 묻는다. 할당이 없다.
        /// </summary>
        public bool RemembersQuest => IsFromBeforeGuide || _ledger.HasGoal(GuideGoal.BoardSeenId);

        /// <summary>안내가 생기기 전의 저장이면 true: 장부가 없거나, 그런 저장에서 (또는 깨진 섹션을 버리고) 나중에 시작한 장부다. 게시판을 봤는지 알 길이 없다. 할당이 없다.</summary>
        public bool IsFromBeforeGuide => !_ledger.HasStarted || _ledger.HasGoal(GuideGoal.QuestKnownId);

        /// <summary>지금 목표 판에 보이는 것.</summary>
        public GuidePick Shown => _shown;

        /// <summary>하루가 보였고 조작이 풀려 있으면 true: 창도 대사도 정산도 지역 전환도 없다.</summary>
        public bool IsPlayerFree => _hasShownDay && !_isLocked && !_world.IsTransitioning && _world.CurrentRegion != null;

        /// <summary>첫날의 흐름 중이면 true: 첫날이거나, 그 며칠 안에 첫날의 목표가 아직 보인다. 한 줄은 이동안 미룬다.</summary>
        public bool IsFirstDayFlow =>
            _day <= GameClock.FirstDay || (_day <= _settings.LineHoldDays && _shown.Row != GuidePick.NoIndex && _settings.IsSteady(_shown.Goal));

        /// <summary>가리킴이 다른 지역으로 가는 문에 있으면 true.</summary>
        public bool IsPointingElsewhere => _pointer.HasTarget && _pointer.IsExit;

        /// <summary>할 일이 다른 곳에 있다는 힌트를 주었고 아직 진전이 없으면 true. 지도의 한 줄이 같은 말을 잇따라 하지 않게 본다.</summary>
        public bool HasHintedElsewhere => _isHintGiven && _hintKey == TextKeys.NoticeGuideAway;

        /// <summary>끝의 인사가 떠 있으면 true. 다 떠 있었던 것은 장부가 안다 (Shown 은 그 뒤에도 끝의 인사다).</summary>
        public bool IsSayingFarewell => _shown.Goal == GuideGoalKind.Farewell && !_ledger.HasGoal(GuideGoal.FarewellId);

        /// <summary>자라는 작물이 있고 모두 젖어 있으면 true (마지막으로 읽은 사실).</summary>
        public bool IsFieldWatered => _facts.GrowingCrops > 0 && _facts.DryCrops == 0;

        public string SaveId => SaveSectionId;

        public int SaveVersion => SaveSectionVersion;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _saves = Services.Get<SaveSystem>();
            _ledger = new GuideLedger();
            _rules = CreateRules();
            _tally = new GuideTally();
            _hintTimer = new GuideHintTimer(_settings.HintIdleSeconds, _settings.HintRefusals, _settings.HintRefusalSeconds, _settings.LongFrameSeconds);
            PrepareFacts();

            // 등록하는 이 호출 안에서 RestoreState 가 불린다. 섹션이 없으면 (옛 저장, 게임 씬을 바로 연 때) 꺼진 채다.
            bool restored = _saves.Register(this);

            // 타이틀에서 온 새 게임이면 켠다. GameSession.Start 가 내리므로 여기서 읽어야 한다.
            if (!restored && Services.IsRegistered<NewGameChoice>())
            {
                _ledger.SetOn(true);
            }
        }

        private void OnEnable()
        {
            _bus.Subscribe<GuideSwitchRequested>(OnGuideSwitchRequested);
            _bus.Subscribe<ClockChanged>(OnClockChanged);
            _bus.Subscribe<RegionEntered>(OnRegionEntered);
            _bus.Subscribe<DayShown>(OnDayShown);
            _bus.Subscribe<ControlsLockChanged>(OnControlsLockChanged);
            _bus.Subscribe<ShopRequested>(OnShopRequested);
            _bus.Subscribe<BoardRequested>(OnBoardRequested);
            _bus.Subscribe<ProduceShipped>(OnProduceShipped);
            _bus.Subscribe<HotbarSlotChanged>(OnHotbarSlotChanged);
            _bus.Subscribe<FieldWorked>(OnFieldWorked);
            _bus.Subscribe<CoinsChanged>(OnCoinsChanged);
            _bus.Subscribe<QuestDelivered>(OnQuestDelivered);
            _bus.Subscribe<AnimalTouched>(OnAnimalTouched);
            _bus.Subscribe<DecorMoved>(OnDecorMoved);
            _bus.Subscribe<SeedChoiceRequested>(OnSeedChoiceRequested);
            _bus.Subscribe<ShipChoiceRequested>(OnShipChoiceRequested);
            _bus.Subscribe<WorldTapped>(OnWorldTapped);
            _bus.Subscribe<GuideFarewellSeen>(OnGuideFarewellSeen);
        }

        private void Start()
        {
            // 듣는 쪽은 모두 씬에 켜진 채 있어 이미 듣고 있다.
            _bus.Publish(new GuideSwitched(_ledger.IsOn));
        }

        private void Update()
        {
            _requestedWindow = GuideGoalKind.None;
            if (!_ledger.HasStarted || _day == NoDay)
            {
                return;
            }

            if (_isDirty)
            {
                Settle();
                _isStale = true;
            }

            if (!IsPlayerFree)
            {
                return;
            }

            if (_isStale)
            {
                _isStale = false;
                Show();
            }
            else if (_shown.Target == GuideTarget.Neighbor)
            {
                // 이웃은 사건 없이 걸어 다닌다.
                PointAt(_shown);
            }

            if (_ledger.IsOn)
            {
                Help(Time.unscaledDeltaTime);
            }
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<GuideSwitchRequested>(OnGuideSwitchRequested);
            _bus.Unsubscribe<ClockChanged>(OnClockChanged);
            _bus.Unsubscribe<RegionEntered>(OnRegionEntered);
            _bus.Unsubscribe<DayShown>(OnDayShown);
            _bus.Unsubscribe<ControlsLockChanged>(OnControlsLockChanged);
            _bus.Unsubscribe<ShopRequested>(OnShopRequested);
            _bus.Unsubscribe<BoardRequested>(OnBoardRequested);
            _bus.Unsubscribe<ProduceShipped>(OnProduceShipped);
            _bus.Unsubscribe<HotbarSlotChanged>(OnHotbarSlotChanged);
            _bus.Unsubscribe<FieldWorked>(OnFieldWorked);
            _bus.Unsubscribe<CoinsChanged>(OnCoinsChanged);
            _bus.Unsubscribe<QuestDelivered>(OnQuestDelivered);
            _bus.Unsubscribe<AnimalTouched>(OnAnimalTouched);
            _bus.Unsubscribe<DecorMoved>(OnDecorMoved);
            _bus.Unsubscribe<SeedChoiceRequested>(OnSeedChoiceRequested);
            _bus.Unsubscribe<ShipChoiceRequested>(OnShipChoiceRequested);
            _bus.Unsubscribe<WorldTapped>(OnWorldTapped);
            _bus.Unsubscribe<GuideFarewellSeen>(OnGuideFarewellSeen);
        }

        private void OnDestroy()
        {
            _saves.Unregister(this);
        }

        /// <summary>
        /// 안내를 켜거나 끈다 (설정의 스위치, S7). 끄면 그 자리에서 목표와 가리킴과 글이 사라지고, 켜면 조작이 풀린 다음 프레임에 지금의 목표가 나온다.
        /// 켤 때마다 본 한 줄은 잊는다 (다시 보기). 끝낸 목표는 다시 시키지 않고, 눌러 봤고 걸어 봤다는 것도 잊지 않는다. 저장은 다른 섹션과 함께 다음 저장 때 된다.
        /// </summary>
        public void SetOn(bool isOn)
        {
            if (isOn == _ledger.IsOn)
            {
                return;
            }

            if (isOn)
            {
                // 본 것이 하나도 없는 장부는 안내와 지낸 적이 없는 장부다: 섹션이 없던 저장이거나, 섹션이 깨져 꺼진 새 장부로 바뀐 저장이다.
                _isJoining |= _ledger.LineCount == 0;
                ForgetLines();
                SkipPlayer();
            }

            if (!_ledger.HasStarted)
            {
                _ledger.MarkGoal(GuideGoal.QuestKnownId);
            }

            _ledger.SetOn(isOn);
            _isDirty = true;
            if (!isOn)
            {
                Present(GuidePick.None, false);
                PointAt(GuidePick.None);
            }

            _bus.Publish(new GuideSwitched(isOn));
        }

        /// <summary>
        /// 막힌 사람을 돕는 시계를 실제 시간으로 흘린다 (S4). 조작이 풀려 있는 동안 Update 가 부른다: 창, 대사, 정산, 지역 전환은 세지 않는다. 시험은 시간을 넘길 때 직접 부른다.
        /// 낚싯줄을 드리운 동안에는 흐르지 않는다. 힌트를 주거나 버튼을 튀게 할 때 말고는 사건도 할당도 없다.
        /// </summary>
        public void Help(float realSeconds)
        {
            ReadPlayer();
            UpdateMute();
            if (_shown.Goal == GuideGoalKind.None || _shown.Goal == GuideGoalKind.Farewell || GuideCues.IsFishing(_player.Offer.Kind))
            {
                return;
            }

            if (_hintTimer.Advance(realSeconds))
            {
                _isHintGiven = true;
                _hintKey = HintKey();
                _bus.Publish(new GuideHint(true, _hintKey));
            }

            Nudge(realSeconds);
        }

        /// <summary>
        /// 첫날의 거두기 목표가 떠 있고, 지금 지역의 그 칸이 새 게임에 남은 작물의 칸이면 true. 그동안 그 칸에는 동작 버튼이 씨앗을 고르라고 하지 않는다. 할당이 없다.
        /// </summary>
        public bool IsHarvestSpot(Vector2Int cell)
        {
            if (!_ledger.IsOn || _shown.Goal != GuideGoalKind.Harvest || _newGame.CropRegion == null || _newGame.CropRegion.Id != HereId())
            {
                return false;
            }

            for (int i = 0; i < _newGame.CropCellCount; i++)
            {
                if (_newGame.GetCropCell(i) == cell)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>그 한 줄을 이미 보였으면 true (첫 만남의 한 줄, S6). 할당이 없다.</summary>
        public bool HasSeenLine(string lineId)
        {
            return _ledger.HasLine(lineId);
        }

        /// <summary>그 한 줄을 보였다고 적는다. 안내가 꺼져 있으면 아무것도 하지 않는다.</summary>
        public void MarkLineSeen(string lineId)
        {
            if (_ledger.IsOn)
            {
                _ledger.MarkLine(lineId);
            }
        }

        public string CaptureState()
        {
            // 한 번도 켜지 않았으면 섹션을 만들지 않는다.
            if (!_ledger.HasStarted)
            {
                return null;
            }

            // 마지막 Update 뒤에 이룬 것도 같은 파일에 실린다. 상자에 넣고 바로 앱을 내려도 그 목표가 끝나 있다.
            if (_isDirty && _day != NoDay)
            {
                Settle();
                _isStale = true;
            }

            return JsonUtility.ToJson(GuideSaveCodec.Capture(_ledger));
        }

        public void RestoreState(int version, string json)
        {
            // 여기서 던지면 SaveSystem.Register 가 기록하고 원본 파일은 덮어쓰기 전에 보존된다. 안내는 꺼진 채다: 안내가 없는 쪽이 잘못된 안내보다 낫다.
            // 읽기 전에 꺼진 장부를 시작해 둔다. 시작하지 않은 채로 두면 다음 저장이 깨진 섹션을 그대로 두어 켤 때마다 저장이 상했다고 알린다.
            _ledger = new GuideLedger();
            _ledger.Start();
            _ledger.MarkGoal(GuideGoal.QuestKnownId);

            // 잘못된 JSON 이면 FromJson 이 던지고, 이 주인이 쓰지 않는 값이면 코덱이 던진다. 버전은 1 하나라 version 을 보지 않는다.
            _ledger = GuideSaveCodec.Restore(JsonUtility.FromJson<GuideSaveData>(json));
        }

        private GuideRules CreateRules()
        {
            var goals = new GuideGoal[_settings.GoalCount];
            for (int i = 0; i < goals.Length; i++)
            {
                goals[i] = _settings.GetGoal(i);
            }

            return new GuideRules(goals, _settings.SpareSeeds);
        }

        // 플레이어가 지난번에 본 뒤로 한 일. 무엇이든 하나 했으면 진전이고, 걷기만 한 것과 가방 판을 펼치기만 한 누름은 진전이 아니다.
        private void ReadPlayer()
        {
            if (_playerMover.IsSteering && !_ledger.HasLine(GuideGoal.WalkedLineId))
            {
                _ledger.MarkLine(GuideGoal.WalkedLineId);
            }

            int acts = _player.ActCount + _player.RepeatCount;
            if (acts != _seenActs)
            {
                bool isWork = acts - _seenActs > _newChoices;
                _seenActs = acts;
                _newChoices = 0;
                _ledger.MarkLine(GuideGoal.PressedLineId);
                if (isWork)
                {
                    OnProgress();
                }
            }

            for (; _seenRefusals < _player.RefusedCount; _seenRefusals++)
            {
                _hintTimer.Refuse();
            }
        }

        // 처음처럼 다시 보일 것은 글뿐이다. 이미 누르고 걸어 다닌 사람에게 버튼과 스틱을 다시 튀기지 않는다.
        private void ForgetLines()
        {
            bool hasPressed = _ledger.HasLine(GuideGoal.PressedLineId);
            bool hasWalked = _ledger.HasLine(GuideGoal.WalkedLineId);
            _ledger.ForgetLines();
            MarkHabits(hasPressed, hasWalked);
        }

        private void MarkHabits(bool hasPressed, bool hasWalked)
        {
            if (hasPressed)
            {
                _ledger.MarkLine(GuideGoal.PressedLineId);
            }

            if (hasWalked)
            {
                _ledger.MarkLine(GuideGoal.WalkedLineId);
            }
        }

        // 꺼 둔 동안의 누름은 재지 않는다. 그대로 두면 그동안의 빈 누름이 켠 순간 한꺼번에 세어져 곧바로 힌트가 나온다.
        private void SkipPlayer()
        {
            int acts = _player.ActCount + _player.RepeatCount;
            MarkHabits(acts != _seenActs, false);
            _seenActs = acts;
            _newChoices = 0;
            _seenRefusals = _player.RefusedCount;
        }

        private void OnProgress()
        {
            _hintTimer.Progress();
            _nudgeWait = 0f;
            if (_isHintGiven)
            {
                _isHintGiven = false;
                _bus.Publish(GuideHint.Withdrawn);
            }
        }

        // 버튼이 이미 그 일을 하겠다는데 막혔으면 누르는 법, 한 번도 걷지 않았으면 걷는 법, 그 밖에는 목표의 "어떻게" 다.
        private string HintKey()
        {
            if (_pointer.HasTarget && !_pointer.IsMuted && !_ledger.HasLine(GuideGoal.WalkedLineId))
            {
                return TextKeys.NoticeGuideWalk;
            }

            ItemDefinition held = _inventory.SelectedItem;
            return GuideCues.HintKey(_shown, _pointer.IsExit, held != null && held.Kind == ItemKind.Furniture);
        }

        // 첫 누름과 첫 걸음을 하기 전에만: 할 일이 버튼에 떠 있으면 버튼이, 걸어가야 하면 스틱이 한 번씩 튄다.
        private void Nudge(float realSeconds)
        {
            GuideNudgeKind kind = _pointer.IsMuted ? GuideNudgeKind.Press : GuideNudgeKind.Walk;
            if (!_pointer.HasTarget || _ledger.HasLine(kind == GuideNudgeKind.Press ? GuideGoal.PressedLineId : GuideGoal.WalkedLineId))
            {
                _nudgeWait = 0f;
                return;
            }

            _nudgeWait += realSeconds > 0f && realSeconds <= _settings.LongFrameSeconds ? realSeconds : 0f;
            if (_nudgeWait >= _settings.NudgeSeconds)
            {
                _nudgeWait = 0f;
                _bus.Publish(new GuideNudge(kind));
            }
        }

        // 지금의 사실을 읽어 이뤄진 목표를 적는다. 보이는 것은 바꾸지 않는다.
        private void Settle()
        {
            _isDirty = false;
            ReadFacts();
            if (_isJoining && _ledger.IsOn)
            {
                _isJoining = false;
                if (_facts.Day > GameClock.FirstDay)
                {
                    MarkHabits(true, true);
                    _rules.SettleOpening(_ledger);
                    JoinedLate?.Invoke();
                    CatLog.Info("[Guide] JoinedLate: 지내던 저장이라 처음 며칠의 목표를 건너뛴다: " + _facts.Day.ToString(CultureInfo.InvariantCulture), this);
                }
            }

            _rules.Settle(_facts, _ledger);
        }

        private void Show()
        {
            GuidePick pick = _tally.Count(_ledger.IsOn ? _rules.Pick(_facts, _ledger) : GuidePick.None, _facts);

            // 끝의 인사는 다 떠 있었을 때 장부에 적히고 그 뒤의 판정은 "없음" 이다. 언제 내릴지는 목표 판이 정한다.
            if (_shown.Goal == GuideGoalKind.Farewell && pick.Goal == GuideGoalKind.None)
            {
                return;
            }

            bool isSame = pick.IsSameGoal(_shown);
            int questTotal = _rules.HasQuestTail(_facts, _ledger) ? _facts.QuestRows : 0;
            int questDone = questTotal > 0 ? _facts.CountFinishedRows() : 0;
            bool isTailSame = questTotal == _questTotal && questDone == _questDone;
            if (!isSame || !isTailSame || pick.Count != _shown.Count || pick.Total != _shown.Total)
            {
                _questTotal = questTotal;
                _questDone = questDone;
                bool isReached = !isSame && _rules.IsReached(_shown, _finishedWhenShown, pick, _facts, _ledger);
                if (!isSame)
                {
                    _finishedWhenShown = _facts.CountFinishedRows();
                }

                Present(pick, isReached);
            }

            // 할 일이 달라졌다. 가리킴을 다시 보이고, 막힌 때도 처음부터 잰다 (한 목표가 며칠을 가면 늘어난 간격이 그대로 남는다).
            if (!isSame || pick.Target != _stepTarget)
            {
                _stepTarget = pick.Target;
                _stepRegionId = null;
                _step++;
            }

            _shown = pick;
            PointAt(pick);
        }

        private void Present(GuidePick pick, bool isPreviousReached)
        {
            if (!pick.IsSameGoal(_shown))
            {
                _hintTimer.Restart();
            }

            OnProgress();
            _shown = pick;
            ActionKind picture = pick.Row == GuidePick.NoIndex
                ? _settings.GetStatePicture(pick.Goal)
                : _settings.GetGoal(pick.Row).Picture;
            _bus.Publish(new GuideGoalChanged(
                pick.Goal, NamedItem(pick), pick.Count, pick.Total, picture, isPreviousReached, _questDone, _questTotal));
        }

        // 글에 이름이 드는 아이템: 줍고 낚을 것, 살 씨앗. 이름이 없는 목표면 빈 문자열이다.
        private string NamedItem(GuidePick pick)
        {
            bool isPurchase = pick.Goal == GuideGoalKind.BuySeeds || pick.Goal == GuideGoalKind.BuyMore;
            if (pick.Entry != GuidePick.NoIndex)
            {
                return isPurchase ? _sources[pick.Entry].Seed.Id : _sources[pick.Entry].Item.Id;
            }

            ItemDefinition cheapest = isPurchase ? _catalog.FindCheapestSeedSoldIn(_seasons.GetSeason(_day)) : null;
            return cheapest != null ? cheapest.Id : string.Empty;
        }

        private void OnGuideSwitchRequested(GuideSwitchRequested message)
        {
            SetOn(message.IsOn);
        }

        // 게임 분마다 온다. 사건이 없는 변화(이웃의 일과, 비, 일꾼의 물)는 여기서 다시 읽힌다.
        private void OnClockChanged(ClockChanged message)
        {
            _day = message.Day;
            _minute = message.MinuteOfDay;
            _isDirty = true;
        }

        private void OnRegionEntered(RegionEntered message)
        {
            _hasVisitedRanch |= _quests.IsComplete && message.RegionId == _ranchSettings.RegionId;
            _errandDay = message.RegionId == _boardRegionId ? _day : _errandDay;
            OnProgress();

            // 앞 지역의 자리는 여기서 뜻이 없다. 화면이 다 걷히고 조작이 풀리면 이 지역의 자리로 다시 가리킨다.
            PointAt(GuidePick.None);
            _isDirty = true;
        }

        private void OnDayShown(DayShown message)
        {
            _hasShownDay = true;
            _hintTimer.Restart();
            _isDirty = true;
        }

        private void OnControlsLockChanged(ControlsLockChanged message)
        {
            _isLocked = message.IsLocked;
            _isDirty = true;
            if (!message.IsLocked)
            {
                return;
            }

            _hasOpenedShop |= _requestedWindow == GuideGoalKind.BuySeeds;
            if (_requestedWindow == GuideGoalKind.SeeBoard)
            {
                _hasOpenedBoard = true;
                if (_ledger.HasStarted)
                {
                    _ledger.MarkGoal(GuideGoal.BoardSeenId);
                }
            }

            _requestedWindow = GuideGoalKind.None;
        }

        private void OnShopRequested(ShopRequested message)
        {
            _requestedWindow = GuideGoalKind.BuySeeds;
        }

        private void OnBoardRequested(BoardRequested message)
        {
            _requestedWindow = GuideGoalKind.SeeBoard;
        }

        private void OnProduceShipped(ProduceShipped message)
        {
            _hasShipped |= message.Count > 0;
            _isDirty = true;
        }

        private void OnHotbarSlotChanged(HotbarSlotChanged message)
        {
            _isDirty = true;
        }

        private void OnFieldWorked(FieldWorked message)
        {
            _isDirty = true;
        }

        private void OnCoinsChanged(CoinsChanged message)
        {
            _isDirty = true;
        }

        private void OnQuestDelivered(QuestDelivered message)
        {
            _isDirty = true;
        }

        private void OnAnimalTouched(AnimalTouched message)
        {
            _isDirty = true;
        }

        private void OnDecorMoved(DecorMoved message)
        {
            _isDirty = true;
        }

        private void OnSeedChoiceRequested(SeedChoiceRequested message)
        {
            _newChoices++;
        }

        private void OnShipChoiceRequested(ShipChoiceRequested message)
        {
            _newChoices++;
        }

        // 버튼에 할 일이 떠 있는데 월드를 직접 눌렀다. 누를 곳은 버튼이다. 물은 쪽이 답이 왔는지 보므로 이 호출 안에서 알린다.
        private void OnWorldTapped(WorldTapped message)
        {
            if (!_ledger.IsOn || !IsPlayerFree || !_player.Offer.HasAction || _ledger.HasLine(GuideGoal.PressedLineId))
            {
                return;
            }

            _nudgeWait = 0f;
            _bus.Publish(new GuideNudge(GuideNudgeKind.Press));
        }

        private void OnGuideFarewellSeen(GuideFarewellSeen message)
        {
            if (_ledger.IsOn)
            {
                _ledger.MarkGoal(GuideGoal.FarewellId);
            }
        }

        // ------------------------------------------------------------------ 사실 모으기: 주인들의 상태를 GuideFacts 에 옮겨 적는다. 아무것도 바꾸지 않고 할당이 없다 (PrepareFacts 만 한 번 만든다)

        // 의뢰의 줄마다 그 아이템이 어디서 오는지. 에셋에서 나오므로 한 번만 찾는다.
        private void PrepareFacts()
        {
            _facts = new GuideFacts(_quest.EntryCount);
            _sources = new EntrySource[_quest.EntryCount];
            for (int i = 0; i < _sources.Length; i++)
            {
                _sources[i] = FindSource(_quest.GetItem(i));
                GuideQuestEntry entry = _facts.GetEntry(i);
                entry.Required = _quest.GetCount(i);
                entry.WildTarget = _sources[i].Wild == null
                    ? GuideTarget.None
                    : _sources[i].IsFish ? GuideTarget.FishingWater : GuideTarget.ForageSpot;
            }

            for (int i = 0; i < _catalog.ItemCount; i++)
            {
                ItemDefinition item = _catalog.GetItem(i);
                if (item != null && _wild.TryFindWild(item.Id, out _, out bool isFish) && isFish)
                {
                    _fish.Add(FindSource(item));
                }
            }

            _facts.RequiredQuestCoins = _quest.Coins;
            _freeSoil = new int[_worldDefinition.RegionCount];
            _isFieldInUse = new bool[_worldDefinition.RegionCount];
            _boardRegionId = FindRegionOf<QuestBoard>();
            _boxRegionId = FindRegionOf<ShippingBin>();
        }

        private string FindRegionOf<T>() where T : Interactable
        {
            for (int i = 0; i < _worldDefinition.RegionCount; i++)
            {
                RegionDefinition region = _worldDefinition.GetRegion(i);
                if (region.Prefab.TryFindInteractable(out T _))
                {
                    return region.Id;
                }
            }

            return null;
        }

        private EntrySource FindSource(ItemDefinition item)
        {
            var source = new EntrySource { Item = item };
            if (_wild.TryFindWild(item.Id, out WildItemDefinition wild, out bool isFish))
            {
                source.Wild = wild;
                source.IsFish = isFish;
                for (int i = 0; i < GameCalendar.SeasonCount; i++)
                {
                    source.Seasons = wild.IsInSeason((Season)i) ? GuideSeasons.Add(source.Seasons, (Season)i) : source.Seasons;
                }

                return source;
            }

            for (int i = 0; i < _catalog.ItemCount; i++)
            {
                ItemDefinition candidate = _catalog.GetItem(i);
                if (candidate != null && candidate.Kind == ItemKind.Seed && candidate.Crop != null && candidate.Crop.Produce == item)
                {
                    source.Seed = candidate;
                    source.Seasons = SeasonsOf(candidate.Crop);
                    break;
                }
            }

            return source;
        }

        private void ReadFacts()
        {
            Season season = _seasons.GetSeason(_day);
            _facts.Day = _day;
            _facts.IsRaining = _seasons.GetWeather(_day) == Weather.Rain;
            _facts.Coins = _economy.Coins;
            _facts.IsBoxFilled = _economy.ShippedCount > 0;
            _facts.HasShipped = _hasShipped || _facts.IsBoxFilled;
            _facts.HasOpenedShop = _hasOpenedShop;
            _facts.HasOpenedBoard = _hasOpenedBoard;
            _facts.HasGreeted = _residents.HasTalkedToAnyone();
            _facts.HasGifted = _residents.HasGiftedAnyone();
            _facts.NeighborsOutdoors = CountNeighborsOutdoors();
            ItemDefinition cheapest = _catalog.FindCheapestSeedSoldIn(season);
            _facts.CheapestSeedPrice = cheapest != null ? cheapest.BuyPrice : 0;
            _facts.IsCheapestSeedUseful = cheapest != null && cheapest.Crop != null && CanRipen(cheapest.Crop, cheapest.Crop.DaysToGrow);
            _facts.HasCheapestSeedRoom = cheapest != null && _inventory.CanAdd(cheapest, 1);
            _facts.CheapestSeeds = cheapest != null ? _inventory.CountOf(cheapest.Id) : 0;
            ReadQuest(season);
            ReadBag();
            ReadField();
            ReadSoil();
            ReadForage();
            _facts.IsAtHome = HereId() == _worldDefinition.HomeRegion.Id;
            _facts.PlacedFurniture = _decor.PieceCount;
            _facts.IsQuestComplete = _quests.IsComplete;
            _facts.AnimalCount = _ranch.AnimalCount;
            _facts.HasTendedAnimal = _ranch.HasEverTended();
            _facts.HasVisitedRanch = _hasVisitedRanch || _facts.HasTendedAnimal;
        }

        private void ReadQuest(Season season)
        {
            _facts.RemainingQuestCoins = _quest.Coins - _quests.DeliveredCoins;
            _facts.DeliveredTotal = _quests.DeliveredCoins;
            for (int i = 0; i < _sources.Length; i++)
            {
                EntrySource source = _sources[i];
                GuideQuestEntry entry = _facts.GetEntry(i);
                entry.Delivered = _quests.GetDelivered(i);
                entry.IsKept = _quests.IsKeeping(i);
                entry.InBag = _inventory.CountOf(source.Item.Id);
                entry.IsFoundNow = false;
                entry.Ripe = 0;
                entry.Growing = 0;
                entry.SellPrice = source.Item.SellPrice;
                entry.Seeds = 0;
                entry.SeedPrice = 0;
                entry.SeedCost = 0;
                entry.CanRipen = false;
                entry.HasSeedRoom = false;
                _facts.DeliveredTotal += entry.Delivered;
                int daysLeft = GuideSeasons.CountDaysLeft(source.Seasons, _day, _seasons.DaysPerSeason);
                if (source.Seed == null)
                {
                    entry.HasRoom = _inventory.CanAdd(source.Item, 1);
                    entry.DaysLeft = daysLeft;
                    continue;
                }

                CropDefinition crop = source.Seed.Crop;
                entry.HasRoom = _inventory.CanAdd(source.Item, crop.HarvestCount);
                entry.HasSeedRoom = _inventory.CanAdd(source.Seed, 1);
                entry.Seeds = _inventory.CountOf(source.Seed.Id);
                entry.SeedPrice = source.Seed.IsSoldIn(season) ? source.Seed.BuyPrice : 0;
                entry.SeedCost = source.Seed.BuyPrice;
                entry.CanRipen = daysLeft >= crop.DaysToGrow;

                // 심기를 시작할 수 있는 마지막 날까지다. 당근은 봄이 끝나기 사흘 전에 이미 늦다.
                entry.DaysLeft = daysLeft == GuideSeasons.Always ? daysLeft : daysLeft - crop.DaysToGrow;
            }
        }

        private void ReadBag()
        {
            _facts.PlantableSeeds = 0;
            _facts.ProduceInBag = 0;
            _facts.EmptySlots = 0;
            _facts.CanEmptyBag = false;
            _facts.FurnitureInBag = 0;
            _facts.HasRod = false;
            _facts.GoodsCoins = _economy.ShippedCoins;
            for (int i = 0; i < _inventory.SlotCount; i++)
            {
                int count = _inventory.GetCount(i);
                if (count < 1)
                {
                    _facts.EmptySlots++;
                    continue;
                }

                if (!_catalog.TryGetItem(_inventory.GetItemId(i), out ItemDefinition item))
                {
                    continue;
                }

                switch (item.Kind)
                {
                    case ItemKind.Produce:
                        _facts.ProduceInBag += count;
                        _facts.GoodsCoins += count * item.SellPrice;
                        _facts.CanEmptyBag = true;
                        break;
                    case ItemKind.Seed:
                        _facts.PlantableSeeds += item.Crop != null && CanRipen(item.Crop, item.Crop.DaysToGrow) ? count : 0;
                        _facts.CanEmptyBag = true;
                        break;
                    case ItemKind.Furniture:
                        _facts.FurnitureInBag += count;
                        _facts.CanEmptyBag = true;
                        break;
                    case ItemKind.FishingRod:
                        _facts.HasRod = true;
                        break;
                }
            }

            _facts.HasFishRoom = true;
            Season season = _seasons.GetSeason(_day);
            for (int i = 0; i < _fish.Count; i++)
            {
                _facts.HasFishRoom &= !GuideSeasons.Contains(_fish[i].Seasons, season) || _inventory.CanAdd(_fish[i].Item, 1);
            }

            CropDefinition leftover = _newGame.Crop;
            _facts.HasLeftoverRoom = leftover == null || _inventory.CanAdd(leftover.Produce, leftover.HarvestCount);
        }

        private void ReadField()
        {
            string here = HereId();
            _facts.GrowingCrops = 0;
            _facts.DryCrops = 0;
            _facts.DryHere = 0;
            _facts.PromisingCrops = 0;
            _facts.RipeCrops = 0;
            _facts.HasHarvestRoom = false;
            _facts.CropCoins = 0;
            for (int i = 0; i < _freeSoil.Length; i++)
            {
                RegionDefinition region = _worldDefinition.GetRegion(i);
                _freeSoil[i] = IsLocked(region.Id) ? 0 : region.GetSoilCellCount(_farm.Level);
                _isFieldInUse[i] = false;
            }

            for (int i = 0; i < _farm.PlotCount; i++)
            {
                FarmPlot plot = _farm.GetPlot(i);
                if (plot.HasCrop)
                {
                    ReadCrop(plot, here);
                }
            }

            _facts.LeftoverTotal = _newGame.CropRegion != null && _newGame.Crop != null ? _newGame.CropCellCount : 0;
            _facts.LeftoverRipe = 0;
            for (int i = 0; i < _facts.LeftoverTotal; i++)
            {
                _facts.LeftoverRipe += IsLeftover(_newGame.GetCropCell(i)) ? 1 : 0;
            }
        }

        private void ReadCrop(FarmPlot plot, string here)
        {
            int region = IndexOfRegion(plot.RegionId);
            if (region != GuidePick.NoIndex)
            {
                _freeSoil[region]--;
                _isFieldInUse[region] = true;
            }

            bool isRipe = _farm.IsMature(plot);
            bool isDry = !isRipe && !plot.IsWatered;
            _facts.RipeCrops += isRipe ? 1 : 0;
            _facts.GrowingCrops += isRipe ? 0 : 1;
            _facts.DryCrops += isDry ? 1 : 0;
            _facts.DryHere += isDry && plot.RegionId == here ? 1 : 0;
            if (!_catalog.TryGetCrop(plot.CropId, out CropDefinition crop))
            {
                return;
            }

            _facts.HasHarvestRoom |= isRipe && _inventory.CanAdd(crop.Produce, crop.HarvestCount);
            int daysToRipen = isRipe ? 0 : crop.DaysToGrow - plot.GrowthDays;
            if (!isRipe && !CanRipen(crop, daysToRipen))
            {
                return;
            }

            _facts.PromisingCrops++;
            _facts.CropCoins += crop.HarvestCount * crop.Produce.SellPrice;
            for (int i = 0; i < _sources.Length; i++)
            {
                if (IsCropOf(_sources[i], plot))
                {
                    GuideQuestEntry entry = _facts.GetEntry(i);
                    entry.Ripe += isRipe ? crop.HarvestCount : 0;
                    entry.Growing += isRipe ? 0 : crop.HarvestCount;
                }
            }
        }

        // 빈 흙을 어차피 날마다 가는 지역(집의 밭, 이미 무엇이 자라는 곳)의 것과 그 밖의 것으로 나눈다.
        private void ReadSoil()
        {
            string here = HereId();
            _facts.FreeSoil = 0;
            _facts.SpareSoil = 0;
            for (int i = 0; i < _freeSoil.Length; i++)
            {
                if (IsOwnField(i))
                {
                    _facts.FreeSoil += _freeSoil[i];
                }
                else
                {
                    _facts.SpareSoil += _freeSoil[i];
                }
            }

            int region = FindSoilRegion(here);
            _facts.IsSoilHere = region != GuidePick.NoIndex && _worldDefinition.GetRegion(region).Id == here;
            _facts.IsSpareSoilHere = _facts.IsSoilHere && !IsOwnField(region);
            _facts.IsBoxHere = _boxRegionId == here;
            _facts.IsErrandHere = _boardRegionId == here;
        }

        private bool IsOwnField(int region)
        {
            return _isFieldInUse[region] || _newGame.CropRegion == null || _worldDefinition.GetRegion(region).Id == _newGame.CropRegion.Id;
        }

        // 다음 씨앗을 심을 지역. 집의 밭에 다 못 심을 만큼 들고 있으면 넘치는 것은 지금 있는 곳에 심고, 그 밖에는 집의 밭이 먼저다.
        // 가까운 흙부터 가리키면 마을에 나온 김에 마을 흙에 심게 되고, 그 뒤로는 날마다 두 곳에 물을 줘야 한다 (S6 의 주행). 빈 흙이 없으면 NoIndex.
        private int FindSoilRegion(string here)
        {
            int home = _newGame.CropRegion != null ? IndexOfRegion(_newGame.CropRegion.Id) : GuidePick.NoIndex;
            int homeSoil = home != GuidePick.NoIndex ? _freeSoil[home] : 0;
            int current = IndexOfRegion(here);
            if (current != GuidePick.NoIndex && current != home && _freeSoil[current] > 0 && _facts.PlantableSeeds > homeSoil)
            {
                return current;
            }

            if (homeSoil > 0)
            {
                return home;
            }

            int best = GuidePick.NoIndex;
            for (int i = 0; i < _freeSoil.Length; i++)
            {
                if (_freeSoil[i] > 0 && (best == GuidePick.NoIndex || (_isFieldInUse[i] && !_isFieldInUse[best])))
                {
                    best = i;
                }
            }

            return best;
        }

        private int IndexOfRegion(string regionId)
        {
            for (int i = 0; i < _worldDefinition.RegionCount; i++)
            {
                if (_worldDefinition.GetRegion(i).Id == regionId)
                {
                    return i;
                }
            }

            return GuidePick.NoIndex;
        }

        private string HereId()
        {
            Region here = _world.CurrentRegion;
            return here != null ? here.Id : null;
        }

        private void ReadForage()
        {
            string here = HereId();
            _facts.ForageSpots = 0;
            _facts.ForageHere = 0;
            for (int spot = 0; spot < _wild.ForageSpotCount; spot++)
            {
                ItemDefinition item = _forage.GetItemAtSpot(spot);
                if (item == null || IsLocked(_wild.GetForageRegionId(spot)))
                {
                    continue;
                }

                if (!IsLeftForQuest(item, _wild.GetForageRegionId(spot)))
                {
                    _facts.ForageSpots++;
                    _facts.ForageHere += _wild.GetForageRegionId(spot) == here ? 1 : 0;
                }

                for (int i = 0; i < _sources.Length; i++)
                {
                    if (_sources[i].Item == item && IsOnTheWay(_wild.GetForageRegionId(spot)))
                    {
                        _facts.GetEntry(i).IsFoundNow = true;
                    }
                }
            }

            for (int i = 0; i < _sources.Length; i++)
            {
                if (_sources[i].IsFish)
                {
                    _facts.GetEntry(i).IsFoundNow = _facts.HasRod && IsOnTheWay(here) && GuideSeasons.Contains(_sources[i].Seasons, _seasons.GetSeason(_day));
                }
            }
        }

        // 게시판에 들르기 전이면 가는 길의 것까지, 들른 뒤에는 그 지역의 것만 줍고 낚는다. 집에 돌아와 모으면 그것을 내러 다시 가야 한다.
        // 가방에 자리가 하나뿐이면 더하다: 한 마리마다 하나는 게시판으로, 하나는 상자로 하루에 몇 번을 오간다.
        private bool IsOnTheWay(string regionId)
        {
            return regionId == _boardRegionId || _errandDay != _day;
        }

        // 게시판에 이미 다녀왔는데 여기 남은 의뢰의 것이다. 상자가 남기므로 팔 것이 아니고, 주우면 그것을 내러 다시 마을에 가게 된다.
        private bool IsLeftForQuest(ItemDefinition item, string regionId)
        {
            for (int i = 0; i < _sources.Length && !IsOnTheWay(regionId); i++)
            {
                if (_sources[i].Item == item)
                {
                    GuideQuestEntry entry = _facts.GetEntry(i);
                    return entry.IsKept && entry.InBag < entry.Remaining;
                }
            }

            return false;
        }

        private int CountNeighborsOutdoors()
        {
            int count = 0;
            for (int i = 0; i < _residents.ResidentCount; i++)
            {
                count += _residents.TryGetWhereabouts(i, _minute, out _, out bool isIndoors) && !isIndoors ? 1 : 0;
            }

            return count;
        }

        // 새 게임에 남은 작물의 칸에 그 작물이 아직 다 자란 채 서 있다.
        private bool IsLeftover(Vector2Int cell)
        {
            return _farm.TryGetPlot(_newGame.CropRegion.Id, cell, out FarmPlot plot)
                && plot.CropId == _newGame.Crop.Id && _farm.IsMature(plot);
        }

        // 의뢰를 마치기 전의 목장은 문이 잠겨 있다. 그 안의 꽃과 물을 가리키면 열리지 않는 문 앞에 세운다.
        private bool IsLocked(string regionId)
        {
            return !_quests.IsComplete && regionId == _ranchSettings.RegionId;
        }

        private static bool IsCropOf(EntrySource source, FarmPlot plot)
        {
            return source.Seed != null && source.Seed.Crop.Id == plot.CropId;
        }

        private bool CanRipen(CropDefinition crop, int daysToRipen)
        {
            return GuideSeasons.CanRipen(SeasonsOf(crop), _day, _seasons.DaysPerSeason, daysToRipen);
        }

        internal static int SeasonsOf(CropDefinition crop)
        {
            int seasons = 0;
            for (int i = 0; i < GameCalendar.SeasonCount; i++)
            {
                seasons = crop.CanGrowIn((Season)i) ? GuideSeasons.Add(seasons, (Season)i) : seasons;
            }

            return seasons;
        }

        // ------------------------------------------------------------------ 가리킬 곳 찾기: 대상이 지금 지역에 있으면 그 자리, 다른 지역에 있으면 그쪽으로 가는 문이다. 할당이 없다

        private void PointAt(GuidePick pick)
        {
            Vector3 position = default;
            float top = 0f;
            bool isExit = false;
            string regionId = null;
            bool hasTarget = pick.Target != GuideTarget.None && TryLocate(pick, out position, out top, out isExit, out regionId);
            if (hasTarget && !string.Equals(regionId, _stepRegionId, StringComparison.Ordinal))
            {
                // 여기의 일이 끝나고 다른 지역의 것이 남았다. 어디로 가는지 다시 보인다.
                _step += _stepRegionId != null ? 1 : 0;
                _stepRegionId = regionId;
            }

            _pointedKind = hasTarget && !isExit ? pick.Target : GuideTarget.None;
            bool isMuted = hasTarget && IsMuted(pick, isExit);
            float step = _settings.PointerStep;
            if (_step == _pointer.Step && hasTarget == _pointer.HasTarget && isExit == _pointer.IsExit && isMuted == _pointer.IsMuted
                && (position - _pointer.Position).sqrMagnitude < step * step)
            {
                return;
            }

            _pointer = new GuidePointerChanged(hasTarget, position, top, isExit, isMuted, _step);
            _bus.Publish(_pointer);
        }

        // 제안은 사건 없이 바뀐다 (걷는 동안). 달라졌을 때만 알린다.
        private void UpdateMute()
        {
            if (_pointer.HasTarget && IsMuted(_shown, _pointer.IsExit) != _pointer.IsMuted)
            {
                _pointer = new GuidePointerChanged(true, _pointer.Position, _pointer.Top, _pointer.IsExit, !_pointer.IsMuted, _step);
                _bus.Publish(_pointer);
            }
        }

        private bool IsMuted(GuidePick pick, bool isExit)
        {
            ActionOffer offer = _player.Offer;
            bool isAtTarget = offer.Slot != ActionSlot.Self && offer.Cell == _pointedCell;
            if (GuideCues.IsFishing(offer.Kind))
            {
                return true;
            }

            return !isExit
                && (GuideCues.IsOffered(pick.Target, offer.Kind, isAtTarget)
                    || (GuideCues.IsFieldWorkFirst(pick.Target, offer.Kind) && IsUnderfoot(_pointedCell)));
        }

        private bool IsUnderfoot(Vector2Int cell)
        {
            Region here = _world.CurrentRegion;
            return here != null && here.WorldToCell(_player.transform.position) == cell;
        }

        // regionId 는 대상이 있는 지역이다 (문을 가리킬 때는 문 너머).
        private bool TryLocate(GuidePick pick, out Vector3 position, out float top, out bool isExit, out string regionId)
        {
            Region here = _world.CurrentRegion;
            regionId = here.Id;
            top = 0f;
            if (pick.Target == GuideTarget.Neighbor)
            {
                return TryLocateNeighbor(here, out position, out top, out isExit, ref regionId);
            }

            bool hasPrevious = _pointedKind == pick.Target && _pointedRegionId == here.Id;
            Vector2 from = here.WorldToGrid(_player.transform.position) - new Vector2(HalfCell, HalfCell);
            var search = new GuideTargetSearch(here.Id, from, hasPrevious, _pointedCell, _settings.PointerSwitchCells);
            AddCandidates(pick, here, ref search);
            position = default;
            isExit = search.IsFound && !search.IsHere;
            if (!search.IsFound)
            {
                return false;
            }

            if (isExit)
            {
                regionId = search.RegionId;
                return TryLocateExit(here, regionId, out position, out top);
            }

            _pointedRegionId = here.Id;
            _pointedCell = search.Cell;
            position = here.CellToWorld(search.Cell);

            // 시설과 동물은 그림이 칸보다 크다. 그림의 윗변 위를 가리켜야 문패와 지붕을 덮지 않는다.
            Rect area = here.TryGetInteractableAt(search.Cell, out Interactable facility) ? here.TargetArea(facility) : here.CellArea(search.Cell);
            top = area.yMax;
            return true;
        }

        private static bool TryLocateExit(Region here, string regionId, out Vector3 position, out float top)
        {
            bool isFound = here.TryGetExitToward(regionId, out position);
            top = isFound ? here.CellArea(here.WorldToCell(position)).yMax : 0f;
            return isFound;
        }

        private void AddCandidates(GuidePick pick, Region here, ref GuideTargetSearch search)
        {
            switch (pick.Target)
            {
                case GuideTarget.LeftoverCrop:
                    for (int i = 0; i < _newGame.CropCellCount; i++)
                    {
                        if (IsLeftover(_newGame.GetCropCell(i)))
                        {
                            search.Add(_newGame.CropRegion.Id, _newGame.GetCropCell(i));
                        }
                    }

                    break;
                case GuideTarget.FreeSoil:
                    AddFreeSoil(here, ref search);
                    break;
                case GuideTarget.DryCrop:
                    AddDryCrops(ref search);
                    break;
                case GuideTarget.RipeCrop:
                    AddRipeCrops(ref search);
                    break;
                case GuideTarget.ShippingBox:
                    AddFacility<ShippingBin>(here, ref search);
                    break;
                case GuideTarget.Bed:
                    AddFacility<Bed>(here, ref search);
                    break;
                case GuideTarget.SeedShop:
                    AddFacility<SeedShop>(here, ref search);
                    break;
                case GuideTarget.Board:
                    AddFacility<QuestBoard>(here, ref search);
                    break;
                case GuideTarget.ForageSpot:
                    AddQuestForage(_sources[pick.Entry].Item, ref search);
                    break;
                case GuideTarget.FishingWater:
                    AddWater(_sources[pick.Entry].Wild, ref search);
                    break;
                case GuideTarget.Goods:
                    // 지금 지역에 난 것이 없으면 다른 지역의 꽃보다 여기의 물가다. 낚싯대가 없으면 꽃까지 간다.
                    AddForage(ref search);
                    if (!search.IsHere && _facts.HasRod)
                    {
                        AddWater(null, ref search);
                    }

                    break;
                case GuideTarget.Ranch:
                    search.Add(_ranchSettings.RegionId, default);
                    break;
                case GuideTarget.Animal:
                    for (int i = 0; i < _ranch.AnimalCount; i++)
                    {
                        if (!_ranch.IsTendedToday(i))
                        {
                            search.Add(_ranchSettings.RegionId, _ranchSettings.GetAnimalCell(i));
                        }
                    }

                    break;
            }
        }

        private void AddFreeSoil(Region here, ref GuideTargetSearch search)
        {
            int region = FindSoilRegion(here.Id);
            if (region != GuidePick.NoIndex)
            {
                AddFreeSoilIn(_worldDefinition.GetRegion(region), ref search);
            }
        }

        // 갈린 빈 흙이 있으면 그것이고 (바로 심는다), 없을 때만 맨흙이다.
        private void AddFreeSoilIn(RegionDefinition region, ref GuideTargetSearch search)
        {
            for (int i = 0; i < _farm.PlotCount; i++)
            {
                FarmPlot plot = _farm.GetPlot(i);
                if (!plot.HasCrop && plot.RegionId == region.Id)
                {
                    search.Add(plot.RegionId, plot.Cell);
                }
            }

            if (search.IsFound)
            {
                return;
            }

            int open = region.GetSoilCellCount(_farm.Level);
            for (int i = 0; i < open; i++)
            {
                Vector2Int cell = region.GetSoilCell(i);
                if (!_farm.TryGetPlot(region.Id, cell, out _))
                {
                    search.Add(region.Id, cell);
                }
            }
        }

        private void AddDryCrops(ref GuideTargetSearch search)
        {
            for (int i = 0; i < _farm.PlotCount; i++)
            {
                FarmPlot plot = _farm.GetPlot(i);
                if (plot.HasCrop && !plot.IsWatered && !_farm.IsMature(plot))
                {
                    search.Add(plot.RegionId, plot.Cell);
                }
            }
        }

        // 가방에 들어가는 것만이다. 안 들어가는 것을 가리키면 누를 때마다 가방이 가득 찼다는 말만 듣는다. 남은 것은 가방을 비운 뒤에 거둔다.
        private void AddRipeCrops(ref GuideTargetSearch search)
        {
            for (int i = 0; i < _farm.PlotCount; i++)
            {
                FarmPlot plot = _farm.GetPlot(i);
                if (plot.HasCrop && _farm.IsMature(plot) && (!_catalog.TryGetCrop(plot.CropId, out CropDefinition crop) || _inventory.CanAdd(crop.Produce, crop.HarvestCount)))
                {
                    search.Add(plot.RegionId, plot.Cell);
                }
            }
        }

        private void AddQuestForage(ItemDefinition wanted, ref GuideTargetSearch search)
        {
            for (int i = 0; i < _wild.ForageSpotCount; i++)
            {
                string regionId = _wild.GetForageRegionId(i);
                if (_forage.GetItemAtSpot(i) == wanted && IsOnTheWay(regionId) && !IsLocked(regionId))
                {
                    search.Add(regionId, _wild.GetForageCell(i));
                }
            }
        }

        private void AddForage(ref GuideTargetSearch search)
        {
            for (int i = 0; i < _wild.ForageSpotCount; i++)
            {
                ItemDefinition item = _forage.GetItemAtSpot(i);
                if (item != null && !IsLeftForQuest(item, _wild.GetForageRegionId(i)) && !IsLocked(_wild.GetForageRegionId(i)))
                {
                    search.Add(_wild.GetForageRegionId(i), _wild.GetForageCell(i));
                }
            }
        }

        private void AddWater(WildItemDefinition fish, ref GuideTargetSearch search)
        {
            for (int i = 0; i < _worldDefinition.RegionCount; i++)
            {
                RegionDefinition region = _worldDefinition.GetRegion(i);
                if (IsLocked(region.Id) || (fish != null && !fish.IsFoundIn(region.Id)))
                {
                    continue;
                }

                for (int j = 0; j < region.WaterCellCount; j++)
                {
                    search.Add(region.Id, region.GetWaterCell(j));
                }
            }
        }

        // 시설은 지역 프리팹에 있다. 지금 지역이면 떠 있는 인스턴스에서 자리를 읽는다 (넓힌 집은 침대가 다른 칸이다).
        private void AddFacility<T>(Region here, ref GuideTargetSearch search) where T : Interactable
        {
            if (here.TryFindInteractable(out T facility))
            {
                search.Add(here.Id, here.WorldToCell(facility.transform.position));
                return;
            }

            for (int i = 0; i < _worldDefinition.RegionCount; i++)
            {
                RegionDefinition region = _worldDefinition.GetRegion(i);
                if (region.Prefab.TryFindInteractable(out T _))
                {
                    search.Add(region.Id, default);
                }
            }
        }

        // 이웃은 칸이 아니라 선 자리를 따라간다. 가리키던 이웃이 아직 있으면 거리 차만큼 가깝게 친다.
        private bool TryLocateNeighbor(Region here, out Vector3 position, out float top, out bool isExit, ref string targetRegionId)
        {
            position = default;
            top = 0f;
            isExit = false;
            string elsewhere = null;
            int best = GuidePick.NoIndex;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < _residents.ResidentCount; i++)
            {
                if (_residents.TryGetPosition(i, out Vector3 candidate))
                {
                    float distance = Vector2.Distance(_player.transform.position, candidate);
                    distance -= i == _pointedNeighbor ? _settings.PointerSwitchCells : 0f;
                    if (distance < bestDistance)
                    {
                        best = i;
                        bestDistance = distance;
                        position = candidate;
                    }
                }
                else if (elsewhere == null && _residents.TryGetWhereabouts(i, _minute, out string regionId, out bool isIndoors)
                    && !isIndoors && regionId != here.Id)
                {
                    elsewhere = regionId;
                }
            }

            _pointedNeighbor = best;
            if (best != GuidePick.NoIndex)
            {
                top = here.TargetArea(_residents.GetResident(best)).yMax;
                return true;
            }

            isExit = elsewhere != null;
            targetRegionId = isExit ? elsewhere : targetRegionId;
            return isExit && TryLocateExit(here, elsewhere, out position, out top);
        }

        // 의뢰의 아이템 하나가 오는 곳. 작물이면 Seed 가, 들에서 나면 Wild 가 있다. 둘 다 없으면 안내가 시키지 않는 줄이다 (제철이 없어 얻을 수 없는 것으로 본다).
        private struct EntrySource
        {
            public ItemDefinition Item { get; set; }

            public ItemDefinition Seed { get; set; }

            public WildItemDefinition Wild { get; set; }

            public bool IsFish { get; set; }

            // 얻을 수 있는 계절의 묶음 (GuideSeasons).
            public int Seasons { get; set; }
        }
    }
}
