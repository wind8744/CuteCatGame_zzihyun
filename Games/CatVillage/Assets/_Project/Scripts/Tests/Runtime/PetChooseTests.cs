using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 함께 다니는 것을 고르는 동작을 Game 씬에서 확인한다: 집의 친구를 먹이 없이 누르면 데리고 나가고 (먼저 다니던 것은 집의 자리로),
    /// 함께 다니는 것을 집에서 누르면 집에 두고, 집 밖에서 누르면 하트의 안내만 뜬다. 시무룩한 친구는 따라오지 않고 먹이면 곧바로 따라온다.
    /// 함께 다니는 것이 없을 때의 새 친구는 그 자리에서 따라오고, 있으면 집으로 간다. 고른 것은 껐다 켜도 그대로다.
    /// 따로 적지 않으면 집, 날 3, 고양이 (6, 2), 친구 Sparrow·Otter (각 친밀도 6, 어제 먹였다).
    /// 한 테스트 안의 고르기의 동작 사이에는 한 프레임을 넘긴다 (같은 프레임의 둘째 고르기는 받지 않는다).
    /// </summary>
    public sealed class PetChooseTests : SceneTestBase
    {
        private const string FromFarmSpawnId = "FromFarm";
        private const string CaptureFilePrefix = "m11b_s18b_heart-";
        private const string CountSeparator = "/";
        private const string CompanionFieldPrefix = "\"_companionId\":\"";
        private const string FieldSuffix = "\"";

        private const int FirstDay = 1;
        private const int SecondDay = 2;
        private const int ThirdDay = 3;
        private const int FourthDay = 4;

        // 동작 버튼의 그림 (ATL_ActionIcons).
        private const string HeartIconName = "SPR_Action_Heart";
        private const string TakeAlongIconName = "SPR_Action_Follow";
        private const string KeepHomeIconName = "SPR_Action_Home";

        // 친구의 친밀도 (하트 하나)와, 좋아하는 것을 한 번 먹인 뒤 (하트 둘).
        private const int Bond = 6;
        private const int BondAfterFeed = 7;
        private const int BondAfterFavorite = 8;
        private const int OneHeart = 1;
        private const int TwoHearts = 2;

        // 길들이는 진행의 빈 값과, 친구가 되기 직전의 진행.
        private const int NoBond = 0;
        private const int NoDay = 0;
        private const int AlmostTamed = 2;

        // 안내를 지우려고 흘리는 실제 시간과, 걸음을 끝까지 흘리는 시간 (초).
        private const float NoticeClearSeconds = 10f;
        private const float LongSeconds = 10f;

        // 데려가거나 먹인 뒤 "집에 두기" 를 다시 받기까지보다 긴 시간 (초).
        private const float GuardSeconds = 1.1f;

        // 집: 고양이의 칸과 그 서쪽 (동반이 놓이는 칸), 후보의 첫 둘, 문 안과 그 서쪽, 문, 침대 옆과 그 동쪽.
        private readonly Vector2Int _cat = new Vector2Int(6, 2);
        private readonly Vector2Int _westOfCat = new Vector2Int(5, 2);
        private readonly Vector2Int _firstSpot = new Vector2Int(7, 1);
        private readonly Vector2Int _secondSpot = new Vector2Int(6, 1);
        private readonly Vector2Int _homeEntryWest = new Vector2Int(3, 1);

        // 문 안의 서·동·남과 Farm 집 앞의 서·동은 문과 그 이웃이라 머물기 금지다 (M10c S4). 동반은 문 안의 북쪽, 집 앞의 남쪽에 선다.
        private readonly Vector2Int _homeEntryNorth = new Vector2Int(4, 2);
        private readonly Vector2Int _farmFromHomeSouth = new Vector2Int(22, 1);
        private readonly Vector2Int _door = new Vector2Int(4, 0);
        private readonly Vector2Int _bedSide = new Vector2Int(1, 4);
        private readonly Vector2Int _bedSideEast = new Vector2Int(2, 4);

        // 동작 버튼으로 고를 때 서는 자리 (M10d S4b G4): 첫 후보 바로 위에서 아래를 본다.
        // 고양이의 칸 (6, 2) 에서는 첫 후보가 대각선이라 바로 아래의 둘째 후보가 먼저 골라진다 (이웃은 가까운 순).
        // 둘째 후보는 그 서쪽 (5, 1) 에서 오른쪽을 보고 고른다 (동반이 선 (6, 2) 를 비켜서). 동반은 따라와 (5, 2) 에 선다.
        private readonly Vector2Int _aboveFirstSpot = new Vector2Int(7, 2);
        private readonly Vector2Int _westOfSecondSpot = new Vector2Int(5, 1);
        private readonly Vector2Int _aboveWestOfSecondSpot = new Vector2Int(5, 2);

        // Farm: 풀밭과 그 서쪽, 집 앞과 그 서쪽, 집의 문.
        private readonly Vector2Int _farmCat = new Vector2Int(6, 8);
        private readonly Vector2Int _farmWest = new Vector2Int(5, 8);
        private readonly Vector2Int _farmFromHome = new Vector2Int(22, 2);
        private readonly Vector2Int _farmFromHomeWest = new Vector2Int(21, 2);
        private readonly Vector2Int _farmDoor = new Vector2Int(22, 3);

        // Village: 야생 참새의 칸, 그 이웃(고양이)과 고양이의 서쪽.
        private readonly Vector2Int _sparrowCell = new Vector2Int(29, 15);
        private readonly Vector2Int _besideSparrow = new Vector2Int(28, 15);
        private readonly Vector2Int _westOfBesideSparrow = new Vector2Int(27, 15);

        [UnityTest]
        public IEnumerator Choose_ActOnAHomeFriendWithEmptyHand_ItFollows()
        {
            yield return LoadHomeFriends(true, _cat, null, SecondDay, SecondDay, null);
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _secondSpot);
            Assert.IsFalse(Pets.IsFollowing, "전제: 아무도 따라오지 않는다");
            Assert.IsNull(Bag.SelectedItem, "전제: 고른 것이 없다");

            yield return FaceFirstSpot();
            Assert.IsTrue(Act(), "집의 친구를 본 동작 버튼이 거절됐다");

            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "누른 친구가 동반이 되지 않았다");
            Assert.IsTrue(Pets.IsFollowing, "고른 것이 따라오지 않는다");
            AssertNotice(PetFollowsText);

            // 고양이 바로 옆에 앉아 있었다: 그 자리에서 따라오기 시작한다 (M11c S22).
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _secondSpot);
            AssertLedgersUntouched(SecondDay, SecondDay);
        }

        [UnityTest]
        public IEnumerator Choose_AnotherFriend_SwapsAndSendsTheFirstHome()
        {
            yield return LoadHomeFriends(true, _cat, null, SecondDay, SecondDay, null);
            yield return FaceFirstSpot();
            Assert.IsTrue(Act(), "전제: Sparrow 를 고르는 동작 버튼");
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "전제: Sparrow 가 동반이다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
            yield return null;
            Notice.Advance(NoticeClearSeconds);

            // 순간 이동한 고양이를 동반이 따라와 그 위 칸에 선다.
            StandFacing(_westOfSecondSpot, Vector2Int.right);
            yield return null;
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _aboveWestOfSecondSpot);
            Assert.AreEqual(ActionKind.Pet, Player.PickOffer().Kind, "전제: 둘째 후보 옆에서 그쪽을 보면 동작 버튼은 애완동물이다");
            Assert.IsTrue(Act(), "다른 친구를 본 동작 버튼이 거절됐다");

            // 먼저 다니던 것은 집의 빈 첫 후보에 앉는다. 새로 고른 것은 동작 버튼이 닿는 곳 (고양이 바로 옆) 이라 그 자리에서 따라온다
            // (M10d S4b G4: 탭 길에서는 먼 친구를 고르면 먼저 다니던 것의 칸으로 옮겨 놓였다).
            Assert.AreEqual(PlayModeTestHelpers.OtterPetId, Pets.CompanionId, "누른 친구로 바뀌지 않았다");
            Assert.IsTrue(Pets.IsFollowing, "바꿔 고른 것이 따라오지 않는다");
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _secondSpot);
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
            Assert.IsFalse(Pets.CanUseAt(_aboveWestOfSecondSpot), "집으로 간 동반이 떠난 자리에 애완동물의 탭이 남았다");
            Assert.IsTrue(Pets.CanUseAt(_secondSpot), "새 동반의 칸에 애완동물의 일이 없다");
            AssertNotice(PetFollowsText);
            AssertLedgersUntouched(SecondDay, SecondDay);
        }

        [UnityTest]
        public IEnumerator Choose_TheFriendOnTheFirstSpot_TheOldCompanionSitsElsewhere()
        {
            // 동반은 Sparrow, 첫 후보에 앉은 것은 Otter 다. Otter 는 앉은 자리에서 따라오기 시작하므로 그 칸은 비지 않는다.
            yield return LoadHomeFriends(true, _cat, PlayModeTestHelpers.SparrowPetId, SecondDay, SecondDay, null);
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _firstSpot);
            yield return FaceFirstSpot();
            Assert.IsTrue(Act(), "첫 후보의 친구를 본 동작 버튼이 거절됐다");

            Assert.AreEqual(PlayModeTestHelpers.OtterPetId, Pets.CompanionId, "누른 친구로 바뀌지 않았다");
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _firstSpot);
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _secondSpot);
        }

        [UnityTest]
        public IEnumerator Choose_ActOnTheCompanionAtHome_ItStays()
        {
            yield return LoadHomeFriends(true, _cat, null, SecondDay, SecondDay, null);
            yield return FaceFirstSpot();
            Assert.IsTrue(Act(), "전제: Sparrow 를 고르는 동작 버튼");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
            yield return null;
            Notice.Advance(NoticeClearSeconds);

            // 앞에 그대로 있는 동반을 누른다 (걷지 않는다). 데려가기로 한 직후의 누름은 쓰다듬기다: 연달아 누른 손이 떼어 놓지 않는다 (M11c S22).
            Act();
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "데려가자마자 또 누른 것이 집에 두었다");
            Pets.Advance(GuardSeconds);
            yield return null;
            Assert.IsTrue(Act(), "동반을 본 동작 버튼이 거절됐다");

            Assert.AreEqual(string.Empty, Pets.CompanionId, "집에 뒀는데 동반이 남았다");
            Assert.IsFalse(Pets.IsFollowing, "집에 뒀는데 따라온다");
            AssertNotice(PetStaysText);
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _secondSpot);
            Assert.AreEqual(_aboveFirstSpot, PlayerCell, "동작 버튼인데 고양이가 걸었다");
            AssertLedgersUntouched(SecondDay, SecondDay);
        }

        [UnityTest]
        public IEnumerator Choose_ActOnTheCompanionOutside_OnlyShowsHearts()
        {
            yield return LoadFriends(
                true,
                PlayModeTestHelpers.FarmRegionId,
                _farmCat,
                ThirdDay,
                PlayModeTestHelpers.SparrowPetId,
                SecondDay,
                SecondDay,
                null);
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _farmWest);
            AssertPetHidden(PlayModeTestHelpers.OtterPetId);
            Assert.IsNull(Bag.SelectedItem, "전제: 고른 것이 없다");

            Assert.IsTrue(UseCell(_farmWest), "동반의 칸의 동작이 거절됐다");

            // 집 밖에서는 쓰다듬을 뿐이다.
            AssertNotice(PetHeartsPrefix + CountText(OneHeart, PlayModeTestHelpers.PetMaxHearts));
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "집 밖의 탭이 동반을 떼어 놓았다");
            Assert.IsTrue(Pets.IsFollowing, "집 밖의 탭 뒤에 따라오지 않는다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _farmWest);
            Assert.AreEqual(_farmCat, PlayerCell, "동반의 칸의 탭인데 고양이가 걸었다");
            AssertLedgersUntouched(SecondDay, SecondDay);
        }

        [UnityTest]
        public IEnumerator Choose_SulkyFriend_Refuses()
        {
            // Otter 는 그저께 먹였다: 시무룩하다.
            yield return LoadHomeFriends(true, _cat, PlayModeTestHelpers.SparrowPetId, SecondDay, FirstDay, null);
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _westOfCat);
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _firstSpot);
            Assert.IsTrue(Pets.IsSulky(PlayModeTestHelpers.OtterPetId), "전제: Otter 가 시무룩하다");

            Assert.IsTrue(UseCell(_firstSpot), "시무룩한 친구의 칸의 동작이 거절됐다");

            AssertNotice(PetSulkingText);
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "시무룩한 친구를 눌렀는데 동반이 바뀌었다");
            Assert.IsTrue(Pets.IsFollowing, "먼저 다니던 것이 따라오지 않는다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _westOfCat);
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _firstSpot);
            Assert.AreSame(PetData.SulkBadge, PetOf(PlayModeTestHelpers.OtterPetId).BadgeSprite, "시무룩한 표시가 아니다");
            AssertLedgersUntouched(SecondDay, FirstDay);
        }

        [UnityTest]
        public IEnumerator Choose_SulkyCompanionWithEmptyHand_StaysChosen()
        {
            // Sparrow 는 그저께 먹였다: 동반으로 골라져 있지만 시무룩해서 집의 자리에 있다. 가방에 먹이가 없다.
            yield return LoadHomeFriends(true, _cat, PlayModeTestHelpers.SparrowPetId, FirstDay, SecondDay, null);
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _secondSpot);
            Assert.IsTrue(Pets.IsSulky(PlayModeTestHelpers.SparrowPetId), "전제: Sparrow 가 시무룩하다");
            Assert.IsFalse(Pets.IsFollowing, "전제: 시무룩한 동반은 따라오지 않는다");
            Assert.IsNull(Bag.SelectedItem, "전제: 고른 것이 없다");

            Assert.IsTrue(UseCell(_firstSpot), "시무룩한 동반의 칸의 동작이 거절됐다");

            // 시무룩하다는 안내만 뜬다. 고른 것이 풀리지 않아야 나중에 먹였을 때 다시 고를 필요 없이 따라온다.
            AssertNotice(PetSulkingText);
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "시무룩한 동반을 빈손으로 눌렀는데 고른 것이 풀렸다");
            Assert.IsFalse(Pets.IsFollowing, "시무룩한 동반이 따라온다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _secondSpot);
            Assert.AreSame(PetData.SulkBadge, PetOf(PlayModeTestHelpers.SparrowPetId).BadgeSprite, "시무룩한 표시가 아니다");
            AssertLedgersUntouched(FirstDay, SecondDay);
        }

        [UnityTest]
        public IEnumerator Choose_FoodInHandAndAlreadyFed_DoesNotToggle()
        {
            // Sparrow 는 오늘 먹였다.
            yield return LoadHomeFriends(
                true, _cat, PlayModeTestHelpers.SparrowPetId, ThirdDay, SecondDay, Bag1(PlayModeTestHelpers.CloverItemId));
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _westOfCat);
            SelectItem(PlayModeTestHelpers.CloverItemId);
            string[] bag = SnapshotBag();

            Assert.IsTrue(UseCell(_westOfCat), "동반의 칸의 동작이 거절됐다");

            // 수확물을 골랐으면 언제나 먹이의 탭이다. 이미 먹였어도 고르기로 넘어가지 않는다.
            AssertNotice(PetAlreadyFedText);
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "먹이를 든 탭이 동반을 떼어 놓았다");
            Assert.IsTrue(Pets.IsFollowing, "먹이를 든 탭 뒤에 따라오지 않는다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _westOfCat);
            AssertBagUnchanged(bag, "이미 먹였는데 먹이가 줄었다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "이미 먹였는데 먹이가 줄었다");
            AssertLedgersUntouched(ThirdDay, SecondDay);
        }

        [UnityTest]
        public IEnumerator Choose_FeedingASulkyCompanion_FollowsAgainAtOnce()
        {
            // Sparrow 는 그저께 먹였다: 동반으로 골라져 있지만 시무룩해서 집의 자리에 있다.
            yield return LoadHomeFriends(
                true, _cat, PlayModeTestHelpers.SparrowPetId, FirstDay, SecondDay, Bag1(PlayModeTestHelpers.CloverItemId));
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _secondSpot);
            Assert.IsFalse(Pets.IsFollowing, "전제: 시무룩한 동반은 따라오지 않는다");
            SelectItem(PlayModeTestHelpers.CloverItemId);

            yield return FaceFirstSpot();
            Assert.IsTrue(Act(), "시무룩한 동반을 본 동작 버튼이 거절됐다");

            // 먹이면 같은 호출 안에서 풀리고 선 자리에서 따라온다. 다시 고를 필요가 없다.
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "먹이가 줄지 않았다");
            AssertPetLedger(
                PlayModeTestHelpers.SparrowPetId, PlayModeTestHelpers.PetTameFeeds, true, BondAfterFeed, ThirdDay);
            Assert.IsFalse(Pets.IsSulky(PlayModeTestHelpers.SparrowPetId), "먹였는데 시무룩하다");
            Assert.IsTrue(Pets.IsFollowing, "먹였는데 따라오지 않는다");
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "고른 것이 바뀌었다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
            Assert.AreSame(PetData.FedBadge, PetOf(PlayModeTestHelpers.SparrowPetId).BadgeSprite, "오늘 먹인 표시가 아니다");
            AssertNotice(PetFedPrefix + CountText(OneHeart, PlayModeTestHelpers.PetMaxHearts));
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _secondSpot);
            AssertPetLedger(PlayModeTestHelpers.OtterPetId, PlayModeTestHelpers.PetTameFeeds, true, Bond, SecondDay);
        }

        [UnityTest]
        public IEnumerator Choose_NewDayMakesTheCompanionSulky_ItGoesToItsSpot()
        {
            yield return LoadHomeFriends(false, _bedSide, PlayModeTestHelpers.SparrowPetId, SecondDay, SecondDay, null);
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _bedSideEast);
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _firstSpot);
            Assert.IsTrue(Pets.IsFollowing, "전제: Sparrow 가 따라온다");

            // 먹이지 않고 잔다. 새 아침에는 둘 다 어제를 굶었다.
            yield return SleepInBedToSummary();
            yield return DismissSummary();

            Assert.AreEqual(FourthDay, Cycle.Day, "날이 넘어가지 않았다");
            Assert.IsFalse(Pets.IsFollowing, "시무룩한데 따라온다");
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "시무룩해도 고른 것은 그대로다");
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _firstSpot);
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _secondSpot);
            Assert.AreSame(PetData.SulkBadge, PetOf(PlayModeTestHelpers.SparrowPetId).BadgeSprite, "Sparrow 의 시무룩한 표시");
            Assert.AreSame(PetData.SulkBadge, PetOf(PlayModeTestHelpers.OtterPetId).BadgeSprite, "Otter 의 시무룩한 표시");

            // 하루를 거른 것은 시무룩일 뿐 친밀도는 그대로다.
            AssertLedgersUntouched(SecondDay, SecondDay);
        }

        [UnityTest]
        public IEnumerator Befriend_WithNobodyFollowing_TheNewFriendFollowsAtOnce()
        {
            string pets = PlayModeTestHelpers.PetsJson(
                null,
                PlayModeTestHelpers.PetJson(PlayModeTestHelpers.SparrowPetId, AlmostTamed, NoDay, NoBond, ThirdDay));
            yield return LoadPets(
                true,
                PlayModeTestHelpers.VillageRegionId,
                _besideSparrow,
                FourthDay,
                Bag1(PlayModeTestHelpers.CloverItemId),
                pets);
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _sparrowCell);
            Assert.IsFalse(Pets.IsFollowing, "전제: 아무도 따라오지 않는다");
            SelectItem(PlayModeTestHelpers.CloverItemId);

            Assert.IsTrue(UseCell(_sparrowCell), "야생 참새의 칸의 동작이 거절됐다");

            // 함께 다니는 것이 없으면 새 친구가 그 자리에서 따라온다.
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "먹이가 줄지 않았다");
            AssertPetLedger(
                PlayModeTestHelpers.SparrowPetId,
                PlayModeTestHelpers.PetTameFeeds,
                true,
                PlayModeTestHelpers.PetStartBond,
                FourthDay);
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "새 친구가 동반이 되지 않았다");
            Assert.IsTrue(Pets.IsFollowing, "새 친구가 따라오지 않는다");
            AssertNotice(PetBefriendedText);
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _sparrowCell);
            Assert.IsTrue(Pets.CanUseAt(_sparrowCell), "그 자리에서 따라오는 새 친구의 칸에 애완동물의 일이 없다");
        }

        [UnityTest]
        public IEnumerator Befriend_WithACompanion_TheNewFriendGoesHome()
        {
            string pets = PlayModeTestHelpers.PetsJson(
                PlayModeTestHelpers.OtterPetId,
                PlayModeTestHelpers.PetJson(PlayModeTestHelpers.SparrowPetId, AlmostTamed, NoDay, NoBond, ThirdDay),
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.OtterPetId, Bond, ThirdDay));
            yield return LoadPets(
                true,
                PlayModeTestHelpers.VillageRegionId,
                _besideSparrow,
                FourthDay,
                Bag1(PlayModeTestHelpers.CloverItemId),
                pets);
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _sparrowCell);
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _westOfBesideSparrow);
            Assert.IsTrue(Pets.IsFollowing, "전제: Otter 가 따라온다");
            SelectItem(PlayModeTestHelpers.CloverItemId);

            Assert.IsTrue(UseCell(_sparrowCell), "야생 참새의 칸의 동작이 거절됐다");

            // 함께 다니는 것이 있으면 새 친구는 집으로 간다.
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "먹이가 줄지 않았다");
            AssertPetLedger(
                PlayModeTestHelpers.SparrowPetId,
                PlayModeTestHelpers.PetTameFeeds,
                true,
                PlayModeTestHelpers.PetStartBond,
                FourthDay);
            AssertPetLeaving(PlayModeTestHelpers.SparrowPetId);
            Assert.AreEqual(PlayModeTestHelpers.OtterPetId, Pets.CompanionId, "먼저 다니던 것이 바뀌었다");
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _westOfBesideSparrow);
            AssertPetLedger(PlayModeTestHelpers.OtterPetId, PlayModeTestHelpers.PetTameFeeds, true, Bond, ThirdDay);
            AssertNotice(PetBefriendedHomeText);

            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.HomeRegionId, FromFarmSpawnId), "집으로 옮기지 못했다");

            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _homeEntryNorth);
            Assert.IsTrue(World.CurrentRegion.NoStayCells.Contains(_homeEntryWest), "전제: 문 안의 서쪽은 문의 이웃이다");
        }

        [UnityTest]
        public IEnumerator Choose_Relaunch_KeepsTheCompanionBesideTheCat()
        {
            yield return LoadHomeFriends(true, _cat, null, SecondDay, SecondDay, null);
            yield return FaceFirstSpot();
            Assert.IsTrue(Act(), "전제: Sparrow 를 고르는 동작 버튼");
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "전제: Sparrow 가 동반이다");
            Vector2Int savedCell = PlayerCell;

            Saver.SaveNow();
            string section = PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.PetsSectionId);
            StringAssert.Contains(
                CompanionFieldPrefix + PlayModeTestHelpers.SparrowPetId + FieldSuffix, section, "섹션에 고른 것이 적히지 않았다");

            yield return Relaunch(SceneNames.Game);

            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "전제: 집에서 다시 켜졌다");
            Assert.AreEqual(savedCell, PlayerCell, "전제: 저장한 칸에서 다시 켜졌다");
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "껐다 켰더니 고른 것이 사라졌다");
            Assert.IsTrue(Pets.IsFollowing, "껐다 켰더니 따라오지 않는다");

            // 위치는 저장하지 않는다. 고양이 옆에 다시 놓인다.
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, savedCell + Vector2Int.left);
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _firstSpot);
            AssertLedgersUntouched(SecondDay, SecondDay);
        }

        [UnityTest]
        public IEnumerator Choose_OutAndBackIn_CompanionFollowsAndTheOtherWaitsAtHome()
        {
            yield return LoadHomeFriends(false, _cat, null, SecondDay, SecondDay, null);
            Assert.IsTrue(UseCell(_firstSpot), "전제: Sparrow 를 고르는 동작");
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "전제: Sparrow 가 동반이다");
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _secondSpot);

            // 문으로 걸어 나간다. RegionEntered 는 전환 도중에 온다.
            yield return WalkToCell(_door);
            Assert.AreEqual(PlayModeTestHelpers.FarmRegionId, World.CurrentRegion.Id, "문으로 걸어 나가 Farm 에 서지 않았다");
            Assert.AreEqual(_farmFromHome, PlayerCell, "전제: Farm 의 집 앞");
            Assert.IsTrue(Pets.IsFollowing, "집 밖에서 따라오지 않는다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _farmFromHomeSouth);
            AssertPetHidden(PlayModeTestHelpers.OtterPetId);

            // 집의 문으로 걸어 들어온다. 집에 남은 것은 빈 첫 후보에 앉는다.
            yield return WalkToCell(_farmDoor);
            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "집으로 걸어 들어오지 않았다");
            Assert.IsTrue(Pets.IsFollowing, "집에 돌아와서 따라오지 않는다");
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _firstSpot);
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _homeEntryNorth);
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "문을 드나들었더니 고른 것이 바뀌었다");
        }

        [UnityTest]
        public IEnumerator Feed_CompanionStoppedOnAHomeFriendsSpot_RestsBesideAndTheActFeedsTheHomeFriend()
        {
            yield return LoadHomeFriends(
                true, _cat, PlayModeTestHelpers.SparrowPetId, SecondDay, SecondDay, Bag1(PlayModeTestHelpers.MinnowItemId));
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _westOfCat);
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _firstSpot);

            // 고양이가 Otter 의 칸을 밟았다가 물러난다. Otter 는 비켰다가 제자리로 돌아오고, 동반은 쉴 칸(떠난 칸)이 Otter 의 칸이라
            // 고양이 곁의 다른 칸에서 쉰다. 둘이 한 칸에 서지 않는다 (M10c S4. 전에는 겹쳐 서서 겹친 탭을 시험했다).
            StandAt(_firstSpot);
            Pets.Advance(LongSeconds);
            Assert.AreNotEqual(_firstSpot, CellOf(PlayModeTestHelpers.OtterPetId), "고양이가 선 칸에서 Otter 가 비키지 않았다");
            StandAt(_cat);
            Pets.Advance(LongSeconds);
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _firstSpot);
            Assert.AreNotEqual(_firstSpot, CellOf(PlayModeTestHelpers.SparrowPetId), "동반이 Otter 와 한 칸에 섰다");
            Assert.AreNotEqual(_cat, CellOf(PlayModeTestHelpers.SparrowPetId), "동반이 고양이와 한 칸에 섰다");
            SelectItem(PlayModeTestHelpers.MinnowItemId);

            Assert.IsTrue(UseCell(_firstSpot), "집의 친구가 선 칸의 동작이 거절됐다");

            // 집의 친구가 받는다. Minnow 는 수달이 좋아하는 것이고 참새는 먹지 않는다.
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.MinnowItemId), "먹이가 줄지 않았다");
            AssertPetLedger(
                PlayModeTestHelpers.OtterPetId, PlayModeTestHelpers.PetTameFeeds, true, BondAfterFavorite, ThirdDay);
            AssertNotice(PetFedPrefix + CountText(TwoHearts, PlayModeTestHelpers.PetMaxHearts));
            AssertPetLedger(PlayModeTestHelpers.SparrowPetId, PlayModeTestHelpers.PetTameFeeds, true, Bond, SecondDay);
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "집의 친구를 먹였는데 동반이 바뀌었다");
            Assert.IsTrue(Pets.IsFollowing, "집의 친구를 먹였는데 동반이 따라오지 않는다");
            Assert.AreNotEqual(_firstSpot, CellOf(PlayModeTestHelpers.SparrowPetId), "먹인 뒤 동반이 Otter 와 한 칸에 섰다");
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _firstSpot);
        }

        [UnityTest]
        public IEnumerator ActionButton_ShowsWhatTheHeartWillDo_FeedTakeAlongOrKeepHome()
        {
            // S18 (ux3): 하트 하나가 쓰다듬기·먹이 주기·데려가기·집에 두기를 다 했다. 누르기 전에 그림으로 갈린다:
            // 먹이 주기면 하트 곁에 먹일 아이템의 그림이 붙고 (그 누름이 아이템을 쓴다), 데려가기와 집에 두기는 하트 대신 제 그림이다.
            yield return LoadHomeFriends(
                true, _cat, null, SecondDay, SecondDay,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CloverItemId, 2)));
            ActionPadButton button = Object.FindAnyObjectByType<ActionPadButton>();
            ItemCatalog catalog = PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>();
            Assert.IsTrue(catalog.TryGetItem(PlayModeTestHelpers.CloverItemId, out ItemDefinition clover));

            // 빈손으로 집의 친구를 본다: 데려가기.
            yield return FaceFirstSpot();
            yield return null;
            Assert.AreEqual(ActionDetail.TakeAlong, Pets.GetDetailAt(_firstSpot, out string itemId));
            Assert.IsNull(itemId);
            Assert.AreEqual(ActionKind.Pet, button.ShownKind);
            Assert.AreEqual(ActionDetail.TakeAlong, button.ShownDetail);
            Assert.AreEqual(TakeAlongIconName, button.ShownIcon.name, "데려가기의 그림");
            Assert.IsFalse(button.IsItemBadgeShown, "아이템을 쓰지 않는데 딱지가 있다");
            Assert.IsFalse(button.IsSoftShown, "마주 본 대상의 제안이 옅다");

            // 먹을 것을 고른다: 먹이 주기. 하트 그대로고 그 아이템의 딱지가 붙는다.
            SelectItem(PlayModeTestHelpers.CloverItemId);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionDetail.Feed, Pets.GetDetailAt(_firstSpot, out itemId));
            Assert.AreEqual(PlayModeTestHelpers.CloverItemId, itemId);
            Assert.AreEqual(ActionDetail.Feed, button.ShownDetail);
            Assert.AreEqual(HeartIconName, button.ShownIcon.name, "먹이 주기는 하트 그대로다");
            Assert.IsTrue(button.IsItemBadgeShown, "먹일 아이템의 딱지가 없다");
            Assert.AreEqual(clover.Icon, button.ItemBadgeIcon, "딱지의 그림이 먹일 아이템이 아니다");

            // 하트가 무엇을 할지는 프레임마다 다시 묻는다: 할당하지 않는다.
            MethodInfo method = typeof(PlayerController).GetMethod("RefreshOffer", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "PlayerController 에 RefreshOffer 가 없다");
            var refresh = (Action)Delegate.CreateDelegate(typeof(Action), Player, method);
            refresh();
            Assert.That(() => refresh(), Is.Not.AllocatingGCMemory());

            // 누르면 그림이 말한 대로 먹인다. 오늘 이미 먹였으니 다음 누름은 아이템을 쓰지 않는다: 딱지가 사라진다.
            Assert.IsTrue(Act(), "먹이 주기가 거절됐다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "그림은 먹이 주기였는데 먹이가 줄지 않았다");
            Assert.AreEqual(string.Empty, Pets.CompanionId, "먹이 주기의 그림인데 데려갔다");
            yield return null;
            yield return null;
            Assert.AreEqual(ActionDetail.None, Pets.GetDetailAt(_firstSpot, out itemId));
            Assert.AreEqual(ActionDetail.None, button.ShownDetail);
            Assert.IsFalse(button.IsItemBadgeShown, "이미 먹였는데 딱지가 남았다");
            Assert.AreEqual(HeartIconName, button.ShownIcon.name);
            Assert.IsTrue(Act());
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "딱지가 없는 누름이 먹이를 썼다");

            // 고른 것을 내려놓으면 다시 데려가기고, 누르면 따라온다.
            TapSlot(Bag.SelectedIndex);
            Assert.IsNull(Bag.SelectedItem, "전제: 고른 것이 없다");
            yield return null;
            yield return null;
            Assert.AreEqual(ActionDetail.TakeAlong, button.ShownDetail);
            Assert.IsTrue(Act());
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "그림은 데려가기였는데 따라오지 않는다");
            yield return null;
            Notice.Advance(NoticeClearSeconds);

            // 데려가기로 한 직후에는 쓰다듬기다 (누르는 것과 같은 그림: 하트 그대로).
            yield return null;
            Assert.AreEqual(ActionDetail.None, button.ShownDetail, "데려가자마자 집에 두기의 그림이다");

            // 집에서 함께 다니는 것을 본다: 집에 두기.
            Pets.Advance(GuardSeconds);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionDetail.KeepHome, button.ShownDetail);
            Assert.AreEqual(KeepHomeIconName, button.ShownIcon.name, "집에 두기의 그림");
            Assert.IsFalse(button.IsItemBadgeShown);
            Assert.IsTrue(Act());
            Assert.AreEqual(string.Empty, Pets.CompanionId, "그림은 집에 두기였는데 남았다");
        }

        [UnityTest]
        public IEnumerator Capture_HeartButton_TakeAlongFeedAndKeepHome()
        {
            // 사람과 리뷰어가 보는 화면 (S18): 하트의 버튼이 데려가기, 먹이 주기 (먹일 아이템의 딱지), 집에 두기일 때.
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);
            yield return LoadHomeFriends(
                true, _cat, null, SecondDay, SecondDay,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CloverItemId, 2)));
            ActionPadButton button = Object.FindAnyObjectByType<ActionPadButton>();

            yield return FaceFirstSpot();
            yield return null;
            Assert.AreEqual(ActionDetail.TakeAlong, button.ShownDetail, "전제: 데려가기");
            PlayModeTestHelpers.Capture(Path.Combine(directory, CaptureFilePrefix + "take-along.png"), true);

            SelectItem(PlayModeTestHelpers.CloverItemId);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionDetail.Feed, button.ShownDetail, "전제: 먹이 주기");
            PlayModeTestHelpers.Capture(Path.Combine(directory, CaptureFilePrefix + "feed.png"), true);

            TapSlot(Bag.SelectedIndex);
            yield return null;
            yield return null;
            Assert.IsTrue(Act(), "데려가기가 거절됐다");
            yield return null;
            Notice.Advance(NoticeClearSeconds);
            Pets.Advance(GuardSeconds);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionDetail.KeepHome, button.ShownDetail, "전제: 집에 두기");
            PlayModeTestHelpers.Capture(Path.Combine(directory, CaptureFilePrefix + "keep-home.png"), true);
        }

        // 그 종이 지금 선 칸. 놓여 있지 않으면 실패한다.
        private Vector2Int CellOf(string petId)
        {
            Assert.IsTrue(Pets.TryGetCell(petId, out Vector2Int cell), "그 종이 놓여 있지 않다: " + petId);
            return cell;
        }

        // 집의 그 칸에서 날 3 10:00 에 시작한다. 친구 Sparrow·Otter (친밀도 6), 마지막으로 먹인 날은 종마다 준다.
        private IEnumerator LoadHomeFriends(
            bool isFrozen,
            Vector2Int catCell,
            string companionId,
            int sparrowFedDay,
            int otterFedDay,
            string inventoryJson)
        {
            yield return LoadFriends(
                isFrozen,
                PlayModeTestHelpers.HomeRegionId,
                catCell,
                ThirdDay,
                companionId,
                sparrowFedDay,
                otterFedDay,
                inventoryJson);
        }

        // 그 지역의 그 칸에서 그 날 10:00 에 시작한다. 친구 Sparrow·Otter (친밀도 6). companionId 가 null 이면 동반이 없다.
        private IEnumerator LoadFriends(
            bool isFrozen,
            string regionId,
            Vector2Int catCell,
            int day,
            string companionId,
            int sparrowFedDay,
            int otterFedDay,
            string inventoryJson)
        {
            string pets = PlayModeTestHelpers.PetsJson(
                companionId,
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, Bond, sparrowFedDay),
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.OtterPetId, Bond, otterFedDay));
            yield return LoadPets(isFrozen, regionId, catCell, day, inventoryJson, pets);
            Assert.AreEqual(regionId, World.CurrentRegion.Id, "전제: 심은 지역에서 시작한다");
            Assert.AreEqual(day, Cycle.Day, "전제: 심은 날짜");
            Assert.AreEqual(catCell, PlayerCell, "전제: 심은 칸에 서 있다");
        }

        // 시작 가방의 칸 4 에 그 아이템이 하나 든 가방.
        private static string Bag1(string itemId)
        {
            return PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(itemId, 1));
        }

        private static string CountText(int value, int max)
        {
            return value.ToString(CultureInfo.InvariantCulture) + CountSeparator + max.ToString(CultureInfo.InvariantCulture);
        }

        private Pet PetOf(string petId)
        {
            return PetObject(Pets.IndexOf(petId));
        }

        // 고르기는 장부의 수를 바꾸지 않는다: 둘 다 친구이고 친밀도 6, 마지막으로 먹인 날이 그대로다.
        private void AssertLedgersUntouched(int sparrowFedDay, int otterFedDay)
        {
            AssertPetLedger(PlayModeTestHelpers.SparrowPetId, PlayModeTestHelpers.PetTameFeeds, true, Bond, sparrowFedDay);
            AssertPetLedger(PlayModeTestHelpers.OtterPetId, PlayModeTestHelpers.PetTameFeeds, true, Bond, otterFedDay);
        }

        // 안내가 그 글자로 떠 있다.
        private void AssertNotice(string expected)
        {
            Assert.IsTrue(Notice.IsVisible, "안내가 떠 있지 않다. 기대: " + expected);
            Assert.AreEqual(expected, Notice.Text, "안내의 글자");
        }

        // 첫 후보(Sparrow 의 집 자리) 바로 위에 서서 아래를 본다. 순간 이동 뒤 한 프레임 넘겨 둘레가 자리 잡게 하고, 동작 버튼이 그 친구인지 본다.
        private IEnumerator FaceFirstSpot()
        {
            StandFacing(_aboveFirstSpot, Vector2Int.down);
            yield return null;
            ActionOffer offer = Player.PickOffer();
            Assert.AreEqual(ActionKind.Pet, offer.Kind, "전제: 첫 후보 위에서 아래를 보면 동작 버튼은 애완동물이다");
            Assert.AreEqual(_firstSpot, offer.Cell, "전제: 첫 후보 자리의 친구가 대상이다");
        }
    }
}
