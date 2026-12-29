using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;
using TMPro;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 설정 톱니와 설정 창의 배치 실수를 화면을 보지 않고 잡는다. 톱니는 HUD 와 타이틀에 같은 자리로 놓이고, 창은 가게 창과 같은 틀이다 (Game 의 창은 타이틀로 줄만큼 높다, M10d R4).
    /// UI 캔버스는 Screen Space Overlay 라 월드 좌표가 곧 화면 픽셀이다. 그래서 포함과 겹침은 월드 모서리로 비교한다.
    /// 터치 테스트는 가상 터치스크린을 쓴다 (포인터 기기는 테스트마다 터치스크린 하나만 둔다).
    /// </summary>
    public sealed class SettingsLayoutTests : SceneTestBase
    {
        private const string TitleCanvasName = "UI_TitleScreen";
        private const string TouchscreenDeviceName = "TestTouchscreen";
        private const string GearName = "Settings";
        private const string PanelName = "UI_Settings";
        private const string ClockName = "Clock";
        private const string TitleTextName = "Title";
        private const string CatName = "Cat";
        private const string ContinueButtonName = "ContinueButton";
        private const string NewGameButtonName = "NewGameButton";
        private const string GearSpriteName = "SPR_Icon_Gear";
        private const string GearIconName = "Icon";
        private const string HudDiscSpriteName = "SPR_UI_HudDisc";
        private const string WindowPath = "Content/Window";

        // 창 안의 이름.
        private const string WindowTitleName = "Title";
        private const string LanguageLabelName = "LanguageLabel";
        private const string LanguageButton0Name = "LanguageButton0";
        private const string LanguageButton1Name = "LanguageButton1";
        private const string LabelName = "Label";
        private const string MusicRowName = "MusicVolume";
        private const string SfxRowName = "SfxVolume";
        private const string VibrationRowName = "Vibration";
        private const string GuideRowName = "Guide";
        private const string LessButtonName = "LessButton";
        private const string MoreButtonName = "MoreButton";
        private const int WindowChildCount = 14;
        private const string DividerName = "Divider";
        private const string PipAreaName = "PipTouchArea";
        private const string TitleButtonName = "TitleButton";
        private const string TitleConfirmName = "UI_TitleConfirm";
        private const string ConfirmWindowName = "Window";
        private const string TapGuardName = "TapGuard";
        private const string HandButton0Name = "HandButton0";
        private const string HandButton1Name = "HandButton1";

        // Game 의 설정 창은 타이틀로 줄만큼 가게 창보다 높다 (M10d R4).
        private const float TitleRowExtra = 150f;

        // 소리의 줄이 오른쪽 열에 있어 가게 창보다 넓다 (M10e S4).
        private const float SettingsWindowWidth = 1540f;

        // 톱니의 앵커·자리·크기 (캔버스 단위). 시계의 반폭 260 + 틈 16 + 재화 폭 260 + 틈 16 = 552.
        private const float GearLeft = 552f;
        private const float GearTop = 24f;
        private const float GearSize = 84f;
        // 누르는 영역은 그림보다 사방으로 이만큼 넓어 128 이다: 가장 작은 화면(16:9, 667 × 375 pt)의 44 pt 를 넘는다 (M10c R1 에서 18 → 22).
        private const float HitPadding = 22f;
        private const float HotbarSlotSize = 120f;
        private const string HotbarSlotZeroName = "Slot0";

        // 화면 한가운데에서 이만큼 안쪽이면 노치와 둥근 모서리에 걸리지 않는다 (19.5:9 화면의 세이프 영역, 캔버스 단위).
        private const float SafeHalfWidthAtNineteenHalfByNine = 913f;

        // 그림의 가장자리에서 밖으로 이만큼은 맞고 (21), 이만큼은 빗나간다 (23). 넓힌 HitPadding 의 바로 안과 밖이다.
        private const float OutsideHit = 21f;
        private const float OutsideMiss = 23f;

        // 가장 길쭉한 화면(19.5:9)의 캔버스 높이와 가장 좁은 화면(4:3)의 캔버스 폭 (캔버스 단위).
        private const float TallestScreenCanvasHeight = 978.9f;
        private const float NarrowestScreenCanvasWidth = 1662.77f;

        // 월드 모서리를 비교할 때 봐주는 오차 (화면 픽셀).
        private const float LayoutTolerance = 0.5f;
        private const float StillTolerance = 0.0001f;
        private const float NothingHappensSeconds = 0.3f;

        // GetWorldCorners 가 채우는 순서: 왼쪽 아래, 왼쪽 위, 오른쪽 위, 오른쪽 아래.
        private const int CornerCount = 4;
        private const int BottomLeft = 0;
        private const int TopLeft = 1;
        private const int TopRight = 2;
        private const int BottomRight = 3;

        // 조이스틱에 얹어 둔 엄지(1번)와 다른 손가락의 터치 id. 서로 달라야 한다.
        private const int SecondFingerId = 2;

        private const string KoreanCode = "ko";
        private const string EnglishCode = "en";

        private Touchscreen _touchscreen;
        private InputSettings.BackgroundBehavior _previousBackgroundBehavior;
        private InputSettings.EditorInputBehaviorInPlayMode _previousEditorBehavior;
        private int _requestCount;

        [SetUp]
        public void SetUp()
        {
            // 배치 모드에는 포커스를 가진 게임 창이 없다. 포커스와 무관하게 입력이 게임에 전달되게 한다.
            InputSettings settings = InputSystem.settings;
            _previousBackgroundBehavior = settings.backgroundBehavior;
            _previousEditorBehavior = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;

            _touchscreen = InputSystem.AddDevice<Touchscreen>(TouchscreenDeviceName);
            _requestCount = 0;

            // 진동을 내는 기기(아이폰)의 창을 본다. 못 내는 기기는 Vibration_OnDeviceWithout… 이 본다.
            UseHaptics(new RecordingHaptics());
        }

        [TearDown]
        public void TearDown()
        {
            if (_touchscreen != null)
            {
                InputSystem.RemoveDevice(_touchscreen);
                _touchscreen = null;
            }

            InputSettings settings = InputSystem.settings;
            settings.backgroundBehavior = _previousBackgroundBehavior;
            settings.editorInputBehaviorInPlayMode = _previousEditorBehavior;
        }

        [UnityTest]
        public IEnumerator Gear_OnHud_IsInsideCanvasAtFourByThree()
        {
            yield return LoadGameFrozen();
            RectTransform gear = FindChild(FindCanvas(HudCanvasName), GearName);

            // 위 가운데의 앵커, 왼쪽 위의 피벗, 정해진 자리와 크기.
            var topCenter = new Vector2(0.5f, 1f);
            Assert.AreEqual(topCenter, gear.anchorMin, GearName + " 의 anchorMin");
            Assert.AreEqual(topCenter, gear.anchorMax, GearName + " 의 anchorMax");
            Assert.AreEqual(new Vector2(0f, 1f), gear.pivot, GearName + " 의 pivot");
            Assert.AreEqual(new Vector2(GearLeft, -GearTop), gear.anchoredPosition, GearName + " 의 자리");
            Assert.AreEqual(new Vector2(GearSize, GearSize), gear.sizeDelta, GearName + " 의 크기");

            // 가장 좁은 화면(4:3)에서도 오른쪽 변이 캔버스 안이고, 가장 길쭉한 화면에서도 위쪽 변이 안이다.
            Assert.LessOrEqual(GearLeft + GearSize, NarrowestScreenCanvasWidth * 0.5f, GearName + " 이 4:3 화면의 오른쪽으로 나간다");
            Assert.LessOrEqual(GearTop + GearSize, TallestScreenCanvasHeight, GearName + " 이 위로 나간다");

            // 지금 화면에서도 캔버스 안이다.
            Canvas.ForceUpdateCanvases();
            AssertCornersInside(CornersOf(gear), CornersOf((RectTransform)FindCanvas(HudCanvasName)), GearName, HudCanvasName);
        }

        [UnityTest]
        public IEnumerator Gear_OnHud_DoesNotOverlapCoins()
        {
            yield return LoadGameFrozen();
            Transform hud = FindCanvas(HudCanvasName);
            RectTransform gear = FindChild(hud, GearName);
            Canvas.ForceUpdateCanvases();
            Vector3[] gearCorners = CornersOf(gear);
            Vector3[] coinsCorners = CornersOf(FindChild(hud, CoinsName));

            // 재화 표시의 오른쪽 옆, 같은 높이다.
            Assert.Greater(gearCorners[BottomLeft].x, coinsCorners[TopRight].x, GearName + " 이 " + CoinsName + " 의 오른쪽에 있지 않다");
            Assert.AreEqual(coinsCorners[TopLeft].y, gearCorners[TopLeft].y, LayoutTolerance, GearName + " 의 윗변이 " + CoinsName + " 과 다르다");
            Assert.AreEqual(coinsCorners[BottomLeft].y, gearCorners[BottomLeft].y, LayoutTolerance, GearName + " 의 아랫변이 " + CoinsName + " 과 다르다");

            // 윗줄의 다른 판들, 핫바, 안내와 겹치지 않는다.
            string[] others = { ClockName, CoinsName, WeatherName, FedName, FestivalFlagName, HotbarName, NoticeName };
            for (int i = 0; i < others.Length; i++)
            {
                Assert.IsFalse(Overlaps(gearCorners, CornersOf(FindChild(hud, others[i]))), GearName + " 이 " + others[i] + " 과 겹친다");
            }
        }

        [UnityTest]
        public IEnumerator Gear_OnHud_SitsAfterFestivalBeforeHotbar()
        {
            yield return LoadGameFrozen();
            Transform hud = FindCanvas(HudCanvasName);

            // 형제의 순서가 곧 그리는 순서다: 깃발 다음, 핫바 앞. 창들의 Blocker 가 톱니보다 뒤에 와서 톱니를 가린다.
            int gear = FindChild(hud, GearName).GetSiblingIndex();
            Assert.Greater(gear, FindChild(hud, FestivalFlagName).GetSiblingIndex(), GearName + " 이 " + FestivalFlagName + " 보다 앞이다");
            Assert.Less(gear, FindChild(hud, HotbarName).GetSiblingIndex(), GearName + " 이 " + HotbarName + " 보다 뒤다");
            Assert.Less(gear, FindChild(hud, ShopName).GetSiblingIndex(), GearName + " 이 가게 창보다 뒤다");
            Assert.Less(gear, FindChild(hud, PanelName).GetSiblingIndex(), GearName + " 이 설정 창보다 뒤다");
        }

        [UnityTest]
        public IEnumerator Gear_OnTitle_IsClearOfButtonsAndTitle()
        {
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            Transform canvas = FindCanvas(TitleCanvasName);
            RectTransform gear = FindChild(canvas, GearName);
            Canvas.ForceUpdateCanvases();
            Vector3[] gearCorners = CornersOf(gear);

            AssertCornersInside(gearCorners, CornersOf((RectTransform)canvas), GearName, TitleCanvasName);

            // Continue 는 저장이 있을 때만 켜지지만 자리는 늘 있다. 꺼져 있어도 모서리를 잰다.
            string[] others = { TitleTextName, ContinueButtonName, NewGameButtonName, CatName };
            for (int i = 0; i < others.Length; i++)
            {
                Assert.IsFalse(Overlaps(gearCorners, CornersOf(FindChild(canvas, others[i]))), GearName + " 이 " + others[i] + " 과 겹친다");
            }
        }

        [UnityTest]
        public IEnumerator Gear_OnBothScenes_IsInsideSafeHalfWidth()
        {
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            AssertInsideSafeHalfWidth(FindCanvas(TitleCanvasName));

            yield return LoadGameFrozen();
            AssertInsideSafeHalfWidth(FindCanvas(HudCanvasName));
        }

        [UnityTest]
        public IEnumerator Gear_OnBothScenes_HitAreaIsFingerSizeOnSmallestScreen()
        {
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            AssertHitArea(FindCanvas(TitleCanvasName));

            yield return LoadGameFrozen();
            Transform hud = FindCanvas(HudCanvasName);
            AssertHitArea(hud);

            // 핫바(펼친 판)의 칸과 같은 크기다 (손가락으로 누르기 쉬운 크기). 접힌 칸은 M10d S6a 에서 48 pt 로 커졌다.
            var slot = (RectTransform)FindChild(hud, HotbarName + "/" + HotbarPanelName + "/" + HotbarSlotZeroName);
            Assert.AreEqual(HotbarSlotSize, slot.rect.width, LayoutTolerance, "핫바 칸의 폭");
            Assert.AreEqual(HotbarSlotSize, slot.rect.height, LayoutTolerance, "핫바 칸의 높이");
        }

        [UnityTest]
        public IEnumerator Window_InGame_SitsAfterFestivalBeforeNotice()
        {
            yield return LoadGameFrozen();
            Transform hud = FindCanvas(HudCanvasName);

            int window = FindChild(hud, PanelName).GetSiblingIndex();
            Assert.Greater(window, FindChild(hud, FestivalName).GetSiblingIndex(), PanelName + " 이 " + FestivalName + " 보다 앞이다");
            Assert.Less(window, FindChild(hud, NoticeName).GetSiblingIndex(), PanelName + " 이 " + NoticeName + " 보다 뒤다");

            // 창은 가게 창과 같은 가운데이고, 타이틀로 줄만큼 위·아래로 반씩 높다 (M10d R4). 폭은 가장 좁은 화면(4:3)에 든다.
            var settings = (RectTransform)FindChild(hud, PanelName).Find(WindowPath);
            var shop = (RectTransform)FindChild(hud, ShopName).Find(WindowPath);
            Assert.AreEqual(SettingsWindowWidth, settings.sizeDelta.x, LayoutTolerance, "설정 창의 폭");
            Assert.Less(settings.sizeDelta.x, NarrowestScreenCanvasWidth, "가장 좁은 캔버스에서 설정 창이 넘친다");
            Assert.AreEqual(shop.sizeDelta.y + TitleRowExtra, settings.sizeDelta.y, LayoutTolerance, "설정 창의 높이");
            Assert.AreEqual(shop.anchoredPosition, settings.anchoredPosition, "설정 창의 자리가 가게 창과 다르다");

            // 가장 낮은 캔버스(19.5:9)에서도 위 시계 판의 아랫변과 아래 안내의 윗변 사이에 든다. 창은 캔버스의 세로 가운데에 앵커가 있다.
            var clock = (RectTransform)FindChild(hud, ClockName);
            var notice = (RectTransform)FindChild(hud, NoticeName);
            float halfCanvas = TallestScreenCanvasHeight * 0.5f;
            float windowTop = halfCanvas + settings.anchoredPosition.y + settings.sizeDelta.y * 0.5f;
            float windowBottom = halfCanvas + settings.anchoredPosition.y - settings.sizeDelta.y * 0.5f;
            float clockBottom = TallestScreenCanvasHeight + clock.anchoredPosition.y - clock.sizeDelta.y;
            float noticeTop = notice.anchoredPosition.y + notice.sizeDelta.y;
            Assert.Less(windowTop, clockBottom, "가장 낮은 캔버스에서 설정 창이 시계 판에 닿는다");
            Assert.Greater(windowBottom, noticeTop, "가장 낮은 캔버스에서 설정 창이 안내에 닿는다");
        }

        [UnityTest]
        public IEnumerator Window_Texts_FitInEnglish()
        {
            yield return LoadGameFrozen();
            SelectLocale(EnglishCode);
            yield return AssertWindowTextsFit(FindCanvas(HudCanvasName), true);

            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            SelectLocale(EnglishCode);
            yield return AssertWindowTextsFit(FindCanvas(TitleCanvasName), false);
        }

        [UnityTest]
        public IEnumerator Window_Texts_FitInKorean()
        {
            yield return LoadGameFrozen();
            SelectLocale(KoreanCode);
            yield return AssertWindowTextsFit(FindCanvas(HudCanvasName), true);

            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            SelectLocale(KoreanCode);
            yield return AssertWindowTextsFit(FindCanvas(TitleCanvasName), false);
        }

        [UnityTest]
        public IEnumerator Window_Buttons_DoNotOverlap()
        {
            yield return LoadGameFrozen();
            Transform hud = FindCanvas(HudCanvasName);
            Transform panel = FindChild(hud, PanelName);
            yield return OpenWindow(hud, true);
            Canvas.ForceUpdateCanvases();

            Vector3[] windowCorners = CornersOf(FindChild(panel, WindowPath));
            string[] names =
            {
                WindowTitleName, LanguageLabelName, CloseButtonName, LanguageButton0Name, LanguageButton1Name, HandButton0Name, HandButton1Name, TitleButtonName,
                MusicRowName, SfxRowName, VibrationRowName, GuideRowName, DividerName,
            };
            var corners = new List<Vector3[]>();
            for (int i = 0; i < names.Length; i++)
            {
                Vector3[] inner = CornersOf(FindChild(panel, WindowPath + "/" + names[i]));
                AssertCornersInside(inner, windowCorners, names[i], WindowPath);
                corners.Add(inner);
            }

            for (int i = 0; i < names.Length; i++)
            {
                for (int other = i + 1; other < names.Length; other++)
                {
                    Assert.IsFalse(Overlaps(corners[i], corners[other]), names[i] + " 과 " + names[other] + " 이 겹친다");
                }
            }

            // 창 전체가 캔버스 안이다.
            Vector3[] canvasCorners = CornersOf((RectTransform)hud);
            RectTransform[] rects = panel.GetComponentsInChildren<RectTransform>(true);
            for (int i = 0; i < rects.Length; i++)
            {
                AssertCornersInside(CornersOf(rects[i]), canvasCorners, rects[i].name, HudCanvasName);
            }

            PlayModeTestHelpers.Click(panel, CloseButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "Close 를 누른 뒤 설정 흐름이 끝남");
        }

        [UnityTest]
        public IEnumerator TitleButton_InGame_IsFingerSizedAndClearOfHandRow()
        {
            yield return LoadGameFrozen();
            Transform hud = FindCanvas(HudCanvasName);
            Transform panel = FindChild(hud, PanelName);
            yield return OpenWindow(hud, true);
            Canvas.ForceUpdateCanvases();

            // 누르는 영역이 가장 작은 화면에서도 44 pt 이상이다.
            Image image = FindChild(panel, WindowPath + "/" + TitleButtonName).GetComponent<Image>();
            float minTapSize = PlayModeTestHelpers.MinTapCanvasSize(hud.GetComponent<CanvasScaler>());
            Vector2 hit = PlayModeTestHelpers.HitSize(image);
            Assert.GreaterOrEqual(hit.x, minTapSize, "타이틀로의 누르는 영역의 폭이 가장 작은 화면에서 44 pt 보다 작다");
            Assert.GreaterOrEqual(hit.y, minTapSize, "타이틀로의 누르는 영역의 높이가 가장 작은 화면에서 44 pt 보다 작다");

            // 넓힌 누르는 영역도 조작 손 버튼의 그림과 겹치지 않고 창 안이다. 가운데는 타이틀로에 맞는다.
            RectTransform title = image.rectTransform;
            Vector3[] hitCorners = HitCornersOf(image);
            AssertCornersInside(hitCorners, CornersOf(FindChild(panel, WindowPath)), TitleButtonName, WindowPath);
            Assert.IsFalse(Overlaps(hitCorners, CornersOf(FindChild(panel, WindowPath + "/" + HandButton0Name))), "타이틀로의 누르는 영역이 오른손 버튼과 겹친다");
            Assert.IsFalse(Overlaps(hitCorners, CornersOf(FindChild(panel, WindowPath + "/" + HandButton1Name))), "타이틀로의 누르는 영역이 왼손 버튼과 겹친다");
            GameObject top = TopHit(CenterOnScreen(title));
            Assert.IsTrue(top == title.gameObject, "타이틀로의 가운데를 누르면 다른 것이 맞는다: " + (top == null ? "없음" : top.name));

            // 확인 창은 설정 창보다 뒤의 자식이라 그 위에 뜬다.
            Assert.Greater(FindChild(hud, TitleConfirmName).GetSiblingIndex(), panel.GetSiblingIndex(), "타이틀로 확인 창이 설정 창 밑에 깔린다");

            PlayModeTestHelpers.Click(panel, CloseButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "Close 를 누른 뒤 설정 흐름이 끝남");
        }

        [UnityTest]
        public IEnumerator TitleConfirm_InGame_SitsAboveTitleButtonAndGuardsFirstTaps()
        {
            // M10d R5: 타이틀로를 누른 손가락 밑에 확인 창의 예·아니오가 놓이지 않는다 (창 전체가 타이틀로의 누르는 영역 위다).
            // 막 뜬 동안은 막(WindowTapGuard)이 누름을 받아 버려, 타이틀로를 두 번 누른 둘째 누름이 답이 되지 않는다.
            yield return LoadGameFrozen();
            Transform hud = FindCanvas(HudCanvasName);
            Transform panel = FindChild(hud, PanelName);
            yield return OpenWindow(hud, true);
            Canvas.ForceUpdateCanvases();
            Image titleImage = FindChild(panel, WindowPath + "/" + TitleButtonName).GetComponent<Image>();
            Vector3[] titleHit = HitCornersOf(titleImage);
            Vector2 titleCenter = CenterOnScreen(titleImage.rectTransform);

            ModalPanel confirm = PlayModeTestHelpers.FindPanel(HudCanvasName, TitleConfirmName);
            WindowTapGuard guard = confirm.GetComponent<WindowTapGuard>();
            Assert.IsNotNull(guard, "타이틀로 확인 창에 막이 없다");
            PlayModeTestHelpers.Click(panel, TitleButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "타이틀로 확인 창이 뜸");

            // 막 켜진 그림은 한 번 그려진 뒤에야 누름에 맞는다 (MapFlowTests 의 막 시험과 같다).
            yield return null;
            Canvas.ForceUpdateCanvases();

            RectTransform window = FindChild(confirm.transform, ConfirmWindowName);
            var yes = (RectTransform)window.Find(PrimaryButtonName);
            var no = (RectTransform)window.Find(SecondaryButtonName);

            // 막 뜬 동안: 예의 가운데도 타이틀로의 가운데도 버튼이 아닌 것이 맞는다.
            Assert.IsTrue(guard.IsGuarding, "막 뜬 확인 창이 누름을 막지 않는다");
            Assert.AreEqual(TapGuardName, NameOf(TopHit(CenterOnScreen(yes))), "막 뜬 확인 창의 예가 곧바로 눌린다");
            Assert.AreEqual(TapGuardName, NameOf(TopHit(titleCenter)), "막 뜬 확인 창 밑의 타이틀로 자리가 막에 맞지 않는다");

            yield return PlayModeTestHelpers.WaitForWindowTapGuards();
            Assert.IsTrue(TopHit(CenterOnScreen(yes)) == yes.gameObject, "막이 걷힌 뒤 예의 가운데가 예에 맞지 않는다");
            Assert.IsTrue(TopHit(CenterOnScreen(no)) == no.gameObject, "막이 걷힌 뒤 아니오의 가운데가 아니오에 맞지 않는다");

            // 타이틀로를 누르던 자리는 확인 창의 어느 버튼도 아니다 (그 밑의 타이틀로도 가려져 있다).
            GameObject underFinger = TopHit(titleCenter);
            Assert.IsFalse(underFinger == yes.gameObject || underFinger == no.gameObject, "타이틀로를 누른 자리에 확인 창의 버튼이 놓였다");
            Assert.IsFalse(underFinger == titleImage.gameObject, "확인 창이 떠 있는데 타이틀로가 눌린다");

            // 창 전체가 타이틀로의 누르는 영역 위에 있고 캔버스 안이다. 버튼의 누르는 영역도 겹치지 않는다.
            Vector3[] windowCorners = CornersOf(window);
            Assert.GreaterOrEqual(windowCorners[BottomLeft].y, titleHit[TopLeft].y - LayoutTolerance, "확인 창이 타이틀로의 누르는 영역까지 내려온다");
            AssertCornersInside(windowCorners, CornersOf((RectTransform)hud), TitleConfirmName, HudCanvasName);
            Assert.IsFalse(Overlaps(titleHit, HitCornersOf(yes.GetComponent<Image>())), "타이틀로와 확인 창의 예의 누르는 영역이 겹친다");
            Assert.IsFalse(Overlaps(titleHit, HitCornersOf(no.GetComponent<Image>())), "타이틀로와 확인 창의 아니오의 누르는 영역이 겹친다");

            PlayModeTestHelpers.Click(confirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !confirm.IsOpen, "아니오로 확인 창이 닫힘");
            PlayModeTestHelpers.Click(panel, CloseButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "Close 를 누른 뒤 설정 흐름이 끝남");
        }

        [UnityTest]
        public IEnumerator TitleButton_OnTitle_IsAbsent()
        {
            // 타이틀의 설정 창에는 타이틀로가 없다 (이미 타이틀이다).
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            Transform panel = FindChild(FindCanvas(TitleCanvasName), PanelName);
            Assert.IsNull(panel.Find(WindowPath + "/" + TitleButtonName), "타이틀의 설정 창에 타이틀로가 있다");
            Assert.IsNull(panel.Find(WindowPath + "/" + GuideRowName), "타이틀의 설정 창에 저장마다의 값인 안내가 있다");
            Assert.AreEqual(WindowChildCount - 2, panel.Find(WindowPath).childCount, "타이틀의 설정 창의 자식의 수");
        }

        [UnityTest]
        public IEnumerator Gear_UnderFinger_DoesNotWalk()
        {
            // 시간을 흘린다 (걷는다면 걷는다). 톱니 밑의 월드를 누른 것으로 쳐지면 고양이가 움직인다.
            yield return LoadGame();
            Transform hud = FindCanvas(HudCanvasName);
            SettingsPanel panel = hud.Find(PanelName).GetComponent<SettingsPanel>();
            Vector3 before = Player.transform.position;

            yield return PlayModeTestHelpers.TouchAt(_touchscreen, CenterOnScreen(FindChild(hud, GearName)));
            yield return PlayModeTestHelpers.WaitUntil(() => panel.IsOpen, "톱니를 터치해 설정 창이 뜸");

            Assert.Less(Vector3.Distance(before, Player.transform.position), StillTolerance, "톱니를 눌렀는데 고양이가 걸었다");

            PlayModeTestHelpers.Click(panel, CloseButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "Close 를 누른 뒤 설정 흐름이 끝남");
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.Less(Vector3.Distance(before, Player.transform.position), StillTolerance, "창을 닫은 뒤에 고양이가 걸었다");
        }

        [UnityTest]
        public IEnumerator Gear_WithSecondFinger_StillOpensOnce()
        {
            yield return LoadGame();
            Transform hud = FindCanvas(HudCanvasName);
            SettingsPanel panel = hud.Find(PanelName).GetComponent<SettingsPanel>();
            Vector2Int startCell = PlayerCell;
            Vector2 gearPoint = CenterOnScreen(FindChild(hud, GearName));
            EventBus bus = Services.Get<EventBus>();
            bus.Subscribe<SettingsRequested>(OnSettingsRequested);
            try
            {
                // 왼손 엄지를 조이스틱 구역에 얹어 둔다 (데드존 안이라 제자리다. M10d S4b: 얹어 둔 손가락의 새 모양).
                yield return TouchStick(Vector2.zero);
                Assert.IsFalse(panel.IsOpen, "전제: 얹어 둔 엄지로는 창이 뜨지 않는다");
                Assert.AreEqual(startCell, PlayerCell, "전제: 얹어 둔 엄지로는 걷지 않는다");

                // 얹어 둔 엄지가 있어도 같은 화면의 다른 손가락이 누른 톱니가 먹힌다: 대고, 두 프레임 뒤에 뗀다.
                PlayModeTestHelpers.QueueTouch(ControlTouch, SecondFingerId, TouchPhase.Began, gearPoint);
                yield return null;
                yield return null;
                PlayModeTestHelpers.QueueTouch(ControlTouch, SecondFingerId, TouchPhase.Ended, gearPoint);
                yield return PlayModeTestHelpers.WaitUntil(() => panel.IsOpen, "엄지를 얹어 둔 채 다른 손가락으로 누른 톱니가 창을 띄움");

                // 얹어 둔 엄지를 떼는 것은 누름이 아니다. 요청은 한 번뿐이고 창도 흐름도 그대로다.
                ReleaseTouchStick();
                yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

                Assert.AreEqual(1, _requestCount, "설정 요청의 수");
                Assert.IsTrue(panel.IsOpen, "손가락을 뗀 것으로 설정 창이 닫혔다");
                Assert.IsTrue(Cycle.IsBusy, "손가락을 뗀 것으로 흐름이 풀렸다");
            }
            finally
            {
                bus.Unsubscribe<SettingsRequested>(OnSettingsRequested);
            }

            PlayModeTestHelpers.Click(panel, CloseButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "Close 를 누른 뒤 설정 흐름이 끝남");
        }

        [UnityTest]
        public IEnumerator Gear_OnHud_HasNoText()
        {
            yield return LoadGameFrozen();
            Transform gear = FindChild(FindCanvas(HudCanvasName), GearName);

            // 크림 원판 위의 톱니 그림이 곧 버튼이다 (M10d R3: 다른 HUD 처럼 원판 위). 글자가 없고 언어를 바꿔도 달라질 것이 없다.
            Assert.AreEqual(0, gear.GetComponentsInChildren<TMP_Text>(true).Length, GearName + " 아래에 글자가 있다");
            Assert.IsTrue(gear.TryGetComponent(out Image image), GearName + " 에 Image 가 없다");
            Assert.AreEqual(HudDiscSpriteName, image.sprite.name, GearName + " 의 바탕이 HUD 원판이 아니다");
            Transform icon = gear.Find(GearIconName);
            Assert.IsNotNull(icon, GearName + " 위에 톱니 그림이 없다");
            Image iconImage = icon.GetComponent<Image>();
            Assert.AreEqual(GearSpriteName, iconImage.sprite.name, GearName + " 의 그림");
            Assert.IsFalse(iconImage.raycastTarget, "톱니 그림이 누름을 가로챈다");
            Assert.IsTrue(gear.TryGetComponent(out Button button), GearName + " 에 Button 이 없다");
            Assert.AreSame(image, button.targetGraphic, GearName + " 의 버튼이 원판을 누른다");
        }

        [UnityTest]
        public IEnumerator Window_InGame_HasVolumeAndVibrationRows()
        {
            yield return LoadGameFrozen();
            Transform hud = FindCanvas(HudCanvasName);
            Transform panel = FindChild(hud, PanelName);
            Transform window = FindChild(panel, WindowPath);

            // 창의 자식은 제목, 닫기, 언어 줄(글자와 버튼 둘), 조작 손 줄(글자와 버튼 둘, M10d R2), 음량 줄 둘 (M10e S4), 진동 줄 (M10e S8), 안내 줄 (M10f S7), 타이틀로(M10d R4), 두 열 사이의 선 (M10e S10b) 뿐이다.
            Assert.AreEqual(WindowChildCount, window.childCount, "창의 자식의 수");
            string[] expected =
            {
                WindowTitleName, CloseButtonName, LanguageLabelName, LanguageButton0Name, LanguageButton1Name, "HandLabel", HandButton0Name, HandButton1Name,
                MusicRowName, SfxRowName, VibrationRowName, GuideRowName, TitleButtonName, DividerName,
            };
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.IsNotNull(window.Find(expected[i]), "창 아래에 없다: " + expected[i]);
            }
        }

        [UnityTest]
        public IEnumerator WindowTargets_OnBothScenes_AreFingerSizedAndApart()
        {
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            yield return AssertTargets(FindCanvas(TitleCanvasName), false);

            yield return LoadGameFrozen();
            yield return AssertTargets(FindCanvas(HudCanvasName), true);
        }

        [UnityTest]
        public IEnumerator Window_RowsAndNames_LineUpInTwoColumns()
        {
            // 줄의 간격이 고르고, 제목과 이름이 제 열의 왼변에 붙고, 선이 두 열 사이에 있다 (M10e S10b).
            yield return LoadGameFrozen();
            RectTransform window = FindChild(FindCanvas(HudCanvasName), PanelName + "/" + WindowPath);
            float language = FindChild(window, LanguageButton0Name).anchoredPosition.y;
            float hand = FindChild(window, HandButton0Name).anchoredPosition.y;
            float title = FindChild(window, TitleButtonName).anchoredPosition.y;
            Assert.AreEqual(language - hand, hand - title, LayoutTolerance, "게임의 창의 줄의 간격");
            AssertColumns(window);

            // 맨 아랫줄의 안내와 타이틀로도 위의 두 버튼 열을 따른다 (M10f S7).
            RectTransform guide = FindChild(window, GuideRowName);
            Assert.AreEqual(title, guide.anchoredPosition.y, LayoutTolerance, "안내 줄의 높이");
            Assert.AreEqual(LeftOf(window, "HandLabel"), LeftOf(guide, LabelName), LayoutTolerance, "안내의 이름의 왼변");
            Assert.AreEqual(LeftOf(window, HandButton0Name), LeftOf(guide, "Track"), LayoutTolerance, "안내의 스위치의 왼변");
            Assert.AreEqual(LeftOf(window, HandButton1Name), LeftOf(window, TitleButtonName), LayoutTolerance, "타이틀로의 왼변");

            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            window = FindChild(FindCanvas(TitleCanvasName), PanelName + "/" + WindowPath);
            float vibration = FindChild(window, VibrationRowName).anchoredPosition.y;
            language = FindChild(window, LanguageButton0Name).anchoredPosition.y;
            hand = FindChild(window, HandButton0Name).anchoredPosition.y;
            Assert.AreEqual(language - hand, hand - vibration, LayoutTolerance, "타이틀의 창의 줄의 간격");
            AssertColumns(window);
        }

        private static float LeftOf(Transform parent, string name)
        {
            return CornersOf(FindChild(parent, name))[BottomLeft].x;
        }

        private static void AssertColumns(RectTransform window)
        {
            string[] left = { WindowTitleName, LanguageLabelName, "HandLabel" };
            string[] right = { MusicRowName + "/" + LabelName, SfxRowName + "/" + LabelName, VibrationRowName + "/" + LabelName };
            float divider = CornersOf(FindChild(window, DividerName))[BottomLeft].x;
            Assert.Greater(divider, CornersOf(FindChild(window, LanguageButton1Name))[TopRight].x, "선이 왼쪽 열에 닿는다");
            foreach (string[] column in new[] { left, right })
            {
                float edge = CornersOf(FindChild(window, column[0]))[BottomLeft].x;
                foreach (string name in column)
                {
                    RectTransform text = FindChild(window, name);
                    Assert.AreEqual(TextAlignmentOptions.Left, text.GetComponent<TMP_Text>().alignment, name + " 의 맞춤");
                    Assert.AreEqual(edge, CornersOf(text)[BottomLeft].x, LayoutTolerance, name + " 의 왼변");
                }

                Assert.AreEqual(column == right, edge > divider, column[0] + " 의 열");
            }
        }

        // 언어와 손의 네 단추, 음량의 네 단추와 칸들의 자리, 진동 줄, 타이틀로의 누르는 영역이 가장 작은 화면에서도 44 pt 이상이고, 서로 겹치지 않고, 창 안이고, 가운데가 자기에게 맞는다.
        private IEnumerator AssertTargets(Transform canvas, bool isGame)
        {
            yield return OpenWindow(canvas, isGame);
            yield return PlayModeTestHelpers.WaitForWindowTapGuards();
            Canvas.ForceUpdateCanvases();
            Transform panel = FindChild(canvas, PanelName);
            Vector3[] windowCorners = CornersOf(FindChild(panel, WindowPath));
            float minTapSize = PlayModeTestHelpers.MinTapCanvasSize(canvas.GetComponent<CanvasScaler>());
            var hits = new List<Vector3[]>();
            var targets = new List<string>
            {
                LanguageButton0Name, LanguageButton1Name, HandButton0Name, HandButton1Name, MusicRowName + "/" + PipAreaName, SfxRowName + "/" + PipAreaName,
                MusicRowName + "/" + LessButtonName, MusicRowName + "/" + MoreButtonName, SfxRowName + "/" + LessButtonName, SfxRowName + "/" + MoreButtonName,
                VibrationRowName,
            };
            if (isGame)
            {
                targets.Add(TitleButtonName);
                targets.Add(GuideRowName);
            }

            foreach (string target in targets)
            {
                string where = canvas.name + "/" + target;
                Image image = FindChild(panel, WindowPath + "/" + target).GetComponent<Image>();
                Vector2 size = PlayModeTestHelpers.HitSize(image);
                Assert.GreaterOrEqual(size.x, minTapSize, where + " 의 누르는 영역의 폭");
                Assert.GreaterOrEqual(size.y, minTapSize, where + " 의 누르는 영역의 높이");
                AssertCornersInside(HitCornersOf(image), windowCorners, where, WindowPath);
                GameObject top = TopHit(CenterOnScreen(image.rectTransform));
                Assert.IsTrue(top == image.gameObject, where + " 의 가운데를 누르면 다른 것이 맞는다: " + NameOf(top));
                hits.Add(HitCornersOf(image));
            }

            for (int i = 0; i < hits.Count; i++)
            {
                for (int other = i + 1; other < hits.Count; other++)
                {
                    Assert.IsFalse(Overlaps(hits[i], hits[other]), canvas.name + " 의 누르는 영역이 겹친다: " + i + ", " + other);
                }
            }

            PlayModeTestHelpers.Click(panel, CloseButtonName);
            if (isGame)
            {
                yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "Close 를 누른 뒤 설정 흐름이 끝남");
            }
        }

        [UnityTest]
        public IEnumerator Window_OnTitle_FitsBetweenGearAndStartOnLowestCanvas()
        {
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            Transform canvas = FindCanvas(TitleCanvasName);
            RectTransform window = FindChild(canvas, PanelName + "/" + WindowPath);
            RectTransform start = FindChild(canvas, NewGameButtonName);
            float top = window.anchoredPosition.y + window.sizeDelta.y * 0.5f;
            float bottom = window.anchoredPosition.y - window.sizeDelta.y * 0.5f;

            // 창과 Start 는 가운데에, 톱니는 위에 매달린다. 창이 Start 를 반쯤 덮으면 눌리지 않는 단추의 아랫도리만 보인다.
            Assert.Less(top, TallestScreenCanvasHeight * 0.5f - GearTop - GearSize, "가장 낮은 캔버스에서 설정 창이 톱니에 닿는다");
            Assert.Greater(bottom, start.anchoredPosition.y + start.sizeDelta.y * 0.5f, "설정 창이 Start 를 덮는다");
        }

        [UnityTest]
        public IEnumerator Vibration_OnDeviceWithoutIt_HidesTheRowAndClosesTheGap()
        {
            // 타이틀: 창과 그림자가 한 줄만큼 낮아지고 내용은 윗변에서의 자리를 지킨다. 진동을 내는 기기로 바꿔 다시 열면 돌아온다.
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            Transform canvas = FindCanvas(TitleCanvasName);
            RectTransform window = FindChild(canvas, PanelName + "/" + WindowPath);
            RectTransform shadow = FindChild(canvas, PanelName + "/" + WindowPath + "Shadow");
            RectTransform music = FindChild(window, MusicRowName);
            RectTransform sfx = FindChild(window, SfxRowName);
            RectTransform vibration = FindChild(window, VibrationRowName);
            float rowPitch = sfx.anchoredPosition.y - vibration.anchoredPosition.y;
            RectTransform divider = FindChild(window, DividerName);
            float dividerHeight = divider.rect.height;
            float height = window.rect.height;
            float shadowHeight = shadow.rect.height;
            Vector2 place = window.anchoredPosition;
            float musicFromTop = CornersOf(window)[TopLeft].y - CornersOf(music)[TopLeft].y;

            foreach (bool isSupported in new[] { false, true, false })
            {
                UseHaptics(new RecordingHaptics(isSupported));
                yield return OpenWindow(canvas, false);
                Canvas.ForceUpdateCanvases();
                float change = isSupported ? 0f : rowPitch;
                Assert.AreEqual(isSupported, vibration.gameObject.activeSelf, "진동 줄이 보이는가");
                Assert.AreEqual(height - change, window.rect.height, LayoutTolerance, "타이틀 창의 높이");
                Assert.AreEqual(shadowHeight - change, shadow.rect.height, LayoutTolerance, "타이틀 창 그림자의 높이");
                Assert.AreEqual(place, window.anchoredPosition, "타이틀 창의 자리");
                Assert.AreEqual(dividerHeight - change, divider.rect.height, LayoutTolerance, "두 열 사이의 선의 길이");
                Assert.AreEqual(musicFromTop, CornersOf(window)[TopLeft].y - CornersOf(music)[TopLeft].y, LayoutTolerance, "윗변에서 음악 줄까지");
                PlayModeTestHelpers.Click(FindChild(canvas, PanelName), CloseButtonName);
            }

            // 게임: 안내와 타이틀로가 있어 창도 그 줄도 그대로이고, 선만 오른쪽 열의 남은 두 줄만큼으로 짧아진다.
            yield return LoadGameFrozen();
            Transform hud = FindCanvas(HudCanvasName);
            RectTransform titleButton = FindChild(hud, PanelName + "/" + WindowPath + "/" + TitleButtonName);
            RectTransform guide = FindChild(hud, PanelName + "/" + WindowPath + "/" + GuideRowName);
            Vector2 titlePlace = titleButton.anchoredPosition;
            Vector2 guidePlace = guide.anchoredPosition;
            yield return OpenWindow(hud, true);
            Assert.IsFalse(FindChild(hud, PanelName + "/" + WindowPath + "/" + VibrationRowName).gameObject.activeSelf);
            Assert.AreEqual(titlePlace, titleButton.anchoredPosition, "진동 줄이 없을 때 타이틀로의 자리");
            Assert.AreEqual(guidePlace, guide.anchoredPosition, "진동 줄이 없을 때 안내의 자리");
            Assert.Greater(
                CornersOf(FindChild(hud, PanelName + "/" + WindowPath + "/" + DividerName))[BottomLeft].y, CornersOf(titleButton)[TopLeft].y, "빈 자리 옆에 선이 남았다");
            PlayModeTestHelpers.Click(FindChild(hud, PanelName), CloseButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "Close 를 누른 뒤 설정 흐름이 끝남");
        }

        private void OnSettingsRequested(SettingsRequested message)
        {
            _requestCount++;
        }

        private static Transform FindCanvas(string canvasName)
        {
            GameObject canvas = GameObject.Find(canvasName);
            Assert.IsNotNull(canvas, "캔버스가 없다: " + canvasName);
            return canvas.transform;
        }

        // 꺼져 있는 자식도 찾는다. 경로의 마디는 / 로 잇는다.
        private static RectTransform FindChild(Transform parent, string childPath)
        {
            Transform child = parent.Find(childPath);
            Assert.IsNotNull(child, parent.name + " 아래에 없다: " + childPath);
            return child as RectTransform;
        }

        private static Vector3[] CornersOf(RectTransform rect)
        {
            var corners = new Vector3[CornerCount];
            rect.GetWorldCorners(corners);
            return corners;
        }

        private static Vector3[] CornersOf(Transform transform)
        {
            return CornersOf((RectTransform)transform);
        }

        // 그림의 누르는 영역(raycastPadding 으로 넓힌 것)의 월드 모서리. 순서는 GetWorldCorners 와 같다.
        private static Vector3[] HitCornersOf(Image image)
        {
            RectTransform rect = image.rectTransform;
            Vector4 padding = image.raycastPadding;
            Vector2 min = rect.rect.min + new Vector2(padding.x, padding.y);
            Vector2 max = rect.rect.max - new Vector2(padding.z, padding.w);
            return new[]
            {
                rect.TransformPoint(min), rect.TransformPoint(new Vector2(min.x, max.y)), rect.TransformPoint(max), rect.TransformPoint(new Vector2(max.x, min.y)),
            };
        }

        private static string NameOf(GameObject target)
        {
            return target == null ? "없음" : target.name;
        }

        // 두 사각형이 오차보다 넓게 겹치면 true (둘 다 돌지 않은 사각형이다).
        private static bool Overlaps(Vector3[] first, Vector3[] second)
        {
            return first[BottomLeft].x < second[TopRight].x - LayoutTolerance
                && second[BottomLeft].x < first[TopRight].x - LayoutTolerance
                && first[BottomLeft].y < second[TopRight].y - LayoutTolerance
                && second[BottomLeft].y < first[TopRight].y - LayoutTolerance;
        }

        // inner 의 네 모서리가 outer 의 왼쪽 아래와 오른쪽 위 사이에 있어야 한다 (둘 다 돌지 않은 사각형이다).
        private static void AssertCornersInside(Vector3[] inner, Vector3[] outer, string innerName, string outerName)
        {
            string prefix = innerName + " 이 " + outerName + " 의 ";
            for (int i = 0; i < inner.Length; i++)
            {
                Assert.GreaterOrEqual(inner[i].x, outer[BottomLeft].x - LayoutTolerance, prefix + "왼쪽으로 나간다");
                Assert.LessOrEqual(inner[i].x, outer[TopRight].x + LayoutTolerance, prefix + "오른쪽으로 나간다");
                Assert.GreaterOrEqual(inner[i].y, outer[BottomLeft].y - LayoutTolerance, prefix + "아래로 나간다");
                Assert.LessOrEqual(inner[i].y, outer[TopRight].y + LayoutTolerance, prefix + "위로 나간다");
            }
        }

        // 그 사각형의 한가운데의 화면 좌표 (피벗이 아니다).
        private static Vector2 CenterOnScreen(RectTransform rect)
        {
            return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        }

        // 그 화면 좌표에서 탭을 받는 맨 위의 UI. 없으면 null.
        private static GameObject TopHit(Vector2 screenPoint)
        {
            var pointer = new PointerEventData(EventSystem.current) { position = screenPoint };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            return hits.Count > 0 ? hits[0].gameObject : null;
        }

        // 톱니의 양쪽 변이 화면 가운데에서 세이프 영역의 반폭 안이다 (캔버스 단위).
        private static void AssertInsideSafeHalfWidth(Transform canvas)
        {
            Canvas.ForceUpdateCanvases();
            var canvasRect = (RectTransform)canvas;
            Vector3[] corners = CornersOf(FindChild(canvas, GearName));
            for (int i = 0; i < corners.Length; i++)
            {
                float fromCenter = canvasRect.InverseTransformPoint(corners[i]).x - canvasRect.rect.center.x;
                Assert.LessOrEqual(Mathf.Abs(fromCenter), SafeHalfWidthAtNineteenHalfByNine, canvas.name + " 의 " + GearName + " 이 세이프 영역 밖이다");
            }
        }

        // 누르는 영역이 그림보다 사방으로 HitPadding 만큼 넓다 (120 × 120). 실제 레이캐스트로도 17 은 맞고 19 는 빗나간다.
        private static void AssertHitArea(Transform canvas)
        {
            Canvas.ForceUpdateCanvases();
            RectTransform gear = FindChild(canvas, GearName);
            Image image = gear.GetComponent<Image>();
            Assert.IsNotNull(image, canvas.name + " 의 " + GearName + " 에 Image 가 없다");
            Assert.AreEqual(new Vector4(-HitPadding, -HitPadding, -HitPadding, -HitPadding), image.raycastPadding, canvas.name + " 의 raycastPadding");
            float minTapSize = PlayModeTestHelpers.MinTapCanvasSize(canvas.GetComponent<CanvasScaler>());
            Vector2 hit = PlayModeTestHelpers.HitSize(image);
            Assert.GreaterOrEqual(hit.x, minTapSize, canvas.name + " 의 누르는 영역의 폭이 가장 작은 화면에서 44 pt 보다 작다");
            Assert.GreaterOrEqual(hit.y, minTapSize, canvas.name + " 의 누르는 영역의 높이가 가장 작은 화면에서 44 pt 보다 작다");

            float halfWidth = gear.rect.width * 0.5f;
            GameObject near = TopHit(PointRightOfCenter(gear, halfWidth + OutsideHit));
            Assert.IsTrue(near == gear.gameObject, canvas.name + " 의 " + GearName + " 밖 " + OutsideHit + " 이 톱니에 맞지 않는다: " + (near == null ? "없음" : near.name));
            GameObject far = TopHit(PointRightOfCenter(gear, halfWidth + OutsideMiss));
            Assert.IsFalse(far == gear.gameObject, canvas.name + " 의 " + GearName + " 밖 " + OutsideMiss + " 이 톱니에 맞는다");
        }

        // 사각형의 가운데에서 오른쪽으로 캔버스 단위 distance 만큼 떨어진 화면 좌표.
        private static Vector2 PointRightOfCenter(RectTransform rect, float distance)
        {
            Vector3 world = rect.TransformPoint(new Vector3(rect.rect.center.x + distance, rect.rect.center.y, 0f));
            return RectTransformUtility.WorldToScreenPoint(null, world);
        }

        // 창을 연다. Game 은 톱니의 요청으로 흐름을 열고, Title 은 톱니가 창을 직접 연다. 한 프레임을 넘겨 그려지게 한다.
        private IEnumerator OpenWindow(Transform canvas, bool isGame)
        {
            Transform gear = FindChild(canvas, GearName);
            gear.GetComponent<Button>().onClick.Invoke();
            SettingsPanel panel = canvas.Find(PanelName).GetComponent<SettingsPanel>();
            Assert.IsTrue(panel.IsOpen, "설정 창이 열리지 않았다");
            if (isGame)
            {
                Assert.IsTrue(Cycle.IsBusy, "설정 창이 떴는데 흐름이 잠기지 않았다");
            }

            yield return null;
        }

        // 창을 열어 모든 글자가 상자에 들어가는지 본 뒤 닫는다. 지금 언어(SelectedLocale)의 글자로 본다.
        private IEnumerator AssertWindowTextsFit(Transform canvas, bool isGame)
        {
            yield return OpenWindow(canvas, isGame);
            Transform panel = canvas.Find(PanelName);
            Canvas.ForceUpdateCanvases();
            string code = LocalizationSettings.SelectedLocale.Identifier.Code;

            var paths = new List<string>
            {
                WindowPath + "/" + WindowTitleName,
                WindowPath + "/" + LanguageLabelName,
                WindowPath + "/HandLabel",
                WindowPath + "/" + CloseButtonName + "/" + LabelName,
                WindowPath + "/" + LanguageButton0Name + "/" + LabelName,
                WindowPath + "/" + LanguageButton1Name + "/" + LabelName,
                WindowPath + "/" + HandButton0Name + "/" + LabelName,
                WindowPath + "/" + HandButton1Name + "/" + LabelName,
                WindowPath + "/" + MusicRowName + "/" + LabelName,
                WindowPath + "/" + SfxRowName + "/" + LabelName,
                WindowPath + "/" + VibrationRowName + "/" + LabelName,
            };
            if (isGame)
            {
                paths.Add(WindowPath + "/" + TitleButtonName + "/" + LabelName);
                paths.Add(WindowPath + "/" + GuideRowName + "/" + LabelName);
            }

            for (int i = 0; i < paths.Count; i++)
            {
                Transform label = panel.Find(paths[i]);
                Assert.IsNotNull(label, PanelName + " 아래에 없다: " + paths[i]);
                TMP_Text text = label.GetComponent<TMP_Text>();
                string where = canvas.name + "/" + paths[i] + " (" + code + ", '" + text.text + "')";
                Assert.IsTrue(text.gameObject.activeInHierarchy, where + " 이 꺼져 있어 글자를 잴 수 없다");
                Assert.IsFalse(string.IsNullOrEmpty(text.text), where + " 에 글자가 없다");
                text.ForceMeshUpdate();
                Assert.IsFalse(text.isTextOverflowing, where + " 이 세로로 넘친다");
                Assert.LessOrEqual(text.GetPreferredValues().x, text.rectTransform.rect.width + LayoutTolerance, where + " 이 가로로 넘친다");
            }

            PlayModeTestHelpers.Click(panel, CloseButtonName);
            if (isGame)
            {
                yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "Close 를 누른 뒤 설정 흐름이 끝남");
            }
        }
    }
}
