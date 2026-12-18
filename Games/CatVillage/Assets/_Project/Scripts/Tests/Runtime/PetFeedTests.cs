using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 친구가 된 애완동물의 먹이와 친밀도를 Game 씬에서 확인한다: 하루 한 번 먹는 것을 주면 친밀도가 1 (좋아하는 것은 2) 오르고 하트가 뜬다.
    /// 어제 먹이를 못 받았으면 시무룩하고 (빈 밥그릇), 먹이면 그 호출 안에서 풀린다. 하루를 거른 것은 시무룩일 뿐이고,
    /// 굶은 둘째 날부터 아침마다 1 씩, 이어진 굶음 하나에 많아야 2 내린다. 정산은 새 날의 시작에서만 일어난다.
    /// 집에서 시작하고 저장의 동반은 빈 글자다. 친구 Sparrow 는 빈 집의 첫 후보 칸에 앉고 고양이는 그 이웃에 선다.
    /// </summary>
    public sealed class PetFeedTests : SceneTestBase
    {
        // 날짜. 날 3 에 시작한다. 어제는 날 2, 그저께는 날 1 이다.
        private const int FirstDay = 1;
        private const int SecondDay = 2;
        private const int ThirdDay = 3;
        private const int FourthDay = 4;
        private const int FifthDay = 5;
        private const int NinthDay = 9;

        // 친밀도. 하트 하나는 4 다.
        private const int NoBond = 0;
        private const int StartBond = 4;
        private const int BondAfterOneFeed = 5;
        private const int BondAfterFavorite = 6;
        private const int SeededBond = 6;
        private const int SeededBondAfterFeed = 7;
        private const int BondBelowTwoHearts = 7;
        private const int TwoHeartsBond = 8;
        private const int OtterBondAfterFavorite = 8;
        private const int BondAfterOneMiss = 5;
        private const int BondAfterTwoMisses = 4;

        // 네 번 자는 동안 아침마다의 친밀도 (날 4~7. 굶은 날 1, 2, 3, 4).
        private const int SleepCount = 4;

        private const string OneHeartText = "1/5";
        private const string TwoHeartsText = "2/5";
        private const string FiveHeartsText = "5/5";

        // 빈 집의 첫 후보 칸 둘 (Sparrow, 그다음 친구)과 둘 다에 닿는 고양이의 칸.
        private readonly Vector2Int _firstSpot = new Vector2Int(7, 1);
        private readonly Vector2Int _secondSpot = new Vector2Int(6, 1);
        private readonly Vector2Int _catCell = new Vector2Int(6, 2);

        [UnityTest]
        public IEnumerator Feed_FriendWithFood_AddsOneAndShowsTheHeart()
        {
            yield return LoadSparrow(true, ThirdDay, StartBond, SecondDay, Bag1(PlayModeTestHelpers.CloverItemId, 2));
            SelectItem(PlayModeTestHelpers.CloverItemId);

            Assert.IsTrue(UseCell(_firstSpot), "친구의 칸의 동작이 거절됐다");

            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "먹이가 정확히 하나 줄어야 한다");
            AssertSparrow(BondAfterOneFeed, ThirdDay);
            AssertNotice(PetFedPrefix + OneHeartText);
            Assert.AreSame(PetData.FedBadge, SparrowObject().BadgeSprite, "오늘 먹은 친구의 표시는 하트다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
            Assert.AreEqual(_catCell, PlayerCell, "닿는 칸인데 걸었다");
        }

        [UnityTest]
        public IEnumerator Feed_FavoriteFood_AddsTwo()
        {
            yield return LoadSparrow(true, ThirdDay, StartBond, SecondDay, Bag1(PlayModeTestHelpers.BerryItemId, 1));
            SelectItem(PlayModeTestHelpers.BerryItemId);

            Assert.IsTrue(UseCell(_firstSpot), "친구의 칸의 동작이 거절됐다");

            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.BerryItemId), "좋아하는 것이 줄지 않았다");
            AssertSparrow(BondAfterFavorite, ThirdDay);
            AssertNotice(PetFedPrefix + OneHeartText);
        }

        [UnityTest]
        public IEnumerator Feed_TwiceSameDay_SecondIsRefused()
        {
            yield return LoadSparrow(true, ThirdDay, StartBond, SecondDay, Bag1(PlayModeTestHelpers.CloverItemId, 2));
            SelectItem(PlayModeTestHelpers.CloverItemId);
            Assert.IsTrue(UseCell(_firstSpot), "전제: 첫 먹이의 동작");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "전제: 첫 먹이가 줄었다");
            string[] bag = SnapshotBag();

            Assert.IsTrue(UseCell(_firstSpot), "둘째 동작이 거절됐다");

            AssertNotice(PetAlreadyFedText);
            AssertBagUnchanged(bag, "오늘 이미 먹였는데 먹이가 줄었다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "오늘 이미 먹였는데 먹이가 줄었다");
            AssertSparrow(BondAfterOneFeed, ThirdDay);
        }

        [UnityTest]
        public IEnumerator Feed_ProduceItDoesNotEat_IsRefused()
        {
            yield return LoadSparrow(true, ThirdDay, StartBond, SecondDay, Bag1(PlayModeTestHelpers.MinnowItemId, 2));
            SelectItem(PlayModeTestHelpers.MinnowItemId);
            string[] bag = SnapshotBag();

            Assert.IsTrue(UseCell(_firstSpot), "친구의 칸의 동작이 거절됐다");

            AssertNotice(PetNotFoodText);
            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.MinnowItemId), "먹지 않는 것이 줄었다");
            AssertBagUnchanged(bag, "먹지 않는 것을 줬는데 가방이 바뀌었다");
            AssertSparrow(StartBond, SecondDay);
            Assert.IsNull(SparrowObject().BadgeSprite, "먹지 않았는데 표시가 떴다");
        }

        [UnityTest]
        public IEnumerator Feed_AtMaxBond_TakesTheFoodAndCountsTheDay()
        {
            yield return LoadSparrow(
                true, ThirdDay, PlayModeTestHelpers.PetMaxBond, SecondDay, Bag1(PlayModeTestHelpers.BerryItemId, 1));
            SelectItem(PlayModeTestHelpers.BerryItemId);

            Assert.IsTrue(UseCell(_firstSpot), "친구의 칸의 동작이 거절됐다");

            // 상한이어도 먹는다: 먹이가 줄고 오늘 먹인 것으로 적힌다 (내일 시무룩하지 않다).
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.BerryItemId), "상한의 친구가 먹이를 받지 않았다");
            AssertSparrow(PlayModeTestHelpers.PetMaxBond, ThirdDay);
            Assert.AreEqual(
                PlayModeTestHelpers.PetMaxHearts, Pets.GetHearts(PlayModeTestHelpers.SparrowPetId), "하트의 상한");
            AssertNotice(PetFedPrefix + FiveHeartsText);
        }

        [UnityTest]
        public IEnumerator Feed_CrossingAHeart_ReportsTheNewHearts()
        {
            yield return LoadSparrow(
                true, ThirdDay, BondBelowTwoHearts, SecondDay, Bag1(PlayModeTestHelpers.CloverItemId, 1));
            SelectItem(PlayModeTestHelpers.CloverItemId);

            Assert.IsTrue(UseCell(_firstSpot), "친구의 칸의 동작이 거절됐다");

            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "먹이가 줄지 않았다");
            AssertSparrow(TwoHeartsBond, ThirdDay);
            AssertNotice(PetFedPrefix + TwoHeartsText);
        }

        [UnityTest]
        public IEnumerator Sulky_NotFedYesterday_ShowsTheSulkDrop()
        {
            // 날 5 에 마지막으로 먹인 날이 3 이다: 어제(날 4)를 굶었다.
            yield return LoadSparrow(true, FifthDay, SeededBond, ThirdDay, null);

            Assert.IsTrue(Pets.IsSulky(PlayModeTestHelpers.SparrowPetId), "어제 굶었는데 시무룩하지 않다");
            Assert.AreSame(PetData.SulkBadge, SparrowObject().BadgeSprite, "시무룩한 친구의 표시는 빈 밥그릇이다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
            AssertSparrow(SeededBond, ThirdDay);
        }

        [UnityTest]
        public IEnumerator Sulky_FedNow_ClearsInTheSameCall()
        {
            yield return LoadSparrow(true, FifthDay, SeededBond, ThirdDay, Bag1(PlayModeTestHelpers.CloverItemId, 1));
            Assert.IsTrue(Pets.IsSulky(PlayModeTestHelpers.SparrowPetId), "전제: 시무룩하다");
            SelectItem(PlayModeTestHelpers.CloverItemId);

            Assert.IsTrue(UseCell(_firstSpot), "시무룩한 친구의 칸의 동작이 거절됐다");

            Assert.IsFalse(Pets.IsSulky(PlayModeTestHelpers.SparrowPetId), "먹였는데 시무룩이 풀리지 않았다");
            Assert.AreSame(PetData.FedBadge, SparrowObject().BadgeSprite, "먹인 그 호출 안에서 표시가 하트로 바뀌어야 한다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "먹이가 줄지 않았다");
            AssertSparrow(SeededBondAfterFeed, FifthDay);
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
        }

        [UnityTest]
        public IEnumerator DayStart_AfterAFedDay_KeepsTheBond()
        {
            yield return LoadSparrow(false, ThirdDay, SeededBond, SecondDay, Bag1(PlayModeTestHelpers.CloverItemId, 1));
            SelectItem(PlayModeTestHelpers.CloverItemId);
            Assert.IsTrue(UseCell(_firstSpot), "전제: 먹이의 동작");
            AssertSparrow(SeededBondAfterFeed, ThirdDay);

            yield return SleepToSummary();
            yield return DismissSummary();

            Assert.AreEqual(FourthDay, Cycle.Day, "날이 넘어가지 않았다");
            AssertSparrow(SeededBondAfterFeed, ThirdDay);
            Assert.IsFalse(Pets.IsSulky(PlayModeTestHelpers.SparrowPetId), "어제 먹였는데 시무룩하다");
            Assert.IsNull(SparrowObject().BadgeSprite, "새 날에는 아직 안 먹였는데 표시가 떠 있다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
        }

        [UnityTest]
        public IEnumerator DayStart_AfterOneMissedDay_SulksButKeepsTheBond()
        {
            yield return LoadSparrow(false, ThirdDay, SeededBond, SecondDay, null);
            Assert.IsFalse(Pets.IsSulky(PlayModeTestHelpers.SparrowPetId), "전제: 어제 먹였다");

            yield return SleepToSummary();
            yield return DismissSummary();

            // 굶은 날 1: 시무룩일 뿐 친밀도는 그대로다.
            Assert.AreEqual(FourthDay, Cycle.Day, "날이 넘어가지 않았다");
            AssertSparrow(SeededBond, SecondDay);
            Assert.IsTrue(Pets.IsSulky(PlayModeTestHelpers.SparrowPetId), "하루를 걸렀는데 시무룩하지 않다");
            Assert.AreSame(PetData.SulkBadge, SparrowObject().BadgeSprite, "시무룩한 친구의 표시는 빈 밥그릇이다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
        }

        [UnityTest]
        public IEnumerator DayStart_FourSleepsWithoutFood_LosesTwoInAll()
        {
            yield return LoadSparrow(false, ThirdDay, SeededBond, SecondDay, null);
            int[] expectedBonds = { SeededBond, BondAfterOneMiss, BondAfterTwoMisses, BondAfterTwoMisses };
            Assert.AreEqual(SleepCount, expectedBonds.Length, "전제: 아침마다의 기대값");

            for (int i = 0; i < SleepCount; i++)
            {
                yield return SleepToSummary();
                yield return DismissSummary();

                int day = FourthDay + i;
                string when = "날 " + day.ToString(CultureInfo.InvariantCulture);
                Assert.AreEqual(day, Cycle.Day, "날이 넘어가지 않았다");
                Assert.AreEqual(expectedBonds[i], Pets.GetBond(PlayModeTestHelpers.SparrowPetId), when + " 아침의 친밀도");
                Assert.IsTrue(Pets.IsFriend(PlayModeTestHelpers.SparrowPetId), "굶었다고 친구가 떠났다: " + when);
                Assert.IsTrue(Pets.IsSulky(PlayModeTestHelpers.SparrowPetId), "굶었는데 시무룩하지 않다: " + when);
                AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
            }

            AssertSparrow(BondAfterTwoMisses, SecondDay);
        }

        [UnityTest]
        public IEnumerator DayStart_AtZeroBond_StaysZero()
        {
            // 그저께(날 1) 먹였다. 이미 시무룩하다.
            yield return LoadSparrow(false, ThirdDay, NoBond, FirstDay, null);
            Assert.IsTrue(Pets.IsSulky(PlayModeTestHelpers.SparrowPetId), "전제: 시무룩하다");

            yield return SleepToSummary();
            yield return DismissSummary();

            // 굶은 날 2: 내릴 차례지만 0 아래로 가지 않고 떠나지도 않는다.
            Assert.AreEqual(FourthDay, Cycle.Day, "날이 넘어가지 않았다");
            AssertSparrow(NoBond, FirstDay);
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
            Assert.AreSame(PetData.SulkBadge, SparrowObject().BadgeSprite, "시무룩한 친구의 표시는 빈 밥그릇이다");
        }

        [UnityTest]
        public IEnumerator DayStart_TwoPets_AreSettledIndependently()
        {
            string pets = PlayModeTestHelpers.PetsJson(
                null,
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, SeededBond, FirstDay),
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.OtterPetId, SeededBond, FirstDay));
            yield return LoadPets(
                false,
                PlayModeTestHelpers.HomeRegionId,
                _catCell,
                ThirdDay,
                Bag1(PlayModeTestHelpers.MinnowItemId, 1),
                pets);
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _secondSpot);
            Assert.IsTrue(Pets.IsSulky(PlayModeTestHelpers.SparrowPetId), "전제: Sparrow 가 시무룩하다");
            Assert.IsTrue(Pets.IsSulky(PlayModeTestHelpers.OtterPetId), "전제: Otter 가 시무룩하다");

            // 수달만 먹인다 (좋아하는 것).
            SelectItem(PlayModeTestHelpers.MinnowItemId);
            Assert.IsTrue(UseCell(_secondSpot), "수달의 칸의 동작이 거절됐다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.MinnowItemId), "먹이가 줄지 않았다");
            AssertPetLedger(
                PlayModeTestHelpers.OtterPetId, PlayModeTestHelpers.PetTameFeeds, true, OtterBondAfterFavorite, ThirdDay);
            AssertSparrow(SeededBond, FirstDay);

            yield return SleepToSummary();
            yield return DismissSummary();

            // Sparrow 는 굶은 날 2 라 1 내리고, Otter 는 어제 먹어 그대로다.
            Assert.AreEqual(FourthDay, Cycle.Day, "날이 넘어가지 않았다");
            AssertSparrow(BondAfterOneMiss, FirstDay);
            Assert.IsTrue(Pets.IsSulky(PlayModeTestHelpers.SparrowPetId), "굶은 Sparrow 가 시무룩하지 않다");
            AssertPetLedger(
                PlayModeTestHelpers.OtterPetId, PlayModeTestHelpers.PetTameFeeds, true, OtterBondAfterFavorite, ThirdDay);
            Assert.IsFalse(Pets.IsSulky(PlayModeTestHelpers.OtterPetId), "어제 먹은 Otter 가 시무룩하다");
        }

        [UnityTest]
        public IEnumerator SetTime_ToALaterDay_SulksWithoutLosingBond()
        {
            yield return LoadSparrow(true, ThirdDay, SeededBond, SecondDay, null);
            Assert.IsFalse(Pets.IsSulky(PlayModeTestHelpers.SparrowPetId), "전제: 어제 먹였다");

            Cycle.SetTime(NinthDay, SeededMinute);

            // 시무룩은 날짜의 함수다. 정산은 새 날의 시작에서만 일어나므로 친밀도는 그대로다.
            Assert.IsTrue(Pets.IsSulky(PlayModeTestHelpers.SparrowPetId), "날이 지났는데 시무룩하지 않다");
            Assert.AreSame(PetData.SulkBadge, SparrowObject().BadgeSprite, "날짜가 바뀌면 표시를 다시 그려야 한다");
            AssertSparrow(SeededBond, SecondDay);
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
        }

        // 집의 고양이 칸에서 그 날 10:00 에 시작한다. 친구는 Sparrow 하나고 (친밀도, 마지막으로 먹인 날) 동반은 없다.
        private IEnumerator LoadSparrow(bool isFrozen, int day, int bond, int lastFedDay, string inventoryJson)
        {
            string pets = PlayModeTestHelpers.PetsJson(
                null, PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, bond, lastFedDay));
            yield return LoadPets(isFrozen, PlayModeTestHelpers.HomeRegionId, _catCell, day, inventoryJson, pets);
            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "전제: 집에서 시작한다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
        }

        // 시작 가방의 칸 4 에 그 아이템을 count 개 든 가방.
        private static string Bag1(string itemId, int count)
        {
            return PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(itemId, count));
        }

        private Pet SparrowObject()
        {
            return PetObject(Pets.IndexOf(PlayModeTestHelpers.SparrowPetId));
        }

        // Sparrow 의 장부: 언제나 친구이고 진행은 가득 차 있다.
        private void AssertSparrow(int bond, int lastFedDay)
        {
            AssertPetLedger(
                PlayModeTestHelpers.SparrowPetId, PlayModeTestHelpers.PetTameFeeds, true, bond, lastFedDay);
        }

        // 안내가 그 글자로 떠 있다.
        private void AssertNotice(string expected)
        {
            Assert.IsTrue(Notice.IsVisible, "안내가 떠 있지 않다. 기대: " + expected);
            Assert.AreEqual(expected, Notice.Text, "안내의 글자");
        }
    }
}
