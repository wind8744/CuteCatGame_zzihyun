using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 축제 날의 마을(열린 부스와 HUD 의 깃발), 출품 칸 하나를 고른 축제 창, 출품한 뒤의 결과, 겨울 축제의 창을 PNG 로 남긴다.
    /// 사람이 색과 배치를 눈으로 확인할 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// 파일은 그 폴더에만 쓴다 (세이브는 바탕 클래스의 임시 폴더다). 전부 [정지] 다.
    /// </summary>
    public sealed class FestivalCaptureTests : SceneTestBase
    {
        private const string OpenTileName = "TILE_FestivalBoothOpen";
        private const string CarrotItemId = "Carrot";
        private const string CatnipItemId = "Catnip";
        private const string RadishItemId = "Radish";
        private const int NoSelectedIndex = -1;

        // 봄 가방의 수와, 봄 축제의 출품 목록(Catnip, Radish, Carrot, Tomato, Pumpkin, Cabbage)에서 Carrot 의 칸.
        private const int CarrotCount = 3;
        private const int CatnipCount = 2;
        private const int CarrotEntry = 2;
        private const int HeldEntryCount = 3;

        // 봄에 심는 표와, Carrot 으로 1등을 한 뒤의 표.
        private const int SpringTickets = 20;
        private const int FirstTickets = 12;
        private const string SpringTitle = "Sprout Fair";
        private const string WinterTitle = "Snow Feast";
        private const string PickHintText = "Pick an entry";

        // Carrot 을 낸 봄 축제의 결과의 줄 (위에서 아래로)과 플레이어의 줄의 보상.
        private const string FirstResult = "You 60";
        private const string SecondResult = "Mochi 60";
        private const string ThirdResult = "Kkami 52";
        private const string FourthResult = "Nabi 33";
        private const string FirstReward = "+12";
        private const int ResultRowCount = 4;

        // 겨울에 심는 표 (상한).
        private const int MaxTickets = 99;

        // 창의 버튼의 수: 출품 칸 여섯, Enter, Buy 둘, Close. 결과가 보이면 Buy 둘과 Close 뿐이다.
        private const int EntryButtonCount = 6;
        private const int PrizeButtonCount = 2;
        private const int EntrySideButtonCount = EntryButtonCount + 1 + PrizeButtonCount + 1;
        private const int ResultSideButtonCount = PrizeButtonCount + 1;

        // 버튼의 색이 정지 색에 닿았다고 보는 채널마다의 차이.
        private const float ColorTolerance = 0.01f;
        private const float AlphaTolerance = 0.001f;
        private const float OpenAlpha = 1f;

        private const string VillageFileName = "m9d-village-fair.png";
        private const string EntriesFileName = "m9d-fair-entries.png";
        private const string ResultsFileName = "m9d-fair-results.png";
        private const string WinterFileName = "m9d-fair-winter.png";

        // 부스 (33, 17) 의 두 칸 아래. 고양이가 부스를 가리지 않는다. Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _belowBooth = new Vector2Int(33, 15);

        [UnityTest]
        public IEnumerator Capture_VillageOnFairDay_ShowsOpenBoothAndFlag()
        {
            string directory = RequireCaptureDirectory();

            yield return LoadFestival(
                true,
                PlayModeTestHelpers.SpringFairDay,
                PlayModeTestHelpers.FairOpenMinute,
                PlayModeTestHelpers.VillageRegionId,
                _belowBooth,
                ToolBag(),
                null);
            Assert.AreEqual(PlayModeTestHelpers.VillageRegionId, World.CurrentRegion.Id, "전제: 마을에 있다");
            Assert.AreEqual(_belowBooth, PlayerCell, "찍을 마을에서 고양이가 심은 칸에 있지 않다");
            Assert.AreEqual(FestivalPhase.Open, Festival.Phase, "찍을 축제가 열려 있지 않다");
            Assert.IsFalse(FestivalWindow.IsOpen, "전제: 축제 창이 닫혀 있다");
            Assert.IsFalse(Notice.IsVisible, "찍을 마을 위에 안내가 떠 있다");

            // 한 프레임을 넘겨 그려지게 하고, 날씨의 무늬를 캔버스의 크기에 맞춘 뒤에 찍는다 (그날의 날씨 그대로다).
            yield return null;
            SettleWeatherOverlay();

            // 찍기 직전: 부스가 열린 그림이고 깃발이 또렷하다.
            Assert.AreEqual(OpenTileName, BoothTileName(), "찍을 부스가 열린 타일이 아니다");
            Assert.IsTrue(FestivalFlag.IsShown, "찍을 HUD 에 깃발이 보이지 않는다");
            Assert.AreEqual(OpenAlpha, FestivalFlag.Alpha, AlphaTolerance, "찍을 깃발이 또렷하지 않다");
            SaveShot(directory, VillageFileName);
        }

        [UnityTest]
        public IEnumerator Capture_WindowWithEntries_ShowsPickAndPrizes()
        {
            string directory = RequireCaptureDirectory();

            yield return LoadFestivalAtBooth(
                true,
                PlayModeTestHelpers.SpringFairDay,
                PlayModeTestHelpers.FairOpenMinute,
                SpringBag(),
                PlayModeTestHelpers.FestivalJson(SpringTickets, 0, 0));
            yield return OpenFestival();
            ClickEntry(CarrotEntry);

            // 고른 칸(민트색 _pickedColor), 가진 칸 셋과 없는 칸 셋(흐린 그림, 꺼진 버튼), 켜진 Enter(강조색), 오른쪽에 살 수 있는 가게의 줄 둘이 한 장에 보여야 한다.
            Assert.AreEqual(SpringTitle, FestivalWindow.TitleText, "찍을 창의 제목");
            Assert.AreEqual(Text(SpringTickets), FestivalWindow.TicketsText, "찍을 창의 표");
            Assert.IsFalse(FestivalWindow.IsShowingResults, "찍을 창에 출품 칸이 보이지 않는다");
            Assert.AreEqual(CarrotEntry, FestivalWindow.SelectedEntry, "찍을 창에서 고른 칸");
            Assert.AreEqual(EntryButtonCount, FestivalWindow.EntryCount, "찍을 출품 칸의 수");
            for (int entry = 0; entry < EntryButtonCount; entry++)
            {
                Assert.AreEqual(
                    entry < HeldEntryCount, FestivalWindow.IsEntryEnabled(entry), "찍을 출품 칸이 켜졌는가: " + Text(entry));
            }

            Assert.IsTrue(FestivalWindow.IsEnterEnabled, "칸을 골랐는데 Enter 가 꺼져 있다");
            Assert.AreEqual(PrizeButtonCount, FestivalWindow.PrizeCount, "찍을 가게의 줄의 수");
            for (int row = 0; row < PrizeButtonCount; row++)
            {
                Assert.IsTrue(FestivalWindow.IsPrizeEnabled(row), "표가 넉넉한데 가게의 줄이 꺼져 있다: " + Text(row));
            }

            Assert.IsFalse(Notice.IsVisible, "찍을 창 위에 안내가 떠 있다");

            // 칸을 고르며 켜진 Enter 는 꺼진 색에서 켜진 색으로 실제 시간에 걸쳐 바뀐다. 다 바뀐 뒤에 찍는다.
            yield return WaitForButtonColorsSettled(EntrySideButtonCount);
            SaveShot(directory, EntriesFileName);
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Capture_WindowWithResults_ShowsRanks()
        {
            string directory = RequireCaptureDirectory();

            yield return LoadFestivalAtBooth(
                true,
                PlayModeTestHelpers.SpringFairDay,
                PlayModeTestHelpers.FairOpenMinute,
                SpringBag(),
                PlayModeTestHelpers.FestivalJson(SpringTickets, 0, 0));
            yield return OpenFestival();
            ClickEntry(CarrotEntry);
            ClickEnter();

            // 결과의 줄 넷(등수, 이름, 점수)과 플레이어의 줄의 강조색·받은 표, 머리의 늘어난 표가 한 장에 보여야 한다.
            Assert.IsTrue(FestivalWindow.IsShowingResults, "찍을 창에 결과가 보이지 않는다");
            Assert.IsTrue(Festival.HasEnteredToday, "출품했는데 오늘 출품한 것으로 적히지 않았다");
            string[] expected = { FirstResult, SecondResult, ThirdResult, FourthResult };
            for (int row = 0; row < ResultRowCount; row++)
            {
                Assert.AreEqual(expected[row], ResultLine(row), "찍을 결과의 줄: " + Text(row));
                Assert.AreEqual(row == 0 ? FirstReward : null, ResultReward(row), "찍을 결과의 줄의 보상: " + Text(row));
            }

            Assert.AreEqual(Text(SpringTickets + FirstTickets), FestivalWindow.TicketsText, "찍을 창의 표");
            Assert.AreEqual(CarrotCount - 1, Bag.CountOf(CarrotItemId), "출품한 Carrot 이 하나 줄지 않았다");
            Assert.IsFalse(Notice.IsVisible, "찍을 창 위에 안내가 떠 있다");

            yield return WaitForButtonColorsSettled(ResultSideButtonCount);
            SaveShot(directory, ResultsFileName);
            yield return CloseFestival();
        }

        [UnityTest]
        public IEnumerator Capture_WinterWindow_ShowsSnowFeast()
        {
            string directory = RequireCaptureDirectory();

            // 겨울 축제: 요리 둘을 가졌고 아무것도 고르지 않았다. 표는 상한이다. 그날의 날씨(눈이 오면 눈) 그대로 찍는다.
            string bag = PlayModeTestHelpers.InventoryJson(
                NoSelectedIndex,
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.PuddingItemId, 1),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.HotPotItemId, 1),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, 1));
            yield return LoadFestivalAtBooth(
                true,
                PlayModeTestHelpers.WinterFairDay,
                PlayModeTestHelpers.FairOpenMinute,
                bag,
                PlayModeTestHelpers.FestivalJson(MaxTickets, 0, 0));
            yield return OpenFestival();

            // 겨울의 제목과 요리의 칸 여섯(가진 것 둘), 꺼진 Enter 와 힌트, 두 자리 수의 표가 한 장에 보여야 한다.
            Assert.AreEqual(WinterTitle, FestivalWindow.TitleText, "찍을 창의 제목");
            Assert.AreEqual(Text(MaxTickets), FestivalWindow.TicketsText, "찍을 창의 표");
            Assert.IsFalse(FestivalWindow.IsShowingResults, "찍을 창에 출품 칸이 보이지 않는다");
            Assert.AreEqual(EntryButtonCount, FestivalWindow.EntryCount, "찍을 출품 칸의 수");
            Assert.AreEqual(FestivalPanel.NoSelection, FestivalWindow.SelectedEntry, "아무것도 고르지 않았는데 고른 칸이 있다");
            Assert.IsFalse(FestivalWindow.IsEnterEnabled, "고른 칸이 없는데 Enter 가 켜져 있다");
            Assert.AreEqual(PickHintText, FestivalWindow.HintText, "찍을 창의 힌트");
            for (int row = 0; row < PrizeButtonCount; row++)
            {
                Assert.IsTrue(FestivalWindow.IsPrizeEnabled(row), "표가 넉넉한데 가게의 줄이 꺼져 있다: " + Text(row));
            }

            Assert.IsFalse(Notice.IsVisible, "찍을 창 위에 안내가 떠 있다");
            SettleWeatherOverlay();

            yield return WaitForButtonColorsSettled(EntrySideButtonCount);
            SaveShot(directory, WinterFileName);
            yield return CloseFestival();
        }

        // 도구 하나. 고른 칸이 없다.
        private static string ToolBag()
        {
            return PlayModeTestHelpers.InventoryJson(NoSelectedIndex, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, 1));
        }

        // 봄 가방: Carrot 3, Catnip 2, Radish 1, FishingRod 1 (M11 S6: 출품할 수 없는 도구 칸. 호미 대신 낚싯대). 고른 칸이 없다.
        private static string SpringBag()
        {
            return PlayModeTestHelpers.InventoryJson(
                NoSelectedIndex,
                PlayModeTestHelpers.SlotJson(CarrotItemId, CarrotCount),
                PlayModeTestHelpers.SlotJson(CatnipItemId, CatnipCount),
                PlayModeTestHelpers.SlotJson(RadishItemId, 1),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, 1));
        }

        // 그 버튼의 지금 상태의 정지 색: 켜진 버튼은 normalColor, 꺼진 버튼은 disabledColor 에 배수를 곱한 것이다.
        // 버튼의 색 전환은 그림의 CanvasRenderer 의 색(틴트)만 바꾼다. 판의 색(Image.color — 고른 칸의 색과 Enter·Buy 의 강조색)은
        // 그 틴트와 따로 곱해져 그려지므로 여기에 섞지 않는다. 테스트는 포인터를 쓰지 않으므로 눌림·강조의 상태는 없다.
        private static Color RestColor(Button button)
        {
            ColorBlock colors = button.colors;
            return (button.IsInteractable() ? colors.normalColor : colors.disabledColor) * colors.colorMultiplier;
        }

        // 버튼의 그림이 지금 상태의 정지 색에 닿았으면 true. 색으로 바뀌는 버튼이 아니면 기다릴 것이 없다.
        private static bool IsSettled(Button button)
        {
            if (button.transition != Selectable.Transition.ColorTint || button.targetGraphic == null)
            {
                return true;
            }

            return IsNear(button.targetGraphic.canvasRenderer.GetColor(), RestColor(button));
        }

        private static bool AreSettled(Button[] buttons)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                if (!IsSettled(buttons[i]))
                {
                    return false;
                }
            }

            return true;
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

        // 기본 크기로 UI 를 포함해 찍는다.
        private static void SaveShot(string directory, string fileName)
        {
            string path = Path.Combine(directory, fileName);
            PlayModeTestHelpers.Capture(path, true);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        // 창 아래의 보이는 버튼 전부(출품 칸, Enter, Buy, Close)의 색 전환(실제 시간으로 흐른다)이 끝날 때까지 기다린다.
        // 버튼의 interactable 을 바꾸면 색이 서서히 바뀐다. 바로 찍으면 꺼진 버튼이 켜진 색으로 찍힌다.
        private IEnumerator WaitForButtonColorsSettled(int expectedCount)
        {
            // 꺼져 있는 것(결과가 보일 때의 출품 칸과 Enter)은 그려지지 않으므로 세지 않는다.
            Button[] buttons = FestivalWindow.GetComponentsInChildren<Button>(false);
            Assert.AreEqual(expectedCount, buttons.Length, "찍을 창의 보이는 버튼의 수");
            yield return PlayModeTestHelpers.WaitUntil(() => AreSettled(buttons), "축제 창의 버튼의 색 전환이 끝남");
        }
    }
}
