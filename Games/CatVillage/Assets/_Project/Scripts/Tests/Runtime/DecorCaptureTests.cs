using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 살 수 있는 줄과 꺼진 넓히기의 줄이 함께 보이는 가구 가게, 재료의 수가 든 작업대, 가구 여덟을 놓은 처음 집, 새 방을 꾸민 넓힌 집을 PNG 로 남긴다.
    /// 사람이 색과 배치를 눈으로 확인할 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class DecorCaptureTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string EconomySectionId = "economy";
        private const string CatnipItemId = "Catnip";

        // 가게의 줄. 가구 넷 다음이 집을 넓히는 줄이다.
        private const int ShopRowCount = 4;
        private const int ExpansionRow = ShopRowCount;
        private const int RowCountWithExpansion = ShopRowCount + 1;
        private const int PriceSlot = 0;

        // 가구 넷은 전부 살 수 있고 (가장 비싼 탁자가 300) 넓히기는 살 수 없는 재화.
        private const int ShopCoins = 400;

        // 작업대의 줄과 재료의 칸.
        private const int CatnipPillowRow = 0;
        private const int FishTankRow = 1;
        private const int RecipeCount = 4;
        private const int FirstCost = 0;
        private const int SecondCost = 1;

        // 작업대에 들고 가는 재료: 방석은 만들 수 있고 어항은 잔챙이가 모자라다.
        private const int CatnipCount = 6;
        private const int CloverCount = 4;
        private const int MinnowCount = 2;
        private const string EnoughCatnipText = "6/6";
        private const string EnoughCloverText = "4/4";
        private const string LackingMinnowText = "2/6";

        private const int BaseLevel = 0;
        private const int ExpandedLevel = 1;

        // 처음 집에 하나씩 놓는 가구의 수와, 넓힌 집의 새 방에 놓는 가구의 수.
        private const int HomePieceCount = 8;
        private const int NewRoomPieceCount = 4;

        private const string FurnitureShopFileName = "m9a-furniture-shop.png";
        private const string CraftFileName = "m9a-craft.png";
        private const string HomeFileName = "m9a-home.png";
        private const string ExpandedHomeFileName = "m9a-home-expanded.png";

        // 마을의 진열대 앞과 집의 작업대 앞. Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _besideStall = new Vector2Int(7, 16);
        private readonly Vector2Int _tableFront = new Vector2Int(2, 5);

        // 처음 집의 배치. 깔개는 밟는 가구라 고양이가 그 위에 선다.
        private readonly Vector2Int _chairCell = new Vector2Int(2, 2);
        private readonly Vector2Int _tableCell = new Vector2Int(3, 3);
        private readonly Vector2Int _plantPotCell = new Vector2Int(6, 2);
        private readonly Vector2Int _pillowCell = new Vector2Int(2, 4);
        private readonly Vector2Int _fishTankCell = new Vector2Int(6, 4);
        private readonly Vector2Int _lampCell = new Vector2Int(7, 1);
        private readonly Vector2Int _pineTreeCell = new Vector2Int(7, 5);
        private readonly Vector2Int _rugCell = new Vector2Int(4, 3);

        // 넓힌 집의 새 방의 배치와 고양이의 칸.
        private readonly Vector2Int _newRoomTableCell = new Vector2Int(9, 4);
        private readonly Vector2Int _newRoomChairCell = new Vector2Int(10, 4);
        private readonly Vector2Int _newRoomPineTreeCell = new Vector2Int(11, 5);
        private readonly Vector2Int _newRoomRugCell = new Vector2Int(9, 2);
        private readonly Vector2Int _newRoomCatCell = new Vector2Int(10, 2);

        [UnityTest]
        public IEnumerator Capture_FurnitureShop_WithPricesAndExpansionRow()
        {
            string directory = RequireCaptureDirectory();

            yield return LoadWild(
                true,
                VillageRegionId,
                _besideStall,
                SeededDay,
                SeededMinute,
                null,
                EconomySectionId,
                PlayModeTestHelpers.EconomyJson(ShopCoins));
            Assert.AreEqual(VillageRegionId, World.CurrentRegion.Id, "전제: 마을에서 시작한다");
            Assert.AreEqual(ShopCoins, Economy.Coins, "전제: 심은 재화");
            Assert.AreEqual(BaseLevel, Decor.HomeLevel, "전제: 처음 집이다");
            yield return OpenFurnitureShop();

            // 켜진 줄 넷과 꺼진 넓히기의 줄이 한 장에 함께 보여야 눈으로 볼 수 있다.
            Assert.AreEqual(RowCountWithExpansion, FurnitureWindow.RowCount, "찍을 가게의 줄이 다섯이 아니다");
            for (int row = 0; row < ShopRowCount; row++)
            {
                Assert.IsTrue(FurnitureWindow.IsRowEnabled(row), "찍을 가게에서 살 수 있는 줄의 버튼이 꺼져 있다: 줄 " + row);
                Assert.IsFalse(FurnitureWindow.IsCostLacking(row, PriceSlot), "찍을 가게에서 살 수 있는 줄의 값이 모자람의 색이다: 줄 " + row);
            }

            Assert.IsFalse(FurnitureWindow.IsRowEnabled(ExpansionRow), "찍을 가게에서 넓히기의 줄의 버튼이 켜져 있다");
            Assert.IsTrue(FurnitureWindow.IsCostLacking(ExpansionRow, PriceSlot), "찍을 가게에서 넓히기의 값이 모자람의 색이 아니다");

            SaveShot(directory, FurnitureShopFileName, true);

            // 테스트가 연 창은 버튼으로 닫는다.
            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Capture_CraftWindow_WithMaterialCounts()
        {
            string directory = RequireCaptureDirectory();

            yield return LoadHome(
                true,
                _tableFront,
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(CatnipItemId, CatnipCount),
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CloverItemId, CloverCount),
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, MinnowCount)));
            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "전제: 집에 있다");
            yield return OpenCraft();

            // 만들 수 있는 줄과, 재료가 모자라 붉은 수가 든 줄이 한 장에 함께 보여야 눈으로 볼 수 있다.
            Assert.AreEqual(RecipeCount, FurnitureWindow.RowCount, "찍을 작업대의 줄이 넷이 아니다");
            Assert.AreEqual(EnoughCatnipText, FurnitureWindow.GetCostText(CatnipPillowRow, FirstCost), "찍을 첫 줄의 첫 재료의 글자");
            Assert.AreEqual(EnoughCloverText, FurnitureWindow.GetCostText(CatnipPillowRow, SecondCost), "찍을 첫 줄의 둘째 재료의 글자");
            Assert.IsFalse(FurnitureWindow.IsCostLacking(CatnipPillowRow, FirstCost), "찍을 첫 줄의 첫 재료가 모자람의 색이다");
            Assert.IsFalse(FurnitureWindow.IsCostLacking(CatnipPillowRow, SecondCost), "찍을 첫 줄의 둘째 재료가 모자람의 색이다");
            Assert.IsTrue(FurnitureWindow.IsRowEnabled(CatnipPillowRow), "찍을 작업대에서 만들 수 있는 줄의 버튼이 꺼져 있다");
            Assert.AreEqual(LackingMinnowText, FurnitureWindow.GetCostText(FishTankRow, FirstCost), "찍을 둘째 줄의 첫 재료의 글자");
            Assert.IsTrue(FurnitureWindow.IsCostLacking(FishTankRow, FirstCost), "찍을 둘째 줄의 모자란 재료가 모자람의 색이 아니다");
            Assert.IsFalse(FurnitureWindow.IsRowEnabled(FishTankRow), "찍을 작업대에서 재료가 모자란 줄의 버튼이 켜져 있다");

            SaveShot(directory, CraftFileName, true);

            // 테스트가 연 창은 버튼으로 닫는다.
            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Capture_DecoratedHome_WithCatBetweenFurniture()
        {
            string directory = RequireCaptureDirectory();

            // 가구 여덟을 하나씩. 깔개는 마지막에 놓고 고양이를 그 위에 세운다.
            yield return LoadHome(
                true,
                _rugCell,
                null,
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(
                    BaseLevel,
                    Piece(PlayModeTestHelpers.ChairItemId, _chairCell),
                    Piece(PlayModeTestHelpers.TableItemId, _tableCell),
                    Piece(PlayModeTestHelpers.PlantPotItemId, _plantPotCell),
                    Piece(PlayModeTestHelpers.CatnipPillowItemId, _pillowCell),
                    Piece(PlayModeTestHelpers.FishTankItemId, _fishTankCell),
                    Piece(PlayModeTestHelpers.PumpkinLampItemId, _lampCell),
                    Piece(PlayModeTestHelpers.PineTreeItemId, _pineTreeCell),
                    Piece(PlayModeTestHelpers.RugItemId, _rugCell)));

            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "전제: 집에 있다");
            Assert.AreEqual(BaseLevel, Decor.HomeLevel, "전제: 처음 집이다");
            Assert.AreEqual(PlayModeTestHelpers.HomeWidth, World.CurrentRegion.WalkGrid.Width, "찍을 집의 폭이 처음 집의 것이 아니다");
            Assert.AreEqual(HomePieceCount, Decor.PieceCount, "찍을 집의 조각이 여덟이 아니다");
            AssertPiece(_chairCell, PlayModeTestHelpers.ChairItemId);
            AssertPiece(_tableCell, PlayModeTestHelpers.TableItemId);
            AssertPiece(_plantPotCell, PlayModeTestHelpers.PlantPotItemId);
            AssertPiece(_pillowCell, PlayModeTestHelpers.CatnipPillowItemId);
            AssertPiece(_fishTankCell, PlayModeTestHelpers.FishTankItemId);
            AssertPiece(_lampCell, PlayModeTestHelpers.PumpkinLampItemId);
            AssertPiece(_pineTreeCell, PlayModeTestHelpers.PineTreeItemId);
            AssertPiece(_rugCell, PlayModeTestHelpers.RugItemId);
            Assert.AreEqual(_rugCell, PlayerCell, "찍을 집에서 고양이가 깔개 위에 있지 않다");
            Assert.IsFalse(FurnitureWindow.IsOpen, "전제: 가구 창이 닫혀 있다");
            yield return null;
            SaveShot(directory, HomeFileName, true);
        }

        [UnityTest]
        public IEnumerator Capture_ExpandedHome_WithNewRoomFurnished()
        {
            string directory = RequireCaptureDirectory();

            // 넓힌 집의 저장으로 시작한다. 새 방에만 가구 넷을 놓고 고양이도 새 방에 세운다.
            yield return LoadHome(
                true,
                _newRoomCatCell,
                null,
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(
                    ExpandedLevel,
                    Piece(PlayModeTestHelpers.TableItemId, _newRoomTableCell),
                    Piece(PlayModeTestHelpers.ChairItemId, _newRoomChairCell),
                    Piece(PlayModeTestHelpers.PineTreeItemId, _newRoomPineTreeCell),
                    Piece(PlayModeTestHelpers.RugItemId, _newRoomRugCell)));

            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "전제: 집에 있다");
            Assert.AreEqual(ExpandedLevel, Decor.HomeLevel, "전제: 넓힌 집이다");
            Assert.AreEqual(PlayModeTestHelpers.HomeLargeWidth, World.CurrentRegion.WalkGrid.Width, "찍을 집의 폭이 넓힌 집의 것이 아니다");
            Assert.AreEqual(NewRoomPieceCount, Decor.PieceCount, "찍을 새 방의 조각이 넷이 아니다");
            AssertPiece(_newRoomTableCell, PlayModeTestHelpers.TableItemId);
            AssertPiece(_newRoomChairCell, PlayModeTestHelpers.ChairItemId);
            AssertPiece(_newRoomPineTreeCell, PlayModeTestHelpers.PineTreeItemId);
            AssertPiece(_newRoomRugCell, PlayModeTestHelpers.RugItemId);
            Assert.AreEqual(_newRoomCatCell, PlayerCell, "찍을 집에서 고양이가 새 방에 있지 않다");
            Assert.IsFalse(FurnitureWindow.IsOpen, "전제: 가구 창이 닫혀 있다");
            yield return null;
            SaveShot(directory, ExpandedHomeFileName, true);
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
    }
}
