using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 밭을 넓히는 길을 Game 씬에서 검증한다 (M11 S3): 표지판이 그 자리에 서서 동작 버튼의 "열기"가 되는가, 확인 창이 뜬 동안 입력과 시계가 잠기는가,
    /// 재화가 모자라면 살 수 없는가, 산 그 호출 안에서 재화·단계·그림·알림·저장이 함께 끝나는가 (바로 다시 켜도 남는가),
    /// 잠긴 칸의 덮개가 단계와 계절을 따르는가, 다 넓히면 표지판이 사라지는가, 카메라가 사기 전부터 살 땅을 보이고 산 순간에 움직이지 않는가 (S8).
    /// 모든 파일은 이 테스트의 임시 폴더에만 쓴다.
    /// </summary>
    public sealed class FarmExpansionBuyTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string VillageRegionId = "Village";
        private const string StartSpawnId = "Start";
        private const string FromVillageSpawnId = "FromVillage";
        private const string FarmSectionId = "farm";
        private const string EconomySectionId = "economy";

        private const string ExpandConfirmName = "UI_ExpandConfirm";
        private const string SignSpriteName = "SPR_ExpansionSign_Farm";
        private const string BadgeOnSpriteName = "SPR_ExpansionBadge_On";
        private const string BadgeOffSpriteName = "SPR_ExpansionBadge_Off";
        private const string WeedTilePrefix = "TILE_Weeds_";
        private const string SoilTileName = "TILE_Soil";
        private const string PaintedGroundLayerName = "PaintedGround";

        // 화면 문구 (영어).
        private const string ExpandTitle = "Bigger Field";
        private const string FirstOfferOpens = "Opens 12 more plots\nBonus: Catnip Seeds x12";
        private const string SecondOfferOpens = "Opens 10 more plots\nBonus: Catnip Seeds x10";
        private const string OpensFormat = "Opens {0} more plots\nBonus: {1} x{0}";
        private const string BagBlockedText = "No bag room for the seeds";
        private const string FirstOfferShort = "500 short";
        private const string FarmExpandedText = "Field expanded!";

        // 밭을 넓히는 값 (사용자 결정 §9 174, 175. 에셋과 같은 값은 시험 도우미 한 곳에 있다) 과 시험의 재화.
        private const int FirstPrice = PlayModeTestHelpers.FarmFirstPrice;
        private const int SecondPrice = PlayModeTestHelpers.FarmSecondPrice;
        private const int ShortCoins = 1500;
        private const int SpareCoins = 500;

        // 값의 줄의 글자 (숫자만) 와, 1 단계를 사고 SpareCoins 가 남았을 때 2 단계에 모자란 수의 줄.
        private static readonly string s_firstOfferCost = FirstPrice.ToString(CultureInfo.InvariantCulture);
        private static readonly string s_secondOfferCost = SecondPrice.ToString(CultureInfo.InvariantCulture);
        private static readonly string s_secondOfferShort = (SecondPrice - SpareCoins).ToString(CultureInfo.InvariantCulture) + " short";

        private const int BaseLevel = 0;
        private const int FirstLevel = 1;
        private const int MaxLevel = 2;

        // 덤 (§9 176): 단계마다 열리는 칸 수만큼, 그 계절에 가게가 파는 가장 싼 씨앗. 새 게임의 가방에는 캣닙·당근 씨앗이 여섯씩 있다.
        private const string InventorySectionId = "inventory";
        private const string CatnipSeedsId = "CatnipSeeds";
        private const string CarrotSeedsId = "CarrotSeeds";
        private const string RadishSeedsId = "RadishSeeds";
        private const int StarterSeedCount = 6;
        private const int FirstOpenedCount = 12;
        private const int SecondOpenedCount = 10;
        private const int SeedMaxStack = 99;
        private const int NothingHarvested = 0;

        // 계절의 첫날들 (한 계절은 28 일).
        private const int LastSpringDay = 28;
        private const int FirstSummerDay = 29;
        private const int FirstAutumnDay = 57;
        private const int FirstWinterDay = 85;

        // 키를 누른 채로 두는 프레임 (액션이 눌림을 읽는다).
        private const int PressFrames = 2;

        // 창이 뜬 동안 시계가 멈춰 있는지 볼 실제 시간 (초).
        private const float ClockWatchSeconds = 0.5f;

        // 박자로 누르는 사이의 쉼 (실제 시간, 초). 누름 하나가 세 프레임이라 박자는 0.15초쯤이다 (밭일의 박자보다 빠르다).
        private const float BeatRestSeconds = 0.1f;
        private const string TapGuardName = "TapGuard";

        // 막 뜬 창의 손가락 막을 보려고 창을 여는 가장 많은 횟수 (창을 연 다음 프레임이 막는 시간 밖이면 다시 연다).
        private const int FingerCheckAttempts = 3;
        private const int NoFrame = -1;
        private const string WindowName = "Window";

        // 카메라가 그대로라고 보는 거리 (월드 단위) 와, 치우침이 있다고 보는 가장 작은 높이 차.
        private const float CameraStillDistance = 0.001f;
        private const float CameraLeanThreshold = 0.05f;

        // 산 뒤 카메라가 움직이지 않는지 지켜보는 프레임 (60 fps 로 고정해 반 초).
        private const int CameraWatchFrames = 30;
        private const float FrameSeconds = 1f / 60f;

        // 처음부터 열린 흙 (x 5–10, y 10–12), 1 단계에 열리는 흙 (x 11–14, y 10–12), 2 단계에 열리는 흙 (x 5–14, y 9).
        private static readonly RectInt s_baseSoil = new RectInt(5, 10, 6, 3);
        private static readonly RectInt s_firstSoil = new RectInt(11, 10, 4, 3);
        private static readonly RectInt s_secondSoil = new RectInt(5, 9, 10, 1);

        // 표지판의 칸과, 거기서 표지판을 쓰는 자리 (큰길에서 위를 본다), 옆에서 쓰는 자리.
        private readonly Vector2Int _signCell = new Vector2Int(15, 9);
        private readonly Vector2Int _belowSign = new Vector2Int(15, 8);
        private readonly Vector2Int _rightOfSign = new Vector2Int(16, 9);

        // 2 단계의 줄보다 3.5 칸 아래의 풀. 그 줄까지가 밭이어야 (처음의 밭만이면 멀다) 카메라가 밭 쪽으로 치우치는 거리다.
        private readonly Vector2Int _farBelowSecondRow = new Vector2Int(10, 5);

        // 계절의 순서 (봄, 여름, 가을, 겨울) 로: 그 계절의 첫날, 덤으로 받는 씨앗 (봄·여름 캣닙 10, 가을 당근 20, 겨울 무 15), 그 이름.
        private static readonly int[] s_seasonFirstDays = { SeededDay, FirstSummerDay, FirstAutumnDay, FirstWinterDay };
        private static readonly string[] s_giftSeedIds = { CatnipSeedsId, CatnipSeedsId, CarrotSeedsId, RadishSeedsId };
        private static readonly string[] s_giftSeedNames = { "Catnip Seeds", "Catnip Seeds", "Carrot Seeds", "Radish Seeds" };

        private ModalPanel _confirm;
        private ExpansionSign _sign;

        // 마지막 PressKey 의 누름이 처리된 프레임의 실제 시각과 번호, 그 누름으로 넓히기 확인 창이 뜬 프레임의 번호 (뜨지 않았으면 NoFrame).
        private float _keyPressedAt;
        private int _keyPressedFrame;
        private int _keyOpenedFrame;

        [TearDown]
        public void TearDownFrameTime()
        {
            Time.captureDeltaTime = 0f;
        }

        // ---- 표지판 ----

        [UnityTest]
        public IEnumerator Sign_BeforeFullyExpanded_StandsOnItsCellAndOffersOpen()
        {
            yield return LoadFarm(BaseLevel, FirstPrice);
            Region region = World.CurrentRegion;

            Assert.IsTrue(_sign.gameObject.activeInHierarchy, "넓힐 단계가 남았는데 표지판이 꺼져 있다");
            Assert.AreEqual(ExpansionKind.Farm, _sign.Kind);
            Assert.AreEqual(_signCell, region.WorldToCell(_sign.transform.position), "표지판의 칸");
            Assert.AreEqual(SignSpriteName, _sign.Picture.sprite.name);
            Assert.IsFalse(region.WalkGrid.IsWalkable(_signCell), "표지판이 선 칸을 지나갈 수 있다");
            Assert.IsTrue(region.TryGetInteractableAt(_signCell, out Interactable found), "표지판이 그 칸의 대상이 아니다");
            Assert.AreSame(_sign, found);

            // 동작 버튼: 아래에서도 옆에서도 표지판을 보면 "열기"고, 화면의 버튼이 그 그림이다.
            ActionPadButton button = Object.FindAnyObjectByType<ActionPadButton>();
            Assert.IsNotNull(button, "동작 버튼이 없다");
            StandFacing(_belowSign, Vector2Int.up);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Open, Player.Offer.Kind, "아래에서 본 표지판");
            Assert.AreSame(_sign, Player.Offer.Target);
            Assert.AreEqual(ActionKind.Open, button.ShownKind, "화면의 동작 버튼의 그림");

            StandFacing(_rightOfSign, Vector2Int.left);
            yield return null;
            Assert.AreEqual(ActionKind.Open, Player.Offer.Kind, "옆에서 본 표지판");
            Assert.AreSame(_sign, Player.Offer.Target);

            // 1 단계에서도 그대로 서 있다.
            Assert.IsTrue(Farm.Expand());
            Assert.IsTrue(_sign.gameObject.activeInHierarchy, "1 단계에서 표지판이 사라졌다");
            Assert.IsFalse(region.WalkGrid.IsWalkable(_signCell));
        }

        [UnityTest]
        public IEnumerator Sign_AfterFullyExpanded_IsGoneAndItsCellIsWalkable()
        {
            yield return LoadFarm(FirstLevel, SecondPrice);
            Region region = World.CurrentRegion;
            Assert.IsTrue(_sign.gameObject.activeInHierarchy, "전제: 1 단계에서는 표지판이 서 있다");

            Assert.IsTrue(Farm.BuyExpansion(), "2 단계를 사지 못했다");

            Assert.AreEqual(MaxLevel, Farm.Level);
            Assert.IsFalse(_sign.gameObject.activeInHierarchy, "다 넓혔는데 표지판이 남았다");
            Assert.IsTrue(region.WalkGrid.IsWalkable(_signCell), "표지판이 사라진 칸을 걸을 수 없다");
            Assert.IsFalse(region.TryGetInteractableAt(_signCell, out _), "사라진 표지판이 아직 대상이다");

            StandFacing(_belowSign, Vector2Int.up);
            yield return null;
            yield return null;
            Assert.IsNull(Player.Offer.Target, "사라진 표지판이 동작 버튼의 대상이다");

            // 늦게 온 요청 (표지판이 사라지기 직전에 누른 것) 은 창을 띄우지 않고 흐름을 바로 놓는다.
            Services.Get<EventBus>().Publish(new ExpansionRequested(ExpansionKind.Farm));
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "끝 단계의 넓히기 요청이 흐름을 놓음");
            Assert.IsFalse(_confirm.IsOpen, "끝 단계에서 넓히기 확인 창이 떴다");
            Assert.IsTrue(Player.enabled, "끝 단계의 요청 뒤에 입력이 잠긴 채다");

            // 다시 켜도 표지판은 없고 그 칸은 걷는 풀이다.
            yield return Relaunch(SceneNames.Game);
            BindExpansion();
            Assert.AreEqual(MaxLevel, Farm.Level);
            Assert.IsFalse(_sign.gameObject.activeInHierarchy, "다시 켜니 표지판이 돌아왔다");
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(_signCell));
        }

        [UnityTest]
        public IEnumerator Sign_InOtherRegions_IsHiddenAndComesBackWithTheFarm()
        {
            yield return LoadFarm(BaseLevel, FirstPrice);

            Assert.IsTrue(World.WarpTo(VillageRegionId, StartSpawnId));
            yield return null;
            Assert.IsFalse(_sign.gameObject.activeInHierarchy, "마을에 밭의 표지판이 있다");
            Region village = World.CurrentRegion;
            Assert.IsFalse(village.TryGetInteractableAt(_signCell, out Interactable other) && other == _sign, "마을의 같은 칸에서 표지판이 찾아진다");
            foreach (Vector2Int cell in CellsOf(s_firstSoil))
            {
                Assert.IsNull(DecorTileNameAt(cell), "마을에 밭의 덮개가 놓였다: " + cell);
            }

            // 농장의 새 인스턴스에 덮개와 표지판이 다시 선다.
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromVillageSpawnId));
            yield return null;
            Assert.IsTrue(_sign.gameObject.activeInHierarchy, "농장에 돌아왔는데 표지판이 없다");
            Assert.IsFalse(World.CurrentRegion.WalkGrid.IsWalkable(_signCell));
            Assert.IsTrue(World.CurrentRegion.TryGetInteractableAt(_signCell, out Interactable found));
            Assert.AreSame(_sign, found);
            AssertCovers(BaseLevel, Season.Spring);
        }

        [UnityTest]
        public IEnumerator Sign_CatSavedOnItsCell_CanStillWalkAway()
        {
            // 표지판이 없던 빌드에서 그 풀 칸에 서서 끈 저장. 켜면 표지판과 한 칸이지만 갇히지 않는다.
            yield return LoadGameOnDay(
                false, SeededDay, SeededMinute, FarmRegionId, _signCell,
                PlayModeTestHelpers.FarmJson(NothingHarvested),
                PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection),
                PlayModeTestHelpers.EconomyJson(FirstPrice));
            BindExpansion();
            Assert.AreEqual(_signCell, PlayerCell, "전제: 표지판의 칸에서 켜졌다");
            Assert.IsTrue(_sign.gameObject.activeInHierarchy);

            HoldStick(Vector2.down);
            yield return PlayModeTestHelpers.WaitUntil(() => PlayerCell == _belowSign, "표지판의 칸에서 큰길로 걸어 나옴");
            ReleaseStick();
        }

        // ---- 덮개 ----

        [UnityTest]
        public IEnumerator Covers_AtEachLevel_HideOnlyTheLockedSoil()
        {
            yield return LoadFarm(BaseLevel, FirstPrice);
            AssertCovers(BaseLevel, Season.Spring);

            // 같은 그림이 줄지어 서지 않는다: 2 단계의 줄 열 칸에 변형이 둘 이상이고, 다시 입혀도 칸마다 같은 변형이다.
            var names = new List<string>();
            foreach (Vector2Int cell in CellsOf(s_secondSoil))
            {
                names.Add(DecorTileNameAt(cell));
            }

            Assert.Greater(new HashSet<string>(names).Count, 1, "덮개의 변형이 하나뿐이다");

            Assert.IsTrue(Farm.Expand());
            AssertCovers(FirstLevel, Season.Spring);
            int index = 0;
            foreach (Vector2Int cell in CellsOf(s_secondSoil))
            {
                Assert.AreEqual(names[index], DecorTileNameAt(cell), "넓힌 뒤 남은 덮개의 변형이 바뀌었다: " + cell);
                index++;
            }

            Assert.IsTrue(Farm.Expand());
            AssertCovers(MaxLevel, Season.Spring);
        }

        [UnityTest]
        public IEnumerator Covers_OnRelaunch_MatchTheSavedLevel()
        {
            yield return LoadFarm(FirstLevel, FirstPrice);

            Assert.AreEqual(FirstLevel, Farm.Level);
            AssertCovers(FirstLevel, Season.Spring);
            Assert.IsTrue(_sign.gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator Covers_FollowTheSeasonOfTheDay()
        {
            // 여름에 켠 밭: 덮개가 처음부터 여름의 것이다 (지역이 뜬 뒤에 날짜가 와도 맞는다).
            yield return LoadFarmOnDay(BaseLevel, FirstPrice, FirstSummerDay, true);
            AssertCovers(BaseLevel, Season.Summer);

            // 날짜가 계절을 넘으면 그 자리에서 다시 입는다. 한 계절 안의 날에는 그대로다.
            Cycle.SetTime(FirstAutumnDay, SeededMinute);
            AssertCovers(BaseLevel, Season.Autumn);
            Cycle.SetTime(FirstAutumnDay + 1, SeededMinute);
            AssertCovers(BaseLevel, Season.Autumn);
            Cycle.SetTime(FirstWinterDay, SeededMinute);
            AssertCovers(BaseLevel, Season.Winter);

            // 넓힌 칸은 계절이 바뀌어도 덮이지 않는다.
            Assert.IsTrue(Farm.Expand());
            Cycle.SetTime(FirstSummerDay, SeededMinute);
            AssertCovers(FirstLevel, Season.Summer);
        }

        [UnityTest]
        public IEnumerator Covers_AfterSleepingIntoSummer_AreSummerWeeds()
        {
            yield return LoadFarmOnDay(BaseLevel, FirstPrice, LastSpringDay, false);
            AssertCovers(BaseLevel, Season.Spring);

            yield return Sleep();
            Assert.AreEqual(FirstSummerDay, Cycle.Day, "전제: 자고 나니 여름의 첫날이다");

            // 잠은 집에서 깬다. 농장에 돌아오면 새로 뜬 지역의 덮개가 그 날의 계절이다.
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromVillageSpawnId));
            yield return null;
            AssertCovers(BaseLevel, Season.Summer);
        }

        // ---- 확인 창 ----

        [UnityTest]
        public IEnumerator Confirm_WhileOpen_LocksInputAndStopsTheClock()
        {
            // 시계가 도는 채로 켠다. 창이 뜬 동안 분이 넘어가지 않아야 한다.
            yield return LoadFarmOnDay(BaseLevel, FirstPrice, SeededDay, false);
            Time.timeScale = FastTimeScale;

            yield return OpenConfirm();

            Assert.IsTrue(Cycle.IsBusy, "창이 떴는데 흐름이 잠기지 않았다");
            AssertInputLocked("넓히기 확인 창이 뜬 동안");
            Assert.AreEqual(ExpandTitle, _confirm.TitleText);
            AssertOffer(FirstOfferOpens, s_firstOfferCost, string.Empty);
            Assert.IsTrue(_confirm.IsPrimaryInteractable, "재화가 넉넉한데 넓히기가 꺼져 있다");

            int day = Cycle.Day;
            int minute = Cycle.MinuteOfDay;
            yield return PlayModeTestHelpers.WaitForRealSeconds(ClockWatchSeconds);
            Assert.AreEqual(day, Cycle.Day, "창이 뜬 동안 날이 넘어갔다");
            Assert.AreEqual(minute, Cycle.MinuteOfDay, "창이 뜬 동안 시계가 흘렀다");

            // 창이 뜬 동안의 다른 요청은 무시된다.
            RequestSleep(false);
            RequestShop();
            yield return null;
            Assert.IsFalse(SleepConfirm.IsOpen, "넓히기 확인 위에 잠 확인이 떴다");
            Assert.IsFalse(Shop.IsOpen, "넓히기 확인 위에 가게가 떴다");

            // "나중에": 아무것도 바꾸지 않고 닫히고, 입력이 풀린다.
            PlayModeTestHelpers.Click(_confirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "나중에로 창이 닫힘");
            Assert.IsFalse(_confirm.IsOpen);
            Assert.IsTrue(Player.enabled, "창이 닫혔는데 입력이 잠긴 채다");
            Assert.AreEqual(FirstPrice, Economy.Coins, "나중에를 눌렀는데 재화가 줄었다");
            Assert.AreEqual(BaseLevel, Farm.Level, "나중에를 눌렀는데 밭이 넓어졌다");
            AssertCovers(BaseLevel, Season.Spring);
        }

        [UnityTest]
        public IEnumerator Confirm_Expand_SpendsOpensNotifiesAndSaves()
        {
            yield return LoadFarm(BaseLevel, FirstPrice + SpareCoins);

            yield return OpenConfirm();
            PlayModeTestHelpers.Click(_confirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "넓히기로 창이 닫힘");

            Assert.IsFalse(_confirm.IsOpen);
            Assert.AreEqual(SpareCoins, Economy.Coins, "재화가 값만큼 줄지 않았다");
            Assert.AreEqual(FirstLevel, Farm.Level);
            AssertCovers(FirstLevel, Season.Spring);
            Assert.IsTrue(Notice.IsVisible, "넓어졌다는 알림이 없다");
            Assert.AreEqual(FarmExpandedText, Notice.Text);
            Assert.IsTrue(Player.enabled, "산 뒤에 입력이 잠긴 채다");

            // 열린 칸에서 바로 밭일이 된다.
            Vector2Int opened = new Vector2Int(s_firstSoil.xMin, s_firstSoil.yMin);
            Assert.AreEqual(FarmAction.Till, Farm.GetAction(opened), "산 칸이 흙이 아니다");

            // 저장을 따로 부르지 않았다. 산 그 자리에서 쓴 파일에 줄어든 재화와 넓어진 밭이 함께 있다.
            StringAssert.Contains("\"_level\":1", PlayModeTestHelpers.ReadSection(SaveDirectory, FarmSectionId));
            StringAssert.Contains("\"_coins\":500", PlayModeTestHelpers.ReadSection(SaveDirectory, EconomySectionId));

            // 다음 창은 2 단계의 값이다.
            yield return OpenConfirm();
            AssertOffer(SecondOfferOpens, s_secondOfferCost, s_secondOfferShort);
            Assert.IsFalse(_confirm.IsPrimaryInteractable);
            PlayModeTestHelpers.Click(_confirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "나중에로 창이 닫힘");
        }

        [UnityTest]
        public IEnumerator Confirm_NotEnoughCoins_DisablesExpandAndShowsTheShortfall()
        {
            yield return LoadFarm(BaseLevel, ShortCoins);

            yield return OpenConfirm();
            AssertOffer(FirstOfferOpens, s_firstOfferCost, FirstOfferShort);
            Assert.IsFalse(_confirm.IsPrimaryInteractable, "재화가 모자란데 넓히기가 켜져 있다");

            // 키보드의 기본 버튼(엔터)도 꺼진 버튼은 누르지 못한다.
            HudKeys keys = Object.FindAnyObjectByType<HudKeys>();
            Assert.IsNotNull(keys, "HUD 에 HudKeys 가 없다");
            yield return PlayModeTestHelpers.WaitUntil(() => keys.IsWindowArmed, "떠 있는 창이 키를 받음");
            yield return PressKey(Key.Enter);
            Assert.IsTrue(_confirm.IsOpen, "꺼진 넓히기가 엔터로 눌렸다");
            AssertNothingBought(ShortCoins, BaseLevel);

            // 버튼의 일이 어떻게든 불려도 (onClick 을 직접 부른다) 사는 쪽이 재화를 다시 본다.
            PlayModeTestHelpers.Click(_confirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "창이 닫힘");
            AssertNothingBought(ShortCoins, BaseLevel);
            Assert.IsFalse(Notice.IsVisible && Notice.Text == FarmExpandedText, "사지 못했는데 넓어졌다는 알림이 떴다");

            // Esc 는 "나중에"다.
            yield return OpenConfirm();
            yield return PlayModeTestHelpers.WaitUntil(() => keys.IsWindowArmed, "떠 있는 창이 키를 받음");
            yield return PressKey(Key.Escape);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "Esc 로 창이 닫힘");
            Assert.IsFalse(_confirm.IsOpen);
            AssertNothingBought(ShortCoins, BaseLevel);
        }

        [UnityTest]
        public IEnumerator Confirm_AfterAShortOffer_EnablesExpandAgainWhenCoinsSuffice()
        {
            yield return LoadFarm(BaseLevel, ShortCoins);
            yield return OpenConfirm();
            Assert.IsFalse(_confirm.IsPrimaryInteractable, "전제: 모자란 창은 넓히기가 꺼져 있다");
            PlayModeTestHelpers.Click(_confirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "나중에로 창이 닫힘");

            // 재화가 찬 뒤에 다시 열면 꺼졌던 버튼이 켜져 있다 (같은 창을 다시 쓴다). 재화는 저장을 읽힌 것처럼 채운다.
            Economy.RestoreState(Economy.SaveVersion, PlayModeTestHelpers.EconomyJson(FirstPrice));
            Assert.AreEqual(FirstPrice, Economy.Coins, "전제: 재화가 찼다");
            yield return OpenConfirm();
            AssertOffer(FirstOfferOpens, s_firstOfferCost, string.Empty);
            Assert.IsTrue(_confirm.IsPrimaryInteractable, "재화가 찼는데 넓히기가 꺼진 채다");
            PlayModeTestHelpers.Click(_confirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "넓히기로 창이 닫힘");
            Assert.AreEqual(0, Economy.Coins);
            Assert.AreEqual(FirstLevel, Farm.Level);
        }

        // ---- 박자 (M11 R2) ----

        [UnityTest]
        public IEnumerator Confirm_OpenedInWorkRhythm_TheNextBeatsDoNotBuy()
        {
            // 시계가 도는 채로 켠다 (막는 시간은 실제 시간이다). 줄 끝의 표지판 앞에서 스페이스를 밭일의 박자로 누른다.
            yield return LoadFarmOnDay(BaseLevel, FirstPrice, SeededDay, false);
            GameSettings settings = PlayModeTestHelpers.FindLoadedAsset<GameSettings>();
            Assert.Greater(settings.SpendGuardSeconds, settings.WindowTapGuardSeconds, "재화를 쓰는 창이 다른 창보다 길게 막지 않는다");
            WindowTapGuard guard = _confirm.GetComponent<WindowTapGuard>();
            Assert.IsNotNull(guard, "넓히기 확인 창에 막이 없다");
            Assert.AreEqual(settings.SpendGuardSeconds, guard.Seconds, "넓히기 확인 창의 막이 재화를 쓰는 창의 시간이 아니다");
            HudKeys keys = Object.FindAnyObjectByType<HudKeys>();
            Assert.IsNotNull(keys, "HUD 에 HudKeys 가 없다");
            StandFacing(_belowSign, Vector2Int.up);
            yield return null;
            Assert.AreSame(_sign, Player.PickOffer().Target, "전제: 표지판을 보고 있다");

            // 시각은 모두 누름이 처리된 프레임의 것이다 (PressKey 가 _keyPressedAt 에 남긴다). 입력은 Update 전에 처리되어 창은 그 프레임에 켜지고
            // (WindowTapGuard 의 시작), HudKeys 는 그 프레임의 LateUpdate 에서 창을 알아보고 키를 판정한다. 누름이 끝난 뒤에 재면 창을 연 프레임이
            // 길 때 정당하게 산 누름을 막는 시간 안의 것으로 본다.
            var expand = (RectTransform)_confirm.transform.Find(WindowName + "/" + PrimaryButtonName);
            Assert.IsNotNull(expand, "넓히기 버튼이 없다");
            float openedAt = 0f;
            bool isFingerChecked = false;
            for (int attempt = 0; attempt < FingerCheckAttempts && !isFingerChecked; attempt++)
            {
                // 첫 박자: 표지판의 동작이 창을 띄운다.
                yield return PressKey(Key.Space);
                Assert.IsTrue(_confirm.IsOpen, "스페이스로 넓히기 확인 창이 열리지 않았다");
                Assert.AreEqual(_keyOpenedFrame, _keyPressedFrame, "창이 스페이스가 처리된 프레임에 켜지지 않았다 (막의 시작과 시험의 기준이 어긋난다)");
                openedAt = _keyPressedAt;

                // 막 뜬 창의 "넓히기" 자리는 손가락에도 막이다 (그림이 한 번 그려진 뒤에 누름에 맞는다). 그 프레임이 막는 시간 밖이면
                // 건너뛰지 않고 창을 닫았다 다시 열어 그 구간을 만든다.
                yield return null;
                Canvas.ForceUpdateCanvases();
                if (Time.unscaledTime - openedAt >= settings.SpendGuardSeconds)
                {
                    PlayModeTestHelpers.Click(_confirm, SecondaryButtonName);
                    yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "나중에로 창이 닫힘");
                    AssertNothingBought(FirstPrice, BaseLevel);
                    continue;
                }

                Assert.IsTrue(guard.IsGuarding, "막 뜬 넓히기 확인 창이 누름을 막지 않는다");
                Assert.AreEqual(TapGuardName, TopHitName(expand), "막 뜬 창의 넓히기가 곧바로 눌린다");
                isFingerChecked = true;
            }

            Assert.IsTrue(isFingerChecked, "막는 시간 안에 손가락의 막을 보지 못했다 (창을 " + FingerCheckAttempts + " 번 열었다)");

            // 다음 박자들: 막는 시간 안에 처리된 누름은 아무것도 누르지 않는다. 다른 창의 막 (WindowTapGuardSeconds) 이 걷혔을 때에도 그렇다.
            int guardedBeats = 0;
            bool isPastShortGuard = false;
            while (true)
            {
                yield return PressKey(Key.Space);
                float elapsed = _keyPressedAt - openedAt;
                if (elapsed >= settings.SpendGuardSeconds)
                {
                    break;
                }

                guardedBeats++;
                isPastShortGuard |= elapsed > settings.WindowTapGuardSeconds;
                Assert.IsTrue(_confirm.IsOpen, "막는 시간 안의 누름이 창을 닫았다 (" + elapsed + "초)");
                AssertNothingBought(FirstPrice, BaseLevel);
                yield return PlayModeTestHelpers.WaitForRealSeconds(BeatRestSeconds);
            }

            Assert.Greater(guardedBeats, 0, "막는 시간 안에 한 번도 누르지 못했다");
            Assert.IsTrue(isPastShortGuard, "다른 창의 막이 걷힌 뒤의 박자를 보지 못했다");

            // 막이 걷힌 뒤의 새 누름은 산다 (키보드로도, 손가락으로도 살 수 있다).
            if (_confirm.IsOpen)
            {
                yield return PlayModeTestHelpers.WaitUntil(() => keys.IsWindowArmed, "떠 있는 창이 키를 받음");
                Assert.IsFalse(guard.IsGuarding, "키를 받는데 막이 남아 있다");
                Assert.AreEqual(PrimaryButtonName, TopHitName(expand), "막이 걷힌 뒤 넓히기의 가운데가 넓히기에 맞지 않는다");
                yield return PressKey(Key.Space);
            }

            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "스페이스로 삼");
            Assert.AreEqual(FirstLevel, Farm.Level, "막이 걷힌 뒤의 스페이스가 사지 못했다");
            Assert.AreEqual(0, Economy.Coins);
        }

        // ---- 사는 그 호출 ----

        [UnityTest]
        public IEnumerator BuyExpansion_InOneCall_ChangesCoinsLevelPictureNoticeAndFile()
        {
            yield return LoadFarm(BaseLevel, FirstPrice + SpareCoins);
            StringAssert.Contains("\"_level\":0", PlayModeTestHelpers.ReadSection(SaveDirectory, FarmSectionId), "전제: 디스크의 밭은 0 단계다");

            // 프레임을 넘기지 않고 본다: 호출이 돌아온 때에 다섯이 모두 끝나 있다.
            Assert.IsTrue(Farm.BuyExpansion());

            Assert.AreEqual(SpareCoins, Economy.Coins);
            Assert.AreEqual(FirstLevel, Farm.Level);
            AssertCovers(FirstLevel, Season.Spring);
            Assert.IsTrue(Notice.IsVisible, "넓어졌다는 알림이 그 호출 안에서 뜨지 않았다");
            Assert.AreEqual(FarmExpandedText, Notice.Text);
            StringAssert.Contains("\"_level\":1", PlayModeTestHelpers.ReadSection(SaveDirectory, FarmSectionId));
            StringAssert.Contains("\"_coins\":500", PlayModeTestHelpers.ReadSection(SaveDirectory, EconomySectionId));

            // 산 직후에 꺼졌다 켜진 것과 같다 (그 뒤의 저장이 없다): 재화와 단계가 함께 남는다.
            yield return Relaunch(SceneNames.Game);
            BindExpansion();
            Assert.AreEqual(SpareCoins, Economy.Coins, "다시 켜니 재화가 돌아왔다");
            Assert.AreEqual(FirstLevel, Farm.Level, "다시 켜니 밭이 줄었다");
            AssertCovers(FirstLevel, Season.Spring);
        }

        // ---- 덤 (§9 176) ----

        [UnityTest]
        public IEnumerator BuyExpansion_Gift_IsInTheBagAndInTheSameFileAsTheCoinsAndLevel()
        {
            yield return LoadFarm(BaseLevel, FirstPrice + SpareCoins);
            Assert.AreEqual(StarterSeedCount, Bag.CountOf(CatnipSeedsId), "전제: 캣닙 씨앗 여섯으로 시작한다");
            Assert.IsTrue(Farm.TryGetExpansionGift(out ItemDefinition seed, out int count), "봄에 덤이 없다");
            Assert.AreEqual(CatnipSeedsId, seed.Id);
            Assert.AreEqual(FirstOpenedCount, count);

            // 프레임을 넘기지 않고 본다: 호출이 돌아온 때에 덤이 가방에도, 그 호출이 쓴 파일에도 있다.
            Assert.IsTrue(Farm.BuyExpansion());

            int expected = StarterSeedCount + FirstOpenedCount;
            Assert.AreEqual(expected, Bag.CountOf(CatnipSeedsId), "열린 칸 수만큼의 씨앗이 가방에 없다");
            Assert.AreEqual(StarterSeedCount, Bag.CountOf(CarrotSeedsId), "덤이 아닌 씨앗이 바뀌었다");
            StringAssert.Contains(
                PlayModeTestHelpers.SlotJson(CatnipSeedsId, expected), PlayModeTestHelpers.ReadSection(SaveDirectory, InventorySectionId),
                "산 그 호출이 쓴 파일에 덤이 없다");
            StringAssert.Contains("\"_level\":1", PlayModeTestHelpers.ReadSection(SaveDirectory, FarmSectionId));
            StringAssert.Contains("\"_coins\":500", PlayModeTestHelpers.ReadSection(SaveDirectory, EconomySectionId));

            // 알림은 넓어졌다는 것이다 (덤이 든 뒤에 뜬다).
            Assert.AreEqual(FarmExpandedText, Notice.Text);

            // 산 직후에 꺼졌다 켜진 것과 같다: 덤이 재화, 단계와 함께 남는다.
            yield return Relaunch(SceneNames.Game);
            BindExpansion();
            Assert.AreEqual(expected, Bag.CountOf(CatnipSeedsId), "다시 켜니 덤이 사라졌다");
            Assert.AreEqual(FirstLevel, Farm.Level);
            Assert.AreEqual(SpareCoins, Economy.Coins);
        }

        [UnityTest]
        public IEnumerator BuyExpansion_Gift_IsTheCheapestSeedTheShopSellsThatSeason([Values(0, 1, 2, 3)] int season)
        {
            yield return LoadFarmOnDay(BaseLevel, FirstPrice + SecondPrice, s_seasonFirstDays[season], true);
            string seedId = s_giftSeedIds[season];
            int before = Bag.CountOf(seedId);
            int otherSeeds = Bag.CountOf(CatnipSeedsId) + Bag.CountOf(CarrotSeedsId) + Bag.CountOf(RadishSeedsId) - before;

            // 확인 창이 사기 전에 무엇을 얼마나 받는지 말한다.
            yield return OpenConfirm();
            Assert.AreEqual(string.Format(CultureInfo.InvariantCulture, OpensFormat, FirstOpenedCount, s_giftSeedNames[season]), _confirm.BodyText);
            Assert.IsTrue(_confirm.IsPrimaryInteractable, "가방에 자리가 있는데 넓히기가 꺼져 있다");
            PlayModeTestHelpers.Click(_confirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "넓히기로 창이 닫힘");
            Assert.AreEqual(before + FirstOpenedCount, Bag.CountOf(seedId), "1 단계의 덤");

            // 2 단계는 열 칸이다.
            yield return OpenConfirm();
            Assert.AreEqual(string.Format(CultureInfo.InvariantCulture, OpensFormat, SecondOpenedCount, s_giftSeedNames[season]), _confirm.BodyText);
            PlayModeTestHelpers.Click(_confirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "넓히기로 창이 닫힘");
            Assert.AreEqual(before + FirstOpenedCount + SecondOpenedCount, Bag.CountOf(seedId), "2 단계의 덤");

            // 그 계절의 씨앗만 늘었다. 끝 단계에는 덤이 없다.
            Assert.AreEqual(
                otherSeeds,
                Bag.CountOf(CatnipSeedsId) + Bag.CountOf(CarrotSeedsId) + Bag.CountOf(RadishSeedsId) - Bag.CountOf(seedId),
                "덤이 아닌 씨앗이 바뀌었다");
            Assert.AreEqual(MaxLevel, Farm.Level);
            Assert.IsFalse(Farm.TryGetExpansionGift(out _, out _), "끝 단계에 덤이 있다");
        }

        [UnityTest]
        public IEnumerator BuyExpansion_GiftDoesNotFit_BuysNothingAndTheWindowSaysWhy()
        {
            // 빈 칸이 없고 캣닙 씨앗 묶음의 자리가 11 이다: 12 개가 다 들어가지 않는다.
            int held = SeedMaxStack - FirstOpenedCount + 1;
            yield return LoadFarmWithBag(
                FirstPrice, PlayModeTestHelpers.FullBagJson(Inventory.NoSelection, PlayModeTestHelpers.SlotJson(CatnipSeedsId, held)));
            string bagBefore = PlayModeTestHelpers.ReadSection(SaveDirectory, InventorySectionId);

            // 사는 호출: 재화도 단계도 가방도 파일도 그대로고, 가방이 찼다고 알린다.
            Assert.IsFalse(Farm.BuyExpansion(), "덤이 들어갈 자리가 없는데 샀다");
            AssertNothingBought(FirstPrice, BaseLevel);
            Assert.AreEqual(held, Bag.CountOf(CatnipSeedsId), "사지 않았는데 씨앗이 늘었다");
            Assert.IsTrue(Notice.IsVisible, "가방이 찼다는 알림이 없다");
            Assert.AreEqual(BagFullNoticeText, Notice.Text);
            Assert.AreEqual(bagBefore, PlayModeTestHelpers.ReadSection(SaveDirectory, InventorySectionId), "사지 않았는데 가방을 다시 썼다");
            StringAssert.Contains("\"_level\":0", PlayModeTestHelpers.ReadSection(SaveDirectory, FarmSectionId));
            StringAssert.Contains("\"_coins\":2000", PlayModeTestHelpers.ReadSection(SaveDirectory, EconomySectionId));

            // 창: 덤의 줄은 그대로고, 값 아래에 까닭이 있고, 넓히기가 꺼져 있다. 버튼의 일이 어떻게든 불려도 사지 않는다.
            yield return OpenConfirm();
            AssertOffer(FirstOfferOpens, s_firstOfferCost, BagBlockedText);
            Assert.IsFalse(_confirm.IsPrimaryInteractable, "덤이 들어갈 자리가 없는데 넓히기가 켜져 있다");
            PlayModeTestHelpers.Click(_confirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "창이 닫힘");
            AssertNothingBought(FirstPrice, BaseLevel);
            Assert.AreEqual(held, Bag.CountOf(CatnipSeedsId));

            // 재화도 모자라면 값 아래의 줄은 모자란 수다 (그 줄은 하나고, 재화가 먼저다).
            Economy.RestoreState(Economy.SaveVersion, PlayModeTestHelpers.EconomyJson(ShortCoins));
            yield return OpenConfirm();
            AssertOffer(FirstOfferOpens, s_firstOfferCost, FirstOfferShort);
            Assert.IsFalse(_confirm.IsPrimaryInteractable);
            PlayModeTestHelpers.Click(_confirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "나중에로 창이 닫힘");
        }

        [UnityTest]
        public IEnumerator SignBadge_CoinsEnoughButGiftDoesNotFit_IsGreyUntilTheBagHasRoom()
        {
            // 재화는 값에 닿지만 빈 칸이 없고 캣닙 씨앗 묶음의 자리가 11 이다: 사지 못하니 딱지는 회색이다 (R3).
            int held = SeedMaxStack - FirstOpenedCount + 1;
            yield return LoadFarmWithBag(
                FirstPrice, PlayModeTestHelpers.FullBagJson(Inventory.NoSelection, PlayModeTestHelpers.SlotJson(CatnipSeedsId, held)));
            Assert.IsTrue(_sign.isActiveAndEnabled, "전제: 표지판이 서 있다");
            Assert.GreaterOrEqual(Economy.Coins, Farm.NextExpansionPrice, "전제: 재화는 값에 닿는다");
            Assert.IsFalse(_sign.IsAffordable, "덤이 가방에 들어가지 않는데 딱지가 살 수 있다고 한다");
            Assert.AreEqual(BadgeOffSpriteName, _sign.Badge.sprite.name);

            // 씨앗 하나를 덜면 덤 12 개가 꼭 들어간다: 가방이 바뀐 그 호출 안에서 초록이 된다.
            Assert.AreEqual(CatnipSeedsId, Bag.GetItemId(0), "전제: 첫 칸이 캣닙 씨앗이다");
            Assert.IsTrue(Bag.TryRemoveAt(0, 1));
            Assert.IsTrue(_sign.IsAffordable, "덤이 들어가게 됐는데 딱지가 회색이다");
            Assert.AreEqual(BadgeOnSpriteName, _sign.Badge.sprite.name);
        }

        [UnityTest]
        public IEnumerator BuyExpansion_GiftFitsExactlyInAFullBag_Buys()
        {
            // 빈 칸이 없어도 같은 씨앗의 묶음에 꼭 12 의 자리가 있으면 산다.
            yield return LoadFarmWithBag(
                FirstPrice,
                PlayModeTestHelpers.FullBagJson(
                    Inventory.NoSelection, PlayModeTestHelpers.SlotJson(CatnipSeedsId, SeedMaxStack - FirstOpenedCount)));

            yield return OpenConfirm();
            AssertOffer(FirstOfferOpens, s_firstOfferCost, string.Empty);
            Assert.IsTrue(_confirm.IsPrimaryInteractable, "덤이 꼭 들어가는데 넓히기가 꺼져 있다");
            PlayModeTestHelpers.Click(_confirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "넓히기로 창이 닫힘");

            Assert.AreEqual(FirstLevel, Farm.Level);
            Assert.AreEqual(0, Economy.Coins);
            Assert.AreEqual(SeedMaxStack, Bag.CountOf(CatnipSeedsId));
        }

        [UnityTest]
        public IEnumerator Expand_WithoutPaying_GivesNoGift()
        {
            // Expand 는 값을 치르지 않는 길이다 (시험과 개발용). 덤은 사는 것의 일부라 주지 않는다.
            yield return LoadFarm(BaseLevel, FirstPrice);

            Assert.IsTrue(Farm.Expand());

            Assert.AreEqual(StarterSeedCount, Bag.CountOf(CatnipSeedsId));
            Assert.AreEqual(FirstPrice, Economy.Coins);
        }

        [UnityTest]
        public IEnumerator BuyExpansion_TwiceInARow_BothReachTheFile()
        {
            // 같은 프레임에 두 번 사도 (저장이 잇달아 불려도) 두 번째의 재화와 단계가 파일에 있다.
            yield return LoadFarm(BaseLevel, FirstPrice + SecondPrice + SpareCoins);

            Assert.IsTrue(Farm.BuyExpansion());
            Assert.IsTrue(Farm.BuyExpansion());

            Assert.AreEqual(MaxLevel, Farm.Level);
            Assert.AreEqual(SpareCoins, Economy.Coins);
            StringAssert.Contains("\"_level\":2", PlayModeTestHelpers.ReadSection(SaveDirectory, FarmSectionId));
            StringAssert.Contains("\"_coins\":500", PlayModeTestHelpers.ReadSection(SaveDirectory, EconomySectionId));
        }

        [UnityTest]
        public IEnumerator BuyExpansion_OneCoinShort_ChangesNothing()
        {
            yield return LoadFarm(BaseLevel, FirstPrice - 1);
            Assert.AreEqual(FirstPrice, Farm.NextExpansionPrice);

            Assert.IsFalse(Farm.BuyExpansion(), "한 닢 모자란데 샀다");

            AssertNothingBought(FirstPrice - 1, BaseLevel);
            Assert.IsFalse(Notice.IsVisible && Notice.Text == FarmExpandedText, "사지 못했는데 넓어졌다는 알림이 떴다");
            StringAssert.Contains("\"_coins\":1999", PlayModeTestHelpers.ReadSection(SaveDirectory, EconomySectionId));
            StringAssert.Contains("\"_level\":0", PlayModeTestHelpers.ReadSection(SaveDirectory, FarmSectionId));
        }

        [UnityTest]
        public IEnumerator BuyExpansion_AtMaxLevel_KeepsTheCoins()
        {
            // 끝 단계에서는 재화가 넉넉해도 사지 않는다.
            yield return LoadFarm(MaxLevel, SecondPrice);
            Assert.AreEqual(0, Farm.NextExpansionPrice, "끝 단계에는 다음 값이 없다");

            Assert.IsFalse(Farm.BuyExpansion(), "끝 단계에서 샀다");

            Assert.AreEqual(SecondPrice, Economy.Coins, "끝 단계에서 재화가 줄었다");
            Assert.AreEqual(MaxLevel, Farm.Level);
            Assert.IsFalse(Notice.IsVisible && Notice.Text == FarmExpandedText, "사지 못했는데 넓어졌다는 알림이 떴다");
        }

        // ---- 카메라 ----

        [UnityTest]
        public IEnumerator Camera_AtTheSign_ShowsTheLockedSoilAndDoesNotMoveWhenBought()
        {
            // M11 S8: 초점이 처음부터 끝 단계의 밭 전체다. 시계가 도는 채로 (카메라의 보간은 시간이 흘러야 움직인다) 표지판 아래에 선다.
            yield return LoadFarmOnDay(BaseLevel, FirstPrice, SeededDay, false);
            StandAt(_belowSign);
            yield return null;
            Camera camera = Camera.main;
            Region region = World.CurrentRegion;

            // 사기 전: 살 땅(1 단계의 덩어리)의 윗줄까지 화면 안에 있고, 카메라가 그쪽으로 치우쳐 있다.
            Assert.Greater(Lean(camera), CameraLeanThreshold, "사기 전 표지판 아래에서 살 땅 쪽으로 치우치지 않는다");
            Rect topRight = region.CellArea(new Vector2Int(s_firstSoil.xMax - 1, s_firstSoil.yMax - 1));
            Rect bottomLeft = region.CellArea(new Vector2Int(s_firstSoil.xMin, s_firstSoil.yMin));
            float halfWidth = camera.orthographicSize * camera.aspect;
            Assert.LessOrEqual(topRight.yMax, camera.transform.position.y + camera.orthographicSize, "살 땅의 윗줄이 화면 위로 잘렸다");
            Assert.GreaterOrEqual(bottomLeft.xMin, camera.transform.position.x - halfWidth, "살 땅의 왼쪽 줄이 화면 밖이다");
            Vector3 cat = camera.WorldToViewportPoint(Player.transform.position);
            Assert.IsTrue(cat.x > 0f && cat.x < 1f && cat.y > 0f && cat.y < 1f, "카메라가 고양이를 화면 밖에 두었다: " + cat);

            // 산 호출도, 그 뒤의 반 초도 카메라를 옮기지 않는다 (걷히는 덮개를 멈춘 화면에서 본다).
            Vector3 before = camera.transform.position;
            Time.captureDeltaTime = FrameSeconds;
            Assert.IsTrue(Farm.BuyExpansion());
            Assert.AreEqual(before, camera.transform.position, "사는 호출이 카메라를 그 자리에서 옮겼다");
            for (int i = 0; i < CameraWatchFrames; i++)
            {
                yield return null;
                Assert.Less(
                    Vector3.Distance(before, camera.transform.position), CameraStillDistance, "산 뒤 카메라가 움직였다 (프레임 " + i + ")");
            }

            Time.captureDeltaTime = 0f;
        }

        [UnityTest]
        public IEnumerator Camera_Lean_IsTheSameAtEveryLevel()
        {
            yield return LoadFarm(BaseLevel, FirstPrice);
            Camera camera = Camera.main;

            // 0 단계부터: 2 단계의 줄보다 한참 아래에서 밭 쪽으로 치우친다 (초점이 잠긴 줄까지 넣는다. 처음의 밭만이면 치우치지 않는 거리다).
            yield return SettleAt(_farBelowSecondRow);
            float lean = Lean(camera);
            Assert.Greater(lean, CameraLeanThreshold, "0 단계");
            Vector3 position = camera.transform.position;

            // 넓혀도 같은 자리다.
            Assert.IsTrue(Farm.Expand());
            yield return SettleAt(_farBelowSecondRow);
            Assert.Less(Vector3.Distance(position, camera.transform.position), CameraStillDistance, "1 단계");
            Assert.IsTrue(Farm.Expand());
            yield return SettleAt(_farBelowSecondRow);
            Assert.Less(Vector3.Distance(position, camera.transform.position), CameraStillDistance, "2 단계");

            // 다시 켜도 같다.
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            yield return Relaunch(SceneNames.Game);
            yield return SettleAt(_farBelowSecondRow);
            Assert.Less(Vector3.Distance(position, Camera.main.transform.position), CameraStillDistance, "다시 켠 뒤");
        }

        // ---- 도우미 ----

        // 밭의 단계와 재화를 심고 표지판 아래에서 [정지] 로 켠다 (첫날, 봄). 가방은 시작 물품이고 아무것도 고르지 않았다.
        private IEnumerator LoadFarm(int level, int coins)
        {
            return LoadFarmOnDay(level, coins, SeededDay, true);
        }

        private IEnumerator LoadFarmOnDay(int level, int coins, int day, bool isFrozen)
        {
            yield return LoadGameOnDay(
                isFrozen, day, SeededMinute, FarmRegionId, _belowSign,
                PlayModeTestHelpers.FarmLevelJson(level, NothingHarvested),
                PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection),
                PlayModeTestHelpers.EconomyJson(coins));
            BindExpansion();
        }

        // 0 단계의 밭과 그 가방으로 표지판 아래에서 [정지] 로 켠다 (첫날, 봄).
        private IEnumerator LoadFarmWithBag(int coins, string inventoryJson)
        {
            yield return LoadGameOnDay(
                true, SeededDay, SeededMinute, FarmRegionId, _belowSign,
                PlayModeTestHelpers.FarmLevelJson(BaseLevel, NothingHarvested), inventoryJson, PlayModeTestHelpers.EconomyJson(coins));
            BindExpansion();
        }

        // 씬을 불러올 때마다 다시 찾는다. 표지판은 꺼져 있을 수 있어 꺼진 것까지 찾는다.
        private void BindExpansion()
        {
            _confirm = PlayModeTestHelpers.FindPanel(HudCanvasName, ExpandConfirmName);
            _sign = Farm.GetComponentInChildren<ExpansionSign>(true);
            Assert.IsNotNull(_sign, "게임 씬에 밭의 표지판이 없다");
        }

        // 표지판 아래에 서서 위를 보고 동작 버튼을 누른다. 확인 창이 열릴 때까지 기다린다.
        private IEnumerator OpenConfirm()
        {
            StandFacing(_belowSign, Vector2Int.up);
            yield return null;
            Assert.AreSame(_sign, Player.PickOffer().Target, "전제: 표지판을 보고 있다");
            Assert.IsTrue(Act(), "표지판의 동작이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(() => _confirm.IsOpen, "넓히기 확인 창이 열림");
        }

        // 그 그림의 가운데 화면 좌표에서 탭을 받는 맨 위의 UI 의 이름. 없으면 빈 글자.
        private static string TopHitName(RectTransform rect)
        {
            Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            var pointer = new PointerEventData(EventSystem.current) { position = screenPoint };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            return hits.Count > 0 ? hits[0].gameObject.name : string.Empty;
        }

        // 가상 키보드에서 그 키를 눌렀다 뗀다. 누름이 처리된 프레임 (넣은 뒤 첫 프레임. 입력은 그 프레임의 Update 전에 처리된다) 의 실제 시각과 번호를
        // _keyPressedAt·_keyPressedFrame 에, 넓히기 확인 창이 처음 떠 있는 것을 본 프레임의 번호를 _keyOpenedFrame 에 남긴다.
        private IEnumerator PressKey(Key key)
        {
            bool wasOpen = _confirm != null && _confirm.IsOpen;
            _keyOpenedFrame = NoFrame;
            HoldKeys(key);
            for (int i = 0; i < PressFrames; i++)
            {
                yield return null;
                if (i == 0)
                {
                    _keyPressedAt = Time.unscaledTime;
                    _keyPressedFrame = Time.frameCount;
                }

                if (!wasOpen && _keyOpenedFrame == NoFrame && _confirm != null && _confirm.IsOpen)
                {
                    _keyOpenedFrame = Time.frameCount;
                }
            }

            HoldKeys();
            yield return null;
        }

        private void AssertNothingBought(int coins, int level)
        {
            Assert.AreEqual(coins, Economy.Coins, "사지 않았는데 재화가 바뀌었다");
            Assert.AreEqual(level, Farm.Level, "사지 않았는데 밭이 넓어졌다");
            AssertCovers(level, Season.Spring);
        }

        // 지금 지역(농장)의 덮개가 그 단계와 계절의 모습인지: 잠긴 칸마다 그 계절의 잡초 타일이 있고, 열린 칸과 처음의 흙에는 없다.
        // 덮인 칸도 걷는 칸이고, 덮개 아래의 그림은 처음부터 흙이다.
        private void AssertCovers(int level, Season season)
        {
            Region region = World.CurrentRegion;
            Assert.AreEqual(FarmRegionId, region.Id, "덮개는 농장에서 본다");
            foreach (Vector2Int cell in CellsOf(s_baseSoil))
            {
                Assert.IsNull(DecorTileNameAt(cell), "처음의 흙에 덮개가 있다: " + cell);
            }

            AssertStage(region, s_firstSoil, level < FirstLevel, season);
            AssertStage(region, s_secondSoil, level < MaxLevel, season);
        }

        private void AssertStage(Region region, RectInt rect, bool isLocked, Season season)
        {
            foreach (Vector2Int cell in CellsOf(rect))
            {
                string cover = DecorTileNameAt(cell);
                if (isLocked)
                {
                    Assert.IsNotNull(cover, "잠긴 칸에 덮개가 없다: " + cell);
                    StringAssert.StartsWith(WeedTilePrefix + season, cover, "덮개의 계절: " + cell);
                    Assert.AreEqual(FarmAction.None, Farm.GetAction(cell), "덮인 칸에 밭일이 있다: " + cell);
                }
                else
                {
                    Assert.IsNull(cover, "열린 칸에 덮개가 남았다: " + cell);
                }

                Assert.IsTrue(region.WalkGrid.IsWalkable(cell), "밭의 칸을 걸을 수 없다: " + cell);
                Assert.AreEqual(SoilTileName, FarmTileNameAt(PaintedGroundLayerName, cell), "덮개 아래의 그림이 흙이 아니다: " + cell);
            }
        }

        // 그 칸에 서서 (아무 대상도 보지 않는 쪽을 보고) 카메라를 바로 맞춘다. 동작 버튼의 대상 꺾쇠가 앞의 자리에 남아 있으면
        // 카메라가 그 꺾쇠를 HUD 띠 아래에 두려고 올라가므로, 꺾쇠가 따라온 뒤에 다시 맞춘다.
        private IEnumerator SettleAt(Vector2Int cell)
        {
            StandFacing(cell, Vector2Int.left);
            yield return null;
            yield return null;
            Assert.IsFalse(Player.Offer.HasAction, "전제: 그 자리에서 보이는 일이 없다");
            StandAt(cell);
        }

        // 카메라가 고양이보다 얼마나 위에 있는가 (월드 단위). 밭 쪽(위)으로 치우치면 양수다.
        private float Lean(Camera camera)
        {
            return camera.transform.position.y - Player.transform.position.y;
        }

        private static List<Vector2Int> CellsOf(RectInt rect)
        {
            var cells = new List<Vector2Int>();
            for (int y = rect.yMin; y < rect.yMax; y++)
            {
                for (int x = rect.xMin; x < rect.xMax; x++)
                {
                    cells.Add(new Vector2Int(x, y));
                }
            }

            return cells;
        }

        // 확인 창의 세 줄: 무엇이 열리는지, 값 (동전 그림 옆의 숫자), 모자란 수 (넉넉하면 빈다).
        private void AssertOffer(string opens, string cost, string note)
        {
            Assert.AreEqual(opens, _confirm.BodyText, "무엇이 열리는지");
            Assert.AreEqual(cost, _confirm.CostText, "값");
            Assert.AreEqual(note, _confirm.CostNoteText, "모자란 수");
        }
    }
}
