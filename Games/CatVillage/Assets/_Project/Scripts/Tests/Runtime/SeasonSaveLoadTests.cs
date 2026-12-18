using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 계절과 날씨가 저장에 새 상태를 더하지 않는지 Game 씬에서 확인한다: 저장은 계절과 무관한 열 섹션뿐이고, 계절이 생기기 전의 저장이
    /// 그대로 읽히고, 큰 날짜의 저장에서 계절의 것이 전부 날짜로 되살아나고, 비가 준 물은 밭의 저장에 실려 다시 내리지 않는다. 전부 [정지] 다.
    /// </summary>
    public sealed class SeasonSaveLoadTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string FarmRegionId = "Farm";
        private const string ClockSectionId = "clock";
        private const string WorldSectionId = "world";
        private const string FarmSectionId = "farm";
        private const string InventorySectionId = "inventory";
        private const string EconomySectionId = "economy";
        private const string ResidentsSectionId = "residents";
        private const string FishingSectionId = "fishing";
        private const string ForageSectionId = "forage";
        private const string QuestSectionId = "quest";
        private const string RanchSectionId = "ranch";
        private const string CookingSectionId = "cooking";
        private const string WorkSectionId = "work";
        private const string DecorSectionId = "decor";
        private const string PetsSectionId = "pets";
        private const string AlmanacSectionId = "almanac";
        private const string FestivalSectionId = "festival";
        private const string FurSectionId = "fur";

        // 섹션 하나가 저장 파일에 남기는 글자의 머리. 섹션의 수를 이것으로 센다.
        private const string SectionIdPrefix = "\"_id\":\"";

        // 계절과 날씨의 영어 이름에서 첫 글자를 뺀 것 (대문자와 소문자 둘 다 잡는다).
        private const string SeasonWordTail = "eason";
        private const string WeatherWordTail = "eather";

        private const string CatnipCropId = "Catnip";
        private const string PumpkinCropId = "Pumpkin";
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CarrotSeedsItemId = "CarrotSeeds";
        private const string RadishSeedsItemId = "RadishSeeds";
        private const string CabbageSeedsItemId = "CabbageSeeds";

        private const string OutOfSeasonLabel = "Out of season";

        // 섹션 "farm" 과 "inventory" 버전 1 의 골든 문자열 (FarmSaveLoadTests 의 것과 글자까지 같다). 계절이 생기기 전의 빌드가 쓴 모양이다.
        private const string GoldenFarmText = "{\"_plots\":[{\"_regionId\":\"Farm\",\"_cellX\":3,\"_cellY\":7,\"_cropId\":\"Catnip\",\"_growthDays\":1,\"_watered\":1},{\"_regionId\":\"Farm\",\"_cellX\":4,\"_cellY\":7,\"_cropId\":\"Pumpkin\",\"_growthDays\":4,\"_watered\":0},{\"_regionId\":\"Village\",\"_cellX\":9,\"_cellY\":3,\"_cropId\":\"\",\"_growthDays\":0,\"_watered\":0}],\"_harvestedToday\":2}";
        private const string GoldenInventoryText = "{\"_slots\":[{\"_itemId\":\"Hoe\",\"_count\":1},{\"_itemId\":\"WateringCan\",\"_count\":1},{\"_itemId\":\"CatnipSeeds\",\"_count\":5},{\"_itemId\":\"CarrotSeeds\",\"_count\":6},{\"_itemId\":\"PumpkinSeeds\",\"_count\":6},{\"_itemId\":\"Catnip\",\"_count\":2},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0}],\"_selectedIndex\":1}";

        // 골든을 심는 시각 (3일째 10:15. 시계는 10분 단위로 보인다)과 골든에 든 성장일.
        private const int GoldenDay = 3;
        private const int GoldenMinute = 615;
        private const string GoldenClockText = "Spring 3  10:10";
        private const int GoldenCatnipGrowthDays = 1;
        private const int PumpkinDays = 4;

        // 저장에 적히는 섹션의 수.
        private const int SectionCount = 18;

        private const int WakeMinute = 360;
        private const int MidMorningMinute = 600;

        // 가을의 둘째 날, 둘째 해 겨울의 넷째 날, 첫 비(날 12)의 전날.
        private const int SecondAutumnDay = 58;
        private const int SecondYearWinterDay = 200;
        private const string SecondYearWinterClockText = "Winter 4  10:00";
        private const string SecondYearWinterTitle = "Winter 4, Year 2";
        private const int DayBeforeFirstRain = 11;

        // 겨울의 가게가 파는 씨앗의 줄.
        private const int WinterShopRowCount = 2;
        private const int FirstRow = 0;
        private const int SecondRow = 1;

        // 새 게임의 가방에 든 씨앗의 수.
        private const int StarterSeedCount = 6;

        // 타일 에셋의 이름. 빌더가 만든 에셋의 파일 이름과 같다.
        private const string WinterGrassTileName = "TILE_GrassWinter";

        // 저장의 물 표시.
        private const int Dry = 0;

        // Farm 의 흙 둘 (S1, S2) 과 둘에 닿는 풀밭 (N). Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _firstSoil = new Vector2Int(5, 10);
        private readonly Vector2Int _secondSoil = new Vector2Int(6, 10);
        private readonly Vector2Int _besideSoils = new Vector2Int(6, 9);

        // Village 의 스폰 Start 와 풀 (G).
        private readonly Vector2Int _start = new Vector2Int(7, 2);
        private readonly Vector2Int _grass = new Vector2Int(1, 1);

        [UnityTest]
        public IEnumerator Save_InAutumn_WritesOnlyTheKnownSections()
        {
            yield return LoadVillageOnDay(SecondAutumnDay);

            Saver.SaveNow();

            string path = PlayModeTestHelpers.SaveFilePath(SaveDirectory);
            Assert.IsTrue(File.Exists(path), "저장 파일이 없다: " + path);
            string text = File.ReadAllText(path);
            Assert.AreEqual(SectionCount, CountOf(text, SectionIdPrefix), "저장에 든 섹션의 수: " + text);
            string[] sectionIds =
            {
                ClockSectionId, WorldSectionId, FarmSectionId, InventorySectionId, EconomySectionId, ResidentsSectionId,
                FishingSectionId, ForageSectionId, QuestSectionId, RanchSectionId, CookingSectionId, WorkSectionId,
                DecorSectionId, PetsSectionId, AlmanacSectionId, FestivalSectionId, FurSectionId, PlayModeTestHelpers.AtelierSectionId,
            };
            foreach (string sectionId in sectionIds)
            {
                StringAssert.Contains(SectionIdPrefix + sectionId + "\"", text, "섹션이 없다: " + sectionId);
            }

            // 계절과 날씨는 날짜에서 계산한다. 저장에는 그 낱말이 없다.
            StringAssert.DoesNotContain(SeasonWordTail, text);
            StringAssert.DoesNotContain(WeatherWordTail, text);
            Assert.AreEqual(
                PlayModeTestHelpers.ClockJson(SecondAutumnDay, MidMorningMinute, Now),
                PlayModeTestHelpers.ReadSection(SaveDirectory, ClockSectionId));
        }

        [UnityTest]
        public IEnumerator Relaunch_GoldenM3Sections_LoadsAsSpringAndKeepsPumpkin()
        {
            // 골든은 넓히기와 도구 없애기 앞의 저장이다. 그때의 버전으로 심는다: 가방은 2 (괭이와 물뿌리개가 있다), 시계와 밭은 1 (M11 S7, R2).
            FreezeTime();
            PlayModeTestHelpers.WriteSaveBeforeExpansion(
                SaveDirectory,
                Now,
                ClockSectionId,
                PlayModeTestHelpers.ClockJson(GoldenDay, GoldenMinute),
                WorldSectionId,
                PlayModeTestHelpers.WorldJson(FarmRegionId, _besideSoils.x, _besideSoils.y),
                FarmSectionId,
                GoldenFarmText,
                InventorySectionId,
                GoldenInventoryText);

            yield return Relaunch(SceneNames.Game);

            Assert.AreEqual(GoldenClockText, ClockDisplay.Text);
            AssertPlot(_secondSoil, PumpkinCropId, PumpkinDays, false, "봄에 든 다 자란 호박");
            Assert.IsTrue(Farm.IsMature(PlotAt(FarmRegionId, _secondSoil)), "골든의 호박이 다 자란 것으로 읽히지 않았다");
            AssertPlot(_firstSoil, CatnipCropId, GoldenCatnipGrowthDays, true, "물 준 Catnip");

            yield return SleepToSummary();

            // 정리는 계절의 첫날에만 한다. 봄 한가운데의 호박은 그대로다.
            StringAssert.DoesNotContain(OutOfSeasonLabel, SummaryPanel.BodyText);
            AssertPlot(_secondSoil, PumpkinCropId, PumpkinDays, false, "하루를 넘긴 뒤의 호박");
            AssertPlot(_firstSoil, CatnipCropId, GoldenCatnipGrowthDays + 1, false, "하루를 넘긴 뒤의 Catnip");
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Relaunch_SavedOnDay200_RestoresWinterEverywhere()
        {
            yield return LoadVillageOnDay(SecondYearWinterDay);
            AssertWeather(SecondYearWinterDay, Weather.Clear);

            Assert.AreEqual(SecondYearWinterClockText, ClockDisplay.Text);
            Assert.AreEqual(WinterShopRowCount, Shop.RowCount, "겨울의 가게의 줄 수");
            Assert.AreEqual(RadishSeedsItemId, Shop.GetRowItemId(FirstRow), "겨울의 줄 0");
            Assert.AreEqual(CabbageSeedsItemId, Shop.GetRowItemId(SecondRow), "겨울의 줄 1");
            Assert.AreEqual(WinterGrassTileName, TerrainTileNameAt(GroundLayerName, _grass));
            Assert.AreEqual(Weather.Clear, WeatherDisplay.ShownWeather);

            yield return SleepToSummary();

            Assert.AreEqual(SecondYearWinterTitle, SummaryPanel.TitleText);
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Relaunch_OutOfSeasonSeedsInBag_AreKept()
        {
            yield return LoadVillageOnDay(PlayModeTestHelpers.FirstWinterDay);

            // 시작 물품의 씨앗 둘은 겨울에 하나도 심을 수 없다. 그래도 가방에 그대로 있다.
            Assert.AreEqual(StarterSeedCount, Bag.CountOf(CatnipSeedsItemId));
            Assert.AreEqual(StarterSeedCount, Bag.CountOf(CarrotSeedsItemId));

            string bagBefore = Bag.CaptureState();
            Saver.SaveNow();

            // M11 S6: 쓰인 가방을 시험 도우미의 시작 가방 문자열(도구 둘이 든)과 견주지 않고, 저장 전의 가방과 견준다.
            Assert.AreEqual(bagBefore, PlayModeTestHelpers.ReadSection(SaveDirectory, InventorySectionId));
        }

        [UnityTest]
        public IEnumerator Relaunch_AfterRainySleep_KeepsWetFieldWithoutSecondRain()
        {
            string farm = PlayModeTestHelpers.FarmJson(
                0, PlayModeTestHelpers.PlotJson(FarmRegionId, _firstSoil.x, _firstSoil.y, CatnipCropId, 0, Dry));
            yield return LoadGameOnDay(
                true, DayBeforeFirstRain, MidMorningMinute, FarmRegionId, _besideSoils, farm, null, null);
            AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);
            yield return SleepToSummary();
            yield return DismissSummary();

            // 비가 준 물은 날짜와 같은 저장에 실린다.
            yield return Relaunch(SceneNames.Game);
            AssertPlot(_firstSoil, CatnipCropId, 0, true, "비 오는 날에 이어 한 밭");
            AssertClock(PlayModeTestHelpers.FirstRainyDay, WakeMinute);

            // 한 번 더 이어 해도 같다 (이어 하는 날에는 비가 다시 내리지 않고, 자라지도 않는다).
            yield return Relaunch(SceneNames.Game);
            AssertPlot(_firstSoil, CatnipCropId, 0, true, "한 번 더 이어 한 밭");
            AssertClock(PlayModeTestHelpers.FirstRainyDay, WakeMinute);

            yield return SleepToSummary();

            // 그 물로 한 번만 자란다.
            Assert.AreEqual(1, PlotAt(FarmRegionId, _firstSoil).GrowthDays, "비 온 날의 물로 하루만 자라야 한다");
            yield return DismissSummary();
        }

        // [정지] 로, 그날 10:00 의 Village 의 Start 에서 시작한다. 밭과 가방은 새 게임의 것이다.
        private IEnumerator LoadVillageOnDay(int day)
        {
            yield return LoadGameOnDay(true, day, MidMorningMinute, VillageRegionId, _start, null, null, null);
        }

        private void AssertPlot(Vector2Int cell, string cropId, int growthDays, bool isWatered, string step)
        {
            FarmPlot plot = PlotAt(FarmRegionId, cell);
            Assert.AreEqual(cropId, plot.CropId, step + ": 작물");
            Assert.AreEqual(growthDays, plot.GrowthDays, step + ": 성장일");
            Assert.AreEqual(isWatered, plot.IsWatered, step + ": 물 표시");
        }

        private static int CountOf(string text, string word)
        {
            int count = 0;
            int index = text.IndexOf(word, StringComparison.Ordinal);
            while (index >= 0)
            {
                count++;
                index = text.IndexOf(word, index + word.Length, StringComparison.Ordinal);
            }

            return count;
        }
    }
}
