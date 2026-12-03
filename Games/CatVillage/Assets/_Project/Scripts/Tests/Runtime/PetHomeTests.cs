using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 집에 있는 친구의 자리를 Game 씬에서 확인한다: 정해진 후보 칸 가운데 빈 첫 칸에 번호 순서로 앉고, 집 밖에서는 꺼져 있고,
    /// 조각이 놓인 칸(밟는 가구여도)을 피하고, 앉은 칸에 가구가 놓이면 다음 Advance 에서 그 친구만 다른 빈 칸으로 옮긴다.
    /// 길을 막지 않고 탭으로 찾아지는 대상이 아니다. 프레임마다의 자리 확인은 할당이 없다.
    /// 저장: 날 3, 친구 셋 (각 친밀도 4, 어제 먹였다), 동반은 빈 글자.
    /// </summary>
    public sealed class PetHomeTests : SceneTestBase
    {
        private const string FromFarmSpawnId = "FromFarm";
        private const string FromVillageSpawnId = "FromVillage";
        private const string DecorSectionId = "decor";
        private const string HomeLargePrefabName = "P_Region_HomeLarge";

        private const int SecondDay = 2;
        private const int ThirdDay = 3;

        // 집의 단계: 처음 집과 넓힌 집.
        private const int BaseLevel = 0;
        private const int ExpandedLevel = 1;

        // 처음 집의 걸을 수 있는 칸의 수 (바닥 34 + 문).
        private const int HomeWalkableCellCount = 35;

        // 재는 호출 한 번이 흘리는 시간 (초).
        private const float MeasuredFrameSeconds = 0.016f;

        // 빈 집에서 친구 셋이 앉는 칸 (후보의 첫 셋)과 넷째 후보.
        private readonly Vector2Int _firstSpot = new Vector2Int(7, 1);
        private readonly Vector2Int _secondSpot = new Vector2Int(6, 1);
        private readonly Vector2Int _thirdSpot = new Vector2Int(7, 2);
        private readonly Vector2Int _fourthSpot = new Vector2Int(1, 1);

        // 후보 열둘이 전부 찼을 때 격자의 순서로 고르는 첫 세 칸 (비워 두는 칸과 조각을 건너뛴다).
        private readonly Vector2Int _firstFallback = new Vector2Int(3, 1);
        private readonly Vector2Int _secondFallback = new Vector2Int(5, 1);
        private readonly Vector2Int _thirdFallback = new Vector2Int(3, 2);

        // 집의 가운데, 첫 후보에 닿는 칸, 문 앞과 문. Farm 의 집 문. Village 의 스폰 Start.
        private readonly Vector2Int _center = new Vector2Int(4, 3);
        private readonly Vector2Int _besideFirstSpot = new Vector2Int(6, 2);
        private readonly Vector2Int _aboveEntry = new Vector2Int(4, 2);
        private readonly Vector2Int _door = new Vector2Int(4, 0);
        private readonly Vector2Int _farmDoor = new Vector2Int(16, 2);
        private readonly Vector2Int _villageStart = new Vector2Int(5, 3);

        [UnityTest]
        public IEnumerator Home_ThreeFriends_SitOnTheFirstThreeSpots()
        {
            yield return LoadThreeFriends(true, _center, null, null);

            AssertEmptyHomeSeats();
        }

        [UnityTest]
        public IEnumerator Home_OutsideHome_FriendsAreHidden()
        {
            yield return LoadPets(
                true, PlayModeTestHelpers.VillageRegionId, _villageStart, ThirdDay, null, ThreeFriendsJson());

            AssertAllHidden("Village");

            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.HomeRegionId, FromFarmSpawnId), "집으로 옮기지 못했다");
            AssertEmptyHomeSeats();

            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.FarmRegionId, FromVillageSpawnId), "Farm 으로 옮기지 못했다");
            AssertAllHidden("Farm");
        }

        [UnityTest]
        public IEnumerator Home_OutTheDoorAndBackIn_ShowsThemOnTheSameSpots()
        {
            yield return LoadThreeFriends(false, _aboveEntry, null, null);
            Time.timeScale = FastTimeScale;
            AssertEmptyHomeSeats();

            // 문으로 걸어 나간다. RegionEntered 는 전환 도중에 온다.
            Assert.IsTrue(TapCell(_door), "문의 탭이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(
                () => World.CurrentRegion.Id == PlayModeTestHelpers.FarmRegionId && !World.IsTransitioning,
                "문으로 걸어 나가 Farm 에 섬");
            AssertAllHidden("Farm");

            // 집의 문으로 걸어 들어온다.
            Assert.IsTrue(TapCell(_farmDoor), "집 문의 탭이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(
                () => World.CurrentRegion.Id == PlayModeTestHelpers.HomeRegionId && !World.IsTransitioning,
                "집으로 걸어 들어와 전환이 끝남");
            AssertEmptyHomeSeats();
        }

        [UnityTest]
        public IEnumerator Home_BlockingPieceOnTheFirstSpot_SkipsIt()
        {
            yield return LoadThreeFriends(
                true, _center, null, DecorWith(BaseLevel, PlayModeTestHelpers.ChairItemId, _firstSpot));
            AssertPiece(_firstSpot, PlayModeTestHelpers.ChairItemId);

            AssertSeats(_secondSpot, _thirdSpot, _fourthSpot);
        }

        [UnityTest]
        public IEnumerator Home_WalkablePieceOnTheFirstSpot_AlsoSkipsIt()
        {
            yield return LoadThreeFriends(
                true, _center, null, DecorWith(BaseLevel, PlayModeTestHelpers.RugItemId, _firstSpot));
            AssertPiece(_firstSpot, PlayModeTestHelpers.RugItemId);
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(_firstSpot), "전제: 깔개의 칸은 걸을 수 있다");

            // 조각 위에는 앉지 않는다. 그래서 그 칸의 탭은 꾸미기(거두기)의 것으로 남는다.
            AssertSeats(_secondSpot, _thirdSpot, _fourthSpot);
            Assert.IsTrue(Decor.CanUseAt(_firstSpot), "깔개를 거둘 수 없다");
            Assert.IsFalse(Pets.CanUseAt(_firstSpot), "아무도 없는 깔개의 칸에 애완동물의 탭이 있다");
        }

        [UnityTest]
        public IEnumerator Home_PlacingFurnitureOnAPetCell_MovesOnlyThatPet()
        {
            yield return LoadThreeFriends(true, _besideFirstSpot, FurnitureBag(PlayModeTestHelpers.ChairItemId), null);
            AssertEmptyHomeSeats();
            SelectItem(PlayModeTestHelpers.ChairItemId);

            // 꾸미기가 애완동물보다 먼저다: 가구를 든 채 친구의 칸을 누르면 가구가 놓인다.
            Assert.IsTrue(TapCell(_firstSpot), "친구가 앉은 칸의 탭이 거절됐다");
            AssertPiece(_firstSpot, PlayModeTestHelpers.ChairItemId);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "놓은 가구가 줄지 않았다");

            Pets.Advance(0f);

            // 그 칸의 친구만 다음 빈 후보로 옮긴다.
            AssertSeats(_fourthSpot, _secondSpot, _thirdSpot);
        }

        [UnityTest]
        public IEnumerator Home_PickingTheFurnitureUpAgain_DoesNotShuffle()
        {
            yield return LoadThreeFriends(true, _besideFirstSpot, FurnitureBag(PlayModeTestHelpers.ChairItemId), null);
            SelectItem(PlayModeTestHelpers.ChairItemId);
            Assert.IsTrue(TapCell(_firstSpot), "전제: 가구를 놓는 탭");
            AssertPiece(_firstSpot, PlayModeTestHelpers.ChairItemId);
            Pets.Advance(0f);
            AssertSeats(_fourthSpot, _secondSpot, _thirdSpot);

            // 고른 것을 풀고 놓인 것을 거둔다.
            if (Bag.SelectedIndex >= 0)
            {
                TapSlot(Bag.SelectedIndex);
            }

            Assert.IsNull(Bag.SelectedItem, "전제: 고른 것이 없다");
            Assert.IsTrue(TapCell(_firstSpot), "놓인 가구의 칸의 탭이 거절됐다");
            AssertNoPiece(_firstSpot);
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "거둔 가구가 가방에 들어오지 않았다");

            Pets.Advance(0f);

            // 첫 후보가 다시 비어도 이미 앉은 것은 옮기지 않는다.
            AssertSeats(_fourthSpot, _secondSpot, _thirdSpot);
        }

        [UnityTest]
        public IEnumerator Home_ExpandedHome_UsesTheSameSpots()
        {
            yield return LoadThreeFriends(true, _center, null, PlayModeTestHelpers.DecorJson(ExpandedLevel));

            Assert.AreEqual(HomeLargePrefabName, World.CurrentRegion.name, "넓힌 집의 프리팹이 뜨지 않았다");
            Assert.AreEqual(PlayModeTestHelpers.HomeLargeWidth, World.CurrentRegion.WalkGrid.Width, "넓힌 집이 뜨지 않았다");
            AssertEmptyHomeSeats();
        }

        [UnityTest]
        public IEnumerator Home_AllSpotsCovered_FallsBackToFreeFloor()
        {
            var pieces = new string[PetData.HomeSpotCount];
            for (int i = 0; i < pieces.Length; i++)
            {
                Vector2Int spot = PetData.GetHomeSpot(i);
                pieces[i] = PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.RugItemId, spot.x, spot.y);
            }

            yield return LoadThreeFriends(true, _center, null, PlayModeTestHelpers.DecorJson(BaseLevel, pieces));
            Assert.AreEqual(pieces.Length, Decor.PieceCount, "전제: 후보 칸마다 깔개가 놓였다");

            AssertSeats(_firstFallback, _secondFallback, _thirdFallback);
        }

        [UnityTest]
        public IEnumerator Home_Pets_DoNotChangeWalkableCells()
        {
            yield return LoadThreeFriends(true, _center, null, null);
            AssertEmptyHomeSeats();
            Region home = World.CurrentRegion;
            WalkGrid grid = home.WalkGrid;

            int walkable = 0;
            for (int i = 0; i < grid.CellCount; i++)
            {
                if (grid.IsWalkable(grid.FromIndex(i)))
                {
                    walkable++;
                }
            }

            Assert.AreEqual(HomeWalkableCellCount, walkable, "친구가 앉았더니 걸을 수 있는 칸의 수가 바뀌었다");
            Vector2Int[] seats = { _firstSpot, _secondSpot, _thirdSpot };
            foreach (Vector2Int seat in seats)
            {
                Assert.IsTrue(grid.IsWalkable(seat), "친구가 앉은 칸이 막혔다");
                Assert.IsFalse(home.TryGetInteractableAt(seat, out Interactable _), "친구가 탭으로 찾아지는 대상이 됐다");
            }
        }

        [UnityTest]
        public IEnumerator Home_PlacingARugOnAPetCell_AlsoMovesThatPet()
        {
            yield return LoadThreeFriends(true, _besideFirstSpot, FurnitureBag(PlayModeTestHelpers.RugItemId), null);
            AssertEmptyHomeSeats();
            SelectItem(PlayModeTestHelpers.RugItemId);

            Assert.IsTrue(TapCell(_firstSpot), "친구가 앉은 칸의 탭이 거절됐다");
            AssertPiece(_firstSpot, PlayModeTestHelpers.RugItemId);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.RugItemId), "놓은 깔개가 줄지 않았다");
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(_firstSpot), "깔개의 칸은 걸을 수 있어야 한다");

            Pets.Advance(0f);

            // 밟는 가구여도 비킨다 (조각 위에는 앉지 않는다). 그 칸의 탭은 꾸미기의 것이다.
            AssertSeats(_fourthSpot, _secondSpot, _thirdSpot);
            Assert.IsTrue(Decor.CanUseAt(_firstSpot), "깔개를 거둘 수 없다");
            Assert.IsFalse(Pets.CanUseAt(_firstSpot), "친구가 비킨 칸에 애완동물의 탭이 남았다");
        }

        [UnityTest]
        public IEnumerator Advance_ThreeHomeFriends_DoesNotAllocate()
        {
            yield return LoadThreeFriends(true, _center, null, null);
            AssertEmptyHomeSeats();

            // 처음 불릴 때 한 번만 생기는 할당을 빼려고, 같은 델리게이트를 한 번 미리 부른 뒤에 잰다.
            TestDelegate advance = AdvanceOnce;
            advance();
            TestDelegate ask = AskFirstSpotOnce;
            ask();

            Assert.That(advance, Is.Not.AllocatingGCMemory());
            Assert.That(ask, Is.Not.AllocatingGCMemory());

            // 재는 호출이 실제로 집의 자리를 봤다: 친구 셋이 그대로 앉아 있고 그 칸에 탭이 있다.
            AssertEmptyHomeSeats();
            Assert.IsTrue(Pets.CanUseAt(_firstSpot), "친구가 앉은 칸에 탭이 없다");
        }

        private void AdvanceOnce()
        {
            Pets.Advance(MeasuredFrameSeconds);
        }

        private void AskFirstSpotOnce()
        {
            Pets.CanUseAt(_firstSpot);
        }

        // 집의 그 칸에서 날 3 10:00 에 시작한다. 친구 셋, 동반 없음. decorJson 이 null 이면 "decor" 섹션이 없다 (빈 처음 집).
        private IEnumerator LoadThreeFriends(bool isFrozen, Vector2Int catCell, string inventoryJson, string decorJson)
        {
            if (decorJson == null)
            {
                yield return LoadPets(
                    isFrozen, PlayModeTestHelpers.HomeRegionId, catCell, ThirdDay, inventoryJson, ThreeFriendsJson());
            }
            else
            {
                yield return LoadPets(
                    isFrozen,
                    PlayModeTestHelpers.HomeRegionId,
                    catCell,
                    ThirdDay,
                    inventoryJson,
                    ThreeFriendsJson(),
                    DecorSectionId,
                    decorJson);
            }

            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "전제: 집에서 시작한다");
        }

        // 친구 셋 (각 친밀도 4, 어제 먹였다), 동반 없음.
        private static string ThreeFriendsJson()
        {
            return PlayModeTestHelpers.PetsJson(
                null,
                PlayModeTestHelpers.FriendJson(
                    PlayModeTestHelpers.SparrowPetId, PlayModeTestHelpers.PetStartBond, SecondDay),
                PlayModeTestHelpers.FriendJson(
                    PlayModeTestHelpers.SquirrelPetId, PlayModeTestHelpers.PetStartBond, SecondDay),
                PlayModeTestHelpers.FriendJson(
                    PlayModeTestHelpers.OtterPetId, PlayModeTestHelpers.PetStartBond, SecondDay));
        }

        // 그 단계의 집에 조각 하나가 놓인 "decor" 섹션.
        private static string DecorWith(int homeLevel, string itemId, Vector2Int cell)
        {
            return PlayModeTestHelpers.DecorJson(homeLevel, PlayModeTestHelpers.PieceJson(itemId, cell.x, cell.y));
        }

        // 시작 가방의 칸 4 에 그 가구가 하나 든 가방.
        private static string FurnitureBag(string itemId)
        {
            return PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(itemId, 1));
        }

        // 빈 집의 자리: Sparrow, Squirrel, Otter 가 후보의 첫 셋에 앉는다.
        private void AssertEmptyHomeSeats()
        {
            AssertSeats(_firstSpot, _secondSpot, _thirdSpot);
        }

        private void AssertSeats(Vector2Int sparrow, Vector2Int squirrel, Vector2Int otter)
        {
            AssertPetAt(PlayModeTestHelpers.SparrowPetId, sparrow);
            AssertPetAt(PlayModeTestHelpers.SquirrelPetId, squirrel);
            AssertPetAt(PlayModeTestHelpers.OtterPetId, otter);
        }

        private void AssertAllHidden(string where)
        {
            Assert.AreEqual(where, World.CurrentRegion.Id, "전제: 지금 지역");
            AssertPetHidden(PlayModeTestHelpers.SparrowPetId);
            AssertPetHidden(PlayModeTestHelpers.SquirrelPetId);
            AssertPetHidden(PlayModeTestHelpers.OtterPetId);
        }
    }
}
