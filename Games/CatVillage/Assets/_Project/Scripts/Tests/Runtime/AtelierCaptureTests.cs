using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.UI;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 사람과 리뷰어가 보는 화면을 남긴다 (M11b S11): 공방의 단계 0·1·2 의 목장 (지역을 통째로, 그리고 공방의 터를 가까이), 표지판과 설비 앞에 선 화면,
    /// 칸의 점 (빔, 익는 중, 다 됨) 과 동작 버튼의 꺼내기·넣기, 짓는 순간의 이어진 프레임, 짓기와 넓히기의 확인 창 (두 언어), 알림과 아침의 정산.
    /// CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class AtelierCaptureTests : SceneTestBase
    {
        private const string QuestSectionId = "quest";
        private const string EconomySectionId = "economy";
        private const string ExpandConfirmName = "UI_ExpandConfirm";
        private const string KoreanCode = "ko";
        private const string EnglishCode = "en";
        private const string PngExtension = ".png";

        private const string RanchFilePrefix = "m11b_s11_ranch_level";
        private const string LotFilePrefix = "m11b_s11_lot_level";
        private const string ScreenFilePrefix = "m11b_s11_screen_level";
        private const string RiseFilePrefix = "m11b_s11_rise_level";
        private const string StatesLotFileName = "m11b_s11_states_lot.png";
        private const string StatesFilePrefix = "m11b_s11_states_";
        private const string ConfirmFilePrefix = "m11b_s11_confirm_";
        private const string NoticeFilePrefix = "m11b_s11_notice_";
        private const string SummaryFilePrefix = "m11b_s11_summary_";
        private const string AboveFilePrefix = "m11b_s18_above_";
        private const string SeasonFilePrefix = "m11b_s18_level2_";
        private const string ReviewFilePrefix = "m11b_s18b_";

        // 캡처: 16:9 와, 홈 막대가 있는 가장 낮은 캔버스 (19.5:9. 390 pt 중 21 pt).
        private const int NormalWidth = 1334;
        private const int NormalHeight = 750;
        private const int WideWidth = 1688;
        private const int WideHeight = 780;
        private const float HomeBarRatio = 21f / 390f;

        private const string CheeseVatId = "CheeseVat";
        private const string PickleJarId = "PickleJar";
        private const string AgingShelfId = "AgingShelf";
        // 화면 문구 (한국어). 창의 글이 지을 때와 넓힐 때 다른지 여기서도 본다.
        private const string KoreanBuildTitle = "공방 짓기";
        private const string KoreanBuildLabel = "짓기";
        private const string KoreanExpandTitle = "공방 넓히기";
        private const string KoreanExpandLabel = "넓히기";

        private const int BuildPrice = 4000;
        private const int SecondPrice = 12000;
        private const int ShortCoins = 1500;
        private const int BaseLevel = 0;
        private const int FirstLevel = 1;
        private const int MaxLevel = 2;
        private const int FirstDay = 1;
        private const int StartDay = 5;
        private const int NextDay = 6;
        private const int NoonMinute = 720;

        // 가을과 겨울의 첫날 (계절은 28 일이다), 밤 11 시.
        private const int FirstAutumnDay = 57;
        private const int FirstWinterDay = 85;
        private const int NightMinute = 1380;

        // 지역을 통째로 찍는 크기 (칸마다 픽셀) 와, 위 가장자리의 나무가 솟는 만큼 더 찍는 높이 (칸).
        private const int WholePixelsPerUnit = 60;
        private const float TopMargin = 2f;
        private const int DepthBits = 24;
        private const float Half = 0.5f;

        // 설비에 붙어 선 고양이의 발은 칸의 가운데보다 이만큼 아래다 (칸의 반에서 몸의 반지름 0.3 을 뺀 것).
        private const float PressedDrop = 0.2f;

        // 산 프레임을 0 으로 세어 짓는 순간을 찍는 프레임들. 60 fps 라 6 프레임이 0.1 초다.
        private const float FrameSeconds = 1f / 60f;
        private static readonly int[] s_riseFrames = { 4, 8, 12, 18, 26, 36 };

        // 공방의 터만 가까이 찍는 범위 (칸: 왼쪽 아래와 크기) 와 크기 (칸마다 픽셀).
        private const int LotPixelsPerUnit = 110;
        private readonly Vector2Int _lotMin = new Vector2Int(3, 3);
        private readonly Vector2Int _lotSize = new Vector2Int(14, 6);

        private readonly Vector2Int _leftOfSign = new Vector2Int(8, 5);
        private readonly Vector2Int _leftOfVat = new Vector2Int(11, 5);
        private readonly Vector2Int _leftOfJar = new Vector2Int(13, 5);
        private readonly Vector2Int _belowJar = new Vector2Int(14, 4);
        private readonly Vector2Int _aboveVat = new Vector2Int(12, 6);
        private readonly Vector2Int _aboveJar = new Vector2Int(14, 6);
        private readonly Vector2Int _aboveShelf = new Vector2Int(9, 6);
        private readonly Vector2Int _belowVat = new Vector2Int(12, 4);

        [TearDown]
        public void TearDownFrameTime()
        {
            Time.captureDeltaTime = 0f;
        }

        [UnityTest]
        public IEnumerator Capture_Atelier_EveryLevel()
        {
            string directory = RequireCaptureDirectory();

            yield return LoadAtelier(PlayModeTestHelpers.AtelierJson(BaseLevel), BuildPrice + SecondPrice, null);
            for (int level = 0; level <= Atelier.MaxLevel; level++)
            {
                if (level > 0)
                {
                    Assert.IsTrue(Atelier.BuyExpansion(), level + " 단계를 사지 못했다");
                    yield return LetExpansionCuesFinish();
                    yield return PlayModeTestHelpers.WaitUntil(() => !Notice.IsVisible, "알림이 사라짐");
                }

                // 고양이는 표지판 (끝 단계에는 숙성 선반) 왼쪽에서 오른쪽을 본다.
                StandFacing(_leftOfSign, Vector2Int.right);
                yield return null;
                yield return null;
                RenderArea(World.CurrentRegion.WorldBounds, TopMargin, WholePixelsPerUnit, Path.Combine(directory, RanchFilePrefix + level + PngExtension));
                RenderArea(LotBounds(), 0f, LotPixelsPerUnit, Path.Combine(directory, LotFilePrefix + level + PngExtension));
                SaveShot(directory, ScreenFilePrefix + level + PngExtension);
            }
        }

        [UnityTest]
        public IEnumerator Capture_BuildingAndExpanding_FramesOfTheRise()
        {
            // 짓는 순간과 넓히는 순간을 이어진 프레임으로 (60 fps 로 고정한 게임 시간). 터만 가까이 찍는다.
            string directory = RequireCaptureDirectory();
            yield return LoadAtelier(PlayModeTestHelpers.AtelierJson(BaseLevel), BuildPrice + SecondPrice, null);
            ExpansionCues cues = Object.FindAnyObjectByType<ExpansionCues>();
            StandFacing(_leftOfSign, Vector2Int.right);
            Time.timeScale = 1f;
            Time.captureDeltaTime = FrameSeconds;
            yield return null;
            for (int level = 1; level <= Atelier.MaxLevel; level++)
            {
                Assert.IsTrue(Atelier.BuyExpansion(), level + " 단계를 사지 못했다");
                int frame = 0;
                for (int i = 0; i < s_riseFrames.Length; i++)
                {
                    while (frame < s_riseFrames[i])
                    {
                        yield return null;
                        frame++;
                    }

                    string name = RiseFilePrefix + level + "_f" + s_riseFrames[i].ToString("D2") + PngExtension;
                    RenderArea(LotBounds(), 0f, LotPixelsPerUnit, Path.Combine(directory, name));
                }

                yield return PlayModeTestHelpers.WaitUntil(() => !cues.IsBusy, "솟는 연출이 끝남");
            }
        }

        [UnityTest]
        public IEnumerator Capture_SlotStates_DotsAndTheCollectAndLoadButtons()
        {
            string directory = RequireCaptureDirectory();

            // 치즈 통: 다 됨 둘, 익는 중 하나, 빔 하나. 절임 항아리: 익는 중 넷 (할 일 없음). 숙성 선반: 다 됨 하나, 빔 셋.
            string ready = Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, StartDay);
            string busyCheese = Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, NextDay);
            string busyEgg = Slot(PickleJarId, PlayModeTestHelpers.PickledEggItemId, NextDay);
            yield return LoadAtelier(
                PlayModeTestHelpers.AtelierJson(
                    MaxLevel, ready, ready, busyCheese, busyEgg, busyEgg, busyEgg, busyEgg,
                    Slot(AgingShelfId, PlayModeTestHelpers.AgedCheeseItemId, StartDay)),
                0,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, 3)));

            StandFacing(_belowJar, Vector2Int.left);
            yield return null;
            yield return null;
            RenderArea(LotBounds(), 0f, LotPixelsPerUnit, Path.Combine(directory, StatesLotFileName));

            // 다 된 것이 있는 치즈 통 앞: 동작 버튼이 꺼내기다.
            StandFacing(_leftOfVat, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Collect, Player.Offer.Kind, "전제: 꺼내기");
            SaveShot(directory, StatesFilePrefix + "collect" + PngExtension);

            // 꺼낸 뒤: 빈 칸이 있어 넣기다 (꺼낸 누름에서 손을 떼고 잠깐 지난 뒤에, S18).
            Assert.IsTrue(Act(), "꺼내기가 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(() => Player.Offer.Kind == ActionKind.Load, "꺼낸 뒤의 틈이 지나 넣기가 됨");
            yield return null;
            SaveShot(directory, StatesFilePrefix + "load" + PngExtension);

            // 익는 중인 절임 항아리 앞: 들여다보기다 (누르면 언제 다 되는지 말한다, S18).
            StandFacing(_leftOfJar, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Open, Player.Offer.Kind, "전제: 익는 동안은 들여다보기다");
            SaveShot(directory, StatesFilePrefix + "busy" + PngExtension);

            // 재료가 없을 때의 안내 한 줄 (두 언어). 그 설비가 내는 것과 같은 이벤트로 띄운다 (누르는 길은 AtelierWorldTests 가 본다).
            foreach (string code in new[] { EnglishCode, KoreanCode })
            {
                SelectLocale(code);
                Services.Get<EventBus>().Publish(new StationIngredientMissing(PickleJarId));
                yield return null;
                Assert.IsTrue(Notice.IsVisible, "재료의 안내가 없다");
                SaveShot(directory, NoticeFilePrefix + "needs_" + code + PngExtension);
            }

            SelectLocale(EnglishCode);
        }

        [UnityTest]
        public IEnumerator Capture_StandingAboveAStation_TheDotsAndTheCat()
        {
            // 설비 바로 위 칸에서 아래를 보고 선 고양이 (S18 V1): 길에서 내려와 서는 가장 흔한 자리다. 칸의 점이 고양이를 덮지도, 고양이 뒤로 숨지도 않아야 한다.
            string directory = RequireCaptureDirectory();

            // 1 단계: 치즈 통에 익는 것 하나, 빈 칸 하나.
            string busyCheese = Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, NextDay);
            yield return LoadAtelier(PlayModeTestHelpers.AtelierJson(FirstLevel, busyCheese), 0, null);
            yield return ShootAbove(directory, _aboveVat, "level1_vat");
            yield return ShootAbove(directory, _aboveJar, "level1_jar");

            // 2 단계: 치즈 통은 다 됨 둘 (판이 뛴다), 숙성 선반은 이틀 남은 것과 하루 남은 것, 절임 항아리는 비었다.
            string ready = Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, StartDay);
            yield return LoadAtelier(
                PlayModeTestHelpers.AtelierJson(
                    MaxLevel, ready, ready, busyCheese, Slot(AgingShelfId, PlayModeTestHelpers.AgedCheeseItemId, NextDay),
                    Slot(AgingShelfId, PlayModeTestHelpers.AgedCheeseItemId, NextDay + 1)),
                0, null);
            yield return ShootAbove(directory, _aboveVat, "level2_vat_ready");
            yield return ShootAbove(directory, _aboveShelf, "level2_shelf");
            yield return ShootAbove(directory, _aboveJar, "level2_jar");

            // 아래에서 올려다보는 자리와 옆 자리 (점이 제자리에 있다).
            StandFacing(_belowVat, Vector2Int.up);
            yield return SettleDots();
            SaveShot(directory, AboveFilePrefix + "level2_vat_from_below" + PngExtension);
            RenderArea(LotBounds(), 0f, LotPixelsPerUnit, Path.Combine(directory, AboveFilePrefix + "level2_lot_from_below" + PngExtension));
        }

        [UnityTest]
        public IEnumerator Capture_LevelTwo_InAutumnWinterAndAtNight()
        {
            // 2 단계의 오두막과 설비 셋이 가을의 풀, 겨울의 눈, 밤의 어둠에 묻히지 않는지 직접 본다 (S18 V7). 칸의 점도 세 상태가 다 있다.
            string directory = RequireCaptureDirectory();
            yield return ShootLevelTwo(directory, FirstAutumnDay, NoonMinute, "autumn");
            yield return ShootLevelTwo(directory, FirstWinterDay, NoonMinute, "winter");
            yield return ShootLevelTwo(directory, StartDay, NightMinute, "night");
        }

        [UnityTest]
        public IEnumerator Capture_ConfirmWindow_BuildAndExpandInBothLocales()
        {
            string directory = RequireCaptureDirectory();
            string[] codes = { EnglishCode, KoreanCode };

            // 짓기: 재화가 넉넉한 창 (제목과 첫 버튼이 "짓기", 집들이 선물의 줄).
            yield return LoadAtelier(PlayModeTestHelpers.AtelierJson(BaseLevel), BuildPrice, null);
            ModalPanel confirm = PlayModeTestHelpers.FindPanel(HudCanvasName, ExpandConfirmName);
            foreach (string code in codes)
            {
                SelectLocale(code);
                yield return OpenConfirm(confirm);
                Assert.IsTrue(confirm.IsPrimaryInteractable, "전제: 넉넉한 창");
                if (code == KoreanCode)
                {
                    Assert.AreEqual(KoreanBuildTitle, confirm.TitleText);
                    Assert.AreEqual(KoreanBuildLabel, confirm.PrimaryLabelText);
                }

                SaveShot(directory, ConfirmFilePrefix + "build_" + code + PngExtension);
                if (code == KoreanCode)
                {
                    break;
                }

                PlayModeTestHelpers.Click(confirm, SecondaryButtonName);
                yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "창이 닫힘");
            }

            // 한국어 창에서 짓고, 오두막과 설비가 다 솟은 뒤 (1 초 안) 아직 떠 있는 알림과 함께 찍는다.
            PlayModeTestHelpers.Click(confirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "짓기로 창이 닫힘");
            yield return LetExpansionCuesFinish();
            Assert.IsTrue(Notice.IsVisible, "알림을 찍기 전에 사라졌다");
            SaveShot(directory, NoticeFilePrefix + "built_ko" + PngExtension);

            // 넓히기: 재화가 모자란 창 (제목과 첫 버튼이 "넓히기", 모자란 수).
            SelectLocale(EnglishCode);
            yield return LoadAtelier(PlayModeTestHelpers.AtelierJson(FirstLevel), ShortCoins, null);
            confirm = PlayModeTestHelpers.FindPanel(HudCanvasName, ExpandConfirmName);
            foreach (string code in codes)
            {
                SelectLocale(code);
                yield return OpenConfirm(confirm);
                Assert.IsFalse(confirm.IsPrimaryInteractable, "전제: 모자란 창");
                if (code == KoreanCode)
                {
                    Assert.AreEqual(KoreanExpandTitle, confirm.TitleText);
                    Assert.AreEqual(KoreanExpandLabel, confirm.PrimaryLabelText);
                }

                SaveShot(directory, ConfirmFilePrefix + "expand_short_" + code + PngExtension);
                PlayModeTestHelpers.Click(confirm, SecondaryButtonName);
                yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "창이 닫힘");
            }

            SelectLocale(EnglishCode);
        }

        [UnityTest]
        public IEnumerator Capture_MorningSummary_WithTheAtelierLineInBothLocales()
        {
            string directory = RequireCaptureDirectory();
            string cheese = Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, NextDay);
            foreach (string code in new[] { EnglishCode, KoreanCode })
            {
                SelectLocale(EnglishCode);
                yield return LoadAtelier(PlayModeTestHelpers.AtelierJson(FirstLevel, cheese, cheese), 0, null);
                SelectLocale(code);
                yield return SleepToSummary();
                yield return null;
                SaveShot(directory, SummaryFilePrefix + code + PngExtension);
                yield return DismissSummary();
            }

            SelectLocale(EnglishCode);
        }

        [UnityTest]
        public IEnumerator Capture_ReviewFixes_TurnSpentBadgeBusyNoticesConfirmAndSummary([Values(EnglishCode, KoreanCode)] string locale)
        {
            // S18 리뷰 고침 차례 2 의 화면: 곁의 설비로 돌아서기 (옅은 꺾쇠와 옅은 넣기 그림), 넣을 때의 "-1" 딱지, 익는 설비의 안내 둘,
            // "직접 올려요" 가 붙은 넓히기 창, "공방에서 기다리는 것" 이 든 아침의 정산. 16:9 와 19.5:9 두 장씩.
            string directory = RequireCaptureDirectory();
            string busyCheese = Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, NextDay);
            string busyEgg = Slot(PickleJarId, PlayModeTestHelpers.PickledEggItemId, NextDay);
            string aging = Slot(AgingShelfId, PlayModeTestHelpers.AgedCheeseItemId, NextDay + 1);
            yield return LoadAtelier(
                PlayModeTestHelpers.AtelierJson(MaxLevel, busyCheese, busyEgg, busyEgg, busyEgg, busyEgg, aging, aging, aging, aging),
                0,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, 3)));
            SelectLocale(locale);

            // 치즈 통의 아래 칸에서 오른쪽을 본다: 돌아서기.
            StandFacing(_belowVat, Vector2Int.right);
            yield return null;
            yield return null;
            yield return SettleDots();
            Assert.AreEqual(ActionKind.Turn, Player.Offer.Kind, "전제: 돌아서기");
            SaveBoth(directory, "turn_" + locale);

            // 누르면 돌아서고, 그다음 누름이 넣는다: 핫바 위에 "-1" 과 우유.
            Assert.IsTrue(Act(), "돌아서기가 거절됐다");
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Load, Player.Offer.Kind, "전제: 넣기");
            SaveBoth(directory, "load_" + locale);
            Assert.IsTrue(Act(), "넣기가 거절됐다");
            yield return null;
            Assert.IsTrue(Hotbar.IsGainShown, "넣었는데 딱지가 없다");
            SaveBoth(directory, "spent_" + locale);

            // 칸이 전부 익는 중인 설비를 누른다: 내일 아침 (절임 항아리), 남은 밤의 수 (숙성 선반).
            StandFacing(_leftOfJar, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Open, Player.Offer.Kind, "전제: 들여다보기");
            Assert.IsTrue(Act());
            yield return null;
            Assert.IsTrue(Notice.IsVisible, "익는 설비의 안내가 없다");
            SaveBoth(directory, "busy_tomorrow_" + locale);
            StandFacing(_leftOfSign, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.IsTrue(Act());
            yield return null;
            SaveBoth(directory, "busy_nights_" + locale);

            // 넓히기 창: 숙성 선반은 일꾼이 채우지 않는다는 한 줄.
            SelectLocale(EnglishCode);
            yield return LoadAtelier(PlayModeTestHelpers.AtelierJson(FirstLevel), SecondPrice, null);
            ModalPanel confirm = PlayModeTestHelpers.FindPanel(HudCanvasName, ExpandConfirmName);
            SelectLocale(locale);
            yield return OpenConfirm(confirm);
            SaveBoth(directory, "confirm_expand_" + locale);
            PlayModeTestHelpers.Click(confirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "창이 닫힘");

            // 아침의 정산: 손을 기다리는 것의 줄.
            SelectLocale(EnglishCode);
            yield return LoadAtelier(PlayModeTestHelpers.AtelierJson(FirstLevel, busyCheese, busyCheese), 0, null);
            SelectLocale(locale);
            yield return SleepToSummary();
            yield return null;
            SaveBoth(directory, "summary_" + locale);
            yield return DismissSummary();
            SelectLocale(EnglishCode);
        }

        // 16:9 한 장과, 아래에 홈 막대가 있는 19.5:9 한 장 (WorkAutoFillTests 와 같은 크기).
        private static void SaveBoth(string directory, string name)
        {
            string normal = Path.Combine(directory, ReviewFilePrefix + name + "-16x9.png");
            PlayModeTestHelpers.Capture(normal, true, NormalWidth, NormalHeight, null);
            Assert.IsTrue(File.Exists(normal), "캡처 파일이 없다: " + normal);

            // 여백은 찍는 그림의 픽셀로 잰다. 찍은 뒤에는 캔버스가 제 크기로 돌아오며 스스로 다시 맞춘다.
            SafeAreaFitter fitter = GameObject.Find(HudCanvasName).GetComponent<SafeAreaFitter>();
            float bottom = WideHeight * HomeBarRatio;
            string wide = Path.Combine(directory, ReviewFilePrefix + name + "-19x9.png");
            PlayModeTestHelpers.Capture(
                wide, true, WideWidth, WideHeight, () => fitter.Apply(new Rect(0f, bottom, Screen.width, Screen.height - bottom)));
            Assert.IsTrue(File.Exists(wide), "캡처 파일이 없다: " + wide);
        }

        private static string RequireCaptureDirectory()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("그래픽 장치가 없어(-nographics) 그릴 수 없다");
            }

            Directory.CreateDirectory(directory);
            return directory;
        }

        // 공방의 저장과 재화를 심고, 되살린 목장의 표지판 왼쪽에서 [정지] 로 켠다 (날 5 의 낮).
        private IEnumerator LoadAtelier(string atelierJson, int coins, string inventoryJson)
        {
            return LoadWild(
                true, PlayModeTestHelpers.RanchRegionId, _leftOfSign, StartDay, NoonMinute, inventoryJson,
                QuestSectionId, PlayModeTestHelpers.CompletedQuestJson(FirstDay),
                PlayModeTestHelpers.AtelierSectionId, atelierJson,
                EconomySectionId, PlayModeTestHelpers.EconomyJson(coins));
        }

        // 그 날 그 시각의 2 단계 공방: 치즈 통은 다 됨 하나와 익는 것 하나, 절임 항아리는 익는 것 하나, 숙성 선반은 이틀 남은 것 하나.
        private IEnumerator ShootLevelTwo(string directory, int day, int minute, string name)
        {
            yield return LoadWild(
                true, PlayModeTestHelpers.RanchRegionId, _belowJar, day, minute, null,
                QuestSectionId, PlayModeTestHelpers.CompletedQuestJson(FirstDay),
                PlayModeTestHelpers.AtelierSectionId,
                PlayModeTestHelpers.AtelierJson(
                    MaxLevel,
                    Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, day),
                    Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, day + 1),
                    Slot(PickleJarId, PlayModeTestHelpers.PickledEggItemId, day + 1),
                    Slot(AgingShelfId, PlayModeTestHelpers.AgedCheeseItemId, day + 2)),
                EconomySectionId, PlayModeTestHelpers.EconomyJson(0));
            Assert.AreEqual(MaxLevel, Atelier.Level, "전제: 2 단계");
            StandFacing(_belowJar, Vector2Int.left);
            yield return SettleDots();
            SaveShot(directory, SeasonFilePrefix + name + PngExtension);
            RenderArea(LotBounds(), 0f, LotPixelsPerUnit, Path.Combine(directory, SeasonFilePrefix + name + "_lot" + PngExtension));
        }

        private static string Slot(string stationId, string itemId, int readyDay)
        {
            return PlayModeTestHelpers.AtelierSlotJson(stationId, itemId, readyDay);
        }

        // 솟는 연출은 게임 시간으로 돈다. [정지] 에서는 끝나지 않으므로 잠깐 시간을 흘려 다 끝낸 뒤에 찍는다.
        private static IEnumerator LetExpansionCuesFinish()
        {
            ExpansionCues cues = Object.FindAnyObjectByType<ExpansionCues>();
            Assert.IsNotNull(cues, "게임 씬에 ExpansionCues 가 없다");
            Time.timeScale = 1f;
            yield return PlayModeTestHelpers.WaitUntil(() => !cues.IsBusy, "솟는 연출이 끝남");
            Time.timeScale = 0f;
        }

        private IEnumerator OpenConfirm(ModalPanel confirm)
        {
            StandFacing(_leftOfSign, Vector2Int.right);
            yield return null;
            Assert.IsTrue(Act(), "표지판의 동작이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "공방의 확인 창이 열림");
            yield return null;
        }

        // 그 칸에서 아래를 보고 서서 화면과 터를 찍는다. 칸의 가운데와, 설비에 붙어 선 자리 (걸어 내려와 막힌 자리: 몸의 반지름만큼 위) 둘 다.
        private IEnumerator ShootAbove(string directory, Vector2Int stand, string name)
        {
            StandFacing(stand, Vector2Int.down);
            yield return SettleDots();
            SaveShot(directory, AboveFilePrefix + name + PngExtension);
            RenderArea(LotBounds(), 0f, LotPixelsPerUnit, Path.Combine(directory, AboveFilePrefix + name + "_lot" + PngExtension));

            Mover.Teleport(World.CurrentRegion.CellToWorld(stand) + Vector3.down * PressedDrop);
            yield return SettleDots();
            SaveShot(directory, AboveFilePrefix + name + "_pressed" + PngExtension);
        }

        // 칸의 점이 고양이를 비켜 제자리를 찾을 때까지 기다린다 ([정지] 에서도 움직인다).
        private IEnumerator SettleDots()
        {
            yield return null;
            StationProp[] stations = Atelier.GetComponentsInChildren<StationProp>();
            yield return PlayModeTestHelpers.WaitUntil(() => !Array.Exists(stations, station => station.IsMakingWay), "칸의 점이 제자리를 찾음");
            yield return null;
        }

        private static void SaveShot(string directory, string fileName)
        {
            string path = Path.Combine(directory, fileName);
            PlayModeTestHelpers.Capture(path, true);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);
        }

        // 공방의 터 (오두막, 표지판, 설비의 줄과 그 위의 길) 의 월드 범위.
        private Bounds LotBounds()
        {
            Region region = World.CurrentRegion;
            Vector3 min = region.CellToWorld(_lotMin) - new Vector3(Half, Half, 0f);
            var size = new Vector3(_lotSize.x, _lotSize.y, 0f);
            return new Bounds(min + size * Half, size);
        }

        // 카메라를 잠시 그 범위가 보이는 자리·크기로 옮겨 UI 없이 그리고 되돌린다. 따라가기는 그동안 끈다 (RanchExpansionCaptureTests 와 같은 방식).
        private static void RenderArea(Bounds bounds, float topMargin, int pixelsPerUnit, string path)
        {
            bounds.Expand(new Vector3(0f, topMargin, 0f));
            int width = Mathf.RoundToInt(bounds.size.x * pixelsPerUnit);
            int height = Mathf.RoundToInt(bounds.size.y * pixelsPerUnit);

            Camera camera = Camera.main;
            CameraFollow follow = camera.GetComponent<CameraFollow>();
            Vector3 position = camera.transform.position;
            float size = camera.orthographicSize;
            follow.enabled = false;

            var renderTexture = new RenderTexture(width, height, DepthBits);
            RenderTexture previousActive = RenderTexture.active;
            camera.transform.position = new Vector3(bounds.center.x, bounds.center.y, position.z);
            camera.orthographicSize = bounds.size.y * Half;
            camera.targetTexture = renderTexture;
            camera.Render();

            RenderTexture.active = renderTexture;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());

            RenderTexture.active = previousActive;
            camera.targetTexture = null;
            camera.transform.position = position;
            camera.orthographicSize = size;
            follow.enabled = true;
            Object.Destroy(texture);
            renderTexture.Release();
            Object.Destroy(renderTexture);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);
        }
    }
}
