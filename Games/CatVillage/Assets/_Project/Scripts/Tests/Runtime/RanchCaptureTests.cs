using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 줄 둘이 반쯤 찬 게시판 창과 완수한 창, 농장의 닫힌 문과 열린 문, 동물·하트·산출물이 보이는 목장을 PNG 로 남긴다.
    /// 사람이 색과 배치를 눈으로 확인할 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class RanchCaptureTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string QuestSectionId = "quest";

        private const string CatnipItemId = "Catnip";
        private const string CarrotItemId = "Carrot";

        private const string GateClosedTileName = "TILE_GateClosed";
        private const string PortalTileName = "TILE_Portal";

        // 의뢰의 줄 번호. 게시판 창의 줄 순서와 같다.
        private const int CatnipEntry = 0;
        private const int CarrotEntry = 1;

        // 게시판 창: 앞의 두 줄이 반쯤 찬 진행 (Catnip 5 / 10, Carrot 5 / 10). 재화는 한 번에 내므로 낸 재화는 0 이다.
        private const int HalfCatnip = 5;
        private const int HalfCarrot = 5;
        private const string HalfRowText = "5 / 10";
        private const string NoCoinsText = "0 / 500";

        // 동물은 셋이다: 닭 둘(0, 1)과 소 하나(2).
        private const int AnimalCount = 3;
        private const int FirstChicken = 0;
        private const int SecondChicken = 1;
        private const int Cow = 2;

        // 목장은 날 2 에 찍는다 (날 1 에 돌본 것의 산출물이 놓여 있는 첫날).
        private const int FirstDay = 1;
        private const int StartDay = 2;

        private const string QuestBoardFileName = "m7a-quest-board.png";
        private const string QuestBoardRestoredFileName = "m7a-quest-board-restored.png";
        private const string GateClosedFileName = "m7a-gate-closed.png";
        private const string GateOpenFileName = "m7a-gate-open.png";
        private const string RanchFileName = "m7a-ranch.png";
        private const string RanchMilkFileName = "m11b_s18_ranch_milk.png";

        // 테스트가 쓰는 칸. Vector2Int 는 const 가 될 수 없고 테스트는 static 필드를 두지 않으므로 인스턴스의 readonly 필드로 둔다.
        // Farm 의 큰길 동쪽 끝의 문과 그 앞. Ranch 의 길 위의 칸.
        private readonly Vector2Int _gate = new Vector2Int(29, 8);
        private readonly Vector2Int _besideGate = new Vector2Int(28, 8);
        private readonly Vector2Int _ranchRoad = new Vector2Int(5, 7);
        private readonly Vector2Int _besideMilk = new Vector2Int(15, 8);

        [UnityTest]
        public IEnumerator Capture_QuestBoard_SavesShot()
        {
            string directory = RequireCaptureDirectory();

            // 앞의 두 줄이 반쯤 찬 저장. 가방과 재화에는 남은 것이 전부 있어, Deliver 한 번에 완수된다.
            yield return LoadQuest(
                true,
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(CatnipItemId, PlayModeTestHelpers.QuestCatnip - HalfCatnip),
                    PlayModeTestHelpers.SlotJson(CarrotItemId, PlayModeTestHelpers.QuestCarrot - HalfCarrot),
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, PlayModeTestHelpers.QuestMinnow),
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CloverItemId, PlayModeTestHelpers.QuestClover)),
                PlayModeTestHelpers.QuestCoins,
                PlayModeTestHelpers.QuestJson(HalfCatnip, HalfCarrot, 0, 0, 0, 0));
            yield return OpenBoard();
            Assert.AreEqual(HalfRowText, Board.GetRowText(CatnipEntry), "찍을 창의 첫 줄이 반쯤 차 있지 않다");
            Assert.AreEqual(HalfRowText, Board.GetRowText(CarrotEntry), "찍을 창의 둘째 줄이 반쯤 차 있지 않다");
            Assert.AreEqual(NoCoinsText, Board.CoinsText, "찍을 창의 재화 줄");
            Assert.IsFalse(Board.IsCompletedShown, "완수 전인데 완수 표시가 떠 있다");
            Assert.IsTrue(BoardChild(DeliverButtonName).activeSelf, "완수 전인데 Deliver 가 꺼져 있다");
            SaveShot(directory, QuestBoardFileName);

            // 창의 Deliver 를 눌러 완수한다. 같은 자리의 Deliver 와 Restored! 가 함께 보이지 않는지 눈으로 본다.
            PlayModeTestHelpers.Click(Board, DeliverButtonName);
            yield return null;
            Assert.IsTrue(Quests.IsComplete, "남은 것을 전부 냈는데 완수되지 않았다");
            Assert.IsTrue(Board.IsCompletedShown, "완수했는데 완수 표시가 뜨지 않았다");
            Assert.IsFalse(BoardChild(DeliverButtonName).activeSelf, "완수했는데 Deliver 가 켜져 있다");
            SaveShot(directory, QuestBoardRestoredFileName);

            // 테스트가 연 창은 버튼으로 닫는다.
            yield return CloseBoard();
        }

        [UnityTest]
        public IEnumerator Capture_FarmGate_SavesShots()
        {
            string directory = RequireCaptureDirectory();

            // 새 게임의 농장: 문 앞에 서면 닫힌 문이 화면의 오른쪽 끝에 보인다.
            yield return LoadWild(true, FarmRegionId, _besideGate, FirstDay, SeededMinute, null);
            Assert.IsFalse(Ranch.IsOpen, "전제: 의뢰를 완수하지 않았다");
            Assert.AreEqual(GateClosedTileName, TerrainTileNameAt(ObstaclesLayerName, _gate), "찍을 문이 닫힌 문의 타일이 아니다");
            yield return null;
            SaveShot(directory, GateClosedFileName);

            // 같은 자리에서 의뢰를 완수한 저장을 다시 불러온다.
            yield return LoadWild(
                true,
                FarmRegionId,
                _besideGate,
                FirstDay,
                SeededMinute,
                null,
                QuestSectionId,
                PlayModeTestHelpers.CompletedQuestJson(FirstDay));
            Assert.IsTrue(Ranch.IsOpen, "의뢰를 완수한 저장인데 축사가 열리지 않았다");
            Assert.IsNull(TerrainTileNameAt(ObstaclesLayerName, _gate), "찍을 문에 장애물 타일이 남아 있다");
            Assert.AreEqual(PortalTileName, TerrainTileNameAt(GroundLayerName, _gate), "찍을 문이 열린 문의 타일이 아니다");
            yield return null;
            SaveShot(directory, GateOpenFileName);
        }

        [UnityTest]
        public IEnumerator Capture_Ranch_SavesShot()
        {
            string directory = RequireCaptureDirectory();

            // 날 1 에 첫 닭과 소를 돌본 저장이라 날 2 아침에 달걀과 우유가 놓여 있다. 둘째 닭은 오늘 돌봐 하트를 켠다.
            // 진짜 새 게임의 가방이다 (열두 칸, 끝 칸에 낚싯대).
            string tendedYesterday = PlayModeTestHelpers.RanchAnimalJson(FirstDay, 0, 0);
            yield return LoadRanch(
                true,
                _ranchRoad,
                StartDay,
                null,
                PlayModeTestHelpers.RanchJson(tendedYesterday, PlayModeTestHelpers.RanchAnimalJson(0, 0, 0), tendedYesterday));
            Assert.IsTrue(Ranch.IsOpen, "전제: 축사가 열려 있다");
            Assert.IsTrue(Ranch.Tend(SecondChicken), "둘째 닭을 돌보지 못했다");

            for (int i = 0; i < AnimalCount; i++)
            {
                Assert.IsTrue(AnimalObject(i).gameObject.activeInHierarchy, "찍을 동물이 보이지 않는다: " + i);
                Assert.AreEqual(i == SecondChicken, AnimalObject(i).IsHeartShown, "찍을 하트는 둘째 닭의 것 하나다: " + i);
                Assert.AreEqual(i != SecondChicken, ProductObject(i).gameObject.activeInHierarchy, "찍을 산출물은 첫 닭과 소의 것 둘이다: " + i);
            }

            Assert.IsTrue(Ranch.HasProduct(FirstChicken), "찍을 달걀이 없다");
            Assert.IsTrue(Ranch.HasProduct(Cow), "찍을 우유가 없다");
            Assert.AreEqual(PlayModeTestHelpers.BagSlotCount, Bag.SlotCount, "찍을 핫바가 열두 칸이 아니다");
            yield return null;
            SaveShot(directory, RanchFileName);

            // 우유는 소의 아래 칸에 놓인다. 그 곁에서 한 장 더 찍어 땅의 그림의 선을 본다 (M11b S18: 아이콘을 줄이지 않고 따로 그린 그림).
            StandFacing(_besideMilk, Vector2Int.right);
            yield return null;
            yield return null;
            SaveShot(directory, RanchMilkFileName);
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

        // UI 를 포함해 기본 크기로 찍는다.
        private static void SaveShot(string directory, string fileName)
        {
            string path = Path.Combine(directory, fileName);
            PlayModeTestHelpers.Capture(path, true);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);
        }
    }
}
