using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.Cats;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 손길의 답의 크기와 자리 (M11c S22): 첫 친구·화해한 동반·데려간 친구는 선 자리에서 따라오고, 집으로 가는 새 친구는 기뻐하며 달려가 사라지고,
    /// 쓰다듬기·먹이·좋아하는 먹이·하트 오름이 저마다 다르게 보이고, 집에 들어오면 친한 친구가 반기고, 먹인 손이 동반을 떼어 놓지 않고,
    /// 일꾼이 먼저 돌본 목장의 동물도 고양이의 첫 손길에 기뻐한다. 실제 씬에서 프레임을 1/60 초로 고정해 흘린다.
    /// </summary>
    public sealed class CreatureReactionTests : SceneTestBase
    {
        private const int SecondDay = 2;
        private const int ThirdDay = 3;
        private const int FourthDay = 4;
        private const int NoDay = 0;
        private const int NoBond = 0;
        private const int AlmostTamed = 2;
        private const int FoodCount = 2;

        // 하트 하나는 친밀도 4 다. 하트가 오르지 않는 먹이, 오르는 먹이, 오르지 않는 좋아하는 먹이 앞의 친밀도.
        private const int PlainBond = 5;
        private const int BondBelowAHeart = 7;
        private const int FavoriteBond = 5;

        // 반기지 않는 친구 (하트 둘) 와 반기는 친구 (하트 셋) 의 친밀도.
        private const int ColdBond = 8;
        private const int WarmBond = 12;

        private const int FirstChicken = 0;
        private const float FrameSeconds = 1f / 60f;
        private const float AfterLanding = 0.2f;
        private const int MaxFrames = 1200;

        // 튀지 않았다고 볼 거리와, 그대로라고 볼 오차 (칸).
        private const float Tolerance = 0.0005f;

        private const string FarmRegionId = "Farm";
        private const string FromFarmSpawnId = "FromFarm";
        private const string FromHomeSpawnId = "FromHome";
        private const string CaptureFilePrefix = "s22-";
        private const string PngExtension = ".png";

        // Village: 야생의 참새의 칸과 그 왼쪽 칸 (고양이).
        private readonly Vector2Int _wildSparrow = new Vector2Int(29, 15);
        private readonly Vector2Int _besideWildSparrow = new Vector2Int(28, 15);

        // 집: 고양이의 자리 (첫 후보 바로 위) 와 친구의 첫 자리.
        private readonly Vector2Int _aboveFirstSpot = new Vector2Int(7, 2);
        private readonly Vector2Int _firstSpot = new Vector2Int(7, 1);

        // Farm 의 풀밭. 동반은 서쪽에 놓인다.
        private readonly Vector2Int _farmCat = new Vector2Int(6, 8);

        // 목장: 스폰, 첫 닭 (5, 10) 의 왼쪽 칸, 그 닭의 알이 놓이는 칸, 축사 문, 닭과 문의 사이.
        private readonly Vector2Int _ranchSpawn = new Vector2Int(1, 7);
        private readonly Vector2Int _leftOfChicken = new Vector2Int(4, 10);
        private readonly Vector2Int _eggCell = new Vector2Int(5, 9);
        private readonly Vector2Int _ranchDoor = new Vector2Int(13, 11);
        private readonly Vector2Int _betweenChickenAndDoor = new Vector2Int(9, 9);

        [TearDown]
        public void TearDownFrameTime()
        {
            Time.captureDeltaTime = 0f;
        }

        // ---- 친구가 되는 순간 ----

        [UnityTest]
        public IEnumerator Befriend_FirstFriend_CheersOnItsSpot_ThenFollowsFromThere()
        {
            yield return LoadWildSparrow(null);
            Pet sparrow = PetOf(PlayModeTestHelpers.SparrowPetId);
            Vector3 at = sparrow.transform.position;
            int pops = Hearts().PopCount;

            Assert.IsTrue(Act(), "먹이의 동작이 거절됐다");
            Assert.IsTrue(Pets.IsFollowing, "첫 친구가 따라오지 않는다");
            Assert.AreEqual(CreatureBody.BefriendState, sparrow.Body.Animator.State, "친구가 된 기쁨이 아니다");
            Assert.AreEqual(Feel().BefriendHearts, Hearts().PopCount - pops, "떠오른 하트의 수");
            yield return AssertStaysPut(sparrow, at, 60);

            // 걸으면 거기서부터 따라온다: 한 프레임에 걸음보다 멀리 옮겨지지 않는다.
            HoldStick(Vector2.left);
            Vector3 last = sparrow.transform.position;
            for (int i = 0; i < 60; i++)
            {
                yield return null;
                Assert.Less((sparrow.transform.position - last).magnitude, 0.15f, "따라오기 시작하며 튀었다: 프레임 " + i);
                last = sparrow.transform.position;
            }

            ReleaseStick();
            Assert.Less(last.x, at.x - 0.5f, "따라오지 않았다");
        }

        [UnityTest]
        public IEnumerator Befriend_WithACompanion_PictureCheersThenRunsAwayAndFades()
        {
            yield return LoadWildSparrow(PlayModeTestHelpers.OtterPetId);
            Pet sparrow = PetOf(PlayModeTestHelpers.SparrowPetId);
            Vector3 at = sparrow.transform.position;
            Region region = World.CurrentRegion;

            Assert.IsTrue(Act(), "먹이의 동작이 거절됐다");

            // 장부와 저장은 그 프레임에 바뀐다. 그림만 남는다.
            Assert.IsTrue(Pets.IsFriend(PlayModeTestHelpers.SparrowPetId), "친구가 되지 않았다");
            AssertSavedAsFriend(PlayModeTestHelpers.SparrowPetId);
            AssertPetLeaving(PlayModeTestHelpers.SparrowPetId);
            AssertPetShown(PlayModeTestHelpers.OtterPetId);
            Assert.IsFalse(World.Occupancy.IsTaken(_wildSparrow, World.PlayerOccupant), "떠나는 그 프레임에 칸의 예약이 남았다");
            Assert.AreEqual(CreatureBody.BefriendState, sparrow.Body.Animator.State, "친구가 된 기쁨이 아니다");
            Assert.IsTrue(sparrow.Body.Animator.IsFacingLeft, "고양이(왼쪽)를 보지 않는다");
            Assert.IsNull(sparrow.BadgeSprite, "떠나는 그림에 머리 위의 표시가 남았다");

            CreatureFeelSettings feel = Feel();
            float end = Time.time + feel.LeaveCheerSeconds + feel.LeaveRunSeconds;
            float lastX = at.x;
            float lastAlpha = 1f;
            bool sawRun = false;
            int frames = 0;
            while (Pets.IsLeaving(PlayModeTestHelpers.SparrowPetId))
            {
                yield return null;
                Assert.Less(frames++, MaxFrames, "떠나는 그림이 끝나지 않는다");

                // 떠나는 내내: 대상도 아니고, 버튼도 없고, 칸을 막지 않는다.
                Assert.IsFalse(Pets.CanUseAt(_wildSparrow), "떠나는 그림의 칸에 할 일이 남았다");
                Assert.IsFalse(
                    Player.Offer.Kind == ActionKind.Pet && Player.Offer.Cell == _wildSparrow, "떠나는 그림이 동작 버튼의 대상이다 (멈춰서 뜬 곁의 동반은 된다)");
                Assert.IsFalse(World.Occupancy.IsTaken(_wildSparrow, World.PlayerOccupant), "떠나는 그림이 칸을 차지한다");
                if (!Pets.IsLeaving(PlayModeTestHelpers.SparrowPetId))
                {
                    break;
                }

                float x = sparrow.transform.position.x;
                if (x > lastX + Tolerance)
                {
                    sawRun = true;
                    Assert.IsFalse(sparrow.Body.Animator.IsFacingLeft, "오른쪽으로 달려가는데 왼쪽을 본다");
                    Assert.AreEqual(CreatureBody.LeaveState, sparrow.Body.Animator.State, "달려가는 동작이 아니다");
                }

                Assert.GreaterOrEqual(x, lastX - Tolerance, "고양이 쪽으로 돌아왔다");
                Assert.LessOrEqual(sparrow.Picture.color.a, lastAlpha, "옅어지다 다시 짙어졌다");
                lastX = x;
                lastAlpha = sparrow.Picture.color.a;
            }

            Assert.IsTrue(sawRun, "달려가지 않고 사라졌다");
            Assert.AreEqual(end, Time.time, 0.1f, "떠나는 데 걸린 시간");
            Assert.Greater(lastX - at.x, feel.LeaveDistance * 0.8f, "달려간 거리");
            Assert.Less(lastAlpha, 0.2f, "거의 사라지기 전에 꺼졌다");
            AssertPetHidden(PlayModeTestHelpers.SparrowPetId);
            Assert.IsFalse(region.TryGetInteractableAt(_wildSparrow, out _));

            // 집에서는 또렷하게 앉아 있다.
            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.HomeRegionId, FromFarmSpawnId), "집으로 옮기지 못했다");
            yield return null;
            AssertPetShown(PlayModeTestHelpers.SparrowPetId);
            Assert.AreEqual(1f, sparrow.Picture.color.a, "집의 친구가 옅다");
        }

        [UnityTest]
        public IEnumerator Leaving_RegionDayOrLoad_CleansThePictureAtOnce()
        {
            foreach (string way in new[] { "region", "home", "day", "load" })
            {
                yield return LoadWildSparrow(PlayModeTestHelpers.OtterPetId);
                string before = Pets.CaptureState();
                Pet sparrow = PetOf(PlayModeTestHelpers.SparrowPetId);
                Assert.IsTrue(Act(), "먹이의 동작이 거절됐다: " + way);
                yield return WaitSeconds(Feel().LeaveCheerSeconds + Feel().LeaveRunSeconds * 0.7f);
                AssertPetLeaving(PlayModeTestHelpers.SparrowPetId);
                Assert.Less(sparrow.Picture.color.a, 1f, "전제: 옅어지는 중이다");
                switch (way)
                {
                    case "region":
                        Assert.IsTrue(World.WarpTo(FarmRegionId, FromHomeSpawnId), "Farm 으로 옮기지 못했다");
                        AssertPetHidden(PlayModeTestHelpers.SparrowPetId);
                        break;
                    case "home":
                        Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.HomeRegionId, FromFarmSpawnId), "집으로 옮기지 못했다");
                        AssertPetShown(PlayModeTestHelpers.SparrowPetId);
                        break;
                    case "day":
                        Cycle.SetTime(FourthDay + 1, SeededMinute);
                        AssertPetHidden(PlayModeTestHelpers.SparrowPetId);
                        break;
                    default:
                        // 친구가 되기 전의 저장을 불러온다 (자리는 지역에 들어설 때 다시 정한다).
                        Pets.RestoreState(Pets.SaveVersion, before);
                        AssertPetHidden(PlayModeTestHelpers.SparrowPetId);
                        break;
                }

                Assert.IsFalse(Pets.IsLeaving(PlayModeTestHelpers.SparrowPetId), "떠나는 그림이 남았다: " + way);
                Assert.AreEqual(1f, sparrow.Picture.color.a, "그림이 옅은 채다: " + way);
                Assert.IsFalse(sparrow.Body.Animator.IsPlayingOnce, "하던 기쁨이 남았다: " + way);
                Time.captureDeltaTime = 0f;
            }
        }

        // ---- 쓰다듬기와 먹이 ----

        [UnityTest]
        public IEnumerator Pat_Outside_ShortCheerAndOneHeart_AlsoWithFoodInHandOnceFed()
        {
            yield return LoadFriend(FarmRegionId, _farmCat, PlainBond, ThirdDay, Food(PlayModeTestHelpers.CloverItemId), true);
            Pet sparrow = PetOf(PlayModeTestHelpers.SparrowPetId);
            CatAnimator animator = sparrow.Body.Animator;
            Assert.IsTrue(FaceCell(CellOfSparrow()), "동반을 볼 자리가 없다");
            int pops = Hearts().PopCount;

            // 오늘 먹인 동반: 빈손이어도, 먹이를 들고 있어도 쓰다듬기다. 먹이는 줄지 않는다.
            foreach (bool holdsFood in new[] { false, true })
            {
                if (holdsFood)
                {
                    SelectItem(PlayModeTestHelpers.CloverItemId);
                }

                Act();
                Assert.AreEqual(CreatureBody.PatState, animator.State, "쓰다듬은 기쁨이 아니다 (먹이를 들었나 " + holdsFood + ")");
                Assert.AreSame(animator.Poses.GetSprite(CatPose.Happy), sparrow.Picture.sprite, "기쁜 얼굴이 아니다");
                Assert.AreEqual(++pops, Hearts().PopCount, "쓰다듬기의 하트는 하나다");
                yield return WaitSeconds(CreatureMotion().Get(CreatureBody.PatState).OnceSeconds + AfterLanding);
                Assert.AreEqual(CatAnimState.Idle, animator.State, "쓰다듬은 기쁨이 끝나지 않는다");
            }

            Assert.AreEqual(FoodCount, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "쓰다듬었는데 먹이가 줄었다");
            yield return WaitSeconds(Feel().HeartSeconds);
            Assert.AreEqual(0, Hearts().ActiveCount, "하트가 떠서 사라지지 않는다");
        }

        [UnityTest]
        public IEnumerator Pat_PublishesOnePetPattedAndTheNoticeCarriesThePet()
        {
            // M10e S3: 쓰다듬은 한 번에 PetPatted 하나. 같은 순간의 안내(하트)에도 누구인지가 실린다 (목소리가 종을 고른다).
            yield return LoadFriend(FarmRegionId, _farmCat, PlainBond, ThirdDay, Food(PlayModeTestHelpers.CloverItemId), true);
            Assert.IsTrue(FaceCell(CellOfSparrow()), "동반을 볼 자리가 없다");
            using (var patted = new EventLog<PetPatted>())
            using (var notices = new EventLog<PetNotice>())
            {
                Act();

                Assert.AreEqual(1, patted.Count, "쓰다듬은 수");
                Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, patted.Last.PetId);
                Assert.AreEqual(PetOf(PlayModeTestHelpers.SparrowPetId).transform.position, patted.Last.Position, "쓰다듬은 자리");
                Assert.AreEqual(1, notices.Count, "전제: 안내 하나");
                Assert.AreEqual(PetNoticeKind.Hearts, notices.Last.Kind);
                Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, notices.Last.PetId, "안내에 누구인지가 없다");

                Act();
                Assert.AreEqual(2, patted.Count, "둘째 쓰다듬기");
            }
        }

        [UnityTest]
        public IEnumerator Feed_IsNotAPat_AndTheNoticeCarriesThePet()
        {
            yield return LoadFriend(FarmRegionId, _farmCat, PlainBond, SecondDay, Food(PlayModeTestHelpers.CloverItemId), true);
            SelectItem(PlayModeTestHelpers.CloverItemId);
            Assert.IsTrue(FaceCell(CellOfSparrow()), "동반을 볼 자리가 없다");
            yield return null;
            using (var patted = new EventLog<PetPatted>())
            using (var notices = new EventLog<PetNotice>())
            {
                Act();

                Assert.AreEqual(FoodCount - 1, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "전제: 먹였다");
                Assert.AreEqual(0, patted.Count, "먹이 주기가 쓰다듬기로 났다");
                Assert.AreEqual(1, notices.Count, "전제: 안내 하나");
                Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, notices.Last.PetId, "먹이의 안내에 누구인지가 없다");
            }
        }

        [UnityTest]
        public IEnumerator Feed_AnswerGrows_PlainThenHeartUpThenFavorite_AndAPatDoesNotCutIt()
        {
            // 크기의 순서 (움직임 표): 쓰다듬기 < 먹이 < 좋아하는 먹이·하트 오름 < 친구가 됨. 꼼지락과 고개 들기는 그보다 작다.
            yield return LoadFriend(FarmRegionId, _farmCat, PlainBond, SecondDay, Food(PlayModeTestHelpers.CloverItemId), true);
            CatMotion motion = CreatureMotion();
            CreatureFeelSettings feel = Feel();
            Assert.Less(feel.HopLift, feel.PerkLift);
            Assert.Less(feel.PerkLift, motion.Get(CreatureBody.PatState).HopHeight);
            Assert.Less(motion.Get(CreatureBody.PatState).HopHeight, motion.Get(CatAnimState.Happy).HopHeight);
            Assert.Less(motion.Get(CatAnimState.Happy).HopHeight, motion.Get(CreatureBody.BigCheerState).HopHeight);
            Assert.Less(motion.Get(CreatureBody.BigCheerState).HopHeight, motion.Get(CreatureBody.BefriendState).HopHeight);
            Assert.Less(motion.Get(CreatureBody.PatState).OnceSeconds, motion.Get(CatAnimState.Happy).OnceSeconds);
            Assert.Less(motion.Get(CatAnimState.Happy).OnceSeconds, motion.Get(CreatureBody.BigCheerState).OnceSeconds);
            Assert.AreEqual(motion.Get(CreatureBody.BefriendState).OnceSeconds, feel.LeaveCheerSeconds, Tolerance, "떠나기 전의 기쁨의 길이");

            yield return AssertFeed(PlainBond, PlayModeTestHelpers.CloverItemId, CatAnimState.Happy, 0);
            yield return AssertFeed(BondBelowAHeart, PlayModeTestHelpers.CloverItemId, CreatureBody.BigCheerState, 1);
            yield return AssertFeed(FavoriteBond, PlayModeTestHelpers.BerryItemId, CreatureBody.BigCheerState, feel.FavoriteHearts);

            // 기뻐하는 중에 또 누른 것은 쓰다듬기다. 큰 기쁨을 끊지 않고 하트 하나를 더한다.
            yield return null;
            int pops = Hearts().PopCount;
            Act();
            Assert.AreEqual(CreatureBody.BigCheerState, PetOf(PlayModeTestHelpers.SparrowPetId).Body.Animator.State, "쓰다듬기가 큰 기쁨을 끊었다");
            Assert.AreEqual(pops + 1, Hearts().PopCount);
        }

        [UnityTest]
        public IEnumerator Feed_WhatItDoesNotEat_ShakesItsHeadBothWays()
        {
            yield return LoadFriend(FarmRegionId, _farmCat, PlainBond, SecondDay, Food(PlayModeTestHelpers.MinnowItemId), true);
            Pet sparrow = PetOf(PlayModeTestHelpers.SparrowPetId);
            SelectItem(PlayModeTestHelpers.MinnowItemId);
            Assert.IsTrue(FaceCell(CellOfSparrow()), "동반을 볼 자리가 없다");
            yield return null;

            Act();
            Assert.AreEqual(FoodCount, Bag.CountOf(PlayModeTestHelpers.MinnowItemId), "먹지 않는 것이 줄었다");
            float least = 0f;
            float most = 0f;
            float end = Time.time + Feel().ShakeSeconds * Feel().ShakeSwings + AfterLanding;
            while (Time.time < end)
            {
                yield return null;
                float tilt = Mathf.DeltaAngle(0f, sparrow.Picture.transform.localEulerAngles.z);
                least = Mathf.Min(least, tilt);
                most = Mathf.Max(most, tilt);
                Assert.AreEqual(CatAnimState.Idle, sparrow.Body.Animator.State, "고개를 젓는데 자세가 바뀌었다");
            }

            Assert.Less(least, -Feel().ShakeDegrees * 0.7f, "한쪽으로 젓지 않았다");
            Assert.Greater(most, Feel().ShakeDegrees * 0.7f, "다른 쪽으로 젓지 않았다");
            Assert.IsFalse(sparrow.Body.IsShakingHead, "고개 젓기가 끝나지 않는다");
        }

        // ---- 집 ----

        [UnityTest]
        public IEnumerator TakeAlong_StaysAndCheers_MashingPats_ThenKeepHomeNods()
        {
            yield return LoadFriend(PlayModeTestHelpers.HomeRegionId, _aboveFirstSpot, PlainBond, SecondDay, null, false);
            StandFacing(_aboveFirstSpot, Vector2Int.down);
            yield return null;
            Pet sparrow = PetOf(PlayModeTestHelpers.SparrowPetId);
            CatAnimator animator = sparrow.Body.Animator;
            Vector3 at = sparrow.transform.position;

            Assert.IsTrue(Act(), "데려가기가 거절됐다");
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId);
            Assert.AreEqual(CatAnimState.Happy, animator.State, "데려가기로 한 친구가 기뻐하지 않는다");
            yield return AssertStaysPut(sparrow, at, 10);

            // 연달아 누른 손은 떼어 놓지 않는다.
            Act();
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "데려가자마자 또 누른 것이 집에 두었다");
            yield return AssertStaysPut(sparrow, at, 10);

            yield return WaitSeconds(Feel().KeepHomeGuardSeconds);
            Assert.AreEqual(ActionDetail.KeepHome, Pets.GetDetailAt(_firstSpot, out _), "잠깐이 지났는데 집에 두기가 아니다");
            Assert.IsTrue(Act(), "집에 두기가 거절됐다");
            Assert.AreEqual(string.Empty, Pets.CompanionId);
            Assert.IsTrue(animator.IsNudging, "집에 두기에 끄덕이지 않는다");
            Assert.AreNotEqual(CatAnimState.Happy, animator.State, "집에 두었는데 기뻐 뛴다");
        }

        [UnityTest]
        public IEnumerator Feed_TheLastFoodAtHome_TheNextPressDoesNotLeaveItHome()
        {
            string bag = PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CloverItemId, 1));
            yield return LoadFriend(PlayModeTestHelpers.HomeRegionId, _aboveFirstSpot, PlainBond, SecondDay, bag, true);
            SelectItem(PlayModeTestHelpers.CloverItemId);
            Assert.IsTrue(FaceCell(CellOfSparrow()), "동반을 볼 자리가 없다");
            Assert.IsTrue(Act(), "먹이의 동작이 거절됐다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "전제: 마지막 하나를 먹였다");

            // 마지막 하나라 손이 비었다. 이어 누른 것이 집에 두기가 되면 먹인 것을 떼어 놓는다.
            float end = Time.time + Feel().KeepHomeGuardSeconds - 0.1f;
            while (Time.time < end)
            {
                yield return null;
                Assert.AreEqual(ActionDetail.None, Pets.GetDetailAt(CellOfSparrow(), out _), "먹인 직후의 버튼이 집에 두기다");
                Act();
                Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "먹이고 이어 누른 것이 집에 두었다");
            }

            yield return WaitSeconds(0.2f);
            Assert.AreEqual(ActionDetail.KeepHome, Pets.GetDetailAt(CellOfSparrow(), out _), "잠깐이 지났는데 집에 두기가 아니다");
        }

        [UnityTest]
        public IEnumerator EnterHome_CloseFriendsHopInTurn_FullHeartsCheer_OthersStayQuiet()
        {
            // 참새는 하트 셋, 다람쥐는 다 찼고, 수달은 둘이다.
            yield return LoadThreeFriendsOnFarm(WarmBond, PlayModeTestHelpers.PetMaxBond, ColdBond, SecondDay);
            yield return EnterHomeAndRecordGreetings(
                out int[] hopFrames, out bool[] cheered, PlayModeTestHelpers.SparrowPetId, PlayModeTestHelpers.SquirrelPetId, PlayModeTestHelpers.OtterPetId);
            Assert.GreaterOrEqual(hopFrames[0], 0, "하트 셋인 친구가 반기지 않는다");
            Assert.GreaterOrEqual(hopFrames[1], 0, "하트가 다 찬 친구가 반기지 않는다");
            Assert.AreEqual(-1, hopFrames[2], "하트 둘인 친구가 뛰었다");
            Assert.IsFalse(cheered[0], "하트 셋인 친구는 얼굴이 그대로다");
            Assert.IsTrue(cheered[1], "하트가 다 찬 친구는 기쁜 얼굴이다");
            Assert.AreEqual(Feel().GreetStaggerSeconds, Mathf.Abs(hopFrames[1] - hopFrames[0]) * FrameSeconds, 2f * FrameSeconds, "엇갈리는 시간");

            // 시무룩한 친구는 반기지 않는다 (어제를 굶었다).
            Time.captureDeltaTime = 0f;
            yield return LoadThreeFriendsOnFarm(WarmBond, PlayModeTestHelpers.PetMaxBond, ColdBond, SecondDay - 1);
            yield return EnterHomeAndRecordGreetings(
                out hopFrames, out cheered, PlayModeTestHelpers.SparrowPetId, PlayModeTestHelpers.SquirrelPetId, PlayModeTestHelpers.OtterPetId);
            CollectionAssert.AreEqual(new[] { -1, -1, -1 }, hopFrames, "시무룩한 친구가 반긴다");
        }

        // ---- 목장 ----

        [UnityTest]
        public IEnumerator Ranch_TendedByTheWorkerFirst_StillCheersAtMyFirstTouch_ThenOnlyHops()
        {
            yield return LoadRanchFlowing(null);
            Animal chicken = AnimalObject(FirstChicken);
            CatAnimator animator = chicken.Body.Animator;
            StandFacing(_leftOfChicken, Vector2Int.right);

            // 일꾼이 먼저 돌봤다 (같은 공개 API 다).
            Assert.IsTrue(Ranch.Tend(FirstChicken), "전제: 일꾼이 돌봤다");
            yield return null;
            yield return null;
            Assert.AreSame(chicken, Player.Offer.Target, "전제: 닭이 대상이다");
            Assert.IsFalse(Player.Offer.IsSoft, "내 손길을 아직 안 받은 동물의 제안이 옅다");
            string before = Ranch.CaptureState();

            Act();
            Assert.AreEqual(CatAnimState.Happy, animator.State, "일꾼이 돌본 날의 첫 손길에 기뻐하지 않는다");
            Assert.AreEqual(before, Ranch.CaptureState(), "손길이 저장에 적혔다");
            yield return null;
            yield return null;
            Assert.AreSame(chicken, Player.Offer.Target, "곁에 다른 할 일이 없는데 대상이 아니다");
            Assert.IsTrue(Player.Offer.IsSoft, "오늘 손길까지 받은 동물의 제안이 옅지 않다");
            yield return PlayModeTestHelpers.WaitUntil(() => !animator.IsPlayingOnce, "기쁨이 끝남");

            Act();
            Assert.AreEqual(CatAnimState.Idle, animator.State, "두 번째 손길에 또 크게 기뻐한다");
            Assert.IsTrue(animator.IsNudging, "두 번째 손길에 답이 없다");

            // 새 날에는 다시 첫 손길이다.
            Cycle.SetTime(ThirdDay, SeededMinute);
            Assert.IsFalse(Ranch.IsTouchedToday(FirstChicken), "새 날인데 손길을 받은 것으로 친다");
        }

        [UnityTest]
        public IEnumerator Ranch_TouchedAnimal_YieldsTheButtonToItsProduct()
        {
            // 어제 돌본 닭이다: 알이 닭의 아래 칸에 놓여 있다. 닭을 보고 서면 닭이 먼저고, 손길을 준 뒤에는 대각선의 알이 잡힌다.
            string tendedYesterday = PlayModeTestHelpers.RanchAnimalJson(SecondDay - 1, 0, 0);
            string untended = PlayModeTestHelpers.RanchAnimalJson(0, 0, 0);
            yield return LoadRanchFlowing(PlayModeTestHelpers.RanchJson(tendedYesterday, untended, untended));
            StandFacing(_leftOfChicken, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Animal, Player.Offer.Kind, "전제: 닭이 먼저다");
            Act();
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Collect, Player.Offer.Kind, "손길을 받은 닭이 알을 가린다");
            Assert.AreEqual(_eggCell, Player.Offer.Cell);
            Assert.IsFalse(Player.Offer.IsSoft);
            Act();
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.EggItemId), "알을 줍지 못했다");
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Animal, Player.Offer.Kind, "주운 뒤에는 다시 닭이다");
            Assert.IsTrue(Player.Offer.IsSoft);
        }

        [UnityTest]
        public IEnumerator Arrival_FacesItsWay_ThenItsOwnWay_AndKeepsTheFirstTouchForLater()
        {
            yield return LoadRanchFlowing(null);
            ExpansionCues cues = Object.FindAnyObjectByType<ExpansionCues>();
            Animal chicken = AnimalObject(FirstChicken);
            CatAnimator animator = chicken.Body.Animator;
            StandFacing(_betweenChickenAndDoor, Vector2Int.right);
            yield return null;
            Vector3 feet = chicken.transform.position;
            foreach (bool fromRight in new[] { true, false })
            {
                Vector3 door = fromRight ? World.CurrentRegion.CellToWorld(_ranchDoor) : feet + Vector3.left * 2f;
                animator.SetFacingLeft(!fromRight);
                cues.Arrive(chicken, door, feet, RanchData.GetAnimal(FirstChicken).Height, 0f);
                int frames = 0;
                while (true)
                {
                    yield return null;
                    Assert.Less(frames++, MaxFrames, "등장이 끝나지 않는다");
                    if (!cues.IsArriving(chicken))
                    {
                        break;
                    }

                    Assert.AreEqual(fromRight, animator.IsFacingLeft, "오는 쪽과 다른 쪽을 본다 (오른쪽에서 왔나 " + fromRight + ")");
                    if (frames == 10)
                    {
                        chicken.Interact();
                    }
                }

                Assert.AreEqual(chicken.Body.StartsFacingLeft, animator.IsFacingLeft, "닿은 뒤에 제 방향을 보지 않는다");
            }

            // 오는 중의 손길은 돌봄뿐이다. 첫 손길의 기쁨은 닿은 뒤로 남는다.
            Assert.IsTrue(Ranch.IsTendedToday(FirstChicken), "오는 중에 돌보지 못했다");
            Assert.IsFalse(Ranch.IsTouchedToday(FirstChicken), "오는 중의 누름이 첫 손길을 써 버렸다");
            yield return null;
            chicken.Interact();
            Assert.AreEqual(CatAnimState.Happy, animator.State, "닿은 뒤의 첫 손길에 기뻐하지 않는다");
        }

        // ---- 끄기와 할당 ----

        [UnityTest]
        public IEnumerator Hide_DropsTheCheer_ItDoesNotGoOnWhenShownAgain()
        {
            yield return LoadRanchFlowing(null);
            StandFacing(_leftOfChicken, Vector2Int.right);
            yield return null;
            Act();
            CatAnimator chicken = AnimalObject(FirstChicken).Body.Animator;
            Assert.IsTrue(chicken.IsPlayingOnce, "전제: 닭이 기뻐하는 중이다");
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromHomeSpawnId), "Farm 으로 옮기지 못했다");
            Assert.IsFalse(chicken.IsPlayingOnce, "꺼진 닭에 기쁨이 남았다");

            Time.captureDeltaTime = 0f;
            yield return LoadFriend(FarmRegionId, _farmCat, PlainBond, SecondDay, null, true);
            Pet sparrow = PetOf(PlayModeTestHelpers.SparrowPetId);
            sparrow.Cheer();
            Assert.IsTrue(sparrow.Body.Animator.IsPlayingOnce, "전제: 참새가 기뻐하는 중이다");
            sparrow.Hide();
            Assert.IsFalse(sparrow.Body.Animator.IsPlayingOnce, "꺼진 참새에 기쁨이 남았다");
        }

        [UnityTest]
        public IEnumerator EveryFrame_LeavingGreetingHeartsAndHeadShake_DoNotAllocate()
        {
            yield return LoadWildSparrow(PlayModeTestHelpers.OtterPetId);
            Assert.IsTrue(Act(), "먹이의 동작이 거절됐다");
            HeartPops hearts = Hearts();
            Action heartsLate = PrivateAction(hearts, "LateUpdate");
            CreatureBody otter = PetOf(PlayModeTestHelpers.OtterPetId).Body;
            Action otterUpdate = PrivateAction(otter, "Update");
            Vector3 at = Player.transform.position;
            yield return WaitSeconds(Feel().LeaveCheerSeconds + FrameSeconds);
            AssertPetLeaving(PlayModeTestHelpers.SparrowPetId);
            float step = Feel().LeaveRunSeconds * 0.01f;
            Pets.Advance(step);
            AssertDoesNotAllocate(() => Pets.Advance(step), "새 친구가 떠나는 프레임");
            AssertDoesNotAllocate(() => hearts.Pop(at, 3, 1f), "하트를 띄운다");
            AssertDoesNotAllocate(() => heartsLate(), "하트가 떠오르는 프레임");
            AssertDoesNotAllocate(
                () =>
                {
                    otter.ShakeHead();
                    otter.Animator.Tick(1f);
                    otterUpdate();
                    otter.Hop();
                    otter.Nod();
                },
                "고개 젓기와 끄덕임");
            AssertPetLeaving(PlayModeTestHelpers.SparrowPetId);

            Time.captureDeltaTime = 0f;
            yield return LoadThreeFriendsOnFarm(WarmBond, PlayModeTestHelpers.PetMaxBond, WarmBond, SecondDay);
            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.HomeRegionId, FromFarmSpawnId), "집으로 옮기지 못했다");

            // 첫 친구의 차례로 길을 한 번 덥히고, 둘째 친구의 차례를 잰다.
            Pets.Advance(Feel().GreetDelaySeconds);
            float turn = Feel().GreetStaggerSeconds + FrameSeconds;
            TestDelegate greeting = () => Pets.Advance(turn);
            Assert.That(greeting, Is.Not.AllocatingGCMemory(), "친구가 반기는 프레임");
            Assert.IsTrue(PetOf(PlayModeTestHelpers.SparrowPetId).Body.Animator.IsNudging, "전제: 첫 친구가 반겼다");
            Assert.IsTrue(PetOf(PlayModeTestHelpers.SquirrelPetId).Body.Animator.IsPlayingOnce, "전제: 잰 프레임에 둘째 친구가 반겼다");
        }

        // ---- 느낌을 볼 연속 캡처 (CATVILLAGE_CAPTURE_DIR 가 있을 때만) ----

        [UnityTest]
        public IEnumerator Capture_ReactionStrips()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable)))
            {
                Assert.Ignore("캡처 폴더가 없다 (" + PlayModeTestHelpers.CaptureDirectoryVariable + ")");
            }

            // 첫 친구: 제자리에서 기뻐하고, 왼쪽으로 걸으면 따라온다.
            yield return LoadWildSparrow(null);
            Act();
            yield return Strip("first", 0, 20, 4);
            HoldStick(Vector2.left);
            yield return Strip("first", 20, 12, 4);
            ReleaseStick();

            // 동반이 있을 때의 새 친구: 기뻐하고 달려가 사라진다.
            yield return LoadWildSparrow(PlayModeTestHelpers.OtterPetId);
            Act();
            yield return Strip("leave", 0, 32, 4);

            // 쓰다듬기, 안 먹는 것, 하트 오름, 좋아하는 먹이.
            yield return LoadFriend(FarmRegionId, _farmCat, PlainBond, ThirdDay, null, true);
            FaceCell(CellOfSparrow());
            yield return null;
            Act();
            yield return Strip("pat", 0, 16, 3);
            yield return LoadFriend(FarmRegionId, _farmCat, PlainBond, SecondDay, Food(PlayModeTestHelpers.MinnowItemId), true);
            yield return FeedStrip("shake", PlayModeTestHelpers.MinnowItemId);
            yield return LoadFriend(FarmRegionId, _farmCat, BondBelowAHeart, SecondDay, Food(PlayModeTestHelpers.CloverItemId), true);
            yield return FeedStrip("heartup", PlayModeTestHelpers.CloverItemId);
            yield return LoadFriend(FarmRegionId, _farmCat, FavoriteBond, SecondDay, Food(PlayModeTestHelpers.BerryItemId), true);
            yield return FeedStrip("favorite", PlayModeTestHelpers.BerryItemId);

            // 집에서의 반김.
            yield return LoadThreeFriendsOnFarm(WarmBond, PlayModeTestHelpers.PetMaxBond, WarmBond, SecondDay);
            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.HomeRegionId, FromFarmSpawnId), "집으로 옮기지 못했다");
            yield return Strip("greet", 0, 24, 3);
        }

        private IEnumerator FeedStrip(string name, string itemId)
        {
            SelectItem(itemId);
            FaceCell(CellOfSparrow());
            yield return null;
            Act();
            yield return Strip(name, 0, 24, 4);
        }

        // count 장을 every 프레임마다 찍는다. 이름은 <prefix>-<번호 세 자리>.
        private static IEnumerator Strip(string prefix, int first, int count, int every)
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            Directory.CreateDirectory(directory);
            for (int i = 0; i < count; i++)
            {
                for (int f = 0; f < every; f++)
                {
                    yield return null;
                }

                PlayModeTestHelpers.Capture(
                    Path.Combine(directory, CaptureFilePrefix + prefix + "-" + (first + i).ToString("D3") + PngExtension), true);
            }
        }

        // 그 친밀도의 동반에게 그 먹이를 주고 답의 상태와 하트의 수를 본다.
        private IEnumerator AssertFeed(int bond, string itemId, CatAnimState expected, int hearts)
        {
            Time.captureDeltaTime = 0f;
            yield return LoadFriend(FarmRegionId, _farmCat, bond, SecondDay, Food(itemId), true);
            SelectItem(itemId);
            Assert.IsTrue(FaceCell(CellOfSparrow()), "동반을 볼 자리가 없다");
            int pops = Hearts().PopCount;
            Assert.IsTrue(Act(), "먹이의 동작이 거절됐다: " + itemId);
            Assert.AreEqual(expected, PetOf(PlayModeTestHelpers.SparrowPetId).Body.Animator.State, "먹이의 답: " + itemId + ", 친밀도 " + bond);
            Assert.AreEqual(hearts, Hearts().PopCount - pops, "떠오른 하트의 수: " + itemId + ", 친밀도 " + bond);
        }

        // 길을 한 번 덥힌 뒤에 잰다.
        private static void AssertDoesNotAllocate(TestDelegate frame, string what)
        {
            frame();
            Assert.That(frame, Is.Not.AllocatingGCMemory(), what);
        }

        private IEnumerator AssertStaysPut(Pet pet, Vector3 at, int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                Assert.Less((pet.transform.position - at).magnitude, Tolerance, "선 자리에서 튀었다: 프레임 " + i);
                yield return null;
            }
        }

        // 집에 들어가 종마다 처음 뛴 프레임 (뛰지 않았으면 -1) 과 기쁜 얼굴이었는지를 적는다.
        private IEnumerator EnterHomeAndRecordGreetings(out int[] hopFrames, out bool[] cheered, params string[] petIds)
        {
            hopFrames = new int[petIds.Length];
            cheered = new bool[petIds.Length];
            return RecordGreetings(hopFrames, cheered, petIds);
        }

        private IEnumerator RecordGreetings(int[] hopFrames, bool[] cheered, string[] petIds)
        {
            for (int i = 0; i < petIds.Length; i++)
            {
                hopFrames[i] = -1;
            }

            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.HomeRegionId, FromFarmSpawnId), "집으로 옮기지 못했다");
            for (int frame = 0; frame < 60; frame++)
            {
                yield return null;
                for (int i = 0; i < petIds.Length; i++)
                {
                    CatAnimator animator = PetOf(petIds[i]).Body.Animator;
                    bool isCheering = animator.State == CatAnimState.Happy;
                    cheered[i] |= isCheering;
                    if (hopFrames[i] < 0 && (isCheering || animator.IsNudging))
                    {
                        hopFrames[i] = frame;
                    }
                }
            }
        }

        // 한 번만 더 먹이면 친구가 될 야생의 참새 옆에, 먹이를 들고 선다. companionId 가 있으면 그 친구가 함께 다닌다.
        private IEnumerator LoadWildSparrow(string companionId)
        {
            Time.captureDeltaTime = 0f;
            string sparrow = PlayModeTestHelpers.PetJson(PlayModeTestHelpers.SparrowPetId, AlmostTamed, NoDay, NoBond, ThirdDay);
            string pets = companionId == null
                ? PlayModeTestHelpers.PetsJson(null, sparrow)
                : PlayModeTestHelpers.PetsJson(companionId, PlayModeTestHelpers.FriendJson(companionId, PlainBond, ThirdDay), sparrow);
            yield return LoadPets(
                false, PlayModeTestHelpers.VillageRegionId, _besideWildSparrow, FourthDay, Food(PlayModeTestHelpers.CloverItemId), pets);
            Time.captureDeltaTime = FrameSeconds;
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _wildSparrow);
            SelectItem(PlayModeTestHelpers.CloverItemId);
            StandFacing(_besideWildSparrow, Vector2Int.right);
            yield return null;
            yield return null;
        }

        // 친구 참새 하나 (날 3). isCompanion 이면 함께 다닌다.
        private IEnumerator LoadFriend(string regionId, Vector2Int cell, int bond, int fedDay, string bag, bool isCompanion)
        {
            Time.captureDeltaTime = 0f;
            string pets = PlayModeTestHelpers.PetsJson(
                isCompanion ? PlayModeTestHelpers.SparrowPetId : null, PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, bond, fedDay));
            yield return LoadPets(false, regionId, cell, ThirdDay, bag ?? PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection), pets);
            Time.captureDeltaTime = FrameSeconds;
            yield return null;
            AssertPetShown(PlayModeTestHelpers.SparrowPetId);
        }

        // 세 친구를 집에 두고 Farm 에서 시작한다 (날 3).
        private IEnumerator LoadThreeFriendsOnFarm(int sparrowBond, int squirrelBond, int otterBond, int fedDay)
        {
            Time.captureDeltaTime = 0f;
            string pets = PlayModeTestHelpers.PetsJson(
                null,
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, sparrowBond, fedDay),
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SquirrelPetId, squirrelBond, fedDay),
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.OtterPetId, otterBond, fedDay));
            yield return LoadPets(false, FarmRegionId, _farmCat, ThirdDay, PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection), pets);
            Time.captureDeltaTime = FrameSeconds;
            yield return null;
        }

        private IEnumerator LoadRanchFlowing(string ranchJson)
        {
            Time.captureDeltaTime = 0f;
            yield return LoadRanch(false, _ranchSpawn, SecondDay, null, ranchJson);
            Assert.IsTrue(Ranch.IsOpen, "전제: 축사가 열려 있다");
            Time.captureDeltaTime = FrameSeconds;
            yield return null;
            yield return null;
        }

        private static string Food(string itemId)
        {
            return PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(itemId, FoodCount));
        }

        private Vector2Int CellOfSparrow()
        {
            Assert.IsTrue(Pets.TryGetCell(PlayModeTestHelpers.SparrowPetId, out Vector2Int cell), "참새가 놓여 있지 않다");
            return cell;
        }

        private Pet PetOf(string petId)
        {
            return PetObject(Pets.IndexOf(petId));
        }

        private void AssertPetShown(string petId)
        {
            Assert.IsTrue(Pets.IsShown(petId), "그 종이 놓여 있지 않다: " + petId);
            Assert.IsTrue(PetOf(petId).IsShown, "그 종의 오브젝트가 꺼져 있다: " + petId);
        }

        // 지금 저장하면 그 종이 친구로 적힌다.
        private void AssertSavedAsFriend(string petId)
        {
            StringAssert.Contains(
                "\"_petId\":\"" + petId + "\",\"_tameCount\":" + PlayModeTestHelpers.PetTameFeeds, Pets.CaptureState(), "저장에 친구로 적히지 않았다");
        }

        private static HeartPops Hearts()
        {
            HeartPops hearts = Object.FindAnyObjectByType<HeartPops>();
            Assert.IsNotNull(hearts, "떠오르는 하트가 없다");
            return hearts;
        }

        private static CreatureFeelSettings Feel()
        {
            return PlayModeTestHelpers.FindLoadedAsset<CreatureFeelSettings>();
        }

        // 동물용 움직임 표 (고양이의 표준 표도 불러와 있으므로 참새의 애니메이터가 쓰는 것을 고른다).
        private static CatMotion CreatureMotion()
        {
            foreach (CatMotion motion in Resources.FindObjectsOfTypeAll<CatMotion>())
            {
                if (motion.name == "SO_CatMotion_Creature")
                {
                    return motion;
                }
            }

            Assert.Fail("동물용 움직임 표가 불러와 있지 않다");
            return null;
        }

        private static IEnumerator WaitSeconds(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end)
            {
                yield return null;
            }
        }

        private static Action PrivateAction(object target, string name)
        {
            MethodInfo method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "메서드가 없다: " + name);
            return (Action)Delegate.CreateDelegate(typeof(Action), target, method);
        }
    }
}
