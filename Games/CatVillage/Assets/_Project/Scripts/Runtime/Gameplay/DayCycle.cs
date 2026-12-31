using System;
using System.IO;
using System.Threading;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.UI;
using CatGames.Cats;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Save;
using CatGames.Core.Scenes;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 하루를 맡는다. 시계를 돌리고, 하루의 끝에 닿으면 재우고, 앱을 꺼 둔 사이에 지난 날을 넘긴다.
    /// 시계를 멈추고 입력을 잠그는 열네 흐름(잠, 그동안, 가게, 대화, 게시판, 부엌, 일꾼 게시판, 가구 가게, 작업대, 도감, 축제, 설정, 지도, 넓히기)을 한 번에 하나씩 실행한다.
    /// 잠과 그동안은 검은 막 안에서 날을 넘기고, 밤처럼 어두운 방(NightBackdrop) 위의 정산 판(DaySummaryPanel)으로 끝난다 (M10h).
    /// 그 흐름에서 고양이는 침대 안에 보인다 (M10h): 고양이를 옮기지 않고 침대의 자는 자리(BedSleepSpot)를 켠다. 깨우는 곳은 흐름의 끝 하나다 (WakePlayer).
    /// </summary>
    public sealed class DayCycle : MonoBehaviour, ISaveable
    {
        private const string SaveSectionId = "clock";
        // 버전 2 (M11): 틈의 기준 시각 _awayAnchorUnix 가 늘었다. 버전 1 은 그 칸이 없어 0 으로 읽히고 뜻이 그대로다 (엔벨로프의 저장 시각이 기준).
        private const int SaveSectionVersion = 2;

        // 흐름에 넘기는 수. 잠은 "강제인가"(0 이 아니면 강제), 그동안과 건너뛰기는 넘길 날 수, 가게와 게시판과 부엌과 일꾼 게시판과 가구 가게와 작업대와 설정은 쓰지 않는다. 대화는 주민의 번호 (모르는 id 는 -1). 넓히기는 줄의 종류 (ExpansionKind).
        private const int NoArgument = 0;
        private const int ForcedArgument = 1;

        [SerializeField] private DaySettings _settings;
        [SerializeField] private WorldController _world;
        [SerializeField] private PlayerController _player;

        // 잠과 그동안의 흐름에서 플레이어 고양이를 잠든 모습으로 둔다.
        [SerializeField] private CatStateDriver _playerCat;
        [SerializeField] private ScreenFader _fader;

        // 정산 판의 바탕: 어두운 방과 꺼진 HUD (M10h). 끄는 것도 고양이를 깨우는 자리(RunFlow 의 끝)다.
        [SerializeField] private NightBackdrop _night;
        [SerializeField] private ModalPanel _sleepConfirm;
        [SerializeField] private DaySummaryPanel _daySummary;
        [SerializeField] private ShopPanel _shop;
        [SerializeField] private ResidentController _residents;
        [SerializeField] private SeasonSettings _seasons;
        [SerializeField] private QuestController _quests;
        [SerializeField] private CookingController _cooking;
        [SerializeField] private WorkController _work;
        [SerializeField] private DecorController _decor;
        [SerializeField] private AlmanacController _almanac;
        [SerializeField] private FestivalController _festival;
        [SerializeField] private SettingsPanel _settingsPanel;
        [SerializeField] private MapController _map;
        [SerializeField] private FarmController _farm;
        [SerializeField] private RanchController _ranch;
        [SerializeField] private AtelierController _atelier;

        private EventBus _bus;
        private SaveSystem _saves;
        private ISceneFlow _sceneFlow;
        private WallClock _wallClock;
        private GameClock _clock;
        private AwayTracker _away;
        private bool _isBusy;

        // 하루가 보였음(DayShown)을 이 씬에서 한 번이라도 냈는가. 처음 조작할 수 있게 된 때의 "들어옴" 은 한 번뿐이다.
        private bool _hasShownDay;

        // 잠든 고양이가 든 침대의 자는 자리 (M10h). 깨울 때 끈다. 침대가 없는 곳에서 잠들었으면 null 이고 고양이는 그 자리에 웅크린 제 그림이다.
        private BedSleepSpot _sleepSpot;
        private Vector3 _bedCenter;

        // 잠과 그동안의 흐름이 끝까지 갔으면 그 종류를 남긴다. 흐름이 입력을 푼 뒤에 DayShown 으로 낸다 (듣는 쪽이 그 자리에서 창을 열 수 있게).
        private bool _isDayShownPending;
        private DayShownKind _pendingDayShownKind;

        /// <summary>1 부터 세는 날짜.</summary>
        public int Day => _clock.Day;

        /// <summary>자정부터 센 분.</summary>
        public int MinuteOfDay => _clock.MinuteOfDay;

        /// <summary>잠·그동안·가게·대화·게시판·부엌·일꾼 게시판·가구 가게·작업대·도감·축제·설정·지도·넓히기의 흐름이 시작된 순간부터 끝날 때까지 true. 이 동안 시계가 멈추고 입력이 잠긴다.</summary>
        public bool IsBusy => _isBusy;

        public string SaveId => SaveSectionId;

        public int SaveVersion => SaveSectionVersion;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _saves = Services.Get<SaveSystem>();
            _sceneFlow = Services.Get<ISceneFlow>();
            _wallClock = Services.Get<WallClock>();
            _clock = new GameClock(_settings.WakeMinute, _settings.BedtimeMinute, _settings.SecondsPerGameMinute);

            // 틈은 엔벨로프의 저장 시각에서 세기 시작한다. 이 씬에서 첫 저장이 일어나기 전의 값이고, 저장이 없으면(새 게임) 0 이라 "본 적 없음"이 된다.
            // clock 섹션에 기준 시각이 있으면 아래의 복원이 그것으로 바꾼다. 섹션이 없거나, 버전 1 이거나, 복원이 던지면 저장 시각 그대로다.
            _away = new AwayTracker(_settings.AwayDaySeconds, _settings.MaxAwayDays);
            _away.Restart(_saves.SavedAtUnix);

            // 등록하는 이 호출 안에서 RestoreState 가 불린다. 그 전에 시계와 틈을 세는 것이 만들어져 있어야 한다.
            _saves.Register(this);
        }

        private void OnEnable()
        {
            _bus.Subscribe<SleepRequested>(OnSleepRequested);
            _bus.Subscribe<ShopRequested>(OnShopRequested);
            _bus.Subscribe<TalkRequested>(OnTalkRequested);
            _bus.Subscribe<BoardRequested>(OnBoardRequested);
            _bus.Subscribe<KitchenRequested>(OnKitchenRequested);
            _bus.Subscribe<WorkBoardRequested>(OnWorkBoardRequested);
            _bus.Subscribe<FurnitureShopRequested>(OnFurnitureShopRequested);
            _bus.Subscribe<CraftTableRequested>(OnCraftTableRequested);
            _bus.Subscribe<BookshelfRequested>(OnBookshelfRequested);
            _bus.Subscribe<FestivalBoothRequested>(OnFestivalBoothRequested);
            _bus.Subscribe<SettingsRequested>(OnSettingsRequested);
            _bus.Subscribe<MapRequested>(OnMapRequested);
            _bus.Subscribe<ExpansionRequested>(OnExpansionRequested);
        }

        private void Start()
        {
            PublishClock();
        }

        private void Update()
        {
            Advance(Time.deltaTime);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<SleepRequested>(OnSleepRequested);
            _bus.Unsubscribe<ShopRequested>(OnShopRequested);
            _bus.Unsubscribe<TalkRequested>(OnTalkRequested);
            _bus.Unsubscribe<BoardRequested>(OnBoardRequested);
            _bus.Unsubscribe<KitchenRequested>(OnKitchenRequested);
            _bus.Unsubscribe<WorkBoardRequested>(OnWorkBoardRequested);
            _bus.Unsubscribe<FurnitureShopRequested>(OnFurnitureShopRequested);
            _bus.Unsubscribe<CraftTableRequested>(OnCraftTableRequested);
            _bus.Unsubscribe<BookshelfRequested>(OnBookshelfRequested);
            _bus.Unsubscribe<FestivalBoothRequested>(OnFestivalBoothRequested);
            _bus.Unsubscribe<SettingsRequested>(OnSettingsRequested);
            _bus.Unsubscribe<MapRequested>(OnMapRequested);
            _bus.Unsubscribe<ExpansionRequested>(OnExpansionRequested);
        }

        private void OnDestroy()
        {
            _saves.Unregister(this);
        }

        /// <summary>
        /// 실제 시간을 흘린다. Update 가 매 프레임 Time.deltaTime 으로 부르는 것과 같은 경로이고 테스트가 시간을 넘길 때도 쓴다.
        /// 먼저 실제 시각의 틈을 본다. 넘길 날이 대기 중이고 한가하면 그 날들을 넘기고 돌아간다.
        /// 흐름(잠, 그동안, 가게, 대화, 게시판, 부엌, 일꾼 게시판, 가구 가게, 작업대, 도감, 축제, 설정, 지도)이나 지역 전환 중에는 그 밖의 일을 하지 않는다. 하루의 끝에 닿아 있으면 강제 취침을 요청한다.
        /// </summary>
        public void Advance(float seconds)
        {
            // 잠겨 있어도 전환 중이어도 매번 본다. 프레임이 돌던 시간이 한 번의 틈으로 쌓이지 않는다. 할당이 없다.
            _away.Observe(_wallClock.GetUtcNowUnix());

            if (_isBusy || _world.IsTransitioning)
            {
                return;
            }

            // 넘길 날은 한가해질 때까지 대기한다. 이 호출 안에서 날이 넘어가고 저장된다.
            if (_away.PendingDays > 0 && _world.CurrentRegion != null)
            {
                TryBeginFlow(Flow.Away, _away.TakePending());
                return;
            }

            // 들어와서 처음 조작할 수 있게 된 때다 (지역이 떴고, 흐름도 전환도 넘길 날도 없다). 들어오자마자 그동안이 돌았으면 그 끝이 이미 냈다.
            if (!_hasShownDay && _world.CurrentRegion != null)
            {
                PublishDayShown(DayShownKind.Entered);
            }

            if (_clock.Tick(seconds))
            {
                PublishClock();
            }

            // 이벤트 한 번이 아니라 상태를 매번 확인한다. 흐름이 실패로 끝나도 다음 호출에서 다시 요청된다.
            if (_clock.IsDayOver)
            {
                _bus.Publish(new SleepRequested(true));
            }
        }

        /// <summary>
        /// 날짜와 분을 바로 바꾸고 ClockChanged 를 발행한다. 범위를 벗어난 값은 잘라 넣는다. 테스트와 디버그용이다.
        /// 하루의 끝도 새 날의 시작도 내지 않으므로 작물이 자라지 않고 계절의 정리와 비도 일어나지 않는다.
        /// </summary>
        public void SetTime(int day, int minuteOfDay)
        {
            _clock.Set(day, minuteOfDay);
            PublishClock();
        }

        /// <summary>
        /// 앱을 꺼 둔 것처럼 days 일을 넘긴다. "그동안" 흐름과 같은 길이다: 날마다 하루의 끝과 새 날의 시작을 내고,
        /// 집에서 깨어나고, 저장하고, 그동안 화면을 띄운다. 오프라인의 상한(MaxAwayDays)은 적용하지 않는다.
        /// whileAway 가 true 면 자리를 비운 사이에 지난 날로 알린다 (계절이 바뀌어도 밭을 정리하지 않는다. 오프라인과 같다).
        /// false 면 깨어서 맞은 날로 알려 계절의 첫날마다 밭이 정리된다 (디버그 메뉴가 쓴다).
        /// 다른 흐름이나 지역 전환 중이거나 아직 지역이 뜨지 않았으면 아무것도 하지 않고 false 다.
        /// days 가 1 보다 작으면 ArgumentOutOfRangeException. 에디터의 디버그 메뉴와 테스트용이다.
        /// </summary>
        public bool SkipAhead(int days, bool whileAway)
        {
            if (days < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(days));
            }

            if (_world.CurrentRegion == null)
            {
                return false;
            }

            return TryBeginFlow(whileAway ? Flow.Away : Flow.Skip, days);
        }

        public string CaptureState()
        {
            // 기준 시각은 들고 있지 않고 저장할 때마다 계산한다: 마지막으로 본 시각 − 아직 넘기지 않은 날 × 하루.
            // 창이 떠 있어 날을 넘기지 못한 채 저장돼도(주기 저장, 일시정지, 타이틀로) 그 날이 여기 실리고, 날을 넘기면 저절로 "지금"이 된다.
            return JsonUtility.ToJson(new ClockSaveData(_clock.Day, _clock.MinuteOfDay, _away.AnchorUnix));
        }

        public void RestoreState(int version, string json)
        {
            // 여기서 던지면 SaveSystem.Register 가 기록하고, 시계는 기본값으로 남고, 원본 파일은 덮어쓰기 전에 보존된다.
            // 잘못된 JSON 이면 FromJson 이 던진다.
            ClockSaveData data = JsonUtility.FromJson<ClockSaveData>(json);
            if (data == null)
            {
                throw new InvalidDataException("clock 섹션이 비어 있다");
            }

            // 이 게임은 1 보다 작은 날짜를 쓰지 않는다. JsonUtility 는 타입이 어긋난 값을 조용히 0 으로 만들므로 여기서 걸러 낸다.
            if (data.Day < GameClock.FirstDay)
            {
                throw new InvalidDataException("clock 섹션의 날짜가 1 보다 작다: " + data.Day);
            }

            // 분과 날짜의 상한은 에셋 수치가 바뀌면 정상 저장도 벗어날 수 있다. 던지지 않고 잘라 넣는다.
            _clock.Set(data.Day, data.MinuteOfDay);
            if (_clock.Day != data.Day || _clock.MinuteOfDay != data.MinuteOfDay)
            {
                CatLog.Warn("[DayCycle] ClockClamped: 저장된 시각이 범위를 벗어나 잘라 넣었다", this);
            }

            RestoreAwayAnchor(data.AwayAnchorUnix);
        }

        // 틈을 어디서부터 셀지를 저장된 기준 시각으로 바꾼다 (clock 버전 2). 날짜와 분을 읽은 뒤에 부른다.
        // 기준 시각은 창을 연 채 쌓인 날까지 담고 있어, 저장한 뒤 앱이 꺼져도 Title 을 다녀와도 그 날을 잃지 않는다.
        // 파일 쓰기가 실패해 엔벨로프의 저장 시각이 낡았어도 메모리의 섹션은 새 기준을 담고 있어 플레이한 시간을 틈으로 세지 않는다.
        // 0 은 "없음"이다 (버전 1, 또는 한 번도 보기 전에 한 저장). 그때는 Awake 가 정한 엔벨로프의 저장 시각 그대로다.
        // 미래의 값은 Observe 가 0 일로 센다 (시계를 되돌린 것과 같다).
        // 기준 시각 때문에 던지지 않는다 (ADR 0002 의 예외): 던지면 날짜와 분까지 버려져 1 일로 돌아간다. 주인이 쓰지 않는 음수는 경고하고 저장 시각으로 물러난다.
        private void RestoreAwayAnchor(long anchorUnix)
        {
            if (anchorUnix == 0L)
            {
                return;
            }

            if (anchorUnix < 0L)
            {
                CatLog.Warn("[DayCycle] AwayAnchorIgnored: 저장된 틈의 기준 시각이 음수라 저장 시각에서 센다: " + anchorUnix, this);
                return;
            }

            _away.Restart(anchorUnix);
        }

        private void OnSleepRequested(SleepRequested message)
        {
            TryBeginFlow(Flow.Sleep, message.IsForced ? ForcedArgument : NoArgument);
        }

        private void OnShopRequested(ShopRequested message)
        {
            TryBeginFlow(Flow.Shop, NoArgument);
        }

        private void OnTalkRequested(TalkRequested message)
        {
            // 모르는 id 는 -1 이고 TalkAsync 가 곧바로 끝난다.
            TryBeginFlow(Flow.Talk, _residents.IndexOf(message.ResidentId));
        }

        private void OnBoardRequested(BoardRequested message)
        {
            TryBeginFlow(Flow.Board, NoArgument);
        }

        private void OnKitchenRequested(KitchenRequested message)
        {
            TryBeginFlow(Flow.Kitchen, NoArgument);
        }

        private void OnWorkBoardRequested(WorkBoardRequested message)
        {
            TryBeginFlow(Flow.Work, NoArgument);
        }

        private void OnFurnitureShopRequested(FurnitureShopRequested message)
        {
            TryBeginFlow(Flow.FurnitureShop, NoArgument);
        }

        private void OnCraftTableRequested(CraftTableRequested message)
        {
            TryBeginFlow(Flow.Craft, NoArgument);
        }

        private void OnBookshelfRequested(BookshelfRequested message)
        {
            TryBeginFlow(Flow.Almanac, NoArgument);
        }

        private void OnFestivalBoothRequested(FestivalBoothRequested message)
        {
            TryBeginFlow(Flow.Festival, NoArgument);
        }

        private void OnSettingsRequested(SettingsRequested message)
        {
            TryBeginFlow(Flow.Settings, NoArgument);
        }

        private void OnMapRequested(MapRequested message)
        {
            // 지도의 주인이 지금 열 수 없다고 하면(낚시 중) 버린다. 다른 흐름과 전환은 TryBeginFlow 가 버린다.
            if (!_map.CanOpen)
            {
                return;
            }

            TryBeginFlow(Flow.Map, NoArgument);
        }

        // 잠그는 곳은 여기 하나다. 확인과 잠금 사이에 await 가 없어 두 흐름이 함께 뜰 수 없다.
        // 다른 흐름이나 지역 전환 중이면 요청을 버린다 (줄 세우지 않는다).
        private bool TryBeginFlow(Flow flow, int argument)
        {
            if (_isBusy || _world.IsTransitioning)
            {
                return false;
            }

            // 입력을 끄면 조종 걸음과 누른 채 반복이 멈추고 드리운 줄이 거둬진다.
            _isBusy = true;
            _player.enabled = false;

            // 첫 await 까지는 이 호출 안에서 돈다.
            RunFlow(flow, argument);
            return true;
        }

        private void OnExpansionRequested(ExpansionRequested message)
        {
            TryBeginFlow(Flow.Expansion, (int)message.Kind);
        }

        // 열네 흐름의 공통 진입점. 핸들러 열과 Advance 가 같은 길로 시작하고 누구도 끝을 기다릴 수 없어 값을 돌려주지 않는다.
        // 그래서 예외는 전부 여기서 잡아 기록한다. TryBeginFlow 만 부른다. 다른 곳에서 부르면 잠그지 않은 흐름이 생긴다.
        private async void RunFlow(Flow flow, int argument)
        {
            // 파괴된 뒤에는 읽을 수 없으므로 첫 await 전에 지역 변수에 담는다.
            CancellationToken token = destroyCancellationToken;
            try
            {
                switch (flow)
                {
                    case Flow.Sleep:
                        await SleepAsync(argument != NoArgument, token);
                        break;
                    case Flow.Away:
                    case Flow.Skip:
                        // 둘은 같은 길이다. 새 날을 "자리를 비운 사이의 날"로 알리는가만 다르다.
                        await AwayAsync(argument, flow == Flow.Away, token);
                        break;
                    case Flow.Shop:
                        // Close 가 눌릴 때까지 기다린다.
                        await _shop.ShowAsync(token);
                        break;
                    case Flow.Talk:
                        // 가방과 호감도는 이 호출 안에서 바뀌고, 그 뒤 대사 창이 닫힐 때까지 기다린다.
                        await _residents.TalkAsync(argument, _clock.Day, token);
                        break;
                    case Flow.Board:
                        // Close 가 눌릴 때까지 기다린다. 납품은 그 사이에 QuestController 가 버스로 받는다.
                        await _quests.ShowBoardAsync(token);
                        break;
                    case Flow.Kitchen:
                        // Close 가 눌릴 때까지 기다린다. 조리는 그 사이에 CookingController 가 버스로 받는다.
                        await _cooking.ShowKitchenAsync(token);
                        break;
                    case Flow.Work:
                        // Close 가 눌릴 때까지 기다린다. 배정은 그 사이에 WorkController 가 버스로 받는다.
                        await _work.ShowBoardAsync(token);
                        break;
                    case Flow.FurnitureShop:
                        // Close 가 눌릴 때까지 기다린다. 구매는 그 사이에 DecorController 가 버스로 받는다.
                        await _decor.ShowShopAsync(token);
                        break;
                    case Flow.Craft:
                        // Close 가 눌릴 때까지 기다린다. 제작은 그 사이에 DecorController 가 버스로 받는다.
                        await _decor.ShowCraftAsync(token);
                        break;
                    case Flow.Almanac:
                        // Close 가 눌릴 때까지 기다린다. 탭 바꾸기는 그 사이에 AlmanacController 가 버스로 받는다.
                        await _almanac.ShowAsync(token);
                        break;
                    case Flow.Festival:
                        // 열려 있으면 Close 가 눌릴 때까지 기다린다. 아니면 안내만 내고 곧바로 끝난다.
                        await _festival.ShowAsync(token);
                        break;
                    case Flow.Settings:
                        // Close 가 눌릴 때까지 기다린다. 언어를 고르는 일은 그 사이에 창이 스스로 한다.
                        // 타이틀로를 확인하고 닫혔으면 잠근 채로 저장하고 Title 로 간다 (풀지 않는다: 씬이 내려가며 함께 사라진다).
                        if (await _settingsPanel.ShowAsync(token))
                        {
                            await LeaveToTitleAsync(token);
                        }

                        break;
                    case Flow.Map:
                        // Close 가 눌릴 때까지, 다른 지역을 골랐으면 그 전환이 끝날 때까지 기다린다. 그동안 시계가 멈춰 건너뛰기에 시간이 들지 않는다.
                        await _map.ShowAsync(_clock.MinuteOfDay, token);
                        break;
                    case Flow.Expansion:
                        // "넓히기"나 "나중에"가 눌릴 때까지 기다린다. 샀으면 그 줄의 주인이 창이 닫힌 그 호출 안에서 값을 치르고 넓히고 저장한다.
                        await ShowExpansionAsync((ExpansionKind)argument, token);
                        break;
                }
            }
            catch (OperationCanceledException)
            {
                // 흐름 도중 씬이 내려갔다. 할 일이 없다.
            }
            catch (Exception exception)
            {
                CatLog.Exception(exception, this);
                if (_fader != null)
                {
                    // 검은 화면에 갇히지 않게 바로 걷는다. 길이가 0 이면 그 자리에서 끝난다.
                    await _fader.FadeAsync(0f, 0f);
                }
            }
            finally
            {
                // 푸는 곳은 여기 하나다. 흐름이 어떻게 끝나든 지난다.
                if (this != null)
                {
                    _isBusy = false;

                    // 정산까지 간 흐름은 밤이 이미 걷혀 있어 아무 일도 없다. 도중에 끝난 흐름은 여기서 어둠과 꺼진 HUD 를 되돌린다.
                    if (_night != null)
                    {
                        _night.Hide();
                    }

                    if (_player != null)
                    {
                        _player.enabled = true;
                    }

                    // 잠과 그동안은 밝아진 뒤 여기서 깬다. 다른 흐름은 잠들지 않았으니 그대로다.
                    WakePlayer();

                    // 끝까지 간 잠과 그동안만 남겨 둔다 (확인에서 아니오, 예외, 취소는 남기지 않는다). 입력이 풀린 뒤라 듣는 쪽이 흐름을 열 수 있다.
                    // 창이 떠 있는 사이 넘길 날이 또 쌓였으면 내지 않는다: 다음 Advance 가 곧바로 "그동안"으로 넘기므로 이 아침은 보이지 않고, 그 흐름의 끝이 아침 하나를 낸다.
                    if (_isDayShownPending)
                    {
                        _isDayShownPending = false;
                        if (_away.PendingDays == 0)
                        {
                            PublishDayShown(_pendingDayShownKind);
                        }
                    }
                }
            }
        }

        // 그 줄의 주인에게 확인 창을 맡긴다. 주인이 없는 줄이면 ArgumentOutOfRangeException (RunFlow 가 기록하고 잠금을 푼다).
        private Awaitable ShowExpansionAsync(ExpansionKind kind, CancellationToken token)
        {
            switch (kind)
            {
                case ExpansionKind.Farm:
                    return _farm.ShowExpandAsync(token);
                case ExpansionKind.Ranch:
                    return _ranch.ShowExpandAsync(token);
                case ExpansionKind.Atelier:
                    return _atelier.ShowExpandAsync(token);
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "주인이 없는 넓히기 줄이다");
            }
        }

        // 확인 -> 검어짐 -> 하루 넘김과 저장 -> 밤의 방 -> 정산 -> 아침. 위에서 아래로 한 번 읽으면 하루의 끝이다.
        private async Awaitable SleepAsync(bool isForced, CancellationToken token)
        {
            if (!isForced && !await _sleepConfirm.ShowAsync(token))
            {
                return;
            }

            // 어두워지는 동안과 다시 밝아지는 동안 고양이는 잔다. 흐름이 끝나면(RunFlow) 깬다.
            // 스스로 누웠으면 선 자리의 그림이 사라지고 침대에 내려앉는다. 어두워지는 것과 함께 돌고, 그 전에 기다리지 않는다.
            // 24:00 에 쓰러졌으면 있던 자리에서 몸을 만 채 검어진다 (집이 아닐 수 있다).
            SetPlayerAsleep(true);
            if (!isForced)
            {
                TuckIntoBed(true);
            }

            _bus.Publish(new SleepStarted(isForced));
            await _fader.FadeAsync(1f, _settings.SleepFadeSeconds, token);

            // 날을 넘기기 전에 HUD 를 끈다: 밤사이 온 알림(가방에 든 것, 안내)이 정산 뒤까지 기다린다.
            _night.Show();
            DaySummary summary = EndDay(isForced);

            // 가려진 사이다. 쓰러진 고양이는 깨는 칸으로 옮겨진 뒤 여기서 침대에 든다 (스스로 누웠으면 이미 들어 있다). 정산이 뜰 때는 어느 길이든 침대 안이다.
            TuckIntoBed(false);
            await ShowSummaryAsync(summary, token);
            QueueDayShown(DayShownKind.Slept);
        }

        // 검어짐 -> 날 넘김과 저장 -> 밤의 방 -> "그동안" 판 -> 아침. 돌아온 첫 프레임이라 어두워지는 연출이 없다.
        private async Awaitable AwayAsync(int days, bool whileAway, CancellationToken token)
        {
            // 길이가 0 이라 이 줄 안에서 화면이 검어지고 탭이 막힌다. 이미 끝난 것을 받아만 두고 아래에서 기다린다.
            Awaitable blackout = _fader.FadeAsync(1f, 0f, token);

            // 밝아질 때 침대 안에서 자고 있다가 흐름이 끝나면(RunFlow) 깬다.
            SetPlayerAsleep(true);
            _night.Show();

            // 날 넘기기와 저장이 Advance 를 부른 그 호출 안에서 끝난다. 첫 await 가 언제 이어지는지에 기대지 않는다.
            DaySummary summary = SkipDays(days, whileAway);

            // 깨는 칸으로 옮겨진 뒤다. 화면은 이미 검어 침대에 드는 모습은 보이지 않는다.
            TuckIntoBed(false);
            await blackout;
            await ShowSummaryAsync(summary, token);

            // 넘긴 날이 여럿이어도 아침은 하나다.
            QueueDayShown(DayShownKind.Away);
        }

        // 검은 막 -> 밤의 방 -> 정산 판 -> 아침 (M10h). 잠, 억지 잠, 그동안이 함께 쓴다. 날은 이미 넘어갔고 저장은 디스크에 있다: 여기서 앱이 꺼져도 잃는 것이 없다.
        private async Awaitable ShowSummaryAsync(DaySummary summary, CancellationToken token)
        {
            // 침대에 든 고양이 곁에 달빛을 둔다 (M10h S8c). 침대가 없는 곳 (깨는 칸으로 옮기지 못했다) 은 달빛 없이 고른 밤이다.
            if (_sleepSpot != null)
            {
                _night.LightBed(_bedCenter);
            }

            // 날을 넘기고 집을 새로 띄운 프레임은 길다. 한 프레임을 넘겨 그 길이가 걷히는 시간을 먹지 않게 한다.
            await Awaitable.NextFrameAsync(token);
            await _fader.FadeAsync(0f, _settings.NightRevealSeconds, token);
            _bus.Publish(new DaySummaryShown(summary));
            await _daySummary.ShowAsync(summary, _settings.ClockStepMinutes, _seasons.DaysPerSeason, token);
            await _night.LiftAsync(_settings.MorningSeconds, token);
        }

        // 저장 -> 어두워짐 -> Title (M10d R4). 저장이 먼저다: 씬이 내려가면 주인들이 등록을 풀어 담을 것이 없다.
        // 파일 쓰기가 실패해도(Save 가 false) 간다. 담은 섹션은 SaveSystem 의 메모리에 남아 같은 실행의 이어하기가 그것을 읽는다.
        // 같은 내용을 2 초 안에 다시 쓰지 않는 것도 false 지만 그때는 파일이 이미 같다.
        // 틈을 세던 것(마지막으로 본 시각, 창을 연 채 쌓인 날)은 이 저장의 clock 섹션에 기준 시각으로 실린다 (M11. M10d R5 의 AwayHandoff 를 대신한다).
        // 다시 연 Game 의 DayCycle 이 거기서부터 세어, 쌓인 날은 창을 Close 로 닫았을 때처럼 그동안 화면과 함께 넘어간다.
        // 이 저장 뒤에 이 씬이 더 보는 틈(어두워지는 동안)은 버려져도 된다: 다시 연 Game 이 저장된 기준부터 한 번에 다시 센다.
        private async Awaitable LeaveToTitleAsync(CancellationToken token)
        {
            _saves.Save();
            await _fader.FadeAsync(1f, _settings.SleepFadeSeconds, token);
            await _sceneFlow.LoadAsync(SceneNames.Title);
        }

        // await 가 없는 동기 구간이다. 상태가 반쯤 바뀐 채로 저장될 틈이 없다.
        private DaySummary EndDay(bool isForced)
        {
            var summary = new DaySummary(_clock.Day, _clock.MinuteOfDay, isForced);
            _bus.Publish(new DayEnded(summary));
            if (isForced)
            {
                // 실패하면 WorldController 가 오류를 남긴다. 그 자리에서 다음 날을 맞는 쪽이 24:00 에 갇히는 것보다 낫다.
                _world.PlaceAtWakeSpot();
            }

            _clock.StartNextDay();

            // 날짜가 넘어간 직후, 저장 전이다. 계절의 정리와 새 날의 비가 같은 저장에 실린다.
            _bus.Publish(new DayStarted(_clock.Day, summary, whileAway: false));
            PublishClock();
            _saves.Save();
            return summary;
        }

        // 앱을 꺼 둔 사이의 days 일을 한꺼번에 넘긴다. 날마다 새 날의 시작도 낸다. await 가 없는 동기 구간이다. 끝나면 집의 침대 옆, 일어나는 시각이다.
        // whileAway 는 새 날의 시작에 그대로 싣는다. true 면 밭이 계절의 정리를 건너뛴다.
        private DaySummary SkipDays(int days, bool whileAway)
        {
            DaySummary summary = DaySummary.CreateAway(_clock.Day, _clock.MinuteOfDay, days);
            for (int i = 0; i < days; i++)
            {
                // 날마다 하루의 끝과 새 날의 시작을 한 번씩 낸다. 같은 정산에 실으므로 같은 라벨의 수는 합쳐진다.
                _bus.Publish(new DayEnded(summary));
                _clock.StartNextDay();
                _bus.Publish(new DayStarted(_clock.Day, summary, whileAway));
            }

            // 실패하면 WorldController 가 오류를 남긴다. 이미 집이면 지역을 다시 만들지 않고 자리만 옮긴다.
            _world.PlaceAtWakeSpot();
            PublishClock();

            // 적용한 직후 저장한다. 다시 켜면 그 뒤의 틈만 센다.
            _saves.Save();
            return summary;
        }

        // 씬이 내려가는 중이면 고양이가 먼저 파괴됐을 수 있다.
        private void SetPlayerAsleep(bool isAsleep)
        {
            if (_playerCat != null)
            {
                _playerCat.SetAsleep(isAsleep);
            }
        }

        // 잠든 고양이를 지금 지역의 침대 안에 보인다 (M10h): 침대의 자는 자리에 그 털의 자는 그림을 켜고 고양이의 제 그림을 끈다.
        // 고양이의 자리(뿌리)는 건드리지 않는다. 그래서 날 넘기기와 저장이 이것과 상관없고, 동기 구간 밖에서만 부른다.
        // settles 가 true 면 내려앉는 연출을 한다 (스스로 누운 때). 이미 들어 있으면 아무 일도 없다.
        // 지금 지역에 침대가 없으면(집 밖에서 쓰러진 직후, 깨는 칸으로 옮기지 못한 때) 고양이는 그 자리에 웅크린 채다.
        private void TuckIntoBed(bool settles)
        {
            if (_playerCat == null || _sleepSpot != null)
            {
                return;
            }

            Region region = _world.CurrentRegion;
            if (region == null || !region.TryFindInteractable(out Bed bed) || bed.SleepSpot == null)
            {
                return;
            }

            _sleepSpot = bed.SleepSpot;

            // 침대는 제 칸의 가운데에 있다. 정산 때의 달빛이 여기서 번진다.
            _bedCenter = bed.transform.position;
            _sleepSpot.Show(_playerCat.Animator.Poses.GetSprite(CatPose.Sleep), settles);
            _playerCat.SetPictureHidden(true);
        }

        // 깨우는 곳은 여기 하나다 (RunFlow 의 끝. 확인에서 아니오로 끝난 흐름도, 예외로 끝난 흐름도 지난다). 침대의 자는 자리를 끄고 고양이의 제 그림을 켠다.
        // 잠들었던 고양이는 제자리에서 한 번 통 튀고 방 쪽(아래)을 본다: 침대를 본 채 깨면 동작 버튼이 다시 "자기"다. 바라보는 방향은 저장에 없다.
        // 그 앞 칸에 가구가 놓여 있어도 버튼은 "집기" 가 아니다 (PlayerController.FaceOnWaking).
        // 씬이 내려가는 중이면 고양이와 지역이 먼저 파괴됐을 수 있다.
        private void WakePlayer()
        {
            if (_sleepSpot != null)
            {
                _sleepSpot.Hide();
            }

            _sleepSpot = null;
            if (_playerCat == null)
            {
                return;
            }

            bool wasAsleep = _playerCat.IsAsleep;
            _playerCat.SetPictureHidden(false);
            _playerCat.SetAsleep(false);
            if (!wasAsleep)
            {
                return;
            }

            // 입력이 풀린 뒤라 방향을 받는다 (잠긴 동안의 Face 는 아무 일도 하지 않는다).
            // 플레이어가 고른 방향이 아니므로, 스스로 걷거나 돌아볼 때까지 앞 칸에 놓인 가구는 집으라고 하지 않는다 (M10h S8).
            if (_player != null)
            {
                _player.FaceOnWaking(Vector2Int.down);
            }

            _playerCat.Animator.Nudge(_settings.WakeHopHeight, 0f, _settings.WakeHopSeconds);
        }

        private void PublishClock()
        {
            _bus.Publish(new ClockChanged(_clock.Day, _clock.MinuteOfDay));
        }

        // 흐름의 마지막 줄에서 부른다. 내는 것은 RunFlow 가 입력을 푼 뒤다.
        private void QueueDayShown(DayShownKind kind)
        {
            _isDayShownPending = true;
            _pendingDayShownKind = kind;
        }

        private void PublishDayShown(DayShownKind kind)
        {
            _hasShownDay = true;
            _bus.Publish(new DayShown(kind, _clock.Day, _clock.MinuteOfDay));
        }

        private enum Flow
        {
            Sleep,
            Away,

            // 그동안과 같은 길이다. 넘긴 날을 깨어서 맞은 날로 알린다 (SkipAhead 만 쓴다).
            Skip,
            Shop,
            Talk,
            Board,
            Kitchen,
            Work,
            FurnitureShop,
            Craft,
            Almanac,
            Festival,
            Settings,
            Map,
            Expansion,
        }
    }
}
