using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 야생의 작은 동물을 Game 씬에서 확인한다: 날 1 에는 아무도 없고, 오는 날에만 자기 지역의 정해진 칸에 서고, 한 번 먹이를 받으면 친해질 때까지 매일 온다.
    /// 그 종이 먹는 것을 고른 채 그 칸을 탭하면 하나가 줄고 진행이 1 오른다 (하루 한 번). 세 번이면 친구가 되어 야생을 떠난다.
    /// 먹이의 테스트는 가방의 수와 장부의 수 넷을 함께 본다. [정지] 의 탭은 닿는 칸에서만 하고, 걸어가서 일어나는 것은 시간을 흘리고 조건으로 기다린다.
    /// </summary>
    public sealed class PetWildTests : SceneTestBase
    {
        private const string FromVillageSpawnId = "FromVillage";
        private const string FromFarmSpawnId = "FromFarm";

        private const string CarrotItemId = "Carrot";
        private const string SpriteChildName = "Sprite";

        // 날짜. 참새는 날 2·4·9 에, 수달은 날 3 에, 다람쥐는 날 5 에 온다. 날 1 에는 아무도 없다.
        private const int FirstDay = 1;
        private const int FourthDay = 4;
        private const int NinthDay = 9;

        // 장부의 빈 값과, 먹이 한 번·두 번의 진행.
        private const int NoDay = 0;
        private const int NoBond = 0;
        private const int NoProgress = 0;
        private const int OneFeed = 1;
        private const int TwoFeeds = 2;

        // 닿는 거리 (칸, 대각선 포함).
        private const int Reach = 1;

        // 야생의 칸: 참새와 수달은 Village, 다람쥐는 Farm.
        private readonly Vector2Int _sparrowCell = new Vector2Int(29, 15);
        private readonly Vector2Int _otterCell = new Vector2Int(16, 17);
        private readonly Vector2Int _squirrelCell = new Vector2Int(15, 11);

        // 참새의 칸의 이웃, 참새에게서 먼 풀밭, Village 에서 Farm 으로 가는 포털과 그 앞.
        private readonly Vector2Int _besideSparrow = new Vector2Int(28, 15);
        private readonly Vector2Int _farFromSparrow = new Vector2Int(22, 13);
        private readonly Vector2Int _farmPortal = new Vector2Int(39, 10);
        private readonly Vector2Int _beforeFarmPortal = new Vector2Int(38, 10);

        [UnityTest]
        public IEnumerator Wild_DayOne_NobodyAppearsAnywhere()
        {
            yield return LoadVillage(true, _besideSparrow, FirstDay, null, null);

            AssertAllHidden("날 1 의 Village");
            Assert.IsFalse(Pets.CanUseAt(_sparrowCell), "날 1 인데 참새의 칸에 탭이 있다");
            Assert.IsFalse(Pets.CanUseAt(_otterCell), "날 1 인데 수달의 칸에 탭이 있다");

            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.FarmRegionId, FromVillageSpawnId), "Farm 으로 옮기지 못했다");

            AssertAllHidden("날 1 의 Farm");
            Assert.IsFalse(Pets.CanUseAt(_squirrelCell), "날 1 인데 다람쥐의 칸에 탭이 있다");
        }

        [UnityTest]
        public IEnumerator Wild_VisitDay_SparrowStandsOnItsCell()
        {
            yield return LoadVillage(true, _besideSparrow, PlayModeTestHelpers.SparrowVisitDay, null, null);

            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _sparrowCell);
            int index = Pets.IndexOf(PlayModeTestHelpers.SparrowPetId);
            Pet sparrow = PetObject(index);
            Assert.AreSame(PetData.GetPet(index).Sprite, SpriteOf(sparrow).sprite, "참새의 그림이 종의 것이 아니다");
            Assert.IsNull(sparrow.BadgeSprite, "먹이지 않은 야생의 것에 표시가 떠 있다");
            Assert.IsTrue(Pets.CanUseAt(_sparrowCell), "참새가 선 칸에 탭이 없다");
            AssertPetHidden(PlayModeTestHelpers.OtterPetId);
            AssertPetHidden(PlayModeTestHelpers.SquirrelPetId);
        }

        [UnityTest]
        public IEnumerator Wild_QuietDay_SparrowIsGoneAndOtterIsThere()
        {
            yield return LoadVillage(true, _besideSparrow, PlayModeTestHelpers.SparrowQuietDay, null, null);

            AssertPetHidden(PlayModeTestHelpers.SparrowPetId);
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _otterCell);

            // 날짜만 바뀌어도 다시 그린다 (하루의 끝도 새 날의 시작도 없다).
            Cycle.SetTime(FourthDay, SeededMinute);

            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _sparrowCell);
            AssertPetHidden(PlayModeTestHelpers.OtterPetId);
        }

        [UnityTest]
        public IEnumerator Wild_OtherRegion_ShowsOnlyInItsOwnRegion()
        {
            yield return LoadVillage(true, _besideSparrow, PlayModeTestHelpers.SquirrelVisitDay, null, null);
            AssertPetHidden(PlayModeTestHelpers.SquirrelPetId);

            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.FarmRegionId, FromVillageSpawnId), "Farm 으로 옮기지 못했다");
            AssertPetAt(PlayModeTestHelpers.SquirrelPetId, _squirrelCell);

            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.VillageRegionId, FromFarmSpawnId), "Village 로 옮기지 못했다");
            AssertPetHidden(PlayModeTestHelpers.SquirrelPetId);

            // 같은 동작의 두 번째: 다시 들어가도 같은 칸에 선다.
            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.FarmRegionId, FromVillageSpawnId), "Farm 으로 다시 옮기지 못했다");
            AssertPetAt(PlayModeTestHelpers.SquirrelPetId, _squirrelCell);
        }

        [UnityTest]
        public IEnumerator Wild_WalkingInThroughThePortal_IsShownAfterTheTransition()
        {
            yield return LoadVillage(false, _beforeFarmPortal, PlayModeTestHelpers.SquirrelVisitDay, null, null);
            AssertPetHidden(PlayModeTestHelpers.SquirrelPetId);

            // 걸어서 넘어가면 RegionEntered 가 전환 도중에 온다.
            yield return WalkToCell(_farmPortal);
            Assert.AreEqual(PlayModeTestHelpers.FarmRegionId, World.CurrentRegion.Id, "포털로 걸어 들어가 Farm 에 서지 않았다");

            AssertPetAt(PlayModeTestHelpers.SquirrelPetId, _squirrelCell);
            Assert.IsTrue(Pets.CanUseAt(_squirrelCell), "전환이 끝났는데 다람쥐의 칸에 탭이 없다");
        }

        [UnityTest]
        public IEnumerator Wild_TapWithEmptyHand_AsksForFoodAndChangesNothing()
        {
            yield return LoadVillage(true, _besideSparrow, PlayModeTestHelpers.SparrowVisitDay, null, null);
            Assert.IsNull(Bag.SelectedItem, "전제: 고른 것이 없다");
            string[] bag = SnapshotBag();

            Assert.IsTrue(UseCell(_sparrowCell), "참새의 칸의 탭이 거절됐다");

            AssertNotice(PetHungryText);
            AssertPetLedger(PlayModeTestHelpers.SparrowPetId, NoProgress, false, NoBond, NoDay);
            AssertBagUnchanged(bag, "먹이 없이 탭했는데 가방이 바뀌었다");
            Assert.AreEqual(_besideSparrow, PlayerCell, "닿는 칸인데 걸었다");
            Assert.IsNull(PetObject(Pets.IndexOf(PlayModeTestHelpers.SparrowPetId)).BadgeSprite, "먹이지 않았는데 표시가 떴다");
        }

        [UnityTest]
        public IEnumerator Wild_TapWithFoodInReach_TakesOneAndCountsOne()
        {
            yield return LoadVillage(true, _besideSparrow, PlayModeTestHelpers.SparrowVisitDay, CloverBag(3), null);
            SelectItem(PlayModeTestHelpers.CloverItemId);

            Assert.IsTrue(UseCell(_sparrowCell), "참새의 칸의 탭이 거절됐다");

            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "먹이가 정확히 하나 줄어야 한다");
            AssertPetLedger(
                PlayModeTestHelpers.SparrowPetId, OneFeed, false, NoBond, PlayModeTestHelpers.SparrowVisitDay);
            AssertNotice(PetLikedPrefix + "1/3");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _sparrowCell);
            Assert.AreSame(
                PetData.FedBadge,
                PetObject(Pets.IndexOf(PlayModeTestHelpers.SparrowPetId)).BadgeSprite,
                "오늘 먹은 야생의 것의 표시는 하트다");
            Assert.AreEqual(_besideSparrow, PlayerCell, "닿는 칸인데 걸었다");
        }

        [UnityTest]
        public IEnumerator Wild_SecondFoodSameDay_IsRefused()
        {
            yield return LoadVillage(true, _besideSparrow, PlayModeTestHelpers.SparrowVisitDay, CloverBag(3), null);
            SelectItem(PlayModeTestHelpers.CloverItemId);
            Assert.IsTrue(UseCell(_sparrowCell), "전제: 첫 먹이의 탭");
            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "전제: 첫 먹이가 줄었다");
            string[] bag = SnapshotBag();

            Assert.IsTrue(UseCell(_sparrowCell), "둘째 탭이 거절됐다");

            AssertNotice(PetAlreadyFedText);
            AssertBagUnchanged(bag, "오늘 이미 먹였는데 먹이가 줄었다");
            AssertPetLedger(
                PlayModeTestHelpers.SparrowPetId, OneFeed, false, NoBond, PlayModeTestHelpers.SparrowVisitDay);
        }

        [UnityTest]
        public IEnumerator Wild_TapWithProduceItDoesNotEat_KeepsIt()
        {
            string bag = PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CarrotItemId, 2));
            yield return LoadVillage(true, _besideSparrow, PlayModeTestHelpers.SparrowVisitDay, bag, null);
            SelectItem(CarrotItemId);
            string[] snapshot = SnapshotBag();

            Assert.IsTrue(UseCell(_sparrowCell), "참새의 칸의 탭이 거절됐다");

            AssertNotice(PetNotFoodText);
            Assert.AreEqual(2, Bag.CountOf(CarrotItemId), "먹지 않는 것이 줄었다");
            AssertBagUnchanged(snapshot, "먹지 않는 것을 줬는데 가방이 바뀌었다");
            AssertPetLedger(PlayModeTestHelpers.SparrowPetId, NoProgress, false, NoBond, NoDay);
        }

        [UnityTest]
        public IEnumerator Wild_TapWithDish_KeepsIt()
        {
            string bag = PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CarrotCakeItemId, 1));
            yield return LoadVillage(true, _besideSparrow, PlayModeTestHelpers.SparrowVisitDay, bag, null);
            SelectItem(PlayModeTestHelpers.CarrotCakeItemId);
            string[] snapshot = SnapshotBag();

            Assert.IsTrue(UseCell(_sparrowCell), "참새의 칸의 탭이 거절됐다");

            // 요리는 어느 종의 먹는 것도 아니다. 먹히지도 않는다 (먹기는 자기 칸의 탭이다).
            AssertNotice(PetNotFoodText);
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CarrotCakeItemId), "요리가 줄었다");
            AssertBagUnchanged(snapshot, "요리를 줬는데 가방이 바뀌었다");
            Assert.IsFalse(Cooking.IsFed, "애완동물의 칸을 눌렀는데 고양이가 먹었다");
            AssertPetLedger(PlayModeTestHelpers.SparrowPetId, NoProgress, false, NoBond, NoDay);
        }

        // S5 에서 지움: 탭 걷기가 주제다 (멀리 탭하면 걸어가서 한다). 새 조작은 걸어가지 않는다 (M10d 분류표 B). 대신하는 시험: ActionOfferTests.Act_WildPetInFront_FeedsIt.
        [UnityTest]
        public IEnumerator Wild_TapFromAfar_WalksBesideItThenFeeds()
        {
            yield return LoadVillage(false, _farFromSparrow, PlayModeTestHelpers.SparrowVisitDay, CloverBag(3), null);
            Time.timeScale = FastTimeScale;
            SelectItem(PlayModeTestHelpers.CloverItemId);

            Assert.IsTrue(TapCell(_sparrowCell), "먼 참새의 칸의 탭이 거절됐다");
            Assert.AreEqual(3, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "걸어가기도 전에 먹이가 줄었다");
            yield return PlayModeTestHelpers.WaitUntil(
                () => !Mover.IsMoving && Pets.GetTameCount(PlayModeTestHelpers.SparrowPetId) == OneFeed,
                "참새 옆까지 걸어가 먹이를 줌");

            Vector2Int cat = PlayerCell;
            Assert.AreNotEqual(_sparrowCell, cat, "참새의 칸 위에 올라섰다");
            Assert.LessOrEqual(
                Mathf.Max(Mathf.Abs(cat.x - _sparrowCell.x), Mathf.Abs(cat.y - _sparrowCell.y)),
                Reach,
                "참새에 닿는 칸에서 멈춰야 한다");
            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "먹이가 정확히 하나 줄어야 한다");
            AssertPetLedger(
                PlayModeTestHelpers.SparrowPetId, OneFeed, false, NoBond, PlayModeTestHelpers.SparrowVisitDay);
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _sparrowCell);
        }

        [UnityTest]
        public IEnumerator Wild_OnceFed_ComesBackOnAQuietDay()
        {
            // 날 2 에 한 번 먹였다. 날 3 은 참새가 오지 않는 날이지만 진행 중인 종은 매일 온다.
            string pets = PlayModeTestHelpers.PetsJson(
                null,
                PlayModeTestHelpers.PetJson(
                    PlayModeTestHelpers.SparrowPetId, OneFeed, NoDay, NoBond, PlayModeTestHelpers.SparrowVisitDay));
            yield return LoadVillage(true, _besideSparrow, PlayModeTestHelpers.SparrowQuietDay, CloverBag(2), pets);

            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _sparrowCell);
            Assert.IsNull(
                PetObject(Pets.IndexOf(PlayModeTestHelpers.SparrowPetId)).BadgeSprite, "어제 먹은 것의 표시가 오늘도 떠 있다");

            SelectItem(PlayModeTestHelpers.CloverItemId);
            Assert.IsTrue(UseCell(_sparrowCell), "참새의 칸의 탭이 거절됐다");

            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "먹이가 정확히 하나 줄어야 한다");
            AssertPetLedger(
                PlayModeTestHelpers.SparrowPetId, TwoFeeds, false, NoBond, PlayModeTestHelpers.SparrowQuietDay);
            AssertNotice(PetLikedPrefix + "2/3");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _sparrowCell);
        }

        [UnityTest]
        public IEnumerator Wild_ThirdFood_BecomesAFriendAndLeavesTheWild()
        {
            // 함께 다니는 것이 이미 있다 (Otter). 새 친구는 집으로 간다.
            string pets = PlayModeTestHelpers.PetsJson(
                PlayModeTestHelpers.OtterPetId,
                PlayModeTestHelpers.FriendJson(
                    PlayModeTestHelpers.OtterPetId, PlayModeTestHelpers.PetStartBond, PlayModeTestHelpers.SparrowQuietDay),
                PlayModeTestHelpers.PetJson(
                    PlayModeTestHelpers.SparrowPetId, TwoFeeds, NoDay, NoBond, PlayModeTestHelpers.SparrowQuietDay));
            yield return LoadVillage(true, _besideSparrow, FourthDay, CloverBag(1), pets);
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _sparrowCell);
            SelectItem(PlayModeTestHelpers.CloverItemId);

            Assert.IsTrue(UseCell(_sparrowCell), "참새의 칸의 탭이 거절됐다");

            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "마지막 먹이가 줄지 않았다");
            AssertPetLedger(
                PlayModeTestHelpers.SparrowPetId,
                PlayModeTestHelpers.PetTameFeeds,
                true,
                PlayModeTestHelpers.PetStartBond,
                FourthDay);
            AssertNotice(PetBefriendedHomeText);
            AssertPetHidden(PlayModeTestHelpers.SparrowPetId);
            Assert.IsFalse(Pets.CanUseAt(_sparrowCell), "친구가 되어 떠났는데 야생의 칸에 탭이 남았다");
            AssertPetLedger(
                PlayModeTestHelpers.OtterPetId,
                PlayModeTestHelpers.PetTameFeeds,
                true,
                PlayModeTestHelpers.PetStartBond,
                PlayModeTestHelpers.SparrowQuietDay);
        }

        [UnityTest]
        public IEnumerator Wild_Friend_NeverAppearsWildAgain()
        {
            string pets = PlayModeTestHelpers.PetsJson(
                null,
                PlayModeTestHelpers.FriendJson(
                    PlayModeTestHelpers.SparrowPetId, PlayModeTestHelpers.PetStartBond, FirstDay));
            yield return LoadVillage(true, _besideSparrow, PlayModeTestHelpers.SparrowVisitDay, null, pets);

            // 참새가 오는 날 셋 (2, 4, 9). 친구는 야생에 다시 나타나지 않는다.
            AssertPetHidden(PlayModeTestHelpers.SparrowPetId);
            Assert.IsFalse(Pets.CanUseAt(_sparrowCell), "친구인데 야생의 칸에 탭이 있다");

            Cycle.SetTime(FourthDay, SeededMinute);
            AssertPetHidden(PlayModeTestHelpers.SparrowPetId);

            Cycle.SetTime(NinthDay, SeededMinute);
            AssertPetHidden(PlayModeTestHelpers.SparrowPetId);
            Assert.IsFalse(Pets.CanUseAt(_sparrowCell), "친구인데 야생의 칸에 탭이 있다");
            Assert.IsTrue(Pets.IsFriend(PlayModeTestHelpers.SparrowPetId), "친구가 야생으로 돌아갔다");
        }

        // Village 의 그 칸에서 그 날 10:00 에 시작한다. inventoryJson 이 null 이면 시작 가방, petsJson 이 null 이면 "pets" 섹션이 없다.
        private IEnumerator LoadVillage(bool isFrozen, Vector2Int catCell, int day, string inventoryJson, string petsJson)
        {
            yield return LoadPets(isFrozen, PlayModeTestHelpers.VillageRegionId, catCell, day, inventoryJson, petsJson);
            Assert.AreEqual(PlayModeTestHelpers.VillageRegionId, World.CurrentRegion.Id, "전제: Village 에서 시작한다");
            Assert.AreEqual(day, Cycle.Day, "전제: 심은 날짜");
        }

        // 시작 가방의 칸 4 에 Clover 를 count 개 든 가방.
        private static string CloverBag(int count)
        {
            return PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CloverItemId, count));
        }

        private void AssertAllHidden(string where)
        {
            for (int i = 0; i < PetData.PetCount; i++)
            {
                Assert.IsFalse(PetObject(i).IsShown, where + " 에 애완동물이 켜져 있다: " + PetData.GetPet(i).Id);
                Assert.IsFalse(Pets.IsShown(PetData.GetPet(i).Id), where + " 에 애완동물이 놓여 있다: " + PetData.GetPet(i).Id);
            }
        }

        // 안내가 그 글자로 떠 있다.
        private void AssertNotice(string expected)
        {
            Assert.IsTrue(Notice.IsVisible, "안내가 떠 있지 않다. 기대: " + expected);
            Assert.AreEqual(expected, Notice.Text, "안내의 글자");
        }

        private static SpriteRenderer SpriteOf(Pet pet)
        {
            Transform sprite = pet.transform.Find(SpriteChildName);
            Assert.IsNotNull(sprite, pet.name + " 아래에 그림이 없다: " + SpriteChildName);
            return sprite.GetComponent<SpriteRenderer>();
        }
    }
}
