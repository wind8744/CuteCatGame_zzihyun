using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 집에서 가구를 놓고 거두는 탭을 Game 씬에서 확인한다: 닿는 칸은 그 자리에서, 먼 칸은 걸어가서 하고, 길을 막는 칸은 안내와 함께 거절된다.
    /// 비워 두는 칸·문·시설·집 밖의 탭은 가구를 들었어도 평소와 같다. 가구는 고른 칸의 묶음만 출하되고 선물도 씨앗 가게의 줄도 아니다.
    /// 한 테스트가 배치(모델), 그림, 길, 가방을 함께 본다. [정지] 는 걷지 않고 그 호출 안에서 끝나는 것만이고, 걸어가서 일어나는 것은 시간을 흘리고 조건으로 기다린다.
    /// </summary>
    public sealed class DecorPlaceTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string VillageRegionId = "Village";
        private const string FromHomeSpawnId = "FromHome";
        private const string FromFarmSpawnId = "FromFarm";

        private const string HoeItemId = "Hoe";
        private const string CatnipItemId = "Catnip";
        private const string RugTileName = "TILE_FurnitureRug";

        // 안내와 정산의 글자.
        private const string NothingToShipText = "Nothing to ship";
        private const string ShippedTwoText = "Shipped 2";
        private const string ShippedThreeText = "Shipped 3";
        private const string ShippedFiveText = "Shipped 5";
        private const string ShippedFiveLine = "Shipped: 5";
        private const string EarnedChairsAndCatnipLine = "Earned: 225";
        private const string EarnedPillowsAndTanksLine = "Earned: 238";

        // 새 게임의 가방: 칸 0 호미, 1 물뿌리개, 2·3 씨앗, 4~10 빈 칸, 11 낚싯대. 심는 것은 칸 4 부터 든다.
        private const int HoeSlot = 0;
        private const int FirstExtraSlot = 4;

        // 집의 처음 단계.
        private const int BaseLevel = 0;

        // 닿는 거리 (칸, 대각선 포함).
        private const int Reach = 1;

        // 걷는 선분의 앞쪽 (선분 길이에 대한 비율): 아직 떠난 칸 안이다. 도착을 보는 오차 (월드 단위).
        private const float EarlySegmentMin = 0.05f;
        private const float EarlySegmentMax = 0.4f;
        private const float ArriveTolerance = 0.01f;

        // 출하의 값: Catnip 하나의 파는 값과, 쿠션 둘의 재료(Catnip 12, Clover 8)를 그대로 출하했을 때의 값.
        private const int CatnipSellPrice = 25;
        private const int TwoPillowsIngredientCoins = 380;

        // 가득 찬 가방의 한 칸에 든 의자의 수, 출하의 테스트가 가방에 심는 수, 씨앗 가게에서 넉넉한 재화, 막힌 칸의 탭이 옆 칸을 찾는 거리.
        private const int StackedChairs = 5;
        private const int ShippedChairs = 2;
        private const int ShippedCatnip = 3;
        private const int ShippedPillows = 2;
        private const int ShippedTanks = 3;
        private const int ShopCoins = 9999;
        private const int SnapRadius = 4;

        // 가득 찬 가방에서 자리를 내려고 비우는 칸.
        private const int FreedSlot = 0;

        // 봄의 씨앗 가게의 줄 수.
        private const int SpringShopRowCount = 2;

        // 주민이 다 밖에 나와 있는 아침.
        private const int WakeMinute = 360;
        private const int FirstDay = 1;
        private const int NeverReceivedDay = 0;

        // 집의 칸. 문, 문 앞, 침대 옆(깨는 자리), 작업대 앞, 화덕 앞, 화덕, 벽, 침대.
        private readonly Vector2Int[] _fourDirections = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        private readonly Vector2Int _door = new Vector2Int(4, 0);
        private readonly Vector2Int _entry = new Vector2Int(4, 1);
        private readonly Vector2Int _bedSide = new Vector2Int(1, 4);
        private readonly Vector2Int _tableFront = new Vector2Int(2, 5);
        private readonly Vector2Int _stoveFront = new Vector2Int(6, 5);
        private readonly Vector2Int _stove = new Vector2Int(6, 6);
        private readonly Vector2Int _wall = new Vector2Int(0, 3);
        private readonly Vector2Int _bed = new Vector2Int(1, 5);

        // 집의 가운데와 그 둘레.
        private readonly Vector2Int _center = new Vector2Int(3, 3);
        private readonly Vector2Int _rightOfCenter = new Vector2Int(4, 3);
        private readonly Vector2Int _aboveCenter = new Vector2Int(3, 4);
        private readonly Vector2Int _leftOfCenter = new Vector2Int(2, 3);
        private readonly Vector2Int _diagonalOfCenter = new Vector2Int(4, 4);
        private readonly Vector2Int _farFloor = new Vector2Int(6, 3);
        private readonly Vector2Int _corner = new Vector2Int(1, 1);

        // Farm 의 출하 상자 바로 아래의 풀밭. Village 의 스폰 Start.
        private readonly Vector2Int _besideBin = new Vector2Int(24, 3);
        private readonly Vector2Int _villageStart = new Vector2Int(7, 2);

        [UnityTest]
        public IEnumerator TapOpenCellInReach_WithFurnitureSelected_PlacesWithoutWalking()
        {
            yield return LoadHomeWith(true, _center, ChairBag(2));
            SelectItem(PlayModeTestHelpers.ChairItemId);

            Assert.IsTrue(UseCell(_rightOfCenter), "닿는 빈 바닥의 탭이 거절됐다");

            // 그 호출 안에서 끝난다: 배치, 그림, 길, 가방이 함께 바뀐다.
            AssertPiece(_rightOfCenter, PlayModeTestHelpers.ChairItemId);
            Assert.AreEqual(1, Decor.PieceCount, "조각의 수");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "놓은 가구가 하나 줄지 않았다");
            Assert.AreEqual(_center, PlayerCell, "닿는 칸인데 걸었다");
            Assert.IsFalse(Mover.IsMoving, "닿는 칸인데 걷기 시작했다");
            Assert.IsFalse(Notice.IsVisible, "놓기에는 안내가 없다");
        }

        [UnityTest]
        public IEnumerator TapOpenCells_UntilStackRunsOut_ThenTapJustWalks()
        {
            yield return LoadHomeWith(true, _center, ChairBag(2));
            SelectItem(PlayModeTestHelpers.ChairItemId);
            Assert.IsTrue(UseCell(_rightOfCenter), "첫 탭이 거절됐다");

            Assert.IsTrue(UseCell(_aboveCenter), "둘째 탭이 거절됐다");

            // 같은 동작의 두 번째: 조각이 둘이고 묶음이 다 떨어졌다. 그 칸은 빈 채로 골라져 있다.
            AssertPiece(_rightOfCenter, PlayModeTestHelpers.ChairItemId);
            AssertPiece(_aboveCenter, PlayModeTestHelpers.ChairItemId);
            Assert.AreEqual(2, Decor.PieceCount, "조각의 수");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "가구가 남았다");
            Assert.AreEqual(FirstExtraSlot, Bag.SelectedIndex, "마지막 하나를 놓았더니 선택이 바뀌었다");
            Assert.AreEqual(0, Bag.GetCount(FirstExtraSlot), "고른 칸이 비지 않았다");
            Assert.IsNull(Bag.SelectedItem, "빈 칸을 골랐는데 고른 아이템이 있다");

            // 고른 것이 없으면 빈 바닥에는 할 일이 없다. 아무것도 놓이지 않는다.
            Assert.IsFalse(UseCell(_leftOfCenter), "고른 것이 없는데 빈 바닥에 할 일이 있다");
            Assert.AreEqual(2, Decor.PieceCount, "고른 것이 없는데 조각이 늘었다");
            AssertNoPiece(_leftOfCenter);
        }

        // S5 에서 지움: 탭 걷기가 주제다 (멀리 탭하면 걸어가서 한다). 새 조작은 걸어가지 않는다 (M10d 분류표 B). 대신하는 시험: ActionOfferTests.Act_FurnitureInFront_PlacesThenTakesBack.
        [UnityTest]
        public IEnumerator TapFarOpenCell_WalksIntoReachThenPlaces()
        {
            yield return LoadHomeWith(false, _corner, ChairBag(1));
            Time.timeScale = FastTimeScale;
            SelectItem(PlayModeTestHelpers.ChairItemId);

            Assert.IsTrue(TapCell(_farFloor), "먼 빈 바닥의 탭이 거절됐다");
            Assert.AreEqual(0, Decor.PieceCount, "닿기 전에 놓였다");

            // 걷기의 시작이나 끝이 아니라 결과(조각이 생김)로 기다린다.
            yield return PlayModeTestHelpers.WaitUntil(() => Decor.PieceCount == 1, "닿는 칸까지 걸어가 가구가 놓임");

            AssertPiece(_farFloor, PlayModeTestHelpers.ChairItemId);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "놓은 가구가 가방에 남았다");
            Assert.AreNotEqual(_farFloor, PlayerCell, "놓을 칸 위에 올라섰다");
            Assert.LessOrEqual(Distance(PlayerCell, _farFloor), Reach, "닿는 칸에서 놓아야 한다");
        }

        [UnityTest]
        public IEnumerator TapHeadingCell_WhileWalking_PlacesAndStandsOnDepartedCell()
        {
            // M10c R1: 걷다가 향하던 칸(다음 경유지)에 가구를 놓으면, 그 자리 일이라 향하던 칸까지 가서 서던 고양이가 가구 위에 갇혔다.
            // 이제 향하던 칸이 곧 막힐 칸이면 떠난 칸으로 돌아가 선다 (문 칸과 같은 규칙).
            yield return LoadHomeWith(false, _center, ChairBag(1));
            Time.timeScale = 1f;
            SelectItem(PlayModeTestHelpers.ChairItemId);
            Region home = World.CurrentRegion;

            Assert.IsTrue(Player.RequestMoveTo(home.CellToWorld(_farFloor)), "전제: 먼 바닥으로 걷지 않는다");
            Vector3 from = default;
            Vector3 to = default;
            yield return PlayModeTestHelpers.WaitUntil(
                () => Mover.TryGetSegment(out from, out to) && home.WorldToCell(to) == _rightOfCenter
                      && IsEarlyInSegment(from, to),
                "가운데에서 오른쪽 칸으로 가는 선분의 앞쪽에 들어섬");
            Assert.AreEqual(_center, PlayerCell, "전제: 아직 떠난 칸 안이다");

            Assert.IsTrue(TapCell(_rightOfCenter), "향하던 칸의 탭이 거절됐다");
            AssertPiece(_rightOfCenter, PlayModeTestHelpers.ChairItemId);
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "선다");

            Assert.AreEqual(_center, PlayerCell, "가구 위가 아니라 떠난 칸에 서야 한다");
            Vector3 center = home.CellToWorld(_center);
            Assert.AreEqual(center.x, Player.transform.position.x, ArriveTolerance, "떠난 칸의 가운데 (x)");
            Assert.AreEqual(center.y, Player.transform.position.y, ArriveTolerance, "떠난 칸의 가운데 (y)");
            Assert.IsTrue(Player.RequestMoveTo(home.CellToWorld(_corner)), "놓은 뒤에도 걸을 수 있어야 한다");
        }

        // 고양이가 선분의 앞쪽(떠난 칸 안, 가운데보다 앞)에 있으면 true.
        private bool IsEarlyInSegment(Vector3 from, Vector3 to)
        {
            float length = Vector3.Distance(from, to);
            float walked = Vector3.Distance(from, Player.transform.position);
            return length > 0f && walked > length * EarlySegmentMin && walked < length * EarlySegmentMax;
        }

        // S5 에서 지움: 탭 걷기가 주제다 (가는 길에 고른 것을 풀면 놓지 않음). 동작 버튼은 걷지 않는다 (M10d 분류표 B).
        [UnityTest]
        public IEnumerator TapFarOpenCell_DeselectedBeforeArrival_PlacesNothing()
        {
            yield return LoadHomeWith(false, _corner, ChairBag(1));
            Time.timeScale = FastTimeScale;
            SelectItem(PlayModeTestHelpers.ChairItemId);
            Assert.IsTrue(TapCell(_farFloor), "먼 빈 바닥의 탭이 거절됐다");
            Assert.IsTrue(Mover.IsMoving, "전제: 걷기 시작했다");

            // 걷는 사이에 가구를 내려놓는다. 무엇을 할지는 도착한 순간의 선택으로 다시 본다.
            TapSlot(FirstExtraSlot);
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 선택을 풀었다");
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "닿는 칸에 도착함");

            Assert.LessOrEqual(Distance(PlayerCell, _farFloor), Reach, "전제: 닿는 칸까지 걸어왔다");
            Assert.AreEqual(0, Decor.PieceCount, "내려놓았는데 놓였다");
            AssertNoPiece(_farFloor);
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "놓이지 않았는데 가구가 줄었다");
            Assert.IsFalse(Notice.IsVisible, "아무 일도 없었는데 안내가 떴다");
        }

        [UnityTest]
        public IEnumerator TapPieceInReach_WithToolSelected_ReturnsItToBagAndFreesCell()
        {
            yield return LoadHomeWith(
                true, _center, PlayModeTestHelpers.StarterBagJson(), Piece(PlayModeTestHelpers.TableItemId, _rightOfCenter));
            AssertPiece(_rightOfCenter, PlayModeTestHelpers.TableItemId);
            SelectItem(HoeItemId);

            Assert.IsTrue(UseCell(_rightOfCenter), "놓인 가구의 탭이 거절됐다");

            // 무엇을 골랐든 거둔다. 고른 칸에 호미가 들어 있으므로 선택은 그대로다.
            AssertNoPiece(_rightOfCenter);
            Assert.AreEqual(0, Decor.PieceCount, "조각의 수");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.TableItemId), "거둔 가구가 가방에 들지 않았다");
            Assert.AreEqual(HoeSlot, Bag.SelectedIndex, "거뒀더니 선택이 바뀌었다");
            Assert.AreEqual(HoeItemId, Bag.SelectedItem.Id, "고른 것이 호미가 아니다");
            Assert.IsFalse(Notice.IsVisible, "거두기에는 안내가 없다");
        }

        // S5 에서 지움: 탭 걷기가 주제다 (멀리 탭하면 걸어가서 한다). 새 조작은 걸어가지 않는다 (M10d 분류표 B). 대신하는 시험: ActionOfferTests.Act_FurnitureInFront_PlacesThenTakesBack.
        [UnityTest]
        public IEnumerator TapFarPiece_WalksNextToItThenPicksUp()
        {
            yield return LoadHomeWith(
                false, _corner, PlayModeTestHelpers.StarterBagJson(), Piece(PlayModeTestHelpers.ChairItemId, _farFloor));
            Time.timeScale = FastTimeScale;
            AssertPiece(_farFloor, PlayModeTestHelpers.ChairItemId);

            Assert.IsTrue(TapCell(_farFloor), "먼 가구의 탭이 거절됐다");
            Assert.AreEqual(1, Decor.PieceCount, "닿기 전에 거둬졌다");
            yield return PlayModeTestHelpers.WaitUntil(() => Decor.PieceCount == 0, "가구 옆까지 걸어가 거둠");

            AssertNoPiece(_farFloor);
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "거둔 가구가 가방에 들지 않았다");
            Assert.AreNotEqual(_farFloor, PlayerCell, "가구의 칸 위에 올라섰다");
            Assert.AreEqual(Reach, Distance(PlayerCell, _farFloor), "가구의 옆 칸에서 거둬야 한다");
        }

        [UnityTest]
        public IEnumerator TapPiece_WithFullBag_ShowsBagFullThenPicksUpAfterRoomIsMade()
        {
            yield return LoadHomeWith(
                true,
                _center,
                PlayModeTestHelpers.FullBagJson(Inventory.NoSelection),
                Piece(PlayModeTestHelpers.ChairItemId, _rightOfCenter));
            string[] bag = SnapshotBag();

            Assert.IsTrue(UseCell(_rightOfCenter), "가방이 가득 차도 탭은 받아들여진다");

            // 안 되면 전부 그대로다: 배치, 그림, 길, 가방.
            Assert.IsTrue(Notice.IsVisible, "가방이 가득 찼는데 안내가 뜨지 않았다");
            Assert.AreEqual(BagFullNoticeText, Notice.Text);
            AssertPiece(_rightOfCenter, PlayModeTestHelpers.ChairItemId);
            Assert.AreEqual(1, Decor.PieceCount, "거두지 못했는데 조각이 줄었다");
            AssertBagUnchanged(bag, "거두지 못했는데 가방이 바뀌었다");

            // 한 칸을 비우고 같은 칸을 다시 탭하면 거둬진다.
            Assert.IsTrue(Bag.TryRemoveAt(FreedSlot, 1), "전제: 한 칸을 비웠다");
            Assert.IsTrue(UseCell(_rightOfCenter), "둘째 탭이 거절됐다");

            AssertNoPiece(_rightOfCenter);
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "자리를 만들었는데 거둬지지 않았다");
            Assert.AreEqual(PlayModeTestHelpers.ChairItemId, Bag.GetItemId(FreedSlot), "거둔 가구는 비운 칸에 든다");
        }

        [UnityTest]
        public IEnumerator TapPiece_WithFullBagButSameStack_Stacks()
        {
            yield return LoadHomeWith(
                true,
                _center,
                PlayModeTestHelpers.FullBagJson(
                    Inventory.NoSelection, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.ChairItemId, StackedChairs)),
                Piece(PlayModeTestHelpers.ChairItemId, _rightOfCenter));

            Assert.IsTrue(UseCell(_rightOfCenter), "놓인 가구의 탭이 거절됐다");

            // 빈 칸이 없어도 같은 가구의 묶음에 쌓인다.
            Assert.AreEqual(StackedChairs + 1, Bag.GetCount(FreedSlot), "같은 묶음에 쌓이지 않았다");
            Assert.AreEqual(StackedChairs + 1, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "가방의 가구의 수");
            AssertNoPiece(_rightOfCenter);
            Assert.AreEqual(0, Decor.PieceCount, "조각의 수");
            Assert.IsFalse(Notice.IsVisible, "쌓였는데 안내가 떴다");
        }

        [UnityTest]
        public IEnumerator TapKeepClearCells_WithFurnitureSelected_JustWalksThere()
        {
            yield return LoadHomeWith(false, _center, ChairBag(1));
            Time.timeScale = FastTimeScale;
            SelectItem(PlayModeTestHelpers.ChairItemId);
            string[] bag = SnapshotBag();

            // 비워 두는 칸은 가구를 들었어도 평소의 이동이다.
            Assert.IsFalse(UseCell(_stoveFront), "화덕 앞 칸에 할 일이 있다");
            Assert.AreEqual(0, Decor.PieceCount, "비워 두는 칸에 놓였다");

            Assert.IsFalse(UseCell(_tableFront), "작업대 앞 칸에 할 일이 있다");

            Assert.AreEqual(0, Decor.PieceCount, "비워 두는 칸에 놓였다");
            AssertNoPiece(_stoveFront);
            AssertNoPiece(_tableFront);
            AssertBagUnchanged(bag, "걸었을 뿐인데 가방이 바뀌었다");
            Assert.IsFalse(Notice.IsVisible, "걸었을 뿐인데 안내가 떴다");
        }

        [UnityTest]
        public IEnumerator TapDoor_WithFurnitureSelected_LeavesHome()
        {
            yield return LoadHomeWith(false, new Vector2Int(4, 2), ChairBag(1));
            Time.timeScale = FastTimeScale;
            SelectItem(PlayModeTestHelpers.ChairItemId);
            string[] bag = SnapshotBag();

            yield return WalkToCell(_door);
            Assert.AreEqual(FarmRegionId, World.CurrentRegion.Id, "문으로 걸어 나가 Farm 에 서지 않았다");

            Assert.AreEqual(0, Decor.PieceCount, "문을 지나며 놓였다");
            AssertBagUnchanged(bag, "문을 지났을 뿐인데 가방이 바뀌었다");
        }

        [UnityTest]
        public IEnumerator TapOwnCell_WithFurnitureSelected_PlacesNothing()
        {
            yield return LoadHomeWith(true, _center, ChairBag(1));
            SelectItem(PlayModeTestHelpers.ChairItemId);
            string[] bag = SnapshotBag();
            Assert.IsFalse(Decor.CanUseAt(_center), "고양이가 선 칸에 놓을 수 있다고 한다");

            UseOwnCell();

            // 자기 칸에는 놓지 않고, 가구는 먹을 수도 없다.
            Assert.AreEqual(0, Decor.PieceCount, "고양이가 선 칸에 놓였다");
            AssertNoPiece(_center);
            AssertBagUnchanged(bag, "자기 칸을 탭했더니 가방이 바뀌었다");
            Assert.IsFalse(Cooking.IsFed, "가구를 먹었다");
        }

        [UnityTest]
        public IEnumerator TapCellThatWouldBlockPath_ShowsNoticeAndKeepsBagThenNextCellPlaces()
        {
            var blocking = new Vector2Int(4, 2);
            var beside = new Vector2Int(5, 2);
            yield return LoadHomeWith(true, _rightOfCenter, ChairBag(2), DoorSidePieces());
            Assert.AreEqual(0, DecorWarningCount, "전제: 정상 배치가 경고 없이 읽혔다");
            SelectItem(PlayModeTestHelpers.ChairItemId);

            Assert.IsTrue(UseCell(blocking), "길을 막는 칸의 탭도 받아들여진다");

            // 문과 문 앞이 나머지와 끊기는 칸이다. 안내만 뜨고 전부 그대로다.
            Assert.IsTrue(Notice.IsVisible, "길을 막는 칸인데 안내가 뜨지 않았다");
            Assert.AreEqual(CantPlaceText, Notice.Text);
            AssertNoPiece(blocking);
            Assert.AreEqual(2, Decor.PieceCount, "놓지 못했는데 조각이 늘었다");
            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "놓지 못했는데 가구가 줄었다");

            // 바로 옆의 칸은 길을 막지 않는다.
            Assert.IsTrue(UseCell(beside), "옆 칸의 탭이 거절됐다");
            AssertPiece(beside, PlayModeTestHelpers.ChairItemId);
            Assert.AreEqual(3, Decor.PieceCount, "조각의 수");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "놓은 가구가 하나 줄지 않았다");
        }

        [UnityTest]
        public IEnumerator TapSameCell_WithRugSelected_PlacesRugAndCatWalksOverIt()
        {
            var between = new Vector2Int(4, 2);
            yield return LoadHomeWith(
                false,
                _rightOfCenter,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RugItemId, 1)),
                DoorSidePieces());
            Time.timeScale = FastTimeScale;
            SelectItem(PlayModeTestHelpers.RugItemId);

            Assert.IsTrue(UseCell(between), "깔개를 놓는 동작 버튼이 거절됐다");
            Assert.AreEqual(_rightOfCenter, PlayerCell, "전제: 바로 옆 칸이라 그 자리에서 놓았다");

            // 의자라면 길을 막는 칸이지만 깔개는 밟을 수 있어 놓인다.
            AssertPiece(between, PlayModeTestHelpers.RugItemId);
            Assert.AreEqual(RugTileName, DecorTileNameAt(between));
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(between), "깔개의 칸을 걸을 수 없다");
            Assert.IsFalse(Notice.IsVisible, "깔개를 놓았는데 안내가 떴다");
            Assert.IsNull(Bag.SelectedItem, "전제: 마지막 깔개를 놓아 고른 칸이 비었다");

            // 문 앞으로 가는 길은 깔개의 칸 하나뿐이다. 스틱으로 밟고 지난다 (M10d S4b: 탭 걷기 대신).
            yield return WalkToCell(_entry);
            Assert.AreEqual(_entry, PlayerCell, "깔개를 밟고 문 앞에 닿지 못했다");

            AssertPiece(between, PlayModeTestHelpers.RugItemId);
            Assert.AreEqual(3, Decor.PieceCount, "걸었을 뿐인데 조각이 바뀌었다");
        }

        [UnityTest]
        public IEnumerator TapRugUnderCat_WithToolSelected_PicksItUp()
        {
            yield return LoadHomeWith(
                true, _center, PlayModeTestHelpers.StarterBagJson(), Piece(PlayModeTestHelpers.RugItemId, _center));
            Assert.AreEqual(_center, PlayerCell, "전제: 고양이가 깔개 위에 있다 (밟는 가구의 칸은 문에서 닿는다)");
            Assert.AreEqual(0, DecorWarningCount, "전제: 깔개 위의 고양이는 옮겨지지 않는다");
            SelectItem(HoeItemId);

            // M10d S4b (G2): 가구 거두기는 앞 칸만이다. 깔개 위에 선 채로는 거두지 않고, 비켜서서 그 칸을 보고 누르면 거둔다.
            for (int i = 0; i < _fourDirections.Length; i++)
            {
                StandFacing(_center, _fourDirections[i]);
                Assert.AreNotEqual(ActionKind.Take, Player.PickOffer().Kind, "발밑의 깔개가 거두기로 골라졌다: " + _fourDirections[i]);
            }

            Assert.IsTrue(UseCell(_center), "비켜서서 깔개를 본 동작 버튼이 거절됐다");
            Assert.AreNotEqual(_center, PlayerCell, "깔개 위에 선 채로 거뒀다");

            AssertNoPiece(_center);
            Assert.AreEqual(0, Decor.PieceCount, "조각의 수");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.RugItemId), "거둔 깔개가 가방에 들지 않았다");
        }

        [UnityTest]
        public IEnumerator TapRugUnderCat_WithDishSelected_EatsAndKeepsRug()
        {
            yield return LoadHomeWith(
                true,
                _center,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.FishSkewerItemId, 1)),
                Piece(PlayModeTestHelpers.RugItemId, _center));
            SelectItem(PlayModeTestHelpers.FishSkewerItemId);

            Assert.IsTrue(UseOwnCell(), "자기 칸의 탭이 거절됐다");

            // 먹기가 꾸미기보다 먼저다.
            Assert.IsTrue(Cooking.IsFed, "요리를 골랐는데 먹지 않았다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "먹은 요리가 줄지 않았다");
            AssertPiece(_center, PlayModeTestHelpers.RugItemId);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.RugItemId), "먹었는데 깔개가 거둬졌다");
        }

        [UnityTest]
        public IEnumerator PiecesAroundFacilities_StoveStillOpensFromTheDoor()
        {
            Vector2Int[] cells =
            {
                new Vector2Int(5, 5), new Vector2Int(7, 5), new Vector2Int(5, 4), new Vector2Int(7, 4),
                new Vector2Int(3, 5), new Vector2Int(5, 3), new Vector2Int(7, 3),
            };
            var pieces = new string[cells.Length];
            for (int i = 0; i < cells.Length; i++)
            {
                pieces[i] = Piece(PlayModeTestHelpers.ChairItemId, cells[i]);
            }

            yield return LoadHomeWith(false, _entry, PlayModeTestHelpers.StarterBagJson(), pieces);
            Time.timeScale = FastTimeScale;

            // 복원이 정상 배치를 하나도 빼지 않았다: 비워 두는 칸은 전부 문에서 닿는다.
            Assert.AreEqual(cells.Length, Decor.PieceCount, "정상 배치에서 조각이 빠졌다");
            for (int i = 0; i < cells.Length; i++)
            {
                AssertPiece(cells[i], PlayModeTestHelpers.ChairItemId);
            }

            Assert.AreEqual(0, DecorWarningCount, "정상 배치를 읽는데 꾸미기의 경고가 났다");

            Assert.IsTrue(UseCell(_stove), "화덕의 탭이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(() => Kitchen.IsOpen, "가구 사이로 화덕 앞까지 걸어가 요리 창이 뜸");

            // M10c S2: 창은 탭한 프레임에 뜨고 고양이는 창 뒤에서 걸어온다. 선 뒤에 칸을 본다.
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 대상 옆에 도착함");
            Assert.AreEqual(_stoveFront, PlayerCell, "화덕 바로 아래의 칸에 서야 한다");
            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator TapCells_OutsideHome_NeitherPlaceNorPickUp()
        {
            // 마을의 풀밭. 집의 좌표로는 (5, 2) 가 열린 바닥이고 (2, 2) 가 조각이 있는 칸이다.
            // 마을의 (3, 3) 은 M10b S4h 에 왼쪽 아래 숲이 되어 집 가운데 대신 (5, 2) 를 탭한다.
            var homeFloorCell = new Vector2Int(5, 2);
            var homePieceCell = new Vector2Int(2, 2);
            yield return LoadWild(
                false,
                VillageRegionId,
                _rightOfCenter,
                SeededDay,
                SeededMinute,
                ChairBag(1),
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(BaseLevel, Piece(PlayModeTestHelpers.ChairItemId, homePieceCell)));
            Time.timeScale = FastTimeScale;
            Assert.AreEqual(VillageRegionId, World.CurrentRegion.Id, "전제: 마을이다");
            Assert.AreEqual(1, Decor.PieceCount, "전제: 집에 조각이 하나 있다");
            SelectItem(PlayModeTestHelpers.ChairItemId);
            string[] bag = SnapshotBag();

            // 가구를 골랐어도 집 밖에서는 놓이지 않는다.
            Assert.IsFalse(Decor.CanUseAt(homeFloorCell), "집 밖에서 놓을 수 있다고 한다");
            Assert.IsFalse(UseCell(homeFloorCell), "풀밭에 할 일이 있다");

            Assert.AreEqual(1, Decor.PieceCount, "집 밖에서 놓였다");
            AssertBagUnchanged(bag, "집 밖에서 걸었을 뿐인데 가방이 바뀌었다");
            Assert.IsNull(DecorTileNameAt(homeFloorCell), "마을의 꾸미기 층에 타일이 놓였다");
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(homeFloorCell), "마을의 칸이 막혔다");

            // 집의 조각과 같은 좌표의 칸을 탭해도 거둬지지 않는다.
            TapSlot(FirstExtraSlot);
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 선택을 풀었다");
            Assert.IsFalse(Decor.CanUseAt(homePieceCell), "집 밖에서 거둘 수 있다고 한다");
            Assert.IsFalse(UseCell(homePieceCell), "집의 조각과 같은 좌표의 풀밭에 할 일이 있다");

            Assert.AreEqual(1, Decor.PieceCount, "집 밖에서 거둬졌다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "집 밖에서 가구가 늘었다");
        }

        [UnityTest]
        public IEnumerator LeaveAndReenterHome_RepaintsPiecesAndBlocksCells()
        {
            var rugCell = new Vector2Int(5, 2);
            yield return LoadHomeWith(
                true,
                _entry,
                PlayModeTestHelpers.StarterBagJson(),
                Piece(PlayModeTestHelpers.ChairItemId, _center),
                Piece(PlayModeTestHelpers.RugItemId, rugCell));
            Region before = World.CurrentRegion;
            AssertPiece(_center, PlayModeTestHelpers.ChairItemId);

            Assert.IsTrue(World.WarpTo(FarmRegionId, FromHomeSpawnId));
            Assert.AreEqual(2, Decor.PieceCount, "집을 나섰더니 조각이 사라졌다");
            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.HomeRegionId, FromFarmSpawnId));

            // 새 인스턴스의 층은 비어 있었다. 들어설 때 다시 칠하고 막는다.
            Assert.AreNotSame(before, World.CurrentRegion, "전제: 집의 인스턴스가 새것이다");
            AssertPiece(_center, PlayModeTestHelpers.ChairItemId);
            AssertPiece(rugCell, PlayModeTestHelpers.RugItemId);
            Assert.AreEqual(2, Decor.PieceCount, "조각의 수");
        }

        [UnityTest]
        public IEnumerator ForcedSleep_AtHomeWithPieces_KeepsThemAndWakesAtBedSide()
        {
            var rugCell = new Vector2Int(5, 2);
            yield return LoadHomeWith(
                false,
                new Vector2Int(5, 3),
                PlayModeTestHelpers.StarterBagJson(),
                Piece(PlayModeTestHelpers.ChairItemId, _center),
                Piece(PlayModeTestHelpers.RugItemId, rugCell));

            yield return SleepToSummary();
            yield return DismissSummary();

            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id);
            Assert.AreEqual(_bedSide, PlayerCell, "깨는 자리가 침대 옆이 아니다");
            AssertPiece(_center, PlayModeTestHelpers.ChairItemId);
            AssertPiece(rugCell, PlayModeTestHelpers.RugItemId);
            Assert.AreEqual(2, Decor.PieceCount, "자고 났더니 조각이 바뀌었다");
        }

        // S5 에서 지움: 대각선에서 거두는 길은 없다 (가구는 앞 칸만). 대신하는 시험: ActionPickerTests (M10d 분류표 B).
        [UnityTest]
        public IEnumerator TapPiece_DiagonallyInReach_PicksUp()
        {
            yield return LoadHomeWith(
                true, _center, PlayModeTestHelpers.StarterBagJson(), Piece(PlayModeTestHelpers.ChairItemId, _diagonalOfCenter));

            Assert.IsTrue(TapCell(_diagonalOfCenter), "대각선의 가구의 탭이 거절됐다");

            AssertNoPiece(_diagonalOfCenter);
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "거둔 가구가 가방에 들지 않았다");
            Assert.AreEqual(_center, PlayerCell, "대각선으로 닿는데 걸었다");
        }

        [UnityTest]
        public IEnumerator CanUseAt_SelectionAndCellTable_AnswersWithoutChanging()
        {
            var open = new Vector2Int(2, 2);
            yield return LoadHomeWith(true, _center, ChairBag(1), Piece(PlayModeTestHelpers.ChairItemId, _rightOfCenter));
            string[] bag = SnapshotBag();
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 고른 칸이 없다");

            // 고른 것이 없거나 도구면 조각이 있는 칸만 참이다 (거두기).
            AssertCanUse("고른 것 없음", true, false, open);
            SelectItem(HoeItemId);
            AssertCanUse("호미", true, false, open);

            // 가구를 고르면 열린 바닥도 참이다 (놓기의 시도). 비워 두는 칸, 벽, 시설, 자기 칸은 여전히 거짓이다.
            SelectItem(PlayModeTestHelpers.ChairItemId);
            AssertCanUse("의자", true, true, open);

            TapSlot(FirstExtraSlot);
            Assert.AreEqual(1, Decor.PieceCount, "묻기만 했는데 조각이 바뀌었다");
            AssertPiece(_rightOfCenter, PlayModeTestHelpers.ChairItemId);
            AssertBagUnchanged(bag, "묻기만 했는데 가방이 바뀌었다");
        }

        [UnityTest]
        public IEnumerator TapStove_WithFurnitureSelected_OpensKitchen()
        {
            yield return LoadHomeWith(false, new Vector2Int(5, 4), ChairBag(1));
            Time.timeScale = FastTimeScale;
            SelectItem(PlayModeTestHelpers.ChairItemId);

            Assert.IsTrue(UseCell(_stove), "화덕의 탭이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(() => Kitchen.IsOpen, "가구를 든 채 화덕 옆까지 걸어가 요리 창이 뜸");

            Assert.AreEqual(0, Decor.PieceCount, "화덕을 탭했는데 놓였다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "화덕을 탭했는데 가구가 줄었다");
            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator Ship_WithFurnitureSelected_MovesThatStackAndSellsAtHalfPrice()
        {
            yield return LoadBesideBin(
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.ChairItemId, ShippedChairs),
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.TableItemId, 1),
                    PlayModeTestHelpers.SlotJson(CatnipItemId, ShippedCatnip)));
            SelectItem(PlayModeTestHelpers.ChairItemId);
            Assert.AreEqual(FirstExtraSlot, Bag.SelectedIndex, "전제: 의자는 칸 4 에 있다");

            RequestShip();

            // 수확물 전부와 고른 칸의 가구 묶음이 상자에 든다. 고르지 않은 가구는 남는다.
            Assert.AreEqual(ShippedChairs, Economy.CountShipped(PlayModeTestHelpers.ChairItemId), "고른 가구의 묶음이 상자에 들지 않았다");
            Assert.AreEqual(ShippedCatnip, Economy.CountShipped(CatnipItemId), "수확물이 상자에 들지 않았다");
            Assert.AreEqual(ShippedChairs + ShippedCatnip, Economy.ShippedCount, "상자에 든 수의 합");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "출하한 가구가 가방에 남았다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.TableItemId), "고르지 않은 가구가 함께 출하됐다");
            Assert.AreEqual(0, Economy.CountShipped(PlayModeTestHelpers.TableItemId), "고르지 않은 가구가 상자에 들었다");
            Assert.AreEqual(FirstExtraSlot, Bag.SelectedIndex, "출하했더니 선택이 바뀌었다");
            Assert.AreEqual(0, Bag.GetCount(FirstExtraSlot), "고른 칸이 비지 않았다");
            Assert.AreEqual(0, Economy.Coins, "출하만 했는데 재화가 늘었다");
            Assert.IsTrue(Notice.IsVisible, "출하했는데 안내가 뜨지 않았다");
            Assert.AreEqual(ShippedFiveText, Notice.Text);

            yield return SleepToSummary();

            // 가구는 산 값의 절반에 팔린다.
            StringAssert.Contains(ShippedFiveLine, SummaryPanel.BodyText);
            StringAssert.Contains(EarnedChairsAndCatnipLine, SummaryPanel.BodyText);
            yield return DismissSummary();

            Assert.AreEqual(
                (PlayModeTestHelpers.ChairSellPrice * ShippedChairs) + (CatnipSellPrice * ShippedCatnip), Economy.Coins, "정산한 재화");
            Assert.AreEqual(0, Economy.ShippedCount, "팔았는데 상자가 비지 않았다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.TableItemId), "고르지 않은 가구가 정산에서 사라졌다");
        }

        [UnityTest]
        public IEnumerator TalkToResident_WithFurnitureSelected_IsTalkNotGift()
        {
            yield return LoadGameWithResidents(true, FirstDay, WakeMinute, VillageRegionId, _villageStart, ChairBag(1), null);
            SelectItem(PlayModeTestHelpers.ChairItemId);

            RequestTalk(MochiId);

            // 가구는 선물이 아니다. 평소의 대화가 되고 대화의 점수만 오른다.
            Assert.IsTrue(DialoguePanel.IsOpen, "대사 창이 뜨지 않았다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "가구가 선물로 빠졌다");
            Assert.AreEqual(PlayModeTestHelpers.TalkPoints, Residents.GetPoints(MochiId), "대화의 점수가 아니다");
            Assert.AreEqual(NeverReceivedDay, Residents.GetLastGiftDay(MochiId), "선물을 받은 날이 적혔다");

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator SeedShop_WithFurnitureInCatalog_ListsOnlySeedsAndRefusesFurniture()
        {
            yield return LoadWild(
                true,
                VillageRegionId,
                _villageStart,
                SeededDay,
                SeededMinute,
                null,
                "economy",
                PlayModeTestHelpers.EconomyJson(ShopCoins));

            yield return OpenShop();

            // 가구의 아이템은 사는 값이 없어 씨앗 가게의 줄에 끼지 않는다.
            Assert.AreEqual(SpringShopRowCount, Shop.RowCount, "봄의 씨앗 가게의 줄 수");
            string[] bag = SnapshotBag();

            RequestBuy(PlayModeTestHelpers.ChairItemId);

            Assert.AreEqual(ShopCoins, Economy.Coins, "씨앗 가게에서 가구가 사졌다");
            AssertBagUnchanged(bag, "씨앗 가게에서 가구가 가방에 들었다");
            yield return CloseShop();
        }

        [UnityTest]
        public IEnumerator UseAt_OnCatCellCalledDirectly_ReturnsFalse()
        {
            yield return LoadHomeWith(true, _center, ChairBag(1));
            SelectItem(PlayModeTestHelpers.ChairItemId);
            string[] bag = SnapshotBag();

            Assert.IsFalse(Decor.UseAt(_center), "고양이가 선 칸에 놓였다");
            Assert.IsFalse(Decor.UseAt(_wall), "벽에 놓였다");

            Assert.AreEqual(0, Decor.PieceCount, "조각의 수");
            AssertNoPiece(_center);
            AssertBagUnchanged(bag, "놓지 못했는데 가방이 바뀌었다");
            Assert.IsFalse(Notice.IsVisible, "할 일이 없는 칸인데 안내가 떴다");
        }

        // S5 에서 지움: 탭 길 찾기가 주제다. 플레이어는 길을 찾지 않는다 (M10d 분류표 B).
        [UnityTest]
        public IEnumerator MoveBehindPiece_PathGoesAroundIt()
        {
            var lower = new Vector2Int(4, 2);
            var goal = new Vector2Int(5, 2);
            yield return LoadHomeWith(
                false,
                new Vector2Int(3, 2),
                PlayModeTestHelpers.StarterBagJson(),
                Piece(PlayModeTestHelpers.ChairItemId, lower),
                Piece(PlayModeTestHelpers.ChairItemId, _rightOfCenter));

            Assert.IsTrue(
                Player.RequestMoveTo(World.CurrentRegion.CellToWorld(goal)), "가구 뒤의 칸까지 가는 길을 찾지 못했다");

            // 걷는 동안 프레임마다 본다: 고양이는 가구의 칸을 밟지 않는다.
            float deadline = Time.realtimeSinceStartup + PlayModeTestHelpers.TimeoutSeconds;
            while (PlayerCell != goal || Mover.IsMoving)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "가구를 돌아 뒤의 칸에 도착하지 못했다");
                Assert.AreNotEqual(lower, PlayerCell, "가구의 칸을 밟았다");
                Assert.AreNotEqual(_rightOfCenter, PlayerCell, "가구의 칸을 밟았다");
                yield return null;
            }

            Assert.AreEqual(goal, PlayerCell);
            Assert.AreEqual(2, Decor.PieceCount, "걸었을 뿐인데 조각이 바뀌었다");
        }

        [UnityTest]
        public IEnumerator TapSameOpenCellTwice_PlacesThenPicksUp_AndThirdTapPlacesAgain()
        {
            yield return LoadHomeWith(true, _center, ChairBag(2));
            SelectItem(PlayModeTestHelpers.ChairItemId);

            Assert.IsTrue(UseCell(_rightOfCenter), "첫 탭이 거절됐다");
            Assert.IsTrue(UseCell(_rightOfCenter), "둘째 탭이 거절됐다");

            // 놓았다가 거둔 것이다. 조각도 가방도 처음과 같고, 무엇이 든 칸의 선택은 풀리지 않는다.
            Assert.AreEqual(0, Decor.PieceCount, "놓고 거뒀는데 조각이 남았다");
            AssertNoPiece(_rightOfCenter);
            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "놓고 거뒀는데 가구의 수가 처음과 다르다");
            Assert.AreEqual(2, Bag.GetCount(FirstExtraSlot), "거둔 가구가 같은 묶음에 쌓이지 않았다");
            Assert.AreEqual(FirstExtraSlot, Bag.SelectedIndex, "거뒀더니 선택이 풀렸다");

            Assert.IsTrue(UseCell(_rightOfCenter), "셋째 탭이 거절됐다");
            AssertPiece(_rightOfCenter, PlayModeTestHelpers.ChairItemId);
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "다시 놓은 가구가 하나 줄지 않았다");
        }

        [UnityTest]
        public IEnumerator TapFarPieceBesidePocket_WalksToReachableSideAndPicksUp()
        {
            var pocket = new Vector2Int(5, 2);
            var target = new Vector2Int(5, 3);
            yield return LoadHomeWith(
                false,
                _entry,
                PlayModeTestHelpers.StarterBagJson(),
                Piece(PlayModeTestHelpers.ChairItemId, new Vector2Int(5, 1)),
                Piece(PlayModeTestHelpers.ChairItemId, new Vector2Int(6, 2)),
                Piece(PlayModeTestHelpers.ChairItemId, new Vector2Int(4, 2)),
                Piece(PlayModeTestHelpers.ChairItemId, target));
            Time.timeScale = FastTimeScale;
            Assert.AreEqual(0, DecorWarningCount, "전제: 가구에 둘러싸인 빈 칸이 있는 배치는 고쳐지지 않는다");
            Assert.AreEqual(4, Decor.PieceCount, "전제: 조각이 넷이다");

            // 전제: 탭한 가구에서 가장 가까운 걸을 수 있는 칸은 둘러싸인 빈 칸이고, 거기까지는 길이 없다.
            WalkGrid grid = World.CurrentRegion.WalkGrid;
            Assert.IsTrue(GridPathfinder.TryFindNearestWalkable(grid, target, _entry, SnapRadius, out Vector2Int nearest));
            Assert.AreEqual(pocket, nearest, "전제: 가장 가까운 칸이 둘러싸인 빈 칸이다");
            Assert.IsFalse(
                new GridPathfinder().TryFindPath(grid, _entry, pocket, new List<Vector2Int>()), "전제: 그 칸까지 길이 없다");

            Assert.IsTrue(UseCell(target), "걸어서 닿는 이웃이 있는데 탭이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(() => Decor.PieceCount == 3, "걸어서 닿는 옆 칸으로 가서 거둠");

            AssertNoPiece(target);
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "거둔 가구가 가방에 들지 않았다");
            Assert.LessOrEqual(Distance(PlayerCell, target), Reach, "닿는 칸에서 거둬야 한다");
            Assert.AreNotEqual(pocket, PlayerCell, "길이 없는 칸에 섰다");
            Assert.AreNotEqual(target, PlayerCell, "가구의 칸 위에 올라섰다");
        }

        [UnityTest]
        public IEnumerator TapFarPocketCell_WithFurnitureSelected_WalksToReachableSideAndPlaces()
        {
            // M10d S4b (G2): 가구 놓기는 앞 칸만이다. 가로·세로 옆이 다 막힌 구석 칸은 대각선의 유일한 옆 칸에서 놓을 수 없다.
            // 막은 가구 하나를 거두면 그 자리에서 구석을 보고 놓는다 (플레이어가 구석을 채우는 길). 막아도 닿는 칸이 줄지 않는 것은 그대로 본다.
            var pocket = new Vector2Int(7, 1);
            var onlySide = new Vector2Int(6, 2);
            var westBlock = new Vector2Int(6, 1);
            yield return LoadHomeWith(
                false,
                _center,
                ChairBag(1),
                Piece(PlayModeTestHelpers.ChairItemId, westBlock),
                Piece(PlayModeTestHelpers.ChairItemId, new Vector2Int(7, 2)));
            Time.timeScale = FastTimeScale;
            Assert.AreEqual(0, DecorWarningCount, "전제: 가구에 둘러싸인 빈 칸이 있는 배치는 고쳐지지 않는다");
            SelectItem(PlayModeTestHelpers.ChairItemId);

            Assert.IsFalse(UseCell(pocket), "대각선에서 구석 칸에 가구를 놓았다");
            Assert.AreEqual(onlySide, PlayerCell, "그 칸의 여덟 이웃 가운데 걸어서 닿는 칸은 하나다");
            Assert.AreEqual(2, Decor.PieceCount, "놓을 수 없는 칸에 놓였다");

            // 막은 가구 하나를 거둔다 (가구를 든 채로도 놓인 것을 보면 거두기다).
            Assert.IsTrue(UseCell(westBlock), "구석을 막은 가구를 거두지 못했다");
            AssertNoPiece(westBlock);
            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "거둔 가구가 가방에 들지 않았다");

            Assert.IsTrue(UseCell(pocket), "거둔 자리에서 구석 칸을 본 동작 버튼이 거절됐다");

            // 문에서 닿지 않던 칸은 막아도 닿는 칸이 줄지 않는다.
            AssertPiece(pocket, PlayModeTestHelpers.ChairItemId);
            Assert.AreEqual(westBlock, PlayerCell, "구석 칸의 비운 옆 칸에서 놓아야 한다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "놓은 가구가 가방에 남았다");
            Assert.IsFalse(Notice.IsVisible, "놓였는데 안내가 떴다");
        }

        [UnityTest]
        public IEnumerator TapPiece_AfterPlacingLastOne_PicksUpAndClearsEmptySelection()
        {
            yield return LoadHomeWith(
                true, _center, ChairBag(1), Piece(PlayModeTestHelpers.TableItemId, _rightOfCenter));
            SelectItem(PlayModeTestHelpers.ChairItemId);
            Assert.IsTrue(UseCell(_leftOfCenter), "마지막 하나를 놓는 탭이 거절됐다");
            AssertPiece(_leftOfCenter, PlayModeTestHelpers.ChairItemId);

            // 전제: 빈 칸이 골라져 있고, 그 칸이 번호가 가장 낮은 빈 칸이다 (거둔 가구가 들어올 자리다).
            Assert.AreEqual(FirstExtraSlot, Bag.SelectedIndex, "전제: 선택은 그 칸 그대로다");
            Assert.AreEqual(0, Bag.GetCount(FirstExtraSlot), "전제: 고른 칸이 비었다");
            for (int i = 0; i < FirstExtraSlot; i++)
            {
                Assert.Greater(Bag.GetCount(i), 0, "전제: 그 앞의 칸은 전부 차 있다");
            }

            Assert.IsTrue(UseCell(_rightOfCenter), "놓인 가구의 탭이 거절됐다");

            // 거둔 가구가 그 빈 칸에 들어온다. 빈 칸의 선택은 풀려서, 거둔 가구가 고른 것이 되지 않는다.
            AssertNoPiece(_rightOfCenter);
            Assert.AreEqual(PlayModeTestHelpers.TableItemId, Bag.GetItemId(FirstExtraSlot), "거둔 가구가 그 칸에 들지 않았다");
            Assert.AreEqual(1, Bag.GetCount(FirstExtraSlot), "거둔 가구의 수");
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "빈 칸의 선택이 풀리지 않았다");
            Assert.IsNull(Bag.SelectedItem, "거둔 가구가 고른 것이 됐다");

            // 걸으려던 다음 길이 거둔 가구를 놓지 않는다.
            Time.timeScale = FastTimeScale;
            yield return WalkToCell(_aboveCenter);
            Assert.AreEqual(_aboveCenter, PlayerCell, "걸어서 닿지 못했다");
            Assert.AreEqual(1, Decor.PieceCount, "거둔 가구가 다음 탭에 놓였다");
            AssertNoPiece(_aboveCenter);
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.TableItemId), "거둔 가구가 가방에서 빠졌다");
        }

        [UnityTest]
        public IEnumerator Ship_WithFurnitureNotSelected_LeavesAllFurnitureInBag()
        {
            yield return LoadBesideBin(
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.ChairItemId, ShippedChairs),
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CatnipPillowItemId, 1),
                    PlayModeTestHelpers.SlotJson(CatnipItemId, ShippedCatnip)));
            SelectItem(HoeItemId);

            RequestShip();

            // 고르지 않은 가구는 출하되지 않는다. 수확물만 간다.
            Assert.AreEqual(ShippedCatnip, Economy.ShippedCount, "상자에 든 수의 합");
            Assert.AreEqual(0, Economy.CountShipped(PlayModeTestHelpers.ChairItemId), "고르지 않은 가구가 상자에 들었다");
            Assert.AreEqual(0, Economy.CountShipped(PlayModeTestHelpers.CatnipPillowItemId), "고르지 않은 가구가 상자에 들었다");
            Assert.AreEqual(ShippedChairs, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "고르지 않은 가구가 가방에서 빠졌다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CatnipPillowItemId), "고르지 않은 가구가 가방에서 빠졌다");
            Assert.AreEqual(ShippedThreeText, Notice.Text);

            // 같은 동작의 두 번째: 가구만 남은 가방에서 아무것도 고르지 않으면 옮길 것이 없다.
            TapSlot(HoeSlot);
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 선택을 풀었다");
            string[] bag = SnapshotBag();

            RequestShip();

            Assert.AreEqual(ShippedCatnip, Economy.ShippedCount, "옮길 것이 없는데 상자가 바뀌었다");
            AssertBagUnchanged(bag, "옮길 것이 없는데 가방이 바뀌었다");
            Assert.IsTrue(Notice.IsVisible, "옮길 것이 없는데 안내가 뜨지 않았다");
            Assert.AreEqual(NothingToShipText, Notice.Text);
        }

        [UnityTest]
        public IEnumerator Ship_CraftedFurnitureSelected_SellsBelowItsIngredientsAndSurvivesRelaunch()
        {
            yield return LoadBesideBin(
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CatnipPillowItemId, ShippedPillows),
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.FishTankItemId, ShippedTanks)));
            SelectItem(PlayModeTestHelpers.CatnipPillowItemId);

            RequestShip();

            Assert.AreEqual(ShippedPillows, Economy.CountShipped(PlayModeTestHelpers.CatnipPillowItemId), "고른 가구의 묶음이 상자에 들지 않았다");
            Assert.AreEqual(ShippedTanks, Bag.CountOf(PlayModeTestHelpers.FishTankItemId), "고르지 않은 가구가 함께 출하됐다");
            Assert.AreEqual(ShippedTwoText, Notice.Text);

            // 같은 동작의 두 번째: 다른 가구를 고르고 출하한다.
            SelectItem(PlayModeTestHelpers.FishTankItemId);
            RequestShip();

            Assert.AreEqual(ShippedPillows + ShippedTanks, Economy.ShippedCount, "상자에 든 수의 합");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.CatnipPillowItemId), "출하한 가구가 가방에 남았다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.FishTankItemId), "출하한 가구가 가방에 남았다");
            Assert.AreEqual(ShippedThreeText, Notice.Text);

            // 상자의 가구는 수확물·씨앗과 같은 모양으로 저장되고 그대로 읽힌다.
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(
                PlayModeTestHelpers.EconomyJson(
                    0,
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CatnipPillowItemId, ShippedPillows),
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.FishTankItemId, ShippedTanks)),
                PlayModeTestHelpers.ReadSection(SaveDirectory, "economy"));

            yield return Relaunch(SceneNames.Game);

            Assert.AreEqual(ShippedPillows, Economy.CountShipped(PlayModeTestHelpers.CatnipPillowItemId), "껐다 켜니 상자의 가구가 사라졌다");
            Assert.AreEqual(ShippedTanks, Economy.CountShipped(PlayModeTestHelpers.FishTankItemId), "껐다 켜니 상자의 가구가 사라졌다");

            yield return SleepToSummary();

            StringAssert.Contains(ShippedFiveLine, SummaryPanel.BodyText);
            StringAssert.Contains(EarnedPillowsAndTanksLine, SummaryPanel.BodyText);
            yield return DismissSummary();

            // 만든 가구는 재료의 파는 값의 절반이다. 재료를 그대로 출하한 것보다 언제나 적다.
            int earned = (PlayModeTestHelpers.CatnipPillowSellPrice * ShippedPillows) + (PlayModeTestHelpers.FishTankSellPrice * ShippedTanks);
            Assert.AreEqual(earned, Economy.Coins, "정산한 재화");
            Assert.Less(Economy.Coins, TwoPillowsIngredientCoins, "만들어 판 것이 재료를 그대로 출하한 것보다 이득이다");
        }

        // 집의 그 칸에서 시작한다. 조각은 처음 단계의 "decor" 섹션으로 심는다 (없으면 빈 집).
        private IEnumerator LoadHomeWith(bool isFrozen, Vector2Int catCell, string inventoryJson, params string[] pieceJsons)
        {
            return LoadHome(
                isFrozen,
                catCell,
                inventoryJson,
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(BaseLevel, pieceJsons));
        }

        // [정지] 로 Farm 의 출하 상자 아래에서 시작한다. 재화는 0 이고 상자는 비어 있다.
        private IEnumerator LoadBesideBin(string inventoryJson)
        {
            return LoadWild(
                true,
                FarmRegionId,
                _besideBin,
                SeededDay,
                SeededMinute,
                inventoryJson,
                "economy",
                PlayModeTestHelpers.EconomyJson(0));
        }

        // 조각이 있는 칸은 무엇을 골랐든 참이다. 열린 바닥은 가구를 골랐을 때만 참이고, 나머지 칸은 언제나 거짓이다.
        private void AssertCanUse(string selection, bool onPiece, bool onOpen, Vector2Int open)
        {
            Assert.AreEqual(onPiece, Decor.CanUseAt(_rightOfCenter), selection + ": 조각이 있는 칸");
            Assert.AreEqual(onOpen, Decor.CanUseAt(open), selection + ": 열린 바닥");
            Assert.IsFalse(Decor.CanUseAt(_entry), selection + ": 비워 두는 칸");
            Assert.IsFalse(Decor.CanUseAt(_wall), selection + ": 벽");
            Assert.IsFalse(Decor.CanUseAt(_bed), selection + ": 침대");
            Assert.IsFalse(Decor.CanUseAt(_center), selection + ": 자기 칸");
        }

        // 문 앞의 양옆 (3, 1), (5, 1) 을 막은 조각 둘. 그 위 (4, 2) 를 막으면 문과 문 앞이 나머지와 끊긴다.
        private static string[] DoorSidePieces()
        {
            return new[]
            {
                Piece(PlayModeTestHelpers.ChairItemId, new Vector2Int(3, 1)),
                Piece(PlayModeTestHelpers.ChairItemId, new Vector2Int(5, 1)),
            };
        }

        // 시작 물품 뒤의 칸 4 에 의자 묶음을 든 가방. 고른 칸은 없다.
        private static string ChairBag(int count)
        {
            return PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.ChairItemId, count));
        }

        private static string Piece(string itemId, Vector2Int cell)
        {
            return PlayModeTestHelpers.PieceJson(itemId, cell.x, cell.y);
        }

        // 두 칸 사이의 거리 (칸, 대각선 포함).
        private static int Distance(Vector2Int from, Vector2Int to)
        {
            return Mathf.Max(Mathf.Abs(from.x - to.x), Mathf.Abs(from.y - to.y));
        }
    }
}
