using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 자리를 비운 사이의 애완동물을 Game 씬에서 확인한다: 비운 날도 깨어서 넘긴 날과 같은 길로 아침마다 정산한다.
    /// 끄는 날에 먹였으면 하루는 아무 일도 없고, 이틀째에 시무룩하고, 사흘째에 1 내린다. 이어진 굶음 하나에 많아야 2 내리고 친구는 사라지지 않는다.
    /// 길들이던 진행과 마지막으로 먹인 날은 그대로 남는다.
    /// 전부 [정지] 다. 저장을 쓰고 시각을 민 뒤 다시 켠다. 집에서 시작하고 동반은 없다. 친구 Sparrow 는 빈 집의 첫 후보 칸에 앉는다.
    /// </summary>
    public sealed class PetAwayTests : SceneTestBase
    {
        // 날짜. 날 3 에 끈다.
        private const int SecondDay = 2;
        private const int ThirdDay = 3;
        private const int FourthDay = 4;
        private const int FifthDay = 5;
        private const int SixthDay = 6;
        private const int TenthDay = 10;

        // 비운 시간 (초). 하루가 AwayDaySeconds 이고 상한은 사흘이다.
        private const long OneDayAway = PlayModeTestHelpers.AwayDaySeconds;
        private const long TwoDaysAway = 2L * PlayModeTestHelpers.AwayDaySeconds;
        private const long ThreeDaysAway = 3L * PlayModeTestHelpers.AwayDaySeconds;
        private const long TenDaysAway = 10L * PlayModeTestHelpers.AwayDaySeconds;

        // 깨어서 건너뛰는 날 수.
        private const int SkippedDays = 7;

        // 친밀도.
        private const int NoBond = 0;
        private const int SeededBond = 6;
        private const int BondAfterOneLoss = 5;
        private const int BondAfterTwoLosses = 4;

        // 길들이던 수달의 진행.
        private const int OtterProgress = 2;

        // 집의 한가운데와, 빈 집의 첫 후보 칸.
        private readonly Vector2Int _center = new Vector2Int(4, 3);
        private readonly Vector2Int _firstSpot = new Vector2Int(7, 1);

        [UnityTest]
        public IEnumerator Away_OneDay_NoSulkAndNoLoss()
        {
            yield return AwayFrom(SparrowFedOn(ThirdDay), OneDayAway);

            // 끄는 날에 먹였다. 날 4 의 아침에는 어제 먹은 것이다.
            Assert.AreEqual(FourthDay, Cycle.Day, "하루가 넘어가지 않았다");
            AssertSparrow(SeededBond, ThirdDay);
            Assert.IsFalse(Pets.IsSulky(PlayModeTestHelpers.SparrowPetId), "어제 먹였는데 시무룩하다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
            Assert.IsNull(SparrowObject().BadgeSprite, "오늘 먹지도 시무룩하지도 않은데 표시가 떴다");
        }

        [UnityTest]
        public IEnumerator Away_TwoDays_SulksButKeepsTheBond()
        {
            yield return AwayFrom(SparrowFedOn(ThirdDay), TwoDaysAway);

            // 날 5 의 아침은 굶은 첫날이다. 봐준다.
            Assert.AreEqual(FifthDay, Cycle.Day, "이틀이 넘어가지 않았다");
            AssertSparrow(SeededBond, ThirdDay);
            AssertSulkingAtHome();
        }

        [UnityTest]
        public IEnumerator Away_ThreeDaysOrMore_LosesOne()
        {
            yield return AwayFrom(SparrowFedOn(ThirdDay), TenDaysAway);

            // 아무리 오래 비워도 사흘이다. 날 6 의 아침이 굶은 둘째 날이다.
            Assert.AreEqual(SixthDay, Cycle.Day, "비운 날의 상한은 사흘이다");
            AssertSparrow(BondAfterOneLoss, ThirdDay);
            AssertSulkingAtHome();
        }

        [UnityTest]
        public IEnumerator SkipAhead_SevenDays_LosesOnlyTwo()
        {
            yield return LoadPets(true, PlayModeTestHelpers.HomeRegionId, _center, ThirdDay, null, SparrowFedOn(ThirdDay));
            AssertSparrow(SeededBond, ThirdDay);

            Assert.IsTrue(Cycle.SkipAhead(SkippedDays, true), "한가한데 날을 넘기지 못했다");
            yield return WaitForAwaySummary();
            yield return DismissSummary();

            // 이어진 굶음 하나에 많아야 2 내린다.
            Assert.AreEqual(TenthDay, Cycle.Day, "이레가 넘어가지 않았다");
            AssertSparrow(BondAfterTwoLosses, ThirdDay);
            Assert.IsTrue(Pets.IsSulky(PlayModeTestHelpers.SparrowPetId), "굶었는데 시무룩하지 않다");
        }

        [UnityTest]
        public IEnumerator Away_WildProgressAndFriends_AreKept()
        {
            string otter = PlayModeTestHelpers.PetJson(
                PlayModeTestHelpers.OtterPetId, OtterProgress, PetRoster.NoDay, NoBond, ThirdDay);
            string seeded = PlayModeTestHelpers.PetsJson(
                null, PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, SeededBond, ThirdDay), otter);

            yield return AwayFrom(seeded, ThreeDaysAway);

            Assert.AreEqual(SixthDay, Cycle.Day, "사흘이 넘어가지 않았다");
            AssertPetLedger(PlayModeTestHelpers.OtterPetId, OtterProgress, false, NoBond, ThirdDay);
            AssertSparrow(BondAfterOneLoss, ThirdDay);

            Saver.SaveNow();

            // 두 항목이 그대로 적힌다. 바뀐 것은 Sparrow 의 친밀도뿐이다.
            string expected = PlayModeTestHelpers.PetsJson(
                null, PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, BondAfterOneLoss, ThirdDay), otter);
            Assert.AreEqual(
                expected, PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.PetsSectionId), "비운 뒤의 섹션");
        }

        [UnityTest]
        public IEnumerator Away_OneDayWithoutFeedingThatDay_SulksButKeepsTheBond()
        {
            yield return AwayFrom(SparrowFedOn(SecondDay), OneDayAway);

            // 끄는 날에 먹이지 않았다. 날 4 의 아침이 굶은 첫날이다.
            Assert.AreEqual(FourthDay, Cycle.Day, "하루가 넘어가지 않았다");
            AssertSparrow(SeededBond, SecondDay);
            AssertSulkingAtHome();
        }

        [UnityTest]
        public IEnumerator Away_ThreeDaysWithoutFeedingThatDay_LosesTwo()
        {
            yield return AwayFrom(SparrowFedOn(SecondDay), ThreeDaysAway);

            // 아침마다 굶은 날이 1, 2, 3 이다. 둘째와 셋째에 내린다.
            Assert.AreEqual(SixthDay, Cycle.Day, "사흘이 넘어가지 않았다");
            AssertSparrow(BondAfterTwoLosses, SecondDay);
            AssertSulkingAtHome();
        }

        // 집의 한가운데에서 날 3 에 끈 저장을 쓰고, 시각을 민 뒤 다시 켜서 그동안 정산을 닫는다.
        private IEnumerator AwayFrom(string petsJson, long awaySeconds)
        {
            FreezeTime();
            PlayModeTestHelpers.WriteSave(
                SaveDirectory,
                Now,
                "clock",
                PlayModeTestHelpers.ClockJson(ThirdDay, SeededMinute),
                "world",
                PlayModeTestHelpers.WorldJson(PlayModeTestHelpers.HomeRegionId, _center.x, _center.y),
                PlayModeTestHelpers.PetsSectionId,
                petsJson);
            Now += awaySeconds;

            yield return Relaunch(SceneNames.Game);
            yield return WaitForAwaySummary();
            yield return DismissSummary();
            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "전제: 집에서 깨어난다");
        }

        // 친구 Sparrow 하나 (친밀도 6) 가 그 날에 마지막으로 먹은 저장. 동반은 없다.
        private static string SparrowFedOn(int lastFedDay)
        {
            return PlayModeTestHelpers.PetsJson(
                null, PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, SeededBond, lastFedDay));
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

        // 시무룩한 채로 집의 자리에 빈 밥그릇과 함께 있다.
        private void AssertSulkingAtHome()
        {
            Assert.IsTrue(Pets.IsSulky(PlayModeTestHelpers.SparrowPetId), "굶었는데 시무룩하지 않다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
            Assert.AreSame(PetData.SulkBadge, SparrowObject().BadgeSprite, "시무룩한 친구의 표시는 빈 밥그릇이다");
        }
    }
}
