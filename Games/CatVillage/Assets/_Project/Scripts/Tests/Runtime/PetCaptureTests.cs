using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 먹이를 한 번 받은 야생의 참새, 친구 셋이 앉은 집 (하나는 오늘 먹었고 하나는 시무룩하다), 밭에서 고양이 뒤를 따르는 동반,
    /// 집에서 좋아하는 것을 받은 동반과 하트의 안내를 PNG 로 남긴다.
    /// 사람이 색과 배치를 눈으로 확인할 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class PetCaptureTests : SceneTestBase
    {
        private const int FirstDay = 1;
        private const int SecondDay = 2;
        private const int ThirdDay = 3;

        // 장부의 빈 값과 먹이 한 번의 진행.
        private const int NoBond = 0;
        private const int OneFeed = 1;

        // 야생의 참새에게 들고 가는 Clover 의 수와 하나를 준 뒤의 수.
        private const int CloverCount = 3;
        private const int CloverCountAfterFeed = 2;
        private const string OneOfThreeText = "1/3";

        // 동반의 친밀도 (하트 하나)와, 좋아하는 것을 하나 준 뒤의 친밀도 (하트 둘).
        private const int Bond = 6;
        private const int BondAfterFavorite = 8;
        private const int BerryCount = 1;
        private const string TwoHeartsText = "2/5";

        // 처음 집과 거기 놓는 가구의 수 (가게의 넷).
        private const int BaseLevel = 0;
        private const int HomePieceCount = 4;

        // 걸어서 닿았을 때의 자리의 허용 오차 (칸).
        private const float ArrivedTolerance = 0.01f;

        private const string WildFileName = "m9b-wild.png";
        private const string HomeFileName = "m9b-home.png";
        private const string FollowFileName = "m9b-follow.png";
        private const string NoticeFileName = "m9b-notice.png";

        // Village 의 참새의 칸과 그 서쪽 이웃. Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _sparrowCell = new Vector2Int(29, 15);
        private readonly Vector2Int _besideSparrow = new Vector2Int(28, 15);

        // 빈 집에서 친구 셋이 앉는 칸 (후보의 첫 셋, 번호 순서)과 그 옆의 고양이의 칸.
        private readonly Vector2Int _firstSpot = new Vector2Int(7, 1);
        private readonly Vector2Int _secondSpot = new Vector2Int(6, 1);
        private readonly Vector2Int _thirdSpot = new Vector2Int(7, 2);
        private readonly Vector2Int _besideFriends = new Vector2Int(5, 2);

        // 집에 놓는 가구 넷의 칸. 친구가 앉는 칸과 고양이의 칸을 피한다.
        private readonly Vector2Int _chairCell = new Vector2Int(2, 2);
        private readonly Vector2Int _tableCell = new Vector2Int(3, 3);
        private readonly Vector2Int _rugCell = new Vector2Int(4, 3);
        private readonly Vector2Int _plantPotCell = new Vector2Int(6, 4);

        // Farm 의 큰길 한 줄 (y = 8): 고양이가 서는 칸, 걸어가는 칸, 동반이 뒤따라 서는 칸.
        private readonly Vector2Int _farmCat = new Vector2Int(6, 8);
        private readonly Vector2Int _farmWalkEnd = new Vector2Int(9, 8);
        private readonly Vector2Int _farmBehindWalkEnd = new Vector2Int(8, 8);

        // 집의 가운데와, 불러왔을 때 동반이 놓이는 그 서쪽 칸.
        private readonly Vector2Int _homeCenter = new Vector2Int(4, 3);
        private readonly Vector2Int _homeCenterWest = new Vector2Int(3, 3);

        [UnityTest]
        public IEnumerator Capture_Village_WildSparrowBeingFed()
        {
            string directory = RequireCaptureDirectory();

            yield return LoadPets(
                true,
                PlayModeTestHelpers.VillageRegionId,
                _besideSparrow,
                PlayModeTestHelpers.SparrowVisitDay,
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CloverItemId, CloverCount)),
                null);
            Assert.AreEqual(PlayModeTestHelpers.VillageRegionId, World.CurrentRegion.Id, "전제: Village 에서 시작한다");
            Assert.AreEqual(PlayModeTestHelpers.SparrowVisitDay, Cycle.Day, "전제: 참새가 오는 날이다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _sparrowCell);
            SelectItem(PlayModeTestHelpers.CloverItemId);

            // 안내는 실제 시간으로 사라지므로 뜬 직후에 찍는다.
            // 씬을 불러오느라 길어진 프레임이 안내의 남은 시간을 한 번에 깎지 않게, 그 프레임을 먼저 흘려보낸 뒤에 누른다.
            yield return null;
            Assert.IsTrue(TapCell(_sparrowCell), "참새의 칸의 탭이 거절됐다");
            yield return null;

            // 하트가 뜬 참새와 그 옆의 고양이, 진행의 안내가 한 장에 함께 보여야 눈으로 볼 수 있다.
            Assert.AreEqual(
                CloverCountAfterFeed, Bag.CountOf(PlayModeTestHelpers.CloverItemId), "찍을 장면에서 먹이가 하나 줄지 않았다");
            AssertPetLedger(
                PlayModeTestHelpers.SparrowPetId, OneFeed, false, NoBond, PlayModeTestHelpers.SparrowVisitDay);
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _sparrowCell);
            Assert.AreSame(
                PetData.FedBadge, PetOf(PlayModeTestHelpers.SparrowPetId).BadgeSprite, "찍을 참새의 표시가 하트가 아니다");
            Assert.AreEqual(_besideSparrow, PlayerCell, "찍을 장면에서 고양이가 참새 옆에 있지 않다");
            AssertNotice(PetLikedPrefix + OneOfThreeText);

            SaveShot(directory, WildFileName, true);
        }

        [UnityTest]
        public IEnumerator Capture_Home_ThreeFriendsOneFedOneSulky()
        {
            string directory = RequireCaptureDirectory();

            // 날 3. Sparrow 는 오늘 먹였고, Squirrel 은 어제 먹였고, Otter 는 그저께 먹여 시무룩하다. 동반은 없다.
            string pets = PlayModeTestHelpers.PetsJson(
                null,
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, Bond, ThirdDay),
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SquirrelPetId, Bond, SecondDay),
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.OtterPetId, Bond, FirstDay));
            yield return LoadPets(
                true,
                PlayModeTestHelpers.HomeRegionId,
                _besideFriends,
                ThirdDay,
                null,
                pets,
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(
                    BaseLevel,
                    Piece(PlayModeTestHelpers.ChairItemId, _chairCell),
                    Piece(PlayModeTestHelpers.TableItemId, _tableCell),
                    Piece(PlayModeTestHelpers.RugItemId, _rugCell),
                    Piece(PlayModeTestHelpers.PlantPotItemId, _plantPotCell)));

            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "전제: 집에 있다");
            Assert.AreEqual(ThirdDay, Cycle.Day, "전제: 심은 날짜");
            Assert.AreEqual(BaseLevel, Decor.HomeLevel, "전제: 처음 집이다");
            Assert.AreEqual(HomePieceCount, Decor.PieceCount, "찍을 집의 조각이 넷이 아니다");
            AssertPiece(_chairCell, PlayModeTestHelpers.ChairItemId);
            AssertPiece(_tableCell, PlayModeTestHelpers.TableItemId);
            AssertPiece(_rugCell, PlayModeTestHelpers.RugItemId);
            AssertPiece(_plantPotCell, PlayModeTestHelpers.PlantPotItemId);

            // 친구 셋이 번호 순서로 앉고, 표시가 하트·없음·물방울로 서로 달라야 눈으로 볼 수 있다.
            Assert.AreEqual(string.Empty, Pets.CompanionId, "전제: 함께 다니는 것이 없다");
            Assert.IsFalse(Pets.IsFollowing, "찍을 집에서 따라다니는 것이 놓여 있다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _firstSpot);
            AssertPetAt(PlayModeTestHelpers.SquirrelPetId, _secondSpot);
            AssertPetAt(PlayModeTestHelpers.OtterPetId, _thirdSpot);
            Assert.IsFalse(Pets.IsSulky(PlayModeTestHelpers.SparrowPetId), "오늘 먹인 친구가 시무룩하다");
            Assert.IsFalse(Pets.IsSulky(PlayModeTestHelpers.SquirrelPetId), "어제 먹인 친구가 시무룩하다");
            Assert.IsTrue(Pets.IsSulky(PlayModeTestHelpers.OtterPetId), "그저께 먹인 친구가 시무룩하지 않다");
            Assert.AreSame(
                PetData.FedBadge, PetOf(PlayModeTestHelpers.SparrowPetId).BadgeSprite, "오늘 먹인 친구의 표시가 하트가 아니다");
            Assert.IsNull(PetOf(PlayModeTestHelpers.SquirrelPetId).BadgeSprite, "어제 먹인 친구에 표시가 떠 있다");
            Assert.AreSame(
                PetData.SulkBadge, PetOf(PlayModeTestHelpers.OtterPetId).BadgeSprite, "시무룩한 친구의 표시가 물방울이 아니다");
            Assert.AreEqual(_besideFriends, PlayerCell, "찍을 집에서 고양이가 친구들 옆에 있지 않다");
            Assert.IsFalse(FurnitureWindow.IsOpen, "전제: 가구 창이 닫혀 있다");
            yield return null;
            SaveShot(directory, HomeFileName, true);
        }

        [UnityTest]
        public IEnumerator Capture_Farm_CompanionBehindTheCat()
        {
            string directory = RequireCaptureDirectory();

            // 걸어가서 일어나는 일이라 시간을 흘린다. 동반 Sparrow 는 어제 먹였다.
            yield return LoadPets(
                false, PlayModeTestHelpers.FarmRegionId, _farmCat, ThirdDay, null, CompanionSparrowJson());
            Assert.AreEqual(PlayModeTestHelpers.FarmRegionId, World.CurrentRegion.Id, "전제: Farm 에서 시작한다");
            Assert.AreEqual(_farmCat, PlayerCell, "전제: 심은 칸에 서 있다");
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "전제: 동반은 Sparrow 다");
            Assert.IsTrue(Pets.IsFollowing, "전제: 동반이 따라다닌다");

            // 동쪽으로 곧게 걷는다. 긴 프레임이 걸음을 다시 놓기로 읽어도 서쪽 이웃이 곧 방금 떠난 칸이다.
            Assert.IsTrue(TapCell(_farmWalkEnd), "걸을 칸의 탭이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(
                () => !Mover.IsMoving && PlayerCell == _farmWalkEnd && IsCompanionSettledAt(_farmBehindWalkEnd),
                "고양이가 걸음을 끝내고 동반이 바로 뒤의 칸에 닿아 섬");

            // 고양이와 그 한 칸 뒤의 동반이 한 장에 함께 보여야 눈으로 볼 수 있다.
            Assert.AreEqual(_farmWalkEnd, PlayerCell, "찍을 장면에서 고양이가 걸음의 끝에 있지 않다");
            Assert.IsTrue(Pets.IsFollowing, "찍을 장면에서 따라다니는 것이 놓여 있지 않다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _farmBehindWalkEnd);

            SaveShot(directory, FollowFileName, true);
        }

        [UnityTest]
        public IEnumerator Capture_Home_FeedingNoticeWithHearts()
        {
            string directory = RequireCaptureDirectory();

            // 집의 가운데. 동반 Sparrow (친밀도 6, 어제 먹였다)는 고양이의 서쪽에 놓인다. Berry 는 참새가 좋아하는 것이다.
            yield return LoadPets(
                true,
                PlayModeTestHelpers.HomeRegionId,
                _homeCenter,
                ThirdDay,
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.BerryItemId, BerryCount)),
                CompanionSparrowJson());
            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "전제: 집에 있다");
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "전제: 동반은 Sparrow 다");
            Assert.IsTrue(Pets.IsFollowing, "전제: 동반이 따라다닌다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _homeCenterWest);
            SelectItem(PlayModeTestHelpers.BerryItemId);

            // 안내는 실제 시간으로 사라지므로 뜬 직후에 찍는다.
            // 씬을 불러오느라 길어진 프레임이 안내의 남은 시간을 한 번에 깎지 않게, 그 프레임을 먼저 흘려보낸 뒤에 누른다.
            yield return null;
            Assert.IsTrue(TapCell(_homeCenterWest), "동반의 칸의 탭이 거절됐다");
            yield return null;

            // 하트가 뜬 동반과 하트의 수가 든 안내가 한 장에 함께 보여야 눈으로 볼 수 있다.
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.BerryItemId), "찍을 장면에서 좋아하는 것이 줄지 않았다");
            AssertPetLedger(
                PlayModeTestHelpers.SparrowPetId, PlayModeTestHelpers.PetTameFeeds, true, BondAfterFavorite, ThirdDay);
            Assert.AreEqual(PlayModeTestHelpers.SparrowPetId, Pets.CompanionId, "먹였더니 동반이 바뀌었다");
            Assert.IsTrue(Pets.IsFollowing, "찍을 장면에서 따라다니는 것이 놓여 있지 않다");
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, _homeCenterWest);
            Assert.AreSame(
                PetData.FedBadge, PetOf(PlayModeTestHelpers.SparrowPetId).BadgeSprite, "찍을 동반의 표시가 하트가 아니다");
            Assert.AreEqual(_homeCenter, PlayerCell, "찍을 장면에서 고양이가 집의 가운데에 있지 않다");
            AssertNotice(PetFedPrefix + TwoHeartsText);

            SaveShot(directory, NoticeFileName, true);
        }

        // 캡처 폴더. 환경 변수가 없으면 이 테스트를 건너뛴다.
        private static string RequireCaptureDirectory()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);
            return directory;
        }

        // 기본 크기로 찍는다. includeUi 면 UI 를 포함한다.
        private static void SaveShot(string directory, string fileName, bool includeUi)
        {
            string path = Path.Combine(directory, fileName);
            PlayModeTestHelpers.Capture(path, includeUi);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);
        }

        private static string Piece(string itemId, Vector2Int cell)
        {
            return PlayModeTestHelpers.PieceJson(itemId, cell.x, cell.y);
        }

        // 날 3 의 저장: 동반 Sparrow (친밀도 6, 어제 먹였다).
        private static string CompanionSparrowJson()
        {
            return PlayModeTestHelpers.PetsJson(
                PlayModeTestHelpers.SparrowPetId,
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, Bond, SecondDay));
        }

        private Pet PetOf(string petId)
        {
            return PetObject(Pets.IndexOf(petId));
        }

        // 안내가 그 글자로 떠 있다.
        private void AssertNotice(string expected)
        {
            Assert.IsTrue(Notice.IsVisible, "안내를 찍기 전에 사라졌거나 뜨지 않았다. 기대: " + expected);
            Assert.AreEqual(expected, Notice.Text, "안내의 글자");
        }

        // 동반(Sparrow)이 따라다니는 채로 그 칸의 중심에 닿아 섰으면 true. 기다림의 조건으로 쓴다.
        private bool IsCompanionSettledAt(Vector2Int cell)
        {
            if (!Pets.IsFollowing
                || !Pets.TryGetCell(PlayModeTestHelpers.SparrowPetId, out Vector2Int found)
                || found != cell)
            {
                return false;
            }

            Vector3 expected = World.CurrentRegion.CellToWorld(cell);
            Vector3 actual = PetOf(PlayModeTestHelpers.SparrowPetId).transform.position;
            return Mathf.Abs(expected.x - actual.x) <= ArrivedTolerance
                && Mathf.Abs(expected.y - actual.y) <= ArrivedTolerance;
        }
    }
}
