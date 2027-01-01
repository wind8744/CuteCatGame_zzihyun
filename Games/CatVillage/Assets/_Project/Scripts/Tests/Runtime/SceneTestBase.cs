using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core.Settings;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Save;
using CatGames.Haptics;
using NUnit.Framework;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 모든 PlayMode 픽스처의 부모. 테스트마다 빈 임시 세이브 폴더의 SaveSystem 과 테스트의 Now 를 읽는 WallClock 을
    /// 씬보다 먼저 Services 에 올리고, 끝나면 씬의 오브젝트를 전부 파괴해 이전 씬의 구독자와 흐름을 끊는다.
    /// 어떤 테스트도 실제 저장 폴더와 기기의 시계를 읽지 않는다.
    /// </summary>
    public abstract partial class SceneTestBase
    {
        /// <summary>테스트용 시계의 시작 값 (UTC 유닉스 초).</summary>
        protected const long StartUnixSeconds = 1800000000L;

        /// <summary>시계가 흐르는지 볼 때 쓰는 배속. 한 프레임에 게임 6분을 넘지 않는다.</summary>
        protected const float FastTimeScale = 8f;

        protected const string HudCanvasName = "UI_Hud";
        protected const string StickZoneName = "UI_Stick";
        protected const string ActionButtonName = "UI_ActionButton";
        protected const string SleepConfirmName = "UI_SleepConfirm";
        protected const string DaySummaryName = "UI_DaySummary";
        protected const string PrimaryButtonName = "PrimaryButton";

        /// <summary>대사 창의 "주기" 버튼 이름 (빌더와 같다).</summary>
        protected const string DialogueGiveName = "GiveButton";
        protected const string SecondaryButtonName = "SecondaryButton";

        // UI_Hud 아래의 핫바와 안내.
        protected const string HotbarName = "Hotbar";
        protected const string NoticeName = "Notice";

        // 접는 핫바의 지금 든 것 한 칸(칸과 꺾쇠를 덮은 버튼)과 펼친 판.
        protected const string HotbarToggleName = "Toggle";
        protected const string HotbarPanelName = "Panel";
        protected const string HotbarHeldName = "Held";

        // 지역 프리팹의 Grid 아래에 있는 밭 그림 층. FarmTileNameAt 에 넘긴다.
        protected const string FarmSoilLayerName = "FarmSoil";
        protected const string FarmCropsLayerName = "FarmCrops";

        // 지역 프리팹의 Grid 아래에 있는 바닥 층과 장애물 층. TerrainTileNameAt 에 넘긴다.
        protected const string GroundLayerName = "Ground";
        protected const string ObstaclesLayerName = "Obstacles";

        // 지금 계절에 심을 수 없는 씨앗을 썼을 때의 안내.
        protected const string OutOfSeasonText = "Out of season";

        // UI_Hud 아래의 날씨 판(시계의 왼쪽)과 떨어지는 무늬의 부모(첫 자식). 무늬는 WeatherOverlay/Pattern 이다.
        protected const string WeatherName = "Weather";
        protected const string WeatherOverlayName = "WeatherOverlay";

        // LoadGameWithFarm 과 WriteSeededSave 가 심는 시각 (1일째 10:00).
        protected const int SeededDay = 1;
        protected const int SeededMinute = 600;

        // UI_Hud 아래의 재화 표시와 가게 창. 가게 창의 줄은 UI_Shop/Content/Window/Row<번호> 다.
        protected const string CoinsName = "Coins";

        // 출하 상자의 물음과 답 사이에 두는 틈의 여유 (초).
        private const float ShipConfirmGapMarginSeconds = 0.05f;
        protected const string ShopName = "UI_Shop";
        protected const string ShopContentName = "Content";
        protected const string ShopWindowName = "Window";
        protected const string CloseButtonName = "CloseButton";
        protected const string BuyButtonName = "BuyButton";
        protected const string BuyManyButtonName = "BuyManyButton";
        protected const string ShopRowNamePrefix = "Row";

        // UI_Hud 아래의 대사 창과 그 판, 주민 셋의 id (고양이의 코드 이름).
        protected const string DialogueName = "UI_Dialogue";
        protected const string DialogueWindowName = "Window";
        protected const string MochiId = "Mochi";
        protected const string NabiId = "Nabi";
        protected const string KkamiId = "Kkami";

        // 낚시의 안내 둘과, 가방에 자리가 없을 때의 안내.
        protected const string CaughtText = "Caught a fish!";
        protected const string EscapedText = "It got away";
        protected const string BagFullNoticeText = "Bag is full";

        // 정산 패널이 그동안 화면으로 열렸을 때의 제목.
        protected const string AwayTitle = "While you were away";

        // UI_Hud 아래의 게시판 창과 그 Deliver 버튼. Close 버튼은 가게와 같은 CloseButtonName 이다.
        protected const string QuestBoardName = "UI_QuestBoard";
        protected const string DeliverButtonName = "DeliverButton";

        // 납품의 안내 글자. NoticeHud 의 글자와 같다.
        protected const string DeliveredText = "Delivered!";
        protected const string NothingToDeliverText = "Nothing to deliver";
        protected const string CoinsLastText = "Items first, then coins";
        protected const string BarnRestoredText = "Barn restored!";

        // UI_Hud 아래의 요리 창과 줄마다의 Cook 버튼, Eat 버튼. Close 버튼은 가게와 같은 CloseButtonName 이다.
        protected const string KitchenName = "UI_Kitchen";
        protected const string CookButtonName = "CookButton";
        protected const string EatButtonName = "EatButton";

        // 요리를 만들었을 때의 안내. NoticeHud 의 글자와 같다.
        protected const string CookedText = "Cooked!";

        // UI_Hud 아래의 먹은 표시.
        protected const string FedName = "Fed";

        // 요리를 먹었을 때와 오늘 이미 먹었을 때의 안내. NoticeHud 의 글자와 같다.
        protected const string EatenText = "Yum! Speed up";
        protected const string AlreadyFedText = "Already ate today";

        // 비싼 요리를 먹기 전에 한 번 더 물을 때의 안내. NoticeHud 의 글자와 같다.
        protected const string EatConfirmText = "Tap again to eat";

        // UI_Hud 아래의 일꾼 창과 그 Take 버튼. Close 버튼은 가게와 같은 CloseButtonName 이다.
        protected const string WorkName = "UI_Work";
        protected const string TakeButtonName = "TakeButton";

        // 일을 맡겼을 때의 안내. NoticeHud 의 글자와 같다.
        protected const string HiredText = "Starts tomorrow";

        // 받는 상자의 것을 가방에 넣었을 때의 안내의 앞부분 (뒤에 옮긴 수가 붙는다). NoticeHud 의 글자와 같다.
        protected const string GotPrefix = "Got ";

        // 지역 프리팹의 Grid 아래에 있는 꾸미기 그림 층. DecorTileNameAt 이 쓴다.
        protected const string DecorLayerName = "Decor";

        // 길이 막혀 가구를 놓지 못했을 때의 안내. NoticeHud 의 글자와 같다.
        protected const string CantPlaceText = "Can't place here";

        // 가구 창 (가게와 작업대가 함께 쓴다).
        protected const string FurnitureName = "UI_Furniture";
        protected const string OrderButtonName = "OrderButton";

        // NoticeHud 가 가구를 샀을 때와 만들었을 때 띄우는 글자와 같다.
        protected const string BoughtText = "Bought!";
        protected const string CraftedText = "Crafted!";

        // NoticeHud 가 집을 넓힐지 한 번 더 물을 때와 넓혔을 때 띄우는 글자와 같다.
        protected const string ExpandConfirmText = "Tap again to expand";
        protected const string HomeExpandedText = "Home expanded!";

        // 씬의 루트 Pets 와, NoticeHud 가 애완동물의 탭에 띄우는 글자 (수가 붙는 것은 앞부분).
        protected const string PetsRootName = "Pets";
        protected const string PetHungryText = "It looks hungry";
        protected const string PetLikedPrefix = "It likes that! ";
        protected const string PetBefriendedText = "New friend!";
        protected const string PetBefriendedHomeText = "New friend! At home";
        protected const string PetFedPrefix = "Nom! Hearts ";
        protected const string PetAlreadyFedText = "Already fed today";
        protected const string PetNotFoodText = "It won't eat that";
        protected const string PetSulkingText = "Sulking. Feed it";
        protected const string PetFollowsText = "Follows you now";
        protected const string PetStaysText = "Stays home now";
        protected const string PetHeartsPrefix = "Hearts ";

        // 축제 창과 HUD 의 깃발, 창의 버튼과 칸·줄의 이름 (칸과 줄은 뒤에 번호가 붙는다).
        protected const string FestivalName = "UI_Festival";
        protected const string FestivalFlagName = "Festival";
        protected const string EnterButtonName = "EnterButton";
        protected const string FestivalEntryNamePrefix = "Entry";
        protected const string FestivalPrizeNamePrefix = "Prize";
        protected const string FestivalResultNamePrefix = "Result";

        // NoticeHud 가 축제의 안내에 띄우는 글자 (전날 안내는 축제의 이름 뒤에 FairTomorrowSuffix).
        protected const string FairOverText = "Fair is over";
        protected const string FairOpensText = "Opens at 10:00";
        protected const string NoTicketsText = "Not enough tickets";
        protected const string FairTomorrowSuffix = " tomorrow";

        private const int TestFrameRate = 60;
        private const string TestDevicePrefix = "Test";

        // 씬의 루트 Fishing 아래에 있는 찌와, 찌 아래의 느낌표.
        private const string BobberName = "Bobber";
        private const string AlertName = "Alert";

        // 씬의 루트 Foraging 아래에 있는 채집물의 그림 (Spot<번호>).
        private const string SpotNamePrefix = "Spot";

        // Ranch 아래의 동물과 산출물. 꺼진 채로 저장되므로 이름으로 찾는다.
        private const string AnimalNamePrefix = "Animal";
        private const string ProductNamePrefix = "Product";

        // 씬이 옛것이면 농사의 컴포넌트가 없다. 그때 무엇을 해야 하는지 단언 메시지에 붙인다.
        // UI_QuestBoard 아래에서 창의 자식까지의 길.
        private const string BoardWindowPath = "Content/Window/";

        // Village 의 게시판 앞. 게시판 (6, 17) 의 바로 아래 칸이다.
        private const string QuestStartRegionId = "Village";
        private const int QuestStartCellX = 6;
        private const int QuestStartCellY = 16;

        // UI_Kitchen 아래에서 창의 줄까지의 길 (뒤에 줄 번호가 붙는다).
        private const string KitchenRowPath = "Content/Window/Row";

        // 핫바의 칸의 이름 (뒤에 칸 번호가 붙는다).
        private const string HotbarSlotNamePrefix = "Slot";

        // 집의 화덕 앞. 화덕 (6, 6) 의 바로 아래 칸이다.
        private const int KitchenStartCellX = 6;
        private const int KitchenStartCellY = 5;

        // UI_Work 아래에서 창의 줄까지의 길 (뒤에 줄 번호가 붙는다)과 줄 안의 버튼의 이름 (뒤에 열 번호가 붙는다).
        private const string WorkRowPath = "Content/Window/Row";
        private const string WorkCellNamePrefix = "Cell";

        // SnapshotBag 이 칸마다 적는 "id:수" 의 구분자.
        private const string BagSnapshotSeparator = ":";

        // WriteWorkSave 가 스스로 심는 섹션의 id 와, economyJson 을 주지 않았을 때의 재화.
        private const string ClockSectionId = "clock";
        private const string WorldSectionId = "world";
        private const string InventorySectionId = "inventory";
        private const string EconomySectionId = "economy";
        private const string ResidentsSectionId = "residents";
        private const int WorkSeededCoins = 100;

        // DecorWarningCount 가 세는 경고의 머리와, 가구의 타일 이름의 머리 (뒤에 아이템 id 가 붙는다).
        private const string DecorLogPrefix = "[Decor] ";
        private const string FurnitureTilePrefix = "TILE_Furniture";

        // 가구 창의 줄: UI_Furniture 아래의 이 경로에 줄 번호를 붙인다. 가게의 제목과 작업대의 제목.
        private const string FurnitureRowPath = "Content/Window/Row";
        private const string FurnitureShopTitle = "Furniture";
        private const string FurnitureCraftTitle = "Craft";

        // Pets 아래의 애완동물 오브젝트. 꺼진 채로 저장되므로 이름으로 찾는다.
        private const string PetNamePrefix = "Pet";

        // 도감 창의 탭 버튼의 이름 (뒤에 탭 번호가 붙는다).
        private const string AlmanacTabNamePrefix = "Tab";

        // 도감 창의 기념 가구를 받는 버튼의 이름.
        private const string AlmanacClaimButtonName = "ClaimButton";

        // 축제 창의 칸과 줄을 찾는 길 (뒤에 번호가 붙는다).
        private const string FestivalEntryPath = "Content/Window/EntryRoot/Entry";
        private const string FestivalResultPath = "Content/Window/ResultRoot/Result";
        private const string FestivalPrizePath = "Content/Window/Prize";
        private const string FestivalResultNameChild = "Name";
        private const string FestivalResultScoreChild = "Score";
        private const string FestivalResultRewardChild = "Reward";
        private const string FestivalResultRewardLabelChild = "Label";
        private const string ResultLineSeparator = " ";

        private const string RebuildHint = ". 빌더를 다시 돌렸는가 (PlaceholderWorldBuilder.Build 가 Game 씬에 넣는다)";

        /// <summary>축제 부스의 칸 (마을의 오른쪽 집 벽).</summary>
        protected readonly Vector2Int BoothCell = new Vector2Int(33, 17);

        /// <summary>부스의 앞 칸. 여기서 위를 보고 동작하면 부스를 쓴다.</summary>
        protected readonly Vector2Int BoothFrontCell = new Vector2Int(33, 16);

        // 화면을 가리는 막(ScreenFader)의 CanvasGroup. BindGame 이 찾아 둔다.
        private CanvasGroup _faderGroup;

        // ISystemLanguageSource 가 돌려주는 기기 언어. 테스트는 영어 기기에서 돈다. UseDeviceLanguage 가 바꾼다.
        private SystemLanguage _deviceLanguage = SystemLanguage.English;

        // 씬의 주민 오브젝트 (꺼진 것 포함). BindGame 이 찾아 둔다.
        private Resident[] _residentObjects;

        /// <summary>이 테스트의 세이브 폴더. 테스트가 끝나면 지운다.</summary>
        protected string SaveDirectory { get; private set; }

        /// <summary>SaveSystem 과 WallClock 이 읽는 시계 (UTC 유닉스 초). 테스트가 직접 민다.</summary>
        protected long Now { get; set; }

        protected WorldController World { get; private set; }

        protected DayCycle Cycle { get; private set; }

        protected PlayerController Player { get; private set; }

        protected CatMover Mover { get; private set; }

        protected ModalPanel SleepConfirm { get; private set; }

        /// <summary>정산 판의 뜨고 닫힘 (글과 배치의 도우미는 SceneTestBase.Summary.cs).</summary>
        protected ModalPanel SummaryPanel { get; private set; }

        /// <summary>밭의 주인.</summary>
        protected FarmController Farm { get; private set; }

        /// <summary>가방(= 핫바에 보이는 것)의 주인.</summary>
        protected InventoryController Bag { get; private set; }

        protected HotbarHud Hotbar { get; private set; }

        protected NoticeHud Notice { get; private set; }

        /// <summary>Game 씬의 AutoSave. 주기 저장을 넘기거나 SaveNow 를 부를 때 쓴다.</summary>
        protected AutoSave Saver { get; private set; }

        /// <summary>재화와 출하 상자의 주인.</summary>
        protected EconomyController Economy { get; private set; }

        /// <summary>가게 창. 루트는 늘 켜져 있고 내용만 켰다 꺼진다.</summary>
        protected ShopPanel Shop { get; private set; }

        /// <summary>시계 옆의 재화 표시.</summary>
        protected CoinsHud CoinsDisplay { get; private set; }

        /// <summary>호감도의 주인. 주민을 놓고 걷게 하고 대화를 실행한다.</summary>
        protected ResidentController Residents { get; private set; }

        /// <summary>대사 창. 씬에는 꺼진 채로 있다.</summary>
        protected ModalPanel DialoguePanel { get; private set; }

        /// <summary>화면 위 가운데의 시계 표시.</summary>
        protected ClockHud ClockDisplay { get; private set; }

        /// <summary>씬이 쓰는 계절과 날씨의 수치 (SO_SeasonSettings_Main).</summary>
        protected SeasonSettings Seasons { get; private set; }

        /// <summary>시계 왼쪽의 날씨 표시. 떨어지는 무늬도 이것이 켜고 민다.</summary>
        protected WeatherHud WeatherDisplay { get; private set; }

        /// <summary>낚시의 주인.</summary>
        protected FishingController Fishing { get; private set; }

        /// <summary>씬이 쓰는 낚시와 채집의 수치 (SO_WildSettings_Main).</summary>
        protected WildSettings Wilds { get; private set; }

        /// <summary>찌 (Fishing/Bobber). 드리우지 않았으면 꺼져 있다.</summary>
        protected GameObject Bobber { get; private set; }

        /// <summary>찌 위의 느낌표 (Fishing/Bobber/Alert). 입질 중에만 켜져 있다.</summary>
        protected GameObject Alert { get; private set; }

        /// <summary>채집의 주인.</summary>
        protected ForageController Forage { get; private set; }

        /// <summary>의뢰의 주인.</summary>
        protected QuestController Quests { get; private set; }

        /// <summary>게시판 창. 루트는 늘 켜져 있다.</summary>
        protected QuestBoardPanel Board { get; private set; }

        /// <summary>목장의 주인.</summary>
        protected RanchController Ranch { get; private set; }

        /// <summary>목장의 자리 표 (SO_RanchSettings_Main). 씬이 참조해 올라와 있는 것을 찾는다.</summary>
        protected RanchSettings RanchData { get; private set; }

        /// <summary>공방의 주인 (M11b).</summary>
        protected AtelierController Atelier { get; private set; }

        /// <summary>요리의 주인.</summary>
        protected CookingController Cooking { get; private set; }

        /// <summary>요리 창. 루트는 늘 켜져 있다.</summary>
        protected KitchenPanel Kitchen { get; private set; }

        /// <summary>레시피의 목록과 요리의 수치 (SO_CookingSettings_Main). 씬이 참조해 올라와 있는 것을 찾는다.</summary>
        protected CookingSettings CookingData { get; private set; }

        /// <summary>시계 줄의 먹은 표시. 루트는 늘 켜져 있다.</summary>
        protected FedHud FedDisplay { get; private set; }

        /// <summary>일꾼의 주인.</summary>
        protected WorkController Work { get; private set; }

        /// <summary>일꾼 창. 루트는 늘 켜져 있다.</summary>
        protected WorkPanel WorkWindow { get; private set; }

        /// <summary>일꾼의 수치 (SO_WorkSettings_Main). 씬이 참조해 올라와 있는 것을 찾는다.</summary>
        protected WorkSettings WorkData { get; private set; }

        /// <summary>집 꾸미기의 주인.</summary>
        protected DecorController Decor { get; private set; }

        /// <summary>가구와 집의 지도의 수치 (SO_DecorSettings_Main). 씬이 참조해 올라와 있는 것을 찾는다.</summary>
        protected DecorSettings DecorData { get; private set; }

        /// <summary>가구 창 (가게와 작업대가 함께 쓴다).</summary>
        protected FurniturePanel FurnitureWindow { get; private set; }

        /// <summary>애완동물의 주인.</summary>
        protected PetController Pets { get; private set; }

        /// <summary>애완동물의 표와 수치 (SO_PetSettings_Main). 씬이 참조해 올라와 있는 것을 찾는다.</summary>
        protected PetSettings PetData { get; private set; }

        /// <summary>도감의 주인. 빌더가 Game 씬의 Almanac 루트에 넣는다.</summary>
        protected AlmanacController Almanac { get; private set; }

        /// <summary>도감 창 (UI_Almanac). 루트는 늘 켜져 있고 내용만 꺼져 있다.</summary>
        protected AlmanacPanel AlmanacWindow { get; private set; }

        /// <summary>도감의 분류 표 (SO_AlmanacSettings_Main). 씬이 참조해 올라와 있는 것을 찾는다.</summary>
        protected AlmanacSettings AlmanacData { get; private set; }

        /// <summary>축제의 주인. 빌더가 Game 씬의 Festival 루트에 넣는다.</summary>
        protected FestivalController Festival { get; private set; }

        /// <summary>축제 창 (UI_Festival). 루트는 늘 켜져 있고 내용만 꺼져 있다.</summary>
        protected FestivalPanel FestivalWindow { get; private set; }

        /// <summary>HUD 윗줄의 축제 깃발. 축제 날에만 판이 켜진다.</summary>
        protected FestivalHud FestivalFlag { get; private set; }

        /// <summary>축제의 설정 (SO_FestivalSettings_Main). 씬이 참조해 올라와 있는 것을 찾는다.</summary>
        protected FestivalSettings FestivalData { get; private set; }

        /// <summary>
        /// 이 테스트가 시작된 뒤에 난 "[Decor] " 경고(LogType.Warning)의 수. LogAssert.Expect 로 기대한 경고도 센다.
        /// 경고는 기대하지 않아도 테스트가 실패하지 않으므로, "경고가 없다"는 이 수가 0 임을 단언해서 본다.
        /// </summary>
        protected int DecorWarningCount { get; private set; }

        /// <summary>
        /// 화면을 가리는 막의 투명도 (ScreenFader 의 CanvasGroup.alpha). 걷혀 있으면 0, 다 가렸으면 1.
        /// BindGame 이 막을 찾아 두고 없으면 실패한다.
        /// </summary>
        protected float FaderAlpha => _faderGroup.alpha;

        /// <summary>고양이가 지금 밟고 있는 칸.</summary>
        protected Vector2Int PlayerCell => World.CurrentRegion.WorldToCell(Player.transform.position);

        [UnitySetUp]
        public IEnumerator PrepareIsolatedRun()
        {
            // 꾸미기의 경고를 센다. 끝낼 때 뗀다 (쌍으로).
            DecorWarningCount = 0;
            Application.logMessageReceived += OnLogMessageReceived;

            // Boot 씬을 거쳤는지에 따라 프레임 속도가 달라지지 않게 고정한다.
            Application.targetFrameRate = TestFrameRate;
            Time.timeScale = 1f;
            Now = StartUnixSeconds;
            SaveDirectory = Path.Combine(
                Application.temporaryCachePath, "PlayModeTests", Guid.NewGuid().ToString("N"));

            // 이전 테스트가 바꾼 기기 언어를 이 테스트로 가져오지 않는다.
            _deviceLanguage = SystemLanguage.English;

            // 이전 테스트가 끼운 가짜 진동도 마찬가지다. 다음 진입점이 에디터의 것(내지 못한다)을 올린다.
            Services.Unregister<IHaptics>();
            RestartSaveSystem();
            yield break;
        }

        [UnityTearDown]
        public IEnumerator CleanUpIsolatedRun()
        {
            Application.logMessageReceived -= OnLogMessageReceived;

            // 정리하기 전에 읽어 둔다: 테스트가 끝난 시점에 올라 있는 SaveSystem 이 읽고 쓰는 파일.
            string registeredPath = Services.TryGet(out SaveSystem saves) ? saves.FilePath : null;
            string settingsPath = Services.TryGet(out DeviceSettings settings) ? settings.FilePath : null;

            Time.timeScale = 1f;
            RemoveTestDevices();
            RestoreControlInput();
            yield return PlayModeTestHelpers.DestroySceneObjects();
            if (Directory.Exists(SaveDirectory))
            {
                Directory.Delete(SaveDirectory, true);
            }
            else if (File.Exists(SaveDirectory))
            {
                // 쓰기 실패를 만들려고 폴더 자리에 파일을 둔 테스트가 있다.
                File.Delete(SaveDirectory);
            }

            // 정리를 끝낸 뒤에 단언한다. 여기서 실패해도 다음 테스트는 깨끗한 상태에서 시작한다.
            Assert.IsNotNull(registeredPath, "테스트가 끝났을 때 SaveSystem 이 등록돼 있지 않았다");
            Assert.IsTrue(
                registeredPath.StartsWith(SaveDirectory, StringComparison.Ordinal),
                "테스트가 끝났을 때 이 테스트의 임시 폴더가 아닌 SaveSystem 이 올라 있었다: " + registeredPath);

            // 기기 설정도 실제 저장 폴더가 아닌 임시 폴더(또는 파일 없는 휘발 설정)여야 한다.
            Assert.IsTrue(
                settingsPath == null || settingsPath.StartsWith(SaveDirectory, StringComparison.Ordinal),
                "테스트가 끝났을 때 이 테스트의 임시 폴더가 아닌 기기 설정이 올라 있었다: " + settingsPath);

            // 다음 테스트가 이 테스트의 언어를 물려받지 않게 고른 언어와 초기화를 버린다.
            ResetLanguage();
        }

        /// <summary>
        /// 같은 폴더를 다시 읽는 새 SaveSystem 으로 바꿔 끼운다. 등록이 비는 순간이 없다.
        /// 이 테스트의 Now 를 읽는 WallClock 도 함께 갈아 끼운다.
        /// </summary>
        protected SaveSystem RestartSaveSystem()
        {
            // 씬의 주인들은 Awake 에서 받은 시계를 계속 쓴다. 둘 다 이 테스트의 Now 를 읽는다.
            Services.Unregister<WallClock>();
            Services.Register(new WallClock(() => Now));

            var saves = new SaveSystem(SaveDirectory, () => Now);
            Services.Unregister<SaveSystem>();
            Services.Register(saves);

            // 기기 언어와 기기 설정도 같은 꼴로 갈아 끼운다. 설정은 게임 저장과 다른 폴더의 파일이다.
            Services.Unregister<ISystemLanguageSource>();
            Services.Register<ISystemLanguageSource>(new FixedLanguageSource(_deviceLanguage));
            // 소리 재생기는 만들 때 받은 기기 설정의 음량을 따른다. 설정과 함께 버리고, 다음 씬의 진입점이 새로 만든다.
            PlayModeTestHelpers.ReleaseSoundPlayer();
            Services.Unregister<DeviceSettings>();
            Services.Register(new DeviceSettings(
                new SaveSystem(Path.Combine(SaveDirectory, GameServices.SettingsFolderName), () => Now)));

            // 앱을 새로 켠 것처럼 다음 진입점이 시작 언어를 다시 고르게 한다.
            ResetLanguage();
            return saves;
        }

        /// <summary>
        /// 고른 언어와 언어의 초기화를 버린다. 다음 씬의 진입점이 시작 언어 선택기를 다시 돌린다 (앱을 새로 켠 것).
        /// Relaunch 가 "껐다 켜도 남는다"의 테스트가 되는 까닭이다.
        /// </summary>
        private static void ResetLanguage()
        {
            LocalizationSettings.Instance.ResetState();
        }

        /// <summary>
        /// 다른 기기 언어를 보는 테스트가 씬을 열기 전에 부르는 유일한 길. 기기 언어를 바꿔 끼우고 시작 언어를 다시 고르게 한다.
        /// </summary>
        protected void UseDeviceLanguage(SystemLanguage language)
        {
            _deviceLanguage = language;
            Services.Unregister<ISystemLanguageSource>();
            Services.Register<ISystemLanguageSource>(new FixedLanguageSource(_deviceLanguage));
            ResetLanguage();
        }

        /// <summary>기기의 진동을 바꿔 끼운다. 씬을 열기 전에 부르면 그 씬이 이것을 쓴다. 에디터의 기본은 진동을 못 내는 기기라 설정 창에 진동 줄이 없다.</summary>
        protected static void UseHaptics(IHaptics haptics)
        {
            Services.Unregister<IHaptics>();
            Services.Register(haptics);
        }

        /// <summary>테스트가 화면의 언어를 바꾸는 길 (SelectedLocale 에 대입). 그 언어의 Locale 이 없으면 실패한다.</summary>
        protected void SelectLocale(string code)
        {
            Locale locale = LocalizationSettings.AvailableLocales.GetLocale(code);
            Assert.IsNotNull(locale, "Locale 이 없다: " + code);
            LocalizationSettings.SelectedLocale = locale;
        }

        /// <summary>
        /// 앱을 처음 켠 것처럼 Services 를 비우고, 이 테스트의 임시 폴더를 읽는 SaveSystem 과 테스트의 시계만 다시 올린다.
        /// 테스트는 Services.Clear() 를 직접 부르지 않고 이 메서드를 쓴다 (비운 채로 씬을 불러오면 실제 저장 폴더의 것이 등록된다).
        /// </summary>
        protected SaveSystem ResetServicesForColdStart()
        {
            PlayModeTestHelpers.ReleaseSoundPlayer();
            Services.Clear();
            return RestartSaveSystem();
        }

        /// <summary>
        /// 앱을 껐다 켠 것을 흉내 낸다: 씬의 오브젝트를 저장 없이 파괴하고, 같은 폴더를 다시 읽고, 씬을 불러온다.
        /// 깨진 파일을 읽으면 오류 로그가 나므로 테스트 본문에서 부른다.
        /// </summary>
        protected IEnumerator Relaunch(string sceneName)
        {
            yield return PlayModeTestHelpers.DestroySceneObjects();
            RestartSaveSystem();
            if (sceneName == SceneNames.Game)
            {
                yield return LoadGame();
            }
            else
            {
                yield return PlayModeTestHelpers.LoadScene(sceneName);
            }
        }

        /// <summary>
        /// [정지] 시계의 자연 진행을 멈춘다 (Time.timeScale = 0). 씬을 불러오기 전에 부른다.
        /// 페이드와 패널은 실제 시간과 프레임으로 돌므로 흐름은 그대로 진행된다. 고양이는 걷지 못한다.
        /// </summary>
        protected static void FreezeTime()
        {
            Time.timeScale = 0f;
        }

        /// <summary>Game 씬을 불러오고 BindGame 까지 한다.</summary>
        protected IEnumerator LoadGame()
        {
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Game);
            yield return BindGame();
        }

        /// <summary>[정지] 로 Game 씬을 불러온다 (FreezeTime 뒤 LoadGame).</summary>
        protected IEnumerator LoadGameFrozen()
        {
            FreezeTime();
            yield return LoadGame();
        }

        /// <summary>
        /// 이미 떠 있는 Game 씬에서 World, Cycle, Player, Mover, Farm, Bag, Hotbar, Notice, Saver, Economy, Shop, CoinsDisplay,
        /// Residents, ClockDisplay, Seasons, WeatherDisplay, Fishing, Wilds, Bobber, Alert, Forage, Quests, Board, Ranch, RanchData, Atelier, Cooking, Kitchen, CookingData, FedDisplay, Work, WorkWindow, WorkData, Decor, DecorData, Pets, PetData, Almanac, AlmanacWindow, AlmanacData, Festival, FestivalWindow, FestivalFlag, FestivalData, 화면을 가리는 막, 두 패널과 DialoguePanel 을 찾고 첫 지역이 뜰 때까지 기다린다. 하나라도 없으면 실패한다.
        /// </summary>
        protected IEnumerator BindGame()
        {
            World = Object.FindAnyObjectByType<WorldController>();
            Cycle = Object.FindAnyObjectByType<DayCycle>();
            Player = Object.FindAnyObjectByType<PlayerController>();
            Assert.IsNotNull(World, "게임 씬에 WorldController 가 없다");
            Assert.IsNotNull(Cycle, "게임 씬에 DayCycle 이 없다");
            Assert.IsNotNull(Player, "게임 씬에 PlayerController 가 없다");
            Mover = Player.GetComponent<CatMover>();

            // 농사의 컴포넌트는 빌더가 씬에 넣는다. 씬이 옛것이면 모든 PlayMode 테스트가 여기서 멈춘다.
            Farm = Object.FindAnyObjectByType<FarmController>();
            Bag = Object.FindAnyObjectByType<InventoryController>();
            Hotbar = Object.FindAnyObjectByType<HotbarHud>();
            Notice = Object.FindAnyObjectByType<NoticeHud>();
            Saver = Object.FindAnyObjectByType<AutoSave>();
            Assert.IsNotNull(Farm, "게임 씬에 FarmController 가 없다" + RebuildHint);
            Assert.IsNotNull(Bag, "게임 씬에 InventoryController 가 없다" + RebuildHint);
            Assert.IsNotNull(Hotbar, "게임 씬에 켜진 HotbarHud 가 없다" + RebuildHint);
            Assert.IsNotNull(Notice, "게임 씬에 켜진 NoticeHud 가 없다" + RebuildHint);
            Assert.IsNotNull(Saver, "게임 씬에 AutoSave 가 없다" + RebuildHint);

            // 경제의 컴포넌트도 빌더가 씬에 넣는다. 셋 다 켜진 오브젝트다 (가게 창은 루트가 켜져 있고 내용만 꺼져 있다).
            Economy = Object.FindAnyObjectByType<EconomyController>();
            Shop = Object.FindAnyObjectByType<ShopPanel>();
            CoinsDisplay = Object.FindAnyObjectByType<CoinsHud>();
            Assert.IsNotNull(Economy, "게임 씬에 EconomyController 가 없다" + RebuildHint);
            Assert.IsNotNull(Shop, "게임 씬에 켜진 ShopPanel 이 없다" + RebuildHint);
            Assert.IsNotNull(CoinsDisplay, "게임 씬에 켜진 CoinsHud 가 없다" + RebuildHint);

            // 주민의 주인도 빌더가 씬에 넣는다. 주민 오브젝트는 꺼진 채로 저장되므로 꺼진 것까지 찾는다.
            Residents = Object.FindAnyObjectByType<ResidentController>();
            Assert.IsNotNull(Residents, "게임 씬에 ResidentController 가 없다" + RebuildHint);
            _residentObjects = Residents.GetComponentsInChildren<Resident>(true);

            // 계절의 것도 빌더가 씬에 넣는다. 수치 에셋은 씬이 참조해 올라와 있는 것을 찾는다.
            ClockDisplay = Object.FindAnyObjectByType<ClockHud>();
            Assert.IsNotNull(ClockDisplay, "게임 씬에 켜진 ClockHud 가 없다" + RebuildHint);
            Seasons = PlayModeTestHelpers.FindLoadedAsset<SeasonSettings>();
            WeatherDisplay = Object.FindAnyObjectByType<WeatherHud>();
            Assert.IsNotNull(WeatherDisplay, "게임 씬에 켜진 WeatherHud 가 없다" + RebuildHint);

            // 낚시의 주인과 찌도 빌더가 씬에 넣는다. 찌와 느낌표는 꺼진 채로 저장되므로 이름으로 찾는다.
            Fishing = Object.FindAnyObjectByType<FishingController>();
            Assert.IsNotNull(Fishing, "게임 씬에 FishingController 가 없다" + RebuildHint);
            Wilds = PlayModeTestHelpers.FindLoadedAsset<WildSettings>();
            Transform bobber = Fishing.transform.Find(BobberName);
            Assert.IsNotNull(bobber, "Fishing 아래에 찌가 없다: " + BobberName + RebuildHint);
            Transform alert = bobber.Find(AlertName);
            Assert.IsNotNull(alert, "찌 아래에 느낌표가 없다: " + AlertName + RebuildHint);
            Bobber = bobber.gameObject;
            Alert = alert.gameObject;

            // 채집의 주인도 빌더가 씬에 넣는다. 채집물의 그림은 SpotRenderer 가 이름으로 찾는다.
            Forage = Object.FindAnyObjectByType<ForageController>();
            Assert.IsNotNull(Forage, "게임 씬에 ForageController 가 없다" + RebuildHint);

            // 의뢰의 주인과 게시판 창도 빌더가 씬에 넣는다. 창은 루트가 켜져 있고 내용만 꺼져 있다.
            Quests = Object.FindAnyObjectByType<QuestController>();
            Board = Object.FindAnyObjectByType<QuestBoardPanel>();
            Assert.IsNotNull(Quests, "게임 씬에 QuestController 가 없다" + RebuildHint);
            Assert.IsNotNull(Board, "게임 씬에 켜진 QuestBoardPanel 이 없다" + RebuildHint);

            // 목장의 주인도 빌더가 씬에 넣는다. 자리의 표는 그 주인이 참조해 올라와 있는 것을 찾는다.
            Ranch = Object.FindAnyObjectByType<RanchController>();
            Assert.IsNotNull(Ranch, "게임 씬에 RanchController 가 없다" + RebuildHint);
            RanchData = PlayModeTestHelpers.FindLoadedAsset<RanchSettings>();

            // 공방의 주인도 빌더가 씬에 넣는다.
            Atelier = Object.FindAnyObjectByType<AtelierController>();
            Assert.IsNotNull(Atelier, "게임 씬에 AtelierController 가 없다" + RebuildHint);

            // 요리의 주인과 요리 창도 빌더가 씬에 넣는다. 창은 루트가 켜져 있고 내용만 꺼져 있다.
            Cooking = Object.FindAnyObjectByType<CookingController>();
            Kitchen = Object.FindAnyObjectByType<KitchenPanel>();
            Assert.IsNotNull(Cooking, "게임 씬에 CookingController 가 없다" + RebuildHint);
            Assert.IsNotNull(Kitchen, "게임 씬에 켜진 KitchenPanel 이 없다" + RebuildHint);
            CookingData = PlayModeTestHelpers.FindLoadedAsset<CookingSettings>();

            // 먹은 표시도 빌더가 씬에 넣는다. 루트가 켜져 있고 판만 꺼져 있다.
            FedDisplay = Object.FindAnyObjectByType<FedHud>();
            Assert.IsNotNull(FedDisplay, "게임 씬에 켜진 FedHud 가 없다" + RebuildHint);

            // 일꾼의 주인과 일꾼 창도 빌더가 씬에 넣는다. 창은 루트가 켜져 있고 내용만 꺼져 있다.
            Work = Object.FindAnyObjectByType<WorkController>();
            WorkWindow = Object.FindAnyObjectByType<WorkPanel>();
            Assert.IsNotNull(Work, "게임 씬에 WorkController 가 없다" + RebuildHint);
            Assert.IsNotNull(WorkWindow, "게임 씬에 켜진 WorkPanel 이 없다" + RebuildHint);
            WorkData = PlayModeTestHelpers.FindLoadedAsset<WorkSettings>();

            // 집 꾸미기의 주인도 빌더가 씬에 넣는다. 수치 에셋은 그 주인이 참조해 올라와 있는 것을 찾는다.
            Decor = Object.FindAnyObjectByType<DecorController>();
            Assert.IsNotNull(Decor, "게임 씬에 DecorController 가 없다" + RebuildHint);
            DecorData = PlayModeTestHelpers.FindLoadedAsset<DecorSettings>();

            // 가구 창도 빌더가 씬에 넣는다. 창은 루트가 켜져 있고 내용만 꺼져 있다.
            FurnitureWindow = Object.FindAnyObjectByType<FurniturePanel>();
            Assert.IsNotNull(FurnitureWindow, "게임 씬에 켜진 FurniturePanel 이 없다" + RebuildHint);

            // 애완동물의 주인도 빌더가 씬에 넣는다. 표와 수치의 에셋은 그 주인이 참조해 올라와 있는 것을 찾는다.
            Pets = Object.FindAnyObjectByType<PetController>();
            Assert.IsNotNull(Pets, "게임 씬에 PetController 가 없다" + RebuildHint);
            PetData = PlayModeTestHelpers.FindLoadedAsset<PetSettings>();

            // 도감의 주인과 도감 창도 빌더가 씬에 넣는다. 창은 루트가 켜져 있고 내용만 꺼져 있다.
            Almanac = Object.FindAnyObjectByType<AlmanacController>();
            AlmanacWindow = Object.FindAnyObjectByType<AlmanacPanel>();
            Assert.IsNotNull(Almanac, "게임 씬에 AlmanacController 가 없다" + RebuildHint);
            Assert.IsNotNull(AlmanacWindow, "게임 씬에 켜진 AlmanacPanel 이 없다" + RebuildHint);
            AlmanacData = PlayModeTestHelpers.FindLoadedAsset<AlmanacSettings>();
            Assert.IsNotNull(AlmanacData, "불러온 AlmanacSettings 가 없다" + RebuildHint);

            // 축제의 주인과 축제 창과 깃발도 빌더가 씬에 넣는다. 창은 루트가 켜져 있고 내용만 꺼져 있다.
            Festival = Object.FindAnyObjectByType<FestivalController>();
            FestivalWindow = Object.FindAnyObjectByType<FestivalPanel>();
            FestivalFlag = Object.FindAnyObjectByType<FestivalHud>();
            Assert.IsNotNull(Festival, "게임 씬에 FestivalController 가 없다" + RebuildHint);
            Assert.IsNotNull(FestivalWindow, "게임 씬에 켜진 FestivalPanel 이 없다" + RebuildHint);
            Assert.IsNotNull(FestivalFlag, "게임 씬에 켜진 FestivalHud 가 없다" + RebuildHint);
            FestivalData = PlayModeTestHelpers.FindLoadedAsset<FestivalSettings>();
            Assert.IsNotNull(FestivalData, "불러온 FestivalSettings 가 없다" + RebuildHint);

            ScreenFader fader = Object.FindAnyObjectByType<ScreenFader>();
            Assert.IsNotNull(fader, "게임 씬에 ScreenFader 가 없다");
            _faderGroup = fader.GetComponent<CanvasGroup>();

            SleepConfirm = PlayModeTestHelpers.FindPanel(HudCanvasName, SleepConfirmName);
            FindSummary();
            DialoguePanel = PlayModeTestHelpers.FindPanel(HudCanvasName, DialogueName);
            yield return PlayModeTestHelpers.WaitUntil(() => World.CurrentRegion != null, "첫 지역이 뜸");
        }

        /// <summary>
        /// 날짜와 분을 정확히 비교한다. [정지] 가 아니면 실패한다 (얼리지 않으면 느린 프레임 둘에 분이 넘어간다).
        /// 정확한 분을 단언하는 곳은 전부 이 메서드를 쓴다.
        /// </summary>
        protected void AssertClock(int day, int minuteOfDay)
        {
            Assert.AreEqual(0f, Time.timeScale, "정확한 분은 [정지] 에서만 단언한다 (FreezeTime 이나 LoadGameFrozen 을 먼저 부른다)");
            Assert.AreEqual(day, Cycle.Day, "날짜");
            Assert.AreEqual(minuteOfDay, Cycle.MinuteOfDay, "분");
        }

        /// <summary>잠자기를 요청한다 (침대에 도착한 것과 같다. isForced 면 하루의 끝).</summary>
        protected static void RequestSleep(bool isForced)
        {
            Services.Get<EventBus>().Publish(new SleepRequested(isForced));
        }

        /// <summary>
        /// 저장을 심고 Game 씬을 불러온다: clock (SeededDay, SeededMinute), world (regionId, catCell), farm, inventory.
        /// inventoryJson 이 null 이면 그 섹션을 쓰지 않는다 (시작 물품). isFrozen 이면 [정지] 다.
        /// 읽을 때 Error 나 Exception 로그를 내는 저장이면 부르기 전에 테스트 본문에서 LogAssert.Expect 를 둔다.
        /// </summary>
        protected IEnumerator LoadGameWithFarm(bool isFrozen, string regionId, Vector2Int catCell, string farmJson, string inventoryJson)
        {
            if (isFrozen)
            {
                FreezeTime();
            }

            var sections = new List<string>
            {
                "clock", PlayModeTestHelpers.ClockJson(SeededDay, SeededMinute),
                "world", PlayModeTestHelpers.WorldJson(regionId, catCell.x, catCell.y),
                "farm", farmJson,
            };
            if (inventoryJson != null)
            {
                sections.Add("inventory");
                sections.Add(inventoryJson);
            }

            PlayModeTestHelpers.WriteSave(SaveDirectory, Now, sections.ToArray());

            // 심은 파일은 다른 SaveSystem 이 썼다. 같은 폴더를 다시 읽어야 보인다 (Relaunch 가 한다).
            yield return Relaunch(SceneNames.Game);
        }

        /// <summary>
        /// 저장을 심는다 (씬은 불러오지 않는다): clock (SeededDay, SeededMinute), world (regionId, catCell),
        /// 그리고 null 이 아닌 farm, inventory, economy. 안내는 꺼져 있고 게시판은 아직 보지 않았다: 출하 상자가 의뢰의 것을 남기지 않는다 (결정 201).
        /// 파일의 저장 시각은 부른 순간의 Now 다. 그 뒤에 Now 를 밀고 Relaunch 하면 그만큼 자리를 비운 것이 된다.
        /// </summary>
        protected void WriteSeededSave(string regionId, Vector2Int catCell, string farmJson, string inventoryJson, string economyJson)
        {
            var sections = new List<string>
            {
                "clock", PlayModeTestHelpers.ClockJson(SeededDay, SeededMinute),
                "world", PlayModeTestHelpers.WorldJson(regionId, catCell.x, catCell.y),
            };
            AddSection(sections, "farm", farmJson);
            AddSection(sections, "inventory", inventoryJson);
            AddSection(sections, "economy", economyJson);
            AddSection(sections, "guide", PlayModeTestHelpers.GuideOffJson());

            // 심은 파일은 다른 SaveSystem 이 썼다. 같은 폴더를 다시 읽어야 보인다 (Relaunch 나 RestartSaveSystem 이 한다).
            PlayModeTestHelpers.WriteSave(SaveDirectory, Now, sections.ToArray());
        }

        /// <summary>
        /// WriteSeededSave 뒤 Relaunch(Game). isFrozen 이면 [정지] 다.
        /// 읽을 때 Error 나 Exception 로그를 내는 저장이면 부르기 전에 테스트 본문에서 LogAssert.Expect 를 둔다.
        /// </summary>
        protected IEnumerator LoadGameWithEconomy(
            bool isFrozen, string regionId, Vector2Int catCell, string farmJson, string inventoryJson, string economyJson)
        {
            if (isFrozen)
            {
                FreezeTime();
            }

            WriteSeededSave(regionId, catCell, farmJson, inventoryJson, economyJson);
            yield return Relaunch(SceneNames.Game);
        }

        /// <summary>출하를 요청한다 (출하 상자 옆에 도착한 것과 같다): 버스에 ShipRequested 를 낸다.</summary>
        protected static void RequestShip()
        {
            Services.Get<EventBus>().Publish(new ShipRequested());
        }

        /// <summary>
        /// 고른 씨앗이나 가구를 출하한다 (결정 195): 요청으로 묻게 하고, 연타로 치지 않을 만큼 기다렸다가 한 번 더 요청해 답한다. 수확물이 가방에 없어야 한다.
        /// </summary>
        protected IEnumerator ShipSelected()
        {
            // 앞에서 막 출하했으면 첫 요청도 연타로 치인다.
            yield return WaitForShipConfirmGap();
            int shipped = Economy.ShippedCount;
            RequestShip();
            Assert.AreEqual(shipped, Economy.ShippedCount, "묻지 않고 씨앗이나 가구를 팔았다");
            yield return WaitForShipConfirmGap();
            RequestShip();
        }

        /// <summary>출하 상자의 다음 누름이 연타로 치이지 않을 때까지 기다린다.</summary>
        protected static IEnumerator WaitForShipConfirmGap()
        {
            float gap = PlayModeTestHelpers.FindLoadedAsset<GameSettings>().ShipConfirmMinGapSeconds;
            yield return PlayModeTestHelpers.WaitForRealSeconds(gap + ShipConfirmGapMarginSeconds);
        }

        /// <summary>가게 창을 열어 달라고 요청한다 (좌판 옆에 도착한 것과 같다): 버스에 ShopRequested 를 낸다.</summary>
        protected static void RequestShop()
        {
            Services.Get<EventBus>().Publish(new ShopRequested());
        }

        /// <summary>그 아이템을 하나 사 달라고 요청한다: 버스에 ShopBuyRequested 를 낸다. 가게 창이 닫혀 있어도 낸다.</summary>
        protected static void RequestBuy(string itemId)
        {
            Services.Get<EventBus>().Publish(new ShopBuyRequested(itemId));
        }

        /// <summary>그 아이템을 count 개 사 달라고 요청한다: 버스에 ShopBuyRequested 를 낸다. 가게 창이 닫혀 있어도 낸다.</summary>
        protected static void RequestBuy(string itemId, int count)
        {
            Services.Get<EventBus>().Publish(new ShopBuyRequested(itemId, count));
        }

        /// <summary>가게 창의 그 줄의 Buy 버튼을 누른다 (onClick.Invoke. 꺼진 버튼도 눌린다).</summary>
        protected void ClickBuy(int row)
        {
            PlayModeTestHelpers.Click(ShopRow(row), BuyButtonName);
        }

        /// <summary>가게 창의 그 줄의 여러 개 버튼을 누른다 (onClick.Invoke. 꺼진 버튼도 눌린다).</summary>
        protected void ClickBuyMany(int row)
        {
            PlayModeTestHelpers.Click(ShopRow(row), BuyManyButtonName);
        }

        /// <summary>가게 창의 그 줄 (UI_Shop/Content/Window/Row&lt;row&gt;). 창이 닫혀 있어도 찾는다. 없으면 실패한다.</summary>
        protected Transform ShopRow(int row)
        {
            string path = ShopContentName + "/" + ShopWindowName + "/" + ShopRowNamePrefix
                + row.ToString(CultureInfo.InvariantCulture);
            Transform found = Shop.transform.Find(path);
            Assert.IsNotNull(found, ShopName + " 아래에 줄이 없다: " + path);
            return found;
        }

        /// <summary>
        /// 가게 창을 연다: RequestShop 뒤 Shop.IsOpen 을 단언한다 (같은 호출 안에서 열린다). 한 프레임을 넘겨 그려지게 한다.
        /// </summary>
        protected IEnumerator OpenShop()
        {
            RequestShop();
            Assert.IsTrue(Shop.IsOpen, "가게 창이 열리지 않았다 (다른 흐름이나 지역 전환 중에 한 요청은 무시된다)");
            yield return null;
        }

        /// <summary>
        /// 가게 창을 Close 버튼으로 닫고 흐름이 끝날 때까지(!Cycle.IsBusy) 기다린 뒤 닫혔는지 단언한다.
        /// 누르기 전에 열려 있는지 단언한다 (닫을 것이 없는데 통과하지 않는다).
        /// </summary>
        protected IEnumerator CloseShop()
        {
            Assert.IsTrue(Shop.IsOpen, "닫을 가게 창이 열려 있지 않다");
            PlayModeTestHelpers.Click(Shop, CloseButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "가게 창을 닫은 뒤 가게 흐름이 끝남");
            Assert.IsFalse(Shop.IsOpen, "Close 를 누르고 흐름이 끝났는데 가게 창이 열려 있다");
        }

        /// <summary>게시판 창을 열어 달라고 요청한다 (게시판 옆에 도착한 것과 같다): 버스에 BoardRequested 를 낸다.</summary>
        protected static void RequestBoard()
        {
            Services.Get<EventBus>().Publish(new BoardRequested());
        }

        /// <summary>납품을 요청한다 (창의 Deliver 를 누른 것과 같다): 버스에 QuestDeliverRequested 를 낸다. 창이 닫혀 있어도 낸다.</summary>
        protected static void RequestDeliver()
        {
            Services.Get<EventBus>().Publish(new QuestDeliverRequested());
        }

        /// <summary>
        /// 게시판 창을 연다: RequestBoard 뒤 Board.IsOpen 을 단언한다 (같은 호출 안에서 열린다). 한 프레임을 넘겨 그려지게 한다.
        /// </summary>
        protected IEnumerator OpenBoard()
        {
            RequestBoard();
            Assert.IsTrue(Board.IsOpen, "게시판 창이 열리지 않았다 (다른 흐름이나 지역 전환 중에 한 요청은 무시된다)");
            yield return null;
        }

        /// <summary>
        /// 게시판 창을 Close 버튼으로 닫고 흐름이 끝날 때까지(!Cycle.IsBusy) 기다린 뒤 닫혔는지 단언한다.
        /// 누르기 전에 열려 있는지 단언한다 (닫을 것이 없는데 통과하지 않는다).
        /// </summary>
        protected IEnumerator CloseBoard()
        {
            Assert.IsTrue(Board.IsOpen, "닫을 게시판 창이 열려 있지 않다");
            PlayModeTestHelpers.Click(Board, CloseButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "게시판 창을 닫은 뒤 게시판 흐름이 끝남");
            Assert.IsFalse(Board.IsOpen, "Close 를 누르고 흐름이 끝났는데 게시판 창이 열려 있다");
        }

        /// <summary>게시판 창의 자식 (UI_QuestBoard/Content/Window/&lt;name&gt;). 꺼져 있어도 찾는다. 없으면 실패한다.</summary>
        protected GameObject BoardChild(string name)
        {
            string path = BoardWindowPath + name;
            Transform found = Board.transform.Find(path);
            Assert.IsNotNull(found, QuestBoardName + " 아래에 없다: " + path + RebuildHint);
            return found.gameObject;
        }

        /// <summary>
        /// 저장을 심고 Village 의 게시판 앞 (6, 16) 에서 시작한다: 날 1 10:00, inventory, economy(coins), null 이 아닌 quest.
        /// inventoryJson 이 null 이면 진짜 시작 가방이다. isFrozen 이면 [정지] 다.
        /// </summary>
        protected IEnumerator LoadQuest(bool isFrozen, string inventoryJson, int coins, string questJson)
        {
            var sections = new List<string> { "economy", PlayModeTestHelpers.EconomyJson(coins) };
            AddSection(sections, "quest", questJson);
            yield return LoadWild(
                isFrozen,
                QuestStartRegionId,
                new Vector2Int(QuestStartCellX, QuestStartCellY),
                SeededDay,
                SeededMinute,
                inventoryJson,
                sections.ToArray());
        }

        /// <summary>
        /// 저장을 심고 목장의 그 칸에서 시작한다: 그날 10:00, 완수한 quest (날 1), null 이 아닌 inventory 와 ranch.
        /// inventoryJson 이 null 이면 진짜 시작 가방이고, ranchJson 이 null 이면 "ranch" 섹션을 심지 않는다. isFrozen 이면 [정지] 다.
        /// </summary>
        protected IEnumerator LoadRanch(bool isFrozen, Vector2Int catCell, int day, string inventoryJson, string ranchJson)
        {
            var sections = new List<string> { "quest", PlayModeTestHelpers.CompletedQuestJson(SeededDay) };
            AddSection(sections, "ranch", ranchJson);
            yield return LoadWild(
                isFrozen,
                PlayModeTestHelpers.RanchRegionId,
                catCell,
                day,
                SeededMinute,
                inventoryJson,
                sections.ToArray());
        }

        /// <summary>요리 창을 열어 달라고 요청한다 (화덕 옆에 도착한 것과 같다): 버스에 KitchenRequested 를 낸다.</summary>
        protected static void RequestKitchen()
        {
            Services.Get<EventBus>().Publish(new KitchenRequested());
        }

        /// <summary>그 줄의 레시피로 하나를 만들어 달라고 요청한다 (창의 Cook 을 누른 것과 같다): 버스에 CookRequested 를 낸다. 창이 닫혀 있어도 낸다.</summary>
        protected static void RequestCook(int row)
        {
            Services.Get<EventBus>().Publish(new CookRequested(row));
        }

        /// <summary>그 줄의 요리를 먹게 해 달라고 요청한다 (창의 Eat 을 누른 것과 같다): 버스에 그 줄의 레시피의 결과를 실은 EatRequested 를 낸다. 창이 닫혀 있어도, 버튼이 꺼져 있어도 낸다.</summary>
        protected void RequestEat(int row)
        {
            Services.Get<EventBus>().Publish(new EatRequested(CookingData.GetRecipe(row).Result));
        }

        /// <summary>요리 창의 그 줄의 Eat 버튼을 누른다 (onClick). 창이 열려 있어야 요청이 나간다. 꺼진 버튼도 코드로는 눌린다.</summary>
        protected void ClickEat(int row)
        {
            PlayModeTestHelpers.Click(KitchenRow(row).transform, EatButtonName);
        }

        /// <summary>
        /// 요리 창을 연다: RequestKitchen 뒤 Kitchen.IsOpen 을 단언한다 (같은 호출 안에서 열린다). 한 프레임을 넘겨 그려지게 한다.
        /// </summary>
        protected IEnumerator OpenKitchen()
        {
            RequestKitchen();
            Assert.IsTrue(Kitchen.IsOpen, "요리 창이 열리지 않았다 (다른 흐름이나 지역 전환 중에 한 요청은 무시된다)");
            yield return null;
        }

        /// <summary>
        /// 요리 창을 Close 버튼으로 닫고 흐름이 끝날 때까지(!Cycle.IsBusy) 기다린 뒤 닫혔는지 단언한다.
        /// 누르기 전에 열려 있는지 단언한다 (닫을 것이 없는데 통과하지 않는다).
        /// </summary>
        protected IEnumerator CloseKitchen()
        {
            Assert.IsTrue(Kitchen.IsOpen, "닫을 요리 창이 열려 있지 않다");
            PlayModeTestHelpers.Click(Kitchen, CloseButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "요리 창을 닫은 뒤 부엌 흐름이 끝남");
            Assert.IsFalse(Kitchen.IsOpen, "Close 를 누르고 흐름이 끝났는데 요리 창이 열려 있다");
        }

        /// <summary>요리 창의 그 줄 (UI_Kitchen/Content/Window/Row&lt;row&gt;). 꺼져 있어도 찾는다. 없으면 실패한다.</summary>
        protected GameObject KitchenRow(int row)
        {
            string path = KitchenRowPath + row.ToString(CultureInfo.InvariantCulture);
            Transform found = Kitchen.transform.Find(path);
            Assert.IsNotNull(found, KitchenName + " 아래에 줄이 없다: " + path + RebuildHint);
            return found.gameObject;
        }

        /// <summary>
        /// 접는 핫바(M10c S5)의 판을 펼친다. 칸은 펼친 판에만 보이므로 칸의 자리를 누르는 입력 테스트는 먼저 부른다.
        /// 손가락으로 Toggle 을 누른 것과 같다 (그 경로는 HotbarFoldTests 가 본다).
        /// </summary>
        protected void ExpandHotbar()
        {
            Hotbar.Expand();
            Canvas.ForceUpdateCanvases();
            Assert.IsTrue(Hotbar.IsExpanded, "핫바가 펼쳐지지 않았다");
        }

        /// <summary>접힌 핫바의 칸(지금 든 것). 누르면 펼치거나 접는다. 그 화면 좌표(피벗)는 칸과 꺾쇠를 덮은 판의 가운데다.</summary>
        protected Transform HotbarToggle()
        {
            Transform toggle = Hotbar.transform.Find(HotbarToggleName);
            Assert.IsNotNull(toggle, HotbarName + " 아래에 없다: " + HotbarToggleName + RebuildHint);
            return toggle;
        }

        /// <summary>핫바의 그 칸 (Hotbar 아래의 Slot&lt;index&gt;). 칸의 피벗은 가운데라 그 화면 좌표가 칸의 중심이다. 없으면 실패한다.</summary>
        protected Transform HotbarSlot(int index)
        {
            string slotName = HotbarSlotNamePrefix + index.ToString(CultureInfo.InvariantCulture);
            Transform[] children = Hotbar.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i].name == slotName)
                {
                    return children[i];
                }
            }

            Assert.Fail("핫바 아래에 칸이 없다: " + slotName);
            return null;
        }

        /// <summary>
        /// 저장을 심고 집의 화덕 앞 (6, 5) 에서 시작한다: 날 1 10:00, inventory, 그리고 extraSections (섹션 id 와 JSON 을 번갈아 준다).
        /// inventoryJson 이 null 이면 진짜 시작 가방이다. isFrozen 이면 [정지] 다.
        /// </summary>
        protected IEnumerator LoadKitchen(bool isFrozen, string inventoryJson, params string[] extraSections)
        {
            yield return LoadWild(
                isFrozen,
                PlayModeTestHelpers.HomeRegionId,
                new Vector2Int(KitchenStartCellX, KitchenStartCellY),
                SeededDay,
                SeededMinute,
                inventoryJson,
                extraSections);
        }

        /// <summary>
        /// 저장을 심고 집의 그 칸에서 시작한다: 날 1 10:00, inventory, 그리고 extraSections (섹션 id 와 JSON 을 번갈아 준다. 조각은 "decor" 에 DecorJson 으로).
        /// inventoryJson 이 null 이면 진짜 시작 가방이다. isFrozen 이면 [정지] 다.
        /// </summary>
        protected IEnumerator LoadHome(bool isFrozen, Vector2Int catCell, string inventoryJson, params string[] extraSections)
        {
            yield return LoadWild(
                isFrozen,
                PlayModeTestHelpers.HomeRegionId,
                catCell,
                SeededDay,
                SeededMinute,
                inventoryJson,
                extraSections);
        }

        /// <summary>
        /// LoadHome 과 같되 "almanac" 을 버전 1 로 심고 [정지] 로 켠다: 받을 자격의 목록이 없던 빌드 (M11a 까지) 가 쓴 도감이다.
        /// inventoryJson 이 null 이면 진짜 시작 가방이다.
        /// </summary>
        protected IEnumerator LoadHomeWithLegacyAlmanac(Vector2Int catCell, string inventoryJson, string almanacJson)
        {
            FreezeTime();
            var sections = new List<string>
            {
                "clock", PlayModeTestHelpers.ClockJson(SeededDay, SeededMinute),
                "world", PlayModeTestHelpers.WorldJson(PlayModeTestHelpers.HomeRegionId, catCell.x, catCell.y),
            };
            AddSection(sections, "inventory", inventoryJson);
            sections.Add(PlayModeTestHelpers.AlmanacSectionId);
            sections.Add(almanacJson);

            // 심은 파일은 다른 SaveSystem 이 썼다. 같은 폴더를 다시 읽어야 보인다 (Relaunch 가 한다).
            PlayModeTestHelpers.WriteSaveWithLegacyAlmanac(SaveDirectory, Now, sections.ToArray());
            yield return Relaunch(SceneNames.Game);
        }

        /// <summary>지금 지역의 꾸미기 그림 층에서 그 칸의 타일 이름. 타일이 없으면 null.</summary>
        protected string DecorTileNameAt(Vector2Int cell)
        {
            return FarmTileNameAt(DecorLayerName, cell);
        }

        /// <summary>
        /// 지금 지역(집)의 그 칸에 그 가구의 조각이 있음을 모델, 그림, 길 셋으로 함께 단언한다:
        /// 주인이 그 id 의 조각을 알고, 꾸미기 층의 타일이 TILE_Furniture&lt;id&gt; 고, 길을 막는 가구면 그 칸을 걸을 수 없고 밟는 가구면 걸을 수 있다.
        /// </summary>
        protected void AssertPiece(Vector2Int cell, string itemId)
        {
            string where = itemId + " (" + cell.x.ToString(CultureInfo.InvariantCulture)
                + ", " + cell.y.ToString(CultureInfo.InvariantCulture) + ")";
            Assert.IsTrue(Decor.TryGetPieceAt(cell, out DecorPiece piece), "그 칸에 조각이 없다: " + where);
            Assert.AreEqual(itemId, piece.ItemId, "조각의 아이템이 다르다: " + where);
            Assert.AreEqual(cell, piece.Cell, "조각의 칸이 다르다: " + where);
            Assert.AreEqual(FurnitureTilePrefix + itemId, DecorTileNameAt(cell), "꾸미기 층의 타일이 다르다: " + where);
            Assert.AreEqual(
                piece.IsWalkable,
                World.CurrentRegion.WalkGrid.IsWalkable(cell),
                "길을 막는 가구의 칸은 걸을 수 없고 밟는 가구의 칸은 걸을 수 있어야 한다: " + where);
        }

        /// <summary>지금 지역(집)의 그 칸에 조각이 없음을 함께 단언한다: 주인이 모르고, 꾸미기 층에 타일이 없고, 걸을 수 있다.</summary>
        protected void AssertNoPiece(Vector2Int cell)
        {
            string where = "(" + cell.x.ToString(CultureInfo.InvariantCulture)
                + ", " + cell.y.ToString(CultureInfo.InvariantCulture) + ")";
            Assert.IsFalse(Decor.TryGetPieceAt(cell, out DecorPiece _), "그 칸에 조각이 남아 있다: " + where);
            Assert.IsNull(DecorTileNameAt(cell), "꾸미기 층에 타일이 남아 있다: " + where);
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(cell), "조각이 없는 바닥인데 걸을 수 없다: " + where);
        }

        /// <summary>가구 창을 가게의 모양으로 열어 달라고 요청한다 (가구 진열대 옆에 도착한 것과 같다): 버스에 FurnitureShopRequested 를 낸다.</summary>
        protected static void RequestFurnitureShop()
        {
            Services.Get<EventBus>().Publish(new FurnitureShopRequested());
        }

        /// <summary>가구 창을 작업대의 모양으로 열어 달라고 요청한다 (작업대 옆에 도착한 것과 같다): 버스에 CraftTableRequested 를 낸다.</summary>
        protected static void RequestCraftTable()
        {
            Services.Get<EventBus>().Publish(new CraftTableRequested());
        }

        /// <summary>가구 창의 그 줄의 것을 사거나 만들어 달라고 요청한다 (줄의 버튼을 누른 것과 같다): 버스에 FurnitureOrderRequested 를 낸다. 창이 닫혀 있어도 낸다.</summary>
        protected static void RequestOrder(int row)
        {
            Services.Get<EventBus>().Publish(new FurnitureOrderRequested(row));
        }

        /// <summary>가구 창의 그 줄의 버튼을 누른다 (onClick.Invoke. 꺼진 버튼도 눌린다). 창이 열려 있어야 요청이 나간다.</summary>
        protected void ClickOrder(int row)
        {
            PlayModeTestHelpers.Click(FurnitureRow(row), OrderButtonName);
        }

        /// <summary>가구 창의 그 줄 (UI_Furniture/Content/Window/Row&lt;row&gt;). 꺼져 있어도 찾는다. 없으면 실패한다.</summary>
        protected Transform FurnitureRow(int row)
        {
            string path = FurnitureRowPath + row.ToString(CultureInfo.InvariantCulture);
            Transform found = FurnitureWindow.transform.Find(path);
            Assert.IsNotNull(found, FurnitureName + " 아래에 줄이 없다: " + path + RebuildHint);
            return found;
        }

        /// <summary>
        /// 가구 창을 가게의 모양으로 연다: RequestFurnitureShop 뒤 FurnitureWindow.IsOpen 과 제목을 단언한다 (같은 호출 안에서 열린다). 한 프레임을 넘겨 그려지게 한다.
        /// </summary>
        protected IEnumerator OpenFurnitureShop()
        {
            RequestFurnitureShop();
            Assert.IsTrue(FurnitureWindow.IsOpen, "가구 창이 열리지 않았다 (다른 흐름이나 지역 전환 중에 한 요청은 무시된다)");
            Assert.AreEqual(FurnitureShopTitle, FurnitureWindow.TitleText, "가게로 연 가구 창의 제목");
            yield return null;
        }

        /// <summary>
        /// 가구 창을 작업대의 모양으로 연다: RequestCraftTable 뒤 FurnitureWindow.IsOpen 과 제목을 단언한다 (같은 호출 안에서 열린다). 한 프레임을 넘겨 그려지게 한다.
        /// </summary>
        protected IEnumerator OpenCraft()
        {
            RequestCraftTable();
            Assert.IsTrue(FurnitureWindow.IsOpen, "가구 창이 열리지 않았다 (다른 흐름이나 지역 전환 중에 한 요청은 무시된다)");
            Assert.AreEqual(FurnitureCraftTitle, FurnitureWindow.TitleText, "작업대로 연 가구 창의 제목");
            yield return null;
        }

        /// <summary>
        /// 가구 창을 Close 버튼으로 닫고 흐름이 끝날 때까지(!Cycle.IsBusy) 기다린 뒤 닫혔는지 단언한다.
        /// 누르기 전에 열려 있는지 단언한다 (닫을 것이 없는데 통과하지 않는다).
        /// </summary>
        protected IEnumerator CloseFurniture()
        {
            Assert.IsTrue(FurnitureWindow.IsOpen, "닫을 가구 창이 열려 있지 않다");
            PlayModeTestHelpers.Click(FurnitureWindow, CloseButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "가구 창을 닫은 뒤 그 흐름이 끝남");
            Assert.IsFalse(FurnitureWindow.IsOpen, "Close 를 누르고 흐름이 끝났는데 가구 창이 열려 있다");
        }

        /// <summary>도감 창을 열어 달라고 요청한다 (책장 옆에 도착한 것과 같다): 버스에 BookshelfRequested 를 낸다.</summary>
        protected static void RequestBookshelf()
        {
            Services.Get<EventBus>().Publish(new BookshelfRequested());
        }

        /// <summary>도감 창의 그 탭을 보여 달라고 요청한다 (탭 버튼을 누른 것과 같다): 버스에 AlmanacTabRequested 를 낸다. 창이 닫혀 있어도 낸다.</summary>
        protected static void RequestAlmanacTab(int tab)
        {
            Services.Get<EventBus>().Publish(new AlmanacTabRequested(tab));
        }

        /// <summary>
        /// 도감 창을 연다: RequestBookshelf 뒤 AlmanacWindow.IsOpen 을 단언한다 (같은 호출 안에서 열린다). 한 프레임을 넘겨 그려지게 한다.
        /// </summary>
        protected IEnumerator OpenAlmanac()
        {
            RequestBookshelf();
            Assert.IsTrue(AlmanacWindow.IsOpen, "도감 창이 열리지 않았다 (다른 흐름이나 지역 전환 중에 한 요청은 무시된다)");
            yield return null;
        }

        /// <summary>
        /// 도감 창을 Close 버튼으로 닫고 흐름이 끝날 때까지(!Cycle.IsBusy) 기다린 뒤 닫혔는지 단언한다.
        /// 누르기 전에 열려 있는지 단언한다 (닫을 것이 없는데 통과하지 않는다).
        /// </summary>
        protected IEnumerator CloseAlmanac()
        {
            Assert.IsTrue(AlmanacWindow.IsOpen, "닫을 도감 창이 열려 있지 않다");
            PlayModeTestHelpers.Click(AlmanacWindow, CloseButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "도감 창을 닫은 뒤 그 흐름이 끝남");
            Assert.IsFalse(AlmanacWindow.IsOpen, "Close 를 누르고 흐름이 끝났는데 도감 창이 열려 있다");
        }

        /// <summary>
        /// 그 지역의 그 칸에서 그 날·분으로 시작하는 저장을 심고 Game 을 띄운다: LoadWild 에 "festival" 섹션을 더한 것이다.
        /// festivalJson 이 null 이면 섹션을 심지 않는다 (축제가 생기기 전의 저장). inventoryJson 이 null 이면 진짜 시작 가방이다.
        /// </summary>
        protected IEnumerator LoadFestival(
            bool isFrozen,
            int day,
            int minute,
            string regionId,
            Vector2Int catCell,
            string inventoryJson,
            string festivalJson,
            params string[] extraSections)
        {
            var sections = new List<string>();
            AddSection(sections, PlayModeTestHelpers.FestivalSectionId, festivalJson);
            if (extraSections != null)
            {
                sections.AddRange(extraSections);
            }

            yield return LoadWild(isFrozen, regionId, catCell, day, minute, inventoryJson, sections.ToArray());
        }

        /// <summary>LoadFestival 을 마을의 부스 앞 칸 BoothFrontCell (19, 9) 에서.</summary>
        protected IEnumerator LoadFestivalAtBooth(
            bool isFrozen,
            int day,
            int minute,
            string inventoryJson,
            string festivalJson,
            params string[] extraSections)
        {
            yield return LoadFestival(
                isFrozen, day, minute, PlayModeTestHelpers.VillageRegionId, BoothFrontCell, inventoryJson, festivalJson, extraSections);
        }

        /// <summary>부스 앞에서 동작 버튼을 누른 것과 같다: 버스에 FestivalBoothRequested 를 낸다.</summary>
        protected static void RequestBooth()
        {
            Services.Get<EventBus>().Publish(new FestivalBoothRequested());
        }

        /// <summary>축제 창의 그 출품 칸을 고르겠다고 요청한다: 버스에 FestivalPickRequested 를 낸다. 창이 닫혀 있어도 낸다.</summary>
        protected static void RequestPick(int entry)
        {
            Services.Get<EventBus>().Publish(new FestivalPickRequested(entry));
        }

        /// <summary>고른 것을 출품하겠다고 요청한다: 버스에 FestivalEnterRequested 를 낸다. 창이 닫혀 있어도 낸다.</summary>
        protected static void RequestEnter()
        {
            Services.Get<EventBus>().Publish(new FestivalEnterRequested());
        }

        /// <summary>축제 가게의 그 줄을 사겠다고 요청한다: 버스에 FestivalBuyRequested 를 낸다. 창이 닫혀 있어도 낸다.</summary>
        protected static void RequestPrize(int row)
        {
            Services.Get<EventBus>().Publish(new FestivalBuyRequested(row));
        }

        /// <summary>
        /// 축제 창을 연다: RequestBooth 뒤 FestivalWindow.IsOpen 까지 기다린다 (열려 있는 축제면 같은 호출 안에서 열린다). 한 프레임을 넘겨 그려지게 한다.
        /// 축제가 열려 있지 않거나 다른 흐름·지역 전환 중이면 창이 뜨지 않아 시간 초과로 실패한다.
        /// </summary>
        protected IEnumerator OpenFestival()
        {
            RequestBooth();
            yield return PlayModeTestHelpers.WaitUntil(
                () => FestivalWindow.IsOpen, "축제 창이 열림 (축제가 열린 시간이 아니거나 다른 흐름 중에 한 요청은 창을 띄우지 않는다)");
            yield return null;
        }

        /// <summary>
        /// 축제 창을 Close 버튼으로 닫고 흐름이 끝나 입력이 풀릴 때까지(!Cycle.IsBusy 이고 Player.enabled) 기다린 뒤 닫혔는지 단언한다.
        /// 누르기 전에 열려 있는지 단언한다 (닫을 것이 없는데 통과하지 않는다).
        /// </summary>
        protected IEnumerator CloseFestival()
        {
            Assert.IsTrue(FestivalWindow.IsOpen, "닫을 축제 창이 열려 있지 않다");
            PlayModeTestHelpers.Click(FestivalWindow, CloseButtonName);
            yield return PlayModeTestHelpers.WaitUntil(
                () => !Cycle.IsBusy && Player.enabled, "축제 창을 닫은 뒤 그 흐름이 끝나고 입력이 풀림");
            Assert.IsFalse(FestivalWindow.IsOpen, "Close 를 누르고 흐름이 끝났는데 축제 창이 열려 있다");
        }

        /// <summary>축제 창의 그 출품 칸 (UI_Festival/Content/Window/EntryRoot/Entry&lt;index&gt;). 꺼져 있어도 찾는다. 없으면 실패한다.</summary>
        protected Transform FestivalEntry(int index)
        {
            string path = FestivalEntryPath + index.ToString(CultureInfo.InvariantCulture);
            Transform found = FestivalWindow.transform.Find(path);
            Assert.IsNotNull(found, FestivalName + " 아래에 칸이 없다: " + path + RebuildHint);
            return found;
        }

        /// <summary>축제 가게의 그 줄 (UI_Festival/Content/Window/Prize&lt;row&gt;). 꺼져 있어도 찾는다. 없으면 실패한다.</summary>
        protected Transform FestivalPrize(int row)
        {
            string path = FestivalPrizePath + row.ToString(CultureInfo.InvariantCulture);
            Transform found = FestivalWindow.transform.Find(path);
            Assert.IsNotNull(found, FestivalName + " 아래에 줄이 없다: " + path + RebuildHint);
            return found;
        }

        /// <summary>결과의 그 줄 (UI_Festival/Content/Window/ResultRoot/Result&lt;row&gt;). 꺼져 있어도 찾는다. 없으면 실패한다.</summary>
        protected Transform FestivalResult(int row)
        {
            string path = FestivalResultPath + row.ToString(CultureInfo.InvariantCulture);
            Transform found = FestivalWindow.transform.Find(path);
            Assert.IsNotNull(found, FestivalName + " 아래에 결과의 줄이 없다: " + path + RebuildHint);
            return found;
        }

        /// <summary>축제 창의 그 출품 칸을 누른다 (onClick.Invoke. 꺼진 칸도 눌린다). 창이 열려 있어야 요청이 나간다.</summary>
        protected void ClickEntry(int index)
        {
            PlayModeTestHelpers.Click(FestivalWindow, FestivalEntryNamePrefix + index.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>축제 창의 Enter 를 누른다 (onClick.Invoke. 꺼진 버튼도 눌린다). 창이 열려 있어야 요청이 나간다.</summary>
        protected void ClickEnter()
        {
            PlayModeTestHelpers.Click(FestivalWindow, EnterButtonName);
        }

        /// <summary>축제 가게의 그 줄의 Buy 를 누른다 (onClick.Invoke. 꺼진 버튼도 눌린다). 두 줄의 버튼 이름이 같아 그 줄 아래에서 찾는다.</summary>
        protected void ClickPrize(int row)
        {
            PlayModeTestHelpers.Click(FestivalPrize(row), BuyButtonName);
        }

        /// <summary>결과의 그 줄의 "이름 점수" (예: "You 60"). 이름과 점수의 글자를 빈칸 하나로 잇는다.</summary>
        protected string ResultLine(int row)
        {
            Transform line = FestivalResult(row);
            return ChildText(line, FestivalResultNameChild) + ResultLineSeparator + ChildText(line, FestivalResultScoreChild);
        }

        /// <summary>결과의 그 줄의 보상이 켜져 있으면 그 글자 ("+12"), 꺼져 있으면 null.</summary>
        protected string ResultReward(int row)
        {
            Transform reward = FestivalResult(row).Find(FestivalResultRewardChild);
            Assert.IsNotNull(reward, "결과의 줄에 보상이 없다: " + row.ToString(CultureInfo.InvariantCulture) + RebuildHint);
            return reward.gameObject.activeSelf ? ChildText(reward, FestivalResultRewardLabelChild) : null;
        }

        /// <summary>마을의 장애물 층에서 부스의 칸의 타일 이름 (TerrainTileNameAt). 마을에 서 있을 때만 읽는다.</summary>
        protected string BoothTileName()
        {
            return TerrainTileNameAt(ObstaclesLayerName, BoothCell);
        }

        /// <summary>그 계절의 전날 안내의 글자: 설정의 축제 이름 + " tomorrow".</summary>
        protected string FairTomorrowText(Season season)
        {
            FestivalDefinition festival = FestivalData.GetFestival(season);
            Assert.IsNotNull(festival, "설정에 그 계절의 축제가 없다: " + season);
            return festival.Title + FairTomorrowSuffix;
        }

        /// <summary>도감 창의 그 탭 버튼을 누른다 (onClick.Invoke. 꺼진 버튼도 눌린다). 창이 열려 있어야 요청이 나간다. 한 프레임을 넘겨 그려지게 한다.</summary>
        protected IEnumerator ClickAlmanacTab(int tab)
        {
            PlayModeTestHelpers.Click(AlmanacWindow, AlmanacTabNamePrefix + tab.ToString(CultureInfo.InvariantCulture));
            yield return null;
        }

        /// <summary>지금 탭의 기념 가구를 달라고 요청한다 (Claim 버튼을 누른 것과 같다): 버스에 AlmanacClaimRequested 를 낸다. 창이 닫혀 있어도, 버튼이 꺼져 있어도 낸다.</summary>
        protected static void RequestAlmanacClaim()
        {
            Services.Get<EventBus>().Publish(new AlmanacClaimRequested());
        }

        /// <summary>도감 창의 Claim 버튼을 누른다 (onClick.Invoke. 꺼진 버튼도 눌린다). 창이 받을 수 있는 상태여야 요청이 나간다. 한 프레임을 넘겨 그려지게 한다.</summary>
        protected IEnumerator ClickAlmanacClaim()
        {
            PlayModeTestHelpers.Click(AlmanacWindow, AlmanacClaimButtonName);
            yield return null;
        }

        /// <summary>
        /// 도감 창의 그 칸의 이름과 "아는가"와 그림의 색을 함께 단언한다: 아는 칸은 흰색(제 색), 모르는 칸은 검정이고 알파가 1 이다 (실루엣).
        /// </summary>
        protected void AssertCell(int cell, string expectedName, bool isKnown)
        {
            string where = "칸 " + cell.ToString(CultureInfo.InvariantCulture);
            Assert.AreEqual(expectedName, AlmanacWindow.GetCellName(cell), where + " 의 이름");
            Assert.AreEqual(isKnown, AlmanacWindow.IsCellKnown(cell), where + " 을 아는가");
            Color color = AlmanacWindow.GetCellColor(cell);
            if (isKnown)
            {
                Assert.AreEqual(Color.white, color, where + " 의 그림은 제 색이어야 한다");
            }
            else
            {
                Assert.AreEqual(new Color(0f, 0f, 0f, 1f), color, where + " 의 그림은 검은 실루엣이어야 한다");
                Assert.AreEqual(1f, color.a, where + " 의 실루엣은 알파가 1 이어야 한다");
            }
        }

        /// <summary>도감 창의 진행 글자("3/6")를 단언한다.</summary>
        protected void AssertProgress(string expected)
        {
            Assert.AreEqual(expected, AlmanacWindow.ProgressText, "도감 창의 진행");
        }

        /// <summary>일꾼 창을 열어 달라고 요청한다 (일꾼 게시판 옆에 도착한 것과 같다): 버스에 WorkBoardRequested 를 낸다.</summary>
        protected static void RequestWorkBoard()
        {
            Services.Get<EventBus>().Publish(new WorkBoardRequested());
        }

        /// <summary>
        /// 그 주민에게 그 일을 맡기거나 그만두게 해 달라고 요청한다 (창의 버튼을 누른 것과 같다): 버스에 WorkAssignRequested 를 낸다.
        /// 창이 닫혀 있어도, 버튼이 꺼져 있어도 낸다. job 은 일의 번호고 그 일의 줄 번호로 바꿔 낸다 (없는 일이면 번호 그대로).
        /// </summary>
        protected void RequestAssign(int job, int worker)
        {
            Services.Get<EventBus>().Publish(new WorkAssignRequested(FindWorkRow(job), worker));
        }

        /// <summary>그 번호의 일이 놓인 창의 줄 번호 (창의 줄은 채우는 순서다). 없는 일이면 번호 그대로.</summary>
        protected int FindWorkRow(int job)
        {
            for (int row = 0; row < WorkData.JobCount; row++)
            {
                if (WorkData.GetFillJob(row) == job)
                {
                    return row;
                }
            }

            return job;
        }

        /// <summary>받는 상자의 것을 가방에 넣어 달라고 요청한다 (창의 Take 를 누른 것과 같다): 버스에 WorkTakeRequested 를 낸다. 창이 닫혀 있어도 낸다.</summary>
        protected static void RequestTake()
        {
            Services.Get<EventBus>().Publish(new WorkTakeRequested());
        }

        /// <summary>
        /// 일꾼 창의 그 줄의 그 열의 버튼을 누른다 (UI_Work/Content/Window/Row&lt;row&gt;/Cell&lt;column&gt; 의 onClick.Invoke).
        /// 꺼져 있어도 찾고 꺼진 버튼도 코드로는 눌린다. 창이 열려 있어야 요청이 나간다. 없으면 실패한다.
        /// </summary>
        protected void ClickCell(int row, int column)
        {
            string path = WorkRowPath + row.ToString(CultureInfo.InvariantCulture)
                + "/" + WorkCellNamePrefix + column.ToString(CultureInfo.InvariantCulture);
            Transform found = WorkWindow.transform.Find(path);
            Assert.IsNotNull(found, WorkName + " 아래에 버튼이 없다: " + path + RebuildHint);
            Button button = found.GetComponent<Button>();
            Assert.IsNotNull(button, "일꾼 창의 칸에 Button 이 없다: " + path + RebuildHint);
            button.onClick.Invoke();
        }

        /// <summary>
        /// 일꾼 창을 연다: RequestWorkBoard 뒤 WorkWindow.IsOpen 을 단언한다 (같은 호출 안에서 열린다). 한 프레임을 넘겨 그려지게 한다.
        /// </summary>
        protected IEnumerator OpenWorkBoard()
        {
            RequestWorkBoard();
            Assert.IsTrue(WorkWindow.IsOpen, "일꾼 창이 열리지 않았다 (다른 흐름이나 지역 전환 중에 한 요청은 무시된다)");
            yield return null;
        }

        /// <summary>
        /// 일꾼 창을 Close 버튼으로 닫고 흐름이 끝날 때까지(!Cycle.IsBusy) 기다린 뒤 닫혔는지 단언한다.
        /// 누르기 전에 열려 있는지 단언한다 (닫을 것이 없는데 통과하지 않는다).
        /// </summary>
        protected IEnumerator CloseWorkBoard()
        {
            Assert.IsTrue(WorkWindow.IsOpen, "닫을 일꾼 창이 열려 있지 않다");
            PlayModeTestHelpers.Click(WorkWindow, CloseButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "일꾼 창을 닫은 뒤 일꾼 게시판 흐름이 끝남");
            Assert.IsFalse(WorkWindow.IsOpen, "Close 를 누르고 흐름이 끝났는데 일꾼 창이 열려 있다");
        }

        /// <summary>
        /// 저장을 심는다 (씬은 불러오지 않는다). 이 순서의 섹션이다: clock (day, SeededMinute), world (regionId, catCell), inventory, economy, residents, work,
        /// 그리고 extraSections (섹션 id 와 JSON 을 번갈아 준다).
        /// inventoryJson 이 null 이면 심지 않는다 (진짜 시작 가방). economyJson 이 null 이면 재화 100 이고 출하 상자가 비어 있다.
        /// residentsJson 이 null 이면 주민 셋이 전부 일을 맡을 수 있는 호감도다. workJson 이 null 이면 심지 않는다 (배정 없음, 빈 상자).
        /// extraSections 에 앞의 여섯 id 가 있으면 실패한다 (같은 섹션을 두 번 심지 않는다). 파일의 저장 시각은 부른 순간의 Now 다.
        /// </summary>
        protected void WriteWorkSave(
            string regionId,
            Vector2Int catCell,
            int day,
            string inventoryJson,
            string economyJson,
            string residentsJson,
            string workJson,
            params string[] extraSections)
        {
            var sections = new List<string>
            {
                ClockSectionId, PlayModeTestHelpers.ClockJson(day, SeededMinute),
                WorldSectionId, PlayModeTestHelpers.WorldJson(regionId, catCell.x, catCell.y),
            };
            AddSection(sections, InventorySectionId, inventoryJson);
            sections.Add(EconomySectionId);
            sections.Add(economyJson ?? PlayModeTestHelpers.EconomyJson(WorkSeededCoins));
            sections.Add(ResidentsSectionId);
            sections.Add(residentsJson ?? PlayModeTestHelpers.FriendlyResidentsJson());
            AddSection(sections, PlayModeTestHelpers.WorkSectionId, workJson);

            if (extraSections != null)
            {
                Assert.AreEqual(0, extraSections.Length % 2, "extraSections 는 id 와 JSON 의 쌍이어야 한다");
                for (int i = 0; i < extraSections.Length; i += 2)
                {
                    string id = extraSections[i];
                    bool isOwned = id == ClockSectionId || id == WorldSectionId || id == InventorySectionId
                        || id == EconomySectionId || id == ResidentsSectionId || id == PlayModeTestHelpers.WorkSectionId;
                    if (isOwned)
                    {
                        Assert.Fail("WriteWorkSave 가 스스로 심는 섹션을 extraSections 로 또 줬다 (그 인자로 넘긴다): " + id);
                    }
                }

                sections.AddRange(extraSections);
            }

            // 심은 파일은 다른 SaveSystem 이 썼다. 같은 폴더를 다시 읽어야 보인다 (Relaunch 나 RestartSaveSystem 이 한다).
            PlayModeTestHelpers.WriteSave(SaveDirectory, Now, sections.ToArray());
        }

        /// <summary>
        /// WriteWorkSave 뒤 Relaunch(Game). isFrozen 이면 [정지] 다.
        /// 비운 채 돌아오는 테스트는 FreezeTime, WriteWorkSave, Now 를 민 뒤 Relaunch 를 직접 쓴다.
        /// 읽을 때 Error 나 Exception 로그를 내는 저장이면 부르기 전에 테스트 본문에서 LogAssert.Expect 를 둔다.
        /// </summary>
        protected IEnumerator LoadWork(
            bool isFrozen,
            string regionId,
            Vector2Int catCell,
            int day,
            string inventoryJson,
            string economyJson,
            string residentsJson,
            string workJson,
            params string[] extraSections)
        {
            if (isFrozen)
            {
                FreezeTime();
            }

            WriteWorkSave(regionId, catCell, day, inventoryJson, economyJson, residentsJson, workJson, extraSections);
            yield return Relaunch(SceneNames.Game);
        }

        /// <summary>
        /// 디스크의 "work" 섹션에서 그 id 의 일의 기록을 읽는다. 섹션이나 항목이 없으면 실패한다.
        /// 부르기 전에 저장돼 있어야 한다 (Saver.SaveNow() 나 날 넘김).
        /// </summary>
        protected WorkJobSaveData SavedWorkJob(string jobId)
        {
            string json = PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.WorkSectionId);
            Assert.IsNotNull(json, "디스크의 세이브에 work 섹션이 없다 (저장한 뒤에 부른다)");
            WorkSaveData data = JsonUtility.FromJson<WorkSaveData>(json);
            Assert.IsNotNull(data, "work 섹션을 읽지 못했다: " + json);
            for (int i = 0; i < data.Jobs.Count; i++)
            {
                if (data.Jobs[i].JobId == jobId)
                {
                    return data.Jobs[i];
                }
            }

            Assert.Fail("work 섹션에 그 일의 기록이 없다: " + jobId + " ← " + json);
            return null;
        }

        /// <summary>잔다: 강제 취침으로 날을 넘기고 정산을 닫는다 (SleepToSummary 뒤 DismissSummary). 고양이는 집의 침대 옆으로 옮겨진다.</summary>
        protected IEnumerator Sleep()
        {
            yield return SleepToSummary();
            yield return DismissSummary();
        }

        /// <summary>가방의 지금 모습: 칸마다 "id:수" 를 번호 순서로 적고 끝에 고른 칸의 번호를 적는다. AssertBagUnchanged 에 넘긴다.</summary>
        protected string[] SnapshotBag()
        {
            int slotCount = Bag.SlotCount;
            var snapshot = new string[slotCount + 1];
            for (int i = 0; i < slotCount; i++)
            {
                snapshot[i] = Bag.GetItemId(i) + BagSnapshotSeparator + Bag.GetCount(i).ToString(CultureInfo.InvariantCulture);
            }

            snapshot[slotCount] = Bag.SelectedIndex.ToString(CultureInfo.InvariantCulture);
            return snapshot;
        }

        /// <summary>가방의 모든 칸(아이템과 수)과 고른 칸의 번호가 SnapshotBag 으로 적어 둔 것과 같은지 단언한다.</summary>
        protected void AssertBagUnchanged(string[] snapshot, string message)
        {
            CollectionAssert.AreEqual(snapshot, SnapshotBag(), message);
        }

        /// <summary>
        /// 평소의 잠: 침대에 도착한 것과 같은 요청(RequestSleep(false))을 내고, 확인 창이 뜨면 "잔다"를 눌러 정산 패널이 열릴 때까지 기다린다.
        /// 강제 취침(SleepToSummary)과 다른 길이다. 고양이를 옮기지 않는다.
        /// </summary>
        protected IEnumerator SleepInBedToSummary()
        {
            RequestSleep(false);
            yield return PlayModeTestHelpers.WaitUntil(
                () => SleepConfirm.IsOpen, "잠 확인 창이 열림 (다른 흐름이나 지역 전환 중에 한 요청은 무시된다)");
            PlayModeTestHelpers.Click(SleepConfirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "평소의 잠의 정산 패널이 열림");
        }

        /// <summary>정산 패널이 그동안 화면으로 열릴 때까지 기다린다 (SummaryPanel.IsOpen 이고 TitleText == AwayTitle).</summary>
        protected IEnumerator WaitForAwaySummary()
        {
            yield return PlayModeTestHelpers.WaitUntil(
                () => SummaryPanel.IsOpen && SummaryPanel.TitleText == AwayTitle, "정산 패널이 그동안 화면으로 열림");
        }

        /// <summary>고양이를 지금 지역의 그 칸 중심에 놓고 카메라를 바로 맞춘다. [정지] 에서도 된다.</summary>
        protected void StandAt(Vector2Int cell)
        {
            Mover.Teleport(World.CurrentRegion.CellToWorld(cell));

            // [정지] 에서는 카메라가 스스로 따라오지 않는다. 화면 좌표를 구하기 전에 여기서 맞춘다.
            Camera camera = Camera.main;
            Assert.IsNotNull(camera, "메인 카메라가 없다");
            camera.GetComponent<CameraFollow>().SnapToTarget();
        }

        /// <summary>핫바의 칸을 탭한 것과 같다: 버스에 HotbarSlotTapped 를 낸다.</summary>
        protected static void TapSlot(int index)
        {
            Services.Get<EventBus>().Publish(new HotbarSlotTapped(index));
        }

        /// <summary>그 아이템이 든 첫 칸이 골라져 있게 한다 (이미 골라져 있으면 그대로). 그 아이템이 없으면 실패한다.</summary>
        protected void SelectItem(string itemId)
        {
            int index = SlotOf(itemId);
            if (Bag.SelectedIndex != index)
            {
                TapSlot(index);
            }

            Assert.AreEqual(index, Bag.SelectedIndex, "칸이 골라지지 않았다: " + itemId);
        }

        /// <summary>
        /// 그 아이템이 든 첫 칸의 번호. 없으면 실패한다.
        /// 새 게임 가방의 칸 번호를 상수로 두지 않으려고 쓴다 (M11 S6: 가방의 모양이 도구에 기대지 않게).
        /// </summary>
        protected int SlotOf(string itemId)
        {
            for (int i = 0; i < Bag.SlotCount; i++)
            {
                if (Bag.GetItemId(i) == itemId)
                {
                    return i;
                }
            }

            Assert.Fail("가방에 아이템이 없다: " + itemId);
            return Inventory.NoSelection;
        }

        /// <summary>번호가 가장 낮은 빈 칸 (새로 얻은 것이 드는 칸). 빈 칸이 없으면 실패한다.</summary>
        protected int LowestEmptySlot()
        {
            for (int i = 0; i < Bag.SlotCount; i++)
            {
                if (Bag.GetCount(i) == 0)
                {
                    return i;
                }
            }

            Assert.Fail("가방에 빈 칸이 없다");
            return Inventory.NoSelection;
        }

        /// <summary>
        /// 타이틀에서 시작한 새 게임의 첫 자리에 서 있음을 단언한다 (SO_NewGameSettings_Main. 지역이 비었으면 월드의 시작 지점). 앞 판의 자리가 새지 않는지 볼 때 쓴다.
        /// </summary>
        protected void AssertAtNewGameStart()
        {
            var start = PlayModeTestHelpers.FindLoadedAsset<NewGameSettings>();
            if (start.StartRegion != null)
            {
                Assert.AreEqual(start.StartRegion.Id, World.CurrentRegion.Id, "새 게임의 첫 지역");
                Assert.AreEqual(start.StartCell, PlayerCell, "새 게임의 첫 칸");
                return;
            }

            var world = PlayModeTestHelpers.FindLoadedAsset<WorldDefinition>();
            Assert.AreEqual(world.StartRegion.Id, World.CurrentRegion.Id, "새 게임의 첫 지역");
            Assert.IsTrue(World.CurrentRegion.TryGetSpawnPosition(world.StartSpawnId, out Vector3 spawn));
            Assert.AreEqual(World.CurrentRegion.WorldToCell(spawn), PlayerCell, "새 게임의 첫 칸");
        }

        /// <summary>그 칸의 밭 기록 (떠 있지 않은 지역도 찾는다). 없으면 실패한다.</summary>
        protected FarmPlot PlotAt(string regionId, Vector2Int cell)
        {
            bool isFound = Farm.TryGetPlot(regionId, cell, out FarmPlot plot);
            Assert.IsTrue(
                isFound,
                "밭 기록이 없다: " + regionId + " (" + cell.x.ToString(CultureInfo.InvariantCulture)
                + ", " + cell.y.ToString(CultureInfo.InvariantCulture) + ")");
            return plot;
        }

        /// <summary>
        /// 지금 지역의 밭 그림 층(FarmSoilLayerName, FarmCropsLayerName)에서 그 칸의 타일 이름. 타일이 없으면 null.
        /// </summary>
        protected string FarmTileNameAt(string layerName, Vector2Int cell)
        {
            Transform layer = World.CurrentRegion.transform.Find("Grid/" + layerName);
            Assert.IsNotNull(layer, "지역에 밭 그림 층이 없다: " + layerName);
            TileBase tile = layer.GetComponent<Tilemap>().GetTile(new Vector3Int(cell.x, cell.y, 0));
            return tile != null ? tile.name : null;
        }

        /// <summary>
        /// 강제 취침을 요청하고 정산 패널이 열릴 때까지 기다린다 (RequestSleep(true)). 고양이는 집의 침대 옆으로 옮겨진다.
        /// </summary>
        protected IEnumerator SleepToSummary()
        {
            RequestSleep(true);
            yield return PlayModeTestHelpers.WaitUntil(
                () => SummaryPanel.IsOpen, "강제 취침의 정산 패널이 열림 (잠자기 흐름이나 지역 전환 중에 한 요청은 무시된다)");
        }

        /// <summary>정산 패널을 버튼으로 닫고 흐름이 끝날 때까지(!Cycle.IsBusy) 기다린다.</summary>
        protected IEnumerator DismissSummary()
        {
            Assert.IsTrue(SummaryPanel.IsOpen, "닫을 정산 패널이 열려 있지 않다");
            PlayModeTestHelpers.Click(SummaryPanel, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "정산을 닫은 뒤 잠자기 흐름이 끝남");
        }

        /// <summary>그 id 의 주민 오브젝트 (꺼져 있어도 찾는다). 없으면 실패한다.</summary>
        protected Resident ResidentOf(string residentId)
        {
            for (int i = 0; i < _residentObjects.Length; i++)
            {
                if (_residentObjects[i].Id == residentId)
                {
                    return _residentObjects[i];
                }
            }

            Assert.Fail("게임 씬에 주민이 없다: " + residentId + RebuildHint);
            return null;
        }

        /// <summary>그 주민이 지금 지역에서 선 칸 (World.CurrentRegion.WorldToCell(위치)).</summary>
        protected Vector2Int ResidentCell(string residentId)
        {
            return World.CurrentRegion.WorldToCell(ResidentOf(residentId).transform.position);
        }

        /// <summary>그 주민이 켜져 있으면 true (gameObject.activeInHierarchy).</summary>
        protected bool IsResidentVisible(string residentId)
        {
            return ResidentOf(residentId).gameObject.activeInHierarchy;
        }

        /// <summary>대화를 요청한다 (그 주민 옆에 도착한 것과 같다): 버스에 TalkRequested 를 낸다.</summary>
        protected static void RequestTalk(string residentId)
        {
            Services.Get<EventBus>().Publish(new TalkRequested(residentId));
        }

        /// <summary>
        /// 대사 창을 버튼으로 닫고 흐름이 끝날 때까지(!Cycle.IsBusy) 기다린 뒤 닫혔는지 단언한다.
        /// 누르기 전에 열려 있는지 단언한다 (닫을 것이 없는데 통과하지 않는다).
        /// </summary>
        protected IEnumerator CloseDialogue()
        {
            Assert.IsTrue(DialoguePanel.IsOpen, "닫을 대사 창이 열려 있지 않다");
            PlayModeTestHelpers.Click(DialoguePanel, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "대사 창을 닫은 뒤 대화 흐름이 끝남");
            Assert.IsFalse(DialoguePanel.IsOpen, "대사 창을 누르고 흐름이 끝났는데 창이 열려 있다");
        }

        /// <summary>
        /// 대사 창의 "주기" 버튼을 누르고(M10c R1: 선물은 누른 순간이다) 같은 창에 고마움의 대사가 뜰 때까지 기다린다.
        /// 누르기 전에 창이 열려 있고 버튼이 보이는지 단언한다.
        /// </summary>
        protected IEnumerator GiveInDialogue()
        {
            Assert.IsTrue(DialoguePanel.IsOpen, "주기를 누를 대사 창이 열려 있지 않다");
            Assert.IsTrue(DialoguePanel.IsSecondaryShown, "대사 창에 주기 버튼이 없다");
            PlayModeTestHelpers.Click(DialoguePanel, DialogueGiveName);
            yield return PlayModeTestHelpers.WaitUntil(
                () => !Cycle.IsBusy || (DialoguePanel.IsOpen && !DialoguePanel.IsSecondaryShown), "주기를 눌러 선물을 건넴");
        }

        /// <summary>
        /// 탭한 프레임에 열린 창들의 막(WindowTapGuard)이 다 걷힐 때까지 기다린다. 가상 손가락으로 창 안의 버튼을 누르기 전에 쓴다 (M10c R1).
        /// </summary>
        protected static IEnumerator WaitForWindowTapGuards()
        {
            yield return PlayModeTestHelpers.WaitForWindowTapGuards();
        }

        /// <summary>
        /// 저장을 심는다 (씬은 불러오지 않는다): clock (day, minuteOfDay), world (regionId, catCell),
        /// 그리고 null 이 아닌 inventory, residents. 파일의 저장 시각은 부른 순간의 Now 다.
        /// </summary>
        protected void WriteResidentSave(
            int day, int minuteOfDay, string regionId, Vector2Int catCell, string inventoryJson, string residentsJson)
        {
            var sections = new List<string>
            {
                "clock", PlayModeTestHelpers.ClockJson(day, minuteOfDay),
                "world", PlayModeTestHelpers.WorldJson(regionId, catCell.x, catCell.y),
            };
            AddSection(sections, "inventory", inventoryJson);
            AddSection(sections, "residents", residentsJson);

            // 심은 파일은 다른 SaveSystem 이 썼다. 같은 폴더를 다시 읽어야 보인다 (Relaunch 나 RestartSaveSystem 이 한다).
            PlayModeTestHelpers.WriteSave(SaveDirectory, Now, sections.ToArray());
        }

        /// <summary>
        /// WriteResidentSave 뒤 Relaunch(Game). isFrozen 이면 [정지] 다.
        /// 읽을 때 Error 나 Exception 로그를 내는 저장이면 부르기 전에 테스트 본문에서 LogAssert.Expect 를 둔다.
        /// </summary>
        protected IEnumerator LoadGameWithResidents(
            bool isFrozen, int day, int minuteOfDay, string regionId, Vector2Int catCell, string inventoryJson, string residentsJson)
        {
            if (isFrozen)
            {
                FreezeTime();
            }

            WriteResidentSave(day, minuteOfDay, regionId, catCell, inventoryJson, residentsJson);
            yield return Relaunch(SceneNames.Game);
        }

        /// <summary>
        /// 저장을 심는다 (씬은 불러오지 않는다): clock (day, minuteOfDay), world (regionId, catCell),
        /// 그리고 null 이 아닌 farm, inventory, economy. 파일의 저장 시각은 부른 순간의 Now 다.
        /// </summary>
        protected void WriteDaySave(
            int day, int minuteOfDay, string regionId, Vector2Int catCell, string farmJson, string inventoryJson, string economyJson)
        {
            var sections = new List<string>
            {
                "clock", PlayModeTestHelpers.ClockJson(day, minuteOfDay),
                "world", PlayModeTestHelpers.WorldJson(regionId, catCell.x, catCell.y),
            };
            AddSection(sections, "farm", farmJson);
            AddSection(sections, "inventory", inventoryJson);
            AddSection(sections, "economy", economyJson);

            // 심은 파일은 다른 SaveSystem 이 썼다. 같은 폴더를 다시 읽어야 보인다 (Relaunch 나 RestartSaveSystem 이 한다).
            PlayModeTestHelpers.WriteSave(SaveDirectory, Now, sections.ToArray());
        }

        /// <summary>
        /// WriteDaySave 뒤 Relaunch(Game). isFrozen 이면 [정지] 다.
        /// 읽을 때 Error 나 Exception 로그를 내는 저장이면 부르기 전에 테스트 본문에서 LogAssert.Expect 를 둔다.
        /// </summary>
        protected IEnumerator LoadGameOnDay(
            bool isFrozen,
            int day,
            int minuteOfDay,
            string regionId,
            Vector2Int catCell,
            string farmJson,
            string inventoryJson,
            string economyJson)
        {
            if (isFrozen)
            {
                FreezeTime();
            }

            WriteDaySave(day, minuteOfDay, regionId, catCell, farmJson, inventoryJson, economyJson);
            yield return Relaunch(SceneNames.Game);
        }

        /// <summary>
        /// 지금 지역의 바닥 층이나 장애물 층(GroundLayerName, ObstaclesLayerName)에서 그 칸의 타일 이름. 타일이 없으면 null.
        /// </summary>
        protected string TerrainTileNameAt(string layerName, Vector2Int cell)
        {
            Transform layer = World.CurrentRegion.transform.Find("Grid/" + layerName);
            Assert.IsNotNull(layer, "지역에 지형 층이 없다: " + layerName);
            TileBase tile = layer.GetComponent<Tilemap>().GetTile(new Vector3Int(cell.x, cell.y, 0));
            return tile != null ? tile.name : null;
        }

        /// <summary>전제의 단언: 그날의 날씨가 기대와 같다. 씬을 불러온 뒤(Seasons 가 묶인 뒤)에만 쓴다.</summary>
        protected void AssertWeather(int day, Weather expected)
        {
            Assert.AreEqual(
                expected,
                Seasons.GetWeather(day),
                "전제: 날씨의 표(명세 6.4절)가 바뀌었다. 날 " + day.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// 떨어지는 무늬의 반복 수를 지금의 캔버스 크기에 맞춘다: Canvas.ForceUpdateCanvases() 뒤 WeatherDisplay.Advance(0f).
        /// 위치는 밀리지 않는다. 무늬의 uvRect 나 Pattern 의 사각형을 읽기 전에 부른다.
        /// </summary>
        protected void SettleWeatherOverlay()
        {
            Canvas.ForceUpdateCanvases();
            WeatherDisplay.Advance(0f);
        }

        /// <summary>
        /// 저장을 심고 Game 씬을 불러온다: clock (day, minuteOfDay), world (regionId, catCell), null 이 아닌 inventory,
        /// 그리고 extraSections (섹션 id 와 JSON 을 번갈아 준다). inventoryJson 이 null 이면 진짜 시작 가방이다. isFrozen 이면 [정지] 다.
        /// [8배속] 테스트는 isFrozen 을 false 로 부르고 돌아온 뒤에 Time.timeScale 을 FastTimeScale 로 둔다.
        /// 읽을 때 Error 나 Exception 로그를 내는 저장이면 부르기 전에 테스트 본문에서 LogAssert.Expect 를 둔다.
        /// </summary>
        protected IEnumerator LoadWild(
            bool isFrozen,
            string regionId,
            Vector2Int catCell,
            int day,
            int minute,
            string inventoryJson,
            params string[] extraSections)
        {
            if (isFrozen)
            {
                FreezeTime();
            }

            var sections = new List<string>
            {
                "clock", PlayModeTestHelpers.ClockJson(day, minute),
                "world", PlayModeTestHelpers.WorldJson(regionId, catCell.x, catCell.y),
            };
            AddSection(sections, "inventory", inventoryJson);
            if (extraSections != null)
            {
                sections.AddRange(extraSections);
            }

            // 심은 파일은 다른 SaveSystem 이 썼다. 같은 폴더를 다시 읽어야 보인다 (Relaunch 가 한다).
            PlayModeTestHelpers.WriteSave(SaveDirectory, Now, sections.ToArray());
            yield return Relaunch(SceneNames.Game);
        }

        /// <summary>낚싯대가 든 칸이 골라져 있게 한다 (SelectItem(RodItemId)).</summary>
        protected void SelectRod()
        {
            SelectItem(PlayModeTestHelpers.RodItemId);
        }

        /// <summary>
        /// 드리운 줄에 입질이 오게 한다: 가장 긴 기다림만큼 초를 흘린 뒤 입질 중인지 단언한다.
        /// 한 번에 단계를 하나만 넘기므로 주사위의 값과 무관하게 입질에서 멈춘다.
        /// </summary>
        protected void StartBite()
        {
            Fishing.Advance(Wilds.MaxWaitSeconds);
            Assert.AreEqual(FishingPhase.Biting, Fishing.Phase, "가장 긴 기다림을 흘렸는데 입질이 오지 않았다 (줄을 드리웠는가)");
        }

        /// <summary>채집물의 그림 (Foraging/Spot&lt;index&gt;). 꺼져 있어도 찾는다. 없으면 실패한다.</summary>
        protected SpriteRenderer SpotRenderer(int index)
        {
            string spotName = SpotNamePrefix + index.ToString(CultureInfo.InvariantCulture);
            Transform spot = Forage.transform.Find(spotName);
            Assert.IsNotNull(spot, "Foraging 아래에 채집물의 그림이 없다: " + spotName + RebuildHint);
            return spot.GetComponent<SpriteRenderer>();
        }

        /// <summary>목장의 동물 오브젝트 (Ranch/Animal&lt;index&gt;). 꺼져 있어도 찾는다. 없으면 실패한다.</summary>
        protected Animal AnimalObject(int index)
        {
            string animalName = AnimalNamePrefix + index.ToString(CultureInfo.InvariantCulture);
            Transform found = Ranch.transform.Find(animalName);
            Assert.IsNotNull(found, "Ranch 아래에 동물이 없다: " + animalName + RebuildHint);
            Animal animal = found.GetComponent<Animal>();
            Assert.IsNotNull(animal, "동물 오브젝트에 Animal 이 없다: " + animalName + RebuildHint);
            return animal;
        }

        /// <summary>동물의 산출물 오브젝트 (Ranch/Product&lt;index&gt;). 꺼져 있어도 찾는다. 없으면 실패한다.</summary>
        protected AnimalProduct ProductObject(int index)
        {
            string productName = ProductNamePrefix + index.ToString(CultureInfo.InvariantCulture);
            Transform found = Ranch.transform.Find(productName);
            Assert.IsNotNull(found, "Ranch 아래에 산출물이 없다: " + productName + RebuildHint);
            AnimalProduct product = found.GetComponent<AnimalProduct>();
            Assert.IsNotNull(product, "산출물 오브젝트에 AnimalProduct 가 없다: " + productName + RebuildHint);
            return product;
        }

        /// <summary>애완동물 오브젝트 (Pets/Pet&lt;index&gt;). 꺼져 있어도 찾는다. 없으면 실패한다.</summary>
        protected Pet PetObject(int index)
        {
            string petName = PetNamePrefix + index.ToString(CultureInfo.InvariantCulture);
            Transform found = Pets.transform.Find(petName);
            Assert.IsNotNull(found, "Pets 아래에 애완동물이 없다: " + petName + RebuildHint);
            Pet pet = found.GetComponent<Pet>();
            Assert.IsNotNull(pet, "애완동물 오브젝트에 Pet 이 없다: " + petName + RebuildHint);
            return pet;
        }

        /// <summary>그 종의 오브젝트가 켜져 있고 지금 지역의 그 칸에 있음을 단언한다 (주인의 조회와 오브젝트의 위치 둘 다).</summary>
        protected void AssertPetAt(string petId, Vector2Int cell)
        {
            int index = Pets.IndexOf(petId);
            Assert.IsTrue(index >= 0, "모르는 종이다: " + petId);
            Pet pet = PetObject(index);
            Assert.IsTrue(Pets.IsShown(petId), "그 종이 놓여 있지 않다: " + petId);
            Assert.IsTrue(pet.IsShown, "그 종의 오브젝트가 꺼져 있다: " + petId);
            Assert.IsTrue(Pets.TryGetCell(petId, out Vector2Int found), "그 종의 칸을 알 수 없다: " + petId);
            Assert.AreEqual(cell, found, "그 종이 선 칸: " + petId);
            Assert.AreEqual(
                cell, World.CurrentRegion.WorldToCell(pet.transform.position), "그 종의 오브젝트가 놓인 칸: " + petId);
        }

        /// <summary>그 종의 오브젝트가 꺼져 있음을 단언한다 (주인의 조회와 오브젝트 둘 다).</summary>
        protected void AssertPetHidden(string petId)
        {
            int index = Pets.IndexOf(petId);
            Assert.IsTrue(index >= 0, "모르는 종이다: " + petId);
            Assert.IsFalse(Pets.IsShown(petId), "그 종이 놓여 있다: " + petId);
            Assert.IsFalse(PetObject(index).IsShown, "그 종의 오브젝트가 켜져 있다: " + petId);
            Assert.IsFalse(Pets.TryGetCell(petId, out Vector2Int _), "꺼진 종의 칸을 돌려줬다: " + petId);
        }

        /// <summary>그 종이 집으로 떠나는 중임을 단언한다: 그림만 켜져 있고 놓인 것이 아니다 (방금 친구가 됐고 함께 다니는 것이 따로 있다. M11c S22).</summary>
        protected void AssertPetLeaving(string petId)
        {
            int index = Pets.IndexOf(petId);
            Assert.IsTrue(index >= 0, "모르는 종이다: " + petId);
            Assert.IsTrue(Pets.IsLeaving(petId), "그 종이 떠나는 중이 아니다: " + petId);
            Assert.IsTrue(PetObject(index).IsShown, "떠나는 그림이 꺼져 있다: " + petId);
            Assert.IsFalse(Pets.IsShown(petId), "떠나는 종이 아직 놓여 있다: " + petId);
            Assert.IsFalse(Pets.TryGetCell(petId, out Vector2Int _), "떠나는 종의 칸을 돌려줬다: " + petId);
        }

        /// <summary>그 종의 장부의 수 넷을 단언한다: 길들인 진행, 친구인가, 친밀도, 마지막으로 먹인 날.</summary>
        protected void AssertPetLedger(string petId, int tameCount, bool isFriend, int bond, int lastFedDay)
        {
            Assert.AreEqual(tameCount, Pets.GetTameCount(petId), "길들인 진행: " + petId);
            Assert.AreEqual(isFriend, Pets.IsFriend(petId), "친구인가: " + petId);
            Assert.AreEqual(bond, Pets.GetBond(petId), "친밀도: " + petId);
            Assert.AreEqual(lastFedDay, Pets.GetLastFedDay(petId), "마지막으로 먹인 날: " + petId);
        }

        /// <summary>
        /// 저장을 심고 Game 씬을 불러온다: clock (day, SeededMinute), world (regionId, catCell), null 이 아닌 inventory 와 pets,
        /// 그리고 extraSections (섹션 id 와 JSON 을 번갈아 준다). petsJson 이 null 이면 그 섹션을 심지 않는다. isFrozen 이면 [정지] 다.
        /// </summary>
        protected IEnumerator LoadPets(
            bool isFrozen,
            string regionId,
            Vector2Int catCell,
            int day,
            string inventoryJson,
            string petsJson,
            params string[] extraSections)
        {
            var sections = new List<string>();
            AddSection(sections, PlayModeTestHelpers.PetsSectionId, petsJson);
            if (extraSections != null)
            {
                sections.AddRange(extraSections);
            }

            yield return LoadWild(isFrozen, regionId, catCell, day, SeededMinute, inventoryJson, sections.ToArray());
        }

        // 꾸미기의 경고만 센다. 기대한 경고도 센다 (LogAssert 는 경고가 없음을 볼 수 없다).
        private void OnLogMessageReceived(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Warning && condition != null && condition.Contains(DecorLogPrefix))
            {
                DecorWarningCount++;
            }
        }

        // 그 이름의 자식의 글자 (TMP). 없으면 실패한다.
        private static string ChildText(Transform parent, string childName)
        {
            Transform child = parent.Find(childName);
            Assert.IsNotNull(child, parent.name + " 아래에 글자가 없다: " + childName);
            return child.GetComponent<TMP_Text>().text;
        }

        // json 이 null 이면 그 섹션을 쓰지 않는다 (주인이 기본 상태로 시작한다).
        private static void AddSection(List<string> sections, string sectionId, string json)
        {
            if (json == null)
            {
                return;
            }

            sections.Add(sectionId);
            sections.Add(json);
        }

        private static void RemoveTestDevices()
        {
            var leftovers = new List<InputDevice>();
            foreach (InputDevice device in InputSystem.devices)
            {
                if (device.name.StartsWith(TestDevicePrefix, StringComparison.Ordinal))
                {
                    leftovers.Add(device);
                }
            }

            for (int i = 0; i < leftovers.Count; i++)
            {
                InputSystem.RemoveDevice(leftovers[i]);
            }
        }
    }
}
