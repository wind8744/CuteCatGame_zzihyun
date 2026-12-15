using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 넓히기 사다리와 사슬의 경제 (M11 설계 §1-6·§2.2·§2.6, M11b-atelier.md B1.1). 값을 여기에 적지 않고 에셋 (아이템, 작물, 지도의 흙, 동물, 설비, 레시피,
    /// 넓히기의 값, 일당) 에서 읽어 하루 수입과 사다리를 다시 계산하고 기준 6 의 식들을 본다. 값 하나를 바꾸면 사다리 전체가 다시 검사된다.
    /// 하루 수입은 손으로 다 했을 때의 밭 + 축사 + 공방이다 (요리와 채집은 단계와 무관해 뺀다).
    /// </summary>
    public sealed class EconomyLadderTests
    {
        private const string DataFolder = "Assets/_Project/Data";
        private const string CatalogAssetPath = DataFolder + "/SO_ItemCatalog_Main.asset";
        private const string WorldAssetPath = DataFolder + "/SO_World_Main.asset";
        private const string SeasonAssetPath = DataFolder + "/SO_SeasonSettings_Main.asset";
        private const string RanchAssetPath = DataFolder + "/SO_RanchSettings_Main.asset";
        private const string AtelierAssetPath = DataFolder + "/SO_AtelierSettings_Main.asset";
        private const string ExpansionAssetPath = DataFolder + "/SO_ExpansionSettings_Main.asset";
        private const string DecorAssetPath = DataFolder + "/SO_DecorSettings_Main.asset";
        private const string CookingAssetPath = DataFolder + "/SO_CookingSettings_Main.asset";
        private const string WorkAssetPath = DataFolder + "/SO_WorkSettings_Main.asset";

        // 기준 6: 가공품의 배수, 요리의 배수, 넓히기 값이 직전 하루 수입의 며칠치인가, 공방 일당의 비, 끝 단계의 축사·공방 : 밭.
        private const double MinGoodsRatio = 1.7;
        private const double MaxGoodsRatio = 2.4;
        private const double MinDishRatio = 1.3;
        private const double MaxDishRatio = 1.6;
        private const double MinDaysOfIncome = 3.0;
        private const double MaxDaysOfIncome = 9.0;
        private const double MaxWageRatio = 0.35;
        private const double MinRanchToFarm = 0.6;
        private const double MaxRanchToFarm = 1.6;

        // 설계의 표 (B1.1) 의 사다리: 값의 순서와, 그때마다의 하루 수입 (반올림). 값을 바꾸면 이 두 줄과 그 문서의 표를 함께 고친다.
        private const double StartIncome = 623;
        private const double IncomeTolerance = 1.0;

        // 공방의 일 (S12 가 붙인다). 일의 목록에 없는 동안은 설계의 일당 (§2.5) 으로 셈한다. 붙으면 에셋의 일당을 쓴다.
        private const string AtelierJobId = "Atelier";
        private const int PlannedAtelierWage = 50;
        private const int JobCountBeforeAtelier = 3;

        private const string CheeseId = "Cheese";
        private const string AgedCheeseId = "AgedCheese";
        private const string CheeseOmeletId = "CheeseOmelet";
        private const string EggSaladId = "EggSalad";

        private static readonly Line[] s_lines = { Line.Farm, Line.Ranch, Line.Atelier };

        private ItemCatalog _catalog;
        private WorldDefinition _world;
        private SeasonSettings _seasons;
        private RanchSettings _ranch;
        private AtelierSettings _atelier;
        private ExpansionSettings _expansion;
        private DecorSettings _decor;
        private CookingSettings _cooking;
        private WorkSettings _work;

        private enum Line
        {
            Farm,
            Ranch,
            Atelier,
            Home,
        }

        [SetUp]
        public void LoadAssets()
        {
            _catalog = Load<ItemCatalog>(CatalogAssetPath);
            _world = Load<WorldDefinition>(WorldAssetPath);
            _seasons = Load<SeasonSettings>(SeasonAssetPath);
            _ranch = Load<RanchSettings>(RanchAssetPath);
            _atelier = Load<AtelierSettings>(AtelierAssetPath);
            _expansion = Load<ExpansionSettings>(ExpansionAssetPath);
            _decor = Load<DecorSettings>(DecorAssetPath);
            _cooking = Load<CookingSettings>(CookingAssetPath);
            _work = Load<WorkSettings>(WorkAssetPath);
        }

        [Test]
        public void Goods_SellPrice_IsAboutTwiceTheIngredient()
        {
            Assert.Greater(_atelier.StationCount, 0, "준비: 설비가 없다");
            for (int i = 0; i < _atelier.StationCount; i++)
            {
                StationDefinition station = _atelier.GetStation(i);
                double ratio = (double)station.Product.SellPrice / station.Ingredient.SellPrice;

                Print(station.Product.Id + ": " + station.Ingredient.SellPrice + " -> " + station.Product.SellPrice + " = x" + Format(ratio, "0.00"));
                Assert.That(ratio, Is.InRange(MinGoodsRatio, MaxGoodsRatio), station.Product.Id + " 의 값의 배수");
            }
        }

        [Test]
        public void Dishes_SellPrice_IsAboutOneAndAHalfOfIngredients()
        {
            Assert.Greater(_cooking.RecipeCount, 0, "준비: 레시피가 없다");
            for (int i = 0; i < _cooking.RecipeCount; i++)
            {
                RecipeDefinition recipe = _cooking.GetRecipe(i);
                int cost = IngredientValue(recipe);
                double ratio = (double)recipe.Result.SellPrice / cost;

                Print(recipe.Result.Id + ": " + cost + " -> " + recipe.Result.SellPrice + " = " + Format(ratio * 100.0, "0") + " %");
                Assert.That(ratio, Is.InRange(MinDishRatio, MaxDishRatio), recipe.Result.Id + " 의 값의 배수");
            }
        }

        // 사슬이 닫힌다: 새 요리 둘은 공방의 가공품 하나씩을 쓰고, 재료를 그냥 파는 것보다 낫다.
        [TestCase(CheeseOmeletId)]
        [TestCase(EggSaladId)]
        public void ChainDish_UsesOneGood_AndBeatsSellingIt(string dishId)
        {
            RecipeDefinition recipe = FindRecipe(dishId);
            int goods = 0;
            for (int line = 0; line < recipe.IngredientCount; line++)
            {
                if (IsGood(recipe.GetIngredient(line).Id))
                {
                    goods++;
                }
            }

            Assert.AreEqual(1, goods, dishId + " 이 쓰는 가공품의 가짓수");
            Assert.Greater(recipe.Result.SellPrice, IngredientValue(recipe), dishId + " 가 재료보다 싸다");
        }

        [Test]
        public void Cheese_EveryWayOfUsingIt_HasItsOwnReason()
        {
            // 치즈의 갈림 (§2.6): 그냥 팔기, 이틀 밤을 기다려 숙성, 달걀과 바로 오믈렛. 기다림이 더 벌고, 바로 쓰는 것도 파는 것보다 낫다.
            StationDefinition aging = null;
            for (int i = 0; i < _atelier.StationCount; i++)
            {
                if (_atelier.GetStation(i).Product.Id == AgedCheeseId)
                {
                    aging = _atelier.GetStation(i);
                }
            }

            Assert.IsTrue(aging != null && aging.Ingredient.Id == CheeseId, "준비: 치즈를 숙성하는 설비가 없다");
            int agingGain = aging.Product.SellPrice - aging.Ingredient.SellPrice;
            RecipeDefinition omelet = FindRecipe(CheeseOmeletId);
            int omeletGain = omelet.Result.SellPrice - IngredientValue(omelet);

            Print("치즈 하나: 숙성 +" + agingGain + " (" + aging.Nights + " 밤), 오믈렛 +" + omeletGain + " (바로)");
            Assert.Greater(omeletGain, 0, "오믈렛이 재료를 파는 것보다 못하다");
            Assert.Greater(agingGain, omeletGain, "기다리는 숙성이 바로 만드는 오믈렛보다 못하다");
            Assert.Greater(aging.Nights, 0, "숙성에 밤이 걸리지 않는다");
        }

        [Test]
        public void Expansion_Prices_AscendAndCostThreeToNineDaysOfIncome()
        {
            foreach (Line line in s_lines)
            {
                for (int level = 2; level <= LevelCount(line); level++)
                {
                    Assert.Greater(Price(line, level), Price(line, level - 1), line + " 의 " + level + " 단계의 값이 앞 단계보다 비싸지 않다");
                }
            }

            foreach (Step step in BuildLadder())
            {
                // 집은 수입을 늘리지 않는 꾸미기다. 며칠치인지는 표에만 찍고 기준에는 넣지 않는다 (§1-6 은 넓히기 세 줄이다).
                if (step.Line != Line.Home)
                {
                    Assert.That(step.Days, Is.InRange(MinDaysOfIncome, MaxDaysOfIncome), step.Name + " 의 값이 직전 하루 수입의 며칠치인가");
                    Assert.Greater(step.IncomeAfter, step.IncomeBefore, step.Name + " 를 사도 수입이 늘지 않는다");
                }
            }
        }

        [Test]
        public void Expansion_Ladder_MatchesTheDesignTable()
        {
            // B1.1 의 표: 사는 순서와 산 뒤의 하루 수입. 줄 사이의 순서는 값이 이끈다.
            string[] names = { "Farm 1", "Ranch 1", "Atelier 1", "Farm 2", "Home 1", "Ranch 2", "Atelier 2" };
            double[] incomes = { 846, 956, 1176, 1362, 1362, 1552, 2072 };

            Assert.AreEqual(StartIncome, Income(0, 0, 0), IncomeTolerance, "넓히기 전의 하루 수입");
            List<Step> ladder = BuildLadder();
            PrintLadder(ladder);

            Assert.AreEqual(names.Length, ladder.Count, "사다리의 칸의 수");
            for (int i = 0; i < names.Length; i++)
            {
                Assert.AreEqual(names[i], ladder[i].Name, "사다리의 순서: " + i);
                Assert.AreEqual(incomes[i], ladder[i].IncomeAfter, IncomeTolerance, names[i] + " 를 산 뒤의 하루 수입");
            }
        }

        [Test]
        public void AtelierWage_WhenTheJobFirstOpens_IsUnderAThirdOrSoOfTheAddedValue()
        {
            int wage = AtelierWage();

            // 공방은 축사를 넓히지 않고도 지을 수 있다. 축사의 단계마다 본다.
            for (int ranchLevel = 0; ranchLevel <= _ranch.GetAnimalLevel(_ranch.AnimalCount - 1); ranchLevel++)
            {
                double added = RanchIncome(ranchLevel, 1, true) - RanchIncome(ranchLevel, 0, true);
                Print("축사 " + ranchLevel + " 단계, 공방 1 단계: 부가가치 " + Format(added, "0") + ", 일당 " + wage + " = " + Format(wage / added * 100.0, "0") + " %");
                Assert.Greater(added, 0.0, "공방 일꾼이 더하는 값이 없다");
                Assert.LessOrEqual(wage / added, MaxWageRatio, "축사 " + ranchLevel + " 단계에서 공방 일꾼의 일당의 비");
            }
        }

        [Test]
        public void FullyExpanded_RanchAndFarm_StayComparable()
        {
            double farm = FarmIncome(LevelCount(Line.Farm));
            double ranch = RanchIncome(LevelCount(Line.Ranch), LevelCount(Line.Atelier), false);

            Print("끝 단계: 밭 " + Format(farm, "0") + " : 축사·공방 " + Format(ranch, "0") + " = 1 : " + Format(ranch / farm, "0.00"));
            Assert.That(ranch / farm, Is.InRange(MinRanchToFarm, MaxRanchToFarm), "끝 단계의 축사·공방 수입 / 밭 수입");
        }

        // ------------------------------------------------------------------ 하루 수입

        private double Income(int farmLevel, int ranchLevel, int atelierLevel)
        {
            return FarmIncome(farmLevel) + RanchIncome(ranchLevel, atelierLevel, false);
        }

        // 밭: 열린 흙 칸 × 칸당 하루 이익의 네 계절 평균.
        private double FarmIncome(int farmLevel)
        {
            double sum = 0.0;
            for (int season = 0; season < GameCalendar.SeasonCount; season++)
            {
                sum += BestPlotIncome((Season)season);
            }

            return _world.GetSoilCellCount(farmLevel) * sum / GameCalendar.SeasonCount;
        }

        // 그 계절의 가장 나은 작물: (판 값 - 씨앗 값) × 계절 안에 들어가는 거두기의 수 / 계절의 날 수. 계절이 바뀌면 심은 것은 거두지 못한다.
        private double BestPlotIncome(Season season)
        {
            double best = 0.0;
            for (int i = 0; i < _catalog.ItemCount; i++)
            {
                ItemDefinition seed = _catalog.GetItem(i);
                if (seed.Kind != ItemKind.Seed || !seed.Crop.CanGrowIn(season))
                {
                    continue;
                }

                CropDefinition crop = seed.Crop;
                int harvests = _seasons.DaysPerSeason / crop.DaysToGrow;
                int profit = crop.Produce.SellPrice * crop.HarvestCount - seed.BuyPrice;
                best = Math.Max(best, (double)harvests * profit / _seasons.DaysPerSeason);
            }

            Assert.Greater(best, 0.0, season + " 에 남는 작물이 없다");
            return best;
        }

        // 축사와 공방: 동물마다 하루 하나. 설비는 칸 / 밤만큼을 날마다 바꾸고, 앞 설비의 가공품이 뒤 설비의 재료가 된다 (에셋의 순서). 남은 것은 그대로 판다.
        // onlyWorkerLoads 면 일꾼이 넣는 설비만 돈다 (일꾼의 부가가치).
        private double RanchIncome(int ranchLevel, int atelierLevel, bool onlyWorkerLoads)
        {
            var perDay = new Dictionary<ItemDefinition, double>();
            int animals = _ranch.GetAnimalCount(ranchLevel);
            for (int i = 0; i < animals; i++)
            {
                Add(perDay, _ranch.GetAnimal(i).Product, 1.0);
            }

            for (int i = 0; i < _atelier.StationCount; i++)
            {
                StationDefinition station = _atelier.GetStation(i);
                if (onlyWorkerLoads && !station.WorkerLoads)
                {
                    continue;
                }

                perDay.TryGetValue(station.Ingredient, out double available);
                double made = Math.Min(available, (double)station.GetSlotCount(atelierLevel) / station.Nights);
                Add(perDay, station.Ingredient, -made);
                Add(perDay, station.Product, made);
            }

            double income = 0.0;
            foreach (KeyValuePair<ItemDefinition, double> pair in perDay)
            {
                income += pair.Key.SellPrice * pair.Value;
            }

            return income;
        }

        private static void Add(Dictionary<ItemDefinition, double> perDay, ItemDefinition item, double amount)
        {
            perDay.TryGetValue(item, out double before);
            perDay[item] = before + amount;
        }

        // ------------------------------------------------------------------ 사다리

        // 넓히기 세 줄의 단계와 집을 값의 순서로 놓고, 하나씩 사며 하루 수입을 다시 셈한다. 값이 같으면 수입을 늘리는 것이 먼저다.
        private List<Step> BuildLadder()
        {
            var steps = new List<Step>();
            foreach (Line line in s_lines)
            {
                for (int level = 1; level <= LevelCount(line); level++)
                {
                    steps.Add(new Step(line, level, Price(line, level)));
                }
            }

            steps.Add(new Step(Line.Home, 1, _decor.ExpansionPrice));
            steps.Sort((a, b) => a.Price != b.Price ? a.Price.CompareTo(b.Price) : a.Line.CompareTo(b.Line));

            var levels = new int[(int)Line.Home + 1];
            foreach (Step step in steps)
            {
                step.IncomeBefore = Income(levels[(int)Line.Farm], levels[(int)Line.Ranch], levels[(int)Line.Atelier]);
                Assert.AreEqual(levels[(int)step.Line] + 1, step.Level, step.Name + " 가 앞 단계보다 먼저 온다");
                levels[(int)step.Line] = step.Level;
                step.IncomeAfter = Income(levels[(int)Line.Farm], levels[(int)Line.Ranch], levels[(int)Line.Atelier]);
            }

            return steps;
        }

        private int LevelCount(Line line)
        {
            switch (line)
            {
                case Line.Farm:
                    return _expansion.FarmLevelCount;
                case Line.Ranch:
                    return _expansion.RanchLevelCount;
                case Line.Atelier:
                    return _expansion.AtelierLevelCount;
                default:
                    throw new ArgumentOutOfRangeException(nameof(line));
            }
        }

        private int Price(Line line, int level)
        {
            switch (line)
            {
                case Line.Farm:
                    return _expansion.GetFarmPrice(level);
                case Line.Ranch:
                    return _expansion.GetRanchPrice(level);
                case Line.Atelier:
                    return _expansion.GetAtelierPrice(level);
                default:
                    throw new ArgumentOutOfRangeException(nameof(line));
            }
        }

        private int AtelierWage()
        {
            for (int i = 0; i < _work.JobCount; i++)
            {
                if (_work.GetJobId(i) == AtelierJobId)
                {
                    return _work.GetWage(i);
                }
            }

            // 일이 늘었는데 이 이름이 없으면 계획의 일당으로 조용히 넘어가지 않는다.
            Assert.AreEqual(JobCountBeforeAtelier, _work.JobCount, "넷째 일이 생겼는데 id 가 " + AtelierJobId + " 이 아니다");
            return PlannedAtelierWage;
        }

        // ------------------------------------------------------------------ 레시피

        private RecipeDefinition FindRecipe(string dishId)
        {
            for (int i = 0; i < _cooking.RecipeCount; i++)
            {
                if (_cooking.GetRecipe(i).Result.Id == dishId)
                {
                    return _cooking.GetRecipe(i);
                }
            }

            Assert.Fail("레시피가 없다: " + dishId);
            return null;
        }

        private bool IsGood(string itemId)
        {
            for (int i = 0; i < _atelier.StationCount; i++)
            {
                if (_atelier.GetStation(i).Product.Id == itemId)
                {
                    return true;
                }
            }

            return false;
        }

        private static int IngredientValue(RecipeDefinition recipe)
        {
            int value = 0;
            for (int line = 0; line < recipe.IngredientCount; line++)
            {
                value += recipe.GetIngredient(line).SellPrice * recipe.GetCount(line);
            }

            Assert.Greater(value, 0, recipe.name + " 의 재료 값");
            return value;
        }

        // ------------------------------------------------------------------ 출력

        private void PrintLadder(List<Step> ladder)
        {
            var text = new StringBuilder("넓히기 | 값 | 직전 수입 | 며칠치 | 산 뒤 수입 | 본전\n");
            double days = 0.0;
            int total = 0;
            foreach (Step step in ladder)
            {
                double gain = step.IncomeAfter - step.IncomeBefore;
                days += step.Days;
                total += step.Price;
                text.Append(step.Name).Append(" | ").Append(step.Price).Append(" | ").Append(Format(step.IncomeBefore, "0")).Append(" | ")
                    .Append(Format(step.Days, "0.0")).Append(" | ").Append(Format(step.IncomeAfter, "0")).Append(" | ")
                    .Append(gain > 0.0 ? Format(step.Price / gain, "0.0") : "-").Append('\n');
            }

            text.Append("합 | ").Append(total).Append(" | | ").Append(Format(days, "0.0"));
            Print(text.ToString());
        }

        private static void Print(string text)
        {
            TestContext.Out.WriteLine(text);
        }

        private static string Format(double value, string format)
        {
            return value.ToString(format, CultureInfo.InvariantCulture);
        }

        private static T Load<T>(string path)
            where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsTrue(asset != null, "에셋이 없다: " + path);
            return asset;
        }

        // 사다리의 한 칸.
        private sealed class Step
        {
            internal Step(Line line, int level, int price)
            {
                Line = line;
                Level = level;
                Price = price;
            }

            internal Line Line { get; }
            internal int Level { get; }
            internal int Price { get; }
            internal double IncomeBefore { get; set; }
            internal double IncomeAfter { get; set; }
            internal string Name => Line + " " + Level.ToString(CultureInfo.InvariantCulture);
            internal double Days => Price / IncomeBefore;
        }
    }
}
