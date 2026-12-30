using System;
using System.Globalization;

namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 화면 문구의 표(GameText)의 키. 키의 글자는 이 파일과 빌더(PlaceholderStrings)에만 둔다.
    /// 상수 이름은 키의 마디를 PascalCase 로 이어 붙인 것이다 (common.close 는 CommonClose).
    /// 아이템·애완동물·주민의 이름, 대사, 도감 탭, 일의 이름은 id·색인이 붙는 무리라 상수 대신 아래 메서드로 만든다.
    /// </summary>
    public static class TextKeys
    {
        public const string CommonYes = "common.yes";
        public const string CommonNo = "common.no";
        public const string CommonClose = "common.close";
        public const string CommonBuy = "common.buy";
        public const string CommonBack = "common.back";
        public const string TitleGame = "title.game";
        public const string TitleContinue = "title.continue";
        public const string TitleStart = "title.start";
        public const string TitleNewGame = "title.newGame";
        public const string TitleConfirmNew = "title.confirmNew";
        public const string FurTitle = "fur.title";
        public const string SleepConfirm = "sleep.confirm";
        public const string ExpandConfirm = "expand.confirm";
        public const string ExpandLater = "expand.later";
        public const string ExpandShort = "expand.short";
        public const string ExpandFarmTitle = "expand.farm.title";
        public const string ExpandFarmOpens = "expand.farm.opens";
        public const string ExpandFarmBonus = "expand.farm.bonus";
        public const string ExpandBagFull = "expand.bagFull";
        public const string ExpandRanchTitle = "expand.ranch.title";
        public const string ExpandRanchOpens = "expand.ranch.opens";
        public const string ExpandRanchKind = "expand.ranch.kind";
        public const string ExpandRanchPair = "expand.ranch.pair";
        public const string ExpandBuild = "expand.build";
        public const string ExpandAtelierBuildTitle = "expand.atelier.buildTitle";
        public const string ExpandAtelierBuildOpens = "expand.atelier.buildOpens";
        public const string ExpandAtelierGift = "expand.atelier.gift";
        public const string ExpandAtelierTitle = "expand.atelier.title";
        public const string ExpandAtelierOpens = "expand.atelier.opens";
        public const string ExpandAtelierByHand = "expand.atelier.byHand";
        public const string SummaryHint = "summary.hint";
        public const string ShopTitle = "shop.title";
        public const string ShopBuyMany = "shop.buyMany";
        public const string ShopBuyOne = "shop.buyOne";
        public const string QuestTitle = "quest.title";
        public const string QuestDeliver = "quest.deliver";
        public const string QuestRestored = "quest.restored";
        public const string QuestCoinsLast = "quest.coinsLast";
        public const string KitchenTitle = "kitchen.title";
        public const string KitchenCook = "kitchen.cook";
        public const string KitchenEat = "kitchen.eat";
        public const string WorkTitle = "work.title";
        public const string WorkTake = "work.take";
        public const string WorkFill = "work.fill";
        public const string WorkMaxPay = "work.maxPay";
        public const string AlmanacTitle = "almanac.title";
        public const string FestivalEnter = "festival.enter";
        public const string FestivalFooter = "festival.footer";
        public const string FestivalRank1 = "festival.rank.1";
        public const string FestivalRank2 = "festival.rank.2";
        public const string FestivalRank3 = "festival.rank.3";
        public const string FestivalRank4 = "festival.rank.4";
        public const string AlmanacClaim = "almanac.claim";
        public const string AlmanacClaimed = "almanac.claimed";
        public const string AlmanacUnknown = "almanac.unknown";
        public const string WorkStatusDayOff = "work.status.DayOff";
        public const string WorkStatusWorked = "work.status.Worked";
        public const string WorkStatusUnpaid = "work.status.Unpaid";
        public const string WorkStatusNoBarn = "work.status.NoBarn";
        public const string WorkStatusBoxFull = "work.status.BoxFull";
        public const string WorkStatusNoAtelier = "work.status.NoAtelier";
        public const string WorkStatusNoRancher = "work.status.NoRancher";
        public const string WorkStatusNoIngredients = "work.status.NoIngredients";
        public const string WorkStatusNoOneFree = "work.status.NoOneFree";
        public const string FurnitureShopTitle = "furniture.shopTitle";
        public const string FurnitureCraftTitle = "furniture.craftTitle";
        public const string FurnitureMake = "furniture.make";
        public const string FestivalYou = "festival.you";
        public const string FestivalHintPick = "festival.hint.pick";
        public const string FestivalHintEmpty = "festival.hint.empty";
        public const string AlmanacHearts = "almanac.hearts";
        public const string AlmanacFriendship = "almanac.friendship";
        public const string NoticeBagFull = "notice.bagFull";
        public const string NoticeNothingToShip = "notice.nothingToShip";
        public const string NoticeShipPick = "notice.shipPick";
        public const string NoticeSeedPick = "notice.seedPick";
        public const string NoticeOutOfSeason = "notice.outOfSeason";
        public const string NoticeFishCaught = "notice.fishCaught";
        public const string NoticeFishEscaped = "notice.fishEscaped";
        public const string NoticeDelivered = "notice.delivered";
        public const string NoticeNothingToDeliver = "notice.nothingToDeliver";
        public const string NoticeCoinsLast = "notice.coinsLast";
        public const string NoticeQuestCompleted = "notice.questCompleted";
        public const string NoticeCooked = "notice.cooked";
        public const string NoticeEaten = "notice.eaten";
        public const string NoticeAlreadyFed = "notice.alreadyFed";
        public const string NoticeEatConfirm = "notice.eatConfirm";
        public const string NoticeWorkerHired = "notice.workerHired";
        public const string NoticeCantPlace = "notice.cantPlace";
        public const string NoticeBought = "notice.bought";
        public const string NoticeCrafted = "notice.crafted";
        public const string NoticeExpandConfirm = "notice.expandConfirm";
        public const string NoticeHomeExpanded = "notice.homeExpanded";
        public const string NoticeFarmExpanded = "notice.farmExpanded";
        public const string NoticeRanchExpanded = "notice.ranchExpanded";
        public const string NoticeAtelierBuilt = "notice.atelierBuilt";
        public const string NoticeAtelierHire = "notice.atelierHire";
        public const string NoticeAtelierExpanded = "notice.atelierExpanded";
        public const string NoticeAtelierUses = "notice.atelierUses";
        public const string NoticeAtelierBusyTomorrow = "notice.atelierBusy.tomorrow";
        public const string NoticeAtelierBusyNights = "notice.atelierBusy.nights";

        // 안내의 늦은 힌트 (M10f S4).
        public const string NoticeGuideWalk = "notice.guide.walk";
        public const string NoticeGuideAway = "notice.guide.away";
        public const string NoticeGuideHarvest = "notice.guide.harvest";
        public const string NoticeGuidePlant = "notice.guide.plant";
        public const string NoticeGuideWater = "notice.guide.water";
        public const string NoticeGuideBox = "notice.guide.box";
        public const string NoticeGuideSleep = "notice.guide.sleep";
        public const string NoticeGuideShop = "notice.guide.shop";
        public const string NoticeGuideNeighbor = "notice.guide.neighbor";
        public const string NoticeGuideGift = "notice.guide.gift";
        public const string NoticeGuideBoard = "notice.guide.board";
        public const string NoticeGuideCrop = "notice.guide.crop";
        public const string NoticeGuideForage = "notice.guide.forage";
        public const string NoticeGuideFish = "notice.guide.fish";
        public const string NoticeGuidePlace = "notice.guide.place";
        public const string NoticeGuidePickFurniture = "notice.guide.pickFurniture";

        public const string NoticePetHungry = "notice.pet.hungry";
        public const string NoticePetBefriended = "notice.pet.befriended";
        public const string NoticePetBefriendedHome = "notice.pet.befriendedHome";
        public const string NoticePetAlreadyFed = "notice.pet.alreadyFed";
        public const string NoticePetNotFood = "notice.pet.notFood";
        public const string NoticePetSulking = "notice.pet.sulking";
        public const string NoticePetFollows = "notice.pet.follows";
        public const string NoticePetStays = "notice.pet.stays";
        public const string NoticeKeepsake = "notice.keepsake";
        public const string NoticeFestivalOver = "notice.festival.over";
        public const string NoticeFestivalNoTickets = "notice.festival.noTickets";
        public const string NoticeShipped = "notice.shipped";
        public const string NoticeShipConfirm = "notice.shipConfirm";
        public const string NoticeShippedKept = "notice.shippedKept";
        public const string NoticeShipKept = "notice.shipKept";
        public const string NoticeShipQuest = "notice.shipQuest";
        public const string NoticeCrateTaken = "notice.crateTaken";
        public const string NoticePetLiked = "notice.pet.liked";
        public const string NoticePetFed = "notice.pet.fed";
        public const string NoticePetHearts = "notice.pet.hearts";
        public const string NoticeNewEntry = "notice.newEntry";
        public const string NoticeNewEntryMore = "notice.newEntryMore";
        public const string NoticeFestivalNext = "notice.festival.next";
        public const string NoticeFestivalOpensAt = "notice.festival.opensAt";
        public const string NoticeFestivalEve = "notice.festival.eve";
        public const string SeasonSpring = "season.Spring";
        public const string SeasonSummer = "season.Summer";
        public const string SeasonAutumn = "season.Autumn";
        public const string SeasonWinter = "season.Winter";
        public const string ClockDate = "clock.date";
        public const string ClockHud = "clock.hud";
        public const string SummaryTitle = "summary.title";
        public const string SummaryAwayTitle = "summary.awayTitle";
        public const string SummarySlept = "summary.slept";
        public const string SummaryForced = "summary.forced";
        public const string SummaryAwayOne = "summary.awayOne";
        public const string SummaryAwayDays = "summary.awayDays";
        public const string SummarySeasonCome = "summary.seasonCome";
        public const string SummaryRest = "summary.rest";
        public const string SummaryLine = "summary.line";
        public const string SummaryLineHarvested = "summary.line.harvested";
        public const string SummaryLineGrew = "summary.line.grew";
        public const string SummaryLineOutOfSeason = "summary.line.outOfSeason";
        public const string SummaryLineQuestCompleted = "summary.line.questCompleted";
        public const string SummaryLineCollected = "summary.line.collected";
        public const string SummaryLineBrought = "summary.line.brought";
        public const string SummaryLineWages = "summary.line.wages";
        public const string SummaryLineSkipped = "summary.line.skipped";
        public const string SummaryLineCaught = "summary.line.caught";
        public const string SummaryLineShipped = "summary.line.shipped";
        public const string SummaryLineForaged = "summary.line.foraged";
        public const string SummaryLineGift = "summary.line.gift";

        // 글자는 "공방에서 기다리는 것" 이다 (S18). 키의 글자는 처음의 "다 됨" 그대로 둔다 (표의 키를 지우고 다시 만들지 않는다).
        public const string SummaryLineAtelierWaiting = "summary.line.atelierReady";
        public const string DialogueFriendship = "dialogue.friendship";
        public const string DialogueGive = "dialogue.give";
        public const string WorkHint = "work.hint";
        public const string WorkCrate = "work.crate";
        public const string FestivalCount = "festival.count";
        public const string FestivalTitleSpring = "festival.title.Spring";
        public const string FestivalTitleSummer = "festival.title.Summer";
        public const string FestivalTitleAutumn = "festival.title.Autumn";
        public const string FestivalTitleWinter = "festival.title.Winter";
        public const string SettingsTitle = "settings.title";
        public const string SettingsLanguage = "settings.language";
        public const string SettingsHand = "settings.hand";
        public const string SettingsHandRight = "settings.hand.right";
        public const string SettingsHandLeft = "settings.hand.left";
        public const string SettingsMusic = "settings.music";
        public const string SettingsSfx = "settings.sfx";
        public const string SettingsVibration = "settings.vibration";
        public const string SettingsGuide = "settings.guide";
        public const string SettingsToTitle = "settings.toTitle";
        public const string SettingsToTitleConfirm = "settings.toTitleConfirm";
        public const string LanguageName = "language.name";
        public const string MapTitle = "map.title";
        public const string MapHere = "map.here";
        public const string MapLocked = "map.locked";
        public const string KeyAct = "key.act";
        public const string KeyBag = "key.bag";
        public const string KeyMap = "key.map";
        public const string RegionVillage = "region.Village";
        public const string RegionFarm = "region.Farm";
        public const string RegionHome = "region.Home";
        public const string RegionRanch = "region.Ranch";

        // 안내의 목표 (M10f). {0} 은 "1/4" 처럼 이미 만든 수다. 줍기, 낚기, 사기만 {0} 이 아이템의 이름이고 {1} 이 수다.
        public const string GuideGoalHarvest = "guide.goal.harvest";
        public const string GuideGoalPlant = "guide.goal.plant";
        public const string GuideGoalWater = "guide.goal.water";
        public const string GuideGoalShip = "guide.goal.ship";
        public const string GuideGoalSleep = "guide.goal.sleep";
        public const string GuideGoalBuySeeds = "guide.goal.buySeeds";
        public const string GuideGoalGreet = "guide.goal.greet";
        public const string GuideGoalGift = "guide.goal.gift";
        public const string GuideGoalFurnish = "guide.goal.furnish";
        public const string GuideGoalSeeBoard = "guide.goal.seeBoard";
        public const string GuideGoalDeliver = "guide.goal.deliver";
        public const string GuideGoalPickCrops = "guide.goal.pickCrops";
        public const string GuideGoalForage = "guide.goal.forage";
        public const string GuideGoalFish = "guide.goal.fish";
        public const string GuideGoalVisitRanch = "guide.goal.visitRanch";
        public const string GuideGoalTendAnimal = "guide.goal.tendAnimal";
        public const string GuideGoalMakeRoom = "guide.goal.makeRoom";
        public const string GuideGoalFindGoods = "guide.goal.findGoods";
        public const string GuideGoalFarewell = "guide.goal.farewell";

        // 목표 판의 꼬리: 의뢰에서 끝난 줄의 수. {0} 은 "1/5" 다.
        public const string GuideQuest = "guide.quest";

        private const string ItemNamePrefix = "name.item.";
        private const string PetNamePrefix = "name.pet.";
        private const string AnimalNamePrefix = "name.animal.";
        private const string AtelierNeedsPrefix = "notice.atelierNeeds.";
        private const string GuideLinePrefix = "notice.line.";
        private const string CatNamePrefix = "name.cat.";
        private const string FurNamePrefix = "name.fur.";
        private const string AlmanacTabPrefix = "almanac.tab.";
        private const string WorkJobPrefix = "work.job.";
        private const string DialoguePrefix = "dialogue.";
        private const string GiftInfix = ".gift.";

        /// <summary>계절의 이름 키. 할당이 없다.</summary>
        public static string SeasonName(Season season)
        {
            switch (season)
            {
                case Season.Spring:
                    return SeasonSpring;
                case Season.Summer:
                    return SeasonSummer;
                case Season.Autumn:
                    return SeasonAutumn;
                case Season.Winter:
                    return SeasonWinter;
                default:
                    throw new ArgumentOutOfRangeException(nameof(season), season, "알 수 없는 계절이다");
            }
        }

        /// <summary>그 계절의 축제 이름 키. 할당이 없다.</summary>
        public static string FestivalTitle(Season season)
        {
            switch (season)
            {
                case Season.Spring:
                    return FestivalTitleSpring;
                case Season.Summer:
                    return FestivalTitleSummer;
                case Season.Autumn:
                    return FestivalTitleAutumn;
                case Season.Winter:
                    return FestivalTitleWinter;
                default:
                    throw new ArgumentOutOfRangeException(nameof(season), season, "알 수 없는 계절이다");
            }
        }

        /// <summary>일꾼의 상태 글자 키. None 은 보이는 글자가 없어 null 이다. 할당이 없다.</summary>
        public static string WorkStatusText(WorkStatus status)
        {
            switch (status)
            {
                case WorkStatus.None:
                    return null;
                case WorkStatus.DayOff:
                    return WorkStatusDayOff;
                case WorkStatus.Worked:
                    return WorkStatusWorked;
                case WorkStatus.Unpaid:
                    return WorkStatusUnpaid;
                case WorkStatus.NoBarn:
                    return WorkStatusNoBarn;
                case WorkStatus.BoxFull:
                    return WorkStatusBoxFull;
                case WorkStatus.NoAtelier:
                    return WorkStatusNoAtelier;
                case WorkStatus.NoRancher:
                    return WorkStatusNoRancher;
                case WorkStatus.NoIngredients:
                    return WorkStatusNoIngredients;
                case WorkStatus.NoOneFree:
                    return WorkStatusNoOneFree;
                default:
                    throw new ArgumentOutOfRangeException(nameof(status), status, "알 수 없는 일꾼의 상태다");
            }
        }

        /// <summary>안내의 목표의 글자 키. None 은 보이는 글자가 없어 null 이다. 할당이 없다.</summary>
        public static string GuideGoal(GuideGoalKind goal)
        {
            switch (goal)
            {
                case GuideGoalKind.None:
                    return null;
                case GuideGoalKind.Harvest:
                    return GuideGoalHarvest;
                case GuideGoalKind.Plant:
                case GuideGoalKind.PlantSeeds:
                    return GuideGoalPlant;
                case GuideGoalKind.Water:
                case GuideGoalKind.WaterAgain:
                case GuideGoalKind.WaterCrops:
                    return GuideGoalWater;
                case GuideGoalKind.Ship:
                case GuideGoalKind.SellGoods:
                    return GuideGoalShip;
                case GuideGoalKind.Sleep:
                case GuideGoalKind.Rest:
                    return GuideGoalSleep;
                case GuideGoalKind.BuySeeds:
                case GuideGoalKind.BuyMore:
                    return GuideGoalBuySeeds;
                case GuideGoalKind.Greet:
                    return GuideGoalGreet;
                case GuideGoalKind.Gift:
                    return GuideGoalGift;
                case GuideGoalKind.Furnish:
                    return GuideGoalFurnish;
                case GuideGoalKind.SeeBoard:
                    return GuideGoalSeeBoard;
                case GuideGoalKind.Deliver:
                    return GuideGoalDeliver;
                case GuideGoalKind.PickCrops:
                    return GuideGoalPickCrops;
                case GuideGoalKind.Forage:
                    return GuideGoalForage;
                case GuideGoalKind.Fish:
                    return GuideGoalFish;
                case GuideGoalKind.VisitRanch:
                    return GuideGoalVisitRanch;
                case GuideGoalKind.TendAnimal:
                    return GuideGoalTendAnimal;
                case GuideGoalKind.MakeRoom:
                    return GuideGoalMakeRoom;
                case GuideGoalKind.FindGoods:
                    return GuideGoalFindGoods;
                case GuideGoalKind.Farewell:
                    return GuideGoalFarewell;
                default:
                    throw new ArgumentOutOfRangeException(nameof(goal), goal, "알 수 없는 안내의 목표다");
            }
        }

        /// <summary>아이템 이름의 키 (name.item.&lt;id&gt;). 문자열을 만들므로 이벤트 때만 부른다.</summary>
        public static string ItemName(string itemId)
        {
            return ItemNamePrefix + RequireId(itemId);
        }

        /// <summary>목장의 동물의 종의 이름의 키 (name.animal.&lt;id&gt;).</summary>
        public static string AnimalName(string animalId)
        {
            return AnimalNamePrefix + RequireId(animalId);
        }

        /// <summary>공방의 설비에 넣을 재료가 가방에 없을 때의 안내의 키 (notice.atelierNeeds.&lt;설비 id&gt;). 문자열을 만들므로 이벤트 때만 부른다.</summary>
        public static string AtelierNeeds(string stationId)
        {
            return AtelierNeedsPrefix + RequireId(stationId);
        }

        /// <summary>첫 만남의 한 줄의 키 (notice.line.&lt;줄 id&gt;). 문자열을 만들므로 띄울 때만 부른다.</summary>
        public static string GuideLine(string lineId)
        {
            return GuideLinePrefix + RequireId(lineId);
        }

        /// <summary>애완동물 이름의 키 (name.pet.&lt;id&gt;).</summary>
        public static string PetName(string petId)
        {
            return PetNamePrefix + RequireId(petId);
        }

        /// <summary>주민 이름의 키 (name.cat.&lt;id&gt;). 일꾼과 경쟁자도 같은 주민이다.</summary>
        public static string CatName(string residentId)
        {
            return CatNamePrefix + RequireId(residentId);
        }

        /// <summary>주인공의 털 이름 키 (새 게임의 털 고르기). furId 는 털 후보의 id 다.</summary>
        public static string FurName(string furId)
        {
            return FurNamePrefix + RequireId(furId);
        }

        /// <summary>도감 탭의 키. categoryIndex 는 도감 설정의 분류 순서다.</summary>
        public static string AlmanacTab(int categoryIndex)
        {
            if (categoryIndex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(categoryIndex), categoryIndex, "분류의 색인이 음수다");
            }

            return AlmanacTabPrefix + categoryIndex.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>일의 이름 키 (work.job.&lt;WorkJob 이름&gt;).</summary>
        public static string WorkJob(string jobId)
        {
            return WorkJobPrefix + RequireId(jobId);
        }

        /// <summary>주민의 보통 대사 키 (dialogue.&lt;id&gt;.&lt;색인&gt;). 색인은 주민 정의의 대사 목록 색인이다.</summary>
        public static string Dialogue(string residentId, int lineIndex)
        {
            return DialoguePrefix + RequireId(residentId) + "." + RequireIndex(lineIndex);
        }

        /// <summary>주민의 선물 대사 키 (dialogue.&lt;id&gt;.gift.&lt;취향 색인&gt;).</summary>
        public static string GiftLine(string residentId, int tasteIndex)
        {
            return DialoguePrefix + RequireId(residentId) + GiftInfix + RequireIndex(tasteIndex);
        }

        private static string RequireId(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("id 가 비어 있다", nameof(id));
            }

            return id;
        }

        private static string RequireIndex(int index)
        {
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "색인이 음수다");
            }

            return index.ToString(CultureInfo.InvariantCulture);
        }
    }
}
