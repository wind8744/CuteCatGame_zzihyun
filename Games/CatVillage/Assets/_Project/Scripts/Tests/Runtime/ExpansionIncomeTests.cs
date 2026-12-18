using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 넓히기의 단계마다 하루 수입을 실제 주인들 (밭, 축사, 공방, 일꾼, 가게, 출하, 잠) 로 잰다 (M11b S17). 종이 계산은 EditMode 의 EconomyLadderTests 다.
    /// 하루: 거두고 → 씨앗을 사 심고 물 주고 → 축사에서 줍고 돌보고 → 공방에서 꺼내고 넣고 → 전부 출하하고 잔다. 걷지 않는다 (조작은 ExpandedDayTests 가 잰다).
    /// 한 해를 도는 실측은 환경 변수 CATVILLAGE_MEASURE_DIR 이 있을 때만 돌고, 날마다의 값을 그 폴더의 income.csv 에 적는다.
    /// </summary>
    public sealed class ExpansionIncomeTests : SceneTestBase
    {
        private const string MeasureDirectoryVariable = "CATVILLAGE_MEASURE_DIR";
        private const string MeasureFileName = "income.csv";
        private const string FarmSectionId = "farm";
        private const string QuestSectionId = "quest";
        private const string RanchSectionId = "ranch";
        private const string VillageSpawnId = "Start";
        private const string FarmSpawnId = "FromVillage";
        private const string RanchSpawnId = "FromFarm";

        private const int FirstDay = 1;
        private const int YearDays = PlayModeTestHelpers.DaysPerSeason * GameCalendar.SeasonCount;
        private const int PlentyCoins = 200000;
        private const int MaxStackPerSeedOrder = 99;
        private const int MapColumns = 48;
        private const int MapRows = 32;

        // 한 해를 열여섯 번 돈다 (맥에서 약 36 분).
        private const int MeasureTimeoutMilliseconds = 7200000;

        // 끝 단계의 종이 값 (B1.1): 여름 밭 48 칸 (토마토, 하루 17.5) 과 축사·공방. 일꾼 셋의 일당은 30 + 60 + 50 이다.
        private const int FullLevel = 2;
        private const int PaperSummerFarm = 840;
        private const int PaperRanch = 1180;
        private const int MaxWages = PlayModeTestHelpers.WaterWage + PlayModeTestHelpers.RanchWage + PlayModeTestHelpers.AtelierWage;
        private const int SettleDays = 4;
        private const int MeasuredDays = 4;

        // 단계 하나의 실측: 밭, 축사, 공방의 단계. 사다리의 순서대로다 (집은 수입을 바꾸지 않는다).
        private static readonly Vector3Int[] s_stages =
        {
            new Vector3Int(0, 0, 0), new Vector3Int(1, 0, 0), new Vector3Int(1, 1, 0), new Vector3Int(1, 1, 1),
            new Vector3Int(2, 1, 1), new Vector3Int(2, 2, 1), new Vector3Int(2, 2, 2), new Vector3Int(2, 1, 2),
        };

        // 손으로만 하는가, 일꾼 셋 (물, 목장, 공방) 을 두는가.
        private static readonly bool[] s_hires = { false, true };

        private readonly Vector2Int _start = new Vector2Int(1, 4);
        private readonly Dictionary<string, List<Vector2Int>> _soil = new Dictionary<string, List<Vector2Int>>();
        private ItemCatalog _catalog;

        // 하루의 값: 밭에서 난 것과 목장에서 난 것을 판 값, 씨앗에 쓴 값, 일당.
        private int _farmSales;
        private int _ranchSales;
        private int _seedCost;
        private int _wages;

        // 하루 동안 찬 가방 칸의 최고치.
        private int _maxFilledSlots;

        [UnityTest]
        [Timeout(MeasureTimeoutMilliseconds)]
        public IEnumerator Measure_OneYearOfEveryStage_WritesEveryDay()
        {
            string directory = Environment.GetEnvironmentVariable(MeasureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore("환경 변수 " + MeasureDirectoryVariable + " 이 없다");
            }

            // 줄 하나: 밭, 축사, 공방의 단계, 일꾼 (0·1), 날, 계절, 날씨, 밭에서 난 것을 판 값, 씨앗 값, 목장에서 난 것을 판 값, 일당, 아침의 상자, 가방의 찬 칸, 재화.
            string path = Path.Combine(directory, MeasureFileName);
            foreach (Vector3Int stage in s_stages)
            {
                foreach (bool isHired in s_hires)
                {
                    yield return LoadStage(stage, isHired, FirstDay);
                    for (int i = 0; i < YearDays; i++)
                    {
                        int day = Cycle.Day;
                        int crate = Work.CrateCount;
                        yield return LiveOneDay(isHired);
                        File.AppendAllText(path, string.Join(
                            ",", stage.x, stage.y, stage.z, isHired ? 1 : 0, day, Seasons.GetSeason(day), Seasons.GetWeather(day), _farmSales,
                            _seedCost, _ranchSales, _wages, crate, _maxFilledSlots, Economy.Coins) + "\n");
                    }
                }
            }
        }

        // 끝 단계의 여름 여드레: 앞의 나흘은 밭과 설비가 차기를 기다리고 (토마토 나흘, 숙성 이틀 밤), 뒤의 나흘을 종이와 견준다 (거두기 한 번, 숙성 두 번이 꼭 들어간다).
        // 일꾼 셋을 두면 판 값은 같고 일당만 빠진다.
        [UnityTest]
        public IEnumerator EndStage_FourSummerDays_EarnWhatThePaperSays([ValueSource(nameof(s_hires))] bool isHired)
        {
            yield return LoadStage(new Vector3Int(FullLevel, FullLevel, FullLevel), isHired, PlayModeTestHelpers.FirstSummerDay);
            for (int i = 0; i < SettleDays; i++)
            {
                yield return LiveOneDay(isHired);
            }

            int farm = 0;
            int ranch = 0;
            int wages = 0;
            for (int i = 0; i < MeasuredDays; i++)
            {
                yield return LiveOneDay(isHired);
                farm += _farmSales - _seedCost;
                ranch += _ranchSales;
                wages += _wages;
            }

            TestContext.Out.WriteLine(
                "끝 단계의 여름 나흘 (일꾼 " + (isHired ? "셋" : "없음") + "): 하루에 밭 " + farm / MeasuredDays + ", 축사·공방 " + ranch / MeasuredDays
                + ", 일당 " + wages / MeasuredDays);
            Assert.AreEqual(PaperSummerFarm * MeasuredDays, farm, "밭의 나흘 (토마토 48 칸의 거두기 한 번)");
            Assert.AreEqual(PaperRanch * MeasuredDays, ranch, "축사와 공방의 나흘");
            Assert.That(wages, isHired ? Is.InRange(1, MaxWages * MeasuredDays) : Is.EqualTo(0), "일당의 나흘");
        }

        // ------------------------------------------------------------------ 하루

        private IEnumerator LoadStage(Vector3Int stage, bool isHired, int day)
        {
            string[] jobs = isHired
                ? new[]
                {
                    PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.WaterJobId, MochiId, 0, 0),
                    PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.RanchJobId, NabiId, 0, 0),
                    PlayModeTestHelpers.WorkJobJson(
                        PlayModeTestHelpers.AtelierJobId, stage.z > 0 ? KkamiId : string.Empty, 0, 0),
                }
                : null;

            // [정지] 로 돈다: 시각이 흐르지 않고, 창과 페이드만 실제 시간이다.
            yield return LoadWork(
                true, PlayModeTestHelpers.HomeRegionId, _start, day,
                PlayModeTestHelpers.InventoryJson(Inventory.NoSelection, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, 1)),
                PlayModeTestHelpers.EconomyJson(PlentyCoins), null, PlayModeTestHelpers.WorkJson(jobs),
                QuestSectionId, PlayModeTestHelpers.CompletedQuestJson(FirstDay),
                FarmSectionId, PlayModeTestHelpers.FarmLevelJson(stage.x, 0),
                RanchSectionId, PlayModeTestHelpers.RanchLevelJson(stage.y),
                PlayModeTestHelpers.AtelierSectionId, PlayModeTestHelpers.AtelierJson(stage.z));
            Application.targetFrameRate = -1;
            _catalog = PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>();
            Assert.AreEqual(stage, new Vector3Int(Farm.Level, Ranch.Level, Atelier.Level), "전제: 밭, 축사, 공방의 단계");

            // 빈 밭에서 할 일이 있는 칸이 흙이다 (갈기).
            _soil.Clear();
            foreach (string regionId in new[] { PlayModeTestHelpers.VillageRegionId, PlayModeTestHelpers.FarmRegionId })
            {
                Enter(regionId);
                var cells = new List<Vector2Int>();
                for (int y = 0; y < MapRows; y++)
                {
                    for (int x = 0; x < MapColumns; x++)
                    {
                        var cell = new Vector2Int(x, y);
                        if (Farm.GetAction(cell) == FarmAction.Till)
                        {
                            cells.Add(cell);
                        }
                    }
                }

                _soil.Add(regionId, cells);
            }
        }

        // 그 날의 일을 다 하고 잔다. 끝나면 다음 날 아침이고, 이 날의 값이 필드에 남는다.
        private IEnumerator LiveOneDay(bool isHired)
        {
            _maxFilledSlots = 0;
            if (isHired)
            {
                Work.TakeAll();
                NoteBag();
                Assert.AreEqual(0, Work.CrateCount, "가방에 자리가 없어 받는 상자를 다 비우지 못했다");
            }

            int coins = Economy.Coins;
            WorkTheField();
            _seedCost = coins - Economy.Coins;
            WorkTheRanch();
            NoteBag();

            if (Bag.SelectedIndex != Inventory.NoSelection)
            {
                TapSlot(Bag.SelectedIndex);
            }

            _farmSales = 0;
            _ranchSales = 0;
            for (int i = 0; i < Bag.SlotCount; i++)
            {
                if (Bag.GetCount(i) == 0 || !_catalog.TryGetItem(Bag.GetItemId(i), out ItemDefinition item) || item.Kind != ItemKind.Produce)
                {
                    continue;
                }

                int value = item.SellPrice * Bag.GetCount(i);
                if (IsCrop(item))
                {
                    _farmSales += value;
                }
                else
                {
                    _ranchSales += value;
                }
            }

            RequestShip();
            coins = Economy.Coins;
            yield return Sleep();
            _wages = coins + _farmSales + _ranchSales - Economy.Coins;
            Assert.GreaterOrEqual(_wages, 0, "출하한 값보다 많이 벌었다 (" + Cycle.Day + " 일 아침)");
        }

        private void WorkTheField()
        {
            // 거두기가 먼저다: 빈 칸의 수를 알아야 씨앗을 산다.
            int empty = 0;
            foreach (KeyValuePair<string, List<Vector2Int>> field in _soil)
            {
                Enter(field.Key);
                foreach (Vector2Int cell in field.Value)
                {
                    if (Farm.GetAction(cell) == FarmAction.Harvest)
                    {
                        Assert.IsTrue(Farm.UseAt(cell), "거두지 못했다: " + cell);
                    }

                    empty += Farm.TryGetPlot(field.Key, cell, out FarmPlot plot) && plot.HasCrop ? 0 : 1;
                }
            }

            NoteBag();
            ItemDefinition seed = PickSeed();
            if (seed != null && empty > 0)
            {
                Assert.LessOrEqual(empty, MaxStackPerSeedOrder);
                RequestBuy(seed.Id, empty);
                Assert.AreEqual(empty, Bag.CountOf(seed.Id), "씨앗을 사지 못했다: " + seed.Id + ", " + Cycle.Day + " 일");
                SelectItem(seed.Id);
                NoteBag();
            }

            foreach (KeyValuePair<string, List<Vector2Int>> field in _soil)
            {
                Enter(field.Key);
                foreach (Vector2Int cell in field.Value)
                {
                    // 심을 것이 없으면 빈 흙은 그대로 둔다.
                    if (seed == null && !(Farm.TryGetPlot(field.Key, cell, out FarmPlot plot) && plot.HasCrop))
                    {
                        continue;
                    }

                    while (Farm.GetAction(cell) != FarmAction.None)
                    {
                        Assert.IsTrue(Farm.UseAt(cell), "밭일이 되지 않았다: " + cell);
                    }
                }
            }
        }

        private void WorkTheRanch()
        {
            Enter(PlayModeTestHelpers.RanchRegionId);
            for (int i = 0; i < Ranch.AnimalCount; i++)
            {
                if (Ranch.HasProduct(i))
                {
                    Assert.IsTrue(Ranch.Collect(i), "줍지 못했다: " + i);
                }

                if (!Ranch.IsTendedToday(i))
                {
                    Assert.IsTrue(Ranch.Tend(i), "돌보지 못했다: " + i);
                }
            }

            NoteBag();
            for (int station = 0; station < Atelier.StationCount; station++)
            {
                if (Atelier.CountReady(station) > 0)
                {
                    Assert.Greater(Atelier.Collect(station), 0, "꺼내지 못했다: " + station);
                }

                // 재료가 떨어지거나 빈 칸이 없으면 false 다 (재료가 없다는 안내만 뜬다).
                while (Atelier.Load(station))
                {
                }
            }
        }

        // 오늘 심어 계절 안에 (또는 이어서 자라는 다음 계절에) 거둘 수 있는 것 가운데 하루 이익이 가장 큰 씨앗. 없으면 null.
        private ItemDefinition PickSeed()
        {
            Season season = Seasons.GetSeason(Cycle.Day);
            ItemDefinition best = null;
            float bestProfit = 0f;
            for (int i = 0; i < _catalog.ItemCount; i++)
            {
                ItemDefinition seed = _catalog.GetItem(i);
                if (seed.Kind != ItemKind.Seed || !seed.Crop.CanGrowIn(season))
                {
                    continue;
                }

                // 다 자란 것은 계절이 바뀌는 아침에도 남는다. 거두는 날 바로 앞 아침까지 자라면 된다.
                CropDefinition crop = seed.Crop;
                int lastGrowingDay = Cycle.Day + crop.DaysToGrow - 1;
                if (Seasons.GetSeason(lastGrowingDay) != season && !crop.CanGrowIn(Seasons.GetSeason(lastGrowingDay)))
                {
                    continue;
                }

                float profit = (float)(crop.Produce.SellPrice * crop.HarvestCount - seed.BuyPrice) / crop.DaysToGrow;
                if (profit > bestProfit)
                {
                    best = seed;
                    bestProfit = profit;
                }
            }

            return best;
        }

        private bool IsCrop(ItemDefinition produce)
        {
            for (int i = 0; i < _catalog.ItemCount; i++)
            {
                ItemDefinition seed = _catalog.GetItem(i);
                if (seed.Kind == ItemKind.Seed && seed.Crop.Produce == produce)
                {
                    return true;
                }
            }

            return false;
        }

        private void NoteBag()
        {
            int filled = 0;
            for (int i = 0; i < Bag.SlotCount; i++)
            {
                filled += Bag.GetCount(i) > 0 ? 1 : 0;
            }

            _maxFilledSlots = Math.Max(_maxFilledSlots, filled);
        }

        private void Enter(string regionId)
        {
            string spawnId = regionId == PlayModeTestHelpers.VillageRegionId ? VillageSpawnId
                : regionId == PlayModeTestHelpers.FarmRegionId ? FarmSpawnId : RanchSpawnId;
            Assert.IsTrue(World.WarpTo(regionId, spawnId), "지역으로 가지 못했다: " + regionId);
        }
    }
}
