using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Localization.Tables;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 정산 판 (M10h S4): 밤처럼 어두운 방 위의 오른쪽 크림 판. 잠의 세 길마다 바탕이 같고 저장이 판보다 먼저 디스크에 있는지,
    /// 판이 침대를 가리지 않고 가장 긴 정산도 화면에 드는지 (화면 셋, 두 손, 집 둘, 두 언어), 연타가 넘기지 않는지, 밤사이의 알림이 아침까지 기다리는지 본다.
    /// </summary>
    public sealed class SummaryPanelTests : SceneTestBase
    {
        private const string MouseDeviceName = "SummaryPanelTestsMouse";
        private const string KoreanCode = "ko";
        private const string EnglishCode = "en";
        private const string ClockSectionId = "clock";
        private const int ExpandedLevel = 1;
        private const int OneAwayDay = 1;
        private const int GiftlessDay = 5;
        private const int WakeMinute = 360;
        private const int WidestCoins = 999999;
        private const float SummaryGuardSeconds = 0.35f;

        // 깬 뒤에 지켜보는 프레임의 수와 한 프레임에 흘리는 알림 판의 시간 (초).
        private const int MorningFrames = 30;
        private const float MorningTick = 0.02f;

        // 판의 왼변과 침대의 그림 사이에 비어 있어야 하는 폭 (캔버스 단위).
        private const float MinBedGap = 24f;

        // 선물의 글자 (잉크) 의 가운데를 판의 가운데와 견줄 때의 오차 (캔버스 단위): 칸에 둔 여유와 글자의 옆 여백만큼이다. 치우쳤을 때는 40 이었다.
        private const float GiftInkTolerance = 4f;

        // 4:3 화면.
        private const int TabletWidth = 2048;
        private const int TabletHeight = 1536;

        private readonly Vector2Int _wakeCell = new Vector2Int(1, 4);
        private readonly Vector2Int _bedCell = new Vector2Int(1, 5);
        private readonly Vector2Int _elsewhere = new Vector2Int(5, 3);

        private Mouse _mouse;
        private PhoneView _view;
        private InputSettings.BackgroundBehavior _previousBackgroundBehavior;
        private InputSettings.EditorInputBehaviorInPlayMode _previousEditorBehavior;

        /// <summary>잠의 세 길.</summary>
        public enum SleepPath
        {
            Self,
            Forced,
            Away,
        }

        [TearDown]
        public void TearDown()
        {
            if (_view != null)
            {
                _view.End();
                _view = null;
            }

            if (_mouse != null)
            {
                InputSystem.RemoveDevice(_mouse);
                _mouse = null;
                InputSystem.settings.backgroundBehavior = _previousBackgroundBehavior;
                InputSystem.settings.editorInputBehaviorInPlayMode = _previousEditorBehavior;
            }
        }

        [UnityTest]
        public IEnumerator Summary_EveryPath_OpensOverNightRoomAfterSaveAndMorningRestoresHud([Values] SleepPath path)
        {
            yield return LoadHome(true, path == SleepPath.Self ? _wakeCell : _elsewhere, null);
            AssertNightIsOver();
            int day = Cycle.Day;
            using var shown = new EventLog<HudShownChanged>();

            yield return StartSleep(path);
            yield return PlayModeTestHelpers.WaitUntil(() => Cycle.Day == day + 1, "날이 넘어감");

            // 날이 넘어간 것을 처음 본 프레임이다. 판보다 저장이 먼저 디스크에 있고, 방은 아직 검은 막 안이다.
            Assert.IsFalse(SummaryPanel.IsOpen, "날이 넘어간 그 프레임에 판이 떴다");
            Assert.AreEqual(PlayModeTestHelpers.ClockJson(day + 1, WakeMinute, Now), PlayModeTestHelpers.ReadSection(SaveDirectory, ClockSectionId));
            Assert.Greater(FaderAlpha, 0f, "날을 넘기는 사이 검은 막이 없다");
            Assert.AreEqual(0f, Night.HudAlpha, "검은 막이 걷히기 전에 HUD 가 꺼져 있어야 한다");

            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 판이 뜸");
            Assert.AreEqual(0f, FaderAlpha, "검은 막이 방을 가린다");
            Assert.IsTrue(Night.IsShown);
            Assert.AreEqual(0f, Night.HudAlpha, "판이 떴는데 HUD 가 보인다");
            AssertEveryHudElementIsHidden();

            // 밤은 방에 곱하는 색이고 (M10h S8c) 어느 길로 잠들었든 침대 곁에 달빛이 있다. 그려진 색은 NightMoonlightTests 가 본다.
            Assert.AreEqual(1f, Night.GetComponent<CanvasGroup>().alpha, "밤이 다 덮이지 않았다");
            Assert.IsTrue(Night.HasMoonlight, "침대 곁에 달빛이 없다");
            Assert.IsTrue(Night.GetComponent<Image>().raycastTarget, "밤의 아래로 누름이 샌다");
            Assert.IsFalse(Player.enabled);
            AssertSummaryLayout();

            // 닫으면 밤이 걷히며 HUD 가 함께 돌아온다. 도중의 틀이 있다.
            PlayModeTestHelpers.Click(SummaryPanel, PrimaryButtonName);
            bool sawBetween = false;
            float deadline = Time.realtimeSinceStartup + PlayModeTestHelpers.TimeoutSeconds;
            while (Cycle.IsBusy)
            {
                sawBetween |= Night.IsShown && Night.HudAlpha > 0f && Night.HudAlpha < 1f;
                Assert.Less(Time.realtimeSinceStartup, deadline, "판을 닫았는데 흐름이 끝나지 않는다");
                yield return null;
            }

            Assert.IsTrue(sawBetween, "밤이 서서히 걷히지 않고 한 번에 바뀌었다");
            AssertNightIsOver();
            Assert.IsTrue(Player.enabled);
            Assert.AreEqual(2, shown.Count, "HUD 는 한 번 꺼지고 한 번 켜진다");
            Assert.IsFalse(shown.Events[0].IsShown);
            Assert.IsTrue(shown.Events[1].IsShown);
        }

        [UnityTest]
        public IEnumerator Summary_Rendered_WindowIsCreamRoomIsDarkAndHudIsGone()
        {
            // 컴포넌트의 값이 맞아도 캔버스가 그리지 않을 수 있다 (뿌리 묶음의 알파 0). 그려진 픽셀로 본다.
            yield return LoadHome(true, _wakeCell, null);
            yield return BeginView(new Vector3Int(PhoneView.SmallWidth, PhoneView.SmallHeight, 0), false);
            var hudRoot = (RectTransform)Night.transform.parent;
            Vector2 floor = _view.ScreenPointOf(World.CurrentRegion.CellToWorld(_elsewhere));
            Rect clock = _view.RectOf((RectTransform)hudRoot.Find("Clock"));
            Rect hotbar = _view.RectOf((RectTransform)hudRoot.Find("Hotbar/Toggle"));
            Texture2D day = _view.Capture();
            Color dayFloor = PixelAt(day, floor);
            float dayClock = BrightestIn(day, clock);
            float dayHotbar = BrightestIn(day, hotbar);
            Object.Destroy(day);
            Assert.Greater(dayClock, 0.9f, "전제: 낮에는 시계의 판이 보인다");
            Assert.Greater(dayHotbar, 0.9f, "전제: 낮에는 가방의 칸이 보인다");

            RequestSleep(true);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 판이 뜸");
            yield return null;
            Texture2D night = _view.Capture();
            Rect window = _view.RectOf(SummaryWindow.Window);
            Color cream = PixelAt(night, new Vector2(window.xMin + window.width * 0.1f, window.center.y));
            Color nightFloor = PixelAt(night, floor);
            float nightClock = BrightestIn(night, clock);
            float nightHotbar = BrightestIn(night, hotbar);
            Object.Destroy(night);
            Assert.Greater(cream.grayscale, 0.9f, "정산 판이 그려지지 않았다: " + cream);
            Assert.Less(nightFloor.grayscale, dayFloor.grayscale * 0.8f, "방이 어두워지지 않았다: " + dayFloor + " -> " + nightFloor);
            Assert.Greater(nightFloor.grayscale, 0.15f, "방이 비치지 않는다: " + nightFloor);
            Assert.Less(nightClock, 0.8f, "밤에 시계가 비친다");
            Assert.Less(nightHotbar, 0.5f, "밤에 가방의 칸이 비친다");
            yield return DismissSummary();

            Texture2D morning = _view.Capture();
            float morningClock = BrightestIn(morning, clock);
            Object.Destroy(morning);
            Assert.Greater(morningClock, 0.9f, "아침에 시계가 돌아오지 않았다");
        }

        [UnityTest]
        public IEnumerator Window_BesideBed_LeavesGapOnEveryScreenHandAndHome(
            [ValueSource(nameof(Screens))] Vector3Int screen, [Values(false, true)] bool isMirrored, [Values(0, ExpandedLevel)] int level)
        {
            yield return LoadHome(
                true, _elsewhere, null, PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(level));
            Assert.AreEqual(level, Decor.HomeLevel, "전제: 집의 단계");
            yield return BeginView(screen, isMirrored);

            RequestSleep(true);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 판이 뜸");
            yield return null;
            Object.FindAnyObjectByType<CameraFollow>().SnapToTarget();
            Canvas.ForceUpdateCanvases();
            AssertSummaryLayout();

            // 침대의 그림들 (침대, 자는 고양이, 덮개) 의 가장 오른쪽과 판의 왼변. 침대는 화면 안에 다 보인다.
            Assert.IsTrue(World.CurrentRegion.TryFindInteractable(out Bed bed), "집에 침대가 없다");
            Assert.IsTrue(bed.SleepSpot.IsShown, "전제: 침대에 고양이가 있다");
            Rect window = _view.RectOf(SummaryWindow.Window);
            float bedRight = float.MinValue;
            float bedLeft = float.MaxValue;
            foreach (SpriteRenderer renderer in bed.GetComponentsInChildren<SpriteRenderer>())
            {
                Bounds bounds = renderer.bounds;
                bedRight = Mathf.Max(bedRight, _view.ScreenPointOf(bounds.max).x);
                bedLeft = Mathf.Min(bedLeft, _view.ScreenPointOf(bounds.min).x);
            }

            float gap = (window.xMin - bedRight) / _view.PixelsPerCanvasUnit();
            Debug.Log("[summary-gap] " + screen + (isMirrored ? " left-handed" : " right-handed") + " home " + level
                + ": " + gap.ToString("0.0", CultureInfo.InvariantCulture) + " units, window height "
                + SummaryWindow.Window.rect.height.ToString("0", CultureInfo.InvariantCulture));
            Assert.GreaterOrEqual(gap, MinBedGap, "판이 침대에 너무 붙거나 가린다");
            Assert.GreaterOrEqual(bedLeft, 0f, "침대가 화면의 왼쪽으로 잘린다");
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Window_LongestSummaries_FitEveryScreenHandAndLanguage(
            [ValueSource(nameof(Screens))] Vector3Int screen, [Values(EnglishCode, KoreanCode)] string locale, [Values(false, true)] bool isMirrored)
        {
            UseDeviceLanguage(locale == KoreanCode ? SystemLanguage.Korean : SystemLanguage.English);
            yield return LoadGameFrozen();
            yield return BeginView(screen, isMirrored);

            // 가장 긴 하루: 줄이 전부 있고 선물도 받았다 (그림과 한 줄의 제 줄, M10h S8).
            StringTable table = GameText.CurrentTable();
            yield return OpenSummary(WithGift(table, CreateWidestSummary(false, LinesOf(table, AllLineKeys()), WidestCoins)));
            AssertSummaryLayout();
            Assert.AreEqual(GameText.Get(table, TextKeys.SummaryLineGift), SummaryGift, "전제: 선물 줄이 떠 있다");
            Assert.AreEqual(SummaryLinesFontSize(), GiftFontSize(), "선물의 글자가 줄들의 글자와 크기가 다르다");
            float tallest = SummaryWindow.Window.rect.height;
            Debug.Log("[summary-font] " + screen + " " + locale + (isMirrored ? " left-handed" : " right-handed")
                + ": height " + tallest + ", lines " + SummaryLinesFontSize());
            yield return CloseSummary();
            yield return AssertSummaryFits(WithGift(table, CreateWidestSummary(true, LinesOf(table, AwayLineKeys()), WidestCoins)));
            yield return AssertSummaryFits(WithGift(table, CreateWidestSummary(false, string.Empty, WidestCoins)));
            yield return AssertSummaryFits(CreateWidestSummary(false, string.Empty, WidestCoins));
            yield return AssertSummaryFits(CreateWidestSummary(false, string.Empty, 0));

            // 판의 높이는 내용을 따른다. 긴 정산에서 줄인 글자는 짧은 정산에서 돌아온다.
            Assert.Less(SummaryWindow.Window.rect.height, tallest * 0.75f, "쉰 날의 판이 긴 날의 판만큼 높다");
        }

        [UnityTest]
        public IEnumerator Window_Content_ShowsCoinRowOnlyWhenEarnedAndRestfulLineOnlyWhenNothingHappened()
        {
            yield return LoadGameFrozen();
            Transform window = SummaryWindow.Window;

            // 쉰 날: 첫 줄과 "푹 쉬었어요." 한 줄. 재화 자리도 가름줄도 없다.
            yield return OpenSummary(new DaySummary(3, 1360, false));
            Assert.AreEqual("Fell asleep at 22:40.\nA restful day.", SummaryText);
            Assert.AreEqual(string.Empty, SummaryCoins);
            Assert.IsFalse(window.Find("Coins").gameObject.activeSelf);
            Assert.IsFalse(window.Find("Divider").gameObject.activeSelf, "가운데의 한 줄을 가름줄로 가른다");
            float restful = SummaryWindow.Window.rect.height;
            yield return CloseSummary();

            // 번 날: 재화는 큰 자리에 한 번만 있고 줄에는 없다.
            var worked = new DaySummary(3, 1360, false);
            worked.AddLine("Shipped", "4");
            worked.AddCoinsEarned(320);
            yield return OpenSummary(worked);
            Assert.AreEqual("Fell asleep at 22:40.\nShipped: 4", SummaryText);
            Assert.AreEqual("+320", SummaryCoins);
            Assert.IsTrue(window.Find("Divider").gameObject.activeSelf);
            Assert.Greater(SummaryWindow.Window.rect.height, restful);

            // 그림과 수의 묶음이 판의 가운데다.
            var coins = (RectTransform)window.Find("Coins");
            Assert.AreEqual(0f, window.InverseTransformPoint(coins.TransformPoint(coins.rect.center)).x, 0.5f, "재화의 묶음이 가운데가 아니다");
            yield return CloseSummary();

            // 줄이 있고 번 것이 없는 날.
            var harvested = new DaySummary(3, 1360, false);
            harvested.AddLine("Harvested", "2");
            yield return OpenSummary(harvested);
            Assert.AreEqual("Fell asleep at 22:40.\nHarvested: 2", SummaryText);
            Assert.AreEqual(string.Empty, SummaryCoins, "앞 정산의 재화가 남았다");
            yield return CloseSummary();
        }

        [UnityTest]
        public IEnumerator Window_OnlySentences_AreCenteredWithoutADivider_AndForcedOrAwayEndsAfterTheLead()
        {
            yield return LoadGameFrozen();
            Transform window = SummaryWindow.Window;
            GameObject body = window.Find("Body").gameObject;
            GameObject divider = window.Find("Divider").gameObject;
            var lines = body.GetComponent<TMPro.TMP_Text>();

            // 억지 잠과 그동안에 아무 일도 없었으면 제목과 첫 줄, 닫는 법뿐이다. 빈 자리도 가름줄도 남지 않는다.
            yield return OpenSummary(new DaySummary(3, 1440, true));
            Assert.AreEqual(1, SummaryText.Split('\n').Length, "억지로 잠든 밤에 다른 말이 붙었다: " + SummaryText);
            Assert.IsFalse(body.activeSelf);
            Assert.IsFalse(divider.activeSelf);
            AssertSummaryLayout();
            float forced = SummaryWindow.Window.rect.height;
            yield return CloseSummary();
            yield return OpenSummary(DaySummary.CreateAway(12, 900, 3));
            Assert.AreEqual(1, SummaryText.Split('\n').Length, SummaryText);
            Assert.IsFalse(body.activeSelf);
            Assert.IsFalse(divider.activeSelf);
            AssertSummaryLayout();
            yield return CloseSummary();

            // 선물뿐인 아침: 줄들은 없고, 받은 것의 그림과 한 줄이 가운데의 제 줄이다 (M10h S8. 그 전에는 줄들에 섞인 글 한 줄이었다).
            string gift = GameText.Get(GameText.CurrentTable(), TextKeys.SummaryLineGift);
            ItemDefinition rug = WelcomeRug();
            var giftRow = (RectTransform)window.Find("Gift");
            var given = new DaySummary(1, 1360, false);
            given.SetGift(gift, rug.Icon);
            yield return OpenSummary(given);
            Assert.AreEqual("Fell asleep at 22:40.\n" + gift, SummaryText, "선물이 온 아침에 다른 말이 붙었다");
            Assert.AreEqual(gift, SummaryGift);
            Assert.AreSame(rug.Icon, SummaryWindow.GiftIcon, "선물 줄의 그림이 받은 것의 그림이 아니다");
            Assert.IsFalse(body.activeSelf, "선물이 줄들에 섞였다");
            Assert.IsFalse(divider.activeSelf);
            Assert.AreEqual(0f, window.InverseTransformPoint(giftRow.TransformPoint(giftRow.rect.center)).x, 0.5f, "그림과 글의 묶음이 가운데가 아니다");
            Assert.Greater(SummaryWindow.Window.rect.height, forced);
            AssertSummaryLayout();
            yield return CloseSummary();

            // 센 줄이 있으면 줄들은 왼쪽으로 맞추고 가른다. 선물은 그 줄들에 섞이지 않고 아래의 제 줄이다.
            given = new DaySummary(1, 1360, false);
            given.AddLine("Harvested", "4");
            given.SetGift(gift, rug.Icon);
            yield return OpenSummary(given);
            Assert.AreEqual(TMPro.TextAlignmentOptions.TopLeft, lines.alignment);
            Assert.IsTrue(divider.activeSelf);
            Assert.AreEqual("Harvested: 4", SummaryPanel.BodyText, "선물이 수 줄들에 섞였다");
            Assert.AreEqual(gift, SummaryGift);
            Assert.Less(giftRow.localPosition.y, body.transform.localPosition.y, "선물 줄이 수 줄들의 아래가 아니다");
            AssertSummaryLayout();
            yield return CloseSummary();

            // 그림이 없는 선물은 글만 보인다. 그림의 자리를 비워 두지 않으므로 글이 가운데다 (M10h S8d. 그 전에는 그림의 폭과 틈의 절반만큼 오른쪽이었다).
            var giftLabel = giftRow.Find("Label").GetComponent<TMPro.TMP_Text>();
            var giftPicture = (RectTransform)giftRow.Find("Icon");
            given = new DaySummary(1, 1360, false);
            given.SetGift(gift, null);
            yield return OpenSummary(given);
            Assert.AreEqual(gift, SummaryGift);
            Assert.IsNull(SummaryWindow.GiftIcon);
            giftLabel.ForceMeshUpdate();
            Assert.AreEqual(0f, CenterInWindow(window, giftLabel.rectTransform, giftLabel.rectTransform.rect.center), 0.5f, "그림 없는 선물의 글의 칸이 가운데가 아니다");
            Assert.AreEqual(0f, CenterInWindow(window, giftLabel.rectTransform, giftLabel.textBounds.center), GiftInkTolerance, "그림 없는 선물의 글자가 가운데가 아니다");
            Assert.Less(giftRow.rect.height, giftPicture.rect.height, "그림이 없는데 줄이 그림의 높이를 차지한다");
            AssertSummaryLayout();
            yield return CloseSummary();

            // 그림이 있는 다음 선물에서는 글이 다시 그림 다음에서 시작하고 묶음이 가운데다.
            given = new DaySummary(1, 1360, false);
            given.SetGift(gift, rug.Icon);
            yield return OpenSummary(given);
            Assert.GreaterOrEqual(giftLabel.rectTransform.anchoredPosition.x, giftPicture.rect.width, "그림 없는 선물 뒤에 글이 그림과 겹친다");
            Assert.AreEqual(0f, window.InverseTransformPoint(giftRow.TransformPoint(giftRow.rect.center)).x, 0.5f, "그림과 글의 묶음이 가운데가 아니다");
            Assert.GreaterOrEqual(giftRow.rect.height, giftPicture.rect.height, "그림이 있는 줄이 그림보다 낮다");
            AssertSummaryLayout();
            yield return CloseSummary();
            yield return OpenSummary(new DaySummary(3, 1360, false));
            Assert.IsFalse(giftRow.gameObject.activeSelf, "앞 정산의 선물 줄이 남았다");
            Assert.AreEqual(string.Empty, SummaryGift);
            Assert.IsNull(SummaryWindow.GiftIcon);
            yield return CloseSummary();
        }

        [UnityTest]
        public IEnumerator Taps_MashedAsItOpens_DoNotCloseItUntilTheGuardLifts()
        {
            // 배치 모드에는 포커스를 가진 게임 창이 없다. 포커스와 무관하게 입력이 게임에 전달되게 한다 (TearDown 이 되돌린다).
            InputSettings input = InputSystem.settings;
            _previousBackgroundBehavior = input.backgroundBehavior;
            _previousEditorBehavior = input.editorInputBehaviorInPlayMode;
            input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _mouse = InputSystem.AddDevice<Mouse>(MouseDeviceName);
            yield return LoadHome(true, _elsewhere, null);
            WindowTapGuard guard = SummaryPanel.GetComponent<WindowTapGuard>();
            Assert.AreEqual(SummaryGuardSeconds, guard.Seconds, "정산 판의 막기 시간");
            RequestSleep(true);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 판이 뜸");

            // 판 밖 (화면의 왼쪽 아래) 을 두드린다. 막이 걷히기 전의 누름은 넘기지 못한다.
            var corner = new Vector2(Screen.width * 0.1f, Screen.height * 0.1f);
            float openedAt = Time.unscaledTime;
            int taps = 0;
            while (Time.unscaledTime - openedAt < SummaryGuardSeconds * 0.5f)
            {
                yield return PlayModeTestHelpers.ClickAtNow(_mouse, corner);
                taps++;
            }

            Assert.Greater(taps, 1, "전제: 막혀 있는 동안 여러 번 두드렸다");
            Assert.IsTrue(SummaryPanel.IsOpen, "연타가 정산을 넘겼다");

            // 막혀 있을 때 누른 손을 막이 걷힌 뒤에 떼어도 넘어가지 않는다.
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = corner });
            yield return null;
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = corner }.WithButton(MouseButton.Left));
            yield return null;
            Assert.IsTrue(guard.IsGuarding, "전제: 막히는 동안 눌렀다");
            yield return PlayModeTestHelpers.WaitUntil(() => !guard.IsGuarding, "막이 걷힘");
            Assert.GreaterOrEqual(Time.unscaledTime - openedAt, SummaryGuardSeconds - 0.05f, "막이 너무 일찍 걷혔다");
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = corner });
            yield return null;
            yield return null;
            Assert.IsTrue(SummaryPanel.IsOpen, "막혀 있을 때 누른 손을 떼어 정산이 넘어갔다");

            // 그 뒤의 누름은 화면 어디든 닫는다.
            yield return PlayModeTestHelpers.ClickAtNow(_mouse, corner);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "판 밖을 눌러 정산이 닫힘");
            AssertNightIsOver();
        }

        [UnityTest]
        public IEnumerator Notices_DuringTheNight_WaitUntilMorning()
        {
            yield return LoadHome(true, _elsewhere, null);
            EventBus bus = Services.Get<EventBus>();
            GameSettings settings = PlayModeTestHelpers.FindLoadedAsset<GameSettings>();

            // 잠들기 직전에 뜬 것: 판이 뜰 때 내려가고, 못 다 읽은 한 번뿐인 말은 다시 줄을 선다.
            bus.Publish(new WorkHint(WorkHintKind.HireAtBoard));
            Notice.Advance(0.01f);
            Assert.IsTrue(Notice.IsVisible, "전제: 한 번뿐인 말이 떴다");
            string hint = Notice.Text;
            RequestSleep(true);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 판이 뜸");
            Assert.IsFalse(Notice.IsVisible, "정산 판이 떴는데 안내가 켜져 있다");

            // 밤사이 가방에 든 것 (첫 아침의 선물). 보이는 시간보다 오래 읽어도 사라지지 않는다.
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.WelcomeRugItemId), "전제: 밤사이 선물이 가방에 들었다");
            yield return PlayModeTestHelpers.WaitForRealSeconds(settings.GainShowSeconds + settings.GainBounceSeconds + 0.3f);
            Assert.IsTrue(Hotbar.IsGainShown, "정산을 읽는 동안 선물의 \"+1\" 이 보이지 않은 채 사라졌다");

            // 선물은 도감의 칸이 아니라 새 물건 알림이 없다. 알림은 도감에 드는 것으로 본다.
            Assert.IsTrue(
                PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>().TryGetItem("Catnip", out ItemDefinition catnip) && Bag.TryAdd(catnip, 1),
                "전제: 가방에 넣었다");
            yield return PlayModeTestHelpers.WaitForRealSeconds(settings.GainShowSeconds + settings.GainBounceSeconds + 0.3f);
            Assert.IsTrue(Hotbar.IsGainShown, "정산을 읽는 동안 \"+1\" 이 보이지 않은 채 사라졌다");
            Assert.IsFalse(Notice.IsVisible, "정산을 읽는 동안 안내가 꺼진 HUD 안에서 떴다");

            yield return DismissSummary();
            Assert.IsTrue(Hotbar.IsGainShown, "아침에 밤사이 든 것이 보이지 않는다");
            yield return PlayModeTestHelpers.WaitUntil(() => Notice.IsVisible, "아침에 안내가 뜸");
            Assert.AreEqual("New: Catnip", Notice.Text, "밤사이 처음 얻은 것의 안내");
            yield return PlayModeTestHelpers.WaitUntil(() => !Hotbar.IsGainShown, "아침에 뜬 \"+1\" 이 제 시간 뒤에 사라짐");
            yield return PlayModeTestHelpers.WaitUntil(() => Notice.Text == hint, "못 다 읽은 한 번뿐인 말이 다시 뜸");
        }

        [UnityTest]
        public IEnumerator GuideHint_CoveredByTheNight_IsNotSaidAgainInTheMorning()
        {
            // M10h S8: 막힌 사람에게 준 "어떻게" 가 다 읽히기 전에 밤이 HUD 를 끄면 다시 줄을 섰다가 아침에 어제의 말로 떴다.
            // 일꾼의 한 번뿐인 말 (위의 시험) 은 다음 날에도 맞아 그대로 돌아온다.
            yield return LoadWild(true, PlayModeTestHelpers.HomeRegionId, _elsewhere, GiftlessDay, WakeMinute, null);
            EventBus bus = Services.Get<EventBus>();
            bus.Publish(new GuideHint(true, TextKeys.NoticeGuidePlace));
            Notice.Advance(0.01f);
            Assert.IsTrue(Notice.IsVisible, "전제: 힌트가 떴다");
            string hint = Notice.Text;
            Assert.AreEqual(GameText.Get(GameText.CurrentTable(), TextKeys.NoticeGuidePlace), hint);
            RequestSleep(true);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 판이 뜸");
            Assert.IsFalse(Notice.IsVisible, "정산 판이 떴는데 안내가 켜져 있다");
            yield return DismissSummary();

            for (int i = 0; i < MorningFrames; i++)
            {
                yield return null;
                Notice.Advance(MorningTick);
                Assert.IsFalse(Notice.IsVisible && Notice.Text == hint, "어제의 힌트가 아침에 떴다");
            }
        }

        [UnityTest]
        public IEnumerator Layout_Throws_TheNightStillEndsWhenTheWindowIsTapped()
        {
            // 판을 띄운 뒤 배치가 던지면 닫히기를 기다리지 않은 채 흐름이 끝나, 뜬 판이 남고 다음 정산이 "이미 떠 있다" 로 막혔다 (M10h S8).
            yield return LoadWild(true, PlayModeTestHelpers.HomeRegionId, _elsewhere, GiftlessDay, WakeMinute, null);
            FieldInfo safeArea = typeof(DaySummaryPanel).GetField("_safeArea", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(safeArea, "DaySummaryPanel 에 _safeArea 가 없다 (이름이 바뀌었으면 여기도 고친다)");
            object fitter = safeArea.GetValue(SummaryWindow);
            safeArea.SetValue(SummaryWindow, null);
            try
            {
                LogAssert.Expect(LogType.Exception, new Regex("NullReferenceException"));
                RequestSleep(true);
                yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 판이 뜸");
                Assert.IsTrue(Cycle.IsBusy, "배치가 던졌다고 흐름이 판을 띄운 채 끝났다");
                yield return null;
                Assert.IsTrue(Cycle.IsBusy, "배치가 던졌다고 흐름이 판을 띄운 채 끝났다");
                yield return DismissSummary();
            }
            finally
            {
                safeArea.SetValue(SummaryWindow, fitter);
            }

            Assert.IsFalse(SummaryPanel.IsOpen, "닫았는데 판이 남았다");
            Assert.AreEqual(GiftlessDay + 1, Cycle.Day);
            AssertNightIsOver();

            // 다음 밤의 정산이 막히지 않는다.
            yield return SleepToSummary();
            AssertSummaryLayout();
            yield return DismissSummary();
            Assert.AreEqual(GiftlessDay + 2, Cycle.Day);
        }

        [UnityTest]
        public IEnumerator Gain_ShownBeforeSleep_IsGoneInTheMorning()
        {
            // 선물이 오지 않는 밤이다.
            yield return LoadWild(true, PlayModeTestHelpers.HomeRegionId, _elsewhere, GiftlessDay, WakeMinute, null);
            RequestSleep(true);
            Assert.IsTrue(
                PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>().TryGetItem("Catnip", out ItemDefinition catnip) && Bag.TryAdd(catnip, 1),
                "전제: 가방에 넣었다");
            Assert.IsTrue(Hotbar.IsGainShown, "전제: 어두워지기 전에 떴다");
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 판이 뜸");
            Assert.IsFalse(Hotbar.IsGainShown, "어제 본 \"+1\" 이 남았다");
            yield return DismissSummary();
            Assert.IsFalse(Hotbar.IsGainShown);
        }

        /// <summary>폰 화면 셋: SE 가로, 노치 19.5:9 (z = 1), 4:3.</summary>
        public static IEnumerable<Vector3Int> Screens()
        {
            yield return new Vector3Int(PhoneView.SmallWidth, PhoneView.SmallHeight, 0);
            yield return new Vector3Int(PhoneView.WideWidth, PhoneView.WideHeight, 1);
            yield return new Vector3Int(TabletWidth, TabletHeight, 0);
        }

        // 정산에 나올 수 있는 줄 전부 (완수한 날의 줄은 Collected 와 함께 오지 않지만 가장 긴 쪽으로 함께 넣는다).
        private static string[] AllLineKeys()
        {
            return new[]
            {
                TextKeys.SummaryLineHarvested, TextKeys.SummaryLineGrew, TextKeys.SummaryLineOutOfSeason, TextKeys.SummaryLineForaged,
                TextKeys.SummaryLineCaught, TextKeys.SummaryLineCollected, TextKeys.SummaryLineShipped, TextKeys.SummaryLineBrought,
                TextKeys.SummaryLineWages, TextKeys.SummaryLineSkipped, TextKeys.SummaryLineAtelierWaiting, TextKeys.SummaryLineQuestCompleted,
            };
        }

        private static string[] AwayLineKeys()
        {
            return new[]
            {
                TextKeys.SummaryLineGrew, TextKeys.SummaryLineOutOfSeason, TextKeys.SummaryLineShipped, TextKeys.SummaryLineBrought,
                TextKeys.SummaryLineWages, TextKeys.SummaryLineSkipped, TextKeys.SummaryLineAtelierWaiting,
            };
        }

        // 4 는 Jua 의 가장 넓은 숫자다.
        private static string LinesOf(StringTable table, string[] keys)
        {
            var lines = new List<string>();
            foreach (string key in keys)
            {
                bool isSentence = key == TextKeys.SummaryLineQuestCompleted;
                lines.Add(GameText.Get(table, key) + (isSentence ? string.Empty : ": 444"));
            }

            return string.Join("\n", lines);
        }

        private float SummaryLinesFontSize()
        {
            return SummaryWindow.Window.Find("Body").GetComponent<TMPro.TMP_Text>().fontSize;
        }

        private float GiftFontSize()
        {
            return SummaryWindow.Window.Find("Gift/Label").GetComponent<TMPro.TMP_Text>().fontSize;
        }

        // 그 정산에 집들이 선물 (그림과 한 줄) 을 얹는다.
        private static DaySummary WithGift(StringTable table, DaySummary summary)
        {
            summary.SetGift(GameText.Get(table, TextKeys.SummaryLineGift), WelcomeRug().Icon);
            return summary;
        }

        // 그 요소 안의 한 점이 판의 가운데에서 가로로 얼마나 떨어져 있나 (판의 좌표).
        private static float CenterInWindow(Transform window, RectTransform from, Vector3 localPoint)
        {
            return window.InverseTransformPoint(from.TransformPoint(localPoint)).x;
        }

        private static ItemDefinition WelcomeRug()
        {
            Assert.IsTrue(
                PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>().TryGetItem(PlayModeTestHelpers.WelcomeRugItemId, out ItemDefinition rug),
                "도감에 집들이 깔개가 없다");
            Assert.IsNotNull(rug.Icon, "집들이 깔개에 그림이 없다");
            return rug;
        }

        // 밤 아래에 그려지는 것은 하나도 빠짐없이 꺼져 있다 (빌더가 새 HUD 요소를 빠뜨리거나, 제 묶음을 가진 것이 숨지 않는 때를 잡는다).
        private void AssertEveryHudElementIsHidden()
        {
            Transform hudRoot = Night.transform.parent;
            Assert.Greater(Night.transform.GetSiblingIndex(), 0, "전제: 밤 아래에 HUD 가 있다");
            for (int i = 0; i < Night.transform.GetSiblingIndex(); i++)
            {
                Transform element = hudRoot.GetChild(i);
                if (element.gameObject.activeSelf)
                {
                    Assert.IsTrue(element.TryGetComponent(out CanvasGroup group), element.name + " 을 끌 묶음이 없다");
                    Assert.AreEqual(0f, group.alpha, element.name + " 이 밤 아래로 비친다");
                }
            }
        }

        private static Color PixelAt(Texture2D picture, Vector2 point)
        {
            return picture.GetPixel(Mathf.RoundToInt(point.x), Mathf.RoundToInt(point.y));
        }

        // 그 사각형 안에서 가장 밝은 픽셀의 밝기 (몇 픽셀씩 건너 본다).
        private static float BrightestIn(Texture2D picture, Rect rect)
        {
            float brightest = 0f;
            for (float y = rect.yMin; y < rect.yMax; y += 3f)
            {
                for (float x = rect.xMin; x < rect.xMax; x += 3f)
                {
                    brightest = Mathf.Max(brightest, PixelAt(picture, new Vector2(x, y)).grayscale);
                }
            }

            return brightest;
        }

        private IEnumerator BeginView(Vector3Int screen, bool isMirrored)
        {
            _view = PhoneView.Begin(screen.x, screen.y);
            yield return _view.Settle(screen.z != 0);
            Object.FindAnyObjectByType<HudMirror>().SetMirrored(isMirrored);
            Canvas.ForceUpdateCanvases();
            PhoneView.ReportHudCorner();
            Object.FindAnyObjectByType<CameraFollow>().SnapToTarget();
        }

        private IEnumerator StartSleep(SleepPath path)
        {
            if (path == SleepPath.Self)
            {
                StandFacing(_wakeCell, _bedCell - _wakeCell);
                Assert.IsTrue(Act(), "침대를 본 동작이 거절됐다");
                yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠 확인 창이 열림");
                PlayModeTestHelpers.Click(SleepConfirm, PrimaryButtonName);
            }
            else if (path == SleepPath.Forced)
            {
                RequestSleep(true);
            }
            else
            {
                Assert.IsTrue(Cycle.SkipAhead(OneAwayDay, true), "그동안의 흐름이 시작되지 않았다");
            }
        }
    }
}
