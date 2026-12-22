using System.Collections;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 목장의 동물 돌보기와 산출물을 Game 씬에서 확인한다: 축사가 열린 목장에만 동물이 보이고, 돌본 다음 날 아침에 산출물이 놓이고,
    /// 줍지 않고 여러 날 돌봐도 놓인 것은 하나고, 자리를 비운 날에는 돌봄이 없다. 날이 넘어가는 어떤 길도 장부를 바꾸지 않는다.
    /// 걸어가는 테스트만 [8배속] 이고 나머지는 [정지] 다 (주인의 Tend, Collect 를 직접 부른다. 주인은 거리를 보지 않는다).
    /// </summary>
    public sealed class RanchTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string FarmRegionId = "Farm";
        private const string FromFarmSpawnId = "FromFarm";
        private const string FromRanchSpawnId = "FromRanch";
        private const string QuestSectionId = "quest";
        private const string RanchSectionId = "ranch";

        // 그림의 이름. 빌더가 만든 파일의 이름과 같다.
        private const string ChickenSpriteName = "SPR_AnimalChicken_Stand";
        private const string CowSpriteName = "SPR_AnimalCow_Stand";
        // 땅에 놓인 산출물의 그림 (M11b S18: 가방 아이콘을 줄인 것이 아니라 땅에 놓이는 크기로 따로 그린 것).
        private const string EggGroundName = "SPR_Produce_Egg";
        private const string MilkGroundName = "SPR_Produce_Milk";

        // 동물 오브젝트의 자식 (그림).
        private const string AnimalSpriteChildName = "Body/Sprite";

        // 동물은 셋이다: 닭 둘(0, 1)과 소 하나(2).
        private const int AnimalCount = 3;
        private const int FirstChicken = 0;
        private const int SecondChicken = 1;
        private const int Cow = 2;

        // 날 2 에서 시작한다 (날 1 에 돌본 것의 산출물이 놓여 있을 수 있는 첫날).
        private const int FirstDay = 1;
        private const int StartDay = 2;
        private const int ThirdDay = 3;
        private const int FourthDay = 4;
        private const int FifthDay = 5;
        private const int SixthDay = 6;
        private const int MinuteAfterStart = SeededMinute + 1;

        // 그동안으로 넘기는 날 수와 돌아온 날.
        private const int ThreeAwayDays = 3;
        private const int TwoAwayDays = 2;

        // 고양이가 대상에 닿는 거리 (가로·세로 칸 차이 가운데 큰 쪽).
        private const int InteractRange = 1;

        // StandOnProductCell: 산출물의 칸에 선 채로 넘기는 프레임의 수.
        private const int FramesOnProductCell = 3;

        private const string CollectedLabel = "Collected";
        private const string ForcedSleepWithTwoCollected = "Dozed off. A neighbor carried you home.\nCollected: 2";

        private const float PositionTolerance = 0.001f;

        // 목장의 스폰 FromFarm, 동물이 서는 칸 셋, 산출물이 놓이는 칸 셋 (명세 6.3절). Village 의 스폰 Start, Farm 의 큰길과 문.
        // Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _ranchSpawn = new Vector2Int(1, 7);
        private readonly Vector2Int[] _animalCells =
        {
            new Vector2Int(5, 10), new Vector2Int(8, 10), new Vector2Int(17, 9),
        };

        private readonly Vector2Int[] _productCells =
        {
            new Vector2Int(5, 9), new Vector2Int(8, 9), new Vector2Int(17, 8),
        };

        private readonly Vector2Int _villageStart = new Vector2Int(7, 2);
        private readonly Vector2Int _farmRoad = new Vector2Int(25, 8);
        private readonly Vector2Int _gate = new Vector2Int(29, 8);

        [UnityTest]
        public IEnumerator Ranch_WhenOpen_ShowsThreeAnimalsOnTheirCells()
        {
            yield return LoadRanchOnStartDay(null);
            Region region = World.CurrentRegion;
            string[] spriteNames = { ChickenSpriteName, ChickenSpriteName, CowSpriteName };
            Assert.AreEqual(AnimalCount, Ranch.AnimalCount, "동물의 수");

            for (int i = 0; i < AnimalCount; i++)
            {
                Animal animal = AnimalObject(i);
                Assert.IsTrue(animal.gameObject.activeInHierarchy, "열린 목장에 동물이 꺼져 있다: " + i);
                AssertSamePosition(region.CellToWorld(_animalCells[i]), animal.transform.position, "동물이 제 칸의 가운데에 있지 않다: " + i);

                Sprite sprite = AnimalSprite(i).sprite;
                Assert.IsNotNull(sprite, "동물에 그림이 없다: " + i);
                Assert.AreEqual(spriteNames[i], sprite.name, "동물의 그림: " + i);

                Assert.IsTrue(region.TryGetInteractableAt(_animalCells[i], out Interactable found), "동물의 칸에 대상이 없다: " + i);
                Assert.AreSame(animal, found, "동물의 칸의 대상이 그 동물이 아니다: " + i);
            }
        }

        [UnityTest]
        public IEnumerator Ranch_UntendedAnimals_NoHeartsNoProducts()
        {
            yield return LoadRanchOnStartDay(null);
            Region region = World.CurrentRegion;

            for (int i = 0; i < AnimalCount; i++)
            {
                Assert.IsFalse(AnimalObject(i).IsHeartShown, "돌보지 않았는데 하트가 켜져 있다: " + i);
                Assert.IsFalse(ProductObject(i).gameObject.activeInHierarchy, "돌본 적이 없는데 산출물이 켜져 있다: " + i);
                Assert.IsFalse(region.TryGetInteractableAt(_productCells[i], out _), "빈 산출물의 칸에 대상이 있다: " + i);
                Assert.IsFalse(Ranch.IsTendedToday(i), "돌보지 않았는데 오늘 돌본 것으로 적혔다: " + i);
                Assert.IsFalse(Ranch.HasProduct(i), "돌본 적이 없는데 산출물이 있다: " + i);
            }
        }

        [UnityTest]
        public IEnumerator Tend_MarksTodayAndShowsHeart()
        {
            yield return LoadRanchOnStartDay(null);
            string bagBefore = BagText();

            Assert.IsTrue(Ranch.Tend(FirstChicken), "목장에서 동물을 돌보지 못했다");

            Assert.IsTrue(Ranch.IsTendedToday(FirstChicken), "돌봤는데 오늘 돌본 것으로 적히지 않았다");
            Assert.IsTrue(AnimalObject(FirstChicken).IsHeartShown, "돌봤는데 하트가 켜지지 않았다");

            // 다른 동물은 그대로다.
            Assert.IsFalse(Ranch.IsTendedToday(SecondChicken));
            Assert.IsFalse(Ranch.IsTendedToday(Cow));
            Assert.IsFalse(AnimalObject(SecondChicken).IsHeartShown, "돌보지 않은 동물의 하트가 켜졌다");
            Assert.IsFalse(AnimalObject(Cow).IsHeartShown, "돌보지 않은 동물의 하트가 켜졌다");

            // 돌봄은 가방을 건드리지 않고 그날에는 산출물도 없다.
            Assert.AreEqual(bagBefore, BagText(), "돌봄이 가방을 바꿨다");
            Assert.IsFalse(Ranch.HasProduct(FirstChicken), "돌본 그날에 산출물이 생겼다");
        }

        [UnityTest]
        public IEnumerator Tend_TwiceSameDay_SecondReturnsFalse()
        {
            yield return LoadRanchOnStartDay(null);
            Assert.IsTrue(Ranch.Tend(FirstChicken), "전제: 첫 돌봄");

            Assert.IsFalse(Ranch.Tend(FirstChicken), "같은 날 두 번 돌봐졌다");

            Assert.IsTrue(Ranch.IsTendedToday(FirstChicken));
            Assert.IsTrue(AnimalObject(FirstChicken).IsHeartShown, "두 번째 돌봄에 하트가 꺼졌다");
        }

        [UnityTest]
        public IEnumerator Sleep_AfterTend_ProductLiesNextMorning()
        {
            yield return LoadRanchOnStartDay(null);
            Assert.IsTrue(Ranch.Tend(FirstChicken), "전제: 0번을 돌봤다");
            Assert.IsTrue(Ranch.Tend(Cow), "전제: 2번을 돌봤다");

            yield return SleepToSummary();
            yield return DismissSummary();
            Assert.AreEqual(ThirdDay, Cycle.Day, "전제: 자고 일어나 다음 날이다");
            EnterRanch();

            AssertProductShows(FirstChicken, EggGroundName);
            AssertProductShows(Cow, MilkGroundName);
            Assert.IsFalse(ProductObject(SecondChicken).gameObject.activeInHierarchy, "돌보지 않은 동물의 산출물이 놓였다");

            // 어제의 돌봄은 오늘의 돌봄이 아니다.
            for (int i = 0; i < AnimalCount; i++)
            {
                Assert.IsFalse(AnimalObject(i).IsHeartShown, "새 날인데 하트가 켜져 있다: " + i);
            }
        }

        [UnityTest]
        public IEnumerator Sleep_WithoutTend_NoProduct()
        {
            yield return LoadRanchOnStartDay(null);

            yield return SleepToSummary();
            yield return DismissSummary();
            Assert.AreEqual(ThirdDay, Cycle.Day, "전제: 자고 일어나 다음 날이다");
            EnterRanch();

            for (int i = 0; i < AnimalCount; i++)
            {
                Assert.IsFalse(Ranch.HasProduct(i), "돌보지 않았는데 산출물이 있다: " + i);
                Assert.IsFalse(ProductObject(i).gameObject.activeInHierarchy, "돌보지 않았는데 산출물이 놓였다: " + i);
            }
        }

        [UnityTest]
        public IEnumerator Collect_AddsProductToBagAndHidesIt()
        {
            yield return LoadRanchOnStartDay(OneTendedYesterday(FirstChicken));
            Assert.IsTrue(Ranch.HasProduct(FirstChicken), "전제: 어제 돌본 동물의 산출물이 있다");
            Assert.IsTrue(ProductObject(FirstChicken).gameObject.activeInHierarchy, "전제: 산출물이 놓여 있다");

            Assert.IsTrue(Ranch.Collect(FirstChicken), "놓인 산출물을 줍지 못했다");

            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.EggItemId), "주운 달걀이 가방에 들어오지 않았다");
            Assert.IsFalse(ProductObject(FirstChicken).gameObject.activeInHierarchy, "주웠는데 산출물이 켜져 있다");
            Assert.AreEqual(1, Ranch.CollectedToday);

            // 한 동물은 하루에 한 번만 내준다.
            Assert.IsFalse(Ranch.Collect(FirstChicken), "주운 산출물이 다시 주워졌다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.EggItemId));
            Assert.AreEqual(1, Ranch.CollectedToday);
        }

        [UnityTest]
        public IEnumerator Collect_WhenBagFull_ShowsBagFullAndKeepsProduct()
        {
            // 열두 칸이 전부 낚싯대라 빈 칸이 없다.
            yield return LoadRanch(
                true,
                _ranchSpawn,
                StartDay,
                PlayModeTestHelpers.FullBagJson(Inventory.NoSelection),
                OneTendedYesterday(FirstChicken));
            Assert.IsTrue(Ranch.HasProduct(FirstChicken), "전제: 산출물이 있다");
            Assert.IsFalse(Notice.IsVisible, "전제: 안내가 떠 있지 않다");

            Assert.IsFalse(Ranch.Collect(FirstChicken), "가득 찬 가방으로 산출물이 주워졌다");

            Assert.IsTrue(Notice.IsVisible, "가방이 가득 찼다는 안내가 뜨지 않았다");
            Assert.AreEqual(BagFullNoticeText, Notice.Text);
            Assert.IsTrue(Ranch.HasProduct(FirstChicken), "줍지 못했는데 장부가 바뀌었다");
            Assert.IsTrue(ProductObject(FirstChicken).gameObject.activeInHierarchy, "줍지 못했는데 산출물이 꺼졌다");
            Assert.AreEqual(0, Ranch.CollectedToday);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.EggItemId));
        }

        [UnityTest]
        public IEnumerator UseCell_Product_CollectsWithTheActionButtonOncePerDay()
        {
            // M10d S4b: 동작 버튼으로 산출물을 거둔다 (S2·S3 가 PlayMode 로 보지 못한 대상). 산출물 옆에 서서 그 칸을 보고 누른다.
            yield return LoadRanchOnStartDay(OneTendedYesterday(Cow));
            Vector2Int productCell = _productCells[Cow];
            Assert.IsTrue(ProductObject(Cow).gameObject.activeInHierarchy, "전제: 소의 산출물이 놓여 있다");

            Assert.IsTrue(UseCell(productCell), "산출물을 본 동작 버튼이 거절됐다");

            Assert.AreEqual(ActionKind.Collect, Player.LastActed.Kind, "동작 버튼이 한 일이 산출물 거두기가 아니다");
            Assert.AreEqual(productCell, Player.LastActed.Cell, "동작 버튼이 다른 칸의 일을 했다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.MilkItemId), "거둔 우유가 가방에 들어오지 않았다");
            Assert.IsFalse(ProductObject(Cow).gameObject.activeInHierarchy, "거뒀는데 산출물이 켜져 있다");
            Assert.IsFalse(Ranch.HasProduct(Cow), "거뒀는데 장부에 산출물이 남았다");
            Assert.AreEqual(1, Ranch.CollectedToday);
            Assert.AreNotEqual(productCell, PlayerCell, "산출물의 칸 위에 올라섰다");

            // 거둔 칸에는 더 할 일이 없다. 다시 눌러도 하나 더 생기지 않는다.
            Assert.IsFalse(UseCell(productCell), "거둔 산출물의 칸에 할 일이 남았다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.MilkItemId), "거둔 산출물이 다시 거둬졌다");
            Assert.AreEqual(1, Ranch.CollectedToday);
        }

        [UnityTest]
        public IEnumerator StandOnProductCell_DoesNotCollect()
        {
            yield return LoadRanchOnStartDay(OneTendedYesterday(FirstChicken));

            // 줍기는 탭(도착한 Interact)으로만 일어난다. 그 칸을 밟고 있는 것으로는 줍지 않는다.
            StandAt(_productCells[FirstChicken]);
            for (int i = 0; i < FramesOnProductCell; i++)
            {
                yield return null;
            }

            Assert.AreEqual(_productCells[FirstChicken], PlayerCell, "전제: 고양이가 산출물의 칸에 있다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.EggItemId), "밟기만 했는데 주워졌다");
            Assert.IsTrue(Ranch.HasProduct(FirstChicken), "밟기만 했는데 장부가 바뀌었다");
        }

        [UnityTest]
        public IEnumerator TwoTendedDaysWithoutCollecting_LeaveOneProduct()
        {
            yield return LoadRanchOnStartDay(null);
            Assert.IsTrue(Ranch.Tend(FirstChicken), "전제: 날 2 의 돌봄");

            Cycle.SetTime(ThirdDay, SeededMinute);
            Assert.IsTrue(Ranch.HasProduct(FirstChicken), "돌본 다음 날에 산출물이 없다");
            Assert.IsTrue(Ranch.Tend(FirstChicken), "줍기 전에 다음 날의 돌봄이 되지 않았다");

            // 줍지 않고 이틀을 돌봤다. 놓인 것은 하나다.
            Cycle.SetTime(FourthDay, SeededMinute);
            Assert.IsTrue(Ranch.Collect(FirstChicken), "이틀 돌본 뒤의 산출물을 줍지 못했다");
            Assert.IsFalse(Ranch.Collect(FirstChicken), "이틀 돌봤다고 산출물이 둘 놓였다");

            Cycle.SetTime(FifthDay, SeededMinute);
            Assert.IsFalse(Ranch.HasProduct(FirstChicken), "주운 뒤 돌보지 않았는데 다음 날에 산출물이 있다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.EggItemId));
        }

        [UnityTest]
        public IEnumerator Away_ThreeDays_LeavesOneProductPerTendedAnimal()
        {
            yield return LoadRanchOnStartDay(null);
            yield return TendChickensAndComeBackAfterThreeDays();

            // 며칠을 비웠든 떠나기 전의 돌봄 하나가 산출물 하나다.
            Assert.IsTrue(Ranch.HasProduct(FirstChicken), "떠나기 전에 돌본 0번의 산출물이 없다");
            Assert.IsTrue(Ranch.HasProduct(SecondChicken), "떠나기 전에 돌본 1번의 산출물이 없다");
            Assert.IsFalse(Ranch.HasProduct(Cow), "돌보지 않은 2번의 산출물이 있다");

            Assert.IsTrue(Ranch.Collect(FirstChicken), "0번의 산출물을 줍지 못했다");
            Assert.IsTrue(Ranch.Collect(SecondChicken), "1번의 산출물을 줍지 못했다");

            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.EggItemId), "사흘을 비웠는데 달걀이 둘이 아니다");
            for (int i = 0; i < AnimalCount; i++)
            {
                Assert.IsFalse(Ranch.HasProduct(i), "주운 뒤에 산출물이 남았다 (비운 날만큼 쌓였다): " + i);
                Assert.IsFalse(Ranch.Collect(i), "주운 뒤에 또 주워졌다: " + i);
            }

            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.EggItemId));
        }

        [UnityTest]
        public IEnumerator Away_DoesNotTend()
        {
            yield return LoadRanchOnStartDay(null);
            yield return TendChickensAndComeBackAfterThreeDays();

            // 자리를 비운 날에는 돌봄이 없다. 돌아온 날도 아직 돌보지 않은 날이다.
            for (int i = 0; i < AnimalCount; i++)
            {
                Assert.IsFalse(Ranch.IsTendedToday(i), "자리를 비운 사이에 돌봐졌다: " + i);
                Assert.IsFalse(AnimalObject(i).IsHeartShown, "돌아온 날에 하트가 켜져 있다: " + i);
            }

            Assert.IsTrue(Ranch.Collect(FirstChicken), "떠나기 전에 돌본 것의 산출물을 줍지 못했다");
            Cycle.SetTime(SixthDay, SeededMinute);

            Assert.IsFalse(Ranch.HasProduct(FirstChicken), "돌아온 날에 돌보지 않았는데 다음 날에 산출물이 있다");
        }

        [UnityTest]
        public IEnumerator SetTime_ToNextDay_ProductAppearsAndHeartClears()
        {
            yield return LoadRanchOnStartDay(null);
            Assert.IsTrue(Ranch.Tend(SecondChicken), "전제: 1번을 돌봤다");
            Assert.IsTrue(AnimalObject(SecondChicken).IsHeartShown, "전제: 하트가 켜졌다");
            Assert.IsFalse(ProductObject(SecondChicken).gameObject.activeInHierarchy, "전제: 그날에는 산출물이 없다");

            // 자지 않아도 날짜만 바뀌면 된다. 장부는 그대로고 그림만 다시 그린다.
            Cycle.SetTime(ThirdDay, SeededMinute);

            Assert.IsFalse(AnimalObject(SecondChicken).IsHeartShown, "날이 바뀌었는데 하트가 켜져 있다");
            AssertProductShows(SecondChicken, EggGroundName);
        }

        [UnityTest]
        public IEnumerator ReenterRanch_SameDay_KeepsHeartsAndProducts()
        {
            yield return LoadRanchOnStartDay(OneTendedYesterday(FirstChicken));
            Assert.IsTrue(Ranch.Tend(SecondChicken), "전제: 1번을 돌봤다");

            Assert.IsTrue(World.WarpTo(FarmRegionId, FromRanchSpawnId), "Farm 으로 옮기지 못했다");
            for (int i = 0; i < AnimalCount; i++)
            {
                Assert.IsFalse(AnimalObject(i).gameObject.activeInHierarchy, "목장 밖에서 동물이 켜져 있다: " + i);
                Assert.IsFalse(ProductObject(i).gameObject.activeInHierarchy, "목장 밖에서 산출물이 켜져 있다: " + i);
            }

            EnterRanch();

            // 그림은 (장부, 오늘)에서 나온다. 새 지역 인스턴스에도 다시 알려져 있어야 탭된다.
            Assert.IsTrue(AnimalObject(SecondChicken).IsHeartShown, "다시 들어왔는데 오늘 돌본 동물의 하트가 없다");
            Assert.IsFalse(AnimalObject(FirstChicken).IsHeartShown);
            Assert.IsTrue(ProductObject(FirstChicken).gameObject.activeInHierarchy, "다시 들어왔는데 놓여 있던 산출물이 없다");
            Assert.IsTrue(
                World.CurrentRegion.TryGetInteractableAt(_productCells[FirstChicken], out Interactable found),
                "새 지역 인스턴스에서 산출물의 칸에 대상이 없다");
            Assert.AreSame(ProductObject(FirstChicken), found, "산출물의 칸의 대상이 그 산출물이 아니다");
        }

        [UnityTest]
        public IEnumerator Sleep_AfterCollect_SummaryHasCollectedLine()
        {
            yield return LoadRanchOnStartDay(PlayModeTestHelpers.RanchJson(
                PlayModeTestHelpers.RanchAnimalJson(FirstDay, 0, 0), PlayModeTestHelpers.RanchAnimalJson(FirstDay, 0, 0)));
            Assert.IsTrue(Ranch.Collect(FirstChicken), "0번의 산출물을 줍지 못했다");
            Assert.IsTrue(Ranch.Collect(SecondChicken), "1번의 산출물을 줍지 못했다");

            yield return SleepToSummary();
            Assert.AreEqual(ForcedSleepWithTwoCollected, SummaryPanel.BodyText);
            yield return DismissSummary();

            // 주운 날짜는 지워지지 않고 남는다. 다음 날의 정산에 다시 나오면 안 된다.
            yield return SleepToSummary();
            StringAssert.DoesNotContain(CollectedLabel, SummaryPanel.BodyText);

            // 테스트가 연 패널은 버튼으로 닫고 끝낸다.
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator TendAndCollect_OutsideRanchOrWhileLocked_DoNothing()
        {
            // (다) 새 게임: 의뢰를 완수하지 않았다. 목장에 옮겨 놓아도 동물이 보이지 않고 돌봐지지 않는다.
            yield return LoadGameFrozen();
            EnterRanch();
            Assert.IsFalse(Ranch.IsOpen, "전제: 새 게임의 축사는 닫혀 있다");
            for (int i = 0; i < AnimalCount; i++)
            {
                Assert.IsFalse(AnimalObject(i).gameObject.activeInHierarchy, "닫힌 축사의 목장에 동물이 켜져 있다: " + i);
            }

            Assert.IsFalse(Ranch.Tend(FirstChicken), "닫힌 축사에서 돌봐졌다");
            Assert.IsFalse(Ranch.IsTendedToday(FirstChicken));

            // (가) 축사는 열려 있지만 고양이가 Village 에 있다.
            yield return LoadWild(
                true,
                VillageRegionId,
                _villageStart,
                StartDay,
                SeededMinute,
                null,
                QuestSectionId,
                PlayModeTestHelpers.CompletedQuestJson(FirstDay),
                RanchSectionId,
                OneTendedYesterday(FirstChicken));
            Assert.IsTrue(Ranch.IsOpen, "전제: 의뢰를 완수한 저장이다");
            Assert.IsTrue(Ranch.HasProduct(FirstChicken), "전제: 장부에는 산출물이 있다");
            string bagBefore = BagText();

            Assert.IsFalse(Ranch.Tend(FirstChicken), "목장 밖에서 돌봐졌다");
            Assert.IsFalse(Ranch.Collect(FirstChicken), "목장 밖에서 주워졌다");

            Assert.AreEqual(bagBefore, BagText(), "목장 밖의 줍기가 가방을 바꿨다");
            Assert.IsFalse(Ranch.IsTendedToday(FirstChicken));
            Assert.IsTrue(Ranch.HasProduct(FirstChicken), "목장 밖의 줍기가 장부를 바꿨다");
            Assert.IsFalse(AnimalObject(FirstChicken).gameObject.activeInHierarchy, "Village 에서 동물이 켜져 있다");
            Assert.IsFalse(ProductObject(FirstChicken).gameObject.activeInHierarchy, "Village 에서 산출물이 켜져 있다");

            // (나) 그 자리에서 목장으로 옮기면 된다.
            EnterRanch();

            Assert.IsTrue(Ranch.Collect(FirstChicken), "목장에 들어왔는데 줍지 못했다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.EggItemId));
        }

        [UnityTest]
        public IEnumerator Cow_GivesMilk_ChickensGiveEggs()
        {
            string tendedYesterday = PlayModeTestHelpers.RanchAnimalJson(FirstDay, 0, 0);
            yield return LoadRanchOnStartDay(
                PlayModeTestHelpers.RanchJson(tendedYesterday, tendedYesterday, tendedYesterday));
            AssertProductShows(FirstChicken, EggGroundName);
            AssertProductShows(SecondChicken, EggGroundName);
            AssertProductShows(Cow, MilkGroundName);

            for (int i = 0; i < AnimalCount; i++)
            {
                Assert.IsTrue(Ranch.Collect(i), "산출물을 줍지 못했다: " + i);
            }

            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.EggItemId), "닭 둘의 달걀");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.MilkItemId), "소 하나의 우유");
            Assert.AreEqual(AnimalCount, Ranch.CollectedToday);
        }

        [UnityTest]
        public IEnumerator ClockChanged_SameDay_DoesNotRepaint()
        {
            yield return LoadRanchOnStartDay(null);
            Animal animal = AnimalObject(FirstChicken);
            Assert.IsTrue(animal.gameObject.activeInHierarchy, "전제: 0번 동물이 켜져 있다");

            // 다시 그렸다면 켜진다. 분마다 오는 ClockChanged 는 날짜가 같으면 아무것도 하지 않는다.
            animal.Hide();
            Cycle.SetTime(StartDay, MinuteAfterStart);
            Assert.IsFalse(animal.gameObject.activeInHierarchy, "날짜가 같은데 다시 그렸다");

            Cycle.SetTime(ThirdDay, SeededMinute);
            Assert.IsTrue(animal.gameObject.activeInHierarchy, "날짜가 바뀌었는데 다시 그리지 않았다");
        }

        // [8배속]
        [UnityTest]
        public IEnumerator WalkThroughGate_IntoRanch_ShowsAnimalsToUse()
        {
            yield return LoadWild(
                false,
                FarmRegionId,
                _farmRoad,
                FirstDay,
                SeededMinute,
                null,
                QuestSectionId,
                PlayModeTestHelpers.CompletedQuestJson(FirstDay));
            Time.timeScale = FastTimeScale;

            // 걸어서 들어오면 RegionEntered 가 지역 전환 도중에 온다. 그때 그리지 않으면 그 뒤에는 다시 그릴 계기가 없다.
            yield return WalkToCell(_gate);
            Assert.AreEqual(PlayModeTestHelpers.RanchRegionId, World.CurrentRegion.Id, "Ranch 로 넘어가지 않았다");

            for (int i = 0; i < AnimalCount; i++)
            {
                Assert.IsTrue(AnimalObject(i).gameObject.activeInHierarchy, "걸어서 들어온 목장에 동물이 보이지 않는다: " + i);
            }

            Vector2Int animalCell = _animalCells[FirstChicken];
            Assert.IsTrue(
                World.CurrentRegion.TryGetInteractableAt(animalCell, out Interactable found), "걸어서 들어온 목장의 동물의 칸에 대상이 없다");
            Assert.AreSame(AnimalObject(FirstChicken), found, "동물의 칸의 대상이 그 동물이 아니다");

            Assert.IsTrue(UseCell(animalCell), "동물의 칸의 동작이 받아들여지지 않았다");
            yield return PlayModeTestHelpers.WaitUntil(() => Ranch.IsTendedToday(FirstChicken), "걸어서 들어온 목장에서 동물을 돌봄");
        }

        [UnityTest]
        public IEnumerator Away_AfterCollect_SummaryHasNoCollectedLine()
        {
            yield return LoadRanchOnStartDay(OneTendedYesterday(FirstChicken));
            Assert.IsTrue(Ranch.Collect(FirstChicken), "전제: 떠나기 전에 하나 주웠다");

            // 그동안 정산은 같은 정산 하나로 하루의 끝을 날 수만큼 낸다. 넣는다면 수가 날 수 배가 된다.
            Assert.IsTrue(Cycle.SkipAhead(TwoAwayDays, true), "한가한데 날을 넘기지 못했다");
            yield return WaitForAwaySummary();

            StringAssert.DoesNotContain(CollectedLabel, SummaryPanel.BodyText);

            // 테스트가 연 패널은 버튼으로 닫고 끝낸다.
            yield return DismissSummary();
        }

        // ---- M10e S3: 목장의 사건 ----

        [UnityTest]
        public IEnumerator Touch_EachPress_PublishesOneAnimalTouched()
        {
            yield return LoadRanchOnStartDay(null);
            string chickenId = RanchData.GetAnimal(FirstChicken).Id;
            Vector3 chickenAt = World.CurrentRegion.CellToWorld(_animalCells[FirstChicken]);
            using (var touched = new EventLog<AnimalTouched>())
            {
                // 첫 손길: 돌봄이 적히고 기뻐한다.
                Assert.IsTrue(Ranch.Touch(FirstChicken), "전제: 오늘 첫 손길이다");
                Assert.AreEqual(1, touched.Count, "첫 손길의 수");
                Assert.AreEqual(chickenId, touched.Last.AnimalId);
                Assert.AreEqual(chickenAt, touched.Last.Position, "동물이 선 칸");
                Assert.IsTrue(touched.Last.IsTendedNow, "첫 손길에 돌봄이 적혔다");
                Assert.IsTrue(touched.Last.IsFirstTouch);

                // 또 누르면 둘 다 아니다. 그래도 누른 한 번에 하나다.
                Assert.IsFalse(Ranch.Touch(FirstChicken), "전제: 둘째 손길이다");
                Assert.AreEqual(2, touched.Count, "둘째 손길의 수");
                Assert.IsFalse(touched.Last.IsTendedNow);
                Assert.IsFalse(touched.Last.IsFirstTouch);

                // 돌봄만 (오는 연출 중의 누름): 처음이면 하나, 이미 돌봤으면 없다.
                Assert.IsTrue(Ranch.Tend(Cow), "전제: 소를 돌봤다");
                Assert.AreEqual(3, touched.Count, "돌봄의 수");
                Assert.AreEqual(RanchData.GetAnimal(Cow).Id, touched.Last.AnimalId);
                Assert.IsTrue(touched.Last.IsTendedNow);
                Assert.IsFalse(touched.Last.IsFirstTouch, "돌봄만으로는 첫 손길이 아니다");
                Assert.IsFalse(Ranch.Tend(Cow), "전제: 같은 날 두 번 돌보지 않는다");
                Assert.AreEqual(3, touched.Count, "돌보지 못한 누름이 났다");

                // 일꾼의 돌봄은 고양이의 손길이 아니다.
                Assert.IsTrue(Ranch.TendOn(SecondChicken, StartDay), "전제: 일꾼이 돌봤다");
                Assert.AreEqual(3, touched.Count, "일꾼의 돌봄이 손길로 났다");
            }
        }

        [UnityTest]
        public IEnumerator Collect_PublishesOneProductCollected_NotWhenNothingLies()
        {
            yield return LoadRanchOnStartDay(OneTendedYesterday(Cow));
            using (var collected = new EventLog<AnimalProductCollected>())
            {
                Assert.IsTrue(Ranch.Collect(Cow), "전제: 놓인 우유를 주웠다");

                Assert.AreEqual(1, collected.Count, "주운 수");
                Assert.AreEqual(RanchData.GetAnimal(Cow).Id, collected.Last.AnimalId);
                Assert.AreEqual(PlayModeTestHelpers.MilkItemId, collected.Last.ItemId);
                Assert.AreEqual(World.CurrentRegion.CellToWorld(_productCells[Cow]), collected.Last.Position, "산출물이 놓였던 칸");

                // 다시 주울 것이 없다.
                Assert.IsFalse(Ranch.Collect(Cow));
                Assert.IsFalse(Ranch.Collect(FirstChicken), "전제: 돌보지 않은 닭에게는 놓인 것이 없다");
                Assert.AreEqual(1, collected.Count, "주울 것이 없는데 났다");
            }
        }

        // [정지] 목장의 스폰에서 날 2 10:00 에 시작한다 (완수한 quest, 진짜 시작 가방). ranchJson 이 null 이면 장부가 없다.
        private IEnumerator LoadRanchOnStartDay(string ranchJson)
        {
            yield return LoadRanch(true, _ranchSpawn, StartDay, null, ranchJson);
            Assert.AreEqual(PlayModeTestHelpers.RanchRegionId, World.CurrentRegion.Id, "전제: 목장에서 시작한다");
            Assert.IsTrue(Ranch.IsOpen, "전제: 축사가 열려 있다");
        }

        // 날 2 에 닭 둘을 돌보고 사흘을 비운 뒤 (날 5) 목장으로 돌아온다.
        private IEnumerator TendChickensAndComeBackAfterThreeDays()
        {
            Assert.IsTrue(Ranch.Tend(FirstChicken), "전제: 0번을 돌봤다");
            Assert.IsTrue(Ranch.Tend(SecondChicken), "전제: 1번을 돌봤다");

            Assert.IsTrue(Cycle.SkipAhead(ThreeAwayDays, true), "한가한데 날을 넘기지 못했다");
            yield return WaitForAwaySummary();
            yield return DismissSummary();
            Assert.AreEqual(FifthDay, Cycle.Day, "전제: 사흘 뒤의 날로 돌아왔다");
            EnterRanch();
        }

        // 그 자리에서 목장으로 옮긴다 (Farm 에서 문을 지나 들어선 자리).
        private void EnterRanch()
        {
            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.RanchRegionId, FromFarmSpawnId), "Ranch 로 옮기지 못했다");
        }

        // 그 동물만 어제(날 1) 돌봤고 나머지는 빈 "ranch" 섹션. 날 2 에 그 동물의 산출물이 놓여 있다.
        private static string OneTendedYesterday(int index)
        {
            var animals = new string[index + 1];
            for (int i = 0; i < index; i++)
            {
                animals[i] = PlayModeTestHelpers.RanchAnimalJson(0, 0, 0);
            }

            animals[index] = PlayModeTestHelpers.RanchAnimalJson(FirstDay, 0, 0);
            return PlayModeTestHelpers.RanchJson(animals);
        }

        // 그 동물의 산출물이 켜져 있고, 그림이 땅에 놓이는 제 그림이고, 그 그림의 가운데가 제 칸의 가운데에 있다 (그림의 피벗은 발이다).
        private void AssertProductShows(int index, string spriteName)
        {
            AnimalProduct product = ProductObject(index);
            Assert.IsTrue(product.gameObject.activeInHierarchy, "산출물이 꺼져 있다: " + index);

            SpriteRenderer picture = product.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(picture.sprite, "켜진 산출물에 그림이 없다: " + index);
            Assert.AreEqual(spriteName, picture.sprite.name, "산출물의 그림: " + index);
            AssertSamePosition(
                World.CurrentRegion.CellToWorld(_productCells[index]), picture.bounds.center, "산출물이 제 칸의 가운데에 있지 않다: " + index);
        }

        private SpriteRenderer AnimalSprite(int index)
        {
            Transform sprite = AnimalObject(index).transform.Find(AnimalSpriteChildName);
            Assert.IsNotNull(sprite, "동물 아래에 그림이 없다: " + AnimalSpriteChildName);
            return sprite.GetComponent<SpriteRenderer>();
        }

        // 가방의 모든 칸을 글자로 적는다 (아이템과 수, 고른 칸). 가방이 그대로인지 견주는 데 쓴다.
        private string BagText()
        {
            var builder = new StringBuilder();
            for (int i = 0; i < Bag.SlotCount; i++)
            {
                builder.Append(Bag.GetItemId(i));
                builder.Append(':');
                builder.Append(Bag.GetCount(i).ToString(CultureInfo.InvariantCulture));
                builder.Append(',');
            }

            builder.Append(Bag.SelectedIndex.ToString(CultureInfo.InvariantCulture));
            return builder.ToString();
        }

        private static int Distance(Vector2Int from, Vector2Int to)
        {
            return Mathf.Max(Mathf.Abs(from.x - to.x), Mathf.Abs(from.y - to.y));
        }

        private static void AssertSamePosition(Vector3 expected, Vector3 actual, string message)
        {
            Assert.AreEqual(expected.x, actual.x, PositionTolerance, message + " (x)");
            Assert.AreEqual(expected.y, actual.y, PositionTolerance, message + " (y)");
        }
    }
}
