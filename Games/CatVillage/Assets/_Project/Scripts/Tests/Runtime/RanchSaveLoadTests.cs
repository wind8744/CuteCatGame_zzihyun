using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 세이브 섹션 "ranch" 를 Game 씬에서 확인한다: 오늘의 돌봄과 놓여 있는 산출물은 껐다 켜도 그대로고, 오늘 주운 것은 그날 밤의 정산에 나오고,
    /// 새 섹션이 없는 저장은 닫힌 문과 빈 장부로 시작하고, 벗어난 값은 빈 장부로 시작하되 의뢰의 완수는 그대로다. 전부 [정지] 다.
    /// </summary>
    public sealed class RanchSaveLoadTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string RanchSectionId = "ranch";

        // 섹션 "ranch" 버전 2 의 새 게임 골든 문자열 (모든 단계의 동물 여덟, 날짜는 전부 0, 단계 0). 한 번 통과한 뒤에는 고치지 않는다.
        private const string EmptyAnimalText = "{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":0}";
        private const string GoldenNewGameRanchText =
            "{\"_animals\":[" + EmptyAnimalText + "," + EmptyAnimalText + "," + EmptyAnimalText + "," + EmptyAnimalText + ","
            + EmptyAnimalText + "," + EmptyAnimalText + "," + EmptyAnimalText + "," + EmptyAnimalText + "],\"_level\":0}";

        // 섹션 "ranch" 버전 1 의 골든 문자열 (M10d 까지의 빌드가 쓴 글자): 동물 셋이고 단계의 칸이 없다.
        // 0번 닭은 어제(날 1) 돌봤고, 1번 닭은 산출물이 놓여 있고 (날 1 에 생김), 소는 어제 주웠다. 고치지 않는다.
        private const string GoldenLegacyRanchText =
            "{\"_animals\":[{\"_tendedDay\":1,\"_readyDay\":0,\"_collectedDay\":0},"
            + "{\"_tendedDay\":0,\"_readyDay\":1,\"_collectedDay\":0},"
            + "{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":1}]}";

        // 위의 저장을 읽은 뒤 다시 쓴 글자: 세 마리의 기록은 그대로고, 뒤의 다섯은 빈 기록이고, 단계는 0 이다.
        private const string LegacyResavedRanchText =
            "{\"_animals\":[{\"_tendedDay\":1,\"_readyDay\":0,\"_collectedDay\":0},"
            + "{\"_tendedDay\":0,\"_readyDay\":1,\"_collectedDay\":0},"
            + "{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":1},"
            + EmptyAnimalText + "," + EmptyAnimalText + "," + EmptyAnimalText + "," + EmptyAnimalText + "," + EmptyAnimalText
            + "],\"_level\":0}";

        // 5번: 돌본 날이 음수인 기록. 이 섹션의 주인은 스스로 음수를 쓰지 않는다.
        private const string BrokenRanchText = "{\"_animals\":[{\"_tendedDay\":-1,\"_readyDay\":0,\"_collectedDay\":0}]}";

        private const int AnimalCount = 3;
        private const int FirstChicken = 0;
        private const int SecondChicken = 1;
        private const int Cow = 2;

        private const int FirstDay = 1;
        private const int StartDay = 2;
        private const int ThirdDay = 3;

        // 정산 본문의 줄.
        private const string CollectedOneLine = "Collected: 1";

        // 목장의 스폰 FromFarm. Farm 의 큰길과 그 동쪽 끝의 문. Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _ranchSpawn = new Vector2Int(1, 7);
        private readonly Vector2Int _farmRoad = new Vector2Int(25, 8);
        private readonly Vector2Int _gate = new Vector2Int(29, 8);

        [UnityTest]
        public IEnumerator NewGame_Save_WritesRanchSectionGolden()
        {
            yield return LoadGameFrozen();

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            Assert.AreEqual(GoldenNewGameRanchText, PlayModeTestHelpers.ReadSection(SaveDirectory, RanchSectionId));
        }

        [UnityTest]
        public IEnumerator Relaunch_AfterTend_KeepsHeartAndGivesProductNextDay()
        {
            yield return LoadRanch(true, _ranchSpawn, StartDay, null, null);
            Assert.IsTrue(Ranch.Tend(Cow), "전제: 2번을 돌봤다");
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            yield return Relaunch(SceneNames.Game);

            Assert.AreEqual(PlayModeTestHelpers.RanchRegionId, World.CurrentRegion.Id, "전제: 목장에서 이어 한다");
            Assert.IsTrue(Ranch.IsTendedToday(Cow), "껐다 켠 뒤 오늘의 돌봄이 사라졌다");
            Assert.IsTrue(AnimalObject(Cow).IsHeartShown, "껐다 켠 뒤 하트가 켜지지 않았다");
            Assert.IsFalse(Ranch.HasProduct(Cow), "돌본 그날에 산출물이 있다");

            // 돌본 날이 저장됐으므로 다음 날 이어 해도 산출물이 있다.
            Cycle.SetTime(ThirdDay, SeededMinute);

            Assert.IsTrue(Ranch.HasProduct(Cow), "껐다 켠 뒤 다음 날에 산출물이 없다");
            Assert.IsTrue(ProductObject(Cow).gameObject.activeInHierarchy, "다음 날인데 산출물이 놓이지 않았다");
        }

        [UnityTest]
        public IEnumerator Relaunch_WithUncollectedProduct_KeepsIt()
        {
            string saved = PlayModeTestHelpers.RanchJson(
                PlayModeTestHelpers.RanchAnimalJson(0, 0, 0),
                PlayModeTestHelpers.RanchAnimalJson(FirstDay, 0, 0),
                PlayModeTestHelpers.RanchAnimalJson(0, 0, 0));
            yield return LoadRanch(true, _ranchSpawn, StartDay, null, saved);
            Assert.IsTrue(ProductObject(SecondChicken).gameObject.activeInHierarchy, "전제: 1번의 산출물이 놓여 있다");

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            yield return Relaunch(SceneNames.Game);

            Assert.IsTrue(Ranch.HasProduct(SecondChicken), "껐다 켠 뒤 줍지 않은 산출물이 사라졌다");
            Assert.IsTrue(ProductObject(SecondChicken).gameObject.activeInHierarchy, "껐다 켠 뒤 산출물이 놓여 있지 않다");

            // 줍지 않은 것은 날짜 그대로 적힌다 (옮겨 적거나 지우는 것이 없다).
            Assert.AreEqual(saved, PlayModeTestHelpers.ReadSection(SaveDirectory, RanchSectionId));
        }

        [UnityTest]
        public IEnumerator Load_SaveWithoutNewSections_IsLockedAndEmpty()
        {
            // 의뢰와 목장이 생기기 전의 저장: clock, world, inventory 뿐이다. 읽는 동안 오류 로그가 나면 테스트가 실패한다.
            yield return LoadWild(
                true, FarmRegionId, _farmRoad, FirstDay, SeededMinute, PlayModeTestHelpers.StarterBagJson());

            Assert.IsFalse(Quests.IsComplete, "섹션이 없는데 의뢰가 완수돼 있다");
            Assert.IsFalse(Ranch.IsOpen, "섹션이 없는데 축사가 열려 있다");
            Assert.IsFalse(World.CurrentRegion.WalkGrid.IsWalkable(_gate), "섹션이 없는데 문이 열려 있다");

            Assert.AreEqual(AnimalCount, Ranch.AnimalCount, "빈 장부의 동물의 수");
            for (int i = 0; i < AnimalCount; i++)
            {
                Assert.IsFalse(Ranch.IsTendedToday(i), "빈 장부에 돌봄이 있다: " + i);
                Assert.IsFalse(Ranch.HasProduct(i), "빈 장부에 산출물이 있다: " + i);
            }

            Assert.AreEqual(0, Ranch.CollectedToday);
            LogAssert.NoUnexpectedReceived();

            // 저장하면 빈 장부가 새 게임의 모양으로 적힌다.
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(GoldenNewGameRanchText, PlayModeTestHelpers.ReadSection(SaveDirectory, RanchSectionId));
        }

        [UnityTest]
        public IEnumerator Load_LegacyRanchSection_ReadsLevelZeroAndKeepsTheThreeRecords()
        {
            // 넓히기가 없던 빌드(M10d 까지)가 쓴 저장: 모든 섹션이 버전 1 이고 ranch 에는 동물 셋뿐이다. 읽는 동안 오류 로그가 나면 테스트가 실패한다.
            FreezeTime();
            PlayModeTestHelpers.WriteLegacySave(
                SaveDirectory,
                Now,
                "clock", PlayModeTestHelpers.ClockJson(StartDay, SeededMinute),
                "world", PlayModeTestHelpers.WorldJson(PlayModeTestHelpers.RanchRegionId, _ranchSpawn.x, _ranchSpawn.y),
                "quest", PlayModeTestHelpers.CompletedQuestJson(FirstDay),
                RanchSectionId, GoldenLegacyRanchText);
            yield return Relaunch(SceneNames.Game);

            // 0 단계이고 세 마리다. 기록은 그대로다: 0번 닭은 어제의 돌봄이 낸 산출물이, 1번 닭은 놓여 있던 산출물이 있고, 소는 어제 주웠다.
            Assert.AreEqual(0, Ranch.Level, "옛 저장의 축사가 0 단계가 아니다");
            Assert.AreEqual(AnimalCount, Ranch.AnimalCount, "옛 저장의 동물의 수");
            Assert.IsTrue(Ranch.HasProduct(FirstChicken), "어제의 돌봄이 사라졌다");
            Assert.IsTrue(Ranch.HasProduct(SecondChicken), "놓여 있던 산출물이 사라졌다");
            Assert.IsFalse(Ranch.HasProduct(Cow), "주운 소에게 산출물이 있다");
            for (int i = 0; i < AnimalCount; i++)
            {
                Assert.IsTrue(AnimalObject(i).gameObject.activeInHierarchy, "처음부터 있던 동물이 꺼져 있다: " + i);
                Assert.IsFalse(Ranch.IsTendedToday(i), "오늘의 돌봄이 생겼다: " + i);
            }

            Assert.IsFalse(AnimalObject(AnimalCount).gameObject.activeInHierarchy, "옛 저장에 넷째 동물이 보인다");
            LogAssert.NoUnexpectedReceived();

            // 다시 쓰면 버전 2 의 글자다: 세 마리의 기록은 그대로고, 뒤의 다섯은 빈 기록이고, 단계는 0 이다.
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(LegacyResavedRanchText, PlayModeTestHelpers.ReadSection(SaveDirectory, RanchSectionId));

            // 한 번 더 켜도 (이제 버전 2 로 읽는다) 같다.
            yield return Relaunch(SceneNames.Game);
            Assert.AreEqual(0, Ranch.Level);
            Assert.AreEqual(AnimalCount, Ranch.AnimalCount);
            Assert.IsTrue(Ranch.HasProduct(FirstChicken));
            Assert.IsTrue(Ranch.HasProduct(SecondChicken));
            Assert.IsFalse(Ranch.HasProduct(Cow));
        }

        [UnityTest]
        public IEnumerator Load_BrokenRanchRecord_WarnsAndLeavesThatAnimalEmpty()
        {
            // 음수 날짜가 든 기록 하나다. 목장의 주인이 그 동물만 빈 기록으로 두고 경고 한 줄을 남긴다 (M11 R2: 던지면 축사의 단계까지 잃는다).
            // 오류는 없다 (나면 테스트 러너가 실패로 만든다). 로그는 씬을 불러오는 중에 난다.
            LogAssert.Expect(LogType.Warning, new Regex("\\[Ranch\\] RestoreAdjusted"));
            yield return LoadRanch(true, _ranchSpawn, StartDay, null, BrokenRanchText);

            // 그 동물의 기록만 빈다. 의뢰는 정상이라 축사는 열려 있고 동물이 보인다.
            Assert.IsTrue(Ranch.IsOpen, "목장 섹션이 깨졌다고 축사가 닫혔다");
            Assert.AreEqual(PlayModeTestHelpers.RanchRegionId, World.CurrentRegion.Id);
            for (int i = 0; i < AnimalCount; i++)
            {
                Assert.IsTrue(AnimalObject(i).gameObject.activeInHierarchy, "열린 목장에 동물이 꺼져 있다: " + i);
                Assert.IsFalse(Ranch.IsTendedToday(i), "벗어난 값이 들어왔다: " + i);
                Assert.IsFalse(Ranch.HasProduct(i), "벗어난 값이 들어왔다: " + i);
                Assert.IsFalse(AnimalObject(i).IsHeartShown, "빈 장부인데 하트가 켜져 있다: " + i);
            }

            // 빈 장부에서 그대로 돌볼 수 있다.
            Assert.IsTrue(Ranch.Tend(FirstChicken), "빈 장부로 시작한 목장에서 돌보지 못했다");
        }

        [UnityTest]
        public IEnumerator Relaunch_CollectedBeforeQuit_AppearsInThatNightsSummary()
        {
            yield return LoadRanch(
                true,
                _ranchSpawn,
                StartDay,
                null,
                PlayModeTestHelpers.RanchJson(PlayModeTestHelpers.RanchAnimalJson(FirstDay, 0, 0)));
            Assert.IsTrue(Ranch.Collect(FirstChicken), "전제: 하나 주웠다");
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            yield return Relaunch(SceneNames.Game);
            Assert.AreEqual(1, Ranch.CollectedToday, "전제: 껐다 켠 뒤에도 오늘 주운 수가 남았다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.EggItemId), "전제: 껐다 켠 뒤에도 주운 것이 가방에 있다");

            yield return SleepToSummary();
            StringAssert.Contains(CollectedOneLine, SummaryPanel.BodyText);

            // 테스트가 연 패널은 버튼으로 닫고 끝낸다.
            yield return DismissSummary();
        }
    }
}
