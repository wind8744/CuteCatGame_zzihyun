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
    /// 사실은 GuideController.ReadFacts 와 같은 뜻으로 채운다. 의뢰는 진짜 QuestProgress 다. 상자는 진짜처럼 하나라도 냈거나, 게시판을 보고 그 줄의 날 (QuestDefinition.GetKeepFromDay) 이 된 뒤에 의뢰의 것을 남긴다.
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
        private const int HeldGoodsCoins = 100;

        // 안내 없이 지내는 사람이 하루에 드리우는 줄의 수.
        private const int CastsADay = 4;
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
        private readonly QuestProgress _progress;
        private readonly bool[] _isPicked;

        // 의뢰의 줄마다, 의뢰에 쓰라고 모으게 해서 가방에 든 수.
        private readonly int[] _gathered;
        private readonly int[] _soil = new int[RegionCount];
        private readonly int[] _freeSoil = new int[RegionCount];
        private readonly bool[] _isInUse = new bool[RegionCount];
        private readonly StringBuilder _log = new StringBuilder();
        private readonly Random _random;
        private int _here = Farm;
        private int _errandDay;
        private int _villageTrips;
        private int _nightsHeld;
        private int _gathers;
        private int _box;
        private bool _isBoxFilled;
        private bool _hasShipped;
        private bool _hasOpenedShop;
        private bool _hasOpenedBoard;
        private bool _hasGreeted;
        private bool _hasGifted;

        /// <summary>새 게임의 첫 순간이다: 남은 캣닙, 처음 주는 것들, 재화 0.</summary>
        public GuideVillageSim(int seed)
        {
            _random = new Random(seed);
            var goals = new GuideGoal[_settings.GoalCount];
            for (int i = 0; i < goals.Length; i++)
            {
                goals[i] = _settings.GetGoal(i);
            }

            _rules = new GuideRules(goals, _settings.SpareSeeds);
            _ledger.SetOn(true);
            _facts = new GuideFacts(_quest.EntryCount);
            var questIds = new string[_quest.EntryCount];
            var questCounts = new int[_quest.EntryCount];
            for (int i = 0; i < questIds.Length; i++)
            {
                questIds[i] = _quest.GetItem(i).Id;
                questCounts[i] = _quest.GetCount(i);
            }

            _progress = new QuestProgress(questIds, questCounts, _quest.Coins);
            _isPicked = new bool[_wild.ForageSpotCount];
            _gathered = new int[_quest.EntryCount];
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

        /// <summary>스스로 게시판을 열어 보는 날 (아침). 0 이면 안내가 시킬 때 연다.</summary>
        public int BoardOpenedOn { get; set; }

        /// <summary>마을에서 의뢰의 것을 모으다 말고 농장으로 돌아가는 날. 0 이면 시킨 대로 마저 한다.</summary>
        public int LeavesVillageOn { get; set; }

        /// <summary>그날 몇 개를 모은 뒤에 돌아가는지.</summary>
        public int LeavesAfter { get; set; }

        /// <summary>돌아가자마자 시키지 않아도 상자를 한 번 누르면 true.</summary>
        public bool PressesBoxOnLeaving { get; set; }

        /// <summary>모으다 말고 돌아갔으면 true.</summary>
        public bool HasLeftVillage { get; private set; }

        /// <summary>지역을 건넌 횟수.</summary>
        public int Crossings { get; private set; }

        /// <summary>하루에 마을에 들어간 횟수의 가장 큰 값.</summary>
        public int MostVillageTrips { get; private set; }

        /// <summary>시킨 것이 그 자리에서 되지 않은 횟수 (가방이 찼다, 낼 것이 없다).</summary>
        public int Refusals { get; private set; }

        /// <summary>안내가 의뢰에 쓰라고 줍거나 낚게 해 놓고 상자에 팔게 한 것의 수. 모으게 하는 때와 상자가 남기는 때가 어긋나면 는다.</summary>
        public int GatheredThenSold { get; private set; }

        /// <summary>팔 것 (HeldGoodsCoins 넘게) 을 든 채 이어서 잔 밤의 가장 긴 수.</summary>
        public int LongestHeld { get; private set; }

        /// <summary>이웃에게 선물한 날. 안 했으면 0.</summary>
        public int GiftDay { get; private set; }

        /// <summary>날마다의 기록.</summary>
        public string Log => _log.ToString();

        private Season Now => _seasons.GetSeason(Day);

        private bool IsRaining => _seasons.GetWeather(Day) == Weather.Rain;

        private bool IsDone => _progress.IsSatisfied;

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

        /// <summary>의뢰의 줄마다 이미 낸 수. Play 를 부르기 전에 정한다.</summary>
        public void SetDeliveredItems(params int[] counts)
        {
            for (int i = 0; i < counts.Length; i++)
            {
                if (counts[i] > 0)
                {
                    _progress.Deliver(i, counts[i]);
                }
            }
        }

        /// <summary>농장의 밭에 그 씨앗을 막 심은 채로 시작한다.</summary>
        public void Sow(string seedId, int count)
        {
            for (int i = 0; i < count; i++)
            {
                _plots.Add(new Plot { Region = Farm, Crop = Find(seedId).Crop });
            }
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
                _log.Append('\n').Append(Day).Append("일 재화 ").Append(Coins).Append(" 냄 ").Append(DeliveredText()).Append(':');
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

        /// <summary>안내 없이 지내는 사람이 축사를 고친 날. lastDay 까지 못 고치면 lastDay + 1 이다. isShippingAll: 거두고 주운 것을 곧바로 상자에 넣는다. 아니면 게시판에 먼저 들른다.</summary>
        public int PlayAlone(bool isShippingAll, int lastDay)
        {
            for (; Day <= lastDay; Sleep())
            {
                _log.Append('\n').Append(Day).Append("일 재화 ").Append(Coins).Append(" 냄 ").Append(DeliveredText()).Append(':');
                if (Day > GameClock.FirstDay + 1 && _random.NextDouble() < Laziness)
                {
                    _log.Append(" [통째로 잠]");
                    continue;
                }

                LiveADayAlone(isShippingAll);
                if (IsDone)
                {
                    return Day;
                }
            }

            return lastDay + 1;
        }

        // 아침에 밭을 돌보고, 마을에서 줍고 낚고 내고 씨앗을 사고, 돌아와 심고 남은 것을 상자에 넣고 잔다. 게시판은 셋째 날에 처음 본다.
        private void LiveADayAlone(bool isShippingAll)
        {
            bool isQuestTime = Day > GameClock.FirstDay + 1;
            _here = Farm;
            TendFieldHere();
            if (isShippingAll || !isQuestTime)
            {
                ShipProduce();
            }

            if (Day > GameClock.FirstDay)
            {
                Go(Village);
                TendFieldHere();
                if (isQuestTime)
                {
                    for (int i = 0; i < CastsADay; i++)
                    {
                        Fish();
                    }

                    _hasOpenedBoard = true;
                    Deliver();
                }

                BuyAlone(isQuestTime && _random.Next(2) == 0);
                Go(Farm);
                TendFieldHere();
            }

            ShipProduce();
        }

        // 지금 지역의 다 자란 것을 거두고, 난 것을 줍고, 든 씨앗을 심고, 물을 준다.
        private void TendFieldHere()
        {
            while (Harvest(_plots.Find(plot => plot.Region == _here && plot.IsRipe)))
            {
            }

            while (Day > GameClock.FirstDay && Forage(FindSpot(null)))
            {
            }

            while (PlantSomething())
            {
            }

            _plots.FindAll(plot => plot.Region == _here).ForEach(plot => plot.IsWatered = true);
        }

        // 빈 흙을 채울 만큼 산다. isForQuest 면 의뢰에 모자란 씨앗부터, 남은 재화로 가장 싼 씨앗이다.
        private void BuyAlone(bool isForQuest)
        {
            int soil = CountFree(Farm) + CountFree(Village);
            for (int i = 0; i < _quest.EntryCount && isForQuest; i++)
            {
                ItemDefinition seed = SeedOf(i);
                if (seed != null && seed.IsSoldIn(Now) && CanRipen(seed.Crop, seed.Crop.DaysToGrow))
                {
                    int missing = Remaining(i) - _bag.CountOf(_quest.GetItem(i).Id) - _plots.FindAll(plot => plot.Crop == seed.Crop).Count;
                    int count = Math.Min(Math.Min(missing, soil), Coins / seed.BuyPrice);
                    soil -= count > 0 && Buy(seed, count) ? count : 0;
                }
            }

            ItemDefinition cheapest = _catalog.FindCheapestSeedSoldIn(Now);
            if (cheapest != null && CanRipen(cheapest.Crop, cheapest.Crop.DaysToGrow))
            {
                int count = Math.Min(soil, Coins / cheapest.BuyPrice);
                _ = count > 0 && Buy(cheapest, count);
            }
        }

        private void PlayDay()
        {
            _hasOpenedBoard |= Day == BoardOpenedOn;
            _gathers = 0;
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

                if (IsLeavingVillage(pick))
                {
                    LeaveVillage();
                    continue;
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

        // 모을 것이나 낼 것이 남았는데 돌아선다. 하루에 한 번만이다.
        private bool IsLeavingVillage(GuidePick pick)
        {
            return Day == LeavesVillageOn && !HasLeftVillage && _here == Village && _gathers >= LeavesAfter
                && (pick.Goal == GuideGoalKind.Forage || pick.Goal == GuideGoalKind.Fish || pick.Goal == GuideGoalKind.Deliver);
        }

        private void LeaveVillage()
        {
            HasLeftVillage = true;
            _log.Append(" [모으다 말고]");
            Go(Farm);
            Crossings++;
            _ = PressesBoxOnLeaving && ShipProduce();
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
                    return pick.Goal != GuideGoalKind.Gift || Gift();
                case GuideTarget.ForageSpot:
                    return Gather(pick.Entry, Forage(FindSpot(_quest.GetItem(pick.Entry))));
                case GuideTarget.FishingWater:
                    return Gather(pick.Entry, Fish());
                case GuideTarget.Goods:
                    int spot = FindGoodsSpot();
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

        // 상자를 한 번 누른다. 남기기 시작했으면 의뢰에 모자란 만큼은 남긴다.
        private bool ShipProduce()
        {
            bool isAny = false;
            for (int i = 0; i < _bag.SlotCount; i++)
            {
                if (_bag.GetCount(i) > 0 && ItemAt(i).Kind == ItemKind.Produce)
                {
                    string id = _bag.GetItemId(i);
                    int kept = CountKept(id);
                    int count = Math.Min(_bag.GetCount(i), _bag.CountOf(id) - kept);
                    isAny |= count > 0 && Ship(i, count);
                }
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
                    return Ship(i, _bag.GetCount(i));
                }
            }

            return false;
        }

        private bool Ship(int slot, int count)
        {
            ItemDefinition item = ItemAt(slot);
            _box += count * item.SellPrice;
            _bag.TryRemoveAt(slot, count);
            GatheredThenSold += ForgetGathered();
            _hasShipped = true;
            _isBoxFilled = true;
            return true;
        }

        // 게시판은 가방에서 낼 수 있는 것을 전부 받고, 재화는 아이템이 다 찬 뒤에 (진짜 QuestProgress 가 정한다) 다 있을 때만 받는다.
        private bool Deliver()
        {
            bool isAny = false;
            for (int i = 0; i < _quest.EntryCount; i++)
            {
                string id = _quest.GetItem(i).Id;
                int count = Math.Min(_bag.CountOf(id), Remaining(i));
                if (count > 0)
                {
                    Take(id, count);
                    _progress.Deliver(i, count);
                    isAny = true;
                }
            }

            ForgetGathered();

            int paid = Coins > 0 && _progress.RemainingCoins > 0 ? _progress.DeliverCoins(Coins) : 0;
            Coins -= paid;
            return isAny || paid > 0;
        }

        // 의뢰의 것을 모으라 해서 모았다. 낚은 것은 딴 물고기일 수 있다: 가방에 든 만큼만 센다.
        private bool Gather(int entry, bool isDone)
        {
            _gathered[entry] += isDone ? 1 : 0;
            _gathers += isDone && _here == Village ? 1 : 0;
            ForgetGathered();
            return isDone;
        }

        // 모으게 한 것이 가방에서 나갔으면 그만큼 잊고 그 수를 돌려준다. 의뢰에 이미 찬 줄의 것은 세지 않는다.
        private int ForgetGathered()
        {
            int gone = 0;
            for (int i = 0; i < _gathered.Length; i++)
            {
                _gathered[i] = Math.Min(_gathered[i], Remaining(i));
                int left = Math.Min(_gathered[i], _bag.CountOf(_quest.GetItem(i).Id));
                gone += _gathered[i] - left;
                _gathered[i] = left;
            }

            return gone;
        }

        // 의뢰의 것이 아닌 수확물 하나를 이웃에게 준다.
        private bool Gift()
        {
            for (int i = 0; i < _bag.SlotCount; i++)
            {
                if (_bag.GetCount(i) > 0 && ItemAt(i).Kind == ItemKind.Produce && _progress.CountWanted(_bag.GetItemId(i)) == 0)
                {
                    _hasGifted = true;
                    GiftDay = Day;
                    return _bag.TryRemoveAt(i, 1);
                }
            }

            return false;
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
            _villageTrips += _here == Village ? 1 : 0;
            MostVillageTrips = Math.Max(MostVillageTrips, _villageTrips);
            _log.Append(" >").Append(s_regionNames[_here]);
        }

        private void Sleep()
        {
            CountHeldGoods();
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
            _villageTrips = 0;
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
                    int region = FindGoodsRegion();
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

        // 팔 것이 난 지역: 지금 지역이 먼저다.
        private int FindGoodsRegion()
        {
            for (int i = 0; i < _isPicked.Length && FindGoodsSpot() < 0; i++)
            {
                if (IsGoodsSpot(i))
                {
                    return RegionOfSpot(i);
                }
            }

            return FindGoodsSpot() >= 0 ? _here : NoRegion;
        }

        private int FindGoodsSpot()
        {
            for (int i = 0; i < _isPicked.Length; i++)
            {
                if (RegionOfSpot(i) == _here && IsGoodsSpot(i))
                {
                    return i;
                }
            }

            return NoRegion;
        }

        private bool IsGoodsSpot(int spot)
        {
            if (!IsSpotOpen(spot, null))
            {
                return false;
            }

            // 게시판에 다녀온 뒤 농장에 남은 의뢰의 것은 팔 것이 아니다.
            string id = _wild.GetForageItem(spot, Day, Now).Id;
            return RegionOfSpot(spot) == Village || _errandDay != Day || _bag.CountOf(id) >= CountKept(id);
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
            _facts.HasGifted = _hasGifted;
            _facts.NeighborsOutdoors = 1;
            _facts.CheapestSeedPrice = cheapest != null ? cheapest.BuyPrice : 0;
            _facts.CheapestSeeds = cheapest != null ? _bag.CountOf(cheapest.Id) : 0;
            _facts.IsCheapestSeedUseful = cheapest != null && CanRipen(cheapest.Crop, cheapest.Crop.DaysToGrow);
            _facts.HasCheapestSeedRoom = cheapest != null && CanAdd(cheapest, 1);
            _facts.RequiredQuestCoins = _quest.Coins;
            _facts.RemainingQuestCoins = _progress.RemainingCoins;
            _facts.IsQuestComplete = IsDone;
            ReadBag();
            ReadQuest();
            ReadField();
        }

        private void ReadBag()
        {
            _facts.PlantableSeeds = 0;
            _facts.ProduceInBag = 0;
            _facts.EmptySlots = 0;
            _facts.CanEmptyBag = false;
            _facts.HasRod = false;
            _facts.GoodsCoins = _box;
            for (int i = 0; i < _bag.SlotCount; i++)
            {
                int count = _bag.GetCount(i);
                if (count < 1)
                {
                    _facts.EmptySlots++;
                    continue;
                }

                ItemDefinition item = ItemAt(i);
                _facts.HasRod |= item.Kind == ItemKind.FishingRod;
                _facts.CanEmptyBag |= item.Kind == ItemKind.Produce || item.Kind == ItemKind.Seed || item.Kind == ItemKind.Furniture;
                _facts.PlantableSeeds += item.Kind == ItemKind.Seed && CanRipen(item.Crop, item.Crop.DaysToGrow) ? count : 0;
                _facts.ProduceInBag += item.Kind == ItemKind.Produce ? count : 0;
                _facts.GoodsCoins += item.Kind == ItemKind.Produce ? count * item.SellPrice : 0;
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
            for (int i = 0; i < _quest.EntryCount; i++)
            {
                ItemDefinition item = _quest.GetItem(i);
                ItemDefinition seed = SeedOf(i);
                GuideQuestEntry entry = _facts.GetEntry(i);
                entry.Required = _quest.GetCount(i);
                entry.Delivered = _progress.GetDelivered(i);
                entry.IsKept = IsKept(i);
                entry.SellPrice = item.SellPrice;
                entry.InBag = _bag.CountOf(item.Id);
                entry.HasRoom = CanAdd(item, 1);
                entry.Ripe = 0;
                entry.Growing = 0;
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
                    entry.IsFoundNow = isFish ? _facts.HasRod && wild.IsInSeason(Now) && (_here == Village || _errandDay != Day) : FindSpotRegion(item) != NoRegion;
                    continue;
                }

                int daysLeft = GuideSeasons.CountDaysLeft(SeasonsOf(seed.Crop), Day, _seasons.DaysPerSeason);
                entry.Seeds = _bag.CountOf(seed.Id);
                entry.SeedPrice = seed.IsSoldIn(Now) ? seed.BuyPrice : 0;
                entry.SeedCost = seed.BuyPrice;
                entry.HasSeedRoom = CanAdd(seed, 1);
                entry.CanRipen = daysLeft >= seed.Crop.DaysToGrow;
                entry.DaysLeft = daysLeft - seed.Crop.DaysToGrow;
            }

            _facts.ForageSpots = 0;
            _facts.ForageHere = 0;
            for (int i = 0; i < _isPicked.Length; i++)
            {
                _facts.ForageSpots += IsGoodsSpot(i) ? 1 : 0;
                _facts.ForageHere += IsGoodsSpot(i) && RegionOfSpot(i) == _here ? 1 : 0;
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
            _facts.CropCoins = 0;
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
            _facts.CropCoins += plot.Crop.HarvestCount * plot.Crop.Produce.SellPrice;
            for (int i = 0; i < _quest.EntryCount; i++)
            {
                if (_quest.GetItem(i) == plot.Crop.Produce)
                {
                    GuideQuestEntry entry = _facts.GetEntry(i);
                    entry.Ripe += plot.IsRipe ? plot.Crop.HarvestCount : 0;
                    entry.Growing += plot.IsRipe ? 0 : plot.Crop.HarvestCount;
                }
            }
        }

        // 상자가 받을 것을 이만큼 들고 잤다. 팔라고 시켰어야 한다.
        private void CountHeldGoods()
        {
            int coins = 0;
            for (int i = 0; i < _bag.SlotCount; i++)
            {
                coins += _bag.GetCount(i) > 0 && ItemAt(i).Kind == ItemKind.Produce ? _bag.GetCount(i) * ItemAt(i).SellPrice : 0;
            }

            for (int i = 0; i < _quest.EntryCount; i++)
            {
                ItemDefinition item = _quest.GetItem(i);
                coins -= Math.Min(_bag.CountOf(item.Id), CountKept(item.Id)) * item.SellPrice;
            }

            _nightsHeld = coins >= HeldGoodsCoins ? _nightsHeld + 1 : 0;
            LongestHeld = Math.Max(LongestHeld, _nightsHeld);
        }

        private string DeliveredText()
        {
            var text = new StringBuilder();
            for (int i = 0; i < _quest.EntryCount; i++)
            {
                text.Append(_progress.GetDelivered(i)).Append('/');
            }

            return text.Append(_progress.DeliveredCoins).ToString();
        }

        // 상자가 그 줄의 것을 남기는지 (QuestController.IsKeeping).
        private bool IsKept(int entry)
        {
            return HasDelivered() || (_hasOpenedBoard && Day >= _quest.GetKeepFromDay(entry));
        }

        // 상자가 남기는 수 (QuestController.CountWanted).
        private int CountKept(string itemId)
        {
            int wanted = _progress.CountWanted(itemId);
            return wanted > 0 && IsKept(_progress.IndexOf(itemId)) ? wanted : 0;
        }

        private bool HasDelivered()
        {
            bool hasDelivered = _progress.DeliveredCoins > 0;
            for (int i = 0; i < _quest.EntryCount; i++)
            {
                hasDelivered |= _progress.GetDelivered(i) > 0;
            }

            return hasDelivered;
        }

        private int Remaining(int entry)
        {
            return _progress.GetRemaining(entry);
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
