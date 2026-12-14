using System.Collections;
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
    /// 세이브 섹션 "forage" 를 Game 씬에서 확인한다: 오늘 주운 자리는 껐다 켜도 주운 채이고 그날 밤의 정산에 나오고,
    /// 어제 주운 자리는 지우는 것 없이 오늘 다시 나고, 지금 없는 자리의 기록은 건너뛰고, 벗어난 값은 빈 장부로 시작하되 원본 파일을 지킨다.
    /// 전부 [정지] 다.
    /// </summary>
    public sealed class ForageSaveLoadTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string ForageSectionId = "forage";
        private const string FishingSectionId = "fishing";
        private const string CorruptSuffix = ".corrupt-";

        // 섹션 "forage" 버전 1 의 골든 문자열 (Village 의 자리 0 을 날 1 에, Farm 의 자리 6 을 날 3 에). 한 번 통과한 뒤에는 고치지 않는다.
        private const string GoldenForageText =
            "{\"_spots\":[{\"_regionId\":\"Village\",\"_cellX\":1,\"_cellY\":11,\"_pickedDay\":1},"
            + "{\"_regionId\":\"Farm\",\"_cellX\":10,\"_cellY\":4,\"_pickedDay\":3}]}";

        // 위 골든을 지금 지도로 다시 쓴 글자. 지도를 넓히며 (M10b S4g) 자리가 옮겨 가 기록도 같은 번호의 자리로 옮겨진다:
        // Village 자리 0 (1, 11) → (2, 19), Farm 자리 6 (10, 4) → (12, 5). 순서와 날짜는 그대로다.
        private const string GoldenForageTextOnCurrentMap =
            "{\"_spots\":[{\"_regionId\":\"Village\",\"_cellX\":2,\"_cellY\":19,\"_pickedDay\":1},"
            + "{\"_regionId\":\"Farm\",\"_cellX\":12,\"_cellY\":5,\"_pickedDay\":3}]}";

        // 채집물의 그림 (Foraging/Spot<번호>). Village 의 자리 0 은 Spot0, 자리 2 는 Spot2 다.
        private const int FirstSpot = 0;
        private const int ThirdSpot = 2;

        // 2번: 자리 2 는 날 1 에 Clover, 날 2 에 Dandelion 이 난다.
        private const int FirstDay = 1;
        private const int SecondDay = 2;

        // 4번: 채집 자리가 아닌 Village 의 칸 (큰길 위).
        private const int UnknownCellX = 5;
        private const int UnknownCellY = 10;

        // 5번: 주운 날짜가 0 인 기록. 날짜는 1 부터다.
        private const int NoDay = 0;

        // 정산 본문의 줄.
        private const string ForagedOneLine = "Foraged: 1";

        // 7번: 정산 본문의 라벨과 어제 잡은 물고기의 수.
        private const string ForagedLabel = "Foraged";
        private const string CaughtLabel = "Fish caught";
        private const int CaughtYesterday = 2;

        // Village: 자리 0 과 그 옆, 자리 2 와 그 위의 길. Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _spotZero = new Vector2Int(2, 19);
        private readonly Vector2Int _besideSpotZero = new Vector2Int(3, 19);
        private readonly Vector2Int _spotTwo = new Vector2Int(11, 4);
        private readonly Vector2Int _pathAboveSpotTwo = new Vector2Int(11, 5);

        [UnityTest]
        public IEnumerator Relaunch_PickedToday_StaysPicked()
        {
            yield return LoadVillage(_besideSpotZero, SeededDay);
            PickSpotZero();
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            yield return Relaunch(SceneNames.Game);

            Assert.IsFalse(SpotRenderer(FirstSpot).gameObject.activeInHierarchy, "껐다 켰는데 오늘 주운 자리의 그림이 켜져 있다");
            Assert.AreEqual(1, Forage.ForagedToday, "껐다 켠 뒤 오늘 주운 수가 사라졌다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.DandelionItemId), "껐다 켠 뒤 주운 것이 사라졌다");

            // 다시 주울 수 없다.
            Assert.IsFalse(Forage.CanPickAt(_spotZero));
            Assert.IsFalse(Forage.PickAt(_spotZero), "오늘 주운 자리가 껐다 켠 뒤 다시 주워졌다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.DandelionItemId));
        }

        [UnityTest]
        public IEnumerator Relaunch_PickedYesterday_GrowsAgainToday()
        {
            string yesterday = PlayModeTestHelpers.ForageJson(
                PlayModeTestHelpers.ForageSpotJson(VillageRegionId, _spotTwo.x, _spotTwo.y, FirstDay));
            yield return LoadVillage(_pathAboveSpotTwo, SecondDay, ForageSectionId, yesterday);

            // 어제의 날짜가 남아 있을 뿐이다. 지우는 것 없이 오늘의 것이 나 있다.
            Assert.IsTrue(SpotRenderer(ThirdSpot).gameObject.activeInHierarchy, "어제 주운 자리에 오늘의 것이 나지 않았다");
            Assert.AreEqual(0, Forage.ForagedToday);

            Assert.IsTrue(UseCell(_spotTwo), "자리 2 의 동작이 받아들여지지 않았다");

            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.DandelionItemId), "날 2 의 Dandelion 이 주워지지 않았다");
            Assert.AreEqual(1, Forage.ForagedToday);

            // 그 자리의 기록은 한 줄 그대로이고 날짜만 오늘이 된다.
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            string today = PlayModeTestHelpers.ForageJson(
                PlayModeTestHelpers.ForageSpotJson(VillageRegionId, _spotTwo.x, _spotTwo.y, SecondDay));
            Assert.AreEqual(today, PlayModeTestHelpers.ReadSection(SaveDirectory, ForageSectionId));
        }

        [UnityTest]
        public IEnumerator Relaunch_GoldenForageSection_RestoresOntoCurrentSpots()
        {
            yield return LoadVillage(_besideSpotZero, SeededDay, ForageSectionId, GoldenForageText);

            Assert.IsFalse(SpotRenderer(FirstSpot).gameObject.activeInHierarchy, "골든에 날 1 에 주웠다고 적힌 자리 0 이 켜져 있다");
            Assert.IsFalse(Forage.CanPickAt(_spotZero));
            Assert.AreEqual(1, Forage.ForagedToday, "골든에 날 1 로 적힌 기록은 하나다");

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(GoldenForageTextOnCurrentMap, PlayModeTestHelpers.ReadSection(SaveDirectory, ForageSectionId));
        }

        [UnityTest]
        public IEnumerator Relaunch_UnknownSpot_IsSkippedWithWarning()
        {
            string known = PlayModeTestHelpers.ForageSpotJson(VillageRegionId, _spotZero.x, _spotZero.y, SeededDay);
            string unknown = PlayModeTestHelpers.ForageSpotJson(VillageRegionId, UnknownCellX, UnknownCellY, SeededDay);

            // 지도가 바뀐 것으로 본다. 던지지 않고 그 기록만 건너뛰며 경고를 하나 남긴다. 로그는 씬을 불러오는 중에 난다.
            LogAssert.Expect(LogType.Warning, new Regex("RestoreAdjusted"));
            yield return LoadVillage(
                _besideSpotZero, SeededDay, ForageSectionId, PlayModeTestHelpers.ForageJson(unknown, known));

            Assert.IsFalse(SpotRenderer(FirstSpot).gameObject.activeInHierarchy, "정상 기록의 자리가 켜져 있다");
            Assert.AreEqual(1, Forage.ForagedToday, "정상 기록 하나만 남아야 한다");

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(
                PlayModeTestHelpers.ForageJson(known),
                PlayModeTestHelpers.ReadSection(SaveDirectory, ForageSectionId),
                "지금 없는 자리의 기록이 다시 저장됐다");
        }

        [UnityTest]
        public IEnumerator Relaunch_PickedDayZero_KeepsEmptyLedgerAndPreservesFile()
        {
            string broken = PlayModeTestHelpers.ForageJson(
                PlayModeTestHelpers.ForageSpotJson(VillageRegionId, _spotZero.x, _spotZero.y, NoDay));

            // 채집의 주인이 읽다가 던지고 SaveSystem 이 기록한다. 로그는 씬을 불러오는 중에 난다.
            LogAssert.Expect(LogType.Exception, new Regex("InvalidDataException"));
            yield return LoadVillage(_besideSpotZero, SeededDay, ForageSectionId, broken);

            // 채집 섹션만 기본 상태(빈 장부)가 된다. 시계는 저장된 대로다.
            Assert.AreEqual(0, Forage.ForagedToday, "벗어난 값이 들어왔다");
            Assert.IsTrue(Forage.CanPickAt(_spotZero), "빈 장부인데 자리 0 이 주운 것으로 남았다");
            Assert.IsTrue(SpotRenderer(FirstSpot).gameObject.activeInHierarchy);
            AssertClock(SeededDay, SeededMinute);

            // 심은 파일은 아직 그대로다. 덮어쓰기 전에 원본이 보존된다.
            string savePath = PlayModeTestHelpers.SaveFilePath(SaveDirectory);
            string original = File.ReadAllText(savePath);
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            string aside = savePath + CorruptSuffix + Now.ToString(CultureInfo.InvariantCulture);
            Assert.IsTrue(File.Exists(aside), "원본이 남아 있지 않다: " + aside);
            Assert.AreEqual(original, File.ReadAllText(aside));
        }

        [UnityTest]
        public IEnumerator Relaunch_PickedBeforeQuit_AppearsInThatNightsSummary()
        {
            yield return LoadVillage(_besideSpotZero, SeededDay);
            PickSpotZero();
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            yield return Relaunch(SceneNames.Game);
            Assert.AreEqual(1, Forage.ForagedToday, "전제: 껐다 켠 뒤에도 오늘 주운 수가 남았다");

            yield return SleepToSummary();
            StringAssert.Contains(ForagedOneLine, SummaryPanel.BodyText);

            // 테스트가 연 패널은 버튼으로 닫고 끝낸다.
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Sleep_OnlyYesterdaysRecords_OmitsForagedAndFishCaughtLines()
        {
            // 날 2 의 시계에 어제(날 1) 주운 자리와 어제 잡은 수만 있다. 오늘은 아무것도 하지 않는다.
            string foragedYesterday = PlayModeTestHelpers.ForageJson(
                PlayModeTestHelpers.ForageSpotJson(VillageRegionId, _spotTwo.x, _spotTwo.y, FirstDay));
            string caughtYesterday = PlayModeTestHelpers.FishingJson(FirstDay, CaughtYesterday);
            yield return LoadVillage(
                _pathAboveSpotTwo, SecondDay, ForageSectionId, foragedYesterday, FishingSectionId, caughtYesterday);
            Assert.AreEqual(0, Forage.ForagedToday, "전제: 오늘 주운 것이 없다");
            Assert.AreEqual(0, Fishing.CaughtToday, "전제: 오늘 잡은 것이 없다");

            // 어제의 기록은 지워지지 않고 두 주인이 그대로 들고 있다.
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(
                foragedYesterday, PlayModeTestHelpers.ReadSection(SaveDirectory, ForageSectionId), "전제: 어제 주운 기록이 남아 있다");
            Assert.AreEqual(
                caughtYesterday, PlayModeTestHelpers.ReadSection(SaveDirectory, FishingSectionId), "전제: 어제 잡은 수가 남아 있다");

            yield return SleepToSummary();

            // 정산은 끝난 그날의 수만 싣는다. 어제의 수가 오늘 밤에 다시 나오면 안 된다.
            string body = SummaryPanel.BodyText;
            StringAssert.DoesNotContain(ForagedLabel, body);
            StringAssert.DoesNotContain(CaughtLabel, body);

            // 테스트가 연 패널은 버튼으로 닫고 끝낸다.
            yield return DismissSummary();
        }

        // [정지] Village 의 그 칸에 섰다 (그날의 분 600, 진짜 시작 가방). extraSections 는 섹션 id 와 JSON 을 번갈아 준다.
        private IEnumerator LoadVillage(Vector2Int catCell, int day, params string[] extraSections)
        {
            yield return LoadWild(true, VillageRegionId, catCell, day, SeededMinute, null, extraSections);
            Assert.AreEqual(catCell, PlayerCell, "전제: 고양이가 준비한 칸에 있다");
        }

        // 자리 0 을 탭해 줍는다 (날 1 의 Village 자리 0 은 Dandelion 이다).
        private void PickSpotZero()
        {
            Assert.IsTrue(UseCell(_spotZero), "자리 0 의 동작이 받아들여지지 않았다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.DandelionItemId), "주운 것이 가방에 들어오지 않았다");
            Assert.AreEqual(1, Forage.ForagedToday, "주운 것이 오늘의 수에 잡히지 않았다");
        }
    }
}
