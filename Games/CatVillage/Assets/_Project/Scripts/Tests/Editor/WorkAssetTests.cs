using System;
using System.Globalization;
using UnityEditor;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 빌더가 만든 일꾼의 에셋이 제품 결정의 표와 맞는지 확인한다.
    /// 값의 원본은 빌더의 표다. 여기가 깨지면 에셋이 아니라 빌더를 고치고 다시 돌린다.
    /// 채집 일꾼의 하루치는 주사위를 따로 돌려 얻은 표와 글자 그대로 견준다 (런타임의 같은 함수로 다시 계산하지 않는다).
    /// </summary>
    public sealed class WorkAssetTests
    {
        private const string DataFolder = "Assets/_Project/Data";
        private const string SettingsAssetPath = DataFolder + "/SO_WorkSettings_Main.asset";
        private const string WildSettingsAssetPath = DataFolder + "/SO_WildSettings_Main.asset";
        private const string SeasonSettingsAssetPath = DataFolder + "/SO_SeasonSettings_Main.asset";
        private const string RanchSettingsAssetPath = DataFolder + "/SO_RanchSettings_Main.asset";
        private const string CatalogAssetPath = DataFolder + "/SO_ItemCatalog_Main.asset";

        private const int MinFriendshipLevel = 2;
        private const int WorkerCount = 3;
        private const string MochiId = "Mochi";
        private const string NabiId = "Nabi";
        private const string KkamiId = "Kkami";

        // 에셋에 든 일: 물 주기 하나.
        private const int JobCount = 1;
        private const string WaterJobId = "Water";
        private const int WaterWage = 30;
        private const int MaxWage = 999;
        private const int NoJobIndex = -1;

        // 받는 상자: 자고 끈 뒤 상한(사흘)까지 비우면 아침이 넷이고, 아침마다 채집 자리 열과 동물 셋이다.
        private const int CrateCapacity = 60;
        private const int MaxAwayDays = 3;
        private const int FourMorningsOfHaul = 52;

        // 채집 일꾼의 하루치: 앞의 여섯 자리가 물고기, 뒤의 넷이 마을의 채집 자리다.
        private const int GatherSlotCount = 10;
        private const int FishSlotCount = 6;
        private const int MinHaul = 6;
        private const int MaxHaul = 10;

        private const int DaysPerSeason = 28;
        private const int FirstYearDays = 112;
        private const int ThirdDay = 3;
        private const int FirstSummerDay = 29;
        private const int FirstAutumnDay = 57;
        private const int FirstWinterDay = 85;

        private const string MinnowId = "Minnow";
        private const string CarpId = "Carp";
        private const string CatfishId = "Catfish";
        private const string TroutId = "Trout";
        private const string SmeltId = "Smelt";
        private const string DandelionId = "Dandelion";
        private const string CloverId = "Clover";
        private const string BerryId = "Berry";
        private const string AcornId = "Acorn";
        private const string MushroomId = "Mushroom";
        private const string PineconeId = "Pinecone";

        // 나지 않은 자리.
        private const string Nothing = "";

        [Test]
        public void Settings_Exists_WithMinLevelTwoAndWorkersInRosterOrder()
        {
            WorkSettings settings = LoadSettings();

            Assert.AreEqual(MinFriendshipLevel, settings.MinFriendshipLevel, "호감도의 문턱");
            Assert.AreEqual(WorkerCount, settings.WorkerCount, "주민의 수");
            Assert.AreEqual(MochiId, settings.GetWorkerId(0));
            Assert.AreEqual(NabiId, settings.GetWorkerId(1));
            Assert.AreEqual(KkamiId, settings.GetWorkerId(2));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetWorkerId(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetWorkerId(WorkerCount));
        }

        [Test]
        public void Settings_Jobs_MatchDesignTable()
        {
            WorkSettings settings = LoadSettings();

            Assert.AreEqual(JobCount, settings.JobCount, "일의 수");
            Assert.AreEqual(WorkJob.Water, settings.GetJob(0), "일 0 의 종류");
            Assert.AreEqual(WaterWage, settings.GetWage(0), "일 0 의 일당");
            Assert.AreEqual(WaterJobId, settings.GetJobId(0), "일 0 의 id");
            Assert.AreEqual(0, settings.IndexOfJob(WorkJob.Water), "물 주기의 번호");
            Assert.AreEqual(NoJobIndex, settings.IndexOfJob(WorkJob.Ranch), "목록에 없는 일의 번호");

            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetJob(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetJob(JobCount));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetWage(JobCount));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetJobId(JobCount));
        }

        [Test]
        public void Settings_Wages_ArePositiveAndAtMost999()
        {
            WorkSettings settings = LoadSettings();

            Assert.Greater(settings.JobCount, 0, "일이 하나도 없다");
            for (int i = 0; i < settings.JobCount; i++)
            {
                Assert.GreaterOrEqual(settings.GetWage(i), 1, "일 " + Text(i) + " 의 일당");
                Assert.LessOrEqual(settings.GetWage(i), MaxWage, "일 " + Text(i) + " 의 일당");
            }
        }

        [Test]
        public void Settings_CrateCapacity_HoldsFourMorningsOfHaul()
        {
            WorkSettings settings = LoadSettings();
            var ranch = AssetDatabase.LoadAssetAtPath<RanchSettings>(RanchSettingsAssetPath);
            Assert.IsTrue(ranch != null, "에셋이 없다: " + RanchSettingsAssetPath);

            int haul = (MaxAwayDays + 1) * (settings.GatherSlotCount + ranch.AnimalCount);

            Assert.AreEqual(CrateCapacity, settings.CrateCapacity, "받는 상자의 상한");
            Assert.AreEqual(FourMorningsOfHaul, haul, "네 아침의 하루치");
            Assert.GreaterOrEqual(settings.CrateCapacity, haul, "자고 끈 뒤 사흘을 비우면 빈 상자가 넘친다");
        }

        [Test]
        public void Settings_GatherSlots_AreSixFishThenFourSpots()
        {
            WorkSettings settings = LoadSettings();
            string[] fishIds = { MinnowId, CarpId, CatfishId, TroutId, SmeltId };

            Assert.AreEqual(GatherSlotCount, settings.GatherSlotCount, "하루치 자리의 수");
            for (int slot = 0; slot < FishSlotCount; slot++)
            {
                ItemDefinition item = settings.GetGatherItem(slot, ThirdDay, Season.Spring);
                Assert.IsTrue(item != null, "물고기가 없다: 자리 " + Text(slot));
                Assert.Contains(item.Id, fishIds, "물고기가 아니다: 자리 " + Text(slot));
            }
        }

        [Test]
        public void GatherItem_DayThree_MatchesIndependentTable()
        {
            string[] expected =
            {
                MinnowId, CarpId, MinnowId, MinnowId, MinnowId, MinnowId, DandelionId, DandelionId, CloverId, Nothing,
            };

            AssertHaul(LoadSettings(), ThirdDay, Season.Spring, expected);
        }

        [Test]
        public void GatherItem_ForageSlots_AreTheVillageSpotsOfThatDay()
        {
            WorkSettings settings = LoadSettings();
            var wild = AssetDatabase.LoadAssetAtPath<WildSettings>(WildSettingsAssetPath);
            Assert.IsTrue(wild != null, "에셋이 없다: " + WildSettingsAssetPath);

            // 같은 표다: 채집 일꾼의 뒤쪽 자리는 그날 마을의 채집 자리 0~3 에 난 것 그대로다.
            for (int day = 1; day <= DaysPerSeason; day++)
            {
                for (int slot = FishSlotCount; slot < GatherSlotCount; slot++)
                {
                    ItemDefinition expected = wild.GetForageItem(slot - FishSlotCount, day, Season.Spring);
                    ItemDefinition actual = settings.GetGatherItem(slot, day, Season.Spring);
                    Assert.AreSame(expected, actual, "날 " + Text(day) + " 의 자리 " + Text(slot));
                }
            }
        }

        [Test]
        public void GatherItem_FirstDayOfEachLaterSeason_MatchesIndependentTable()
        {
            WorkSettings settings = LoadSettings();
            string[] summer =
            {
                MinnowId, MinnowId, CatfishId, MinnowId, CatfishId, MinnowId, BerryId, CloverId, Nothing, BerryId,
            };
            string[] autumn =
            {
                MinnowId, MinnowId, MinnowId, MinnowId, TroutId, CarpId, Nothing, AcornId, Nothing, MushroomId,
            };
            string[] winter =
            {
                SmeltId, SmeltId, SmeltId, SmeltId, SmeltId, SmeltId, PineconeId, MushroomId, Nothing, Nothing,
            };

            AssertHaul(settings, FirstSummerDay, Season.Summer, summer);
            AssertHaul(settings, FirstAutumnDay, Season.Autumn, autumn);
            AssertHaul(settings, FirstWinterDay, Season.Winter, winter);
        }

        [Test]
        public void GatherItem_EveryDayOfFirstYear_BringsSixToTenAndFishSlotsAreNeverEmpty()
        {
            WorkSettings settings = LoadSettings();
            SeasonSettings seasons = LoadSeasonSettings();

            int fewest = int.MaxValue;
            int most = 0;
            for (int day = 1; day <= FirstYearDays; day++)
            {
                Season season = seasons.GetSeason(day);
                int haul = 0;
                for (int slot = 0; slot < GatherSlotCount; slot++)
                {
                    ItemDefinition item = settings.GetGatherItem(slot, day, season);
                    if (item != null)
                    {
                        haul++;
                    }
                    else
                    {
                        Assert.GreaterOrEqual(slot, FishSlotCount, "물고기의 자리가 비었다: 날 " + Text(day) + " 의 자리 " + Text(slot));
                    }
                }

                fewest = Math.Min(fewest, haul);
                most = Math.Max(most, haul);
            }

            Assert.AreEqual(MinHaul, fewest, "하루치가 가장 적은 날의 수");
            Assert.AreEqual(MaxHaul, most, "하루치가 가장 많은 날의 수");
        }

        [Test]
        public void GatherItem_OutOfRangeSlot_ReturnsNull()
        {
            WorkSettings settings = LoadSettings();

            Assert.IsTrue(settings.GetGatherItem(-1, ThirdDay, Season.Spring) == null, "자리 -1");
            Assert.IsTrue(settings.GetGatherItem(GatherSlotCount, ThirdDay, Season.Spring) == null, "자리 10");
        }

        [Test]
        public void GatherItem_EveryItemOfFirstYear_IsProduceInCatalog()
        {
            WorkSettings settings = LoadSettings();
            SeasonSettings seasons = LoadSeasonSettings();
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogAssetPath);
            Assert.IsTrue(catalog != null, "에셋이 없다: " + CatalogAssetPath);

            for (int day = 1; day <= FirstYearDays; day++)
            {
                Season season = seasons.GetSeason(day);
                for (int slot = 0; slot < GatherSlotCount; slot++)
                {
                    ItemDefinition item = settings.GetGatherItem(slot, day, season);
                    if (item == null)
                    {
                        continue;
                    }

                    // 상자의 것은 가방을 거쳐 출하·선물·요리에 쓴다. 카탈로그에 있는 수확물이어야 한다.
                    Assert.AreEqual(ItemKind.Produce, item.Kind, item.Id + " 의 종류");
                    Assert.IsTrue(catalog.TryGetItem(item.Id, out ItemDefinition found), "카탈로그에 없는 아이템이다: " + item.Id);
                    Assert.AreSame(item, found, "카탈로그의 것과 다른 에셋이다: " + item.Id);
                }
            }
        }

        // 그날의 자리 0 부터의 id 가 표와 글자 그대로 같은지 본다. 나지 않은 자리는 빈 글자다.
        private static void AssertHaul(WorkSettings settings, int day, Season season, string[] expected)
        {
            Assert.AreEqual(GatherSlotCount, expected.Length, "준비: 표의 자리 수");
            Assert.AreEqual(season, LoadSeasonSettings().GetSeason(day), "준비: 날 " + Text(day) + " 의 계절");
            for (int slot = 0; slot < expected.Length; slot++)
            {
                ItemDefinition item = settings.GetGatherItem(slot, day, season);
                string actual = item != null ? item.Id : Nothing;
                Assert.AreEqual(expected[slot], actual, "날 " + Text(day) + " 의 자리 " + Text(slot));
            }
        }

        private static WorkSettings LoadSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<WorkSettings>(SettingsAssetPath);
            Assert.IsTrue(settings != null, "에셋이 없다: " + SettingsAssetPath);
            return settings;
        }

        private static SeasonSettings LoadSeasonSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<SeasonSettings>(SeasonSettingsAssetPath);
            Assert.IsTrue(settings != null, "에셋이 없다: " + SeasonSettingsAssetPath);
            return settings;
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
