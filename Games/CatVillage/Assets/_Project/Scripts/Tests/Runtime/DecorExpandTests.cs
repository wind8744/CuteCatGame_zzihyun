using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 집 확장을 Game 씬에서 확인한다: 가게의 마지막 줄, 두 번 눌러야 사지는 확인, 재화와 단계, 넓힌 집에 들어섰을 때의 지도와 조각, 저장.
    /// 확장은 한 번이고 되돌릴 수 없다: 처음 집이고 재화가 값 이상이고 확인의 둘째 탭이고 고양이가 집 밖일 때만 재화가 정확히 값만큼 줄고 단계가 1 이 된다.
    /// 재화와 가방과 조각은 저장을 심어 만들고 마을의 진열대 앞 (5, 9) 에서 시작한다. [정지] 에서는 고양이가 진열대에 도착하지 못하므로 창을 버스의 요청으로 연다.
    /// 확인이 꺼지는 테스트 하나만 실제 시간으로 기다린다. 넓힌 집에서 걷는 셋은 시간을 흘리고 나머지는 [정지] 다.
    /// </summary>
    public sealed class DecorExpandTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string FromFarmSpawnId = "FromFarm";
        private const string EconomySectionId = "economy";

        // 가게의 줄. 가구 넷 다음이 집을 넓히는 줄이다.
        private const int ChairRow = 0;
        private const int ShopRowCount = 4;
        private const int ExpansionRow = ShopRowCount;
        private const int RowCountWithExpansion = ShopRowCount + 1;

        // 가게의 줄은 값 칸을 하나만 쓴다.
        private const int PriceSlot = 0;
        private const int PriceSlotCount = 1;

        private const string BuyText = "Buy";
        private const string ExpansionPriceText = "5000";

        private const int BaseLevel = 0;
        private const int ExpandedLevel = 1;

        // 집 안의 그림 층 (M10g S4) 과 그 타일.
        private const string GridPath = "Grid/";
        private const string PaintedGroundLayerName = "PaintedGround";
        private const string PaintedEdgesLayerName = "PaintedEdges";
        private const string PaintedFloorTilePrefix = "TILE_HomeFloor";
        private const string PaintedEastEdgeTileName = "TILE_HomeEdge_E";

        // 넓히고 1000 이 남는 재화, 넓히기에 하나 모자란 재화, 넓히고도 한 번 더 넓힐 만큼 남는 재화, 집 안에서 넉넉한 재화.
        private const int ChangeAfterExpansion = 1000;
        private const int CoinsWithChange = PlayModeTestHelpers.ExpansionPrice + ChangeAfterExpansion;
        private const string ChangeAfterExpansionText = "1000";
        private const int OneShortOfExpansion = PlayModeTestHelpers.ExpansionPrice - 1;
        private const int CoinsForTwoExpansions = 12000;
        private const int PlentyOfCoins = 9999;

        // 확인이 꺼진 뒤라고 볼 여유 (실제 시간, 초).
        private const float HoldMarginSeconds = 0.3f;

        // 떠 있는 안내를 내릴 때 흘리는 시간 (초). 안내가 떠 있는 시간보다 넉넉히 길다.
        private const float NoticeGoneSeconds = 10f;

        // 새 게임의 가방: 칸 0~3 이 시작 물품, 4 부터 받은 칸.
        private const int FirstExtraSlot = 4;

        // 넓힌 뒤에 저장되는 섹션의 글자.
        private const string ExpandedLevelJson = "\"_homeLevel\":1";

        // 마을의 진열대 앞 (진열대는 그 위의 벽 (7, 17) 이다).
        private readonly Vector2Int _besideStall = new Vector2Int(7, 16);

        // 집의 문 앞과, 가구를 놓을 수 없는 여섯 칸 (문, 문 앞, 깨는 자리, 작업대 앞, 일꾼 게시판 앞, 화덕 앞).
        private readonly Vector2Int _entry = new Vector2Int(4, 1);
        private readonly Vector2Int[] _keepClearCells =
        {
            new Vector2Int(4, 0),
            new Vector2Int(4, 1),
            new Vector2Int(1, 4),
            new Vector2Int(2, 5),
            new Vector2Int(4, 5),
            new Vector2Int(6, 5),
        };

        // 처음 집에 놓아 둔 조각의 칸.
        private readonly Vector2Int _chairCell = new Vector2Int(3, 3);
        private readonly Vector2Int _rugCell = new Vector2Int(5, 2);
        private readonly Vector2Int _tableCell = new Vector2Int(7, 2);

        // 처음 집의 동쪽 벽이던 칸과, 새 방의 칸.
        private readonly Vector2Int _formerEastWall = new Vector2Int(8, 2);
        private readonly Vector2Int _newRoomWalkGoal = new Vector2Int(9, 2);
        private readonly Vector2Int _newRoomCell = new Vector2Int(9, 3);
        private readonly Vector2Int _newRoomPieceCell = new Vector2Int(10, 3);

        // 처음 집의 동쪽 벽 앞의 가운데 칸과 그 왼쪽.
        private readonly Vector2Int _eastColumnMiddle = new Vector2Int(7, 3);
        private readonly Vector2Int _besideEastColumn = new Vector2Int(6, 3);

        [UnityTest]
        public IEnumerator Shop_AtBaseLevel_ShowsExpansionRowLast()
        {
            // 재화가 값과 같다.
            yield return LoadStall(true, null, PlayModeTestHelpers.ExpansionPrice);
            yield return OpenFurnitureShop();

            Assert.AreEqual(RowCountWithExpansion, FurnitureWindow.RowCount, "켜진 줄의 수 (가구 넷과 넓히기)");
            Assert.IsTrue(FurnitureRow(ExpansionRow).gameObject.activeSelf, "넓히기의 줄이 꺼져 있다");
            Assert.AreEqual(PriceSlotCount, FurnitureWindow.GetCostCount(ExpansionRow), "넓히기의 줄의 값 칸 수");
            Assert.AreEqual(ExpansionPriceText, FurnitureWindow.GetCostText(ExpansionRow, PriceSlot), "넓히기의 값");
            Assert.AreEqual(BuyText, FurnitureWindow.GetButtonText(ExpansionRow), "넓히기의 줄의 버튼");
            AssertExpansionAffordable(true);
            yield return CloseFurniture();

            // 하나 모자라면 꺼지고 값이 모자람의 색이다.
            yield return LoadStall(true, null, OneShortOfExpansion);
            yield return OpenFurnitureShop();

            Assert.AreEqual(RowCountWithExpansion, FurnitureWindow.RowCount, "재화가 모자라도 넓히기의 줄은 보인다");
            Assert.AreEqual(ExpansionPriceText, FurnitureWindow.GetCostText(ExpansionRow, PriceSlot), "넓히기의 값");
            AssertExpansionAffordable(false);
            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Expand_FirstTap_AsksAndChangesNothing()
        {
            yield return LoadStall(true, PlayModeTestHelpers.StarterBagJson(), CoinsWithChange);
            yield return OpenFurnitureShop();
            string[] snapshot = SnapshotBag();

            ClickOrder(ExpansionRow);

            // 첫 탭은 묻기만 한다.
            AssertNotice(ExpandConfirmText);
            Assert.AreEqual(CoinsWithChange, Economy.Coins, "물었을 뿐인데 재화가 줄었다");
            Assert.AreEqual(BaseLevel, Decor.HomeLevel, "물었을 뿐인데 집이 넓어졌다");
            Assert.AreEqual(RowCountWithExpansion, FurnitureWindow.RowCount, "물었을 뿐인데 줄 수가 바뀌었다");
            AssertExpansionAffordable(true);
            AssertBagUnchanged(snapshot, "물었을 뿐인데 가방이 바뀌었다");

            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Expand_SecondTapInTime_SpendsPriceRaisesLevelAndRemovesRow()
        {
            yield return LoadStall(
                true,
                PlayModeTestHelpers.StarterBagJson(),
                CoinsWithChange,
                Piece(PlayModeTestHelpers.ChairItemId, _chairCell));
            yield return OpenFurnitureShop();
            string[] snapshot = SnapshotBag();
            Assert.AreEqual(1, Decor.PieceCount, "전제: 조각이 하나다");

            ClickOrder(ExpansionRow);
            Assert.AreEqual(BaseLevel, Decor.HomeLevel, "전제: 첫 탭은 넓히지 않는다");

            // 바로 이어 누른 둘째 탭이 산다.
            ClickOrder(ExpansionRow);

            Assert.AreEqual(ChangeAfterExpansion, Economy.Coins, "값만큼 줄지 않았다");
            Assert.AreEqual(ExpandedLevel, Decor.HomeLevel, "집이 넓어지지 않았다");
            AssertNotice(HomeExpandedText);

            // 떠 있는 창이 다시 채워진다: 넓히기의 줄이 사라지고 재화가 준다.
            Assert.IsTrue(FurnitureWindow.IsOpen, "넓혔는데 창이 닫혔다");
            Assert.AreEqual(ShopRowCount, FurnitureWindow.RowCount, "넓혔는데 넓히기의 줄이 남았다");
            Assert.IsFalse(FurnitureRow(ExpansionRow).gameObject.activeSelf, "넓혔는데 넓히기의 줄이 켜져 있다");
            Assert.AreEqual(ChangeAfterExpansionText, FurnitureWindow.CoinsText, "창의 가진 재화가 그대로다");

            // 가방과 조각은 그대로다.
            AssertBagUnchanged(snapshot, "넓혔는데 가방이 바뀌었다");
            Assert.AreEqual(1, Decor.PieceCount, "넓혔는데 조각의 수가 바뀌었다");
            Assert.IsTrue(Decor.TryGetPieceAt(_chairCell, out DecorPiece piece), "넓혔는데 조각이 그 칸에 없다");
            Assert.AreEqual(PlayModeTestHelpers.ChairItemId, piece.ItemId, "넓혔는데 조각의 아이템이 바뀌었다");

            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Expand_SecondTapAfterHold_AsksAgain()
        {
            yield return LoadStall(true, null, CoinsWithChange);
            yield return OpenFurnitureShop();
            ClickOrder(ExpansionRow);
            AssertNotice(ExpandConfirmText);

            // 가게의 창에서는 게임의 시계가 멈춰 있다. 확인은 실제 시간으로 풀린다.
            yield return PlayModeTestHelpers.WaitForRealSeconds(DecorData.ExpandConfirmSeconds + HoldMarginSeconds);
            Notice.Advance(NoticeGoneSeconds);
            Assert.IsFalse(Notice.IsVisible, "전제: 앞의 안내가 내려갔다");

            ClickOrder(ExpansionRow);

            // 시간이 지난 뒤의 탭은 다시 첫 탭이다.
            AssertNotice(ExpandConfirmText);
            Assert.AreEqual(CoinsWithChange, Economy.Coins, "시간이 지난 뒤의 탭이 재화를 줄였다");
            Assert.AreEqual(BaseLevel, Decor.HomeLevel, "시간이 지난 뒤의 탭이 집을 넓혔다");

            // 바로 이어 누른 셋째 탭이 산다.
            ClickOrder(ExpansionRow);

            Assert.AreEqual(ExpandedLevel, Decor.HomeLevel, "다시 물은 뒤의 탭이 집을 넓히지 않았다");
            Assert.AreEqual(ChangeAfterExpansion, Economy.Coins, "값만큼 줄지 않았다");
            AssertNotice(HomeExpandedText);

            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Expand_NotEnoughCoins_DoesNotAsk()
        {
            yield return LoadStall(true, null, OneShortOfExpansion);
            yield return OpenFurnitureShop();
            AssertExpansionAffordable(false);

            // 꺼진 버튼도 코드로는 눌린다. 값은 주인이 다시 본다. 살 수 없는 것은 묻지도 않는다.
            ClickOrder(ExpansionRow);

            Assert.IsFalse(Notice.IsVisible, "재화가 모자란데 물었다");
            Assert.AreEqual(OneShortOfExpansion, Economy.Coins, "재화가 모자란데 줄었다");
            Assert.AreEqual(BaseLevel, Decor.HomeLevel, "재화가 모자란데 집이 넓어졌다");

            // 두 번 이어 불러도 같다 (확인이 쌓이지 않는다).
            Assert.IsFalse(Decor.Expand(), "재화가 모자란데 넓혔다고 한다");
            Assert.IsFalse(Decor.Expand(), "재화가 모자란데 두 번째에 넓혔다고 한다");

            Assert.IsFalse(Notice.IsVisible, "재화가 모자란데 물었다 (직접 호출)");
            Assert.AreEqual(OneShortOfExpansion, Economy.Coins, "재화가 모자란데 줄었다 (직접 호출)");
            Assert.AreEqual(BaseLevel, Decor.HomeLevel, "재화가 모자란데 집이 넓어졌다 (직접 호출)");
            Assert.AreEqual(RowCountWithExpansion, FurnitureWindow.RowCount, "재화가 모자란데 줄 수가 바뀌었다");

            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Expand_AlreadyExpanded_IsRefused()
        {
            int coinsAfter = CoinsForTwoExpansions - PlayModeTestHelpers.ExpansionPrice;
            yield return LoadStall(true, null, CoinsForTwoExpansions);
            yield return OpenFurnitureShop();
            ClickOrder(ExpansionRow);
            ClickOrder(ExpansionRow);
            Assert.AreEqual(ExpandedLevel, Decor.HomeLevel, "전제: 집을 넓혔다");
            Assert.AreEqual(coinsAfter, Economy.Coins, "전제: 한 번의 값을 냈다");
            Assert.GreaterOrEqual(coinsAfter, PlayModeTestHelpers.ExpansionPrice, "전제: 재화는 한 번 더 넓힐 만큼 남았다");

            // 넓혔다는 안내를 내린 뒤에 본다.
            Notice.Advance(NoticeGoneSeconds);
            Assert.IsFalse(Notice.IsVisible, "전제: 앞의 안내가 내려갔다");

            // 한 번뿐이다. 재화가 남아 있어도 묻지 않고 사지지도 않는다.
            Assert.IsFalse(Decor.Expand(), "넓힌 집을 또 넓혔다고 한다");
            Assert.IsFalse(Decor.Expand(), "넓힌 집을 두 번째에 또 넓혔다고 한다");
            RequestOrder(ExpansionRow);
            RequestOrder(ExpansionRow);

            Assert.AreEqual(coinsAfter, Economy.Coins, "넓힌 집인데 재화가 또 줄었다");
            Assert.AreEqual(ExpandedLevel, Decor.HomeLevel, "단계가 바뀌었다");
            Assert.IsFalse(Notice.IsVisible, "넓힌 집인데 다시 물었다");
            Assert.AreEqual(ShopRowCount, FurnitureWindow.RowCount, "넓힌 집인데 넓히기의 줄이 돌아왔다");

            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Expand_CloseAndReopenBetweenTaps_StartsOver()
        {
            yield return LoadStall(true, null, CoinsWithChange);
            yield return OpenFurnitureShop();
            ClickOrder(ExpansionRow);
            AssertNotice(ExpandConfirmText);

            // 닫았다 다시 열면 확인은 처음부터다.
            yield return CloseFurniture();
            yield return OpenFurnitureShop();
            Notice.Advance(NoticeGoneSeconds);
            Assert.IsFalse(Notice.IsVisible, "전제: 앞의 안내가 내려갔다");
            Assert.AreEqual(RowCountWithExpansion, FurnitureWindow.RowCount, "전제: 넓히기의 줄이 그대로 있다");

            ClickOrder(ExpansionRow);

            AssertNotice(ExpandConfirmText);
            Assert.AreEqual(BaseLevel, Decor.HomeLevel, "다시 연 뒤의 첫 탭이 집을 넓혔다");
            Assert.AreEqual(CoinsWithChange, Economy.Coins, "다시 연 뒤의 첫 탭이 재화를 줄였다");

            // 한 번 더 누르면 넓어진다.
            ClickOrder(ExpansionRow);

            Assert.AreEqual(ExpandedLevel, Decor.HomeLevel, "다시 연 뒤의 둘째 탭이 집을 넓히지 않았다");
            Assert.AreEqual(ChangeAfterExpansion, Economy.Coins, "값만큼 줄지 않았다");
            AssertNotice(HomeExpandedText);

            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Expand_ThenEnterHome_IsLargeWithPiecesWhereTheyWere()
        {
            yield return LoadStall(
                false,
                PlayModeTestHelpers.StarterBagJson(),
                PlayModeTestHelpers.ExpansionPrice,
                Piece(PlayModeTestHelpers.ChairItemId, _chairCell),
                Piece(PlayModeTestHelpers.RugItemId, _rugCell),
                Piece(PlayModeTestHelpers.TableItemId, _tableCell));
            Time.timeScale = FastTimeScale;

            yield return ExpandAtStall();
            yield return EnterLargeHome();

            // 조각은 넓히기 전의 칸에 그대로 있고, 그림과 길이 함께 돌아온다.
            Assert.AreEqual(3, Decor.PieceCount, "넓혔더니 조각의 수가 바뀌었다");
            AssertPiece(_chairCell, PlayModeTestHelpers.ChairItemId);
            AssertPiece(_rugCell, PlayModeTestHelpers.RugItemId);
            AssertPiece(_tableCell, PlayModeTestHelpers.TableItemId);
            Assert.AreEqual(0, DecorWarningCount, "넓힌 집에 들어섰는데 꾸미기의 경고가 났다");

            // 놓은 순서도 그대로다 (저장에 적히는 순서로 본다).
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(
                PlayModeTestHelpers.DecorJson(
                    ExpandedLevel,
                    Piece(PlayModeTestHelpers.ChairItemId, _chairCell),
                    Piece(PlayModeTestHelpers.RugItemId, _rugCell),
                    Piece(PlayModeTestHelpers.TableItemId, _tableCell)),
                PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.DecorSectionId),
                "넓혔더니 조각의 아이템이나 칸이나 순서가 바뀌었다");

            // 벽이던 칸이 바닥이 됐고, 새 방까지 걸어서 간다.
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(_formerEastWall), "동쪽 벽이던 칸을 걸을 수 없다");
            yield return WalkToCell(_newRoomWalkGoal);
            Assert.AreEqual(_newRoomWalkGoal, PlayerCell, "새 방의 칸에 걸어서 도착하지 않았다");

            Assert.AreEqual(3, Decor.PieceCount, "걸었을 뿐인데 조각이 바뀌었다");
        }

        [UnityTest]
        public IEnumerator Expand_ThenEnterHome_DrawsTheLargeRoomAroundTheSameFurniture()
        {
            // M10g S4: 넓힌 뒤 처음 드는 집은 넓힌 방의 그림이다. 동쪽 벽이던 열은 마루가 되고 벽의 띠는 새 동쪽 끝으로 간다. 뜻을 가진 층은 여전히 숨어 있다.
            yield return LoadStall(
                false,
                PlayModeTestHelpers.StarterBagJson(),
                PlayModeTestHelpers.ExpansionPrice,
                Piece(PlayModeTestHelpers.ChairItemId, _chairCell),
                Piece(PlayModeTestHelpers.TableItemId, _tableCell));
            Time.timeScale = FastTimeScale;

            yield return ExpandAtStall();
            yield return EnterLargeHome();

            Region home = World.CurrentRegion;
            foreach (string hidden in new[] { GroundLayerName, ObstaclesLayerName })
            {
                Assert.IsFalse(home.transform.Find(GridPath + hidden).GetComponent<TilemapRenderer>().enabled, "넓힌 집의 지형 층이 보인다: " + hidden);
            }

            Tilemap floor = home.transform.Find(GridPath + PaintedGroundLayerName).GetComponent<Tilemap>();
            Tilemap edges = home.transform.Find(GridPath + PaintedEdgesLayerName).GetComponent<Tilemap>();
            var formerWall = new Vector3Int(_formerEastWall.x, _formerEastWall.y, 0);
            var eastWall = new Vector3Int(PlayModeTestHelpers.HomeLargeWidth - 1, _formerEastWall.y, 0);
            StringAssert.StartsWith(PaintedFloorTilePrefix, floor.GetTile(formerWall).name, "동쪽 벽이던 칸의 그림이 마루가 아니다");
            Assert.IsNull(edges.GetTile(formerWall), "동쪽 벽이던 칸에 벽의 띠가 남아 있다");
            Assert.AreEqual(PaintedEastEdgeTileName, edges.GetTile(eastWall).name, "새 동쪽 끝의 띠");

            // 가구는 방의 그림 위, 제 칸에 그대로다.
            AssertPiece(_chairCell, PlayModeTestHelpers.ChairItemId);
            AssertPiece(_tableCell, PlayModeTestHelpers.TableItemId);
            Assert.IsNotNull(DecorTileNameAt(_chairCell), "의자의 그림이 없다");
            Assert.IsNotNull(DecorTileNameAt(_tableCell), "탁자의 그림이 없다");
            Assert.AreEqual(0, DecorWarningCount, "넓힌 집에 들어섰는데 꾸미기의 경고가 났다");
        }

        [UnityTest]
        public IEnumerator Expand_WithEastColumnFull_NewRoomOpensAfterOnePickup()
        {
            yield return LoadStall(
                false,
                ChairBag(1),
                PlayModeTestHelpers.ExpansionPrice,
                Piece(PlayModeTestHelpers.TableItemId, new Vector2Int(7, 1)),
                Piece(PlayModeTestHelpers.TableItemId, new Vector2Int(7, 2)),
                Piece(PlayModeTestHelpers.TableItemId, _eastColumnMiddle),
                Piece(PlayModeTestHelpers.TableItemId, new Vector2Int(7, 4)),
                Piece(PlayModeTestHelpers.TableItemId, new Vector2Int(7, 5)));
            Time.timeScale = FastTimeScale;
            SelectItem(PlayModeTestHelpers.ChairItemId);

            yield return ExpandAtStall();
            yield return EnterLargeHome();
            Assert.AreEqual(5, Decor.PieceCount, "전제: 조각이 다섯이다");
            Assert.AreEqual(FirstExtraSlot, Bag.SelectedIndex, "전제: 의자를 고른 채다");
            Assert.AreEqual(0, DecorWarningCount, "전제: 새 방이 가구 뒤에 갇힌 배치는 고쳐지지 않는다");

            // 새 방은 가구 뒤에 통째로 갇혀 있다. 비워 두는 칸 여섯은 전부 고양이에게서 길이 있다.
            WalkGrid grid = World.CurrentRegion.WalkGrid;
            var pathfinder = new GridPathfinder();
            var path = new List<Vector2Int>();
            Assert.IsTrue(grid.IsWalkable(_newRoomCell), "전제: 새 방의 칸은 바닥이다");
            Assert.IsFalse(pathfinder.TryFindPath(grid, PlayerCell, _newRoomCell, path), "가구 뒤의 새 방까지 길이 있다");
            for (int i = 0; i < _keepClearCells.Length; i++)
            {
                Assert.IsTrue(
                    pathfinder.TryFindPath(grid, PlayerCell, _keepClearCells[i], path),
                    "비워 두는 칸까지 길이 없다: " + _keepClearCells[i]);
            }

            // 열린 칸이지만 여덟 이웃 가운데 걸어서 닿는 칸이 없다. 동작이 받아들여지지 않는다.
            string[] snapshot = SnapshotBag();
            Assert.IsFalse(UseCell(_newRoomCell), "걸어서 닿는 이웃이 없는데 동작이 받아들여졌다");
            Assert.IsFalse(Mover.IsMoving, "받아들여지지 않은 탭에 고양이가 걷는다");
            Assert.AreEqual(5, Decor.PieceCount, "받아들여지지 않은 탭이 조각을 바꿨다");
            AssertBagUnchanged(snapshot, "받아들여지지 않은 탭이 가방을 바꿨다");

            // 가로막은 가구 하나를 거두면 열린다. 닿는 칸이라 그 자리에서 거둔다.
            StandAt(_besideEastColumn);
            Assert.IsTrue(UseCell(_eastColumnMiddle), "닿는 가구의 동작이 거절됐다");

            Assert.AreEqual(4, Decor.PieceCount, "가구를 거두지 못했다");
            AssertNoPiece(_eastColumnMiddle);
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.TableItemId), "거둔 가구가 가방에 들지 않았다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "고른 의자가 그대로가 아니다");
            Assert.AreEqual(
                PlayModeTestHelpers.TableItemId, Bag.SelectedItem != null ? Bag.SelectedItem.Id : null,
                "거둔 가구를 들고 있지 않다 (집은 것은 손에 든다, M10h S8)");
            Assert.IsTrue(
                pathfinder.TryFindPath(World.CurrentRegion.WalkGrid, PlayerCell, _newRoomCell, path),
                "하나를 거뒀는데 새 방까지 길이 없다");

            // 이제 거둔 탁자를 든 채 새 방까지 걸어가서 놓는다 (가방을 펴지 않는다).
            Assert.IsTrue(UseCell(_newRoomCell), "길이 열렸는데 동작이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(() => Decor.PieceCount == 5, "새 방까지 걸어가서 탁자를 놓음");

            AssertPiece(_newRoomCell, PlayModeTestHelpers.TableItemId);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.TableItemId), "놓은 가구가 가방에 남았다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "들고 있지 않던 의자가 놓였다");
        }

        [UnityTest]
        public IEnumerator Expand_WhileInsideHome_IsRefused()
        {
            yield return LoadHome(
                true, _entry, null, EconomySectionId, PlayModeTestHelpers.EconomyJson(PlentyOfCoins));
            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "전제: 집 안이다");
            Assert.AreEqual(PlentyOfCoins, Economy.Coins, "전제: 심은 재화");

            // 떠 있는 집을 갈아 끼우지 않는다. 두 번 이어 불러도 묻지 않고 사지지도 않는다.
            Assert.IsFalse(Decor.Expand(), "집 안에서 넓혔다고 한다");
            Assert.IsFalse(Decor.Expand(), "집 안에서 두 번째에 넓혔다고 한다");

            Assert.AreEqual(PlentyOfCoins, Economy.Coins, "집 안인데 재화가 줄었다");
            Assert.AreEqual(BaseLevel, Decor.HomeLevel, "집 안인데 단계가 바뀌었다");
            Assert.IsFalse(Notice.IsVisible, "집 안인데 물었다");
            Assert.AreEqual(PlayModeTestHelpers.HomeWidth, World.CurrentRegion.WalkGrid.Width, "떠 있는 집의 폭이 바뀌었다");
        }

        [UnityTest]
        public IEnumerator Expand_ThenSaveAndRelaunch_StaysExpandedAndCoinsStaySpent()
        {
            yield return LoadStall(true, null, CoinsWithChange);
            yield return ExpandAtStall();

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            StringAssert.Contains(
                ExpandedLevelJson,
                PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.DecorSectionId),
                "넓힌 단계가 저장되지 않았다");

            yield return Relaunch(SceneNames.Game);

            // 단계도, 낸 재화도 돌아오지 않는다.
            Assert.AreEqual(ExpandedLevel, Decor.HomeLevel, "껐다 켜니 단계가 다르다");
            Assert.AreEqual(ChangeAfterExpansion, Economy.Coins, "껐다 켜니 재화가 다르다");
            Assert.AreEqual(VillageRegionId, World.CurrentRegion.Id, "전제: 마을에서 다시 시작한다");

            // 가게에는 넓히기의 줄이 없다.
            yield return OpenFurnitureShop();
            Assert.AreEqual(ShopRowCount, FurnitureWindow.RowCount, "껐다 켠 뒤의 가게에 넓히기의 줄이 있다");
            Assert.IsFalse(FurnitureRow(ExpansionRow).gameObject.activeSelf, "껐다 켠 뒤의 가게에 넓히기의 줄이 켜져 있다");
            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Expand_BuyingAnotherRowBetweenTaps_KeepsTheConfirm()
        {
            int coinsAfterChair = CoinsWithChange - PlayModeTestHelpers.ChairPrice;
            yield return LoadStall(true, PlayModeTestHelpers.StarterBagJson(), CoinsWithChange);
            yield return OpenFurnitureShop();

            ClickOrder(ExpansionRow);
            AssertNotice(ExpandConfirmText);

            // 확인이 살아 있는 사이에 다른 줄을 산다.
            ClickOrder(ChairRow);
            Assert.AreEqual(coinsAfterChair, Economy.Coins, "전제: 의자의 값만큼 줄었다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "전제: 의자를 샀다");
            AssertNotice(BoughtText);
            Assert.AreEqual(BaseLevel, Decor.HomeLevel, "의자를 샀을 뿐인데 집이 넓어졌다");

            // 확인은 남아 있다. 넓히기의 줄의 다음 탭이 둘째 탭이다.
            ClickOrder(ExpansionRow);

            Assert.AreEqual(ExpandedLevel, Decor.HomeLevel, "다른 줄을 산 뒤의 탭이 집을 넓히지 않았다");
            Assert.AreEqual(coinsAfterChair - PlayModeTestHelpers.ExpansionPrice, Economy.Coins, "넓히기의 값만큼 줄지 않았다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "넓혔더니 산 의자가 바뀌었다");
            AssertNotice(HomeExpandedText);

            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Expand_ThenPlaceInNewRoom_Works()
        {
            yield return LoadStall(false, ChairBag(1), PlayModeTestHelpers.ExpansionPrice);
            Time.timeScale = FastTimeScale;

            yield return ExpandAtStall();
            yield return EnterLargeHome();

            // 새 방의 칸에 서서 바로 옆 칸에 놓는다. 닿는 칸이라 그 호출 안에서 놓인다.
            StandAt(_newRoomCell);
            SelectItem(PlayModeTestHelpers.ChairItemId);
            Assert.IsTrue(UseCell(_newRoomPieceCell), "새 방의 열린 칸의 동작이 거절됐다");

            Assert.AreEqual(1, Decor.PieceCount, "새 방에 놓이지 않았다");
            AssertPiece(_newRoomPieceCell, PlayModeTestHelpers.ChairItemId);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "놓은 가구가 가방에 남았다");
            Assert.AreEqual(_newRoomCell, PlayerCell, "닿는 칸인데 고양이가 걸었다");

            // 단계와 새 방의 조각이 함께 저장된다.
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            Assert.AreEqual(
                PlayModeTestHelpers.DecorJson(ExpandedLevel, Piece(PlayModeTestHelpers.ChairItemId, _newRoomPieceCell)),
                PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.DecorSectionId));
        }

        // 저장을 심고 마을의 진열대 앞에서 시작한다: 재화와, 처음 집에 놓인 조각. inventoryJson 이 null 이면 진짜 시작 가방이다.
        private IEnumerator LoadStall(bool isFrozen, string inventoryJson, int coins, params string[] pieceJsons)
        {
            yield return LoadWild(
                isFrozen,
                VillageRegionId,
                _besideStall,
                SeededDay,
                SeededMinute,
                inventoryJson,
                EconomySectionId,
                PlayModeTestHelpers.EconomyJson(coins),
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(BaseLevel, pieceJsons));
            Assert.AreEqual(VillageRegionId, World.CurrentRegion.Id, "전제: 마을에서 시작한다");
            Assert.AreEqual(_besideStall, PlayerCell, "전제: 고양이가 진열대 앞에 있다");
            Assert.AreEqual(coins, Economy.Coins, "전제: 심은 재화");
            Assert.AreEqual(BaseLevel, Decor.HomeLevel, "전제: 처음 집이다");
            Assert.AreEqual(pieceJsons.Length, Decor.PieceCount, "전제: 심은 조각의 수");
        }

        // 가게를 열고 넓히기의 줄을 두 번 눌러 집을 넓힌 뒤 닫는다. 재화가 정확히 값만큼 줄었는지 함께 본다.
        private IEnumerator ExpandAtStall()
        {
            int coinsBefore = Economy.Coins;
            yield return OpenFurnitureShop();
            ClickOrder(ExpansionRow);
            ClickOrder(ExpansionRow);
            Assert.AreEqual(ExpandedLevel, Decor.HomeLevel, "두 번 눌렀는데 집이 넓어지지 않았다");
            Assert.AreEqual(coinsBefore - PlayModeTestHelpers.ExpansionPrice, Economy.Coins, "넓히기의 값만큼 줄지 않았다");
            yield return CloseFurniture();
        }

        // 마을에서 집의 문 앞으로 옮긴다. 넓힌 뒤라 넓힌 집이 떠야 한다.
        private IEnumerator EnterLargeHome()
        {
            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.HomeRegionId, FromFarmSpawnId), "집으로 옮기지 못했다");
            yield return null;
            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "집이 뜨지 않았다");
            Assert.AreEqual(PlayModeTestHelpers.HomeLargeWidth, World.CurrentRegion.WalkGrid.Width, "넓힌 집이 뜨지 않았다");
            Assert.AreEqual(_entry, PlayerCell, "문 앞에 서지 않았다");
        }

        // 넓히기의 줄을 살 수 있으면 버튼이 켜지고 값이 넉넉한 색이다. 살 수 없으면 버튼이 꺼지고 값이 모자람의 색이다.
        private void AssertExpansionAffordable(bool expected)
        {
            Assert.AreEqual(expected, FurnitureWindow.IsRowEnabled(ExpansionRow), "넓히기의 줄의 버튼이 켜져 있는가");
            Assert.AreEqual(!expected, FurnitureWindow.IsCostLacking(ExpansionRow, PriceSlot), "넓히기의 값이 모자람의 색인가");
        }

        private void AssertNotice(string expected)
        {
            Assert.IsTrue(Notice.IsVisible, "안내가 뜨지 않았다: " + expected);
            Assert.AreEqual(expected, Notice.Text);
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
    }
}
