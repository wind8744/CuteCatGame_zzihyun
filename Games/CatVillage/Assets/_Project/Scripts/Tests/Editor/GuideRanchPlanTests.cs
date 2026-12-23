using System;
using System.Collections.Generic;
using System.Text;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 진짜 목표 표와 판정을 둘째 날부터 축사까지 따라가 본다 (M10f). 밭, 가방, 상자, 게시판, 지역을 수로만 흉내 낸 작은 마을이라 수백 판을 몇 초에 돌린다.
    /// 씬에서 하는 같은 주행은 GuideFollowTests 다. 여기서는 규칙의 결과를 본다: 며칠이 걸리는지, 헛걸음이 얼마인지, 시킨 대로 하지 않는 사람이 막다른 길에 서지 않는지.
    /// </summary>
    public sealed class GuideRanchPlanTests
    {
        private const int Catnip = 0;
        private const int Carrot = 1;
        private const int Minnow = 2;
        private const int Clover = 3;
        private const int Farm = 0;
        private const int Village = 1;
        private const int SavingDays = 10;
        private const int SpareSeeds = 6;
        private const int DaysPerSeason = 28;
        private const int MaxStepsADay = 400;
        private const int GoodsPrice = 14;
        private const int ForageSpotsPerRegion = 4;
        private const int SeedMoney = 100;

        private static readonly int[] s_required = { 10, 10, 5, 5 };
        private static readonly int[] s_seedPrice = { 10, 20 };
        private static readonly int[] s_sellPrice = { 25, 60 };
        private static readonly int[] s_daysToGrow = { 2, 3 };
        private static readonly int[] s_soil = { 18, 8 };

        [Test]
        public void FollowingTheGuide_OpensTheRanchOnDayEight([NUnit.Framework.Range(1, 5)] int seed)
        {
            var run = new Run(seed, 0f, 0f);
            Assert.LessOrEqual(run.Play(12), 8, run.Log);
            TestContext.Out.WriteLine("건너기 " + run.Crossings + run.Log);
            Assert.LessOrEqual(run.Crossings, 2 * run.Day, "마을과 농장을 하루에 한 번 넘게 오갔다\n" + run.Log);
        }

        [Test]
        public void NotFollowing_NeverReachesADeadEnd()
        {
            // 날을 건너뛰고, 산다던 것을 덜 사고, 시키지 않은 때에 상자에 다 넣고, 낚시와 줍기를 하지 않는 날이 있다. 그래도 거의 다 봄 안에 닿는다.
            // 늦은 판은 모은 것을 스스로 자꾸 상자에 넣은 사람이다. 그 사람도 밑천은 남아 있어야 한다 (S6 의 막다른 길은 밑천이 없어 멈춘 것이다).
            var days = new List<int>();
            var late = new StringBuilder();
            for (int seed = 1; seed <= 300; seed++)
            {
                var run = new Run(seed, 0.25f, 0.2f);
                int day = run.Play(DaysPerSeason);
                days.Add(day);
                if (day > DaysPerSeason)
                {
                    late.Append("\n판 ").Append(seed).Append(run.Log);
                    Assert.GreaterOrEqual(run.Coins, SeedMoney, "밑천이 없다" + late);
                }
            }

            days.Sort();
            TestContext.Out.WriteLine("축사를 고친 날: 가운데 " + days[days.Count / 2] + ", 아흔째 " + days[days.Count * 9 / 10] + ", 끝 " + days[days.Count - 1]);
            Assert.LessOrEqual(days[days.Count / 2], 13, "제멋대로 하는 사람의 가운데 값");
            Assert.LessOrEqual(days.FindAll(day => day > DaysPerSeason).Count, days.Count / 100, "봄 안에 닿지 못했다" + late);
        }

        [Test]
        public void SoldEverythingAndSpentEverything_StillReachesTheRanch([Values(0, 5, 15)] int coins)
        {
            var run = new Run(1, 0f, 0f);
            run.LoseEverything(coins);
            Assert.LessOrEqual(run.Play(DaysPerSeason), DaysPerSeason, run.Log);
        }

        // 한 판. 하루는 시키는 일을 차례로 하다가 침대에서 끝난다.
        private sealed class Run
        {
            private readonly GuideRules _rules = new GuideRules(PlaceholderGuide.CreateGoals(), SavingDays, SpareSeeds);
            private readonly GuideLedger _ledger = new GuideLedger();
            private readonly GuideFacts _facts = new GuideFacts(s_required.Length);
            private readonly List<Crop> _crops = new List<Crop>();
            private readonly int[] _seeds = { 2, 6 };
            private readonly int[] _bag = new int[4];
            private readonly int[] _delivered = new int[4];
            private readonly int[] _clovers = new int[2];
            private readonly StringBuilder _log = new StringBuilder();
            private readonly System.Random _random;
            private readonly float _sloppiness;
            private readonly float _laziness;
            private int _coins = 100;
            private int _paid;
            private int _box;
            private int _goods;
            private int _here = Farm;
            private int _errandDay;
            private bool _skipsWild;

            public Run(int seed, float sloppiness, float laziness)
            {
                _random = new System.Random(seed);
                _sloppiness = sloppiness;
                _laziness = laziness;
                _ledger.SetOn(true);
                _rules.SettleOpening(_ledger);
                _ledger.MarkGoal("greet");
                for (int i = 0; i < 4; i++)
                {
                    _crops.Add(new Crop { Kind = Catnip, Region = Farm, Grown = 1 });
                }
            }

            public int Day { get; private set; } = 2;

            public int Crossings { get; private set; }

            public int Coins => _coins + _box;

            public string Log => _log.ToString();

            private bool IsDone => _paid >= 500 && _delivered[0] >= 10 && _delivered[1] >= 10 && _delivered[2] >= 5 && _delivered[3] >= 5;

            public void LoseEverything(int coins)
            {
                _crops.Clear();
                Array.Clear(_seeds, 0, _seeds.Length);
                _coins = coins;
            }

            /// <summary>축사를 고친 날. lastDay 까지 못 고치면 그보다 큰 수다.</summary>
            public int Play(int lastDay)
            {
                for (; Day <= lastDay; Day++)
                {
                    _log.Append("\n").Append(Day).Append("일 재화 ").Append(_coins).Append(':');
                    _clovers[Farm] = CountClovers();
                    _clovers[Village] = CountClovers();
                    _skipsWild = _random.NextDouble() < _laziness;
                    bool isSkipped = Day > 2 && _random.NextDouble() < _laziness;
                    if (!isSkipped)
                    {
                        PlayDay();
                    }

                    if (IsDone)
                    {
                        return Day;
                    }

                    Sleep();
                }

                return lastDay + 1;
            }

            private void PlayDay()
            {
                GuidePick last = GuidePick.None;
                for (int step = 0; step < MaxStepsADay; step++)
                {
                    ReadFacts();
                    _rules.Settle(_facts, _ledger);
                    GuidePick pick = _rules.Pick(_facts, _ledger);
                    if (IsDone)
                    {
                        return;
                    }

                    if (!pick.IsSameGoal(last))
                    {
                        _log.Append(' ').Append(pick.Goal).Append(pick.Entry >= 0 ? pick.Entry.ToString() : "").Append('(').Append(pick.Count).Append('/')
                            .Append(pick.Total).Append(')');
                        last = pick;
                    }

                    Assert.AreNotEqual(GuideGoalKind.None, pick.Goal, "봄인데 할 일이 없다" + Log);
                    if (pick.Target == GuideTarget.Bed)
                    {
                        return;
                    }

                    Do(pick);
                }

                Assert.Fail("하루가 끝나지 않는다" + Log);
            }

            private void Do(GuidePick pick)
            {
                switch (pick.Target)
                {
                    case GuideTarget.RipeCrop:
                        int ripe = Find(crop => crop.IsRipe);
                        Go(_crops[ripe].Region);
                        _bag[_crops[ripe].Kind]++;
                        _crops.RemoveAt(ripe);
                        break;
                    case GuideTarget.ShippingBox:
                        Go(Farm);
                        ShipAll();
                        break;
                    case GuideTarget.FreeSoil:
                        Go(FindSoil());
                        int kind = _seeds[Catnip] > 0 ? Catnip : Carrot;
                        _seeds[kind]--;
                        _crops.Add(new Crop { Kind = kind, Region = _here });
                        break;
                    case GuideTarget.DryCrop:
                        int dry = Find(crop => !crop.IsRipe && !crop.IsWatered);
                        Go(_crops[dry].Region);
                        _crops[dry].IsWatered = true;
                        break;
                    case GuideTarget.Board:
                        Go(Village);
                        _facts.HasOpenedBoard = true;
                        if (pick.Goal != GuideGoalKind.SeeBoard)
                        {
                            Deliver();
                        }

                        break;
                    case GuideTarget.ForageSpot:
                        Go(_clovers[_here] > 0 && IsOnTheWay(_here) ? _here : 1 - _here);
                        _clovers[_here]--;
                        _bag[Clover]++;
                        break;
                    case GuideTarget.FishingWater:
                        _bag[Minnow]++;
                        break;
                    case GuideTarget.Goods:
                        _goods++;
                        break;
                    case GuideTarget.SeedShop:
                        Go(Village);
                        int seed = pick.Entry == GuidePick.NoIndex ? Catnip : pick.Entry;
                        Buy(seed, pick.Total);
                        break;
                    default:
                        Assert.Fail("흉내 내지 않은 일이다: " + pick.Goal + " → " + pick.Target);
                        break;
                }

                if (_random.NextDouble() < _sloppiness * 0.1f)
                {
                    _log.Append(" [상자에 다 넣음]");
                    ShipAll();
                }

            }

            // 창이 떠 있는 동안 판의 수는 그대로다. 적힌 만큼 사거나, 덜 사고 재화를 딴 데 쓴다.
            private void Buy(int seed, int count)
            {
                bool isSloppy = _random.NextDouble() < _sloppiness;
                int bought = isSloppy ? 1 + _random.Next(count) : count;
                _coins -= bought * s_seedPrice[seed];
                _seeds[seed] += bought;
                if (isSloppy)
                {
                    _log.Append(" [").Append(bought).Append("개만 사고 딴 데 씀]");
                    _coins -= _random.Next(_coins + 1);
                }
            }

            private void Sleep()
            {
                _coins += _box;
                _box = 0;
                foreach (Crop crop in _crops)
                {
                    crop.Grown += crop.IsWatered && !crop.IsRipe ? 1 : 0;
                    crop.IsWatered = false;
                }

                Go(Farm);
            }

            private void Go(int region)
            {
                if (region != _here)
                {
                    Crossings++;
                    _here = region;
                    _log.Append(region == Farm ? " >농장" : " >마을");
                    _errandDay = region == Village ? Day : _errandDay;
                }
            }

            private void ShipAll()
            {
                _box += _goods * GoodsPrice;
                _goods = 0;
                for (int i = 0; i < _bag.Length; i++)
                {
                    _box += _bag[i] * (i < s_sellPrice.Length ? s_sellPrice[i] : GoodsPrice);
                    _bag[i] = 0;
                }
            }

            // 게시판은 가방에서 낼 수 있는 것을 전부 내고, 재화는 다 있을 때만 받는다.
            private void Deliver()
            {
                for (int i = 0; i < _bag.Length; i++)
                {
                    int count = Math.Min(_bag[i], s_required[i] - _delivered[i]);
                    _bag[i] -= count;
                    _delivered[i] += count;
                }

                if (_paid == 0 && _coins >= 500)
                {
                    _coins -= 500;
                    _paid = 500;
                }
            }

            private int CountClovers()
            {
                int count = 0;
                for (int i = 0; i < ForageSpotsPerRegion; i++)
                {
                    count += _random.NextDouble() < 0.3 ? 1 : 0;
                }

                return count;
            }

            private bool IsOnTheWay(int region)
            {
                return region == Village || _errandDay != Day;
            }

            private int CountFree(int region)
            {
                return s_soil[region] - _crops.FindAll(crop => crop.Region == region).Count;
            }

            private int FindSoil()
            {
                bool isOver = _here == Village && CountFree(Village) > 0 && _seeds[0] + _seeds[1] > CountFree(Farm);
                return isOver || CountFree(Farm) == 0 ? Village : Farm;
            }

            // 지금 있는 지역의 것이 먼저다.
            private int Find(Predicate<Crop> match)
            {
                int here = _crops.FindIndex(crop => match(crop) && crop.Region == _here);
                return here >= 0 ? here : _crops.FindIndex(match);
            }

            // GuideController 가 주인들에게서 읽는 것과 같은 뜻으로 채운다.
            private void ReadFacts()
            {
                int village = _crops.FindAll(crop => crop.Region == Village).Count;
                _facts.Day = Day;
                _facts.LeftoverTotal = 4;
                _facts.HasLeftoverRoom = true;
                _facts.HasEmptySlot = true;
                _facts.HasHarvestRoom = true;
                _facts.HasRod = true;
                _facts.CanEmptyBag = true;
                _facts.HasShipped = true;
                _facts.HasOpenedShop = true;
                _facts.IsCheapestSeedUseful = Day <= DaysPerSeason - 2;
                _facts.CheapestSeedPrice = s_seedPrice[Catnip];
                _facts.PlantableSeeds = _seeds[0] + _seeds[1];
                _facts.FreeSoil = CountFree(Farm) + (village > 0 ? CountFree(Village) : 0);
                _facts.SpareSoil = village > 0 ? 0 : CountFree(Village);
                _facts.IsSoilHere = CountFree(FindSoil()) > 0 && FindSoil() == _here;
                _facts.IsSpareSoilHere = _facts.IsSoilHere && _here == Village && village == 0;
                _facts.IsBoxHere = _here == Farm;
                _facts.IsErrandHere = _here == Village;
                _facts.IsBoxFilled = _box > 0;
                _facts.Coins = _coins;
                _facts.RequiredQuestCoins = 500;
                _facts.RemainingQuestCoins = 500 - _paid;
                _facts.IsQuestComplete = IsDone;
                _facts.ForageSpots = 2;
                _facts.GrowingCrops = 0;
                _facts.DryCrops = 0;
                _facts.DryHere = 0;
                _facts.RipeCrops = 0;
                _facts.PromisingCrops = _crops.Count;
                _facts.ClearRipeningCoins();
                _facts.ProduceInBag = _bag[0] + _bag[1] + _bag[2] + _bag[3] + _goods;
                _facts.IncomingCoins = _box + _goods * GoodsPrice + _bag[0] * s_sellPrice[0] + _bag[1] * s_sellPrice[1];
                for (int i = 0; i < s_required.Length; i++)
                {
                    bool isCrop = i < s_seedPrice.Length;
                    GuideQuestEntry entry = _facts.GetEntry(i);
                    entry.Required = s_required[i];
                    entry.Delivered = _delivered[i];
                    entry.InBag = _bag[i];
                    entry.HasRoom = true;
                    entry.HasSeedRoom = true;
                    entry.Ripe = 0;
                    entry.Growing = 0;
                    entry.ClearRipening();
                    entry.Seeds = isCrop ? _seeds[i] : 0;
                    entry.SeedPrice = isCrop ? s_seedPrice[i] : 0;
                    entry.DaysLeft = DaysPerSeason + 1 - Day - (isCrop ? s_daysToGrow[i] : 0);
                    entry.CanRipen = isCrop && entry.DaysLeft >= 0;
                    entry.WildTarget = isCrop ? GuideTarget.None : i == Minnow ? GuideTarget.FishingWater : GuideTarget.ForageSpot;
                }

                _facts.GetEntry(Minnow).IsFoundNow = !_skipsWild;
                _facts.GetEntry(Clover).IsFoundNow = !_skipsWild && (_clovers[Village] > 0 || (_clovers[Farm] > 0 && IsOnTheWay(Farm)));
                foreach (Crop crop in _crops)
                {
                    GuideQuestEntry entry = _facts.GetEntry(crop.Kind);
                    int days = Math.Max(0, s_daysToGrow[crop.Kind] - crop.Grown);
                    _facts.AddRipeningCoins(days, s_sellPrice[crop.Kind]);
                    entry.AddRipening(days, 1);
                    if (crop.IsRipe)
                    {
                        _facts.RipeCrops++;
                        entry.Ripe++;
                        continue;
                    }

                    _facts.GrowingCrops++;
                    _facts.DryCrops += crop.IsWatered ? 0 : 1;
                    _facts.DryHere += !crop.IsWatered && crop.Region == _here ? 1 : 0;
                    entry.Growing++;
                }
            }
        }

        private sealed class Crop
        {
            public int Kind { get; set; }

            public int Region { get; set; }

            public int Grown { get; set; }

            public bool IsWatered { get; set; }

            public bool IsRipe => Grown >= s_daysToGrow[Kind];
        }
    }
}
