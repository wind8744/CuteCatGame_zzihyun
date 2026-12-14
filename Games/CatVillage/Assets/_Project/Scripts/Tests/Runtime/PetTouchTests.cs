using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 가상 터치스크린으로 애완동물의 탭의 실제 입력 경로를 검증한다: 야생의 것에게 먹이를 주고, 집의 친구를 고르고, 집 밖의 동반을 쓰다듬는다.
    /// 두 손가락이 같은 프레임에 닿아도 먹이는 한 번이고, 고른 것을 둘째 손가락이 도로 떼어 놓지 않고, 마지막 먹이를 준 뒤의 둘째 손가락이 고르기로 넘어가지 않는다.
    /// 포인터 기기는 테스트마다 터치스크린 하나만 둔다. 시간은 흐른다.
    /// </summary>
    public sealed class PetTouchTests : SceneTestBase
    {
        private const string TouchscreenDeviceName = "TestTouchscreen";
        private const string CountSeparator = "/";

        private const int SecondDay = 2;
        private const int ThirdDay = 3;

        // 친구의 친밀도 (하트 하나).
        private const int Bond = 6;
        private const int OneHeart = 1;

        // 장부의 빈 값과, 야생의 것을 한 번 먹인 진행.
        private const int NoBond = 0;
        private const int OneFeed = 1;

        // 처음 집.
        private const int BaseLevel = 0;

        // 함께 닿는 두 손가락의 터치 id. 서로 달라야 한다.
        private const int FirstFingerId = 1;
        private const int SecondFingerId = 2;

        // 고른 뒤에 둘째 손가락이 도로 떼어 놓지 않는지 보려고 넘기는 프레임의 수.
        private const int SettleFrames = 3;

        // "일어나지 않는다"를 볼 때 기다리는 실제 시간 (초). 배속 1 에서도 고양이가 한 칸 넘게 걷는 시간이다.
        private const float NothingHappensSeconds = 0.3f;

        // Village: 야생 참새의 칸과 그 이웃.
        private readonly Vector2Int _sparrowCell = new Vector2Int(29, 15);
        private readonly Vector2Int _besideSparrow = new Vector2Int(28, 15);

        // 집: 후보의 첫 셋과 넷째, 첫 후보에 닿는 칸, 넷째 후보의 동쪽.
        private readonly Vector2Int _firstSpot = new Vector2Int(7, 1);
        private readonly Vector2Int _secondSpot = new Vector2Int(6, 1);
        private readonly Vector2Int _thirdSpot = new Vector2Int(7, 2);
        private readonly Vector2Int _fourthSpot = new Vector2Int(1, 1);
        private readonly Vector2Int _besideFirstSpot = new Vector2Int(6, 2);
        private readonly Vector2Int _eastOfFourthSpot = new Vector2Int(2, 1);

        // Farm: 풀밭과 그 서쪽.
        private readonly Vector2Int _farmCat = new Vector2Int(6, 8);
        private readonly Vector2Int _farmWest = new Vector2Int(5, 8);

        private Touchscreen _touchscreen;
        private InputSettings.BackgroundBehavior _previousBackgroundBehavior;
        private InputSettings.EditorInputBehaviorInPlayMode _previousEditorBehavior;

        [SetUp]
        public void SetUp()
        {
            // 배치 모드에는 포커스를 가진 게임 창이 없다. 포커스와 무관하게 입력이 게임에 전달되게 한다.
            InputSettings settings = InputSystem.settings;
            _previousBackgroundBehavior = settings.backgroundBehavior;
            _previousEditorBehavior = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;

            _touchscreen = InputSystem.AddDevice<Touchscreen>(TouchscreenDeviceName);
        }

        [TearDown]
        public void TearDown()
        {
            if (_touchscreen != null)
            {
                InputSystem.RemoveDevice(_touchscreen);
                _touchscreen = null;
            }

            InputSettings settings = InputSystem.settings;
            settings.backgroundBehavior = _previousBackgroundBehavior;
            settings.editorInputBehaviorInPlayMode = _previousEditorBehavior;
        }

        [UnityTest]
        public IEnumerator Touch_WildPetWithFood_Feeds()
        {
            yield return LoadBesideWildSparrow();

            // M10d S4b (C): 야생 참새를 보고, 화면의 동작 버튼을 손가락으로 누른다 (시스템마다 하나, 끝에서 끝까지).
            Assert.IsTrue(FaceCell(_sparrowCell), "참새가 동작 버튼의 대상이 되는 자리가 없다");
            Assert.AreEqual(_besideSparrow, PlayerCell, "참새 옆의 칸에 서야 한다");
            yield return TouchActionButton();
            yield return PlayModeTestHelpers.WaitUntil(
                () => Pets.GetTameCount(PlayModeTestHelpers.SparrowPetId) == OneFeed
                    && Bag.CountOf(PlayModeTestHelpers.CloverItemId) == 1,
                "화면의 동작 버튼을 손가락으로 눌러 야생 참새가 먹이를 하나 받음");

            AssertPetLedger(PlayModeTestHelpers.SparrowPetId, OneFeed, false, NoBond, SecondDay);
            AssertNotice(PetLikedPrefix + CountText(OneFeed, PlayModeTestHelpers.PetTameFeeds));
            Assert.IsFalse(Mover.IsMoving, "닿는 칸을 터치했는데 고양이가 걷는다");
            Assert.AreEqual(_besideSparrow, PlayerCell, "닿는 칸의 먹이는 걷지 않고 그 자리에서 준다");
        }

        // S5 에서 지움: 월드 칸을 손가락으로 누르는 길이다 (두 손가락이 같은 프레임에 누름). 동작 버튼은 하나다. 대신하는 시험: 같은 파일의 Touch_WildPetWithFood_Feeds, PetChooseTests. (M10d 분류표 C).
        [UnityTest]
        public IEnumerator Touch_HomeFriend_BecomesTheCompanion()
        {
            yield return LoadPets(
                false, PlayModeTestHelpers.HomeRegionId, _besideFirstSpot, ThirdDay, null, SparrowFriendJson(null));
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
            Assert.IsFalse(Pets.IsFollowing, "전제: 아무도 따라오지 않는다");

            yield return PlayModeTestHelpers.TouchAt(
                _touchscreen, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _firstSpot));
            yield return PlayModeTestHelpers.WaitUntil(
                () => Pets.CompanionId == PlayModeTestHelpers.SparrowPetId, "터치한 집의 친구가 동반이 됨");

            Assert.IsTrue(Pets.IsFollowing, "고른 것이 따라오지 않는다");
            AssertNotice(PetFollowsText);
            Assert.AreEqual(_besideFirstSpot, PlayerCell, "닿는 칸을 터치했는데 고양이가 걸었다");
            AssertPetLedger(PlayModeTestHelpers.SparrowPetId, PlayModeTestHelpers.PetTameFeeds, true, Bond, SecondDay);
        }

        // S5 에서 지움: 월드 칸을 손가락으로 누르는 길이다 (두 손가락이 같은 프레임에 누름). 동작 버튼은 하나다. 대신하는 시험: 같은 파일의 Touch_WildPetWithFood_Feeds, PetChooseTests. (M10d 분류표 C).
        [UnityTest]
        public IEnumerator Touch_CompanionOutside_ShowsHearts()
        {
            yield return LoadPets(
                false,
                PlayModeTestHelpers.FarmRegionId,
                _farmCat,
                ThirdDay,
                null,
                SparrowFriendJson(PlayModeTestHelpers.SparrowPetId));
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _farmWest);
            Assert.IsTrue(Pets.IsFollowing, "전제: Sparrow 가 따라온다");
            string expected = PetHeartsPrefix + CountText(OneHeart, PlayModeTestHelpers.PetMaxHearts);

            yield return PlayModeTestHelpers.TouchAt(
                _touchscreen, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _farmWest));
            yield return PlayModeTestHelpers.WaitUntil(
                () => Notice.IsVisible && Notice.Text == expected, "터치한 동반의 하트의 안내가 뜸");

            // 같은 터치가 이동으로 새면 고양이가 동반의 칸으로 걷는다.
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.IsFalse(Mover.IsMoving, "동반의 칸을 터치했는데 고양이가 걷는다");
            Assert.AreEqual(_farmCat, PlayerCell, "동반의 칸을 터치했는데 고양이가 걸었다");
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "집 밖의 터치가 동반을 떼어 놓았다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _farmWest);
            AssertPetLedger(PlayModeTestHelpers.SparrowPetId, PlayModeTestHelpers.PetTameFeeds, true, Bond, SecondDay);
        }

        // S5 에서 지움: 월드 칸을 손가락으로 누르는 길이다 (두 손가락이 같은 프레임에 누름). 동작 버튼은 하나다. 대신하는 시험: 같은 파일의 Touch_WildPetWithFood_Feeds, PetChooseTests. (M10d 분류표 C).
        [UnityTest]
        public IEnumerator Touch_TwoFingersOnThePetSameFrame_FeedsOnce()
        {
            yield return LoadBesideWildSparrow();
            Vector2 point = PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _sparrowCell);

            // 두 손가락이 같은 프레임에 참새의 칸에 닿는다. 한 프레임의 탭은 닿은 순서대로 전부 처리된다.
            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Began, point);
            PlayModeTestHelpers.QueueTouch(_touchscreen, SecondFingerId, TouchPhase.Began, point);
            yield return PlayModeTestHelpers.WaitUntil(
                () => Pets.GetTameCount(PlayModeTestHelpers.SparrowPetId) == OneFeed
                    && Notice.IsVisible
                    && Notice.Text == PetAlreadyFedText,
                "첫 손가락이 먹이고 둘째 손가락은 오늘 이미 먹였다는 안내를 받음");

            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Ended, point);
            PlayModeTestHelpers.QueueTouch(_touchscreen, SecondFingerId, TouchPhase.Ended, point);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            // 먹이는 하루 한 번이다: 하나만 줄고 진행도 하나다.
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "두 손가락에 먹이가 둘 줄었다");
            AssertPetLedger(PlayModeTestHelpers.SparrowPetId, OneFeed, false, NoBond, SecondDay);
            Assert.AreEqual(_besideSparrow, PlayerCell, "닿는 칸을 터치했는데 고양이가 걸었다");
        }

        // S5 에서 지움: 월드 칸을 손가락으로 누르는 길이다 (두 손가락이 같은 프레임에 누름). 동작 버튼은 하나다. 대신하는 시험: 같은 파일의 Touch_WildPetWithFood_Feeds, PetChooseTests. (M10d 분류표 C).
        [UnityTest]
        public IEnumerator Touch_TwoFingersOnAHomeFriendWestOfTheCat_StillFollows()
        {
            // 후보의 첫 셋에 깔개가 있어 Sparrow 는 넷째 후보에 앉는다. 그 칸은 고양이의 서쪽 이웃이라 다시 놓일 자리와 같다.
            string decor = PlayModeTestHelpers.DecorJson(
                BaseLevel, RugAt(_firstSpot), RugAt(_secondSpot), RugAt(_thirdSpot));
            yield return LoadPets(
                false,
                PlayModeTestHelpers.HomeRegionId,
                _eastOfFourthSpot,
                ThirdDay,
                null,
                SparrowFriendJson(null),
                PlayModeTestHelpers.DecorSectionId,
                decor);
            Assert.AreEqual(_eastOfFourthSpot, PlayerCell, "전제: 고양이가 넷째 후보의 동쪽에 있다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _fourthSpot);
            Assert.IsFalse(Pets.IsFollowing, "전제: 아무도 따라오지 않는다");
            Vector2 point = PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _fourthSpot);

            // 두 손가락이 같은 프레임에 그 친구의 칸에 닿는다.
            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Began, point);
            PlayModeTestHelpers.QueueTouch(_touchscreen, SecondFingerId, TouchPhase.Began, point);
            yield return PlayModeTestHelpers.WaitUntil(
                () => Pets.CompanionId == PlayModeTestHelpers.SparrowPetId, "터치한 집의 친구가 동반이 됨");

            for (int i = 0; i < SettleFrames; i++)
            {
                yield return null;
            }

            // 다시 놓인 자리가 방금 그 칸이어도 둘째 손가락이 도로 떼어 놓지 않는다 (같은 프레임의 둘째 고르기는 받지 않는다).
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "둘째 손가락이 동반을 도로 떼어 놓았다");
            Assert.IsTrue(Pets.IsFollowing, "두 손가락으로 골랐는데 따라오지 않는다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _fourthSpot);
            AssertNotice(PetFollowsText);
            Assert.AreEqual(_eastOfFourthSpot, PlayerCell, "닿는 칸을 터치했는데 고양이가 걸었다");

            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Ended, point);
            PlayModeTestHelpers.QueueTouch(_touchscreen, SecondFingerId, TouchPhase.Ended, point);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            // 떼는 것은 탭이 아니다.
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "손가락을 뗀 것이 동반을 떼어 놓았다");
            Assert.IsTrue(Pets.IsFollowing, "손가락을 뗀 뒤에 따라오지 않는다");
        }

        // S5 에서 지움: 월드 칸을 손가락으로 누르는 길이다 (두 손가락이 같은 프레임에 누름). 동작 버튼은 하나다. 대신하는 시험: 같은 파일의 Touch_WildPetWithFood_Feeds, PetChooseTests. (M10d 분류표 C).
        [UnityTest]
        public IEnumerator Touch_TwoFingersWithTheLastFood_FeedsAndDoesNotChoose()
        {
            // 먹이가 하나뿐이다. 첫 손가락이 주고 나면 고른 칸이 비어, 둘째 손가락은 먹이 없는 탭이 된다.
            string bag = PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CloverItemId, 1));
            yield return LoadPets(
                false, PlayModeTestHelpers.HomeRegionId, _besideFirstSpot, ThirdDay, bag, SparrowFriendJson(null));
            Assert.AreEqual(_besideFirstSpot, PlayerCell, "전제: 고양이가 첫 후보에 닿는 칸에 있다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
            Assert.IsFalse(Pets.IsFollowing, "전제: 아무도 따라오지 않는다");
            SelectItem(PlayModeTestHelpers.CloverItemId);
            Vector2 point = PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _firstSpot);

            // 두 손가락이 같은 프레임에 그 친구의 칸에 닿는다.
            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Began, point);
            PlayModeTestHelpers.QueueTouch(_touchscreen, SecondFingerId, TouchPhase.Began, point);
            yield return PlayModeTestHelpers.WaitUntil(
                () => Pets.GetLastFedDay(PlayModeTestHelpers.SparrowPetId) == ThirdDay, "첫 손가락이 마지막 먹이를 줌");

            for (int i = 0; i < SettleFrames; i++)
            {
                yield return null;
            }

            // 둘째 손가락이 고르기로 넘어가지 않는다: 동반이 생기지 않고, 먹였다는 안내가 덮이지 않는다.
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "마지막 먹이가 줄지 않았다");
            Assert.AreEqual(string.Empty, Pets.CompanionId, "먹이만 줬는데 둘째 손가락이 동반으로 골랐다");
            Assert.IsFalse(Pets.IsFollowing, "먹이만 줬는데 따라온다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
            AssertNotice(
                PetFedPrefix
                + CountText(Pets.GetHearts(PlayModeTestHelpers.SparrowPetId), PlayModeTestHelpers.PetMaxHearts));
            Assert.AreEqual(_besideFirstSpot, PlayerCell, "닿는 칸을 터치했는데 고양이가 걸었다");

            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Ended, point);
            PlayModeTestHelpers.QueueTouch(_touchscreen, SecondFingerId, TouchPhase.Ended, point);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            // 떼는 것은 탭이 아니다.
            Assert.AreEqual(string.Empty, Pets.CompanionId, "손가락을 뗀 것이 동반으로 골랐다");
            Assert.IsFalse(Pets.IsFollowing, "손가락을 뗀 뒤에 따라온다");
        }

        // Village 의 참새의 이웃 칸에서 날 2 (참새가 오는 날) 에 시작하고 Clover 둘을 고른다. "pets" 섹션은 없다.
        private IEnumerator LoadBesideWildSparrow()
        {
            string bag = PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CloverItemId, 2));
            yield return LoadPets(
                false, PlayModeTestHelpers.VillageRegionId, _besideSparrow, PlayModeTestHelpers.SparrowVisitDay, bag, null);
            Assert.AreEqual(_besideSparrow, PlayerCell, "전제: 고양이가 참새의 이웃 칸에 있다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _sparrowCell);
            SelectItem(PlayModeTestHelpers.CloverItemId);
        }

        // 친구 Sparrow 하나 (친밀도 6, 어제 먹였다). companionId 가 null 이면 동반이 없다.
        private static string SparrowFriendJson(string companionId)
        {
            return PlayModeTestHelpers.PetsJson(
                companionId, PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, Bond, SecondDay));
        }

        private static string RugAt(Vector2Int cell)
        {
            return PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.RugItemId, cell.x, cell.y);
        }

        private static string CountText(int value, int max)
        {
            return value.ToString(CultureInfo.InvariantCulture) + CountSeparator + max.ToString(CultureInfo.InvariantCulture);
        }

        // 안내가 그 글자로 떠 있다.
        private void AssertNotice(string expected)
        {
            Assert.IsTrue(Notice.IsVisible, "안내가 떠 있지 않다. 기대: " + expected);
            Assert.AreEqual(expected, Notice.Text, "안내의 글자");
        }
    }
}
