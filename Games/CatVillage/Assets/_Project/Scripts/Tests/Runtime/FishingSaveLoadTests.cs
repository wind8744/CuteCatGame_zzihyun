using System.Collections;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 세이브 섹션 "fishing" 을 Game 씬에서 확인한다: 그날 잡은 수는 껐다 켜도 남아 그날 밤의 정산에 나오고, 낚시 중이라는 것은 저장되지 않고,
    /// 벗어난 값은 0 으로 시작하되 원본 파일을 지키고, 그동안 정산에는 잡은 수의 줄이 없다. 전부 [정지] 다.
    /// </summary>
    public sealed class FishingSaveLoadTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string FishingSectionId = "fishing";
        private const string CorruptSuffix = ".corrupt-";

        // 섹션 "fishing" 버전 1 의 골든 문자열 (3일째에 두 마리). 한 번 통과한 뒤에는 고치지 않는다.
        private const string GoldenFishingText = "{\"_day\":3,\"_count\":2}";
        private const int GoldenDay = 3;
        private const int GoldenCount = 2;
        private const int DayAfterGolden = 4;

        // 잡은 수가 음수인 저장.
        private const string NegativeCountText = "{\"_day\":3,\"_count\":-1}";

        // 정산 본문의 줄과 라벨.
        private const string CaughtOneLine = "Fish caught: 1";
        private const string CaughtLabel = "Fish caught";

        // 6번: 떠나기 전에 잡은 수와 자리를 비운 날 수.
        private const int CaughtBeforeLeaving = 2;
        private const long TwoDaysAway = 2L * PlayModeTestHelpers.AwayDaySeconds;

        // Farm 의 물가(풀)와 물의 가장자리. Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _shore = new Vector2Int(19, 10);
        private readonly Vector2Int _waterEdge = new Vector2Int(19, 11);

        [UnityTest]
        public IEnumerator Relaunch_CaughtBeforeQuit_AppearsInThatNightsSummary()
        {
            yield return LoadAtShore(SeededDay);
            CatchOne();
            Assert.AreEqual(1, Fishing.CaughtToday, "전제: 잡은 것이 오늘의 수에 잡혔다");
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            yield return Relaunch(SceneNames.Game);

            Assert.AreEqual(1, Fishing.CaughtToday, "껐다 켠 뒤 오늘 잡은 수가 사라졌다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CarpItemId), "껐다 켠 뒤 물고기가 사라졌다");

            yield return SleepToSummary();
            StringAssert.Contains(CaughtOneLine, SummaryPanel.BodyText);

            // 테스트가 연 패널은 버튼으로 닫고 끝낸다.
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Relaunch_WhileWaiting_ComesBackIdle()
        {
            yield return LoadAtShore(SeededDay);
            Assert.IsTrue(UseCell(_waterEdge), "전제: 드리웠다");
            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase, "전제: 기다리는 중이다");
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            yield return Relaunch(SceneNames.Game);

            // 낚시 중이라는 것은 저장하지 않는다.
            Assert.AreEqual(FishingPhase.Idle, Fishing.Phase, "껐다 켰는데 줄이 드리워져 있다");
            Assert.IsFalse(Bobber.activeInHierarchy, "껐다 켰는데 찌가 떠 있다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.CarpItemId), "잡지 않은 물고기가 가방에 있다");
            Assert.AreEqual(0, Fishing.CaughtToday);
            Assert.AreEqual(PlayModeTestHelpers.RodItemId, Bag.GetItemId(PlayModeTestHelpers.RodSlot), "끝 칸의 낚싯대");
        }

        [UnityTest]
        public IEnumerator Relaunch_GoldenFishingSection_RestoresCount()
        {
            yield return LoadAtShore(GoldenDay, FishingSectionId, GoldenFishingText);

            Assert.AreEqual(GoldenCount, Fishing.CaughtToday, "골든에 적힌 날의 잡은 수");
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(GoldenFishingText, PlayModeTestHelpers.ReadSection(SaveDirectory, FishingSectionId));

            // 같은 섹션을 다음 날의 시계와 함께 심는다. 지우는 코드 없이 오늘의 수는 0 이다.
            yield return LoadAtShore(DayAfterGolden, FishingSectionId, GoldenFishingText);

            Assert.AreEqual(0, Fishing.CaughtToday, "어제 잡은 수가 오늘의 수로 읽혔다");
        }

        [UnityTest]
        public IEnumerator Relaunch_NegativeCount_KeepsZeroAndPreservesFile()
        {
            // 낚시의 주인이 읽다가 던지고 SaveSystem 이 기록한다. 로그는 씬을 불러오는 중에 난다.
            LogAssert.Expect(LogType.Exception, new Regex("InvalidDataException"));
            yield return LoadAtShore(GoldenDay, FishingSectionId, NegativeCountText);

            Assert.AreEqual(0, Fishing.CaughtToday, "벗어난 값이 들어왔다");

            // 낚시 섹션만 기본 상태가 된다. 시계와 가방은 저장된 대로다.
            AssertClock(GoldenDay, SeededMinute);
            Assert.AreEqual(PlayModeTestHelpers.RodSlot, Bag.SelectedIndex, "가방이 저장된 대로가 아니다");

            // 심은 파일은 아직 그대로다. 덮어쓰기 전에 원본이 보존된다.
            string savePath = PlayModeTestHelpers.SaveFilePath(SaveDirectory);
            string original = File.ReadAllText(savePath);
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            string aside = savePath + CorruptSuffix + Now.ToString(CultureInfo.InvariantCulture);
            Assert.IsTrue(File.Exists(aside), "원본이 남아 있지 않다: " + aside);
            Assert.AreEqual(original, File.ReadAllText(aside));
        }

        [UnityTest]
        public IEnumerator Relaunch_SaveWithoutFishingSection_StartsAtZeroAndCanFish()
        {
            // 낚시가 생기기 전의 저장: fishing 섹션이 없다.
            yield return LoadAtShore(SeededDay);
            Assert.IsNull(
                PlayModeTestHelpers.ReadSection(SaveDirectory, FishingSectionId), "전제: 심은 저장에 fishing 섹션이 없다");
            Assert.AreEqual(0, Fishing.CaughtToday);

            CatchOne();

            Assert.AreEqual(1, Fishing.CaughtToday);
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(
                PlayModeTestHelpers.FishingJson(SeededDay, 1),
                PlayModeTestHelpers.ReadSection(SaveDirectory, FishingSectionId),
                "저장에 fishing 섹션이 생겨야 한다");
        }

        [UnityTest]
        public IEnumerator Away_CaughtBeforeLeaving_OmitsFishCaughtLine()
        {
            yield return LoadAtShore(
                SeededDay, FishingSectionId, PlayModeTestHelpers.FishingJson(SeededDay, CaughtBeforeLeaving));
            Assert.AreEqual(CaughtBeforeLeaving, Fishing.CaughtToday, "전제: 떠나기 전에 잡은 수");

            Now += TwoDaysAway;
            Cycle.Advance(0f);
            yield return WaitForAwaySummary();

            // 그동안 정산에는 잡은 수를 넣지 않는다. 넣으면 날마다 같은 정산에 더해져 떠나기 전의 수가 두 번 나온다.
            StringAssert.DoesNotContain(CaughtLabel, SummaryPanel.BodyText);

            yield return DismissSummary();
            Assert.AreEqual(0, Fishing.CaughtToday, "돌아온 날인데 떠나기 전의 수가 남았다");
        }

        // [정지] Farm 의 물가에 서서 낚싯대를 골랐다 (그날의 분 600). extraSections 는 섹션 id 와 JSON 을 번갈아 준다.
        private IEnumerator LoadAtShore(int day, params string[] extraSections)
        {
            yield return LoadWild(
                true, FarmRegionId, _shore, day, SeededMinute,
                PlayModeTestHelpers.StarterInventoryJson(PlayModeTestHelpers.RodSlot), extraSections);
            Assert.AreEqual(_shore, PlayerCell, "전제: 고양이가 물가에 있다");
        }

        // 드리우고, 입질을 부르고, 당겨서 한 마리를 잡는다 (날 1, 분 600 의 Farm 은 Carp 다).
        private void CatchOne()
        {
            Assert.IsTrue(UseCell(_waterEdge), "드리우는 동작이 받아들여지지 않았다");
            StartBite();
            Assert.IsTrue(UseCell(_waterEdge), "당기는 동작이 받아들여지지 않았다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CarpItemId), "잡은 물고기가 가방에 들어오지 않았다");
        }
    }
}
