using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using NUnit.Framework;
using TMPro;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatVillage.Tests
{
    internal static class PlayModeTestHelpers
    {
        public const float TimeoutSeconds = 15f;
        public const string CaptureDirectoryVariable = "CATVILLAGE_CAPTURE_DIR";

        /// <summary>
        /// 영어의 글꼴 에셋 이름. UI 키트 B (M10b S5) 에서 영어도 한국어와 같은 Jua 다.
        /// 시안 A·C 로 바꾸면 "FNT_LiberationSans_SDF" 로 돌린다 (빌더의 UiStyle.EnglishFontAssetPath 와 짝).
        /// </summary>
        public const string EnglishFontName = "FNT_Jua_SDF";

        public const int CaptureWidth = 1334;
        public const int CaptureHeight = 750;

        /// <summary>가방(= 핫바)의 칸 수. SO_GameSettings_Main 의 값과 같다.</summary>
        public const int BagSlotCount = 12;

        /// <summary>낚싯대의 아이템 id. 카탈로그 에셋의 값과 같다.</summary>
        public const string RodItemId = "FishingRod";

        /// <summary>새 게임에서 낚싯대가 놓이는 칸 (맨 끝 칸).</summary>
        public const int RodSlot = BagSlotCount - 1;

        /// <summary>
        /// 세이브 섹션 "inventory" 의 지금 버전 (M11). 버전 1 은 가방이 여덟 칸이고 낚싯대가 없던 때다.
        /// 버전 3 은 모양이 버전 2 와 같고 괭이와 물뿌리개가 없다.
        /// </summary>
        public const int InventorySectionVersion = 3;

        /// <summary>
        /// 괭이와 물뿌리개가 아이템이던 마지막 "inventory" 버전 (열두 칸, M6b 부터 M11 S6 까지). 이 버전까지의 가방은 그 두 아이템의 칸만 비워 읽힌다.
        /// </summary>
        public const int ToolBagSectionVersion = 2;

        /// <summary>
        /// 세이브 섹션 "clock" 의 지금 버전 (M11). 버전 1 에는 틈의 기준 시각이 없다. 버전 2 도 그 칸이 없거나 0 이면 뜻이 같다 (파일의 저장 시각이 기준).
        /// </summary>
        public const int ClockSectionVersion = 2;

        /// <summary>
        /// 세이브 섹션 "farm" 의 지금 버전 (M11). 버전 2 는 끝에 밭의 단계가 붙는다. 버전 1 은 넓히기가 없던 때라 처음의 흙만 흙으로 읽는다.
        /// </summary>
        public const int FarmSectionVersion = 2;

        /// <summary>
        /// 세이브 섹션 "ranch" 의 지금 버전 (M11). 버전 2 는 끝에 축사의 단계가 붙고 모든 단계의 동물(여덟)을 적는다. 버전 1 은 넓히기가 없던 때라 동물이 셋이다.
        /// </summary>
        public const int RanchSectionVersion = 2;

        /// <summary>
        /// 세이브 섹션 "almanac" 의 지금 버전 (M11b S18). 버전 2 는 끝에 받을 자격을 얻은 기념 가구의 목록이 붙는다 (없으면 빈 목록으로 읽힌다).
        /// 버전 1 (M11a 까지) 은 그 목록이 없어, 읽을 때 그때의 칸으로 다 찼던 분류의 자격을 한 번 채운다.
        /// </summary>
        public const int AlmanacSectionVersion = 2;

        /// <summary>
        /// 밭과 축사를 1 단계, 2 단계로 넓히는 값. SO_ExpansionSettings_Main 의 값과 같다 (§9 174, 175).
        /// 넓히기 시험들은 값을 따로 적지 않고 이 넷을 쓴다. 에셋과 같은지는 FarmExpansionBuyTests 와 RanchExpansionTests 가 NextExpansionPrice 로 본다.
        /// </summary>
        public const int FarmFirstPrice = 2000;
        public const int FarmSecondPrice = 5000;
        public const int RanchFirstPrice = 3000;
        public const int RanchSecondPrice = 7000;

        /// <summary>자리를 비운 하루로 세는 실제 시간(초). SO_DaySettings_Main 의 값과 같다.</summary>
        public const int AwayDaySeconds = 1800;

        /// <summary>자리를 비운 사이에 넘어가는 날 수의 상한. SO_DaySettings_Main 의 값과 같다.</summary>
        public const int MaxAwayDays = 3;

        /// <summary>재화의 상한. SO_GameSettings_Main 의 값과 같다.</summary>
        public const int MaxCoins = 999999;

        /// <summary>손가락으로 누르기 좋은 한 변의 하한 (pt). Apple HIG 의 44 pt 다.</summary>
        public const float FingerPoints = 44f;

        /// <summary>지원하는 가장 작은 화면 (16:9 폰, 가로 pt). 누르는 영역의 하한은 이 화면에서 잰다 (M10c R1).</summary>
        public const float SmallestScreenWidthPoints = 667f;

        /// <summary>지원하는 가장 작은 화면 (16:9 폰, 세로 pt).</summary>
        public const float SmallestScreenHeightPoints = 375f;

        /// <summary>
        /// 가장 작은 화면에서 FingerPoints 가 되는 캔버스 단위의 길이. CanvasScaler(Scale With Screen Size, 너비·높이 섞기)의 공식대로 잰다.
        /// 1920 × 1080, 반반이면 약 127 이다.
        /// </summary>
        public static float MinTapCanvasSize(CanvasScaler scaler)
        {
            Assert.IsNotNull(scaler, "CanvasScaler 가 없다");
            Vector2 reference = scaler.referenceResolution;
            float logWidth = Mathf.Log(SmallestScreenWidthPoints / reference.x, 2f);
            float logHeight = Mathf.Log(SmallestScreenHeightPoints / reference.y, 2f);
            float pointsPerUnit = Mathf.Pow(2f, Mathf.Lerp(logWidth, logHeight, scaler.matchWidthOrHeight));
            return FingerPoints / pointsPerUnit;
        }

        /// <summary>그래픽의 누르는 영역 크기 (캔버스 단위): rect 를 raycastPadding 만큼 넓힌 것 (음수가 바깥).</summary>
        public static Vector2 HitSize(Graphic graphic)
        {
            Vector4 padding = graphic.raycastPadding;
            Rect rect = graphic.rectTransform.rect;
            return new Vector2(rect.width - padding.x - padding.z, rect.height - padding.y - padding.w);
        }

        /// <summary>그날의 첫 대화가 주는 호감도 점수. SO_FriendshipSettings_Main 의 값과 같다.</summary>
        public const int TalkPoints = 10;

        /// <summary>보통인 선물이 주는 호감도 점수. SO_FriendshipSettings_Main 의 값과 같다.</summary>
        public const int NeutralGiftPoints = 20;

        /// <summary>좋아하는 선물이 주는 호감도 점수. SO_FriendshipSettings_Main 의 값과 같다.</summary>
        public const int LikedGiftPoints = 40;

        /// <summary>아주 좋아하는 선물이 주는 호감도 점수. SO_FriendshipSettings_Main 의 값과 같다.</summary>
        public const int LovedGiftPoints = 80;

        /// <summary>호감도 점수의 상한 (단계당 100 x 최고 5단계). SO_FriendshipSettings_Main 의 값과 같다.</summary>
        public const int MaxFriendshipPoints = 500;

        /// <summary>한 계절의 날 수. SO_SeasonSettings_Main 의 값과 같다.</summary>
        public const int DaysPerSeason = 28;

        /// <summary>첫해 여름의 첫날.</summary>
        public const int FirstSummerDay = 29;

        /// <summary>첫해 가을의 첫날.</summary>
        public const int FirstAutumnDay = 57;

        /// <summary>첫해 겨울의 첫날.</summary>
        public const int FirstWinterDay = 85;

        /// <summary>둘째 해 봄의 첫날.</summary>
        public const int FirstDayOfSecondYear = 113;

        /// <summary>처음으로 비가 오는 날 (첫해 봄 12일). SO_SeasonSettings_Main 의 씨앗과 확률에서 나온다.</summary>
        public const int FirstRainyDay = 12;

        /// <summary>처음으로 눈이 오는 날 (첫해 겨울 3일).</summary>
        public const int FirstSnowyDay = 87;

        /// <summary>처음으로 비가 오는 "계절의 첫날" (다섯째 해 봄 1일).</summary>
        public const int RainySeasonStartDay = 449;

        // 물고기 다섯과 채집물 여섯의 아이템 id. 카탈로그 에셋의 값과 같다.
        public const string MinnowItemId = "Minnow";
        public const string CarpItemId = "Carp";
        public const string CatfishItemId = "Catfish";
        public const string TroutItemId = "Trout";
        public const string SmeltItemId = "Smelt";
        public const string DandelionItemId = "Dandelion";
        public const string CloverItemId = "Clover";
        public const string BerryItemId = "Berry";
        public const string AcornItemId = "Acorn";
        public const string MushroomItemId = "Mushroom";
        public const string PineconeItemId = "Pinecone";

        /// <summary>Carp 한 마리를 파는 값. SO_Item_Carp 의 값과 같다.</summary>
        public const int CarpSellPrice = 7;

        // 의뢰 묶음 Barn 의 줄마다의 필요 수와 필요한 재화. 빌더의 표(PlaceholderRanch.CreateQuest)와 같다.
        public const int QuestCatnip = 10;
        public const int QuestCarrot = 10;
        public const int QuestMinnow = 5;
        public const int QuestClover = 5;
        public const int QuestCoins = 500;

        /// <summary>목장 지역의 id. SO_RanchSettings_Main 의 값과 같다.</summary>
        public const string RanchRegionId = "Ranch";

        // 축사의 산출물 둘의 아이템 id. 카탈로그 에셋의 값과 같다.
        public const string EggItemId = "Egg";
        public const string MilkItemId = "Milk";

        // 공방의 가공품 셋의 아이템 id (M11b). 카탈로그 에셋의 값과 같다.
        public const string CheeseItemId = "Cheese";
        public const string PickledEggItemId = "PickledEgg";
        public const string AgedCheeseItemId = "AgedCheese";

        /// <summary>세이브 섹션 "atelier" 의 id 와, 저장 파일에 들어가는 설비의 id 셋 (M11b. SO_Station_* 의 값과 같다).</summary>
        public const string AtelierSectionId = "atelier";
        public const string CheeseVatStationId = "CheeseVat";
        public const string PickleJarStationId = "PickleJar";
        public const string AgingShelfStationId = "AgingShelf";

        /// <summary>집 지역의 id. 화덕이 여기에 있다.</summary>
        public const string HomeRegionId = "Home";

        // 요리 여덟의 아이템 id 와 파는 값. 카탈로그 에셋의 값과 같다 (빌더의 표 PlaceholderCooking.CreateDishes).
        public const string FishSkewerItemId = "FishSkewer";
        public const string SaladItemId = "Salad";
        public const string HotPotItemId = "HotPot";
        public const string PuddingItemId = "Pudding";
        public const string CatnipCookieItemId = "CatnipCookie";
        public const string CarrotCakeItemId = "CarrotCake";
        public const string CheeseOmeletItemId = "CheeseOmelet";
        public const string EggSaladItemId = "EggSalad";
        public const int FishSkewerSellPrice = 13;
        public const int SaladSellPrice = 65;
        public const int HotPotSellPrice = 80;
        public const int PuddingSellPrice = 165;
        public const int CatnipCookieSellPrice = 120;
        public const int CarrotCakeSellPrice = 345;

        /// <summary>요리를 먹은 날의 걷기 속도 배율. SO_CookingSettings_Main 의 값과 같다 (M11b S18 에 1.5 에서 낮췄다. 사용자 결정 2026-12-18).</summary>
        public const float FedSpeedMultiplier = 1.3f;

        /// <summary>세이브 섹션 "work" 의 id 와, 저장 파일에 들어가는 일의 id 넷.</summary>
        public const string WorkSectionId = "work";
        public const string WaterJobId = "Water";
        public const string RanchJobId = "Ranch";
        public const string GatherJobId = "Gather";
        public const string AtelierJobId = "Atelier";

        /// <summary>일의 하루 일당 (SO_WorkSettings_Main 과 같다).</summary>
        public const int WaterWage = 30;
        public const int RanchWage = 60;
        public const int AtelierWage = 50;
        public const int GatherWage = 40;

        /// <summary>일을 맡길 수 있는 호감도의 점수 (2단계).</summary>
        public const int WorkMinLevelPoints = 200;

        /// <summary>받는 상자의 상한.</summary>
        public const int CrateCapacity = 80;

        /// <summary>집 꾸미기의 세이브 섹션 id.</summary>
        public const string DecorSectionId = "decor";

        /// <summary>가구 여덟의 아이템 id. 앞의 넷은 가게에서 사고 뒤의 넷은 만든다. 빌더의 표(PlaceholderDecor.CreateFurniture)와 같다.</summary>
        public const string ChairItemId = "Chair";
        public const string TableItemId = "Table";
        public const string RugItemId = "Rug";
        public const string PlantPotItemId = "PlantPot";
        public const string CatnipPillowItemId = "CatnipPillow";
        public const string FishTankItemId = "FishTank";
        public const string PumpkinLampItemId = "PumpkinLamp";
        public const string PineTreeItemId = "PineTree";

        /// <summary>집들이 깔개의 아이템 id (M10h). 사지도 만들지도 못하고 선물로만 받는다.</summary>
        public const string WelcomeRugItemId = "WelcomeRug";

        /// <summary>2일째 아침의 정산 끝에 붙는 선물의 줄 (영어, 앞의 줄바꿈까지). 1일째에서 날을 넘기는 시험이 기대값에 잇는다.</summary>
        public const string WelcomeGiftLine = "\nA neighbor left you a welcome rug.";

        /// <summary>가구 진열대의 값 (가게의 넷).</summary>
        public const int ChairPrice = 150;
        public const int TablePrice = 300;
        public const int RugPrice = 200;
        public const int PlantPotPrice = 250;

        /// <summary>가구를 출하했을 때의 값. 가게의 넷은 산 값의 절반, 만든 넷은 재료의 파는 값의 합의 절반이다.</summary>
        public const int ChairSellPrice = 75;
        public const int TableSellPrice = 150;
        public const int RugSellPrice = 100;
        public const int PlantPotSellPrice = 125;
        public const int CatnipPillowSellPrice = 95;
        public const int FishTankSellPrice = 16;
        public const int PumpkinLampSellPrice = 148;
        public const int PineTreeSellPrice = 58;

        /// <summary>집을 넓히는 값.</summary>
        public const int ExpansionPrice = 5000;

        /// <summary>처음 집과 넓힌 집의 폭 (칸).</summary>
        public const int HomeWidth = 9;
        public const int HomeLargeWidth = 13;

        /// <summary>세이브 섹션 "pets" 의 id.</summary>
        public const string PetsSectionId = "pets";

        /// <summary>애완동물의 종 셋의 id. 빌더의 표(PlaceholderPets.CreateSpecs)와 같고 이 순서가 번호다.</summary>
        public const string SparrowPetId = "Sparrow";
        public const string SquirrelPetId = "Squirrel";
        public const string OtterPetId = "Otter";

        /// <summary>야생의 것이 나타나는 두 지역의 id.</summary>
        public const string VillageRegionId = "Village";
        public const string FarmRegionId = "Farm";

        /// <summary>애완동물의 수치. SO_PetSettings_Main 의 값과 같다.</summary>
        public const int PetTameFeeds = 3;
        public const int PetStartBond = 4;
        public const int PetMaxBond = 20;
        public const int PetMaxHearts = 5;

        /// <summary>씨앗 9003 의 첫 주: 참새가 오는 날과 안 오는 날, 수달이 오는 날, 다람쥐가 오는 날.</summary>
        public const int SparrowVisitDay = 2;
        public const int SparrowQuietDay = 3;
        public const int OtterVisitDay = 3;
        public const int SquirrelVisitDay = 5;

        // 도감 (세이브 섹션 "almanac" 버전 1). 분류(탭)의 번호는 SO_AlmanacSettings_Main 의 순서다.
        public const string AlmanacSectionId = "almanac";
        public const string EmptyAlmanacJson = "{\"_items\":[],\"_gifts\":[],\"_earned\":[]}";
        public const int CropsTab = 0;
        public const int FishTab = 1;
        public const int ForageTab = 2;
        public const int RanchTab = 3;
        public const int DishesTab = 4;
        public const int FurnitureTab = 5;
        public const int PetsTab = 6;
        public const int NeighborsTab = 7;

        // 물건의 분류는 앞의 여섯이다 (CropsTab ~ FurnitureTab).
        public const int AlmanacItemTabCount = 6;

        // 도감 창에서 아직 얻지 못한 칸의 이름.
        public const string UnknownName = "???";

        // 새 항목 안내의 글자 (NoticeHud 와 같다. 앞말의 끝에 빈칸 하나).
        public const string NewEntryPrefix = "New: ";
        public const string NewEntryMoreSeparator = " +";

        // 도감의 기념 가구의 아이템 id (분류의 순서). 빌더의 표(PlaceholderAlmanac.CreateCategories 의 TrophyId)와 같다.
        public const string TrophyCropsItemId = "TrophyCrops";
        public const string TrophyFishItemId = "TrophyFish";
        public const string TrophyForageItemId = "TrophyForage";
        public const string TrophyRanchItemId = "TrophyRanch";
        public const string TrophyDishesItemId = "TrophyDishes";
        public const string TrophyFurnitureItemId = "TrophyFurniture";
        public const string TrophyPetsItemId = "TrophyPets";
        public const string TrophyResidentsItemId = "TrophyResidents";

        // 기념 가구를 받았을 때의 안내의 글자 (NoticeHud 와 같다).
        public const string KeepsakeNotice = "Got a keepsake!";

        // 축제의 세이브 섹션 id.
        public const string FestivalSectionId = "festival";

        // 축제의 날 (계절의 20일)과 그 전날 (19일). 빌더의 값(PlaceholderFestival.DayOfSeason)과 계절의 길이에서 나온다.
        public const int SpringFairDay = 20;
        public const int SummerFairDay = 48;
        public const int AutumnFairDay = 76;
        public const int WinterFairDay = 104;
        public const int SecondSpringFairDay = 132;
        public const int SpringFairEveDay = 19;
        public const int SummerFairEveDay = 47;
        public const int AutumnFairEveDay = 75;
        public const int WinterFairEveDay = 103;
        public const int SecondSpringFairEveDay = 131;
        public const int SecondAutumnFairDay = 188;

        // 날씨가 맑지 않은 축제의 날. 위의 날은 전부 맑다. 5년째 여름의 20일에 비가, 7년째 겨울의 20일에 눈이 온다
        // (날씨의 씨앗 289633 과 확률의 표에서 나온다. 쓰는 테스트가 SceneTestBase.AssertWeather 로 전제를 확인한다).
        public const int RainyFairDay = 496;
        public const int SnowyFairDay = 776;

        // 부스가 여는 분과 닫는 분 (10:00, 20:00).
        public const int FairOpenMinute = 600;
        public const int FairCloseMinute = 1200;

        // 목장의 동물 수: 모든 단계를 합친 수와, 넓히기가 없던 때(버전 1)의 수. 빌더의 표(PlaceholderRanch.CreateSpots)와 같다.
        // RanchJson 과 LegacyRanchJson 이 모자란 동물을 이 수까지 채운다.
        private const int RanchAnimalCount = 8;
        private const int LegacyRanchAnimalCount = 3;

        private const float CaptureCanvasDistance = 1f;

        // FriendJson 이 적는 친해진 날.
        private const int PetFriendDay = 1;

        // 심는 가방의 씨앗: 봄의 씨앗 둘(Catnip, Carrot)은 여섯 개씩, 맨 끝 칸에 낚싯대 하나. 카탈로그 에셋의 값과 같다.
        // 나머지 씨앗의 id 는 AllSeedsBagJson 이 쓴다. 호미·물뿌리개는 심지 않는다 (M11 S6: 시험이 곧 없어질 도구에 기대지 않는다).
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CarrotSeedsItemId = "CarrotSeeds";
        private const string PumpkinSeedsItemId = "PumpkinSeeds";
        private const string TomatoSeedsItemId = "TomatoSeeds";
        private const string RadishSeedsItemId = "RadishSeeds";
        private const string CabbageSeedsItemId = "CabbageSeeds";
        private const int StarterToolCount = 1;
        private const int StarterSeedCount = 6;

        // "inventory", "clock", "farm" 섹션의 id. WriteSave 가 이 셋만 지금 버전(InventorySectionVersion, ClockSectionVersion, FarmSectionVersion)으로 쓴다.
        private const string InventorySectionId = "inventory";
        private const string ClockSectionId = "clock";
        private const string FarmSectionId = "farm";
        private const string RanchSectionId = "ranch";

        // 가방·시계·밭 말고 모든 섹션의 버전, 그리고 WriteLegacySave 가 쓰는 버전.
        private const int FirstSectionVersion = 1;

        // 시작 물품 네 칸과 낚싯대의 칸 사이에 있는 빈 칸의 수. StarterBagJson 이 받을 수 있는 칸의 상한이다.
        private const int StarterFreeSlotCount = 7;

        // "inventory" 섹션에서 고른 칸이 없다는 값.
        private const int NoSelectedIndex = -1;

        // 손가락을 가리지 않는 QueueTouch 와 TouchAt 이 쓰는 터치 id.
        private const int TouchId = 1;

        /// <summary>조건이 참이 될 때까지 프레임을 넘긴다. 실제 시간 기준으로 제한 시간을 넘기면 실패한다.</summary>
        public static IEnumerator WaitUntil(Func<bool> condition, string description)
        {
            float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline)
                {
                    Assert.Fail("제한 시간 안에 조건이 만족되지 않았다: " + description);
                }

                yield return null;
            }
        }

        public static IEnumerator WaitForActiveScene(string sceneName)
        {
            return WaitUntil(() => SceneManager.GetActiveScene().name == sceneName, "활성 씬이 " + sceneName);
        }

        /// <summary>타이틀의 털 고르기 패널의 이름 (UI_TitleScreen 의 자식).</summary>
        public const string FurPickerName = "UI_FurPicker";

        /// <summary>
        /// 새 게임을 누른 뒤 (확인 창이 있으면 답한 뒤) 털 고르기가 뜨기를 기다려 기본 털 그대로 Start 를 누르고, Game 이 활성 씬이 될 때까지 기다린다.
        /// </summary>
        public static IEnumerator PickFurAndWaitForGame()
        {
            FurPickerPanel picker = FindFurPicker();
            yield return WaitUntil(() => picker.IsOpen, "털 고르기가 뜸");
            Click(picker, "ConfirmButton");
            yield return WaitForActiveScene(SceneNames.Game);
        }

        /// <summary>타이틀의 털 고르기 패널 (꺼져 있어도 찾는다).</summary>
        public static FurPickerPanel FindFurPicker()
        {
            foreach (FurPickerPanel picker in Object.FindObjectsByType<FurPickerPanel>(FindObjectsInactive.Include))
            {
                return picker;
            }

            Assert.Fail("타이틀에 털 고르기가 없다: " + FurPickerName);
            return null;
        }

        /// <summary>배속과 무관한 실제 시간만큼 프레임을 넘긴다. "일어나지 않는다"를 볼 때만 쓴다.</summary>
        public static IEnumerator WaitForRealSeconds(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
            {
                yield return null;
            }
        }

        /// <summary>씬 하나만 남기고 불러온 뒤 한 프레임을 넘긴다 (Start 가 끝난다).</summary>
        public static IEnumerator LoadScene(string sceneName)
        {
            yield return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            yield return null;
        }

        /// <summary>
        /// 진행 중인 씬 로드를 기다린 뒤, 불러와 있는 씬의 루트 오브젝트를 전부 파괴해 빈 씬으로 만든다.
        /// 이전 씬의 구독자와 진행 중인 흐름이 다음 테스트로 넘어가지 않게 한다.
        /// </summary>
        public static IEnumerator DestroySceneObjects(bool keepsSoundPlayer = false)
        {
            if (Services.TryGet(out ISceneFlow sceneFlow))
            {
                yield return WaitUntil(() => !sceneFlow.IsLoading, "씬 로드가 끝남");
            }

            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded)
                {
                    continue;
                }

                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    // 테스트 러너의 오브젝트(HideFlags.DontSave)는 건드리지 않는다.
                    if ((root.hideFlags & HideFlags.DontSave) == HideFlags.None)
                    {
                        Object.Destroy(root);
                    }
                }
            }

            // 듣는 카메라가 없는 채로 재생기가 남으면 엔진이 로그를 남긴다. 씬의 소리 뿌리와 같은 프레임에 버려야 뿌리가 버려진 재생기를 부르지 않는다.
            if (!keepsSoundPlayer)
            {
                ReleaseSoundPlayer();
            }

            // Destroy 는 프레임 끝에 일어난다.
            yield return null;
        }

        /// <summary>소리 재생기를 버린다. 씬을 넘어 사는 오브젝트라 씬과 함께 사라지지 않는다. 다음 씬의 진입점이 새로 만든다.</summary>
        public static void ReleaseSoundPlayer()
        {
            if (Services.TryGet(out SoundPlayer player))
            {
                player.Release();
                Services.Unregister<SoundPlayer>();
            }
        }

        /// <summary>캔버스 아래의 패널을 이름으로 찾는다. 꺼져 있어도 찾는다.</summary>
        public static ModalPanel FindPanel(string canvasName, string panelName)
        {
            GameObject canvas = GameObject.Find(canvasName);
            Assert.IsNotNull(canvas, "캔버스가 없다: " + canvasName);
            Transform panel = canvas.transform.Find(panelName);
            Assert.IsNotNull(panel, canvasName + " 아래에 패널이 없다: " + panelName);
            ModalPanel modal = panel.GetComponent<ModalPanel>();
            Assert.IsNotNull(modal, panelName + " 에 ModalPanel 이 없다");
            return modal;
        }

        /// <summary>root 아래의 버튼을 이름으로 찾아 누른다. 꺼져 있는 버튼도 찾는다.</summary>
        public static void Click(Component root, string buttonName)
        {
            Button[] buttons = root.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i].name == buttonName)
                {
                    buttons[i].onClick.Invoke();
                    return;
                }
            }

            Assert.Fail(root.name + " 아래에 버튼이 없다: " + buttonName);
        }

        /// <summary>켜져 있는 Global Light 2D 를 돌려준다. 정확히 하나가 아니면 실패한다.</summary>
        public static Light2D FindGlobalLight()
        {
            Light2D[] lights = Object.FindObjectsByType<Light2D>();
            Light2D found = null;
            int count = 0;
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].lightType == Light2D.LightType.Global)
                {
                    found = lights[i];
                    count++;
                }
            }

            Assert.AreEqual(1, count, "켜진 Global Light 2D 는 정확히 하나여야 한다");
            return found;
        }

        /// <summary>씬이 참조해 메모리에 올라와 있는 에셋을 타입으로 찾는다 (예: DaySettings).</summary>
        public static T FindLoadedAsset<T>() where T : Object
        {
            T[] assets = Resources.FindObjectsOfTypeAll<T>();
            Assert.IsTrue(assets.Length > 0, "불러온 에셋이 없다: " + typeof(T).Name);
            return assets[0];
        }

        /// <summary>
        /// 섹션들을 담은 정상 세이브 파일을 폴더에 만든다. sections 는 id 와 JSON 을 번갈아 준다.
        /// "inventory" 는 InventorySectionVersion 으로, "clock" 은 ClockSectionVersion 으로, "farm" 은 FarmSectionVersion 으로, "ranch" 는 RanchSectionVersion 으로, "almanac" 은 AlmanacSectionVersion 으로,
        /// 나머지는 버전 1 로 쓴다.
        /// 게임이 이미 저장한 폴더에 다시 심을 수 있어야 한다 (더 낮은 버전으로 등록하면 SaveSystem 이 더 새 섹션이라며 오류를 낸다).
        /// 버전 1 의 시계를 심으려면 WriteLegacySave 나 WriteRawSave 를, 버전 1 의 밭을 심으려면 WriteSaveWithLegacyFarm 을,
        /// 괭이와 물뿌리개가 든 옛 가방(버전 2)을 심으려면 WriteSaveWithToolBag 을, 그 넷을 전부 M10d 의 버전으로 심으려면 WriteSaveBeforeExpansion 을 쓴다.
        /// </summary>
        public static void WriteSave(string directory, long unixSeconds, params string[] sections)
        {
            WriteSections(directory, unixSeconds, CurrentVersionOf, sections);
        }

        /// <summary>
        /// WriteSave 와 같되 "inventory" 만 버전 2 (ToolBagSectionVersion) 로 쓴다: 괭이와 물뿌리개가 아이템이던 때(M11 S6 까지)의 빌드가 쓴 가방이다.
        /// 옛 골든의 가방 글자(괭이·물뿌리개가 든)는 이것으로 심는다. 게임이 아직 저장하지 않은 폴더에만 쓴다
        /// (버전 3 의 inventory 가 있는 폴더에서는 SaveSystem 이 더 새 섹션이라며 오류를 낸다).
        /// </summary>
        public static void WriteSaveWithToolBag(string directory, long unixSeconds, params string[] sections)
        {
            WriteSections(
                directory, unixSeconds, id => id == InventorySectionId ? ToolBagSectionVersion : CurrentVersionOf(id), sections);
        }

        /// <summary>
        /// WriteSave 와 같되 "farm" 만 버전 1 로 쓴다: 밭 넓히기가 없던 때(M10d 까지)의 빌드가 쓴 farm 섹션이다.
        /// 게임이 아직 저장하지 않은 폴더에만 쓴다 (버전 2 의 farm 이 있는 폴더에서는 SaveSystem 이 더 새 섹션이라며 오류를 낸다).
        /// </summary>
        public static void WriteSaveWithLegacyFarm(string directory, long unixSeconds, params string[] sections)
        {
            WriteSections(directory, unixSeconds, id => id == FarmSectionId ? FirstSectionVersion : CurrentVersionOf(id), sections);
        }

        /// <summary>
        /// WriteSave 와 같되 "almanac" 만 버전 1 로 쓴다: 받을 자격의 목록이 없던 때 (M11a 까지, M11b S17 까지) 의 빌드가 쓴 도감이다.
        /// 게임이 아직 저장하지 않은 폴더에만 쓴다 (버전 2 의 almanac 이 있는 폴더에서는 SaveSystem 이 더 새 섹션이라며 오류를 낸다).
        /// </summary>
        public static void WriteSaveWithLegacyAlmanac(string directory, long unixSeconds, params string[] sections)
        {
            WriteSections(
                directory, unixSeconds, id => id == AlmanacSectionId ? FirstSectionVersion : CurrentVersionOf(id), sections);
        }

        /// <summary>
        /// 모든 섹션을 M11 앞의 빌드 (M6b 부터 M10d 까지) 가 쓰던 버전으로 쓴다: "inventory" 는 2 (ToolBagSectionVersion), "clock"·"farm"·"ranch" 를 포함한 나머지는 1.
        /// 넓히기가 없던 때의 저장을 통째로 흉내 낼 때 쓴다 (옛 골든의 밭과 가방). 게임이 아직 저장하지 않은 폴더에만 쓴다.
        /// </summary>
        public static void WriteSaveBeforeExpansion(string directory, long unixSeconds, params string[] sections)
        {
            WriteSections(
                directory, unixSeconds, id => id == InventorySectionId ? ToolBagSectionVersion : FirstSectionVersion, sections);
        }

        private static void WriteSections(string directory, long unixSeconds, Func<string, int> versionOf, string[] sections)
        {
            Assert.AreEqual(0, sections.Length % 2, "sections 는 id 와 JSON 의 쌍이어야 한다");
            var saves = new SaveSystem(directory, () => unixSeconds);
            for (int i = 0; i < sections.Length; i += 2)
            {
                saves.Register(new TestSaveable(sections[i], versionOf(sections[i]), sections[i + 1]));
            }

            Assert.IsTrue(saves.Save(), "세이브 파일을 심지 못했다");
        }

        // WriteSave 가 그 섹션을 쓰는 버전. 버전이 오른 섹션만 지금 버전이고 나머지는 1 이다.
        private static int CurrentVersionOf(string sectionId)
        {
            switch (sectionId)
            {
                case InventorySectionId:
                    return InventorySectionVersion;
                case ClockSectionId:
                    return ClockSectionVersion;
                case FarmSectionId:
                    return FarmSectionVersion;
                case RanchSectionId:
                    return RanchSectionVersion;
                case AlmanacSectionId:
                    return AlmanacSectionVersion;
                default:
                    return FirstSectionVersion;
            }
        }

        /// <summary>
        /// 모든 섹션을 버전 1 로 쓴 세이브 파일을 폴더에 만든다 (가방이 여덟 칸이고 낚싯대가 없던 때의 저장).
        /// sections 는 id 와 JSON 을 번갈아 준다.
        /// </summary>
        public static void WriteLegacySave(string directory, long unixSeconds, params string[] sections)
        {
            Assert.AreEqual(0, sections.Length % 2, "sections 는 id 와 JSON 의 쌍이어야 한다");
            var saves = new SaveSystem(directory, () => unixSeconds);
            for (int i = 0; i < sections.Length; i += 2)
            {
                saves.Register(new TestSaveable(sections[i], FirstSectionVersion, sections[i + 1]));
            }

            Assert.IsTrue(saves.Save(), "세이브 파일을 심지 못했다");
        }

        /// <summary>
        /// 디스크의 세이브에서 섹션의 JSON 을 꺼낸다. 없으면 null. 읽을 수 있는 세이브에만 쓴다.
        /// SaveSystem 을 하나 더 만들어 읽으므로 정상 파일은 바꾸지 않지만, 깨진 파일이 있으면 그것을 옮기고 오류 로그를 낸다.
        /// </summary>
        public static string ReadSection(string directory, string sectionId)
        {
            var reader = new TestSaveable(sectionId, int.MaxValue, null);
            new SaveSystem(directory, () => 0L).Register(reader);
            return reader.RestoredJson;
        }

        /// <summary>디스크의 세이브에서 그 섹션이 적힌 버전을 꺼낸다. 없으면 0. ReadSection 과 같은 길로 읽는다.</summary>
        public static int ReadSectionVersion(string directory, string sectionId)
        {
            var reader = new TestSaveable(sectionId, int.MaxValue, null);
            new SaveSystem(directory, () => 0L).Register(reader);
            return reader.RestoredVersion;
        }

        public static string SaveFilePath(string directory)
        {
            return Path.Combine(directory, SaveSystem.FileName);
        }

        /// <summary>
        /// 폴더를 만들고 save.json 에 글자를 그대로 쓴다 (BOM 없는 UTF-8). 깨진 파일이나 골든 문자열을 심을 때 쓴다.
        /// 세이브 폴더는 첫 저장 전에는 없으므로, 테스트가 파일을 직접 쓸 때는 이 메서드로 쓴다.
        /// </summary>
        public static void WriteRawSave(string directory, string text)
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(SaveFilePath(directory), text, new UTF8Encoding(false));
        }

        /// <summary>
        /// 세이브 폴더가 만들어질 자리에 파일을 두어 쓰기가 실패하게 한다. 부모 폴더는 만든다.
        /// 아직 한 번도 저장하지 않은(폴더가 없는) 경로에만 쓴다.
        /// </summary>
        public static void BlockDirectoryWithFile(string directory)
        {
            Assert.IsFalse(Directory.Exists(directory), "이미 만들어진 세이브 폴더는 막을 수 없다: " + directory);
            Directory.CreateDirectory(Path.GetDirectoryName(directory));
            File.WriteAllText(directory, "blocked");
        }

        /// <summary>
        /// 세이브 섹션 "clock" 버전 1 의 JSON. 저장을 심을 때 쓴다: 틈의 기준 시각이 없어 파일의 저장 시각이 기준이다 (M10d 까지의 저장).
        /// WriteSave 는 이것을 버전 2 의 섹션으로 쓴다. 기준 시각의 칸이 없는 버전 2 는 버전 1 과 뜻이 같다 (주인은 버전을 보지 않는다).
        /// 지금의 빌드가 쓴 섹션과 견줄 때는 기준 시각을 받는 쪽을 쓴다.
        /// </summary>
        public static string ClockJson(int day, int minuteOfDay)
        {
            return "{\"_day\":" + day.ToString(CultureInfo.InvariantCulture)
                + ",\"_minuteOfDay\":" + minuteOfDay.ToString(CultureInfo.InvariantCulture) + "}";
        }

        /// <summary>
        /// 세이브 섹션 "clock" 버전 2 의 JSON (M11). awayAnchorUnix 는 틈의 기준 시각 (UTC 유닉스 초) 이다:
        /// 마지막으로 본 시각 − 아직 넘기지 않은 날 × AwayDaySeconds. 기다리는 날이 없으면 저장할 때의 Now 다.
        /// </summary>
        public static string ClockJson(int day, int minuteOfDay, long awayAnchorUnix)
        {
            return "{\"_day\":" + day.ToString(CultureInfo.InvariantCulture)
                + ",\"_minuteOfDay\":" + minuteOfDay.ToString(CultureInfo.InvariantCulture)
                + ",\"_awayAnchorUnix\":" + awayAnchorUnix.ToString(CultureInfo.InvariantCulture) + "}";
        }

        /// <summary>세이브 섹션 "world" 버전 1 의 JSON.</summary>
        public static string WorldJson(string regionId, int cellX, int cellY)
        {
            return "{\"_regionId\":\"" + regionId + "\",\"_cellX\":" + cellX.ToString(CultureInfo.InvariantCulture)
                + ",\"_cellY\":" + cellY.ToString(CultureInfo.InvariantCulture) + "}";
        }

        /// <summary>세이브 섹션 "inventory" 의 칸 하나 (버전 1 부터 3 까지 모양이 같다). 빈 칸은 SlotJson("", 0) 이다.</summary>
        public static string SlotJson(string itemId, int count)
        {
            return "{\"_itemId\":\"" + itemId + "\",\"_count\":" + count.ToString(CultureInfo.InvariantCulture) + "}";
        }

        /// <summary>
        /// 세이브 섹션 "inventory" 의 JSON (버전 2 와 3 이 같은 모양이다). 칸은 SlotJson 으로 만들어 번호 순서로 준다.
        /// BagSlotCount 보다 적으면 뒤를 빈 칸으로 채우고, 많으면 그대로 다 쓴다. 고른 칸이 없으면 selectedIndex 는 -1 이다.
        /// 낚싯대는 넣지 않는다. 옛 골든의 여덟 칸 글자(괭이·물뿌리개가 든)는 WriteSaveWithToolBag 으로 심는다: "칸이 여덟뿐인 버전 2"로 읽혀
        /// 낚싯대를 넣어 주지 않고, 뒤 네 칸과 도구의 두 칸이 빈다. 진짜 버전 1 의 길은 BagTwelveTests 가 WriteLegacySave 로 본다.
        /// </summary>
        public static string InventoryJson(int selectedIndex, params string[] slotJsons)
        {
            int givenCount = slotJsons == null ? 0 : slotJsons.Length;
            int slotCount = Mathf.Max(givenCount, BagSlotCount);
            var builder = new StringBuilder("{\"_slots\":[");
            for (int i = 0; i < slotCount; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                builder.Append(i < givenCount ? slotJsons[i] : SlotJson(string.Empty, 0));
            }

            builder.Append("],\"_selectedIndex\":");
            builder.Append(selectedIndex.ToString(CultureInfo.InvariantCulture));
            builder.Append('}');
            return builder.ToString();
        }

        /// <summary>
        /// 옛 저장(버전 2)의 시작 가방을 읽은 모양 (빈 칸 둘, 씨앗 두 칸, 빈 칸 일곱, 끝 칸에 낚싯대) 을 담은 "inventory" 섹션의 JSON. 고른 칸만 정한다.
        /// 씨앗이 칸 2·3 이고 괭이와 물뿌리개가 있던 앞 두 칸이 빈다 (M11 §1-8). 진짜 새 게임의 가방은 씨앗이 칸 0·1 이다 (도구가 없어 앞으로 당겨졌다).
        /// </summary>
        public static string StarterInventoryJson(int selectedIndex)
        {
            return StarterJson(selectedIndex, null);
        }

        /// <summary>
        /// StarterInventoryJson 의 네 칸 (빈 칸 둘, 씨앗 둘) 뒤에 받은 칸을 이은 "inventory" 섹션의 JSON. 칸은 SlotJson 으로 만든다. 고른 칸은 없다.
        /// 끝 칸에는 새 게임처럼 낚싯대가 있다. 그래서 받는 칸은 일곱까지고, 앞의 빈 칸 둘 때문에 받은 칸을 다 채워도 가방은 차지 않는다.
        /// </summary>
        public static string StarterBagJson(params string[] extraSlotJsons)
        {
            return StarterJson(NoSelectedIndex, extraSlotJsons);
        }

        /// <summary>
        /// 빈 칸이 없는 가방을 담은 "inventory" 섹션의 JSON. 받은 칸 뒤의 남는 칸을 전부 낚싯대로 채운다
        /// (도구는 출하·선물·구매·수확 어느 것과도 섞이지 않는다). 받은 칸에 빈 칸이 있으면 그 칸은 그대로 빈다.
        /// </summary>
        public static string FullBagJson(int selectedIndex, params string[] slotJsons)
        {
            int givenCount = slotJsons == null ? 0 : slotJsons.Length;
            var slots = new List<string>();
            for (int i = 0; i < givenCount; i++)
            {
                slots.Add(slotJsons[i]);
            }

            for (int i = givenCount; i < BagSlotCount; i++)
            {
                slots.Add(SlotJson(RodItemId, StarterToolCount));
            }

            return InventoryJson(selectedIndex, slots.ToArray());
        }

        /// <summary>
        /// 낚싯대 둘, 씨앗 여섯 가지(Catnip, Carrot, Pumpkin, Tomato, Radish, Cabbage 순) 6개씩을 담은 "inventory" 섹션의 JSON.
        /// 그 여덟 칸 뒤의 네 칸도 낚싯대라 열두 칸이 다 차고 고른 칸은 없다. 씨앗은 칸 2 부터다.
        /// </summary>
        public static string AllSeedsBagJson()
        {
            return FullBagJson(
                NoSelectedIndex,
                SlotJson(RodItemId, StarterToolCount),
                SlotJson(RodItemId, StarterToolCount),
                SlotJson(CatnipSeedsItemId, StarterSeedCount),
                SlotJson(CarrotSeedsItemId, StarterSeedCount),
                SlotJson(PumpkinSeedsItemId, StarterSeedCount),
                SlotJson(TomatoSeedsItemId, StarterSeedCount),
                SlotJson(RadishSeedsItemId, StarterSeedCount),
                SlotJson(CabbageSeedsItemId, StarterSeedCount));
        }

        /// <summary>
        /// 앞 네 칸이 다 찬 가방: 낚싯대 둘, 씨앗 두 칸 (StarterBagJson 과 같은 칸), 받은 칸, 빈 칸, 끝 칸의 낚싯대. 고른 칸은 없다.
        /// 받은 칸 앞에 빈 칸이 없어야 하는 시험 (새로 든 것이 비운 그 칸에 드는가) 이 쓴다.
        /// M11 S6: 그 시험들은 시작 가방의 도구 두 칸이 앞을 채운다는 것에 기댔다. 도구 대신 낚싯대로 채운다.
        /// </summary>
        public static string PackedBagJson(params string[] extraSlotJsons)
        {
            int extraCount = extraSlotJsons == null ? 0 : extraSlotJsons.Length;
            Assert.LessOrEqual(extraCount, StarterFreeSlotCount, "앞 네 칸과 낚싯대 사이에는 일곱 칸만 있다");
            var slots = new List<string>
            {
                SlotJson(RodItemId, StarterToolCount),
                SlotJson(RodItemId, StarterToolCount),
                SlotJson(CatnipSeedsItemId, StarterSeedCount),
                SlotJson(CarrotSeedsItemId, StarterSeedCount),
            };
            for (int i = 0; i < extraCount; i++)
            {
                slots.Add(extraSlotJsons[i]);
            }

            while (slots.Count < RodSlot)
            {
                slots.Add(SlotJson(string.Empty, 0));
            }

            slots.Add(SlotJson(RodItemId, StarterToolCount));
            return InventoryJson(NoSelectedIndex, slots.ToArray());
        }

        // 빈 칸 둘 (도구가 있던 자리), 씨앗 두 칸, 받은 칸, 빈 칸, 끝 칸의 낚싯대.
        private static string StarterJson(int selectedIndex, string[] extraSlotJsons)
        {
            int extraCount = extraSlotJsons == null ? 0 : extraSlotJsons.Length;
            Assert.LessOrEqual(
                extraCount, StarterFreeSlotCount, "시작 물품과 낚싯대 사이에는 일곱 칸만 있다. 가득 찬 가방은 FullBagJson 으로 만든다");
            var slots = new List<string>
            {
                SlotJson(string.Empty, 0),
                SlotJson(string.Empty, 0),
                SlotJson(CatnipSeedsItemId, StarterSeedCount),
                SlotJson(CarrotSeedsItemId, StarterSeedCount),
            };
            for (int i = 0; i < extraCount; i++)
            {
                slots.Add(extraSlotJsons[i]);
            }

            while (slots.Count < RodSlot)
            {
                slots.Add(SlotJson(string.Empty, 0));
            }

            slots.Add(SlotJson(RodItemId, StarterToolCount));
            return InventoryJson(selectedIndex, slots.ToArray());
        }

        /// <summary>
        /// 세이브 섹션 "economy" 버전 1 의 JSON: 재화와 출하 상자의 항목. 항목은 SlotJson 으로 만든다 (같은 모양이다).
        /// 빈 상자는 EconomyJson(coins) 이다.
        /// </summary>
        public static string EconomyJson(int coins, params string[] entryJsons)
        {
            int entryCount = entryJsons == null ? 0 : entryJsons.Length;
            var builder = new StringBuilder("{\"_coins\":");
            builder.Append(coins.ToString(CultureInfo.InvariantCulture));
            builder.Append(",\"_bin\":[");
            for (int i = 0; i < entryCount; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                builder.Append(entryJsons[i]);
            }

            builder.Append("]}");
            return builder.ToString();
        }

        /// <summary>
        /// 세이브 섹션 "quest" 버전 1 의 JSON (줄의 순서는 Catnip, Carrot, Minnow, Clover). 낸 것이 없으면 QuestJson(0, 0, 0, 0, 0, 0) 이다.
        /// 재화는 한 번에 내므로 정상 저장의 coins 는 0 이거나 QuestCoins 다. 완수하지 않았으면 completedDay 는 0 이다.
        /// </summary>
        public static string QuestJson(int catnip, int carrot, int minnow, int clover, int coins, int completedDay)
        {
            return "{\"_itemIds\":[\"Catnip\",\"Carrot\",\"Minnow\",\"Clover\"],\"_counts\":["
                + catnip.ToString(CultureInfo.InvariantCulture)
                + "," + carrot.ToString(CultureInfo.InvariantCulture)
                + "," + minnow.ToString(CultureInfo.InvariantCulture)
                + "," + clover.ToString(CultureInfo.InvariantCulture)
                + "],\"_coins\":" + coins.ToString(CultureInfo.InvariantCulture)
                + ",\"_completedDay\":" + completedDay.ToString(CultureInfo.InvariantCulture) + "}";
        }

        /// <summary>전부 채우고 그날 완수한 "quest" 섹션.</summary>
        public static string CompletedQuestJson(int completedDay)
        {
            return QuestJson(QuestCatnip, QuestCarrot, QuestMinnow, QuestClover, QuestCoins, completedDay);
        }

        /// <summary>세이브 섹션 "guide" 의 JSON: 첫 줄만 해 보고 안내를 끈 사람. 게시판은 아직 보지 않아 의뢰를 모른다.</summary>
        public static string GuideOffJson()
        {
            return "{\"_isOn\":false,\"_goalIds\":[\"harvest\"],\"_lineIds\":[]}";
        }

        /// <summary>세이브 섹션 "cooking" 버전 1 의 JSON. 먹은 적이 없으면 fedDay 는 0 이다.</summary>
        public static string CookingJson(int fedDay)
        {
            return "{\"_fedDay\":" + fedDay.ToString(CultureInfo.InvariantCulture) + "}";
        }

        /// <summary>
        /// 세이브 섹션 "ranch" 의 동물 하나 (버전 1 과 2 가 같다): 마지막으로 돌본 날, 놓여 있는 산출물이 생긴 날, 마지막으로 주운 날 (1 부터. 없으면 0).
        /// </summary>
        public static string RanchAnimalJson(int tendedDay, int readyDay, int collectedDay)
        {
            return "{\"_tendedDay\":" + tendedDay.ToString(CultureInfo.InvariantCulture)
                + ",\"_readyDay\":" + readyDay.ToString(CultureInfo.InvariantCulture)
                + ",\"_collectedDay\":" + collectedDay.ToString(CultureInfo.InvariantCulture) + "}";
        }

        /// <summary>
        /// 세이브 섹션 "ranch" 의 JSON: 넓히지 않은 축사 (단계 0). 게임이 버전 2 로 쓰는 글자와 같다. 동물은 RanchAnimalJson 으로 만들어 번호 순서로 준다.
        /// 여덟보다 적으면 뒤를 RanchAnimalJson(0, 0, 0) 으로 채운다.
        /// </summary>
        public static string RanchJson(params string[] animalJsons)
        {
            return RanchLevelJson(0, animalJsons);
        }

        /// <summary>세이브 섹션 "ranch" 버전 2 의 JSON: 축사의 단계가 level 이다 (0 은 넓히지 않은 축사). 동물은 여덟까지 빈 기록으로 채운다.</summary>
        public static string RanchLevelJson(int level, params string[] animalJsons)
        {
            string animals = RanchAnimalsJson(RanchAnimalCount, animalJsons);
            return animals.Substring(0, animals.Length - 1) + ",\"_level\":" + level.ToString(CultureInfo.InvariantCulture) + "}";
        }

        /// <summary>세이브 섹션 "atelier" 의 차 있는 칸 하나: 설비의 id, 만드는 아이템의 id, 다 되는 날 (1 부터).</summary>
        public static string AtelierSlotJson(string stationId, string itemId, int readyDay)
        {
            return "{\"_stationId\":\"" + stationId + "\",\"_itemId\":\"" + itemId + "\",\"_readyDay\":"
                + readyDay.ToString(CultureInfo.InvariantCulture) + "}";
        }

        /// <summary>
        /// 세이브 섹션 "atelier" 버전 1 의 JSON: 공방의 단계 (0 은 아직 짓지 않은 것) 와 차 있는 칸 (AtelierSlotJson 으로 만들어 넣은 순서로 준다).
        /// 게임이 쓰는 글자와 같다.
        /// </summary>
        public static string AtelierJson(int level, params string[] slotJsons)
        {
            return "{\"_level\":" + level.ToString(CultureInfo.InvariantCulture) + ",\"_slots\":[" + string.Join(",", slotJsons) + "]}";
        }

        /// <summary>세이브 섹션 "ranch" 버전 1 의 JSON: 단계의 칸이 없고 동물이 셋이다 (M10d 까지의 빌드가 쓴 글자). 셋보다 적으면 뒤를 빈 기록으로 채운다.</summary>
        public static string LegacyRanchJson(params string[] animalJsons)
        {
            return RanchAnimalsJson(LegacyRanchAnimalCount, animalJsons);
        }

        // {"_animals":[...]} 까지. 준 것이 minimumCount 보다 적으면 뒤를 빈 기록으로 채운다.
        private static string RanchAnimalsJson(int minimumCount, string[] animalJsons)
        {
            int given = animalJsons == null ? 0 : animalJsons.Length;
            int animalCount = Mathf.Max(given, minimumCount);
            var builder = new StringBuilder("{\"_animals\":[");
            for (int i = 0; i < animalCount; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                builder.Append(i < given ? animalJsons[i] : RanchAnimalJson(0, 0, 0));
            }

            builder.Append("]}");
            return builder.ToString();
        }

        /// <summary>세이브 섹션 "fishing" 버전 1 의 JSON: 마지막으로 잡은 날짜와 그날 잡은 수. 잡은 적이 없으면 FishingJson(0, 0) 이다.</summary>
        public static string FishingJson(int day, int count)
        {
            return "{\"_day\":" + day.ToString(CultureInfo.InvariantCulture)
                + ",\"_count\":" + count.ToString(CultureInfo.InvariantCulture) + "}";
        }

        /// <summary>세이브 섹션 "forage" 버전 1 의 자리 하나: 지역, 칸, 마지막으로 주운 날짜 (1 부터).</summary>
        public static string ForageSpotJson(string regionId, int cellX, int cellY, int pickedDay)
        {
            return "{\"_regionId\":\"" + regionId + "\",\"_cellX\":" + cellX.ToString(CultureInfo.InvariantCulture)
                + ",\"_cellY\":" + cellY.ToString(CultureInfo.InvariantCulture)
                + ",\"_pickedDay\":" + pickedDay.ToString(CultureInfo.InvariantCulture) + "}";
        }

        /// <summary>세이브 섹션 "forage" 버전 1 의 JSON. 자리는 ForageSpotJson 으로 만든다. 주운 적이 없으면 ForageJson() 이다.</summary>
        public static string ForageJson(params string[] spotJsons)
        {
            int spotCount = spotJsons == null ? 0 : spotJsons.Length;
            var builder = new StringBuilder("{\"_spots\":[");
            for (int i = 0; i < spotCount; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                builder.Append(spotJsons[i]);
            }

            builder.Append("]}");
            return builder.ToString();
        }

        /// <summary>세이브 섹션 "residents" 버전 1 의 주민 하나. 받은 날이 0 이면 받은 적이 없다.</summary>
        public static string ResidentJson(string id, int points, int lastTalkDay, int lastGiftDay)
        {
            return "{\"_id\":\"" + id + "\",\"_points\":" + points.ToString(CultureInfo.InvariantCulture)
                + ",\"_lastTalkDay\":" + lastTalkDay.ToString(CultureInfo.InvariantCulture)
                + ",\"_lastGiftDay\":" + lastGiftDay.ToString(CultureInfo.InvariantCulture) + "}";
        }

        /// <summary>세이브 섹션 "residents" 버전 1 의 JSON. 주민은 ResidentJson 으로 만든다.</summary>
        public static string ResidentsJson(params string[] residentJsons)
        {
            int residentCount = residentJsons == null ? 0 : residentJsons.Length;
            var builder = new StringBuilder("{\"_residents\":[");
            for (int i = 0; i < residentCount; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                builder.Append(residentJsons[i]);
            }

            builder.Append("]}");
            return builder.ToString();
        }

        /// <summary>
        /// 세이브 섹션 "farm" 의 밭 기록 하나 (버전 1 과 2 가 같다). cropId 가 "" 면 갈린 빈 흙이고, watered 는 0 또는 1 이다.
        /// </summary>
        public static string PlotJson(string regionId, int cellX, int cellY, string cropId, int growthDays, int watered)
        {
            return "{\"_regionId\":\"" + regionId + "\",\"_cellX\":" + cellX.ToString(CultureInfo.InvariantCulture)
                + ",\"_cellY\":" + cellY.ToString(CultureInfo.InvariantCulture)
                + ",\"_cropId\":\"" + cropId + "\",\"_growthDays\":" + growthDays.ToString(CultureInfo.InvariantCulture)
                + ",\"_watered\":" + watered.ToString(CultureInfo.InvariantCulture) + "}";
        }

        /// <summary>
        /// 세이브 섹션 "farm" 의 JSON: 넓히지 않은 밭 (단계 0). 게임이 버전 2 로 쓰는 글자와 같다. 기록은 PlotJson 으로 만든다. 빈 밭은 FarmJson(0) 이다.
        /// </summary>
        public static string FarmJson(int harvestedToday, params string[] plotJsons)
        {
            return FarmLevelJson(0, harvestedToday, plotJsons);
        }

        /// <summary>세이브 섹션 "farm" 버전 2 의 JSON: 밭의 단계가 level 이다 (0 은 넓히지 않은 밭).</summary>
        public static string FarmLevelJson(int level, int harvestedToday, params string[] plotJsons)
        {
            string legacy = LegacyFarmJson(harvestedToday, plotJsons);
            return legacy.Substring(0, legacy.Length - 1) + ",\"_level\":" + level.ToString(CultureInfo.InvariantCulture) + "}";
        }

        /// <summary>세이브 섹션 "farm" 버전 1 의 JSON: 단계의 칸이 없다 (M10d 까지의 빌드가 쓴 글자).</summary>
        public static string LegacyFarmJson(int harvestedToday, params string[] plotJsons)
        {
            int plotCount = plotJsons == null ? 0 : plotJsons.Length;
            var builder = new StringBuilder("{\"_plots\":[");
            for (int i = 0; i < plotCount; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                builder.Append(plotJsons[i]);
            }

            builder.Append("],\"_harvestedToday\":");
            builder.Append(harvestedToday.ToString(CultureInfo.InvariantCulture));
            builder.Append('}');
            return builder.ToString();
        }

        /// <summary>
        /// 세이브 섹션 "work" 버전 1 의 일 하나. 맡은 주민이 없으면 residentId 는 "" 다. 날짜는 1 부터고 없으면 0 이다.
        /// </summary>
        public static string WorkJobJson(string jobId, string residentId, int workedDay, int unpaidDay)
        {
            return "{\"_jobId\":\"" + jobId + "\",\"_residentId\":\"" + residentId
                + "\",\"_workedDay\":" + workedDay.ToString(CultureInfo.InvariantCulture)
                + ",\"_unpaidDay\":" + unpaidDay.ToString(CultureInfo.InvariantCulture) + "}";
        }

        /// <summary>
        /// 일이 셋이던 빌드 (M8b 부터 M11a) 가 쓴 "work" 의 글자를 지금 빌드가 다시 쓴 글자: 일의 목록의 끝에 맡은 주민도 날짜도 없는 공방의 일이 붙는다 (M11b S12).
        /// </summary>
        public static string WorkJsonWithAtelierJob(string threeJobsJson)
        {
            const string jobsEnd = "}],\"_crate\":";
            StringAssert.Contains(jobsEnd, threeJobsJson, "준비: work 섹션의 일의 목록의 끝을 찾지 못했다");
            return threeJobsJson.Replace(jobsEnd, "}," + WorkJobJson(AtelierJobId, string.Empty, 0, 0) + "],\"_crate\":");
        }

        /// <summary>
        /// 세이브 섹션 "work" 버전 1 의 JSON. 일은 WorkJobJson 으로 만들고, 받는 상자의 항목은 SlotJson 으로 만든다 (같은 모양이다).
        /// 일이 없으면 jobJsons 는 null 이나 빈 배열이다.
        /// </summary>
        public static string WorkJson(string[] jobJsons, params string[] crateEntryJsons)
        {
            int jobCount = jobJsons == null ? 0 : jobJsons.Length;
            int entryCount = crateEntryJsons == null ? 0 : crateEntryJsons.Length;
            var builder = new StringBuilder("{\"_jobs\":[");
            for (int i = 0; i < jobCount; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                builder.Append(jobJsons[i]);
            }

            builder.Append("],\"_crate\":[");
            for (int i = 0; i < entryCount; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                builder.Append(crateEntryJsons[i]);
            }

            builder.Append("]}");
            return builder.ToString();
        }

        /// <summary>세이브 섹션 "decor" 버전 1 의 조각 하나.</summary>
        public static string PieceJson(string itemId, int cellX, int cellY)
        {
            return "{\"_itemId\":\"" + itemId + "\",\"_cellX\":" + cellX.ToString(CultureInfo.InvariantCulture)
                + ",\"_cellY\":" + cellY.ToString(CultureInfo.InvariantCulture) + "}";
        }

        /// <summary>
        /// 세이브 섹션 "decor" 버전 1 의 JSON: 집의 단계(0 이면 처음 집, 1 이면 넓힌 집)와 놓은 순서의 조각. 조각은 PieceJson 으로 만든다.
        /// 조각이 없으면 DecorJson(level) 이다.
        /// </summary>
        public static string DecorJson(int homeLevel, params string[] pieceJsons)
        {
            int pieceCount = pieceJsons == null ? 0 : pieceJsons.Length;
            var builder = new StringBuilder("{\"_homeLevel\":");
            builder.Append(homeLevel.ToString(CultureInfo.InvariantCulture));
            builder.Append(",\"_pieces\":[");
            for (int i = 0; i < pieceCount; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                builder.Append(pieceJsons[i]);
            }

            builder.Append("]}");
            return builder.ToString();
        }

        /// <summary>주민 셋(Mochi, Nabi, Kkami)이 전부 일을 맡을 수 있는 호감도(WorkMinLevelPoints)인 "residents" 섹션. 대화와 선물을 받은 날은 없다.</summary>
        public static string FriendlyResidentsJson()
        {
            return ResidentsJson(
                ResidentJson("Mochi", WorkMinLevelPoints, 0, 0),
                ResidentJson("Nabi", WorkMinLevelPoints, 0, 0),
                ResidentJson("Kkami", WorkMinLevelPoints, 0, 0));
        }

        /// <summary>세이브 섹션 "pets" 버전 1 의 종 하나.</summary>
        public static string PetJson(string petId, int tameCount, int friendDay, int bond, int lastFedDay)
        {
            return "{\"_petId\":\"" + petId + "\",\"_tameCount\":" + tameCount.ToString(CultureInfo.InvariantCulture)
                + ",\"_friendDay\":" + friendDay.ToString(CultureInfo.InvariantCulture)
                + ",\"_bond\":" + bond.ToString(CultureInfo.InvariantCulture)
                + ",\"_lastFedDay\":" + lastFedDay.ToString(CultureInfo.InvariantCulture) + "}";
        }

        /// <summary>친구 하나: 진행은 PetTameFeeds, 친해진 날은 1.</summary>
        public static string FriendJson(string petId, int bond, int lastFedDay)
        {
            return PetJson(petId, PetTameFeeds, PetFriendDay, bond, lastFedDay);
        }

        /// <summary>세이브 섹션 "pets" 버전 1 의 JSON. 종은 PetJson 이나 FriendJson 으로 만든다. companionId 가 null 이면 빈 글자로 적는다.</summary>
        public static string PetsJson(string companionId, params string[] pets)
        {
            int petCount = pets == null ? 0 : pets.Length;
            var builder = new StringBuilder("{\"_companionId\":\"");
            builder.Append(companionId ?? string.Empty);
            builder.Append("\",\"_pets\":[");
            for (int i = 0; i < petCount; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                builder.Append(pets[i]);
            }

            builder.Append("]}");
            return builder.ToString();
        }

        /// <summary>세이브 섹션 "festival" 버전 1 의 JSON.</summary>
        public static string FestivalJson(int tickets, int entryDay, int entryScore)
        {
            return "{\"_tickets\":" + tickets.ToString(CultureInfo.InvariantCulture)
                + ",\"_entryDay\":" + entryDay.ToString(CultureInfo.InvariantCulture)
                + ",\"_entryScore\":" + entryScore.ToString(CultureInfo.InvariantCulture) + "}";
        }

        /// <summary>새 항목 하나의 안내 글자: "New: " + 화면의 이름.</summary>
        public static string NewEntryNotice(string displayName)
        {
            return NewEntryPrefix + displayName;
        }

        /// <summary>새 항목 여럿의 안내 글자: "New: " + 먼저 온 것의 이름 + " +" + 나머지의 수.</summary>
        public static string NewEntryNotice(string displayName, int more)
        {
            return NewEntryPrefix + displayName + NewEntryMoreSeparator + more.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>세이브 섹션 "almanac" 버전 1 의 알아낸 선물 하나.</summary>
        public static string AlmanacGiftJson(string residentId, string itemId)
        {
            return "{\"_residentId\":\"" + residentId + "\",\"_itemId\":\"" + itemId + "\"}";
        }

        /// <summary>
        /// 세이브 섹션 "almanac" 버전 1 의 JSON: 얻은 아이템의 id 를 기록한 순서로, 알아낸 선물은 AlmanacGiftJson 으로 만들어 준다.
        /// itemIds 가 null 이면 빈 목록이다.
        /// </summary>
        public static string AlmanacJson(string[] itemIds, params string[] giftJsons)
        {
            int itemCount = itemIds == null ? 0 : itemIds.Length;
            int giftCount = giftJsons == null ? 0 : giftJsons.Length;
            var builder = new StringBuilder("{\"_items\":[");
            for (int i = 0; i < itemCount; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                builder.Append('"');
                builder.Append(itemIds[i]);
                builder.Append('"');
            }

            builder.Append("],\"_gifts\":[");
            for (int i = 0; i < giftCount; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                builder.Append(giftJsons[i]);
            }

            builder.Append("]}");
            return builder.ToString();
        }

        /// <summary>
        /// 버전 1 모양의 "almanac" JSON (AlmanacJson 이 만든 것) 에 받을 자격의 목록을 붙인 버전 2 의 글자. 지금 빌드가 저장한 글자와 견줄 때 쓴다.
        /// trophyIds 가 없으면 빈 목록이 붙는다.
        /// </summary>
        public static string AlmanacJsonWithEarned(string versionOneJson, params string[] trophyIds)
        {
            Assert.IsTrue(versionOneJson.EndsWith("]}", StringComparison.Ordinal), "버전 1 모양의 almanac JSON 이 아니다");
            var builder = new StringBuilder(versionOneJson, 0, versionOneJson.Length - 1, versionOneJson.Length + 32);
            builder.Append(",\"_earned\":[");
            int count = trophyIds == null ? 0 : trophyIds.Length;
            for (int i = 0; i < count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                builder.Append('"');
                builder.Append(trophyIds[i]);
                builder.Append('"');
            }

            builder.Append("]}");
            return builder.ToString();
        }

        /// <summary>
        /// 도감의 물건 분류 여섯(CropsTab ~ FurnitureTab)의 아이템 id 를 칸의 순서대로 글자로 적은 것 (부를 때마다 새 배열).
        /// 에셋과 같은지는 AlmanacWindowTests 가 견준다. 그 밖의 탭은 ArgumentOutOfRangeException.
        /// </summary>
        public static string[] AlmanacTabItemIds(int tab)
        {
            switch (tab)
            {
                case CropsTab:
                    return new[] { "Catnip", "Carrot", "Pumpkin", "Tomato", "Radish", "Cabbage" };
                case FishTab:
                    return new[] { MinnowItemId, CarpItemId, CatfishItemId, TroutItemId, SmeltItemId };
                case ForageTab:
                    return new[]
                    {
                        DandelionItemId, CloverItemId, BerryItemId, AcornItemId, MushroomItemId, PineconeItemId,
                    };
                case RanchTab:
                    return new[] { EggItemId, MilkItemId, CheeseItemId, PickledEggItemId, AgedCheeseItemId };
                case DishesTab:
                    return new[]
                    {
                        FishSkewerItemId, SaladItemId, HotPotItemId, PuddingItemId, CatnipCookieItemId, CarrotCakeItemId,
                        CheeseOmeletItemId, EggSaladItemId,
                    };
                case FurnitureTab:
                    return new[]
                    {
                        ChairItemId, TableItemId, RugItemId, PlantPotItemId,
                        CatnipPillowItemId, FishTankItemId, PumpkinLampItemId, PineTreeItemId,
                    };
                default:
                    throw new ArgumentOutOfRangeException(nameof(tab));
            }
        }

        /// <summary>그 분류(탭)를 다 채우면 받는 기념 가구의 아이템 id. 없는 탭은 ArgumentOutOfRangeException.</summary>
        public static string TrophyItemIdOf(int tab)
        {
            switch (tab)
            {
                case CropsTab:
                    return TrophyCropsItemId;
                case FishTab:
                    return TrophyFishItemId;
                case ForageTab:
                    return TrophyForageItemId;
                case RanchTab:
                    return TrophyRanchItemId;
                case DishesTab:
                    return TrophyDishesItemId;
                case FurnitureTab:
                    return TrophyFurnitureItemId;
                case PetsTab:
                    return TrophyPetsItemId;
                case NeighborsTab:
                    return TrophyResidentsItemId;
                default:
                    throw new ArgumentOutOfRangeException(nameof(tab));
            }
        }

        /// <summary>물건 서른여덟 칸을 전부 아는 "almanac" 섹션 (탭의 순서, 선물 없음).</summary>
        public static string AllAlmanacItemsJson()
        {
            var itemIds = new List<string>();
            for (int tab = 0; tab < AlmanacItemTabCount; tab++)
            {
                itemIds.AddRange(AlmanacTabItemIds(tab));
            }

            return AlmanacJson(itemIds.ToArray());
        }

        /// <summary>
        /// 주민 셋이 좋아하는 선물 스물여섯 쌍의 "almanac" 선물 JSON (부를 때마다 새 배열).
        /// Mochi, Nabi, Kkami 순이고 주민마다 아주 좋아하는 것이 앞, 좋아하는 것이 뒤다 (도감 창의 표시의 순서와 같다).
        /// </summary>
        public static string[] AllFavoriteGiftJsons()
        {
            const string mochi = "Mochi";
            const string nabi = "Nabi";
            const string kkami = "Kkami";
            return new[]
            {
                AlmanacGiftJson(mochi, "Pumpkin"), AlmanacGiftJson(mochi, PuddingItemId),
                AlmanacGiftJson(mochi, "Carrot"), AlmanacGiftJson(mochi, "Tomato"),
                AlmanacGiftJson(mochi, BerryItemId), AlmanacGiftJson(mochi, CarpItemId),
                AlmanacGiftJson(mochi, EggItemId), AlmanacGiftJson(mochi, MilkItemId),
                AlmanacGiftJson(mochi, FishSkewerItemId), AlmanacGiftJson(mochi, CarrotCakeItemId),
                AlmanacGiftJson(nabi, "Catnip"), AlmanacGiftJson(nabi, CatnipCookieItemId),
                AlmanacGiftJson(nabi, "Pumpkin"), AlmanacGiftJson(nabi, "Radish"),
                AlmanacGiftJson(nabi, DandelionItemId), AlmanacGiftJson(nabi, PineconeItemId),
                AlmanacGiftJson(nabi, EggItemId), AlmanacGiftJson(nabi, SaladItemId),
                AlmanacGiftJson(kkami, "Carrot"), AlmanacGiftJson(kkami, HotPotItemId),
                AlmanacGiftJson(kkami, "Catnip"), AlmanacGiftJson(kkami, "Cabbage"),
                AlmanacGiftJson(kkami, MushroomItemId), AlmanacGiftJson(kkami, SmeltItemId),
                AlmanacGiftJson(kkami, MilkItemId), AlmanacGiftJson(kkami, CarrotCakeItemId),
            };
        }

        /// <summary>물건 서른여덟 칸과 좋아하는 선물 스물여섯 쌍을 전부 아는 "almanac" 섹션.</summary>
        public static string FullAlmanacJson()
        {
            var itemIds = new List<string>();
            for (int tab = 0; tab < AlmanacItemTabCount; tab++)
            {
                itemIds.AddRange(AlmanacTabItemIds(tab));
            }

            return AlmanacJson(itemIds.ToArray(), AllFavoriteGiftJsons());
        }

        /// <summary>
        /// 가상 마우스로 화면의 한 점을 클릭한다: 포인터를 옮긴 뒤 누르고, 두 프레임 뒤에 뗀다.
        /// 떼는 이벤트는 다음 프레임에 처리되므로, 부른 쪽은 결과를 조건이나 실제 시간으로 기다린다.
        /// </summary>
        public static IEnumerator ClickAt(Mouse mouse, Vector2 screenPoint)
        {
            yield return WaitForWindowTapGuards();
            yield return ClickAtNow(mouse, screenPoint);
        }

        /// <summary>
        /// ClickAt 과 같지만 막 열린 창의 막(WindowTapGuard)을 기다리지 않는다. 막이 연타를 받아 버리는지 볼 때만 쓴다.
        /// </summary>
        public static IEnumerator ClickAtNow(Mouse mouse, Vector2 screenPoint)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screenPoint });
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screenPoint }.WithButton(MouseButton.Left));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screenPoint });
        }

        /// <summary>
        /// 탭한 프레임에 열린 창들의 막(WindowTapGuard, M10c R1)이 다 걷힐 때까지 기다린다. 사람의 다음 탭이 막 뜬 창보다 늦게 오는 것과 같다.
        /// 가상 포인터로 누르는 도우미(ClickAt, TouchAt)가 누르기 전에 부른다. 열린 창이 없으면 바로 끝난다.
        /// </summary>
        public static IEnumerator WaitForWindowTapGuards()
        {
            yield return WaitUntil(() =>
            {
                WindowTapGuard[] guards = Object.FindObjectsByType<WindowTapGuard>();
                for (int i = 0; i < guards.Length; i++)
                {
                    if (guards[i].isActiveAndEnabled && guards[i].IsGuarding)
                    {
                        return false;
                    }
                }

                return true;
            }, "막 열린 창의 막이 걷힘");
        }

        /// <summary>가상 터치스크린에 손가락 하나(touchId 1)의 상태를 넣는다. 다음 프레임에 처리된다.</summary>
        public static void QueueTouch(Touchscreen touchscreen, TouchPhase phase, Vector2 screenPoint)
        {
            QueueTouch(touchscreen, TouchId, phase, screenPoint);
        }

        /// <summary>손가락을 가려 터치 상태를 넣는다. 여러 손가락이 함께 닿아 있는 경우를 만들 때 쓴다 (touchId 는 1 이상).</summary>
        public static void QueueTouch(Touchscreen touchscreen, int touchId, TouchPhase phase, Vector2 screenPoint)
        {
            InputSystem.QueueStateEvent(
                touchscreen, new TouchState { touchId = touchId, phase = phase, position = screenPoint });
        }

        /// <summary>
        /// 가상 터치스크린으로 화면의 한 점을 탭한다: 손가락을 대고, 두 프레임 뒤에 뗀다.
        /// 떼는 이벤트는 다음 프레임에 처리되므로, 부른 쪽은 결과를 조건이나 실제 시간으로 기다린다.
        /// </summary>
        public static IEnumerator TouchAt(Touchscreen touchscreen, Vector2 screenPoint)
        {
            yield return WaitForWindowTapGuards();
            QueueTouch(touchscreen, TouchPhase.Began, screenPoint);
            yield return null;
            yield return null;
            QueueTouch(touchscreen, TouchPhase.Ended, screenPoint);
        }

        /// <summary>지역의 칸 중심이 지금 메인 카메라에서 찍히는 화면 좌표. 누르기 직전에 구한다 (카메라가 움직이면 달라진다).</summary>
        public static Vector2 ScreenPointOfCell(Region region, Vector2Int cell)
        {
            Camera camera = Camera.main;
            Assert.IsNotNull(camera, "메인 카메라가 없다");
            Vector3 screenPoint = camera.WorldToScreenPoint(region.CellToWorld(cell));
            return new Vector2(screenPoint.x, screenPoint.y);
        }

        /// <summary>Screen Space Overlay 캔버스에 있는 UI 요소의 피벗이 놓인 화면 좌표.</summary>
        public static Vector2 ScreenPointOfUi(Component uiElement)
        {
            return RectTransformUtility.WorldToScreenPoint(null, uiElement.transform.position);
        }

        /// <summary>
        /// 메인 카메라를 RenderTexture 에 그려 PNG 로 남긴다. includeUi 면 찍는 동안만 켜진 루트 캔버스를
        /// 카메라 공간으로 바꾼다 (Screen Space Overlay 는 camera.Render() 에 찍히지 않는다). 크기를 주면 그 화면비로 찍는다.
        /// beforeRender 는 캔버스가 그 크기가 된 뒤, 그리기 직전에 부른다 (그 화면비의 Safe Area 를 넣어 볼 때. 캔버스의 크기가 바뀌면 SafeAreaFitter 가 스스로 다시 맞추므로 먼저 넣으면 지워진다).
        /// </summary>
        public static void Capture(
            string path, bool includeUi, int width = CaptureWidth, int height = CaptureHeight, Action beforeRender = null)
        {
            Camera camera = Camera.main;
            CameraFollow follow = camera.GetComponent<CameraFollow>();
            var renderTexture = new RenderTexture(width, height, 24);
            RenderTexture previousActive = RenderTexture.active;
            var canvases = new List<Canvas>();
            if (includeUi)
            {
                Canvas[] all = Object.FindObjectsByType<Canvas>();
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i].isRootCanvas && all[i].renderMode == RenderMode.ScreenSpaceOverlay)
                    {
                        all[i].renderMode = RenderMode.ScreenSpaceCamera;
                        all[i].worldCamera = camera;
                        all[i].planeDistance = CaptureCanvasDistance;
                        canvases.Add(all[i]);
                    }
                }
            }

            camera.targetTexture = renderTexture;
            follow.SnapToTarget();
            Canvas.ForceUpdateCanvases();
            if (beforeRender != null)
            {
                beforeRender();
                Canvas.ForceUpdateCanvases();
            }

            camera.Render();

            RenderTexture.active = renderTexture;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());

            RenderTexture.active = previousActive;
            camera.targetTexture = null;
            for (int i = 0; i < canvases.Count; i++)
            {
                canvases[i].renderMode = RenderMode.ScreenSpaceOverlay;
                canvases[i].worldCamera = null;
            }

            follow.SnapToTarget();
            Object.Destroy(texture);
            renderTexture.Release();
            Object.Destroy(renderTexture);
        }

        /// <summary>
        /// 카메라 추적이 없는 씬(타이틀)을 찍는다. Capture 와 같게 루트 캔버스를 찍는 동안만 카메라 공간으로 바꿔 한 번 그린다.
        /// </summary>
        public static void CaptureTitle(string path, int width = CaptureWidth, int height = CaptureHeight)
        {
            Camera camera = Camera.main;
            Assert.IsNotNull(camera, "타이틀에 메인 카메라가 없다");

            var renderTexture = new RenderTexture(width, height, 24);
            RenderTexture previousActive = RenderTexture.active;
            var changed = new List<Canvas>();
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>())
            {
                if (canvas.isRootCanvas && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = CaptureCanvasDistance;
                    changed.Add(canvas);
                }
            }

            camera.targetTexture = renderTexture;
            Canvas.ForceUpdateCanvases();
            camera.Render();

            RenderTexture.active = renderTexture;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());

            RenderTexture.active = previousActive;
            camera.targetTexture = null;
            for (int i = 0; i < changed.Count; i++)
            {
                changed[i].renderMode = RenderMode.ScreenSpaceOverlay;
                changed[i].worldCamera = null;
            }

            Object.Destroy(texture);
            renderTexture.Release();
            Object.Destroy(renderTexture);
        }

        /// <summary>설정 창의 언어 버튼의 이름 접두어. 버튼의 글자는 어느 언어에서도 자기 언어의 글자와 글꼴이다 (S5 에서 생긴다).</summary>
        public const string LanguageButtonNamePrefix = "LanguageButton";

        private const string LatinLetterPattern = "[A-Za-z]";
        private const string HangulPattern = "[\uAC00-\uD7A3\u1100-\u11FF\u3130-\u318F]";

        /// <summary>그 라벨에 LocalizeStringEvent 가 묶여 있는가 (글자가 표에서 온다).</summary>
        public static bool IsBound(TMP_Text text)
        {
            return text.GetComponent<UnityEngine.Localization.Components.LocalizeStringEvent>() != null;
        }

        /// <summary>언어 버튼의 라벨인가 (부모의 이름이 LanguageButton 으로 시작한다).</summary>
        public static bool IsLanguageButton(TMP_Text text)
        {
            Transform parent = text.transform.parent;
            return parent != null && parent.name.StartsWith(LanguageButtonNamePrefix, StringComparison.Ordinal);
        }

        /// <summary>영문자를 써도 되는 라벨의 경로 무늬: 키보드 글쇠 표시 (M10d S6b). 호출마다 새 배열.</summary>
        public static string[] LatinAllowedPathPatterns()
        {
            return new[] { "/KeyHint/Label$" };
        }

        /// <summary>켜진 라벨 중 언어 버튼이 아닌 것의 글자에 영문자가 없다. 어긋나면 경로와 글자를 모두 적어 실패한다.</summary>
        public static void AssertNoLatinLetters(string where)
        {
            AssertTexts(where, new Regex(LatinLetterPattern), "영문자가 남은");
        }

        /// <summary>켜진 라벨 중 언어 버튼이 아닌 것의 글자에 한글이 없다.</summary>
        public static void AssertNoHangul(string where)
        {
            AssertTexts(where, new Regex(HangulPattern), "한글이 남은");
        }

        private static void AssertTexts(string where, Regex forbidden, string what)
        {
            var allowed = new List<Regex>();
            foreach (string pattern in LatinAllowedPathPatterns())
            {
                allowed.Add(new Regex(pattern));
            }

            var offenders = new List<string>();
            foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>())
            {
                if (!text.gameObject.activeInHierarchy || IsLanguageButton(text) || !forbidden.IsMatch(text.text))
                {
                    continue;
                }

                string path = PathOf(text.transform);
                if (!allowed.Exists(pattern => pattern.IsMatch(path)))
                {
                    offenders.Add(path + " = '" + text.text + "'");
                }
            }

            Assert.IsEmpty(offenders, where + ": " + what + " 라벨: " + string.Join(", ", offenders));
        }

        // 루트부터의 경로 (UI_Hud/Clock/Label).
        public static string PathOf(Transform transform)
        {
            string path = transform.name;
            for (Transform parent = transform.parent; parent != null; parent = parent.parent)
            {
                path = parent.name + "/" + path;
            }

            return path;
        }
    }
}
