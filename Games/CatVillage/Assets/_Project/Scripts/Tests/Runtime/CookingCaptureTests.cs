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
    /// 만들 수 있는 줄과 없는 줄, 먹을 수 있는 줄과 없는 줄이 섞인 요리 창, 집의 북쪽 벽의 화덕, 요리를 먹은 뒤의 먹은 표시를 PNG 로 남긴다.
    /// 사람이 색과 배치를 눈으로 확인할 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class CookingCaptureTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string CatnipItemId = "Catnip";

        // 요리 창의 줄은 여덟이다: 0 FishSkewer, 1 Salad, 2 HotPot, 3 Pudding, 4 CatnipCookie, 5 CarrotCake, 6 CheeseOmelet, 7 EggSalad.
        private const int RecipeCount = 8;
        private const int FishSkewerRow = 0;
        private const int PuddingRow = 3;
        private const int CatnipCookieRow = 4;

        // 요리 창의 가방: 줄 0·3·4 의 재료는 다 있고 나머지 줄의 재료는 모자란다. 요리는 줄 0 의 것 하나만 들어 그 줄의 Eat 만 켜진다.
        private const int CarriedMinnow = 5;
        private const int CarriedCatnip = 2;
        private const int CarriedClover = 1;
        private const int CarriedEgg = 1;
        private const int CarriedMilk = 1;

        // 먹은 표시: 가방에 넣어 두는 요리의 수.
        private const int CarriedSkewers = 2;

        private const string KitchenFileName = "m7b-kitchen.png";
        private const string HomeStoveFileName = "m7b-home-stove.png";
        private const string FedFileName = "m7b-fed.png";

        // 테스트가 쓰는 칸. Vector2Int 는 const 가 될 수 없고 테스트는 static 필드를 두지 않으므로 인스턴스의 readonly 필드로 둔다.
        // Home: 북쪽 벽의 화덕과 그 바로 아래의 칸. Village: 스폰 Start.
        private readonly Vector2Int _stove = new Vector2Int(6, 6);
        private readonly Vector2Int _besideStove = new Vector2Int(6, 5);
        private readonly Vector2Int _villageStart = new Vector2Int(7, 2);

        [UnityTest]
        public IEnumerator Capture_Kitchen_SavesShot()
        {
            string directory = RequireCaptureDirectory();

            yield return LoadKitchen(true, PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, CarriedMinnow),
                PlayModeTestHelpers.SlotJson(CatnipItemId, CarriedCatnip),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CloverItemId, CarriedClover),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, CarriedEgg),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, CarriedMilk),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.FishSkewerItemId, 1)));
            yield return OpenKitchen();

            // 만들 수 있는 줄과 없는 줄이 한 장에 함께 보여야 눈으로 구분되는지 볼 수 있다.
            Assert.AreEqual(RecipeCount, Kitchen.RowCount, "찍을 창의 줄이 여덟이 아니다");
            for (int row = 0; row < RecipeCount; row++)
            {
                bool isCookable = row == FishSkewerRow || row == PuddingRow || row == CatnipCookieRow;
                Assert.IsTrue(KitchenRow(row).activeSelf, "찍을 줄이 꺼져 있다: " + row);
                Assert.AreEqual(isCookable, Kitchen.IsRowCookable(row), "찍을 줄의 Cook 이 켜져 있는가: " + row);
                Assert.AreEqual(row == FishSkewerRow, Kitchen.IsRowEatable(row), "찍을 줄의 Eat 이 켜져 있는가: " + row);
            }

            SaveShot(directory, KitchenFileName, true);

            // 테스트가 연 창은 버튼으로 닫는다.
            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator Capture_HomeStove_SavesShot()
        {
            string directory = RequireCaptureDirectory();

            // 진짜 새 게임의 가방으로 화덕 바로 아래에 선다. 화덕이 벽·침대와 구분되는지 보므로 UI 없이 찍는다.
            yield return LoadWild(true, PlayModeTestHelpers.HomeRegionId, _besideStove, SeededDay, SeededMinute, null);
            Assert.AreEqual(_besideStove, PlayerCell, "전제: 고양이가 화덕 바로 아래에 있다");
            Assert.IsTrue(
                World.CurrentRegion.TryGetInteractableAt(_stove, out Interactable stove), "찍을 화덕이 북쪽 벽의 칸에 없다");
            Assert.IsTrue(stove.gameObject.activeInHierarchy, "찍을 화덕이 보이지 않는다");
            yield return null;
            SaveShot(directory, HomeStoveFileName, false);
        }

        [UnityTest]
        public IEnumerator Capture_FedHud_SavesShot()
        {
            string directory = RequireCaptureDirectory();

            // 마을의 스폰에서 요리를 고른 채 자기 칸을 탭해 먹는다. 먹은 표시는 HUD 라 UI 를 포함해 찍는다.
            yield return LoadWild(
                true, VillageRegionId, _villageStart, SeededDay, SeededMinute,
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.FishSkewerItemId, CarriedSkewers)));
            SelectItem(PlayModeTestHelpers.FishSkewerItemId);
            Assert.IsFalse(FedDisplay.IsShown, "전제: 먹기 전인데 먹은 표시가 켜져 있다");

            Assert.IsTrue(UseOwnCell(), "자기 칸의 동작이 받아들여지지 않았다");
            Assert.AreEqual(CarriedSkewers - 1, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "요리가 하나 줄지 않았다");
            Assert.IsTrue(FedDisplay.IsShown, "찍을 먹은 표시가 꺼져 있다");
            yield return null;
            SaveShot(directory, FedFileName, true);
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
    }
}
