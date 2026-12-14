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
    /// 입질 중의 찌와 느낌표, 첫날 마을의 채집물과 열두 칸 핫바, 아홉 줄짜리 정산을 PNG 로 남긴다.
    /// 사람이 색과 배치를 눈으로 확인할 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class WildCaptureTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string VillageRegionId = "Village";

        private const string CarrotCropId = "Carrot";
        private const string CarrotItemId = "Carrot";

        private const int LastSpringDay = 28;
        private const int MidMorningMinute = 600;

        // 가장 좁은 가로 화면(4:3)의 캡처 크기. 열두 칸의 핫바가 여기에 들어가야 한다.
        private const int NarrowCaptureWidth = 1000;
        private const int NarrowCaptureHeight = 750;

        // 씬의 채집물 그림의 수 (Foraging/Spot0 ~ Spot3). 날 1 의 Village 에는 네 자리에 전부 난다 (명세 6.4절).
        private const int SpotRendererCount = 4;

        // 아홉 줄짜리 정산의 준비: 그날 이미 수확한 수, 주운 자리의 수, 잡은 물고기의 수, 출하 상자의 당근.
        private const int HarvestedToday = 3;
        private const int ForagedToday = 2;
        private const int CaughtToday = 2;
        private const int BinnedCarrotCount = 4;
        private const int SummaryLineCount = 9;
        private const char LineBreak = '\n';

        // 당근이 다 자라는 데 걸리는 물 준 날의 수와 저장의 물 표시.
        private const int CarrotDays = 3;
        private const int Watered = 1;

        private const string FishingSectionId = "fishing";
        private const string ForageSectionId = "forage";
        private const string FarmSectionId = "farm";
        private const string EconomySectionId = "economy";

        private const string FishingBiteFileName = "m6b-fishing-bite.png";
        private const string VillageForageFileName = "m6b-village-forage.png";
        private const string VillageForageHotbarFileName = "m6b-village-forage-hotbar.png";
        private const string VillageForageNarrowFileName = "m6b-village-forage-hotbar-4x3.png";
        private const string NineLineSummaryFileName = "m6b-summary-nine-lines.png";

        // 테스트가 쓰는 칸. Vector2Int 는 const 가 될 수 없고 테스트는 static 필드를 두지 않으므로 인스턴스의 readonly 필드로 둔다.
        // Farm: 물가(풀)와 물의 가장자리, 흙 둘과 둘에 닿는 풀밭.
        private readonly Vector2Int _shore = new Vector2Int(19, 10);
        private readonly Vector2Int _waterEdge = new Vector2Int(19, 11);
        private readonly Vector2Int _firstSoil = new Vector2Int(5, 10);
        private readonly Vector2Int _secondSoil = new Vector2Int(6, 10);
        private readonly Vector2Int _besideSoils = new Vector2Int(6, 9);

        // Village: 자리 0 과 그 옆 (화면에 자리 0, 1, 2 가 든다), 자리 1, 가장 아랫줄의 자리 3 과 그 옆 (화면에 자리 2, 3 과 핫바가 든다).
        private readonly Vector2Int _spotZero = new Vector2Int(2, 19);
        private readonly Vector2Int _besideSpotZero = new Vector2Int(3, 19);
        private readonly Vector2Int _spotOne = new Vector2Int(21, 19);
        private readonly Vector2Int _besideSpotThree = new Vector2Int(30, 6);

        [UnityTest]
        public IEnumerator Capture_FishingBite_SavesShot()
        {
            string directory = RequireCaptureDirectory();

            // 낚시의 초는 테스트가 흘리므로 [정지] 다. 입질에서 멈춘 채로 찍는다.
            yield return LoadWild(
                true, FarmRegionId, _shore, SeededDay, SeededMinute,
                PlayModeTestHelpers.StarterInventoryJson(PlayModeTestHelpers.RodSlot));
            Assert.IsTrue(UseCell(_waterEdge), "물 칸의 동작이 받아들여지지 않았다");
            StartBite();
            yield return null;
            Assert.AreEqual(FishingPhase.Biting, Fishing.Phase, "찍기 전에 입질이 끝났다");
            Assert.IsTrue(Bobber.activeInHierarchy, "찍을 찌가 보이지 않는다");
            Assert.IsTrue(Alert.activeInHierarchy, "찍을 느낌표가 보이지 않는다");
            SaveShot(directory, FishingBiteFileName);
        }

        [UnityTest]
        public IEnumerator Capture_VillageForage_SavesShot()
        {
            string directory = RequireCaptureDirectory();

            // 진짜 새 게임의 가방이다 (끝 칸에 낚싯대). 마을은 한 화면에 다 들어가지 않으므로 고양이를 옮겨 가며 찍는다.
            yield return LoadWild(true, VillageRegionId, _besideSpotZero, SeededDay, SeededMinute, null);
            for (int i = 0; i < SpotRendererCount; i++)
            {
                Assert.IsTrue(SpotRenderer(i).gameObject.activeInHierarchy, "찍을 채집물이 보이지 않는다: " + i);
            }

            Assert.AreEqual(PlayModeTestHelpers.BagSlotCount, Bag.SlotCount, "찍을 핫바가 열두 칸이 아니다");
            yield return null;
            SaveShot(directory, VillageForageFileName);

            // 가장 아랫줄(y = 2)의 자리 옆. 채집물이 핫바의 판 위로 보여야 한다. 가장 좁은 화면으로도 찍는다.
            StandAt(_besideSpotThree);
            yield return null;
            SaveShot(directory, VillageForageHotbarFileName);
            SaveShot(directory, VillageForageNarrowFileName, NarrowCaptureWidth, NarrowCaptureHeight);
        }

        [UnityTest]
        public IEnumerator Capture_NineLineSummary_SavesShot()
        {
            string directory = RequireCaptureDirectory();

            // 봄의 마지막 날: 수확해 둔 것, 그 밤에 자라는 당근 둘(하나는 다 자라 남고 하나는 사라진다), 오늘 주운 두 자리,
            // 오늘 잡은 물고기 둘, 출하 상자의 당근. 강제 취침의 정산에 아홉 줄이 전부 나온다.
            yield return LoadWild(
                true,
                FarmRegionId,
                _besideSoils,
                LastSpringDay,
                MidMorningMinute,
                PlayModeTestHelpers.StarterBagJson(),
                FarmSectionId,
                PlayModeTestHelpers.FarmJson(
                    HarvestedToday,
                    Plot(_firstSoil, CarrotCropId, CarrotDays - 1, Watered),
                    Plot(_secondSoil, CarrotCropId, 1, Watered)),
                EconomySectionId,
                PlayModeTestHelpers.EconomyJson(0, PlayModeTestHelpers.SlotJson(CarrotItemId, BinnedCarrotCount)),
                ForageSectionId,
                PlayModeTestHelpers.ForageJson(
                    PlayModeTestHelpers.ForageSpotJson(VillageRegionId, _spotZero.x, _spotZero.y, LastSpringDay),
                    PlayModeTestHelpers.ForageSpotJson(VillageRegionId, _spotOne.x, _spotOne.y, LastSpringDay)),
                FishingSectionId,
                PlayModeTestHelpers.FishingJson(LastSpringDay, CaughtToday));
            Assert.AreEqual(ForagedToday, Forage.ForagedToday, "전제: 심은 저장의 주운 수");
            Assert.AreEqual(CaughtToday, Fishing.CaughtToday, "전제: 심은 저장의 잡은 수");

            yield return SleepToSummary();
            yield return null;
            Assert.AreEqual(
                SummaryLineCount, SummaryPanel.BodyText.Split(LineBreak).Length, "찍을 정산이 아홉 줄이 아니다: " + SummaryPanel.BodyText);
            SaveShot(directory, NineLineSummaryFileName);

            // 테스트가 연 패널은 버튼으로 닫는다.
            yield return DismissSummary();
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

        private static string Plot(Vector2Int cell, string cropId, int growthDays, int watered)
        {
            return PlayModeTestHelpers.PlotJson(FarmRegionId, cell.x, cell.y, cropId, growthDays, watered);
        }

        // UI 를 포함해 기본 크기로 찍는다.
        private static void SaveShot(string directory, string fileName)
        {
            SaveShot(directory, fileName, PlayModeTestHelpers.CaptureWidth, PlayModeTestHelpers.CaptureHeight);
        }

        private static void SaveShot(string directory, string fileName, int width, int height)
        {
            string path = Path.Combine(directory, fileName);
            PlayModeTestHelpers.Capture(path, true, width, height);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);
        }
    }
}
