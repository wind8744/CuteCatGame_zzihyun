using System;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 애완동물의 장부를 Unity 오브젝트 없이 확인한다: 야생의 것은 먹이 셋으로 친구가 되고, 친구는 하루 한 번의 먹이로 친밀도가 오르고,
    /// 하루를 거르면 시무룩할 뿐이고 굶은 둘째 날부터 많아야 둘 내린다. 친구는 야생으로 돌아가지 않는다.
    /// </summary>
    public sealed class PetRosterTests
    {
        // 기본 수치: 먹이 셋으로 친구, 처음 친밀도 4, 상한 20, 하트 하나에 4, 이어진 굶음 하나에 많아야 2.
        private const int TameFeeds = 3;
        private const int StartBond = 4;
        private const int MaxBond = 20;
        private const int BondPerHeart = 4;
        private const int MissCap = 2;
        private const int MaxHearts = 5;

        private const string FirstId = "A";
        private const string SecondId = "B";
        private const string ThirdId = "C";
        private const int First = 0;
        private const int Second = 1;
        private const int Third = 2;
        private const int PetCount = 3;

        private const int FeedGain = 1;
        private const int FavoriteGain = 2;

        // 친구가 되는 날 (날 2, 3, 5 에 먹인다).
        private const int FriendDay = 5;

        [Test]
        public void Constructor_InvalidNumbers_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PetRoster(0, StartBond, MaxBond, BondPerHeart, MissCap));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PetRoster(TameFeeds, -1, MaxBond, BondPerHeart, MissCap));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PetRoster(TameFeeds, StartBond, 0, BondPerHeart, MissCap));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PetRoster(TameFeeds, MaxBond + 1, MaxBond, BondPerHeart, MissCap));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PetRoster(TameFeeds, StartBond, MaxBond, 0, MissCap));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PetRoster(TameFeeds, StartBond, MaxBond, BondPerHeart, -1));

            Assert.DoesNotThrow(() => new PetRoster(1, 0, 1, 1, 0), "가장 작은 수치");
            Assert.DoesNotThrow(() => new PetRoster(TameFeeds, MaxBond, MaxBond, BondPerHeart, MissCap), "처음 친밀도가 상한과 같다");
        }

        [Test]
        public void Register_EmptyOrDuplicateId_Throws()
        {
            PetRoster roster = CreateRoster();

            Assert.Throws<ArgumentException>(() => roster.Register(""));
            Assert.Throws<ArgumentException>(() => roster.Register(null));
            Assert.Throws<ArgumentException>(() => roster.Register(SecondId));

            Assert.AreEqual(PetCount, roster.Count);
            Assert.AreEqual(FirstId, roster.GetId(First));
            Assert.AreEqual(SecondId, roster.GetId(Second));
            Assert.AreEqual(ThirdId, roster.GetId(Third));
        }

        [Test]
        public void NewRoster_EverythingIsZeroAndNobodyFollows()
        {
            PetRoster roster = CreateRoster();

            for (int i = 0; i < PetCount; i++)
            {
                AssertNumbers(roster, i, 0, PetRoster.NoDay, 0, PetRoster.NoDay);
                Assert.IsFalse(roster.IsFriend(i), "종 " + i);
                Assert.AreEqual(0, roster.GetHearts(i), "종 " + i);
                Assert.IsFalse(roster.IsSulkyOn(i, 30), "종 " + i);
            }

            Assert.AreEqual(PetRoster.NoPet, roster.CompanionIndex);
            Assert.IsFalse(roster.IsFollowingOn(1));
            Assert.AreEqual(MaxHearts, roster.MaxHearts);
            Assert.AreEqual(TameFeeds, roster.TameFeeds);
            Assert.AreEqual(MaxBond, roster.MaxBond);
            Assert.AreEqual(0, PetRoster.NoDay);
            Assert.AreEqual(-1, PetRoster.NoPet);
        }

        [Test]
        public void IndexOf_UnknownNullEmpty_IsNoPet()
        {
            PetRoster roster = CreateRoster();

            Assert.AreEqual(PetRoster.NoPet, roster.IndexOf("X"));
            Assert.AreEqual(PetRoster.NoPet, roster.IndexOf(null));
            Assert.AreEqual(PetRoster.NoPet, roster.IndexOf(""));
            Assert.AreEqual(Second, roster.IndexOf(SecondId));
        }

        [Test]
        public void Feed_WildFirstTime_CountsOneAndRemembersTheDay()
        {
            PetRoster roster = CreateRoster();

            Assert.AreEqual(PetFeedResult.Liked, roster.Feed(First, 2, FeedGain));

            AssertNumbers(roster, First, 1, PetRoster.NoDay, 0, 2);
            Assert.IsFalse(roster.IsFriend(First));
            Assert.IsTrue(roster.IsFedOn(First, 2));
            Assert.IsFalse(roster.IsFedOn(First, 3));
            AssertNumbers(roster, Second, 0, PetRoster.NoDay, 0, PetRoster.NoDay);
            AssertNumbers(roster, Third, 0, PetRoster.NoDay, 0, PetRoster.NoDay);
        }

        [Test]
        public void Feed_WildTwiceSameDay_SecondChangesNothing()
        {
            PetRoster roster = CreateRoster();
            roster.Feed(First, 2, FeedGain);

            Assert.AreEqual(PetFeedResult.AlreadyFed, roster.Feed(First, 2, FeedGain));

            AssertNumbers(roster, First, 1, PetRoster.NoDay, 0, 2);
        }

        [Test]
        public void Feed_WildThirdDay_BefriendsWithStartBond()
        {
            PetRoster roster = CreateRoster();

            Assert.AreEqual(PetFeedResult.Liked, roster.Feed(First, 2, FavoriteGain));
            Assert.AreEqual(PetFeedResult.Liked, roster.Feed(First, 3, FavoriteGain));
            AssertNumbers(roster, First, 2, PetRoster.NoDay, 0, 3);

            // 길들이는 먹이의 이득은 쓰지 않는다. 친구가 된 순간의 친밀도는 처음 값이다.
            Assert.AreEqual(PetFeedResult.Befriended, roster.Feed(First, FriendDay, FavoriteGain));

            AssertNumbers(roster, First, TameFeeds, FriendDay, StartBond, FriendDay);
            Assert.IsTrue(roster.IsFriend(First));
            Assert.AreEqual(1, roster.GetHearts(First));
            AssertNumbers(roster, Second, 0, PetRoster.NoDay, 0, PetRoster.NoDay);
        }

        [Test]
        public void Feed_Befriending_DoesNotChooseACompanion()
        {
            PetRoster roster = CreateRoster();

            Befriend(roster, First);

            Assert.AreEqual(PetRoster.NoPet, roster.CompanionIndex);
            Assert.IsFalse(roster.IsFollowingOn(FriendDay));
        }

        [Test]
        public void Feed_FriendForManyDays_NeverReturnsToWild()
        {
            PetRoster roster = CreateRoster();
            Befriend(roster, First);

            for (int day = FriendDay + 1; day <= 40; day++)
            {
                roster.StartDay(day);

                // 사흘에 하루는 거른다 (시무룩과 내림이 섞인다).
                if (day % 3 != 0)
                {
                    Assert.AreEqual(PetFeedResult.Fed, roster.Feed(First, day, FeedGain), "날 " + day);
                }

                Assert.IsTrue(roster.IsFriend(First), "날 " + day);
                Assert.AreEqual(TameFeeds, roster.GetTameCount(First), "날 " + day);
                Assert.AreEqual(FriendDay, roster.GetFriendDay(First), "날 " + day);
                Assert.That(roster.GetBond(First), Is.InRange(0, MaxBond), "날 " + day);
            }
        }

        [Test]
        public void Feed_Friend_AddsTheGain()
        {
            PetRoster roster = CreateRoster();
            Befriend(roster, First);

            Assert.AreEqual(PetFeedResult.Fed, roster.Feed(First, 6, FavoriteGain));

            AssertNumbers(roster, First, TameFeeds, FriendDay, StartBond + FavoriteGain, 6);
        }

        [Test]
        public void Feed_FriendNearMax_ClampsWithoutOverflow()
        {
            PetRoster roster = CreateRoster();
            roster.Set(First, TameFeeds, FriendDay, MaxBond - 1, FriendDay);

            Assert.AreEqual(PetFeedResult.Fed, roster.Feed(First, 6, int.MaxValue));
            Assert.AreEqual(MaxBond, roster.GetBond(First));

            Assert.AreEqual(PetFeedResult.Fed, roster.Feed(First, 7, int.MaxValue));
            Assert.AreEqual(MaxBond, roster.GetBond(First));
            Assert.AreEqual(MaxHearts, roster.GetHearts(First));
            Assert.AreEqual(7, roster.GetLastFedDay(First));
        }

        [Test]
        public void Feed_FriendTwiceSameDay_SecondChangesNothing()
        {
            PetRoster roster = CreateRoster();
            Befriend(roster, First);
            Assert.AreEqual(PetFeedResult.Fed, roster.Feed(First, 6, FeedGain));

            Assert.AreEqual(PetFeedResult.AlreadyFed, roster.Feed(First, 6, FavoriteGain));

            AssertNumbers(roster, First, TameFeeds, FriendDay, StartBond + FeedGain, 6);
        }

        [Test]
        public void Feed_DayBeforeLastFedDay_IsAccepted()
        {
            // 날짜가 뒤로 돌아간 저장: 같은 날인지만 본다.
            PetRoster roster = CreateRoster();
            roster.Set(First, TameFeeds, FriendDay, StartBond, 9);

            Assert.AreEqual(PetFeedResult.Fed, roster.Feed(First, 3, FeedGain));

            AssertNumbers(roster, First, TameFeeds, FriendDay, StartBond + FeedGain, 3);
        }

        [Test]
        public void Feed_InvalidDayOrGainOrIndex_Throws()
        {
            PetRoster roster = CreateRoster();
            roster.Feed(First, 2, FeedGain);

            Assert.Throws<ArgumentOutOfRangeException>(() => roster.Feed(First, 0, FeedGain));
            Assert.Throws<ArgumentOutOfRangeException>(() => roster.Feed(First, 3, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => roster.Feed(PetCount, 3, FeedGain));
            Assert.Throws<ArgumentOutOfRangeException>(() => roster.Feed(-1, 3, FeedGain));

            AssertNumbers(roster, First, 1, PetRoster.NoDay, 0, 2);
            AssertNumbers(roster, Second, 0, PetRoster.NoDay, 0, PetRoster.NoDay);
            AssertNumbers(roster, Third, 0, PetRoster.NoDay, 0, PetRoster.NoDay);
        }

        [Test]
        public void GetHearts_IsBondDividedByStep()
        {
            PetRoster roster = CreateRoster();
            int[] bonds = { 0, 3, 4, 19, 20 };
            int[] hearts = { 0, 0, 1, 4, 5 };

            for (int i = 0; i < bonds.Length; i++)
            {
                roster.Set(First, TameFeeds, FriendDay, bonds[i], FriendDay);

                Assert.AreEqual(hearts[i], roster.GetHearts(First), "친밀도 " + bonds[i]);
            }
        }

        [Test]
        public void IsSulkyOn_FollowsTheMissedDayTable()
        {
            PetRoster roster = CreateRoster();
            roster.Set(First, TameFeeds, 1, StartBond, 5);

            Assert.IsFalse(roster.IsSulkyOn(First, 5), "먹인 날");
            Assert.IsFalse(roster.IsSulkyOn(First, 6), "어제 먹였다");
            Assert.IsTrue(roster.IsSulkyOn(First, 7), "하루를 걸렀다");
            Assert.IsTrue(roster.IsSulkyOn(First, 8));
            Assert.IsTrue(roster.IsSulkyOn(First, 30));

            // 야생의 것은 시무룩하지 않다.
            roster.Set(Second, 2, PetRoster.NoDay, 0, 5);
            Assert.IsFalse(roster.IsSulkyOn(Second, 30), "야생");

            // 마지막으로 먹인 날이 미래인 친구.
            roster.Set(Third, TameFeeds, 1, StartBond, 9);
            Assert.IsFalse(roster.IsSulkyOn(Third, 5), "미래에 먹였다");
        }

        [Test]
        public void IsSulkyOn_AfterFeedingThatDay_IsFalse()
        {
            PetRoster roster = CreateRoster();
            roster.Set(First, TameFeeds, 1, StartBond, 5);
            Assert.IsTrue(roster.IsSulkyOn(First, 8));

            Assert.AreEqual(PetFeedResult.Fed, roster.Feed(First, 8, FeedGain));

            Assert.IsFalse(roster.IsSulkyOn(First, 8), "먹인 날");
            Assert.IsFalse(roster.IsSulkyOn(First, 9), "그 다음 날");
        }

        [Test]
        public void SetCompanion_Friend_IsAccepted()
        {
            PetRoster roster = CreateRoster();
            roster.Set(First, TameFeeds, 1, StartBond, 5);

            Assert.IsTrue(roster.SetCompanion(First));

            Assert.AreEqual(First, roster.CompanionIndex);
            Assert.IsTrue(roster.IsFollowingOn(6));
            Assert.IsTrue(roster.SetCompanion(First), "같은 값이어도 받는다");
            Assert.AreEqual(First, roster.CompanionIndex);
        }

        [Test]
        public void SetCompanion_NotFriend_IsRefusedAndKeepsTheOld()
        {
            PetRoster roster = CreateRoster();
            roster.Set(First, TameFeeds, 1, StartBond, 5);
            roster.Set(Second, 2, PetRoster.NoDay, 0, 5);
            roster.SetCompanion(First);

            Assert.IsFalse(roster.SetCompanion(Second), "야생");
            Assert.AreEqual(First, roster.CompanionIndex);

            // 범위 밖의 번호는 던지지 않는다.
            Assert.IsFalse(roster.SetCompanion(7));
            Assert.IsFalse(roster.SetCompanion(PetCount));
            Assert.IsFalse(roster.SetCompanion(-2));
            Assert.AreEqual(First, roster.CompanionIndex);
        }

        [Test]
        public void SetCompanion_NoPet_Clears()
        {
            PetRoster roster = CreateRoster();
            roster.Set(First, TameFeeds, 1, StartBond, 5);
            roster.SetCompanion(First);

            Assert.IsTrue(roster.SetCompanion(PetRoster.NoPet));

            Assert.AreEqual(PetRoster.NoPet, roster.CompanionIndex);
            Assert.IsFalse(roster.IsFollowingOn(6));
            Assert.IsTrue(roster.IsFriend(First), "떼어 놓아도 친구다");
        }

        [Test]
        public void SetCompanion_SecondFriend_ReplacesTheFirst()
        {
            PetRoster roster = CreateRoster();
            roster.Set(First, TameFeeds, 1, StartBond, 5);
            roster.Set(Second, TameFeeds, 2, StartBond, 5);
            roster.SetCompanion(First);

            Assert.IsTrue(roster.SetCompanion(Second));

            Assert.AreEqual(Second, roster.CompanionIndex);
            Assert.IsTrue(roster.IsFriend(First));
            Assert.IsTrue(roster.IsFollowingOn(6));
        }

        [Test]
        public void IsFollowingOn_SulkyCompanion_IsFalseButStaysChosen()
        {
            PetRoster roster = CreateRoster();
            roster.Set(First, TameFeeds, 1, StartBond, 5);
            roster.SetCompanion(First);

            Assert.IsFalse(roster.IsFollowingOn(8));
            Assert.AreEqual(First, roster.CompanionIndex);

            roster.Feed(First, 8, FeedGain);

            Assert.IsTrue(roster.IsFollowingOn(8));
            Assert.AreEqual(First, roster.CompanionIndex);
        }

        [Test]
        public void StartDay_FedYesterdayOrOneDayMissed_LosesNothing()
        {
            PetRoster roster = CreateFriendWithBondSix();

            Assert.AreEqual(0, roster.StartDay(6), "굶은 날 0");
            Assert.AreEqual(6, roster.GetBond(First));

            Assert.AreEqual(PetRoster.MissGrace, 7 - 1 - 5);
            Assert.AreEqual(0, roster.StartDay(7), "굶은 날 1");
            Assert.AreEqual(6, roster.GetBond(First));
            Assert.IsTrue(roster.IsSulkyOn(First, 7), "하루를 거르면 시무룩할 뿐이다");
        }

        [Test]
        public void StartDay_SecondAndThirdMissedDay_LoseOneEach()
        {
            PetRoster roster = CreateFriendWithBondSix();
            roster.StartDay(6);
            roster.StartDay(7);

            Assert.AreEqual(1, roster.StartDay(8), "굶은 날 2");
            Assert.AreEqual(5, roster.GetBond(First));

            Assert.AreEqual(1, roster.StartDay(9), "굶은 날 3");
            Assert.AreEqual(4, roster.GetBond(First));
            AssertNumbers(roster, First, TameFeeds, 1, 4, 5);
        }

        [Test]
        public void StartDay_BeyondTheCap_LosesNothingMore()
        {
            PetRoster roster = CreateFriendWithBondSix();
            for (int day = 6; day <= 9; day++)
            {
                roster.StartDay(day);
            }

            for (int day = 10; day <= 20; day++)
            {
                Assert.AreEqual(0, roster.StartDay(day), "날 " + day);
                Assert.AreEqual(4, roster.GetBond(First), "날 " + day);
            }

            Assert.IsTrue(roster.IsFriend(First));

            // 상한이 0 이면 내리지 않는다 (표정만 남는다).
            var gentle = new PetRoster(TameFeeds, StartBond, MaxBond, BondPerHeart, 0);
            gentle.Register(FirstId);
            gentle.Set(First, TameFeeds, 1, 6, 5);

            Assert.AreEqual(0, gentle.StartDay(8));
            Assert.AreEqual(0, gentle.StartDay(9));
            Assert.AreEqual(6, gentle.GetBond(First));
            Assert.IsTrue(gentle.IsSulkyOn(First, 9));
        }

        [Test]
        public void StartDay_AtZeroBond_StaysZero()
        {
            PetRoster roster = CreateRoster();
            roster.Set(First, TameFeeds, 1, 0, 5);

            Assert.AreEqual(0, roster.StartDay(8), "굶은 날 2");

            Assert.AreEqual(0, roster.GetBond(First));
            Assert.IsTrue(roster.IsFriend(First), "친밀도가 0 이어도 떠나지 않는다");
            Assert.AreEqual(TameFeeds, roster.GetTameCount(First));
        }

        [Test]
        public void StartDay_WildWithProgressAndFutureFedDay_AreUntouched()
        {
            PetRoster roster = CreateRoster();
            roster.Set(First, 2, PetRoster.NoDay, 0, 5);
            roster.Set(Second, TameFeeds, 1, 6, 99);

            Assert.AreEqual(0, roster.StartDay(7));
            Assert.AreEqual(0, roster.StartDay(8));

            AssertNumbers(roster, First, 2, PetRoster.NoDay, 0, 5);
            AssertNumbers(roster, Second, TameFeeds, 1, 6, 99);
            Assert.Throws<ArgumentOutOfRangeException>(() => roster.StartDay(0));
        }

        [Test]
        public void Set_OutOfRange_ThrowsAndChangesNothing()
        {
            PetRoster roster = CreateRoster();
            roster.Set(First, 2, PetRoster.NoDay, 0, 5);

            Assert.Throws<ArgumentOutOfRangeException>(() => roster.Set(First, -1, 1, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => roster.Set(First, 1, -1, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => roster.Set(First, 1, 1, -1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => roster.Set(First, 1, 1, 1, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => roster.Set(First, TameFeeds + 1, 1, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => roster.Set(First, TameFeeds, 1, MaxBond + 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => roster.Set(PetCount, 1, 1, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => roster.Set(-1, 1, 1, 1, 1));

            AssertNumbers(roster, First, 2, PetRoster.NoDay, 0, 5);
            AssertNumbers(roster, Second, 0, PetRoster.NoDay, 0, PetRoster.NoDay);
        }

        // 기본 수치의 장부에 종 셋을 등록한다.
        private static PetRoster CreateRoster()
        {
            var roster = new PetRoster(TameFeeds, StartBond, MaxBond, BondPerHeart, MissCap);
            roster.Register(FirstId);
            roster.Register(SecondId);
            roster.Register(ThirdId);
            return roster;
        }

        // 첫 종이 날 1 에 친구가 됐고 친밀도 6, 마지막으로 먹인 날 5 인 장부.
        private static PetRoster CreateFriendWithBondSix()
        {
            PetRoster roster = CreateRoster();
            roster.Set(First, TameFeeds, 1, 6, 5);
            return roster;
        }

        // 날 2, 3, 5 에 먹여 날 5 에 친구로 만든다.
        private static void Befriend(PetRoster roster, int index)
        {
            Assert.AreEqual(PetFeedResult.Liked, roster.Feed(index, 2, FeedGain));
            Assert.AreEqual(PetFeedResult.Liked, roster.Feed(index, 3, FeedGain));
            Assert.AreEqual(PetFeedResult.Befriended, roster.Feed(index, FriendDay, FeedGain));
        }

        private static void AssertNumbers(PetRoster roster, int index, int tameCount, int friendDay, int bond, int lastFedDay)
        {
            Assert.AreEqual(tameCount, roster.GetTameCount(index), "종 " + index + " 의 진행");
            Assert.AreEqual(friendDay, roster.GetFriendDay(index), "종 " + index + " 의 친해진 날");
            Assert.AreEqual(bond, roster.GetBond(index), "종 " + index + " 의 친밀도");
            Assert.AreEqual(lastFedDay, roster.GetLastFedDay(index), "종 " + index + " 의 마지막으로 먹인 날");
        }
    }
}
