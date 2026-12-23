using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 안내를 따라 지내 보는 작은 마을 (M10f 고침 3). 씬 없이 밭, 가방의 칸, 상자, 게시판, 가게, 세 지역만 있고, 값과 철과 날씨와 난 것은 모두 진짜 에셋에서 읽는다.
    /// 사실은 GuideController.ReadFacts 와 같은 뜻으로 채운다. 게시판과 상자는 진짜처럼 가진 것을 전부 가져간다.
    /// </summary>
    internal sealed class GuideVillageSim
    {
        /// <summary>하루가 끝나지 않는다고 볼 걸음의 수.</summary>
        private const int MaxStepsADay = 400;

        private const string DataFolder = PlaceholderWorldBuilder.DataFolder;
        private const int Village = 0;
        private const int Farm = 1;
        private const int Home = 2;
        private const int RegionCount = 3;
        private const int NoRegion = -1;
        private const int DayStart = 360;
        private const int DayMinutes = 1080;

        private static readonly string[] s_regionIds = { PlaceholderRegions.VillageId, PlaceholderRegions.FarmId };
        private static readonly string[] s_regionNames = { "마을", "농장", "집" };

        private readonly ItemCatalog _catalog = Load<ItemCatalog>("SO_ItemCatalog_Main");
        private readonly SeasonSettings _seasons = Load<SeasonSettings>("SO_SeasonSettings_Main");
        private readonly WildSettings _wild = Load<WildSettings>("SO_WildSettings_Main");
        private readonly QuestDefinition _quest = Load<QuestDefinition>("SO_Quest_Barn");
        private readonly WorldDefinition _world = Load<WorldDefinition>("SO_World_Main");
        private readonly NewGameSettings _newGame = Load<NewGameSettings>("SO_NewGameSettings_Main");
        private readonly GuideSettings _settings = Load<GuideSettings>("SO_GuideSettings_Main");

        private readonly GuideRules _rules;
        private readonly GuideLedger _ledger = new GuideLedger();
        private readonly GuideFacts _facts;
        private readonly Inventory _bag;
        private readonly List<Plot> _plots = new List<Plot>();
        private readonly int[] _delivered;
        private readonly bool[] _isPicked;
        private readonly int[] _soil = new int[RegionCount];
        private readonly int[] _freeSoil = new int[RegionCount];
        private readonly bool[] _isInUse = new bool[RegionCount];
        private readonly StringBuilder _log = new StringBuilder();
        private readonly Random _random;
        private int _here = Farm;
        private int _errandDay;
        private int _box;
        private int _paid;
        private bool _isBoxFilled;
        private bool _hasShipped;
        private bool _hasOpenedShop;
        private bool _hasOpenedBoard;
        private bool _hasGreeted;

        /// <summary>새 게임의 첫 순간이다: 남은 캣닙, 처음 주는 것들, 재화 0.</summary>
        public GuideVillageSim(int seed)
        {
            _random = new Random(seed);
            var goals = new GuideGoal[_settings.GoalCount];
            for (int i = 0; i < goals.Length; i++)
            {
                goals[i] = _settings.GetGoal(i);
            }

            _rules = new GuideRules(goals, _settings.SavingDays, _settings.SpareSeeds);
            _ledger.SetOn(true);
            _facts = new GuideFacts(_quest.EntryCount);
            _delivered = new int[_quest.EntryCount];
            _isPicked = new bool[_wild.ForageSpotCount];
            _bag = new Inventory(Load<GameSettings>("SO_GameSettings_Main").BagSlotCount);
            for (int i = 0; i < _catalog.ItemCount; i++)
            {
                ItemDefinition item = _catalog.GetItem(i);
                if (item.StartingCount > 0)
                {
                    Add(item, item.StartingCount);
                }
            }

            for (int i = 0; i < s_regionIds.Length; i++)
            {
                _world.TryGetRegion(s_regionIds[i], out RegionDefinition region);
                _soil[i] = region.GetSoilCellCount(RegionDefinition.BaseSoilLevel);
            }

            for (int i = 0; i < _newGame.CropCellCount; i++)
            {
                _plots.Add(new Plot { Region = Farm, Crop = _newGame.Crop, Grown = _newGame.Crop.DaysToGrow, IsLeftover = true });
            }
        }

        /// <summary>날짜. 재화를 바꾸어 시작하려면 Play 를 부르기 전에 고친다.</summary>
        public int Day { get; set; } = GameClock.FirstDay;

        /// <summary>가진 재화.</summary>
        public int Coins { get; set; }

        /// <summary>첫 작물의 id. 비었으면 가방의 앞 칸부터 심는다.</summary>
        public string FirstSeedId { get; set; } = string.Empty;

        /// <summary>걸음마다 시키지 않은 일을 할 확률.</summary>
        public double Whim { get; set; }

        /// <summary>시킨 만큼 사지 않을 확률.</summary>
        public double Sloppiness { get; set; }

        /// <summary>통째로 자 버리는 날의 확률 (셋째 날부터).</summary>
        public double Laziness { get; set; }

        /// <summary>지역을 건넌 횟수.</summary>
        public int Crossings { get; private set; }

        /// <summary>시킨 것이 그 자리에서 되지 않은 횟수 (가방이 찼다, 낼 것이 없다).</summary>
        public int Refusals { get; private set; }

        /// <summary>안내를 따라 재화를 낸 뒤에 남은 의뢰 작물의 씨앗 값이 모자랐던 날. 없으면 0.</summary>
        public int PaidTooEarlyDay { get; private set; }

        /// <summary>상자에 들어간 의뢰의 들의 것 (피라미, 클로버) 의 수. 시킨 일로 넣은 것만 센다.</summary>
        public int QuestGoodsSold { get; private set; }

        /// <summary>날마다의 기록.</summary>
        public string Log => _log.ToString();

        private Season Now => _seasons.GetSeason(Day);

        private bool IsRaining => _seasons.GetWeather(Day) == Weather.Rain;

        private bool IsDone
        {
            get
            {
                bool isDone = _paid >= _quest.Coins;
                for (int i = 0; i < _delivered.Length; i++)
                {
                    isDone &= _delivered[i] >= _quest.GetCount(i);
                }

                return isDone;
            }
        }

        /// <summary>첫날의 거두기를 마치고 그 씨앗들을 심은 채로 시작한다.</summary>
        public GuideVillageSim PlantOnDayOne(string firstSeedId, int firstCount, string secondSeedId, int secondCount)
        {
            _plots.Clear();
            Add(_newGame.Crop.Produce, _newGame.CropCellCount);
            for (int i = 0; i < firstCount + secondCount; i++)
            {
                Plant(Find(i < firstCount ? firstSeedId : secondSeedId));
            }

            return this;
        }

        /// <summary>가방에 넣는다. 자리가 없으면 넣지 않는다.</summary>
        public void Give(string itemId, int count)
        {
            Add(Find(itemId), count);
        }

        /// <summary>도구만 남기고 가방과 밭을 비운다. 첫날의 목표는 끝난 것으로 친다.</summary>
        public void LoseEverything(int coins)
        {
            SkipFirstDays();
            Coins = coins;
            for (int i = 0; i < _bag.SlotCount; i++)
            {
                if (_bag.GetCount(i) > 0 && ItemAt(i).Kind != ItemKind.FishingRod)
                {
                    _bag.TryRemoveAt(i, _bag.GetCount(i));
                }
            }
        }

        /// <summary>처음 며칠을 이미 지낸 사람이다: 남은 작물이 없고 상자와 가게와 게시판을 안다.</summary>
        public void SkipFirstDays()
        {
            _plots.Clear();
            _rules.SettleOpening(_ledger);
            _hasShipped = true;
            _hasOpenedShop = true;
            _hasOpenedBoard = true;
            _hasGreeted = true;
        }

        /// <summary>서로 다른 가구로 가방을 채워 빈 칸을 emptySlots 개만 남긴다.</summary>
        public void FillWithFurniture(int emptySlots)
        {
            int free = 0;
            for (int i = 0; i < _bag.SlotCount; i++)
            {
                free += _bag.GetCount(i) == 0 ? 1 : 0;
            }

            for (int i = 0; i < _catalog.ItemCount && free > emptySlots; i++)
            {
                if (_catalog.GetItem(i).Kind == ItemKind.Furniture && Add(_catalog.GetItem(i), 1))
                {
                    free--;
                }
            }
        }

        /// <summary>지금 시키는 일. 아무것도 바꾸지 않는다 (장부의 이룬 목표만 적는다).</summary>
        public GuidePick Pick()
        {
            ReadFacts();
            _rules.Settle(_facts, _ledger);
            return _rules.Pick(_facts, _ledger);
        }

        /// <summary>축사를 고친 날. lastDay 까지 못 고치면 lastDay + 1 이다.</summary>
        public int Play(int lastDay)
        {
            for (; Day <= lastDay; Sleep())
            {
                _log.Append('\n').Append(Day).Append("일 재화 ").Append(Coins).Append(" 냄 ").Append(string.Join("/", _delivered)).Append('/').Append(_paid).Append(':');
                if (Day > GameClock.FirstDay + 1 && _random.NextDouble() < Laziness)
                {
                    _log.Append(" [통째로 잠]");
                    continue;
                }

                PlayDay();
                if (IsDone)
                {
                    return Day;
                }
            }

            return lastDay + 1;
        }

        private void PlayDay()
        {
            GuidePick last = GuidePick.None;
            for (int step = 0; step < MaxStepsADay && !IsDone; step++)
            {
                if (_random.NextDouble() < Whim)
                {
                    DoWhim();
                    continue;
                }

                GuidePick pick = Pick();
                if (!pick.IsSameGoal(last))
                {
                    _log.Append(' ').Append(pick.Goal).Append(pick.Entry >= 0 ? pick.Entry.ToString() : string.Empty).Append('(').Append(pick.Total).Append(')');
                    last = pick;
                }

                if (pick.Goal == GuideGoalKind.None || pick.Goal == GuideGoalKind.Farewell || pick.Target == GuideTarget.Bed)
                {
                    return;
                }

                int region = FindRegion(pick);
                if (region == NoRegion)
                {
                    throw new InvalidOperationException("가리킬 곳이 없다: " + pick.Goal + " → " + pick.Target + Log);
                }

                if (region != _here)
                {
                    Go(region);
                    Crossings++;
                }
                else if (!Do(pick))
                {
                    Refusals++;
                    _log.Append(" [안 됨]");
                }
            }

            if (!IsDone)
            {
                throw new InvalidOperationException("하루가 끝나지 않는다" + Log);
            }
        }

        // ------------------------------------------------------------------ 하는 일

        private bool Do(GuidePick pick)
        {
            switch (pick.Target)
            {
                case GuideTarget.LeftoverCrop:
                    return Harvest(_plots.Find(plot => plot.IsLeftover));
                case GuideTarget.RipeCrop:
                    return Harvest(_plots.Find(plot => plot.Region == _here && plot.IsRipe && CanHarvest(plot)));
                case GuideTarget.ShippingBox:
                    for (int i = 0; i < _quest.EntryCount; i++)
                    {
                        QuestGoodsSold += SeedOf(i) == null && Remaining(i) > 0 ? _bag.CountOf(_quest.GetItem(i).Id) : 0;
                    }

                    return ShipProduce() || ShipOneStack();
                case GuideTarget.FreeSoil:
                    return PlantSomething();
                case GuideTarget.DryCrop:
                    _plots.Find(plot => plot.Region == _here && plot.IsDry).IsWatered = true;
                    return true;
                case GuideTarget.Board:
                    _hasOpenedBoard = true;
                    return Deliver() || pick.Goal == GuideGoalKind.SeeBoard;
                case GuideTarget.SeedShop:
                    ItemDefinition seed = pick.Entry == GuidePick.NoIndex ? _catalog.FindCheapestSeedSoldIn(Now) : SeedOf(pick.Entry);
                    return Buy(seed, _random.NextDouble() < Sloppiness ? 1 + _random.Next(pick.Total) : pick.Total);
                case GuideTarget.Neighbor:
                    _hasGreeted = true;
                    return true;
                case GuideTarget.ForageSpot:
                    return Forage(FindSpot(_quest.GetItem(pick.Entry)));
                case GuideTarget.FishingWater:
                    return Fish();
                case GuideTarget.Goods:
                    int spot = FindSpot(null);
                    return spot >= 0 ? Forage(spot) : Fish();
                default:
                    throw new InvalidOperationException("흉내 내지 않은 일이다: " + pick.Goal + " → " + pick.Target);
            }
        }

        // 시키지 않은 일 하나.
        private void DoWhim()
        {
            switch (_random.Next(8))
            {
                case 0:
                    Harvest(_plots.Find(plot => plot.Region == _here && plot.IsRipe));
                    _log.Append(" [거둠]");
                    break;
                case 1:
                    PlantSomething();
                    _log.Append(" [심음]");
                    break;
                case 2:
                    Forage(FindSpot(null));
                    _log.Append(" [주움]");
                    break;
                case 3:
                    _ = _here == Home || Fish();
                    _log.Append(" [낚음]");
                    break;
                case 4:
                    _ = _here != Farm || ShipProduce();
                    _log.Append(" [상자에 다 넣음]");
                    break;
                case 5:
                    ItemDefinition seed = _catalog.FindCheapestSeedSoldIn(Now);
                    _ = _here != Village || Buy(seed, 1 + _random.Next(6));
                    _log.Append(" [씨앗 삼]");
                    break;
                case 6:
                    Go(_here == Farm ? Village : Farm);
                    break;
                case 7:
                    // 재화를 딴 데 쓴다.
                    Coins -= _random.Next(4) == 0 ? _random.Next(Coins + 1) : 0;
                    _log.Append(" [딴 데 씀]");
                    break;
            }
        }

        private bool Harvest(Plot plot)
        {
            if (plot == null || !Add(plot.Crop.Produce, plot.Crop.HarvestCount))
            {
                return false;
            }

            _plots.Remove(plot);
            return true;
        }

        // 든 씨앗을 이어 심는다: 정한 첫 씨앗, 없으면 가방의 앞 칸부터.
        private bool PlantSomething()
        {
            ItemDefinition seed = null;
            for (int i = 0; i < _bag.SlotCount; i++)
            {
                ItemDefinition item = _bag.GetCount(i) > 0 ? ItemAt(i) : null;
                if (item != null && item.Kind == ItemKind.Seed && item.Crop.CanGrowIn(Now) && (seed == null || item.Id == FirstSeedId))
                {
                    seed = item;
                }
            }

            return seed != null && _here != Home && CountFree(_here) > 0 && Plant(seed);
        }

        private bool Plant(ItemDefinition seed)
        {
            Take(seed.Id, 1);
            _plots.Add(new Plot { Region = _here, Crop = seed.Crop, IsWatered = IsRaining });
            return true;
        }

        // 상자는 가방의 수확물을 전부 가져간다.
        private bool ShipProduce()
        {
            bool isAny = false;
            for (int i = 0; i < _bag.SlotCount; i++)
            {
                isAny |= _bag.GetCount(i) > 0 && ItemAt(i).Kind == ItemKind.Produce && Ship(i);
            }

            return isAny;
        }

        // 수확물이 없으면 씨앗이나 가구 한 묶음을 판다.
        private bool ShipOneStack()
        {
            for (int i = _bag.SlotCount - 1; i >= 0; i--)
            {
                if (_bag.GetCount(i) > 0 && (ItemAt(i).Kind == ItemKind.Seed || ItemAt(i).Kind == ItemKind.Furniture))
                {
                    return Ship(i);
                }
            }

            return false;
        }

        private bool Ship(int slot)
        {
            _box += _bag.GetCount(slot) * ItemAt(slot).SellPrice;
            _bag.TryRemoveAt(slot, _bag.GetCount(slot));
            _hasShipped = true;
            _isBoxFilled = true;
            return true;
        }

        // 게시판은 가방에서 낼 수 있는 것을 전부 내고, 재화는 다 있을 때만 받는다.
        private bool Deliver()
        {
            bool isAny = false;
            for (int i = 0; i < _delivered.Length; i++)
            {
                string id = _quest.GetItem(i).Id;
                int count = Math.Min(_bag.CountOf(id), Remaining(i));
                Take(id, count);
                _delivered[i] += count;
                isAny |= count > 0;
            }

            if (_paid == 0 && Coins >= _quest.Coins)
            {
                Coins -= _quest.Coins;
                _paid = _quest.Coins;
                isAny = true;
                PaidTooEarlyDay = Coins < CountMissingSeedPrice() ? Day : PaidTooEarlyDay;
            }

            return isAny;
        }

        // 남은 의뢰의 작물을 채우는 데 더 사야 할 씨앗의 값. 이 철에 못 심는 것도 넣는다.
        private int CountMissingSeedPrice()
        {
            int price = 0;
            for (int i = 0; i < _delivered.Length; i++)
            {
                ItemDefinition seed = SeedOf(i);
                if (seed != null)
                {
                    int growing = _plots.FindAll(plot => plot.Crop == seed.Crop).Count * seed.Crop.HarvestCount;
                    price += Math.Max(0, Remaining(i) - _bag.CountOf(seed.Id) - growing) * seed.BuyPrice;
                }
            }

            return price;
        }

        private bool Buy(ItemDefinition seed, int count)
        {
            _hasOpenedShop = true;
            if (seed == null || Coins < count * seed.BuyPrice || !Add(seed, count))
            {
                return false;
            }

            Coins -= count * seed.BuyPrice;
            return true;
        }

        private bool Forage(int spot)
        {
            if (spot < 0 || !Add(_wild.GetForageItem(spot, Day, Now), 1))
            {
                return false;
            }

            _isPicked[spot] = true;
            return true;
        }

        private bool Fish()
        {
            // 줄은 게임 분마다 다른 물고기를 문다.
            ItemDefinition fish = _wild.PickFish(s_regionIds[_here], Now, Day, DayStart + _random.Next(DayMinutes));
            return fish != null && Add(fish, 1);
        }

        private void Go(int region)
        {
            // 집에는 농장을 지나야 한다.
            _here = _here != Farm && region != Farm ? Farm : region;
            _errandDay = _here == Village ? Day : _errandDay;
            _log.Append(" >").Append(s_regionNames[_here]);
        }

        private void Sleep()
        {
            Coins += _box;
            _box = 0;
            _isBoxFilled = false;
            foreach (Plot plot in _plots)
            {
                plot.Grown += plot.IsWatered && !plot.IsRipe ? 1 : 0;
            }

            Day++;
            _plots.RemoveAll(plot => !plot.IsRipe && !plot.Crop.CanGrowIn(Now));
            foreach (Plot plot in _plots)
            {
                plot.IsWatered = IsRaining;
            }

            Array.Clear(_isPicked, 0, _isPicked.Length);
            _here = Home;
        }

        // ------------------------------------------------------------------ 어디로 가나: GuideController 의 가리킬 곳과 같다

        private int FindRegion(GuidePick pick)
        {
            switch (pick.Target)
            {
                case GuideTarget.LeftoverCrop:
                case GuideTarget.ShippingBox:
                    return Farm;
                case GuideTarget.SeedShop:
                case GuideTarget.Board:
                case GuideTarget.Neighbor:
                    return Village;
                case GuideTarget.FreeSoil:
                    return FindSoilRegion();
                case GuideTarget.RipeCrop:
                    return FindPlotRegion(plot => plot.IsRipe && CanHarvest(plot));
                case GuideTarget.DryCrop:
                    return FindPlotRegion(plot => plot.IsDry);
                case GuideTarget.ForageSpot:
                    return FindSpotRegion(_quest.GetItem(pick.Entry));
                case GuideTarget.FishingWater:
                    return _here == Home ? Farm : _here;
                case GuideTarget.Goods:
                    int region = FindSpotRegion(null);
                    return region == _here || !_facts.HasRod ? region : _here == Home ? Farm : _here;
                default:
                    return NoRegion;
            }
        }

        private int FindPlotRegion(Predicate<Plot> match)
        {
            Plot found = _plots.Find(plot => plot.Region == _here && match(plot)) ?? _plots.Find(match);
            return found != null ? found.Region : NoRegion;
        }

        private int FindSpotRegion(ItemDefinition wanted)
        {
            if (FindSpot(wanted) >= 0)
            {
                return _here;
            }

            for (int i = 0; i < _isPicked.Length; i++)
            {
                if (IsSpotOpen(i, wanted))
                {
                    return RegionOfSpot(i);
                }
            }

            return NoRegion;
        }

        // 지금 지역에서 그것이 난 자리 (wanted 가 null 이면 무엇이든). 없으면 -1.
        private int FindSpot(ItemDefinition wanted)
        {
            for (int i = 0; i < _isPicked.Length; i++)
            {
                if (RegionOfSpot(i) == _here && IsSpotOpen(i, wanted))
                {
                    return i;
                }
            }

            return NoRegion;
        }

        private bool IsSpotOpen(int spot, ItemDefinition wanted)
        {
            ItemDefinition item = _isPicked[spot] ? null : _wild.GetForageItem(spot, Day, Now);
            return item != null && (wanted == null || (item == wanted && (RegionOfSpot(spot) == Village || _errandDay != Day)));
        }

        private int RegionOfSpot(int spot)
        {
            return Array.IndexOf(s_regionIds, _wild.GetForageRegionId(spot));
        }

        private int FindSoilRegion()
        {
            if (_here == Village && CountFree(Village) > 0 && _facts.PlantableSeeds > CountFree(Farm))
            {
                return Village;
            }

            return CountFree(Farm) > 0 ? Farm : CountFree(Village) > 0 ? Village : NoRegion;
        }

        private int CountFree(int region)
        {
            return _soil[region] - _plots.FindAll(plot => plot.Region == region).Count;
        }

        // ------------------------------------------------------------------ 사실

        private void ReadFacts()
        {
            ItemDefinition cheapest = _catalog.FindCheapestSeedSoldIn(Now);
            _facts.Day = Day;
            _facts.IsRaining = IsRaining;
            _facts.Coins = Coins;
            _facts.IsBoxFilled = _isBoxFilled;
            _facts.HasShipped = _hasShipped;
            _facts.HasOpenedShop = _hasOpenedShop;
            _facts.HasOpenedBoard = _hasOpenedBoard;
            _facts.HasGreeted = _hasGreeted;
            _facts.NeighborsOutdoors = 1;
            _facts.CheapestSeedPrice = cheapest != null ? cheapest.BuyPrice : 0;
            _facts.CheapestSeeds = cheapest != null ? _bag.CountOf(cheapest.Id) : 0;
            _facts.IsCheapestSeedUseful = cheapest != null && CanRipen(cheapest.Crop, cheapest.Crop.DaysToGrow);
            _facts.HasCheapestSeedRoom = cheapest != null && CanAdd(cheapest, 1);
            _facts.RequiredQuestCoins = _quest.Coins;
            _facts.RemainingQuestCoins = _quest.Coins - _paid;
            _facts.IsQuestComplete = IsDone;
            ReadBag();
            ReadQuest();
            ReadField();
        }

        private void ReadBag()
        {
            _facts.PlantableSeeds = 0;
            _facts.ProduceInBag = 0;
            _facts.HasEmptySlot = false;
            _facts.CanEmptyBag = false;
            _facts.HasRod = false;
            _facts.IncomingCoins = _box;
            for (int i = 0; i < _bag.SlotCount; i++)
            {
                int count = _bag.GetCount(i);
                if (count < 1)
                {
                    _facts.HasEmptySlot = true;
                    continue;
                }

                ItemDefinition item = ItemAt(i);
                _facts.HasRod |= item.Kind == ItemKind.FishingRod;
                _facts.CanEmptyBag |= item.Kind == ItemKind.Produce || item.Kind == ItemKind.Seed || item.Kind == ItemKind.Furniture;
                _facts.PlantableSeeds += item.Kind == ItemKind.Seed && CanRipen(item.Crop, item.Crop.DaysToGrow) ? count : 0;
                _facts.ProduceInBag += item.Kind == ItemKind.Produce ? count : 0;
                _facts.IncomingCoins += item.Kind == ItemKind.Produce ? count * item.SellPrice : 0;
            }

            _facts.HasLeftoverRoom = CanAdd(_newGame.Crop.Produce, _newGame.Crop.HarvestCount);
            _facts.HasFishRoom = true;
            for (int i = 0; i < _catalog.ItemCount; i++)
            {
                ItemDefinition item = _catalog.GetItem(i);
                _facts.HasFishRoom &= !_wild.TryFindWild(item.Id, out WildItemDefinition wild, out bool isFish) || !isFish || !wild.IsInSeason(Now) || CanAdd(item, 1);
            }
        }

        private void ReadQuest()
        {
            for (int i = 0; i < _delivered.Length; i++)
            {
                ItemDefinition item = _quest.GetItem(i);
                ItemDefinition seed = SeedOf(i);
                GuideQuestEntry entry = _facts.GetEntry(i);
                entry.Required = _quest.GetCount(i);
                entry.Delivered = _delivered[i];
                entry.InBag = _bag.CountOf(item.Id);
                entry.HasRoom = CanAdd(item, 1);
                entry.Ripe = 0;
                entry.Growing = 0;
                entry.ClearRipening();
                if (seed == null)
                {
                    _wild.TryFindWild(item.Id, out WildItemDefinition wild, out bool isFish);
                    int seasons = 0;
                    for (int j = 0; j < GameCalendar.SeasonCount; j++)
                    {
                        seasons = wild.IsInSeason((Season)j) ? GuideSeasons.Add(seasons, (Season)j) : seasons;
                    }

                    entry.WildTarget = isFish ? GuideTarget.FishingWater : GuideTarget.ForageSpot;
                    entry.DaysLeft = GuideSeasons.CountDaysLeft(seasons, Day, _seasons.DaysPerSeason);
                    entry.IsFoundNow = isFish ? _facts.HasRod && wild.IsInSeason(Now) : FindSpotRegion(item) != NoRegion;
                    _facts.IncomingCoins -= Math.Min(entry.InBag, entry.Remaining) * item.SellPrice;
                    continue;
                }

                int daysLeft = GuideSeasons.CountDaysLeft(SeasonsOf(seed.Crop), Day, _seasons.DaysPerSeason);
                entry.DaysToGrow = seed.Crop.DaysToGrow;
                entry.Seeds = _bag.CountOf(seed.Id);
                entry.SeedPrice = seed.IsSoldIn(Now) ? seed.BuyPrice : 0;
                entry.SeedCost = seed.BuyPrice;
                entry.HasSeedRoom = CanAdd(seed, 1);
                entry.CanRipen = daysLeft >= seed.Crop.DaysToGrow;
                entry.DaysLeft = daysLeft - seed.Crop.DaysToGrow;
            }

            _facts.ForageSpots = 0;
            for (int i = 0; i < _isPicked.Length; i++)
            {
                _facts.ForageSpots += IsSpotOpen(i, null) ? 1 : 0;
            }
        }

        private void ReadField()
        {
            _facts.LeftoverTotal = _newGame.CropCellCount;
            _facts.LeftoverRipe = 0;
            _facts.RipeCrops = 0;
            _facts.GrowingCrops = 0;
            _facts.DryCrops = 0;
            _facts.DryHere = 0;
            _facts.PromisingCrops = 0;
            _facts.HasHarvestRoom = false;
            _facts.ClearRipeningCoins();
            Array.Clear(_isInUse, 0, _isInUse.Length);
            _isInUse[Farm] = true;
            foreach (Plot plot in _plots)
            {
                _isInUse[plot.Region] = true;
                ReadPlot(plot);
            }

            _facts.FreeSoil = 0;
            _facts.SpareSoil = 0;
            for (int i = 0; i < Home; i++)
            {
                _facts.FreeSoil += _isInUse[i] ? CountFree(i) : 0;
                _facts.SpareSoil += _isInUse[i] ? 0 : CountFree(i);
            }

            int soil = FindSoilRegion();
            _facts.IsSoilHere = soil == _here;
            _facts.IsSpareSoilHere = soil == _here && !_isInUse[soil];
            _facts.IsBoxHere = _here == Farm;
            _facts.IsErrandHere = _here == Village;
        }

        private void ReadPlot(Plot plot)
        {
            _facts.LeftoverRipe += plot.IsLeftover ? 1 : 0;
            _facts.RipeCrops += plot.IsRipe ? 1 : 0;
            _facts.HasHarvestRoom |= plot.IsRipe && CanHarvest(plot);
            _facts.GrowingCrops += plot.IsRipe ? 0 : 1;
            _facts.DryCrops += plot.IsDry ? 1 : 0;
            _facts.DryHere += plot.IsDry && plot.Region == _here ? 1 : 0;
            int days = Math.Max(0, plot.Crop.DaysToGrow - plot.Grown);
            if (!plot.IsRipe && !CanRipen(plot.Crop, days))
            {
                return;
            }

            _facts.PromisingCrops++;
            _facts.AddRipeningCoins(days, plot.Crop.HarvestCount * plot.Crop.Produce.SellPrice);
            for (int i = 0; i < _delivered.Length; i++)
            {
                if (_quest.GetItem(i) == plot.Crop.Produce)
                {
                    GuideQuestEntry entry = _facts.GetEntry(i);
                    entry.Ripe += plot.IsRipe ? plot.Crop.HarvestCount : 0;
                    entry.Growing += plot.IsRipe ? 0 : plot.Crop.HarvestCount;
                    entry.AddRipening(days, plot.Crop.HarvestCount);
                }
            }
        }

        private int Remaining(int entry)
        {
            return _quest.GetCount(entry) - _delivered[entry];
        }

        private bool CanRipen(CropDefinition crop, int days)
        {
            return GuideSeasons.CanRipen(SeasonsOf(crop), Day, _seasons.DaysPerSeason, days);
        }

        private static int SeasonsOf(CropDefinition crop)
        {
            int seasons = 0;
            for (int i = 0; i < GameCalendar.SeasonCount; i++)
            {
                seasons = crop.CanGrowIn((Season)i) ? GuideSeasons.Add(seasons, (Season)i) : seasons;
            }

            return seasons;
        }

        // ------------------------------------------------------------------ 가방과 에셋

        private bool CanHarvest(Plot plot)
        {
            return CanAdd(plot.Crop.Produce, plot.Crop.HarvestCount);
        }

        private bool CanAdd(ItemDefinition item, int count)
        {
            return _bag.CanAdd(item.Id, count, item.MaxStack);
        }

        private bool Add(ItemDefinition item, int count)
        {
            return _bag.TryAdd(item.Id, count, item.MaxStack);
        }

        private void Take(string itemId, int count)
        {
            for (int i = 0; i < _bag.SlotCount && count > 0; i++)
            {
                if (_bag.GetCount(i) > 0 && _bag.GetItemId(i) == itemId)
                {
                    int taken = Math.Min(count, _bag.GetCount(i));
                    _bag.TryRemoveAt(i, taken);
                    count -= taken;
                }
            }
        }

        private ItemDefinition ItemAt(int slot)
        {
            return Find(_bag.GetItemId(slot));
        }

        private ItemDefinition Find(string itemId)
        {
            if (!_catalog.TryGetItem(itemId, out ItemDefinition item))
            {
                throw new InvalidOperationException("목록에 없는 아이템이다: " + itemId);
            }

            return item;
        }

        // 의뢰의 그 줄이 작물이면 그 씨앗, 들에서 나는 것이면 null.
        private ItemDefinition SeedOf(int entry)
        {
            for (int i = 0; i < _catalog.ItemCount; i++)
            {
                ItemDefinition item = _catalog.GetItem(i);
                if (item.Kind == ItemKind.Seed && item.Crop.Produce == _quest.GetItem(entry))
                {
                    return item;
                }
            }

            return null;
        }

        private static T Load<T>(string name) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(DataFolder + "/" + name + ".asset");
            return asset != null ? asset : throw new InvalidOperationException("에셋이 없다: " + name);
        }

        private sealed class Plot
        {
            public int Region { get; set; }

            public CropDefinition Crop { get; set; }

            public int Grown { get; set; }

            public bool IsWatered { get; set; }

            public bool IsLeftover { get; set; }

            public bool IsRipe => Grown >= Crop.DaysToGrow;

            public bool IsDry => !IsRipe && !IsWatered;
        }
    }
}
