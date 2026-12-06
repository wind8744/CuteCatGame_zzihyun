using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 도감 창이 보여 주는 것을 Game 씬에서 확인한다: 제목과 탭, 탭마다의 칸과 진행, 모르는 칸의 "???" 와 검은 실루엣, 아는 칸의 이름과 제 색.
    /// 창은 열 때마다 첫 탭에서 시작한다. 닫혀 있을 때의 요청, 범위 밖의 요청, 꺼진 탭의 클릭은 아무것도 바꾸지 않는다.
    /// 기록은 "almanac" 섹션으로 심는다. 탭은 버튼의 클릭으로 넘기고, 가드를 보는 요청만 버스로 직접 낸다.
    /// "탭마다"는 물건의 분류 여섯만 돈다. 전부 [정지] 다.
    /// </summary>
    public sealed class AlmanacWindowTests : SceneTestBase
    {
        private const string TitleText = "Almanac";
        private const string CarrotItemId = "Carrot";
        private const string TomatoItemId = "Tomato";

        // 켜져 있는 탭의 수. 물건의 분류 여섯에 애완동물과 주민이다.
        private const int TabCount = 8;

        // 요리 탭에서 CatnipCookie 의 칸.
        private const int CatnipCookieCell = 4;

        // 꺼진 탭의 클릭을 볼 때 남겨 두는 탭의 수와 누르는 (꺼진) 탭의 버튼.
        private const int ShrunkTabCount = 2;
        private const string HiddenTabButtonName = "Tab4";

        // 범위 밖의 탭 번호.
        private const int NegativeTab = -1;
        private const int FarTab = 99;

        private readonly Vector2Int _homeFloor = new Vector2Int(4, 3);

        [UnityTest]
        public IEnumerator Open_ShowsTitleTabsAndFirstTab()
        {
            yield return LoadHome(true, _homeFloor, null);
            string[] titles = { "Crops", "Fish", "Forage", "Ranch", "Dishes", "Furniture" };

            yield return OpenAlmanac();

            Assert.AreEqual(TitleText, AlmanacWindow.TitleText, "창의 제목");
            Assert.AreEqual(TabCount, AlmanacWindow.TabCount, "켜진 탭의 수");
            for (int tab = 0; tab < PlayModeTestHelpers.AlmanacItemTabCount; tab++)
            {
                Assert.AreEqual(titles[tab], AlmanacWindow.GetTabText(tab), "탭의 글자: " + Text(tab));
            }

            Assert.AreEqual(PlayModeTestHelpers.CropsTab, AlmanacWindow.SelectedTab, "처음 고른 탭");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Open_AlwaysStartsOnFirstTab()
        {
            yield return LoadHome(true, _homeFloor, null);
            yield return OpenAlmanac();
            yield return ClickAlmanacTab(PlayModeTestHelpers.RanchTab);
            Assert.AreEqual(PlayModeTestHelpers.RanchTab, AlmanacWindow.SelectedTab, "전제: 탭이 넘어갔다");
            yield return CloseAlmanac();

            yield return OpenAlmanac();

            // 마지막 탭을 기억하지 않는다.
            Assert.AreEqual(PlayModeTestHelpers.CropsTab, AlmanacWindow.SelectedTab, "다시 연 창이 첫 탭이 아니다");
            Assert.AreEqual(
                PlayModeTestHelpers.AlmanacTabItemIds(PlayModeTestHelpers.CropsTab).Length, AlmanacWindow.CellCount, "첫 탭의 칸의 수");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Tab_Click_ShowsThatCategory()
        {
            yield return LoadHome(true, _homeFloor, null);
            int[] cellCounts = { 6, 5, 6, 2, 6, 8 };
            yield return OpenAlmanac();

            for (int tab = 0; tab < PlayModeTestHelpers.AlmanacItemTabCount; tab++)
            {
                yield return ClickAlmanacTab(tab);

                Assert.AreEqual(tab, AlmanacWindow.SelectedTab, "누른 탭이 골라지지 않았다");
                Assert.AreEqual(cellCounts[tab], AlmanacWindow.CellCount, "탭의 칸의 수: " + Text(tab));
            }

            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Cells_Unknown_ShowQuestionMarksAndSilhouette()
        {
            yield return LoadHome(true, _homeFloor, null);
            AlmanacCategory crops = AlmanacData.GetCategory(PlayModeTestHelpers.CropsTab);

            yield return OpenAlmanac();

            Assert.AreEqual(crops.ItemCount, AlmanacWindow.CellCount, "작물 탭의 칸의 수");
            for (int cell = 0; cell < crops.ItemCount; cell++)
            {
                // 모르는 칸은 그 물건의 그림을 검게 칠한 실루엣이다. 알파가 1 이어야 비치지 않는다.
                AssertCell(cell, PlayModeTestHelpers.UnknownName, false);
                Assert.IsTrue(crops.GetItem(cell).Icon != null, "전제: 물건에 그림이 있다");
                Assert.IsTrue(AlmanacWindow.GetCellSprite(cell) == crops.GetItem(cell).Icon, "모르는 칸의 그림이 그 물건의 것이 아니다: " + Text(cell));
                Color color = AlmanacWindow.GetCellColor(cell);
                Assert.AreEqual(new Color(0f, 0f, 0f, 1f), color, "모르는 칸의 색이 검정이 아니다: " + Text(cell));
                Assert.AreEqual(1f, color.a, "실루엣의 알파가 1 이 아니다: " + Text(cell));
            }

            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Cells_Known_ShowFormattedNameAndColor()
        {
            yield return LoadHome(
                true,
                _homeFloor,
                null,
                PlayModeTestHelpers.AlmanacSectionId,
                PlayModeTestHelpers.AlmanacJson(new[] { PlayModeTestHelpers.CatnipCookieItemId }));
            string[] dishes = PlayModeTestHelpers.AlmanacTabItemIds(PlayModeTestHelpers.DishesTab);
            Assert.AreEqual(PlayModeTestHelpers.CatnipCookieItemId, dishes[CatnipCookieCell], "전제: 요리 탭의 그 칸이 CatnipCookie 다");

            yield return OpenAlmanac();
            yield return ClickAlmanacTab(PlayModeTestHelpers.DishesTab);

            Assert.AreEqual(Color.white, AlmanacWindow.GetCellColor(CatnipCookieCell), "아는 칸의 그림이 제 색이 아니다");
            for (int cell = 0; cell < dishes.Length; cell++)
            {
                if (cell == CatnipCookieCell)
                {
                    AssertCell(cell, "Catnip Cookie", true);
                }
                else
                {
                    AssertCell(cell, PlayModeTestHelpers.UnknownName, false);
                }
            }

            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Cells_Order_MatchesSettings()
        {
            yield return LoadHome(
                true, _homeFloor, null, PlayModeTestHelpers.AlmanacSectionId, PlayModeTestHelpers.AllAlmanacItemsJson());
            yield return OpenAlmanac();

            for (int tab = 0; tab < PlayModeTestHelpers.AlmanacItemTabCount; tab++)
            {
                yield return ClickAlmanacTab(tab);
                AlmanacCategory category = AlmanacData.GetCategory(tab);
                string[] expected = PlayModeTestHelpers.AlmanacTabItemIds(tab);

                Assert.AreEqual(expected.Length, category.ItemCount, "에셋의 칸의 수: " + Text(tab));
                Assert.AreEqual(expected.Length, AlmanacWindow.CellCount, "창의 칸의 수: " + Text(tab));
                for (int cell = 0; cell < expected.Length; cell++)
                {
                    string id = category.GetItem(cell).Id;
                    Assert.AreEqual(expected[cell], id, "에셋의 칸의 순서: " + Text(tab) + "/" + Text(cell));
                    AssertCell(cell, AlmanacPanel.FormatName(id), true);
                }

                AssertProgress(AlmanacPanel.FormatProgress(expected.Length, expected.Length));
            }

            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Progress_CountsKnownOverTotal()
        {
            yield return LoadHome(
                true,
                _homeFloor,
                null,
                PlayModeTestHelpers.AlmanacSectionId,
                PlayModeTestHelpers.AlmanacJson(new[] { CarrotItemId, TomatoItemId }));

            yield return OpenAlmanac();

            AssertProgress("2/6");
            Assert.AreEqual(2, Almanac.GetProgress(PlayModeTestHelpers.CropsTab), "주인이 센 작물의 진행");
            yield return ClickAlmanacTab(PlayModeTestHelpers.FishTab);
            AssertProgress("0/5");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Progress_FullCategory_ShowsAll()
        {
            yield return LoadHome(
                true,
                _homeFloor,
                null,
                PlayModeTestHelpers.AlmanacSectionId,
                PlayModeTestHelpers.AlmanacJson(PlayModeTestHelpers.AlmanacTabItemIds(PlayModeTestHelpers.RanchTab)));

            yield return OpenAlmanac();
            yield return ClickAlmanacTab(PlayModeTestHelpers.RanchTab);

            AssertProgress("2/2");
            Assert.IsTrue(Almanac.IsComplete(PlayModeTestHelpers.RanchTab), "다 채운 분류가 완성이 아니다");
            Assert.IsFalse(Almanac.IsComplete(PlayModeTestHelpers.CropsTab), "비어 있는 분류가 완성이다");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator ItemCells_HaveNoMarksOrDetail()
        {
            // 작물은 전부 알고 나머지는 모른다. 아는 칸도 모르는 칸도 표시와 자세한 줄이 없다.
            yield return LoadHome(
                true,
                _homeFloor,
                null,
                PlayModeTestHelpers.AlmanacSectionId,
                PlayModeTestHelpers.AlmanacJson(PlayModeTestHelpers.AlmanacTabItemIds(PlayModeTestHelpers.CropsTab)));
            yield return OpenAlmanac();
            Assert.IsTrue(AlmanacWindow.IsCellKnown(0), "전제: 작물 탭의 칸을 안다");

            for (int tab = 0; tab < PlayModeTestHelpers.AlmanacItemTabCount; tab++)
            {
                yield return ClickAlmanacTab(tab);
                Assert.Greater(AlmanacWindow.CellCount, 0, "탭에 칸이 없다: " + Text(tab));
                for (int cell = 0; cell < AlmanacWindow.CellCount; cell++)
                {
                    string where = Text(tab) + "/" + Text(cell);
                    Assert.AreEqual(0, AlmanacWindow.GetMarkCount(cell), "물건의 칸에 표시가 켜져 있다: " + where);
                    Assert.AreEqual(string.Empty, AlmanacWindow.GetCellDetail(cell), "물건의 칸에 자세한 줄이 있다: " + where);
                }
            }

            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator TabRequest_WhileClosed_DoesNothing()
        {
            yield return LoadHome(true, _homeFloor, null);
            yield return OpenAlmanac();
            yield return ClickAlmanacTab(PlayModeTestHelpers.FishTab);
            yield return CloseAlmanac();
            int fishCells = PlayModeTestHelpers.AlmanacTabItemIds(PlayModeTestHelpers.FishTab).Length;
            Assert.AreEqual(PlayModeTestHelpers.FishTab, AlmanacWindow.SelectedTab, "전제: 닫힌 창에 물고기 탭이 남아 있다");
            Assert.AreEqual(fishCells, AlmanacWindow.CellCount, "전제: 닫힌 창에 물고기의 칸이 남아 있다");

            RequestAlmanacTab(PlayModeTestHelpers.ForageTab);

            // 다시 열기 전에 본다. 가드가 없으면 주인이 닫힌 창을 채집 탭으로 다시 채운다.
            Assert.IsFalse(AlmanacWindow.IsOpen, "닫혀 있을 때의 요청이 창을 열었다");
            Assert.AreEqual(PlayModeTestHelpers.FishTab, AlmanacWindow.SelectedTab, "닫혀 있을 때의 요청이 탭을 바꿨다");
            Assert.AreEqual(fishCells, AlmanacWindow.CellCount, "닫혀 있을 때의 요청이 칸을 다시 채웠다");
        }

        [UnityTest]
        public IEnumerator TabRequest_OutOfRange_IsIgnored()
        {
            yield return LoadHome(true, _homeFloor, null);
            yield return OpenAlmanac();
            int cropCells = AlmanacWindow.CellCount;

            // 오류나 예외 로그가 나면 테스트 러너가 실패로 만든다.
            RequestAlmanacTab(NegativeTab);
            RequestAlmanacTab(FarTab);

            Assert.AreEqual(PlayModeTestHelpers.CropsTab, AlmanacWindow.SelectedTab, "범위 밖의 요청이 탭을 바꿨다");
            Assert.AreEqual(cropCells, AlmanacWindow.CellCount, "범위 밖의 요청이 칸을 바꿨다");
            Assert.IsTrue(AlmanacWindow.IsOpen, "범위 밖의 요청이 창을 닫았다");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator HiddenTabs_AreNotClickable()
        {
            yield return LoadHome(true, _homeFloor, null);
            yield return OpenAlmanac();
            int cropCells = AlmanacWindow.CellCount;
            AlmanacWindow.SetTabCount(ShrunkTabCount);
            Assert.AreEqual(ShrunkTabCount, AlmanacWindow.TabCount, "전제: 탭을 둘로 줄였다");

            // 꺼진 탭의 버튼을 코드로 누른다. 요청이 나가지 않는다.
            PlayModeTestHelpers.Click(AlmanacWindow, HiddenTabButtonName);
            yield return null;

            Assert.AreEqual(PlayModeTestHelpers.CropsTab, AlmanacWindow.SelectedTab, "꺼진 탭이 눌렸다");
            Assert.AreEqual(cropCells, AlmanacWindow.CellCount, "꺼진 탭의 클릭이 칸을 바꿨다");
            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Claim_IncompleteTabs_AreLocked()
        {
            // 빈 도감이다. 어느 분류도 다 차지 않았고 기념 가구를 갖고 있지도 않다.
            yield return LoadHome(true, _homeFloor, null);
            yield return OpenAlmanac();

            for (int tab = 0; tab < TabCount; tab++)
            {
                yield return ClickAlmanacTab(tab);

                Assert.AreEqual(tab, AlmanacWindow.SelectedTab, "탭으로 넘어가지 않았다: " + Text(tab));
                Assert.AreEqual(AlmanacClaimState.Locked, AlmanacWindow.ClaimState, "덜 찬 탭의 받기: " + Text(tab));
                Assert.IsFalse(AlmanacWindow.IsClaimEnabled, "덜 찼는데 받기가 켜져 있다: " + Text(tab));
                Assert.IsTrue(AlmanacWindow.TrophySprite != null, "탭에 기념 가구의 그림이 없다: " + Text(tab));
            }

            yield return CloseAlmanac();
        }

        [UnityTest]
        public IEnumerator Window_Cancelled_ClosesContent()
        {
            yield return LoadHome(true, _homeFloor, null);
            yield return OpenAlmanac();
            Assert.IsTrue(AlmanacWindow.IsOpen, "전제: 창이 열려 있다");

            // 열린 채 씬을 떠난다. 오류나 예외 로그가 나면 테스트 러너가 실패로 만든다.
            yield return Relaunch(SceneNames.Game);

            Assert.IsFalse(AlmanacWindow.IsOpen, "새 씬의 도감 창이 열려 있다");
            Assert.IsFalse(Cycle.IsBusy, "새 씬의 흐름이 잠겨 있다");
            Assert.IsTrue(Player.enabled, "새 씬의 입력이 잠겨 있다");
        }

        [UnityTest]
        public IEnumerator SelectedTab_IsHighlighted()
        {
            yield return LoadHome(true, _homeFloor, null);
            yield return OpenAlmanac();

            yield return ClickAlmanacTab(PlayModeTestHelpers.ForageTab);

            Color plain = AlmanacWindow.GetTabColor(PlayModeTestHelpers.CropsTab);
            Color selected = AlmanacWindow.GetTabColor(PlayModeTestHelpers.ForageTab);
            Assert.AreNotEqual(plain, selected, "고른 탭의 색이 다른 탭과 같다");
            Assert.AreEqual(1f, plain.a, "탭의 색의 알파");
            Assert.AreEqual(1f, selected.a, "고른 탭의 색의 알파");
            for (int tab = 0; tab < PlayModeTestHelpers.AlmanacItemTabCount; tab++)
            {
                if (tab != PlayModeTestHelpers.ForageTab)
                {
                    Assert.AreEqual(plain, AlmanacWindow.GetTabColor(tab), "고르지 않은 탭의 색이 다르다: " + Text(tab));
                }
            }

            yield return CloseAlmanac();
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
