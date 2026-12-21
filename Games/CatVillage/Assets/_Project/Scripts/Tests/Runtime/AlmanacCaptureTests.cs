using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 반만 채운 작물 탭 (그림·이름과 실루엣·??? 가 섞인다), 주민 탭 (호감도와 알아낸 선물), 다 채워 받을 수 있는 물고기 탭,
    /// 책장과 기념 가구가 놓인 집을 PNG 로 남긴다. 도감은 저장으로 심으므로 새 항목 알림은 찍히지 않는다.
    /// 사람이 색과 배치를 눈으로 확인할 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class AlmanacCaptureTests : SceneTestBase
    {
        private const string ResidentsSectionId = "residents";
        private const string CatnipItemId = "Catnip";
        private const string CarrotItemId = "Carrot";
        private const string PumpkinItemId = "Pumpkin";
        private const string TomatoItemId = "Tomato";
        private const string ClaimLabel = "Claim";

        // 창의 Claim 버튼의 이름과, 버튼의 색이 정지 색에 닿았다고 보는 채널마다의 차이.
        private const string ClaimButtonName = "ClaimButton";
        private const float ColorTolerance = 0.001f;

        // 작물 탭의 칸: 0 Catnip, 1 Carrot, 2 Pumpkin, 3 Tomato, 4 Radish, 5 Cabbage. 셋을 알고 셋은 모른다.
        private const int CropCount = 6;
        private const int CatnipCell = 0;
        private const int CarrotCell = 1;
        private const int PumpkinCell = 2;
        private const int TomatoCell = 3;
        private const int RadishCell = 4;
        private const int CabbageCell = 5;
        private const string HalfProgress = "3/6";

        // 주민 탭의 칸과, Mochi 의 표시 (좋아하는 선물 열) 가운데 알아낸 앞의 넷: Pumpkin, Pudding, Carrot, Tomato.
        private const int MochiCell = 0;
        private const int NabiCell = 1;
        private const int KkamiCell = 2;
        private const int MochiMarkCount = 10;
        private const int MochiKnownMarkCount = 4;
        private const int NabiMarkCount = 8;

        // 호감도 250 점은 2 단계다. 만나기만 한 주민은 0 단계다.
        private const int LevelTwoPoints = 250;
        private const string LevelTwoDetail = "Friendship 2/5";
        private const string LevelZeroDetail = "Friendship 0/5";
        private const int FirstDay = 1;
        private const int NoDay = 0;

        // Mochi 와 Nabi 를 만났고 (2) Mochi 의 선물 넷을 안다 (4). 채울 것은 주민 셋과 좋아하는 선물 스물여섯이다.
        private const string NeighborProgress = "6/29";

        // 물고기 탭의 칸의 수.
        private const int FishCount = 5;
        private const string FishProgress = "5/5";

        // 처음 집과 거기 놓는 조각의 수 (기념 가구 하나).
        private const int BaseLevel = 0;
        private const int HomePieceCount = 1;

        private const string ItemsFileName = "m9c-almanac-items.png";
        private const string NeighborsFileName = "m9c-almanac-neighbors.png";
        private const string ClaimFileName = "m9c-almanac-claim.png";
        private const string PetsFileName = "m11c-s20-almanac-pets.png";

        // 하트 둘의 친밀도 (하트 하나에 4).
        private const int TwoHeartBond = 8;
        private const string HomeFileName = "m9c-home-bookshelf.png";

        // 고양이가 서는 칸, 그 옆의 기념 가구를 놓는 칸, 북쪽 벽의 책장. Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _homeFloor = new Vector2Int(4, 3);
        private readonly Vector2Int _trophyCell = new Vector2Int(5, 3);
        private readonly Vector2Int _bookshelf = new Vector2Int(3, 6);

        [UnityTest]
        public IEnumerator Capture_ItemsTab_HalfFilled()
        {
            string directory = RequireCaptureDirectory();

            yield return LoadHome(
                true,
                _homeFloor,
                null,
                PlayModeTestHelpers.AlmanacSectionId,
                PlayModeTestHelpers.AlmanacJson(new[] { CatnipItemId, CarrotItemId, TomatoItemId }));
            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "전제: 집에 있다");

            yield return OpenAlmanac();

            // 제 색의 그림·이름과 검은 실루엣·??? 가 한 장에 섞여 있어야 눈으로 견줄 수 있다.
            Assert.AreEqual(PlayModeTestHelpers.CropsTab, AlmanacWindow.SelectedTab, "찍을 탭이 작물 탭이 아니다");
            Assert.AreEqual(CropCount, AlmanacWindow.CellCount, "찍을 작물의 칸의 수");
            AssertCell(CatnipCell, CatnipItemId, true);
            AssertCell(CarrotCell, CarrotItemId, true);
            AssertCell(PumpkinCell, PlayModeTestHelpers.UnknownName, false);
            AssertCell(TomatoCell, TomatoItemId, true);
            AssertCell(RadishCell, PlayModeTestHelpers.UnknownName, false);
            AssertCell(CabbageCell, PlayModeTestHelpers.UnknownName, false);
            for (int cell = 0; cell < CropCount; cell++)
            {
                Assert.IsTrue(AlmanacWindow.GetCellSprite(cell) != null, "찍을 칸에 그림이 없다: " + Text(cell));
            }

            AssertProgress(HalfProgress);
            AssertClaim(AlmanacClaimState.Locked, false);
            Assert.IsFalse(AlmanacWindow.IsTrophyKnown, "덜 찬 분류의 기념 가구가 실루엣이 아니다");
            Assert.IsFalse(Notice.IsVisible, "찍을 창 위에 안내가 떠 있다");

            SaveShot(directory, ItemsFileName, true);
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Capture_NeighborsTab()
        {
            string directory = RequireCaptureDirectory();

            // Mochi 는 250 점에 선물 넷을 알아냈고, Nabi 는 첫날 말만 걸었고, Kkami 는 만난 적이 없다.
            yield return LoadHome(
                true,
                _homeFloor,
                null,
                ResidentsSectionId,
                PlayModeTestHelpers.ResidentsJson(
                    PlayModeTestHelpers.ResidentJson(MochiId, LevelTwoPoints, FirstDay, FirstDay),
                    PlayModeTestHelpers.ResidentJson(NabiId, 0, FirstDay, NoDay)),
                PlayModeTestHelpers.AlmanacSectionId,
                PlayModeTestHelpers.AlmanacJson(
                    new string[0],
                    PlayModeTestHelpers.AlmanacGiftJson(MochiId, PumpkinItemId),
                    PlayModeTestHelpers.AlmanacGiftJson(MochiId, PlayModeTestHelpers.PuddingItemId),
                    PlayModeTestHelpers.AlmanacGiftJson(MochiId, CarrotItemId),
                    PlayModeTestHelpers.AlmanacGiftJson(MochiId, TomatoItemId)));
            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "전제: 집에 있다");

            yield return OpenAlmanac();
            yield return ClickAlmanacTab(PlayModeTestHelpers.NeighborsTab);

            // 호감도가 적힌 주민, 만나기만 한 주민, ??? 인 주민과 제 색·실루엣의 선물 표시가 한 장에 함께 보여야 한다.
            Assert.AreEqual(PlayModeTestHelpers.NeighborsTab, AlmanacWindow.SelectedTab, "찍을 탭이 주민 탭이 아니다");
            AssertCell(MochiCell, MochiId, true);
            Assert.AreEqual(LevelTwoDetail, AlmanacWindow.GetCellDetail(MochiCell), "찍을 Mochi 의 호감도");
            Assert.AreEqual(MochiMarkCount, AlmanacWindow.GetMarkCount(MochiCell), "찍을 Mochi 의 표시의 수");
            for (int mark = 0; mark < MochiMarkCount; mark++)
            {
                Assert.AreEqual(
                    mark < MochiKnownMarkCount,
                    AlmanacWindow.IsMarkKnown(MochiCell, mark),
                    "찍을 Mochi 의 표시를 아는가: " + Text(mark));
            }

            Assert.IsTrue(Almanac.IsGiftKnown(MochiId, PumpkinItemId), "심은 선물을 주인이 모른다: Pumpkin");
            Assert.IsTrue(
                Almanac.IsGiftKnown(MochiId, PlayModeTestHelpers.PuddingItemId), "심은 선물을 주인이 모른다: Pudding");
            Assert.IsTrue(Almanac.IsGiftKnown(MochiId, CarrotItemId), "심은 선물을 주인이 모른다: Carrot");
            Assert.IsTrue(Almanac.IsGiftKnown(MochiId, TomatoItemId), "심은 선물을 주인이 모른다: Tomato");

            AssertCell(NabiCell, NabiId, true);
            Assert.AreEqual(LevelZeroDetail, AlmanacWindow.GetCellDetail(NabiCell), "찍을 Nabi 의 호감도");
            for (int mark = 0; mark < NabiMarkCount; mark++)
            {
                Assert.IsFalse(AlmanacWindow.IsMarkKnown(NabiCell, mark), "만나기만 한 Nabi 의 표시를 안다: " + Text(mark));
            }

            AssertCell(KkamiCell, PlayModeTestHelpers.UnknownName, false);
            Assert.IsEmpty(AlmanacWindow.GetCellDetail(KkamiCell), "모르는 Kkami 의 자세한 줄");
            AssertProgress(NeighborProgress);
            Assert.IsFalse(Notice.IsVisible, "찍을 창 위에 안내가 떠 있다");

            yield return WaitForClaimColorSettled();
            SaveShot(directory, NeighborsFileName, true);
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Capture_PetsTab()
        {
            string directory = RequireCaptureDirectory();

            // 참새와 수달은 친구고 다람쥐는 아직 모른다: 칸의 UI 그림 (M11c S20) 이 제 색과 실루엣으로 함께 보인다.
            yield return LoadHome(
                true,
                _homeFloor,
                null,
                PlayModeTestHelpers.PetsSectionId,
                PlayModeTestHelpers.PetsJson(
                    null,
                    PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, TwoHeartBond, NoDay),
                    PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.OtterPetId, TwoHeartBond, NoDay)));
            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "전제: 집에 있다");

            yield return OpenAlmanac();
            yield return ClickAlmanacTab(PlayModeTestHelpers.PetsTab);
            Assert.AreEqual(PlayModeTestHelpers.PetsTab, AlmanacWindow.SelectedTab, "찍을 탭이 애완동물 탭이 아니다");
            Assert.IsTrue(AlmanacWindow.IsCellKnown(0), "찍을 참새를 모른다");
            Assert.IsFalse(AlmanacWindow.IsCellKnown(1), "찍을 다람쥐를 안다");
            Assert.IsTrue(AlmanacWindow.IsCellKnown(2), "찍을 수달을 모른다");

            yield return WaitForClaimColorSettled();
            SaveShot(directory, PetsFileName, true);
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Capture_ClaimReady()
        {
            string directory = RequireCaptureDirectory();

            yield return LoadHome(
                true,
                _homeFloor,
                null,
                PlayModeTestHelpers.AlmanacSectionId,
                PlayModeTestHelpers.AlmanacJson(PlayModeTestHelpers.AlmanacTabItemIds(PlayModeTestHelpers.FishTab)));
            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "전제: 집에 있다");

            yield return OpenAlmanac();
            yield return ClickAlmanacTab(PlayModeTestHelpers.FishTab);

            // 다 찬 칸과 제 색으로 드러난 기념 가구, 켜진 Claim 버튼이 한 장에 함께 보여야 한다.
            Assert.AreEqual(PlayModeTestHelpers.FishTab, AlmanacWindow.SelectedTab, "찍을 탭이 물고기 탭이 아니다");
            Assert.AreEqual(FishCount, AlmanacWindow.CellCount, "찍을 물고기의 칸의 수");
            for (int cell = 0; cell < FishCount; cell++)
            {
                Assert.IsTrue(AlmanacWindow.IsCellKnown(cell), "찍을 물고기의 칸을 모른다: " + Text(cell));
                Assert.AreEqual(Color.white, AlmanacWindow.GetCellColor(cell), "찍을 물고기의 그림이 제 색이 아니다: " + Text(cell));
            }

            AssertProgress(FishProgress);
            Assert.IsTrue(Almanac.IsComplete(PlayModeTestHelpers.FishTab), "찍을 분류가 다 차지 않았다");
            AssertClaim(AlmanacClaimState.Ready, true);
            Assert.IsTrue(AlmanacWindow.IsTrophyKnown, "다 찬 분류의 기념 가구가 드러나지 않았다");
            Assert.AreEqual(Color.white, AlmanacWindow.TrophyColor, "다 찬 분류의 기념 가구가 제 색이 아니다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.TrophyFishItemId), "누르기 전에 받았다");
            Assert.IsFalse(Notice.IsVisible, "찍을 창 위에 안내가 떠 있다");

            // 탭을 바꾸며 켜진 Claim 은 꺼진 색에서 켜진 색으로 실제 시간에 걸쳐 바뀐다. 다 바뀐 뒤에 찍는다.
            yield return WaitForClaimColorSettled();
            Assert.IsTrue(
                IsNear(FindClaimButton().targetGraphic.canvasRenderer.GetColor(), Color.white), "찍을 Claim 버튼이 켜진 색이 아니다");
            SaveShot(directory, ClaimFileName, true);
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Capture_HomeWithBookshelfAndTrophy()
        {
            string directory = RequireCaptureDirectory();

            // 작물을 다 채워 받은 기념 가구를 고양이 옆에 놓아 둔 집. 책장과 가구가 벽·바닥과 구분되는지 보므로 UI 없이 찍는다.
            yield return LoadHome(
                true,
                _homeFloor,
                null,
                PlayModeTestHelpers.AlmanacSectionId,
                PlayModeTestHelpers.AlmanacJson(PlayModeTestHelpers.AlmanacTabItemIds(PlayModeTestHelpers.CropsTab)),
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(
                    BaseLevel,
                    PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.TrophyCropsItemId, _trophyCell.x, _trophyCell.y)));

            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "전제: 집에 있다");
            Assert.AreEqual(BaseLevel, Decor.HomeLevel, "전제: 처음 집이다");
            Assert.AreEqual(_homeFloor, PlayerCell, "찍을 집에서 고양이가 심은 칸에 있지 않다");
            Assert.IsTrue(
                World.CurrentRegion.TryGetInteractableAt(_bookshelf, out Interactable bookshelf), "찍을 책장이 북쪽 벽의 칸에 없다");
            Assert.IsTrue(bookshelf.gameObject.activeInHierarchy, "찍을 책장이 보이지 않는다");
            Assert.AreEqual(HomePieceCount, Decor.PieceCount, "찍을 집의 조각이 하나가 아니다");
            AssertPiece(_trophyCell, PlayModeTestHelpers.TrophyCropsItemId);
            Assert.IsTrue(Almanac.IsOwned(PlayModeTestHelpers.TrophyCropsItemId), "집에 놓은 기념 가구를 주인이 가진 것으로 보지 않는다");
            Assert.IsFalse(AlmanacWindow.IsOpen, "전제: 도감 창이 닫혀 있다");
            yield return null;
            SaveShot(directory, HomeFileName, false);
        }

        // 창의 Claim 버튼. 꺼져 있어도 찾는다.
        private Button FindClaimButton()
        {
            Button[] buttons = AlmanacWindow.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i].name == ClaimButtonName)
                {
                    return buttons[i];
                }
            }

            Assert.Fail(AlmanacWindow.name + " 아래에 버튼이 없다: " + ClaimButtonName);
            return null;
        }

        // 탭을 바꾼 뒤 Claim 버튼의 색 전환(실제 시간으로 흐른다)이 끝날 때까지 기다린다: 켜진 버튼은 normalColor, 꺼진 버튼은 disabledColor.
        // 버튼이 보이지 않는 탭이거나 색으로 바뀌는 버튼이 아니면 기다릴 것이 없다.
        private IEnumerator WaitForClaimColorSettled()
        {
            Button claim = FindClaimButton();

            // UI 키트의 버튼(M10b S5)은 그림 바꾸기라 기다릴 색 전환이 없다.
            if (!claim.gameObject.activeInHierarchy || claim.transition != Selectable.Transition.ColorTint)
            {
                yield break;
            }

            ColorBlock colors = claim.colors;
            Color settled = (claim.interactable ? colors.normalColor : colors.disabledColor) * colors.colorMultiplier;
            CanvasRenderer renderer = claim.targetGraphic.canvasRenderer;
            yield return PlayModeTestHelpers.WaitUntil(
                () => IsNear(renderer.GetColor(), settled), "Claim 버튼의 색 전환이 끝남");
        }

        private static bool IsNear(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) <= ColorTolerance
                && Mathf.Abs(a.g - b.g) <= ColorTolerance
                && Mathf.Abs(a.b - b.b) <= ColorTolerance
                && Mathf.Abs(a.a - b.a) <= ColorTolerance;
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

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        // 창과 주인이 같은 답을 내는지 함께 본다: 받기의 상태, 버튼이 켜졌는가, 버튼의 글자.
        private void AssertClaim(AlmanacClaimState expectedState, bool isEnabled)
        {
            Assert.AreEqual(expectedState, AlmanacWindow.ClaimState, "창의 받기의 상태");
            Assert.AreEqual(expectedState, Almanac.GetClaimState(AlmanacWindow.SelectedTab), "주인의 받기의 상태");
            Assert.AreEqual(isEnabled, AlmanacWindow.IsClaimEnabled, "받기 버튼이 켜졌는가");
            Assert.AreEqual(ClaimLabel, AlmanacWindow.ClaimText, "받기 버튼의 글자");
        }
    }
}
