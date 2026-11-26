using System;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 호감도의 점수, 단계, 하루 한 번 규칙을 Unity 없이 확인한다.
    /// 수치는 에셋이 아니라 테스트가 넘긴다 (단계당 100, 최고 5단계, 상한 500).
    /// </summary>
    public sealed class FriendshipTests
    {
        private const string Mochi = "Mochi";
        private const string Nabi = "Nabi";
        private const string UnknownId = "Ghost";
        private const int MochiIndex = 0;
        private const int NabiIndex = 1;
        private const int PointsPerLevel = 100;
        private const int MaxLevel = 5;
        private const int MaxPoints = 500;
        private const int TalkPoints = 10;
        private const int NeutralGiftPoints = 20;
        private const int LikedGiftPoints = 40;
        private const int LovedGiftPoints = 80;

        // 할당을 재는 동안 대화를 부르는 횟수.
        private const int MeasuredTalks = 100;

        [TestCase(0, MaxLevel)]
        [TestCase(PointsPerLevel, 0)]
        public void Constructor_InvalidSettings_Throws(int pointsPerLevel, int maxLevel)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Friendship(pointsPerLevel, maxLevel));
        }

        [Test]
        public void Constructor_HugeSettings_SaturatesMaxPoints()
        {
            var friendship = new Friendship(int.MaxValue, 2);

            // 곱이 int 를 넘어도 음수가 되지 않는다.
            Assert.AreEqual(int.MaxValue, friendship.MaxPoints);
        }

        [Test]
        public void Register_NewResident_StartsAtZeroWithNoDays()
        {
            Friendship friendship = CreateFriendship();

            Assert.AreEqual(2, friendship.Count);
            Assert.AreEqual(Nabi, friendship.GetId(NabiIndex));
            Assert.AreEqual(0, friendship.GetPoints(NabiIndex));
            Assert.AreEqual(0, friendship.GetLevel(NabiIndex));
            Assert.AreEqual(Friendship.NeverDay, friendship.GetLastTalkDay(NabiIndex));
            Assert.AreEqual(Friendship.NeverDay, friendship.GetLastGiftDay(NabiIndex));
        }

        [TestCase("")]
        [TestCase(null)]
        [TestCase(Mochi)]
        public void Register_InvalidId_Throws(string residentId)
        {
            Friendship friendship = CreateFriendship();

            Assert.Catch<ArgumentException>(() => friendship.Register(residentId));

            Assert.AreEqual(2, friendship.Count);
        }

        [Test]
        public void IndexOf_KnownAndUnknownId_ReturnsIndexOrMinusOne()
        {
            Friendship friendship = CreateFriendship();

            Assert.AreEqual(NabiIndex, friendship.IndexOf(Nabi));
            Assert.AreEqual(-1, friendship.IndexOf(UnknownId));
            Assert.AreEqual(-1, friendship.IndexOf(string.Empty));
            Assert.AreEqual(-1, friendship.IndexOf(null));
        }

        [Test]
        public void Talk_FirstTimeToday_AddsPointsAndRemembersDay()
        {
            Friendship friendship = CreateFriendship();

            int added = friendship.Talk(MochiIndex, 3, TalkPoints);

            Assert.AreEqual(TalkPoints, added);
            Assert.AreEqual(TalkPoints, friendship.GetPoints(MochiIndex));
            Assert.AreEqual(3, friendship.GetLastTalkDay(MochiIndex));
            Assert.AreEqual(0, friendship.GetLastGiftDay(MochiIndex));
        }

        [Test]
        public void Talk_SecondTimeSameDay_AddsNothing()
        {
            Friendship friendship = CreateFriendship();
            friendship.Talk(MochiIndex, 3, TalkPoints);

            int added = friendship.Talk(MochiIndex, 3, TalkPoints);

            Assert.AreEqual(0, added);
            Assert.AreEqual(TalkPoints, friendship.GetPoints(MochiIndex));
        }

        [Test]
        public void Talk_NextDay_AddsAgain()
        {
            Friendship friendship = CreateFriendship();
            friendship.Talk(MochiIndex, 3, TalkPoints);

            friendship.Talk(MochiIndex, 4, TalkPoints);

            Assert.AreEqual(20, friendship.GetPoints(MochiIndex));
            Assert.AreEqual(4, friendship.GetLastTalkDay(MochiIndex));
        }

        [Test]
        public void Talk_OtherResidentSameDay_IsCountedSeparately()
        {
            Friendship friendship = CreateFriendship();

            friendship.Talk(MochiIndex, 3, TalkPoints);
            friendship.Talk(NabiIndex, 3, TalkPoints);

            Assert.AreEqual(TalkPoints, friendship.GetPoints(MochiIndex));
            Assert.AreEqual(TalkPoints, friendship.GetPoints(NabiIndex));
        }

        [Test]
        public void Talk_AfterSkippedDays_AddsOnce()
        {
            Friendship friendship = CreateFriendship();
            friendship.Talk(MochiIndex, 3, TalkPoints);

            // 사흘을 비운 뒤에도 그날의 한 번만 받는다.
            friendship.Talk(MochiIndex, 6, TalkPoints);
            Assert.AreEqual(20, friendship.GetPoints(MochiIndex));

            friendship.Talk(MochiIndex, 6, TalkPoints);
            Assert.AreEqual(20, friendship.GetPoints(MochiIndex));
        }

        [Test]
        public void Talk_EarlierDayThanLast_StillAdds()
        {
            Friendship friendship = CreateFriendship();
            friendship.Set(MochiIndex, 50, 37, 0);

            // 날짜가 뒤로 돌아간 저장. "마지막 날보다 뒤"로 판정하면 0 이다.
            int added = friendship.Talk(MochiIndex, 1, TalkPoints);

            Assert.AreEqual(TalkPoints, added);
            Assert.AreEqual(1, friendship.GetLastTalkDay(MochiIndex));
        }

        [Test]
        public void Talk_NearCap_StopsAtMaxPoints()
        {
            Friendship friendship = CreateFriendship();
            friendship.Set(MochiIndex, 495, 0, 0);

            int added = friendship.Talk(MochiIndex, 2, TalkPoints);

            Assert.AreEqual(5, added);
            Assert.AreEqual(MaxPoints, friendship.GetPoints(MochiIndex));
        }

        [Test]
        public void Talk_AtCap_AddsNothingButRemembersDay()
        {
            Friendship friendship = CreateFriendship();
            friendship.Set(MochiIndex, MaxPoints, 0, 0);

            int added = friendship.Talk(MochiIndex, 2, TalkPoints);

            Assert.AreEqual(0, added);
            Assert.AreEqual(MaxPoints, friendship.GetPoints(MochiIndex));
            Assert.AreEqual(2, friendship.GetLastTalkDay(MochiIndex));
        }

        [TestCase(MochiIndex, 0, TalkPoints)]
        [TestCase(MochiIndex, 3, -1)]
        [TestCase(9, 3, TalkPoints)]
        public void Talk_InvalidArgument_ThrowsAndChangesNothing(int index, int day, int points)
        {
            Friendship friendship = CreateFriendship();
            friendship.Set(MochiIndex, 30, 2, 1);

            Assert.Throws<ArgumentOutOfRangeException>(() => friendship.Talk(index, day, points));

            AssertState(friendship, MochiIndex, 30, 2, 1);
        }

        [TestCase(false, 1, true)]
        [TestCase(true, 4, false)]
        [TestCase(true, 5, true)]
        public void CanGift_DayAroundLastGift_FollowsInequality(bool hasGiftOnDayFour, int day, bool expected)
        {
            Friendship friendship = CreateFriendship();
            if (hasGiftOnDayFour)
            {
                friendship.Gift(MochiIndex, 4, NeutralGiftPoints);
            }

            Assert.AreEqual(expected, friendship.CanGift(MochiIndex, day));
        }

        [Test]
        public void Gift_FirstToday_AddsPointsAndRemembersDay()
        {
            Friendship friendship = CreateFriendship();

            int added = friendship.Gift(MochiIndex, 4, LovedGiftPoints);

            // 선물은 대화의 날을 쓰지 않는다.
            Assert.AreEqual(LovedGiftPoints, added);
            Assert.AreEqual(LovedGiftPoints, friendship.GetPoints(MochiIndex));
            Assert.AreEqual(4, friendship.GetLastGiftDay(MochiIndex));
            Assert.AreEqual(0, friendship.GetLastTalkDay(MochiIndex));
        }

        [Test]
        public void Gift_SecondTimeSameDay_ThrowsAndChangesNothing()
        {
            Friendship friendship = CreateFriendship();
            friendship.Gift(MochiIndex, 4, LovedGiftPoints);

            Assert.Throws<InvalidOperationException>(() => friendship.Gift(MochiIndex, 4, LovedGiftPoints));

            AssertState(friendship, MochiIndex, LovedGiftPoints, 0, 4);
        }

        [Test]
        public void Gift_AndTalkSameDay_AreIndependent()
        {
            Friendship friendship = CreateFriendship();

            // 선물한 날에도 그날의 첫 대화는 점수를 받는다.
            Assert.AreEqual(LikedGiftPoints, friendship.Gift(MochiIndex, 4, LikedGiftPoints));
            Assert.AreEqual(TalkPoints, friendship.Talk(MochiIndex, 4, TalkPoints));
            Assert.AreEqual(50, friendship.GetPoints(MochiIndex));

            // 대화한 날에도 선물을 받는다.
            friendship.Talk(NabiIndex, 4, TalkPoints);
            Assert.IsTrue(friendship.CanGift(NabiIndex, 4));
            Assert.AreEqual(NeutralGiftPoints, friendship.Gift(NabiIndex, 4, NeutralGiftPoints));
            Assert.AreEqual(30, friendship.GetPoints(NabiIndex));
        }

        [Test]
        public void Gift_NearCap_StopsAtMaxPoints()
        {
            Friendship friendship = CreateFriendship();
            friendship.Set(MochiIndex, 480, 0, 0);

            int added = friendship.Gift(MochiIndex, 2, LovedGiftPoints);

            Assert.AreEqual(20, added);
            Assert.AreEqual(MaxPoints, friendship.GetPoints(MochiIndex));
            Assert.AreEqual(2, friendship.GetLastGiftDay(MochiIndex));
        }

        [TestCase(0, 0)]
        [TestCase(99, 0)]
        [TestCase(100, 1)]
        [TestCase(199, 1)]
        [TestCase(250, 2)]
        [TestCase(499, 4)]
        [TestCase(500, 5)]
        public void GetLevel_Points_FloorsPerLevelUpToMax(int points, int expectedLevel)
        {
            Friendship friendship = CreateFriendship();
            friendship.Set(MochiIndex, points, 0, 0);

            Assert.AreEqual(expectedLevel, friendship.GetLevel(MochiIndex));
        }

        [TestCase(-1, 2, 1)]
        [TestCase(501, 2, 1)]
        [TestCase(30, -1, 1)]
        [TestCase(30, 2, -1)]
        public void Set_OutOfRange_ThrowsAndChangesNothing(int points, int lastTalkDay, int lastGiftDay)
        {
            Friendship friendship = CreateFriendship();
            friendship.Set(MochiIndex, 30, 2, 1);

            Assert.Throws<ArgumentOutOfRangeException>(
                () => friendship.Set(MochiIndex, points, lastTalkDay, lastGiftDay));

            AssertState(friendship, MochiIndex, 30, 2, 1);
        }

        [Test]
        public void Talk_RepeatedCalls_DoNotAllocate()
        {
            Friendship friendship = CreateFriendship();

            // 재는 람다 자체를 미리 한 번 부른다. 람다가 처음 불릴 때 한 번만 생기는 할당(컴파일)을 재는 구간 밖으로 뺀다.
            int day = 0;
            int total = 0;
            TestDelegate measured = () =>
            {
                for (int i = 0; i < MeasuredTalks; i++)
                {
                    day++;
                    total += friendship.Talk(MochiIndex, day, 1);
                }
            };
            measured();
            Assert.AreEqual(MeasuredTalks, total, "준비: 날마다 한 번씩 점수를 받아야 한다");

            Assert.That(measured, Is.Not.AllocatingGCMemory());

            Assert.AreEqual(MeasuredTalks * 2, total, "재는 호출이 돌지 않았다");
        }

        // 번호 0 이 Mochi, 1 이 Nabi 다.
        private static Friendship CreateFriendship()
        {
            var friendship = new Friendship(PointsPerLevel, MaxLevel);
            friendship.Register(Mochi);
            friendship.Register(Nabi);
            return friendship;
        }

        private static void AssertState(Friendship friendship, int index, int points, int lastTalkDay, int lastGiftDay)
        {
            Assert.AreEqual(points, friendship.GetPoints(index), "점수");
            Assert.AreEqual(lastTalkDay, friendship.GetLastTalkDay(index), "마지막으로 대화 점수를 받은 날");
            Assert.AreEqual(lastGiftDay, friendship.GetLastGiftDay(index), "마지막으로 선물을 받은 날");
        }
    }
}
