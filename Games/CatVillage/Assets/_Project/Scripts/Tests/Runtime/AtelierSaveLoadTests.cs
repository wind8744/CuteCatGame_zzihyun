using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 세이브 섹션 "atelier" 를 Game 씬에서 확인한다 (M11b S10). 전부 [정지] 다.
    /// 섹션이 없는 저장은 공방이 없는 채 (0 단계) 로 조용히 시작하고 첫 저장부터 섹션이 붙는다. 단계와 칸은 껐다 켜도 그대로다.
    /// 기록 하나가 틀리면 그것만 버리고 지은 단계와 나머지 칸은 남는다. 섹션 전체가 뜻이 없으면 공방만 빈 채로 시작하고 원본 파일은 보존된다.
    /// 오늘 넣은 것보다 늦게 되는 칸은 당겨 읽는다. 날이 어떻게 지났든 (잠, 꺼 둔 날, 날 건너뛰기) 다 된 칸의 수가 같다.
    /// 공방을 사는 길과 월드의 설비는 뒤의 단계의 일이라, 칸에 든 것은 심은 저장으로만 만든다.
    /// </summary>
    public sealed class AtelierSaveLoadTests : SceneTestBase
    {
        private const string EconomySectionId = "economy";

        // 섹션 "atelier" 버전 1 의 새 게임 골든 문자열 (공방이 없고 빈 칸). 한 번 통과한 뒤에는 고치지 않는다.
        private const string GoldenNewGameAtelierText = "{\"_level\":0,\"_slots\":[]}";

        // 지은 공방 (1 단계, 빈 칸) 의 골든 문자열.
        private const string GoldenBuiltAtelierText = "{\"_level\":1,\"_slots\":[]}";

        private const string BrokenJson = "{\"_level\":";
        private const string CorruptSuffix = ".corrupt-";
        private const string SectionIdPrefix = "\"_id\":\"";
        private const int SectionCount = 18;

        private const string AtelierLogText = "[Atelier]";
        private const string RestoreAdjustedPattern = "\\[Atelier\\] RestoreAdjusted";
        private const string LevelAdjustedPattern = "\\[Atelier\\] LevelAdjusted";
        private const string ReadyDayPulledPattern = "\\[Atelier\\] ReadyDayPulled";

        // 설비의 번호 (SO_AtelierSettings_Main 의 순서).
        private const int CheeseVat = 0;
        private const int PickleJar = 1;
        private const int AgingShelf = 2;
        private const int StationCount = 3;

        private const int BaseLevel = 0;
        private const int FirstLevel = 1;
        private const int MaxLevel = 2;
        private const int FirstLevelSlots = 2;
        private const int SecondLevelSlots = 4;

        // 공방을 짓는 값과 2 단계로 넓히는 값 (SO_ExpansionSettings_Main).
        private const int BuildPrice = 4000;
        private const int SecondPrice = 12000;

        // 심는 날과, 그날 넣은 것이 다 되는 날 (밤 하나, 밤 둘).
        private const int AtelierDay = 5;
        private const int OneNightReadyDay = 6;
        private const int TwoNightsReadyDay = 7;
        private const int FarReadyDay = 60;
        private const int TwoNights = 2;
        private const int SeededCoins = 321;

        // 집 안의 빈 바닥. Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _homeFloor = new Vector2Int(4, 5);

        [UnityTest]
        public IEnumerator NewGame_Save_WritesEmptyAtelierAsTheEighteenthSection()
        {
            yield return LoadGameFrozen();

            AssertNoAtelier("새 게임");
            Assert.AreEqual(BuildPrice, Atelier.NextExpansionPrice, "짓는 값");
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            Assert.AreEqual(GoldenNewGameAtelierText, ReadAtelier());
            string text = File.ReadAllText(PlayModeTestHelpers.SaveFilePath(SaveDirectory));
            Assert.AreEqual(SectionCount, Regex.Matches(text, Regex.Escape(SectionIdPrefix)).Count, "저장에 든 섹션의 수: " + text);
        }

        [UnityTest]
        public IEnumerator Load_SaveWithoutAtelierSection_StartsWithoutAtelierAndWithoutWarnings()
        {
            // 공방이 생기기 전의 저장: 공방의 섹션이 없다. 읽는 동안 오류 로그가 나면 테스트가 실패한다.
            var warnings = new List<string>();
            yield return LoadCollectingWarnings(warnings, null);

            AssertNoAtelier("섹션이 없는 저장");
            Assert.AreEqual(SeededCoins, Economy.Coins, "전제: 심은 저장을 읽었다");
            LogAssert.NoUnexpectedReceived();
            foreach (string warning in warnings)
            {
                StringAssert.DoesNotContain(AtelierLogText, warning, "섹션이 없는 것은 고쳐 읽은 것이 아니다");
            }

            // 첫 저장부터 빈 공방의 섹션이 새 게임의 모양으로 붙는다.
            Assert.IsNull(ReadAtelier(), "전제: 심은 파일에는 공방의 섹션이 없다");
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(GoldenNewGameAtelierText, ReadAtelier());
        }

        [UnityTest]
        public IEnumerator Expand_ThenRelaunch_KeepsTheLevelAndOpensTheSlotsOfThatLevel()
        {
            yield return LoadGameFrozen();

            // 짓는다: 값을 치르지 않고 단계만 오른다 (값을 치르는 길은 뒤의 단계가 붙인다).
            int coins = Economy.Coins;
            Assert.IsTrue(Atelier.Expand());
            Assert.AreEqual(FirstLevel, Atelier.Level);
            Assert.IsTrue(Atelier.IsBuilt);
            Assert.AreEqual(coins, Economy.Coins, "단계만 올리는 호출이 재화를 건드렸다");
            Assert.AreEqual(SecondPrice, Atelier.NextExpansionPrice);
            Assert.AreEqual(FirstLevelSlots, Atelier.GetCapacity(CheeseVat));
            Assert.AreEqual(FirstLevelSlots, Atelier.GetCapacity(PickleJar));
            Assert.AreEqual(0, Atelier.GetCapacity(AgingShelf), "숙성 선반은 2 단계에 온다");

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(GoldenBuiltAtelierText, ReadAtelier());

            yield return Relaunch(SceneNames.Game);
            Assert.AreEqual(FirstLevel, Atelier.Level, "껐다 켠 뒤의 단계");
            Assert.AreEqual(FirstLevelSlots, Atelier.CountFree(CheeseVat));

            // 끝까지 넓히면 설비 셋이 넷씩이고 더는 넓히지 못한다.
            Assert.IsTrue(Atelier.Expand());
            Assert.AreEqual(MaxLevel, Atelier.Level);
            Assert.AreEqual(MaxLevel, Atelier.MaxLevel);
            for (int station = 0; station < StationCount; station++)
            {
                Assert.AreEqual(SecondLevelSlots, Atelier.GetCapacity(station), "2 단계의 칸의 수: " + station);
            }

            Assert.AreEqual(0, Atelier.NextExpansionPrice, "끝 단계에는 다음 값이 없다");
            Assert.IsFalse(Atelier.Expand(), "끝 단계에서 더 넓혔다");
            Assert.AreEqual(MaxLevel, Atelier.Level);
        }

        [UnityTest]
        public IEnumerator Relaunch_FilledSlots_KeepsThemAndRewritesTheSameText()
        {
            string seeded = LoadedAtelierJson();
            var warnings = new List<string>();
            yield return LoadCollectingWarnings(warnings, seeded);

            AssertLoadedAtelier(0, 0, 0, "넣은 날");
            foreach (string warning in warnings)
            {
                StringAssert.DoesNotContain(AtelierLogText, warning, "정상 저장을 고쳐 읽었다");
            }

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(seeded, ReadAtelier(), "다시 쓴 섹션이 글자까지 같지 않다");

            yield return Relaunch(SceneNames.Game);
            AssertLoadedAtelier(0, 0, 0, "껐다 켠 뒤");
            LogAssert.NoUnexpectedReceived();
        }

        // 잠 (밤마다 하나씩), 꺼 둔 날 (돌아와 한 번에), 날 건너뛰기: 어느 길로 며칠을 지나도 다 된 칸의 수와 저장되는 글자가 같다.
        [UnityTest]
        public IEnumerator DaysPassing_AsleepAwayOrSkipped_GiveTheSameReadySlots([Values(1, 2, 3)] int days)
        {
            string seeded = LoadedAtelierJson();
            int readyShelf = days >= TwoNights ? 1 : 0;

            // 길 A: 밤마다 잔다.
            yield return LoadCollectingWarnings(null, seeded);
            for (int night = 0; night < days; night++)
            {
                yield return Sleep();
            }

            Assert.AreEqual(AtelierDay + days, Cycle.Day, "전제: 잔 길의 날짜");
            AssertLoadedAtelier(FirstLevelSlots, 1, readyShelf, "잔 길");
            Saver.SaveNow();
            Assert.AreEqual(seeded, ReadAtelier(), "잔 길: 날이 지났다고 칸의 기록이 바뀌었다");

            // 길 B: 그만큼 꺼 두었다 돌아온다.
            yield return LoadCollectingWarnings(null, seeded);
            Now += days * (long)PlayModeTestHelpers.AwayDaySeconds;
            Cycle.Advance(0f);
            Assert.AreEqual(AtelierDay + days, Cycle.Day, "전제: 비운 길의 날짜");
            AssertLoadedAtelier(FirstLevelSlots, 1, readyShelf, "비운 길");
            yield return WaitForAwaySummary();
            yield return DismissSummary();
            Saver.SaveNow();
            Assert.AreEqual(seeded, ReadAtelier(), "비운 길: 날이 지났다고 칸의 기록이 바뀌었다");

            // 길 C: 날을 건너뛴다 (깨어서 맞은 날로).
            yield return LoadCollectingWarnings(null, seeded);
            Assert.IsTrue(Cycle.SkipAhead(days, false), "한가한데 날을 넘기지 못했다");
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "날을 넘긴 뒤 정산 패널이 열림");
            yield return DismissSummary();
            Assert.AreEqual(AtelierDay + days, Cycle.Day, "전제: 건너뛴 길의 날짜");
            AssertLoadedAtelier(FirstLevelSlots, 1, readyShelf, "건너뛴 길");
            Saver.SaveNow();
            Assert.AreEqual(seeded, ReadAtelier(), "건너뛴 길: 날이 지났다고 칸의 기록이 바뀌었다");
        }

        [UnityTest]
        public IEnumerator Load_OneBrokenRecord_KeepsTheLevelAndTheOtherSlots()
        {
            // 값을 치르고 끝까지 넓힌 공방의 저장인데 기록 둘이 틀렸다 (지금 없는 설비, 다 되는 날이 0).
            // 던지면 섹션이 통째로 버려져 단계가 0 이 되고 첫 저장이 그것을 덮어쓴다. 단계와 나머지 칸은 살린다.
            string good = PlayModeTestHelpers.AtelierSlotJson(
                PlayModeTestHelpers.PickleJarStationId, PlayModeTestHelpers.PickledEggItemId, OneNightReadyDay);
            string alsoGood = PlayModeTestHelpers.AtelierSlotJson(
                PlayModeTestHelpers.AgingShelfStationId, PlayModeTestHelpers.AgedCheeseItemId, TwoNightsReadyDay);
            string atelier = PlayModeTestHelpers.AtelierJson(
                MaxLevel,
                good,
                PlayModeTestHelpers.AtelierSlotJson("Loom", "Yarn", OneNightReadyDay),
                PlayModeTestHelpers.AtelierSlotJson(PlayModeTestHelpers.CheeseVatStationId, PlayModeTestHelpers.CheeseItemId, 0),
                alsoGood);

            // 그 기록만 버리고 경고 한 줄을 남긴다. 오류는 없다 (나면 테스트 러너가 실패로 만든다).
            LogAssert.Expect(LogType.Warning, new Regex(RestoreAdjustedPattern));
            yield return LoadCollectingWarnings(null, atelier);

            Assert.AreEqual(MaxLevel, Atelier.Level, "기록 하나 때문에 지은 단계를 잃었다");
            Assert.AreEqual(2, Atelier.FilledCount, "기록 하나 때문에 나머지 칸을 잃었다");
            Assert.AreEqual(0, Atelier.CountFilled(CheeseVat), "틀린 기록이 들어왔다");
            Assert.AreEqual(1, Atelier.CountFilled(PickleJar), "틀린 기록 앞의 정상 기록");
            Assert.AreEqual(1, Atelier.CountFilled(AgingShelf), "틀린 기록 뒤의 정상 기록");
            Assert.AreEqual(SeededCoins, Economy.Coins, "다른 섹션이 함께 버려졌다");

            // 첫 저장이 단계와 남은 칸을 그대로 적는다 (0 으로 덮어쓰지 않는다).
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(PlayModeTestHelpers.AtelierJson(MaxLevel, good, alsoGood), ReadAtelier());
        }

        [UnityTest]
        public IEnumerator Load_LevelAboveMax_ClampsToMaxAndKeepsSlots()
        {
            string slot = PlayModeTestHelpers.AtelierSlotJson(
                PlayModeTestHelpers.CheeseVatStationId, PlayModeTestHelpers.CheeseItemId, OneNightReadyDay);

            LogAssert.Expect(LogType.Warning, new Regex(LevelAdjustedPattern));
            yield return LoadCollectingWarnings(null, PlayModeTestHelpers.AtelierJson(MaxLevel + 3, slot));

            Assert.AreEqual(MaxLevel, Atelier.Level);
            Assert.AreEqual(1, Atelier.CountFilled(CheeseVat));
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(PlayModeTestHelpers.AtelierJson(MaxLevel, slot), ReadAtelier(), "자른 단계가 저장되지 않았다");
        }

        [UnityTest]
        public IEnumerator Load_MoreRecordsThanSlots_KeepsThemAll()
        {
            // 1 단계의 치즈 통은 칸이 둘인데 기록이 셋이다 (수치가 줄어든 빌드). 플레이어의 물건을 지우지 않는다: 경고도 없이 그대로 든다.
            string slot = PlayModeTestHelpers.AtelierSlotJson(
                PlayModeTestHelpers.CheeseVatStationId, PlayModeTestHelpers.CheeseItemId, AtelierDay);
            string atelier = PlayModeTestHelpers.AtelierJson(FirstLevel, slot, slot, slot);
            var warnings = new List<string>();
            yield return LoadCollectingWarnings(warnings, atelier);

            Assert.AreEqual(FirstLevelSlots + 1, Atelier.CountFilled(CheeseVat));
            Assert.AreEqual(FirstLevelSlots + 1, Atelier.CountReady(CheeseVat), "넘친 칸도 다 됐으면 꺼낼 수 있다");
            Assert.AreEqual(0, Atelier.CountFree(CheeseVat), "넘친 설비에 빈 칸이 있다");
            foreach (string warning in warnings)
            {
                StringAssert.DoesNotContain(AtelierLogText, warning, "넘친 기록은 고쳐 읽는 것이 아니다");
            }

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(atelier, ReadAtelier());
        }

        [UnityTest]
        public IEnumerator Load_FarReadyDay_IsPulledToTodayPlusTheNightsOfTheStation()
        {
            // 날 5 의 저장인데 다 되는 날이 60 이다 (시계 섹션만 뒤로 간 파일). 오늘 넣은 것보다 늦게 되는 칸은 없다: 그날로 당긴다.
            string atelier = PlayModeTestHelpers.AtelierJson(
                MaxLevel,
                PlayModeTestHelpers.AtelierSlotJson(
                    PlayModeTestHelpers.CheeseVatStationId, PlayModeTestHelpers.CheeseItemId, FarReadyDay),
                PlayModeTestHelpers.AtelierSlotJson(
                    PlayModeTestHelpers.PickleJarStationId, PlayModeTestHelpers.PickledEggItemId, OneNightReadyDay),
                PlayModeTestHelpers.AtelierSlotJson(
                    PlayModeTestHelpers.AgingShelfStationId, PlayModeTestHelpers.AgedCheeseItemId, FarReadyDay));

            LogAssert.Expect(LogType.Warning, new Regex(ReadyDayPulledPattern));
            yield return LoadCollectingWarnings(null, atelier);

            Assert.AreEqual(AtelierDay, Cycle.Day, "전제: 심은 날");
            Assert.AreEqual(3, Atelier.FilledCount, "당긴 기록을 버렸다");
            Assert.AreEqual(0, Atelier.CountReady(CheeseVat), "오늘은 아직 만드는 중이다");

            // 당긴 날이 저장된다: 치즈 통은 내일, 숙성 선반은 모레. 제때 되는 절임 항아리의 기록은 그대로다.
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(
                PlayModeTestHelpers.AtelierJson(
                    MaxLevel,
                    PlayModeTestHelpers.AtelierSlotJson(
                        PlayModeTestHelpers.CheeseVatStationId, PlayModeTestHelpers.CheeseItemId, OneNightReadyDay),
                    PlayModeTestHelpers.AtelierSlotJson(
                        PlayModeTestHelpers.PickleJarStationId, PlayModeTestHelpers.PickledEggItemId, OneNightReadyDay),
                    PlayModeTestHelpers.AtelierSlotJson(
                        PlayModeTestHelpers.AgingShelfStationId, PlayModeTestHelpers.AgedCheeseItemId, TwoNightsReadyDay)),
                ReadAtelier());

            // 하룻밤 뒤에는 밤 하나짜리 둘이 다 됐다 (수십 일을 기다리지 않는다).
            yield return Sleep();
            Assert.AreEqual(1, Atelier.CountReady(CheeseVat), "당긴 칸이 다음 날 다 되지 않았다");
            Assert.AreEqual(1, Atelier.CountReady(PickleJar));
            Assert.AreEqual(0, Atelier.CountReady(AgingShelf), "밤 둘짜리가 하룻밤에 됐다");
        }

        [UnityTest]
        public IEnumerator Load_NegativeLevel_StartsWithoutAtelierAndPreservesTheFile()
        {
            string atelier = PlayModeTestHelpers.AtelierJson(
                -1,
                PlayModeTestHelpers.AtelierSlotJson(
                    PlayModeTestHelpers.CheeseVatStationId, PlayModeTestHelpers.CheeseItemId, OneNightReadyDay));

            // 공방의 주인이 읽다가 던지고 SaveSystem 이 기록한다. 로그는 씬을 불러오는 중에 난다.
            LogAssert.Expect(LogType.Exception, new Regex("InvalidDataException"));
            yield return LoadCollectingWarnings(null, atelier);

            // 공방의 섹션만 기본 상태가 된다 (0 단계, 빈 칸). 다른 섹션은 그대로다.
            AssertNoAtelier("던진 복원");
            Assert.AreEqual(SeededCoins, Economy.Coins, "다른 섹션이 함께 버려졌다");

            // 심은 파일은 아직 그대로다. 덮어쓰기 전에 원본이 보존된다.
            string path = PlayModeTestHelpers.SaveFilePath(SaveDirectory);
            string original = File.ReadAllText(path);
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            string aside = path + CorruptSuffix + Now.ToString(CultureInfo.InvariantCulture);
            Assert.IsTrue(File.Exists(aside), "원본이 남아 있지 않다: " + aside);
            Assert.AreEqual(original, File.ReadAllText(aside));
        }

        [UnityTest]
        public IEnumerator Load_BrokenJson_StartsWithoutAtelierAndKeepsOtherSections()
        {
            // 내용이 JSON 이 아니면 코덱에 닿기 전에 JsonUtility 가 던진다.
            LogAssert.Expect(LogType.Exception, new Regex("ArgumentException: JSON parse error"));
            yield return LoadCollectingWarnings(null, BrokenJson);

            AssertNoAtelier("깨진 섹션");
            Assert.AreEqual(SeededCoins, Economy.Coins, "다른 섹션이 함께 버려졌다");
        }

        // ---- 도우미 ----

        // 2 단계의 공방에 날 5 에 넣은 것: 치즈 통 둘, 절임 항아리 하나, 숙성 선반 하나 (넣은 순서: 통, 항아리, 선반, 통).
        private static string LoadedAtelierJson()
        {
            string vat = PlayModeTestHelpers.AtelierSlotJson(
                PlayModeTestHelpers.CheeseVatStationId, PlayModeTestHelpers.CheeseItemId, OneNightReadyDay);
            return PlayModeTestHelpers.AtelierJson(
                MaxLevel,
                vat,
                PlayModeTestHelpers.AtelierSlotJson(
                    PlayModeTestHelpers.PickleJarStationId, PlayModeTestHelpers.PickledEggItemId, OneNightReadyDay),
                PlayModeTestHelpers.AtelierSlotJson(
                    PlayModeTestHelpers.AgingShelfStationId, PlayModeTestHelpers.AgedCheeseItemId, TwoNightsReadyDay),
                vat);
        }

        // 날 5 의 집 안에서 [정지] 로 켠다. atelierJson 이 null 이면 공방의 섹션을 심지 않는다. warnings 가 있으면 켜는 동안의 경고를 모은다.
        private IEnumerator LoadCollectingWarnings(List<string> warnings, string atelierJson)
        {
            Application.LogCallback collect = (condition, stackTrace, type) =>
            {
                if (type == LogType.Warning && warnings != null)
                {
                    warnings.Add(condition);
                }
            };
            Application.logMessageReceived += collect;
            try
            {
                string economy = PlayModeTestHelpers.EconomyJson(SeededCoins);
                if (atelierJson == null)
                {
                    yield return LoadWork(true, PlayModeTestHelpers.HomeRegionId, _homeFloor, AtelierDay, null, economy, null, null);
                }
                else
                {
                    yield return LoadWork(
                        true, PlayModeTestHelpers.HomeRegionId, _homeFloor, AtelierDay, null, economy, null, null,
                        PlayModeTestHelpers.AtelierSectionId, atelierJson);
                }
            }
            finally
            {
                Application.logMessageReceived -= collect;
            }
        }

        private void AssertNoAtelier(string when)
        {
            Assert.AreEqual(BaseLevel, Atelier.Level, when + ": 공방의 단계");
            Assert.IsFalse(Atelier.IsBuilt, when + ": 공방이 지어져 있다");
            Assert.AreEqual(0, Atelier.FilledCount, when + ": 찬 칸의 수");
            Assert.AreEqual(StationCount, Atelier.StationCount, when + ": 설비의 수");
            for (int station = 0; station < StationCount; station++)
            {
                Assert.AreEqual(0, Atelier.GetCapacity(station), when + ": 공방이 없는데 칸이 있다: " + station);
                Assert.AreEqual(0, Atelier.CountReady(station), when + ": 공방이 없는데 다 된 것이 있다: " + station);
            }
        }

        // LoadedAtelierJson 의 공방: 찬 칸은 늘 넷 (통 둘, 항아리 하나, 선반 하나) 이고 다 된 수만 날짜를 따른다.
        private void AssertLoadedAtelier(int readyVat, int readyJar, int readyShelf, string when)
        {
            Assert.AreEqual(MaxLevel, Atelier.Level, when + ": 공방의 단계");
            Assert.AreEqual(4, Atelier.FilledCount, when + ": 찬 칸의 수");
            Assert.AreEqual(FirstLevelSlots, Atelier.CountFilled(CheeseVat), when + ": 치즈 통의 찬 칸");
            Assert.AreEqual(1, Atelier.CountFilled(PickleJar), when + ": 절임 항아리의 찬 칸");
            Assert.AreEqual(1, Atelier.CountFilled(AgingShelf), when + ": 숙성 선반의 찬 칸");
            Assert.AreEqual(readyVat, Atelier.CountReady(CheeseVat), when + ": 치즈 통의 다 된 칸");
            Assert.AreEqual(readyJar, Atelier.CountReady(PickleJar), when + ": 절임 항아리의 다 된 칸");
            Assert.AreEqual(readyShelf, Atelier.CountReady(AgingShelf), when + ": 숙성 선반의 다 된 칸");
            Assert.AreEqual(SecondLevelSlots - FirstLevelSlots, Atelier.CountFree(CheeseVat), when + ": 치즈 통의 빈 칸");
        }

        private string ReadAtelier()
        {
            return PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.AtelierSectionId);
        }
    }
}
