using System;
using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Threading;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;
using TMPro;
using Object = UnityEngine.Object;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 공방이 월드에 놓이는 것을 Game 씬에서 검증한다 (M11b S11). 목장의 표지판에서 짓고 (확인 창의 글이 "짓기"), 넓히고 ("넓히기"),
    /// 산 그 호출 안에서 재화·단계·집들이 선물·알림·저장이 함께 끝나는가 (바로 다시 켜도 남는가). 오두막과 설비가 제 칸에 서고 그 칸을 막는가,
    /// 끝 단계에서 표지판이 물러나고 그 칸에 숙성 선반이 서는가. 설비는 동작 버튼만으로 쓴다: 마주 보면 넣기 (가방에서 재료 하나를 스스로 꺼낸다),
    /// 다 된 것이 있으면 꺼내기. 설비 위의 점이 칸의 상태 (빔, 익는 중, 다 됨) 를 말하는가, 아침의 정산에 "다 됨 N" 이 뜨는가.
    /// 점과 판이 설비 뒤에 선 내 고양이를 덮지 않고 귀 위로 비키는가, 밤이 둘인 숙성 선반의 점이 밤마다 차오르는가 (S18).
    /// 모든 파일은 이 테스트의 임시 폴더에만 쓴다.
    /// </summary>
    public sealed class AtelierWorldTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string FromRanchSpawnId = "FromRanch";
        private const string FromFarmSpawnId = "FromFarm";
        private const string QuestSectionId = "quest";
        private const string EconomySectionId = "economy";
        private const string AtelierSectionId = PlayModeTestHelpers.AtelierSectionId;

        private const string ExpandConfirmName = "UI_ExpandConfirm";
        private const string ConfirmTitlePath = "Window/Title";
        private const string ConfirmBodyPath = "Window/Body";
        private const string ConfirmPrimaryLabelPath = "Window/PrimaryButton/Label";
        private const string KoreanCode = "ko";
        private const string EnglishCode = "en";
        private const float LayoutTolerance = 0.5f;
        private const string HutObjectName = "AtelierHut";
        private const string SignSpriteName = "SPR_ExpansionSign_Atelier";
        private const string HutFirstSpriteName = "SPR_AtelierHut_Level1";
        private const string HutSecondSpriteName = "SPR_AtelierHut_Level2";
        private const string StationSpritePrefix = "SPR_AtelierStation_";
        private const string DotReadySpriteName = "SPR_AtelierDot_Ready";
        private const string DotBusySpriteName = "SPR_AtelierDot_Busy";
        private const string DotBusyLowSpriteName = "SPR_AtelierDot_BusyLow";
        private const string DotBusyHighSpriteName = "SPR_AtelierDot_BusyHigh";
        private const string DotEmptySpriteName = "SPR_AtelierDot_Empty";
        private const string DotNamePrefix = "Picture/Row/Dot";
        private const string PlateName = "Plate";

        // 내 고양이의 키 (발에서 귀 끝) 와 반 폭 (칸). 그림 160 px 가 0.4375 배로 줄어든 것이다 (PaintedCats.BodyScale).
        private const float CatHeight = 0.7f;
        private const float CatHalfWidth = 0.3f;

        // 비킨 판이 귀에서 이보다 멀리 뜨지 않는다 (칸). 판이 설비의 것으로 읽혀야 한다.
        private const float MaxFloatGap = 0.25f;

        // 설비의 위 칸 (y 6) 의 아랫변과, 그 칸 안에서 고양이의 발이 서는 높이들: 설비에 붙어 선 자리 (몸의 반지름), 칸의 가운데, 길에 닿기 직전.
        private const float RowAboveStations = 6f;
        private static readonly float[] s_standHeights = { 0.3f, 0.5f, 0.9f };

        // 판이 비키지 않아도 되는 자리들 (설비의 발에서): 아래 칸에서 붙어 선 자리, 왼쪽 칸에서 붙어 선 자리, 위의 길의 가운데.
        private static readonly Vector2[] s_clearStands = { new Vector2(0f, -0.55f), new Vector2(-0.8f, 0.25f), new Vector2(0f, 2.25f) };

        private const string CheeseVatId = "CheeseVat";
        private const string PickleJarId = "PickleJar";
        private const string AgingShelfId = "AgingShelf";

        // 화면 문구 (영어).
        private const string BuildTitle = "Build a Workshop";
        private const string BuildLabel = "Build";
        private const string BuildOpens = "Adds a cheese vat and a pickle jar\nHousewarming gift: ripening cheese";
        private const string ExpandTitle = "Bigger Workshop";
        private const string ExpandLabel = "Expand";
        private const string ExpandOpens = "More room and an aging shelf\nYou stock the aging shelf yourself";
        private const string BusyTomorrowText = "Ready tomorrow morning";
        private const string BusyNightsText = "Ready in 2 nights";
        private const string BuiltText = "The workshop is ready!";
        private const string ExpandedText = "Workshop expanded!";
        private const string NeedsMilkText = "Add milk to make cheese";
        private const string NeedsEggText = "Add an egg to pickle it";
        private const string NeedsCheeseText = "Add cheese to age it";
        private const string ReadyLinePrefix = "Waiting at the workshop: ";
        private const string HireText = "Hire at the home board";
        private const string LoadIconName = "SPR_Action_Pot";
        private const string PickledEggName = "Pickled Egg";

        // 옅은 제안의 비침은 이보다 낮아야 눈으로 갈린다. 비침을 견줄 때의 오차.
        private const float MaxSoftAlpha = 0.75f;
        private const float AlphaTolerance = 0.01f;

        // 실제 시간으로 잰 간격에서 봐주는 한 프레임의 어긋남 (초), 안내의 시간을 조금 흘리는 걸음과 전부 내리는 시간 (초).
        private const float FrameSlackSeconds = 0.05f;

        // 긴 프레임의 길이 (이어 넣는 간격의 배수) 와 초를 밀리초로.
        private const float LongFrameIntervals = 1.5f;
        private const float MillisecondsPerSecond = 1000f;
        private const float NoticeTick = 0.05f;
        private const float AllNoticesSeconds = 20f;

        // 칸의 왼쪽 끝에서 이만큼 들어간 자리 (칸). 몸의 반지름보다 작아 왼쪽 칸에 걸친다.
        private const float LeanOffset = 0.05f;

        // 공방을 짓는 값과 넓히는 값 (설계 §2.4) 과 시험의 재화.
        private const int BuildPrice = 4000;
        private const int SecondPrice = 12000;
        private const int SpareCoins = 500;

        // 설비의 번호 (SO_AtelierSettings_Main 의 순서) 와 단계마다의 칸의 수.
        private const int CheeseVat = 0;
        private const int PickleJar = 1;
        private const int AgingShelf = 2;
        private const int StationCount = 3;
        private const int BaseLevel = 0;
        private const int FirstLevel = 1;
        private const int MaxLevel = 2;
        private const int FirstLevelSlots = 2;
        private const int SecondLevelSlots = 4;

        private const int FirstDay = 1;
        private const int StartDay = 5;
        private const int NextDay = 6;
        private const int ThirdDay = 7;

        // 설비의 발은 칸의 가운데보다 이만큼 아래다 (SO_AtelierSettings_Main).
        private const float StationDrop = 0.25f;
        private const float PositionTolerance = 0.001f;

        // 다 된 것이 있는 설비의 판은 가끔 통통 뛴다 (표지판의 딱지와 같은 높이). 쉬는 자리를 견줄 때 그만큼은 봐준다.
        private const float HopTolerance = 0.08f;
        private const int StackLimit = 99;

        // 표지판의 칸 (끝 단계에는 숙성 선반의 칸) 과 그것을 쓰는 자리 (왼쪽에서 오른쪽을 본다).
        private readonly Vector2Int _signCell = new Vector2Int(9, 5);
        private readonly Vector2Int _leftOfSign = new Vector2Int(8, 5);

        // 치즈 통과 그것을 쓰는 자리 (왼쪽에서 오른쪽을 본다), 그 아래 칸 (오른쪽을 보면 치즈 통은 마주 보지 않는 곁이다).
        private readonly Vector2Int _vatCell = new Vector2Int(12, 5);
        private readonly Vector2Int _leftOfVat = new Vector2Int(11, 5);
        private readonly Vector2Int _belowVat = new Vector2Int(12, 4);

        // 절임 항아리와 그것을 쓰는 자리 (왼쪽에서 오른쪽을 본다), 그 아래 칸 (위를 본다).
        private readonly Vector2Int _jarCell = new Vector2Int(14, 5);
        private readonly Vector2Int _leftOfJar = new Vector2Int(13, 5);
        private readonly Vector2Int _belowJar = new Vector2Int(14, 4);

        // 오두막의 발의 칸과 막는 칸의 왼쪽 아래 (3 × 3).
        private readonly Vector2Int _hutCell = new Vector2Int(6, 4);
        private readonly Vector2Int _hutMin = new Vector2Int(5, 4);
        private const int HutSize = 3;

        private ModalPanel _confirm;
        private ExpansionSign _sign;
        private SpriteRenderer _hut;
        private StationProp[] _stations;

        // ---- 서는 것 ----

        [UnityTest]
        public IEnumerator BeforeBuilding_OnlyTheSignStandsAndOffersOpen()
        {
            yield return LoadAtelier(BaseLevel, BuildPrice);
            Region region = World.CurrentRegion;

            Assert.IsTrue(_sign.gameObject.activeInHierarchy, "지을 수 있는데 표지판이 꺼져 있다");
            Assert.AreEqual(ExpansionKind.Atelier, _sign.Kind);
            Assert.AreEqual(_signCell, region.WorldToCell(_sign.transform.position), "표지판의 칸");
            Assert.AreEqual(SignSpriteName, _sign.Picture.sprite.name);
            Assert.IsTrue(_sign.IsAffordable, "값이 있는데 딱지가 회색이다");
            Assert.IsFalse(region.WalkGrid.IsWalkable(_signCell), "표지판이 선 칸을 지나갈 수 있다");
            Assert.IsTrue(region.TryGetInteractableAt(_signCell, out Interactable found), "표지판이 그 칸의 대상이 아니다");
            Assert.AreSame(_sign, found);

            // 공방은 아직 없다: 오두막도 설비도 꺼져 있고 그 칸들은 걷는 풀이다.
            AssertWorld(BaseLevel);
            for (int i = 0; i < StationCount; i++)
            {
                Assert.AreEqual(ActionKind.None, Atelier.GetAction(i), "없는 설비에 할 일이 있다: " + i);
                Assert.IsFalse(Atelier.Load(i), "없는 설비에 넣었다: " + i);
                Assert.AreEqual(0, Atelier.Collect(i), "없는 설비에서 꺼냈다: " + i);
            }

            StandFacing(_leftOfSign, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Open, Player.Offer.Kind, "옆에서 본 표지판");
            Assert.AreSame(_sign, Player.Offer.Target);
        }

        [UnityTest]
        public IEnumerator BeforeTheRanchIsRestored_ThereIsNoSignAndNothingCanBeBought()
        {
            // 의뢰를 끝내지 않은 목장: 공방은 되살아난 목장에 선다.
            yield return LoadWild(
                true, PlayModeTestHelpers.RanchRegionId, _leftOfSign, StartDay, SeededMinute, null,
                EconomySectionId, PlayModeTestHelpers.EconomyJson(BuildPrice + SecondPrice));
            Bind();

            Assert.IsFalse(Atelier.IsOpen);
            Assert.IsFalse(_sign.gameObject.activeInHierarchy, "닫힌 목장에 공방의 표지판이 있다");
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(_signCell));
            Assert.IsFalse(Atelier.CanBuyExpansion());
            Assert.IsFalse(Atelier.BuyExpansion(), "닫힌 목장에서 공방을 샀다");
            Assert.AreEqual(BuildPrice + SecondPrice, Economy.Coins);
            Assert.AreEqual(BaseLevel, Atelier.Level);
        }

        [UnityTest]
        public IEnumerator Relaunch_AtEachLevel_ShowsTheHutAndTheStationsOfThatLevel()
        {
            yield return LoadAtelier(FirstLevel, 0);
            AssertWorld(FirstLevel);
            Assert.IsTrue(_sign.gameObject.activeInHierarchy, "넓힐 단계가 남았는데 표지판이 없다");
            Assert.IsFalse(_sign.IsAffordable, "값이 모자란데 딱지가 초록이다");

            yield return LoadAtelier(MaxLevel, 0);
            AssertWorld(MaxLevel);
            Assert.IsFalse(_sign.gameObject.activeInHierarchy, "끝 단계인데 표지판이 서 있다");

            // 표지판이 물러난 칸에 숙성 선반이 서 있고 그 칸의 대상이다.
            Region region = World.CurrentRegion;
            Assert.IsTrue(region.TryGetInteractableAt(_signCell, out Interactable found), "숙성 선반이 표지판의 칸의 대상이 아니다");
            Assert.AreSame(_stations[AgingShelf], found);
            Assert.IsFalse(region.WalkGrid.IsWalkable(_signCell));
        }

        [UnityTest]
        public IEnumerator OtherRegions_HideTheAtelierAndItComesBackWithTheRanch()
        {
            yield return LoadAtelierWith(
                PlayModeTestHelpers.AtelierJson(FirstLevel, Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, StartDay)), 0,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, 1)));
            Assert.AreEqual(ActionKind.Collect, Atelier.GetAction(CheeseVat), "전제: 치즈가 다 됐다");

            Assert.IsTrue(World.WarpTo(FarmRegionId, FromRanchSpawnId));
            yield return null;
            Assert.IsFalse(_hut.gameObject.activeInHierarchy, "농장에 공방의 오두막이 있다");
            Assert.IsFalse(_sign.gameObject.activeInHierarchy, "농장에 공방의 표지판이 있다");
            for (int i = 0; i < StationCount; i++)
            {
                Assert.IsFalse(_stations[i].gameObject.activeInHierarchy, "농장에 공방의 설비가 있다: " + i);
                Assert.AreEqual(ActionKind.None, Atelier.GetAction(i), "다른 지역에서 설비에 할 일이 있다: " + i);
            }

            // 농장의 같은 칸은 그대로 걷는 칸이고, 멀리서는 넣지도 꺼내지도 못한다.
            Assert.IsFalse(World.CurrentRegion.TryGetInteractableAt(_vatCell, out Interactable other) && other == _stations[CheeseVat]);
            Assert.AreEqual(0, Atelier.Collect(CheeseVat), "다른 지역에서 꺼냈다");
            Assert.IsFalse(Atelier.Load(PickleJar), "다른 지역에서 넣었다");
            Assert.AreEqual(1, Atelier.CountReady(CheeseVat));

            // 농장에서 넓혀도 (호출은 지역을 보지 않는다) 모습은 목장에 돌아와야 보인다.
            Assert.IsTrue(Atelier.Expand());
            Assert.IsFalse(_stations[AgingShelf].gameObject.activeInHierarchy, "농장에서 넓히니 숙성 선반이 켜졌다");

            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.RanchRegionId, FromFarmSpawnId));
            yield return null;
            AssertWorld(MaxLevel);
            AssertDots(CheeseVat, SecondLevelSlots, 1, 0);
        }

        // ---- 확인 창 ----

        [UnityTest]
        public IEnumerator Confirm_Build_SaysBuildThenSpendsRaisesGiftsNotifiesAndSaves()
        {
            yield return LoadAtelier(BaseLevel, BuildPrice + SpareCoins);

            yield return OpenConfirm();
            Assert.IsTrue(Cycle.IsBusy, "창이 떴는데 흐름이 잠기지 않았다");
            AssertInputLocked("공방의 확인 창이 뜬 동안");
            Assert.AreEqual(BuildTitle, _confirm.TitleText);
            Assert.AreEqual(BuildLabel, _confirm.PrimaryLabelText, "지을 때의 첫 버튼");
            AssertOffer(BuildOpens, Number(BuildPrice), string.Empty);
            Assert.IsTrue(_confirm.IsPrimaryInteractable, "재화가 넉넉한데 짓기가 꺼져 있다");

            PlayModeTestHelpers.Click(_confirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "짓기로 창이 닫힘");

            Assert.IsFalse(_confirm.IsOpen);
            Assert.AreEqual(SpareCoins, Economy.Coins, "재화가 값만큼 줄지 않았다");
            Assert.AreEqual(FirstLevel, Atelier.Level);
            AssertWorld(FirstLevel);
            Assert.IsTrue(Notice.IsVisible, "지었다는 알림이 없다");
            Assert.AreEqual(BuiltText, Notice.Text);
            Assert.IsTrue(Player.enabled, "산 뒤에 입력이 잠긴 채다");

            // 집들이 선물: 치즈 통의 한 칸이 이미 익고 있다 (재료를 치르지 않았다). 내일 아침에 다 된다.
            AssertDots(CheeseVat, FirstLevelSlots, 0, 1);
            AssertDots(PickleJar, FirstLevelSlots, 0, 0);
            string expected = PlayModeTestHelpers.AtelierJson(FirstLevel, Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, NextDay));
            Assert.AreEqual(expected, ReadSaved(AtelierSectionId), "산 그 자리에서 쓴 파일의 공방");
            StringAssert.Contains("\"_coins\":500", ReadSaved(EconomySectionId));

            // 다음 창은 넓히기다: 제목과 첫 버튼이 "넓히기"고 선물이 없다.
            yield return OpenConfirm();
            Assert.AreEqual(ExpandTitle, _confirm.TitleText);
            Assert.AreEqual(ExpandLabel, _confirm.PrimaryLabelText, "넓힐 때의 첫 버튼");
            AssertOffer(ExpandOpens, Number(SecondPrice), Number(SecondPrice - SpareCoins) + " short");
            Assert.IsFalse(_confirm.IsPrimaryInteractable);
            PlayModeTestHelpers.Click(_confirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "나중에로 창이 닫힘");
            Assert.AreEqual(FirstLevel, Atelier.Level);
        }

        [UnityTest]
        public IEnumerator Confirm_AfterTheAtelierWindow_OtherSignsSayExpandAgain()
        {
            // 첫 버튼의 글자는 띄우는 쪽이 쓴다. 공방의 "짓기"가 축사의 창에 남으면 안 된다.
            yield return LoadAtelier(BaseLevel, 0);
            yield return OpenConfirm();
            Assert.AreEqual(BuildLabel, _confirm.PrimaryLabelText);
            PlayModeTestHelpers.Click(_confirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "나중에로 창이 닫힘");

            Services.Get<EventBus>().Publish(new ExpansionRequested(ExpansionKind.Ranch));
            yield return PlayModeTestHelpers.WaitUntil(() => _confirm.IsOpen, "축사의 확인 창이 열림");
            Assert.AreEqual(ExpandLabel, _confirm.PrimaryLabelText, "축사의 창에 공방의 글자가 남았다");
            PlayModeTestHelpers.Click(_confirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "나중에로 창이 닫힘");
        }

        [UnityTest]
        public IEnumerator Confirm_NotEnoughCoins_DisablesBuildAndChangesNothing()
        {
            yield return LoadAtelier(BaseLevel, BuildPrice - SpareCoins);
            string atelierBefore = ReadSaved(AtelierSectionId);
            string economyBefore = ReadSaved(EconomySectionId);
            Assert.IsFalse(_sign.IsAffordable, "값이 모자란데 딱지가 초록이다");

            yield return OpenConfirm();
            AssertOffer(BuildOpens, Number(BuildPrice), Number(SpareCoins) + " short");
            Assert.IsFalse(_confirm.IsPrimaryInteractable, "재화가 모자란데 짓기가 켜져 있다");

            // 버튼의 일이 어떻게든 불려도 (onClick 을 직접 부른다) 사는 쪽이 재화를 다시 본다.
            PlayModeTestHelpers.Click(_confirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "창이 닫힘");
            Assert.AreEqual(BuildPrice - SpareCoins, Economy.Coins, "사지 않았는데 재화가 바뀌었다");
            AssertWorld(BaseLevel);
            Assert.IsFalse(Notice.IsVisible && Notice.Text == BuiltText, "사지 못했는데 지었다는 알림이 떴다");
            Assert.AreEqual(atelierBefore, ReadSaved(AtelierSectionId), "사지 않았는데 디스크의 atelier 가 바뀌었다");
            Assert.AreEqual(economyBefore, ReadSaved(EconomySectionId), "사지 않았는데 디스크의 economy 가 바뀌었다");
        }

        [UnityTest]
        public IEnumerator Confirm_BuildAndExpandTexts_FitTheirBoxesInBothLocales()
        {
            // 짓기의 본문은 두 줄 (무엇이 서는지, 집들이 선물), 넓히기도 두 줄이다 (무엇이 느는지, 숙성 선반은 직접 올린다는 것. S18).
            // 어느 언어에서도 접히거나 넘치지 않는다.
            foreach (string code in new[] { EnglishCode, KoreanCode })
            {
                SelectLocale(EnglishCode);
                yield return LoadAtelier(BaseLevel, 0);
                SelectLocale(code);
                yield return OpenConfirm();
                AssertConfirmFits(2, code + " 짓기");
                PlayModeTestHelpers.Click(_confirm, SecondaryButtonName);
                yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "나중에로 창이 닫힘");

                Assert.IsTrue(Atelier.Expand());
                yield return OpenConfirm();
                AssertConfirmFits(2, code + " 넓히기");
                PlayModeTestHelpers.Click(_confirm, SecondaryButtonName);
                yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "나중에로 창이 닫힘");
            }

            SelectLocale(EnglishCode);
        }

        // ---- 사는 그 호출 ----

        [UnityTest]
        public IEnumerator BuyExpansion_InOneCall_ChangesCoinsLevelGiftNoticeAndFile()
        {
            yield return LoadAtelier(BaseLevel, BuildPrice + SpareCoins);
            Assert.AreEqual(PlayModeTestHelpers.AtelierJson(BaseLevel), ReadSaved(AtelierSectionId), "전제: 디스크의 공방은 0 단계다");
            Assert.AreEqual(BuildPrice, Atelier.NextExpansionPrice);
            Assert.IsTrue(Atelier.CanBuyExpansion());

            // 프레임을 넘기지 않고 본다: 호출이 돌아온 때에 다섯이 모두 끝나 있다.
            Assert.IsTrue(Atelier.BuyExpansion());

            Assert.AreEqual(SpareCoins, Economy.Coins);
            Assert.AreEqual(FirstLevel, Atelier.Level);
            AssertWorld(FirstLevel);
            Assert.AreEqual(1, Atelier.CountFilled(CheeseVat), "집들이 선물이 치즈 통에 없다");
            Assert.AreEqual(0, Atelier.CountReady(CheeseVat), "집들이 선물이 지은 날에 벌써 다 됐다");
            Assert.IsTrue(Notice.IsVisible, "지었다는 알림이 그 호출 안에서 뜨지 않았다");
            Assert.AreEqual(BuiltText, Notice.Text);
            string expected = PlayModeTestHelpers.AtelierJson(FirstLevel, Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, NextDay));
            Assert.AreEqual(expected, ReadSaved(AtelierSectionId));
            StringAssert.Contains("\"_coins\":500", ReadSaved(EconomySectionId));
            Assert.AreEqual(SecondPrice, Atelier.NextExpansionPrice);
            Assert.IsFalse(Atelier.CanBuyExpansion(), "남은 재화로 2 단계를 살 수 있다고 한다");

            // 산 직후에 꺼졌다 켜진 것과 같다 (그 뒤의 저장이 없다): 재화, 단계, 선물이 함께 남는다.
            yield return Relaunch(SceneNames.Game);
            Bind();
            Assert.AreEqual(SpareCoins, Economy.Coins, "다시 켜니 재화가 돌아왔다");
            Assert.AreEqual(FirstLevel, Atelier.Level, "다시 켜니 공방이 사라졌다");
            AssertWorld(FirstLevel);
            AssertDots(CheeseVat, FirstLevelSlots, 0, 1);
        }

        [UnityTest]
        public IEnumerator BuyExpansion_ToTheLastLevel_RetiresTheSignAndTheShelfTakesItsCell()
        {
            // 1 단계의 공방: 치즈 통에 익는 것 하나. 넓혀도 든 것은 그대로고 선물은 다시 오지 않는다.
            yield return LoadAtelierWith(
                PlayModeTestHelpers.AtelierJson(FirstLevel, Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, NextDay)), SecondPrice, null);
            Region region = World.CurrentRegion;
            Assert.IsTrue(_sign.gameObject.activeInHierarchy, "전제: 1 단계에서는 표지판이 서 있다");
            StandFacing(_leftOfSign, Vector2Int.right);

            Assert.IsTrue(Atelier.BuyExpansion(), "2 단계를 사지 못했다");

            Assert.AreEqual(MaxLevel, Atelier.Level);
            Assert.AreEqual(0, Economy.Coins);
            Assert.AreEqual(ExpandedText, Notice.Text);
            Assert.AreEqual(1, Atelier.FilledCount, "넓히는 데 선물이 또 왔거나 든 것이 사라졌다");
            Assert.IsFalse(_sign.gameObject.activeInHierarchy, "다 넓혔는데 표지판이 남았다");
            AssertWorld(MaxLevel);
            AssertDots(CheeseVat, SecondLevelSlots, 0, 1);
            AssertDots(AgingShelf, SecondLevelSlots, 0, 0);
            Assert.IsTrue(region.TryGetInteractableAt(_signCell, out Interactable found), "표지판이 물러난 칸에 숙성 선반이 없다");
            Assert.AreSame(_stations[AgingShelf], found);

            // 표지판 곁에 서서 샀다: 그 자리는 막히지 않았고, 그대로 마주 보면 숙성 선반에 넣기다.
            Assert.IsTrue(region.WalkGrid.IsWalkable(PlayerCell), "산 고양이가 막힌 칸에 서 있다");
            yield return null;
            yield return null;
            Assert.AreSame(_stations[AgingShelf], Player.Offer.Target);
            Assert.AreEqual(ActionKind.Load, Player.Offer.Kind);
            Assert.AreEqual(0, Atelier.NextExpansionPrice, "끝 단계에는 다음 값이 없다");
            Assert.IsFalse(Atelier.BuyExpansion(), "끝 단계에서 또 샀다");

            // 늦게 온 요청 (표지판이 사라지기 직전에 누른 것) 은 창을 띄우지 않고 흐름을 바로 놓는다.
            Services.Get<EventBus>().Publish(new ExpansionRequested(ExpansionKind.Atelier));
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "끝 단계의 요청이 흐름을 놓음");
            Assert.IsFalse(_confirm.IsOpen, "끝 단계에서 확인 창이 떴다");
            Assert.IsTrue(Player.enabled, "끝 단계의 요청 뒤에 입력이 잠긴 채다");

            yield return Relaunch(SceneNames.Game);
            Bind();
            Assert.AreEqual(MaxLevel, Atelier.Level);
            Assert.IsFalse(_sign.gameObject.activeInHierarchy, "다시 켜니 표지판이 돌아왔다");
            AssertWorld(MaxLevel);
        }

        [UnityTest]
        public IEnumerator BuyExpansion_OneCoinShort_ChangesNothing()
        {
            yield return LoadAtelier(BaseLevel, BuildPrice - 1);

            Assert.IsFalse(Atelier.CanBuyExpansion());
            Assert.IsFalse(Atelier.BuyExpansion(), "한 닢 모자란데 샀다");

            Assert.AreEqual(BuildPrice - 1, Economy.Coins);
            AssertWorld(BaseLevel);
            Assert.AreEqual(0, Atelier.FilledCount, "사지 못했는데 선물이 들었다");
            Assert.IsFalse(Notice.IsVisible && Notice.Text == BuiltText, "사지 못했는데 지었다는 알림이 떴다");
            Assert.AreEqual(PlayModeTestHelpers.AtelierJson(BaseLevel), ReadSaved(AtelierSectionId));
            StringAssert.Contains("\"_coins\":3999", ReadSaved(EconomySectionId));
        }

        // ---- 넣기 ----

        [UnityTest]
        public IEnumerator Load_FacingAStation_TakesOneIngredientFromTheBagPerPress()
        {
            // 가방: 우유 3 과 달걀 1. 고른 칸은 달걀이다 (재료를 고르지 않아도 설비가 제 재료를 꺼낸다).
            yield return LoadAtelierWith(
                PlayModeTestHelpers.AtelierJson(FirstLevel), 0,
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, 3), PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, 1)));
            SelectItem(PlayModeTestHelpers.EggItemId);
            int selected = Bag.SelectedIndex;
            PlayerCues cues = Object.FindAnyObjectByType<PlayerCues>();
            int bumps = cues.BumpCount;

            ActionPadButton button = Object.FindAnyObjectByType<ActionPadButton>();
            StandFacing(_leftOfVat, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Load, Player.Offer.Kind, "빈 칸이 있는 설비를 마주 봤다");
            Assert.AreSame(_stations[CheeseVat], Player.Offer.Target);
            Assert.AreEqual(ActionKind.Load, button.ShownKind, "화면의 동작 버튼의 그림");

            Assert.IsTrue(Act(), "넣기가 거절됐다");
            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.MilkItemId), "한 번에 우유 하나가 든다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.EggItemId), "치즈 통에 달걀이 들어갔다");
            Assert.AreEqual(selected, Bag.SelectedIndex, "넣기가 고른 칸을 바꿨다");
            AssertDots(CheeseVat, FirstLevelSlots, 0, 1);
            Assert.AreEqual(bumps + 1, cues.BumpCount, "넣는 몸짓이 없다");
            Assert.IsFalse(Cycle.IsBusy, "넣기가 흐름을 잡았다 (확인 창이 없다)");

            Assert.IsTrue(Act(), "둘째 넣기가 거절됐다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.MilkItemId));
            AssertDots(CheeseVat, FirstLevelSlots, 0, FirstLevelSlots);

            // 칸이 다 찼다: 익는 동안의 누름은 들여다보기다 (S18). 언제 다 되는지만 알리고 남은 우유는 그대로다.
            yield return null;
            Assert.AreEqual(ActionKind.Open, Atelier.GetAction(CheeseVat));
            Assert.AreEqual(ActionKind.Open, button.ShownKind, "다 채웠는데 화면의 버튼이 아직 넣기다");

            // 등 뒤의 표지판은 곁이 아니다 (다 채운 다음의 누름이 사는 창을 띄우지 않는다): 제안은 마주 본 설비다.
            Assert.AreSame(_stations[CheeseVat], Player.Offer.Target, "꽉 찬 설비 앞의 제안이 그 설비가 아니다");
            Assert.IsTrue(Act(), "꽉 찬 설비를 들여다보지 못했다");
            Assert.AreEqual(BusyTomorrowText, Notice.Text, "익는 설비가 언제 다 되는지 말하지 않았다");
            Assert.IsFalse(Cycle.IsBusy, "들여다보기가 흐름을 잡았다 (창이 없다)");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.MilkItemId));
            AssertDots(CheeseVat, FirstLevelSlots, 0, FirstLevelSlots);

            // 기록: 오늘 넣은 둘이 내일 다 된다. 저장을 거쳐 다시 켜도 점이 같다.
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            string cheese = Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, NextDay);
            Assert.AreEqual(PlayModeTestHelpers.AtelierJson(FirstLevel, cheese, cheese), ReadSaved(AtelierSectionId));
            yield return Relaunch(SceneNames.Game);
            Bind();
            AssertDots(CheeseVat, FirstLevelSlots, 0, FirstLevelSlots);
            AssertDots(PickleJar, FirstLevelSlots, 0, 0);
        }

        [UnityTest]
        public IEnumerator Beside_NotFacing_OffersASoftTurnThatSpendsNothingAndFacesTheStation()
        {
            // S18 (ux1): 넣기는 재료를 확인 없이 쓰므로 마주 볼 때만이다. 곁에 서서 다른 쪽을 보는 손에게는 옅은 넣기 그림과 옅은 꺾쇠로
            // "돌아서면 넣는다"를 보이고, 그 누름은 우유를 쓰지 않고 고양이를 설비 쪽으로 돌려세운다.
            yield return LoadAtelierWith(
                PlayModeTestHelpers.AtelierJson(FirstLevel), 0,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, 3)));
            ActionPadButton button = Object.FindAnyObjectByType<ActionPadButton>();
            ActionTargetMark mark = Object.FindAnyObjectByType<ActionTargetMark>();
            ControlSettings controls = PlayModeTestHelpers.FindLoadedAsset<ControlSettings>();
            PlayerCues cues = Object.FindAnyObjectByType<PlayerCues>();
            int bumps = cues.BumpCount;

            // 치즈 통의 아래 칸에서 오른쪽을 본다: 치즈 통은 곁에 있지만 마주 보지 않는다.
            StandFacing(_belowVat, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Turn, Player.Offer.Kind, "곁의 넣을 수 있는 설비로 돌아서기가 뜨지 않았다");
            Assert.AreSame(_stations[CheeseVat], Player.Offer.Target);
            Assert.IsTrue(Player.Offer.IsSoft);
            Assert.AreEqual(ActionKind.Turn, button.ShownKind);
            Assert.AreEqual(LoadIconName, button.ShownIcon.name, "돌아서기의 그림은 넣기의 그림이다 (옅게)");
            Assert.IsTrue(button.IsSoftShown, "돌아서기가 보통 제안의 진하기로 그려졌다");
            Assert.Less(controls.SoftOfferAlpha, MaxSoftAlpha, "전제: 옅은 제안은 눈에 띄게 옅다");
            yield return null;
            Assert.IsTrue(mark.IsVisible, "곁의 설비에 꺾쇠가 없다");
            Assert.IsTrue(mark.IsSoft, "돌아서기의 꺾쇠가 옅지 않다");
            float softAlpha = button.ShownIconColor.a;
            SpriteRenderer corner = mark.GetComponentInChildren<SpriteRenderer>();
            Assert.IsNotNull(corner, "꺾쇠의 그림이 없다");
            float softCornerAlpha = corner.color.a;

            // 옅은 제안이 떠 있는 프레임 (넣기의 박자, 제안 고르기, 꺾쇠) 은 할당하지 않는다.
            Action pace = PrivateAction(Player, "UpdateLoadPace");
            Action refresh = PrivateAction(Player, "RefreshOffer");
            Action draw = PrivateAction(mark, "LateUpdate");
            TestDelegate frame = () =>
            {
                pace();
                refresh();
                draw();
            };
            frame();
            Assert.That(frame, Is.Not.AllocatingGCMemory());

            Assert.IsTrue(Act(), "돌아서기가 거절됐다");
            Assert.AreEqual(Vector2Int.up, Player.Facing, "설비 쪽으로 돌아서지 않았다");
            Assert.AreEqual(_belowVat, PlayerCell, "돌아서기인데 걸었다");
            Assert.AreEqual(3, Bag.CountOf(PlayModeTestHelpers.MilkItemId), "돌아서는 누름이 재료를 썼다");
            Assert.AreEqual(0, Atelier.FilledCount, "돌아서는 누름이 칸을 채웠다");
            Assert.AreEqual(bumps, cues.BumpCount, "돌아서기에 넣는 몸짓이 나왔다");

            // 돌아선 다음의 누름이 넣기다: 보통의 진하기로 바뀐다.
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Load, Player.Offer.Kind);
            Assert.AreSame(_stations[CheeseVat], Player.Offer.Target);
            Assert.IsFalse(Player.Offer.IsSoft);
            Assert.AreEqual(ActionKind.Load, button.ShownKind);
            Assert.IsFalse(button.IsSoftShown, "넣기가 옅게 남았다");
            Assert.IsFalse(mark.IsSoft, "넣기의 꺾쇠가 옅게 남았다");
            Assert.AreEqual(softAlpha, button.ShownIconColor.a * controls.SoftOfferAlpha, AlphaTolerance, "옅은 그림의 비침");
            Assert.AreEqual(softCornerAlpha, corner.color.a * controls.SoftOfferAlpha, AlphaTolerance, "옅은 꺾쇠의 비침");
            Assert.IsTrue(Act(), "넣기가 거절됐다");
            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.MilkItemId));

            // 대각선의 설비는 돌아서도 앞 칸이 아니다: 아무것도 뜨지 않는다.
            StandFacing(new Vector2Int(_belowVat.x - 1, _belowVat.y), Vector2Int.down);
            yield return null;
            yield return null;
            Assert.IsFalse(Player.Offer.HasAction, "대각선의 설비에 제안이 떴다: " + Player.Offer.Kind);
            Assert.IsFalse(Act());
            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.MilkItemId));
        }

        [UnityTest]
        public IEnumerator Beside_WhileWalkingPast_DoesNotOfferTheTurn()
        {
            // S18 재리뷰: 돌아서기는 먹기처럼 멈춰 선 자리의 일이다. 설비 곁을 걸어 지나가는 동안에는 뜨지 않고,
            // 그때 누른 버튼이 걷던 몸을 설비 쪽으로 돌려세우지 않는다.
            yield return LoadAtelierWith(
                PlayModeTestHelpers.AtelierJson(FirstLevel), 0,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, 3)), false);
            ActionPadButton button = Object.FindAnyObjectByType<ActionPadButton>();

            StandFacing(_belowVat, Vector2Int.right);
            yield return PlayModeTestHelpers.WaitUntil(() => Player.Offer.Kind == ActionKind.Turn, "서 있으니 돌아서기가 뜸");
            Assert.AreEqual(ActionKind.Turn, button.ShownKind, "전제: 화면의 버튼도 돌아서기다");

            // 치즈 통의 아래 칸을 오른쪽으로 걸어 지나간다. 그 칸에 있는 동안 치즈 통은 여전히 곁이다.
            HoldStick(Vector2.right);
            int walkingFrames = 0;
            for (int i = 0; i < HeldFrames && PlayerCell == _belowVat; i++)
            {
                yield return null;
                if (!Mover.IsSteering || PlayerCell != _belowVat)
                {
                    continue;
                }

                walkingFrames++;
                Assert.AreNotEqual(ActionKind.Turn, Player.Offer.Kind, "걷는 동안 돌아서기가 떴다");
                Assert.AreNotEqual(ActionKind.Turn, button.ShownKind, "걷는 동안 화면의 버튼이 돌아서기다");
                Assert.IsFalse(Act(), "걷는 동안의 누름이 무엇인가를 했다: " + Player.Offer.Kind);
                Assert.AreEqual(Vector2Int.right, Player.Facing, "걷는 동안의 누름이 몸을 돌려세웠다");
            }

            Assert.Greater(walkingFrames, 0, "준비: 치즈 통의 곁을 걷는 프레임을 하나도 보지 못했다");
            Assert.AreEqual(3, Bag.CountOf(PlayModeTestHelpers.MilkItemId));

            // 멈추면 다시 뜬다.
            ReleaseStick();
            StandFacing(_belowVat, Vector2Int.right);
            yield return PlayModeTestHelpers.WaitUntil(() => Player.Offer.Kind == ActionKind.Turn, "멈추니 돌아서기가 다시 뜸");
        }

        [UnityTest]
        public IEnumerator Load_WithoutTheIngredient_SaysWhatItNeedsAndChangesNothing()
        {
            // 가방에 우유도 달걀도 치즈도 없다.
            yield return LoadAtelier(MaxLevel, 0);
            PlayerCues cues = Object.FindAnyObjectByType<PlayerCues>();
            string before = ReadSaved(AtelierSectionId);
            string[] bag = SnapshotBag();

            yield return AssertNeeds(_leftOfVat, CheeseVat, NeedsMilkText, cues);
            yield return AssertNeeds(_leftOfJar, PickleJar, NeedsEggText, cues);
            yield return AssertNeeds(_leftOfSign, AgingShelf, NeedsCheeseText, cues);

            AssertBagUnchanged(bag, "재료가 없는데 가방이 바뀌었다");
            Assert.AreEqual(0, Atelier.FilledCount);
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(before, ReadSaved(AtelierSectionId));
        }

        [UnityTest]
        public IEnumerator Load_HoldingTheButton_KeepsLoadingTheSameStationAtASteadyPace()
        {
            // S18 (ux5): 넣기로 시작한 누름을 쥐고 있으면 같은 설비에 LoadRepeatSeconds 마다 하나씩 더 넣는다. 누름은 한 번이다.
            // 2 단계의 치즈 통은 네 칸, 가방의 우유는 셋: 셋이 들어가고 재료가 떨어지면 그친다 ("우유가 필요해요" 를 되풀이하지 않는다).
            yield return LoadAtelierWith(
                PlayModeTestHelpers.AtelierJson(MaxLevel), 0,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, 3)), false);
            ControlSettings controls = PlayModeTestHelpers.FindLoadedAsset<ControlSettings>();
            StandFacing(_leftOfVat, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Load, Player.Offer.Kind, "전제: 넣기");
            int acts = Player.ActCount;

            HoldAct();
            yield return PlayModeTestHelpers.WaitUntil(() => Atelier.CountFilled(CheeseVat) == 1, "누른 순간 하나가 들어감");
            float pressed = Time.unscaledTime;
            yield return PlayModeTestHelpers.WaitUntil(() => Atelier.CountFilled(CheeseVat) == 2, "쥐고 있으니 둘째가 들어감");
            float second = Time.unscaledTime;
            Assert.GreaterOrEqual(second - pressed, controls.LoadRepeatSeconds - FrameSlackSeconds, "이어 넣기가 간격보다 빨랐다");
            yield return PlayModeTestHelpers.WaitUntil(() => Atelier.CountFilled(CheeseVat) == 3, "셋째가 들어감");
            Assert.GreaterOrEqual(Time.unscaledTime - second, controls.LoadRepeatSeconds - FrameSlackSeconds, "셋째가 간격보다 빨랐다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.MilkItemId));

            // 재료가 떨어졌다: 더 쥐고 있어도 아무 일도 없고 안내도 없다.
            yield return PlayModeTestHelpers.WaitForRealSeconds(controls.LoadRepeatSeconds * 2f);
            Assert.AreEqual(3, Atelier.CountFilled(CheeseVat));
            Assert.AreNotEqual(NeedsMilkText, Notice.Text, "쥐고 있는 손이 재료가 없다는 안내를 띄웠다");
            Assert.AreEqual(acts + 1, Player.ActCount, "누름은 한 번이다");
            ReleaseAct();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Load_HoldingTheButton_StopsOnReleaseAndWhenTheStationIsFull()
        {
            // 떼면 그치고, 다시 눌러야 다시 넣는다. 칸이 다 차면 그치고, 쥔 손이 "내일 아침에 다 돼요" 를 띄우지 않는다.
            yield return LoadAtelierWith(
                PlayModeTestHelpers.AtelierJson(FirstLevel), 0,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, 5)), false);
            ControlSettings controls = PlayModeTestHelpers.FindLoadedAsset<ControlSettings>();
            StandFacing(_leftOfVat, Vector2Int.right);
            yield return null;
            yield return null;

            HoldAct();
            yield return PlayModeTestHelpers.WaitUntil(() => Atelier.CountFilled(CheeseVat) == 1, "누른 순간 하나가 들어감");
            ReleaseAct();
            yield return PlayModeTestHelpers.WaitForRealSeconds(controls.LoadRepeatSeconds * 2f);
            Assert.AreEqual(1, Atelier.CountFilled(CheeseVat), "뗐는데 이어서 들어갔다");
            Assert.AreEqual(4, Bag.CountOf(PlayModeTestHelpers.MilkItemId));

            // 다시 눌러 쥔다: 남은 한 칸이 차고, 그 뒤로는 쥐고 있어도 그대로다.
            HoldAct();
            yield return PlayModeTestHelpers.WaitUntil(() => Atelier.CountFilled(CheeseVat) == FirstLevelSlots, "다시 누르니 들어감");
            yield return PlayModeTestHelpers.WaitForRealSeconds(controls.LoadRepeatSeconds * 2f);
            Assert.AreEqual(3, Bag.CountOf(PlayModeTestHelpers.MilkItemId), "가득 찬 설비에 우유가 더 들어갔다");
            Assert.AreNotEqual(BusyTomorrowText, Notice.Text, "쥐고 있는 손이 들여다보기를 눌렀다");
            ReleaseAct();
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Open, Player.Offer.Kind, "가득 찬 설비의 제안");
        }

        [UnityTest]
        public IEnumerator Load_HoldingThroughFramesLongerThanTheInterval_LoadsOnlyThePressedOne()
        {
            // S18 재리뷰: 프레임 하나가 이어 넣는 간격보다 길어도 (씬 로드, 끊김) 쥔 손이 보지 못한 사이에 하나가 더 들어가지 않는다.
            // 누른 프레임의 시간은 세지 않고, 그 뒤의 프레임 하나는 간격의 절반까지만 보탠다. 긴 프레임은 메인 스레드를 재워 만든다.
            yield return LoadAtelierWith(
                PlayModeTestHelpers.AtelierJson(MaxLevel), 0,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, 3)), false);
            ControlSettings controls = PlayModeTestHelpers.FindLoadedAsset<ControlSettings>();
            int longFrameMilliseconds = Mathf.CeilToInt(controls.LoadRepeatSeconds * LongFrameIntervals * MillisecondsPerSecond);
            StandFacing(_leftOfVat, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Load, Player.Offer.Kind, "전제: 넣기");

            // 누른 프레임이 간격보다 길다: 누른 순간의 하나만 들어간다.
            HoldAct();
            Thread.Sleep(longFrameMilliseconds);
            yield return PlayModeTestHelpers.WaitUntil(() => Atelier.CountFilled(CheeseVat) > 0, "누른 순간 하나가 들어감");
            Assert.AreEqual(1, Atelier.CountFilled(CheeseVat), "긴 누른 프레임에 둘이 들어갔다");

            // 쥔 채로 그다음 프레임도 간격보다 길다: 그 프레임 하나로는 간격이 차지 않는다.
            Thread.Sleep(longFrameMilliseconds);
            yield return null;
            Assert.GreaterOrEqual(Time.unscaledDeltaTime, controls.LoadRepeatSeconds, "준비: 지난 프레임이 간격보다 길지 않았다");
            Assert.AreEqual(1, Atelier.CountFilled(CheeseVat), "긴 프레임 하나가 간격을 채워 하나가 더 들어갔다");
            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.MilkItemId));

            // 박자는 이어진다: 쥐고 있으면 둘째가 들어간다.
            yield return PlayModeTestHelpers.WaitUntil(() => Atelier.CountFilled(CheeseVat) == 2, "쥐고 있으니 둘째가 들어감");
            ReleaseAct();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Station_BetweenARipeningOneAndAReadyOne_NotFacingEither_OffersTheCollect()
        {
            // S18 재리뷰: 치즈 통은 칸이 전부 익는 중이고 (들여다보기) 절임 항아리에는 다 된 것이 있다 (꺼내기). 두 설비 사이 칸에 서서
            // 어느 쪽도 마주 보지 않으면 꺼내기다: 들여다보기는 마주 볼 때만 뜨므로 옆 설비의 꺼내기를 가리지 않는다.
            string cheese = Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, NextDay);
            yield return LoadAtelierWith(
                PlayModeTestHelpers.AtelierJson(
                    FirstLevel, cheese, cheese, Slot(PickleJarId, PlayModeTestHelpers.PickledEggItemId, StartDay)),
                0, null);
            Assert.AreEqual(ActionKind.Open, Atelier.GetAction(CheeseVat), "전제: 치즈 통은 들여다보기다");
            Assert.AreEqual(ActionKind.Collect, Atelier.GetAction(PickleJar), "전제: 절임 항아리는 꺼내기다");

            Vector2Int between = _leftOfJar;
            Assert.AreEqual(_vatCell + Vector2Int.right, between, "전제: 두 설비 사이의 칸");
            Vector2Int[] away = { Vector2Int.down, Vector2Int.up };
            foreach (Vector2Int facing in away)
            {
                StandFacing(between, facing);
                yield return null;
                yield return null;
                Assert.AreEqual(ActionKind.Collect, Player.Offer.Kind, "두 설비 사이에서 꺼내기가 뜨지 않았다: " + facing);
                Assert.AreSame(_stations[PickleJar], Player.Offer.Target, "두 설비 사이에서 익는 설비를 골랐다: " + facing);
            }

            // 익는 설비를 마주 보면 그 들여다보기다. 누르면 언제 다 되는지 말한다.
            StandFacing(between, Vector2Int.left);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Open, Player.Offer.Kind, "마주 본 익는 설비의 제안");
            Assert.AreSame(_stations[CheeseVat], Player.Offer.Target);
            Assert.IsTrue(Act(), "익는 설비를 들여다보지 못했다");
            Assert.AreEqual(BusyTomorrowText, Notice.Text);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.PickledEggItemId), "들여다보기가 옆 설비에서 꺼냈다");

            // 돌아서 등지면 다시 옆 설비의 꺼내기고, 그 누름이 절임 달걀을 꺼낸다.
            StandFacing(between, Vector2Int.down);
            yield return null;
            Assert.IsTrue(Act(), "두 설비 사이에서 꺼내기가 거절됐다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.PickledEggItemId), "두 설비 사이에서 누른 버튼이 꺼내지 않았다");
            Assert.AreEqual(FirstLevelSlots, Atelier.CountFilled(CheeseVat), "익는 치즈가 바뀌었다");
        }

        [UnityTest]
        public IEnumerator Load_ShowsWhatLeftTheBag_OnTheHotbarBadge()
        {
            // S18 (ux5): 넣을 때 접힌 핫바 위에 "-1" 과 그 재료의 그림이 뜬다. 이어서 넣으면 같은 딱지에 합쳐진다.
            yield return LoadAtelierWith(
                PlayModeTestHelpers.AtelierJson(FirstLevel), 0,
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, 3), PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, 1)));
            ItemCatalog catalog = PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>();
            Assert.IsTrue(catalog.TryGetItem(PlayModeTestHelpers.MilkItemId, out ItemDefinition milk));
            Assert.IsTrue(catalog.TryGetItem(PlayModeTestHelpers.EggItemId, out ItemDefinition egg));
            Assert.IsFalse(Hotbar.IsGainShown, "전제: 딱지가 없다");

            StandFacing(_leftOfVat, Vector2Int.right);
            yield return null;
            Assert.IsTrue(Act());
            Assert.IsTrue(Hotbar.IsGainShown, "넣었는데 딱지가 뜨지 않았다");
            Assert.AreEqual(milk.Icon, Hotbar.GainIcon, "쓴 재료의 그림");
            Assert.AreEqual("-1", Hotbar.GainCountText);

            Assert.IsTrue(Act());
            Assert.AreEqual("-2", Hotbar.GainCountText, "이어서 넣은 것이 합쳐지지 않았다");

            // 다른 재료는 제 딱지로 다시 시작한다.
            StandFacing(_leftOfJar, Vector2Int.right);
            yield return null;
            Assert.IsTrue(Act());
            Assert.AreEqual(egg.Icon, Hotbar.GainIcon);
            Assert.AreEqual("-1", Hotbar.GainCountText);

            // 재료가 없어 못 넣은 누름은 딱지를 바꾸지 않는다.
            Act();
            Assert.AreEqual(NeedsEggText, Notice.Text, "전제: 달걀이 없어 넣지 못했다");
            Assert.AreEqual("-1", Hotbar.GainCountText);
        }

        [UnityTest]
        public IEnumerator FullStation_Pressed_SaysWhenItWillBeReady()
        {
            // S18 (ux7): 칸이 전부 익는 중인 설비를 누르면 언제 다 되는지 한 줄이 뜬다. 밤이 둘인 선반은 남은 밤의 수를 말한다.
            string aging = Slot(AgingShelfId, PlayModeTestHelpers.AgedCheeseItemId, ThirdDay);
            string cheese = Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, NextDay);
            yield return LoadAtelierWith(
                PlayModeTestHelpers.AtelierJson(MaxLevel, cheese, cheese, cheese, cheese, aging, aging, aging, aging), 0,
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, 2), PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CheeseItemId, 2)));
            string before = Atelier.CaptureState();
            Assert.AreEqual(ActionKind.Open, Atelier.GetAction(AgingShelf), "전제: 선반이 가득 찼다");
            Assert.AreEqual(2, Atelier.GetNightsLeft(AgingShelf));
            Assert.AreEqual(1, Atelier.GetNightsLeft(CheeseVat));
            Assert.AreEqual(0, Atelier.GetNightsLeft(PickleJar), "빈 설비에 남은 밤이 있다");

            StandFacing(_leftOfSign, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Open, Player.Offer.Kind, "가득 찬 선반의 제안");
            Assert.AreSame(_stations[AgingShelf], Player.Offer.Target);
            Assert.IsTrue(Act(), "가득 찬 선반을 들여다보지 못했다");
            Assert.AreEqual(BusyNightsText, Notice.Text);

            StandFacing(_leftOfVat, Vector2Int.right);
            yield return null;
            Assert.IsTrue(Act(), "가득 찬 치즈 통을 들여다보지 못했다");
            Assert.AreEqual(BusyTomorrowText, Notice.Text);

            // 들여다보기는 아무것도 바꾸지 않는다.
            Assert.AreEqual(before, Atelier.CaptureState());
            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.MilkItemId));
            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.CheeseItemId));
            Assert.IsFalse(Cycle.IsBusy, "들여다보기가 흐름을 잡았다");

            // 하룻밤이 지나면 선반도 "내일 아침"이다.
            yield return SleepInBedToSummary();
            yield return DismissSummary();
            Assert.AreEqual(1, Atelier.GetNightsLeft(AgingShelf));
        }

        // ---- 꺼내기 ----

        [UnityTest]
        public IEnumerator Collect_ReadySlots_TakesAllIntoTheBagThenTheButtonBecomesLoad()
        {
            // 치즈 통: 다 된 것 하나 (어제), 익는 것 하나 (내일). 가방에 우유 2.
            yield return LoadAtelierWith(
                PlayModeTestHelpers.AtelierJson(
                    FirstLevel,
                    Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, StartDay),
                    Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, NextDay)),
                0,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, 2)));
            AssertDots(CheeseVat, FirstLevelSlots, 1, 1);

            // 꺼내기는 얻기만 한다: 마주 보지 않고 곁에 서도 된다.
            StandFacing(_belowVat, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Collect, Player.Offer.Kind, "다 된 것이 있는 설비의 곁");
            Assert.AreSame(_stations[CheeseVat], Player.Offer.Target);

            StandFacing(_leftOfVat, Vector2Int.right);
            yield return null;
            Assert.AreEqual(ActionKind.Collect, Player.Offer.Kind, "꺼내기가 넣기보다 먼저다");
            Assert.IsTrue(Act(), "꺼내기가 거절됐다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CheeseItemId), "치즈가 가방에 없다");
            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.MilkItemId), "꺼내기가 재료를 넣었다 (한 번에 하나만 한다)");
            AssertDots(CheeseVat, FirstLevelSlots, 0, 1);

            // 꺼낸 누름은 넣기로 이어지지 않는다 (S18, ux5): 손을 떼고 LoadAfterCollectSeconds 가 지날 때까지 그 설비의 넣기는 제안이 아니다.
            // 연달아 누르던 손이 방금 꺼낸 것의 재료를 도로 넣지 않는다.
            float collected = Time.unscaledTime;
            Assert.IsFalse(Act(), "꺼낸 직후의 누름이 넣기가 됐다");
            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.MilkItemId), "꺼낸 직후의 누름이 우유를 넣었다");
            yield return null;
            Assert.IsFalse(Player.Offer.HasAction, "꺼낸 직후에 제안이 있다: " + Player.Offer.Kind);
            ActionPadButton button = Object.FindAnyObjectByType<ActionPadButton>();
            Assert.AreEqual(ActionKind.None, button.ShownKind, "꺼낸 직후의 화면의 버튼");

            // 틈이 지나면 넣기다. 화면의 버튼도 그 그림이다.
            yield return PlayModeTestHelpers.WaitUntil(() => Player.Offer.Kind == ActionKind.Load, "꺼낸 뒤의 틈이 지나 넣기가 됨");
            ControlSettings controls = PlayModeTestHelpers.FindLoadedAsset<ControlSettings>();
            Assert.GreaterOrEqual(Time.unscaledTime - collected, controls.LoadAfterCollectSeconds - FrameSlackSeconds, "틈이 다 차기 전에 넣기가 됐다");
            Assert.AreEqual(ActionKind.Load, button.ShownKind, "틈이 지났는데 화면의 버튼이 넣기가 아니다");
            Assert.IsTrue(Act());
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.MilkItemId));
            AssertDots(CheeseVat, FirstLevelSlots, 0, FirstLevelSlots);

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            string cheese = Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, NextDay);
            Assert.AreEqual(PlayModeTestHelpers.AtelierJson(FirstLevel, cheese, cheese), ReadSaved(AtelierSectionId));
        }

        [UnityTest]
        public IEnumerator Collect_HoldingTheButton_DoesNotGoOnToLoad()
        {
            // 누른 채로 있어도 꺼내기 한 번으로 끝난다: 이어서 넣기가 되어 우유가 줄면 안 된다.
            yield return LoadAtelierWith(
                PlayModeTestHelpers.AtelierJson(FirstLevel, Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, StartDay)), 0,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, 2)), false);
            StandFacing(_leftOfVat, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Collect, Player.Offer.Kind, "전제: 꺼내기");

            HoldAct();
            for (int i = 0; i < HeldFrames; i++)
            {
                yield return null;
            }

            ReleaseAct();
            yield return null;
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CheeseItemId), "치즈를 꺼내지 못했다");
            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.MilkItemId), "꺼내기를 누른 채로 있으니 우유가 들어갔다");
            Assert.AreEqual(0, Atelier.CountFilled(CheeseVat));
        }

        [UnityTest]
        public IEnumerator Collect_HoldingWhileWalkingToTheNextStation_CollectsBothAndLoadsNothing()
        {
            // 치즈 통에서 꺼내며 누른 채로 절임 항아리까지 걸어가 마주 본다: 누름 한 번에 둘 다 꺼내지고, 빈 칸이 생긴 설비에 재료가 들어가지 않는다.
            yield return LoadAtelierWith(
                PlayModeTestHelpers.AtelierJson(
                    FirstLevel,
                    Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, StartDay),
                    Slot(PickleJarId, PlayModeTestHelpers.PickledEggItemId, StartDay)),
                0,
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, 2), PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, 2)),
                false);

            yield return HoldActFromVatToJar();
            Assert.IsTrue(Player.IsRepeating, "설비에서 꺼낸 것이 반복을 끊었다");
            ReleaseAct();
            ReleaseStick();
            yield return null;
            yield return null;

            Assert.AreEqual(1, Player.ActCount, "누름은 한 번이다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CheeseItemId));
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.PickledEggItemId), "누른 채 지나간 절임 항아리에서 꺼내지 않았다");
            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.MilkItemId), "누른 채 걷는 동안 우유가 들어갔다");
            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.EggItemId), "누른 채 걷는 동안 달걀이 들어갔다");
            Assert.AreEqual(0, Atelier.FilledCount);

            // 뗀 뒤 틈이 지나면 넣기다 (바로는 아니다: 꺼내던 손이 이어 누른 것이 달걀을 넣지 않는다).
            Assert.IsFalse(Player.Offer.HasAction, "뗀 직후에 제안이 있다: " + Player.Offer.Kind);
            yield return PlayModeTestHelpers.WaitUntil(() => Player.Offer.Kind == ActionKind.Load, "뗀 뒤의 틈이 지나 넣기가 됨");
            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.EggItemId));
        }

        [UnityTest]
        public IEnumerator Collect_HoldingWhileWalking_StopsWhenTheBagIsFull()
        {
            // 가방은 빈 칸이 없고 치즈 묶음에 한 자리만 남았다. 치즈는 꺼내지고, 절임 달걀은 들어갈 데가 없어 반복이 그치고 칸에 남는다.
            yield return LoadAtelierWith(
                PlayModeTestHelpers.AtelierJson(
                    FirstLevel,
                    Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, StartDay),
                    Slot(PickleJarId, PlayModeTestHelpers.PickledEggItemId, StartDay)),
                0,
                PlayModeTestHelpers.FullBagJson(
                    Inventory.NoSelection, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CheeseItemId, StackLimit - 1)),
                false);

            yield return HoldActFromVatToJar();
            Assert.IsFalse(Player.IsRepeating, "가방이 찼는데 반복이 이어진다");
            Assert.AreEqual(BagFullNoticeText, Notice.Text);
            ReleaseAct();
            ReleaseStick();
            yield return null;

            Assert.AreEqual(StackLimit, Bag.CountOf(PlayModeTestHelpers.CheeseItemId));
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.PickledEggItemId));
            Assert.AreEqual(1, Atelier.CountReady(PickleJar), "가방에 들지 못한 절임 달걀이 사라졌다");
        }

        [UnityTest]
        public IEnumerator Collect_BagWithRoomForOne_TakesThatOneAndSaysTheBagIsFull()
        {
            // 치즈 통에 다 된 것 둘. 가방은 빈 칸이 없고 치즈 묶음에 한 자리만 남았다.
            string cheese = Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, StartDay);
            yield return LoadAtelierWith(
                PlayModeTestHelpers.AtelierJson(FirstLevel, cheese, cheese), 0,
                PlayModeTestHelpers.FullBagJson(
                    Inventory.NoSelection, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CheeseItemId, StackLimit - 1)));
            StandFacing(_leftOfVat, Vector2Int.right);
            yield return null;
            yield return null;

            Assert.IsTrue(Act(), "들어가는 하나를 꺼내지 못했다");
            Assert.AreEqual(StackLimit, Bag.CountOf(PlayModeTestHelpers.CheeseItemId));
            AssertDots(CheeseVat, FirstLevelSlots, 1, 0);

            // 남은 하나는 가방이 차서 못 꺼낸다: 안내가 뜨고 칸은 그대로다 (다 된 것은 사라지지 않는다).
            yield return null;
            Assert.AreEqual(ActionKind.Collect, Player.Offer.Kind);
            Act();
            Assert.IsTrue(Notice.IsVisible, "가방이 찼다는 안내가 없다");
            Assert.AreEqual(BagFullNoticeText, Notice.Text);
            Assert.AreEqual(StackLimit, Bag.CountOf(PlayModeTestHelpers.CheeseItemId));
            AssertDots(CheeseVat, FirstLevelSlots, 1, 0);
            Assert.AreEqual(1, Atelier.CountReady(CheeseVat));
        }

        // ---- 하루 ----

        [UnityTest]
        public IEnumerator Collect_BagFullButIngredientInHand_OffersLoadSoTheBagCanBeEmptied()
        {
            // S18 (code3·ux7): 치즈 통에 다 된 것 하나와 빈 칸 하나. 가방은 치즈가 한 개도 못 들어가게 꽉 찼고 그 안에 우유 묶음이 있다.
            // 꺼내기만 제안하면 "가방이 가득 찼어요" 에서 막힌다. 넣기를 제안해 우유를 넣으면 칸이 비어 꺼낼 수 있다.
            yield return LoadAtelierWith(
                PlayModeTestHelpers.AtelierJson(FirstLevel, Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, StartDay)), 0,
                PlayModeTestHelpers.FullBagJson(Inventory.NoSelection, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, 1)));
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.MilkItemId), "전제: 우유 하나");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.CheeseItemId), "전제: 치즈의 묶음이 없다");
            Assert.AreEqual(ActionKind.Load, Atelier.GetAction(CheeseVat), "다 된 것을 못 꺼내는데 넣기를 제안하지 않는다");
            Assert.IsTrue(_stations[CheeseVat].CanLoad);

            StandFacing(_leftOfVat, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Load, Player.Offer.Kind);
            Assert.IsTrue(Act(), "넣기가 거절됐다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.MilkItemId));
            AssertDots(CheeseVat, FirstLevelSlots, 1, 1);

            // 우유의 칸이 비었다: 이제 꺼내기고, 치즈가 그 칸에 든다.
            yield return null;
            Assert.AreEqual(ActionKind.Collect, Player.Offer.Kind, "칸이 비었는데 꺼내기가 아니다");
            Assert.IsTrue(Act(), "꺼내지 못했다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.CheeseItemId));
            AssertDots(CheeseVat, FirstLevelSlots, 0, 1);
        }

        [UnityTest]
        public IEnumerator Collect_BagFullWithoutTheIngredient_StaysCollectAndSaysTheBagIsFull()
        {
            // 넣을 재료가 없으면 꺼내기 그대로다: 누르면 가방이 가득 찼다고 알린다 (까닭을 말하지 않는 넣기로 바뀌지 않는다).
            yield return LoadAtelierWith(
                PlayModeTestHelpers.AtelierJson(FirstLevel, Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, StartDay)), 0,
                PlayModeTestHelpers.FullBagJson(Inventory.NoSelection, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, 1)));
            Assert.AreEqual(ActionKind.Collect, Atelier.GetAction(CheeseVat));
            Assert.IsFalse(_stations[CheeseVat].CanLoad);

            StandFacing(_leftOfVat, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Collect, Player.Offer.Kind);
            Act();
            Assert.AreEqual(BagFullNoticeText, Notice.Text);
            Assert.AreEqual(1, Atelier.CountReady(CheeseVat));
        }

        [UnityTest]
        public IEnumerator Build_BodyLeaningOverTheHutCells_IsPushedOutOfThem()
        {
            // S18 (code1): 오두막이 설 칸 (x 5–7) 의 바로 오른쪽 칸 (8, 5) 의 왼쪽 끝에 선다. 발은 제 칸에 있지만 몸 (반지름 0.3) 이 x 7 의 칸에 걸친다.
            // 지으면 그 칸이 막힌다. 가구를 놓을 때처럼 몸을 선 칸 안으로 밀어내야 벽에 걸친 채 남지 않는다.
            yield return LoadAtelier(BaseLevel, BuildPrice);
            Region region = World.CurrentRegion;
            float radius = PlayModeTestHelpers.FindLoadedAsset<ControlSettings>().BodyRadius;
            Assert.Greater(radius, LeanOffset, "전제: 몸이 옆 칸에 걸치는 자리다");
            var leaning = new Vector2(_leftOfSign.x + LeanOffset, _leftOfSign.y + 0.5f);
            Mover.Teleport(region.GridToWorld(leaning, Player.transform.position.z));
            Assert.IsTrue(GridBody.Fits(region.WalkGrid, leaning, radius), "전제: 짓기 전에는 걸리는 것이 없다");

            Assert.IsTrue(Atelier.BuyExpansion(), "짓지 못했다");

            Vector2 body = region.WorldToGrid(Player.transform.position);
            Assert.IsFalse(region.WalkGrid.IsWalkable(new Vector2Int(_leftOfSign.x - 1, _leftOfSign.y)), "전제: 오두막의 칸이 막혔다");
            Assert.IsTrue(GridBody.Fits(region.WalkGrid, body, radius), "지은 뒤에 몸이 오두막의 칸에 걸쳐 있다: " + body);
            Assert.AreEqual(_leftOfSign, region.WorldToCell(Player.transform.position), "밀려난 몸이 제 칸을 벗어났다");
            Assert.AreEqual(leaning.y, body.y, PositionTolerance, "막히지 않은 쪽으로도 밀렸다");
        }

        [UnityTest]
        public IEnumerator Build_ThroughTheConfirmWindow_BodyLeaningOverTheHutCells_IsPushedOutWhenControlsReturn()
        {
            // 실제 길: 표지판을 마주 보고 확인 창에서 짓는다. 창이 떠 있는 동안 플레이어는 꺼져 있어 알림을 듣지 못한다. 조작이 돌아올 때 민다.
            yield return LoadAtelier(BaseLevel, BuildPrice);
            Region region = World.CurrentRegion;
            float radius = PlayModeTestHelpers.FindLoadedAsset<ControlSettings>().BodyRadius;
            var leaning = new Vector2(_leftOfSign.x + LeanOffset, _leftOfSign.y + 0.5f);
            Mover.Teleport(region.GridToWorld(leaning, Player.transform.position.z));
            Player.Steer(Vector2.zero);
            Player.Face(Vector2Int.right);
            yield return null;
            Assert.AreSame(_sign, Player.PickOffer().Target, "전제: 표지판을 보고 있다");
            Assert.IsTrue(Act(), "표지판의 동작이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(() => _confirm.IsOpen, "공방의 확인 창이 열림");
            Assert.IsFalse(Player.enabled, "전제: 창이 떠 있는 동안 플레이어는 꺼져 있다");

            PlayModeTestHelpers.Click(_confirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "짓기로 창이 닫힘");

            Assert.AreEqual(FirstLevel, Atelier.Level);
            Vector2 body = region.WorldToGrid(Player.transform.position);
            Assert.IsTrue(GridBody.Fits(region.WalkGrid, body, radius), "창에서 지은 뒤에 몸이 오두막의 칸에 걸쳐 있다: " + body);
        }

        [UnityTest]
        public IEnumerator FirstHandCollect_ThenTheHireHintShowsOnceAndStaysLongEnoughToRead()
        {
            // S18 (design2·ux6): "집 게시판에서 일을 맡겨요" 는 지은 직후가 아니라 처음 손으로 꺼낸 뒤에 한 번 뜬다 (손으로 한 바퀴 돌아 본 뒤가 맡길 때다).
            // 한 번 일러 주는 안내는 다시 볼 길이 없어 보통의 안내 (1.5 초) 보다 오래 (HintSeconds) 떠 있다.
            string cheese = Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, StartDay);
            string pickled = Slot(PickleJarId, PlayModeTestHelpers.PickledEggItemId, StartDay);
            yield return LoadAtelierWith(PlayModeTestHelpers.AtelierJson(FirstLevel, cheese, cheese, pickled), 0, null);
            GameSettings settings = PlayModeTestHelpers.FindLoadedAsset<GameSettings>();
            Assert.Greater(settings.HintSeconds, settings.NoticeSeconds, "전제: 한 번짜리 안내가 더 오래 뜬다");
            Assert.IsFalse(Notice.IsVisible, "전제: 켠 직후에는 안내가 없다");

            StandFacing(_leftOfVat, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.IsTrue(Act(), "꺼내지 못했다");
            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.CheeseItemId));

            // 먼저 도감의 새 항목이고, 그것이 내려간 뒤에 맡기는 곳의 안내다.
            Notice.Advance(NoticeTick);
            Assert.AreEqual(PlayModeTestHelpers.NewEntryNotice(PlayModeTestHelpers.CheeseItemId), Notice.Text);
            Notice.Advance(settings.NoticeSeconds);
            Assert.IsTrue(Notice.IsVisible, "처음 꺼냈는데 일꾼을 맡기는 곳의 안내가 없다");
            Assert.AreEqual(HireText, Notice.Text);
            Notice.Advance(settings.HintSeconds - NoticeTick * 3f);
            Assert.IsTrue(Notice.IsVisible, "한 번짜리 안내가 일찍 내려갔다");
            Assert.AreEqual(HireText, Notice.Text);
            Notice.Advance(NoticeTick * 3f);
            Assert.IsFalse(Notice.IsVisible, "안내가 내려가지 않았거나 되풀이된다");

            // 다른 가공품을 처음 꺼낼 때에는 새 항목만 뜨고 그 안내는 다시 뜨지 않는다 (첫 가공품에서 한 번).
            StandFacing(_leftOfJar, Vector2Int.right);
            yield return null;
            Assert.IsTrue(Act(), "절임 달걀을 꺼내지 못했다");
            Notice.Advance(NoticeTick);
            Assert.AreEqual(PlayModeTestHelpers.NewEntryNotice(PickledEggName), Notice.Text);
            Notice.Advance(settings.NoticeSeconds);
            Assert.IsFalse(Notice.IsVisible, "둘째 가공품에서 안내가 다시 떴다: " + Notice.Text);

            // 저장하고 다시 켜도 다시 뜨지 않는다.
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            yield return Relaunch(SceneNames.Game);
            Bind();
            Notice.Advance(AllNoticesSeconds);
            Assert.IsFalse(Notice.IsVisible, "다시 켜니 안내가 다시 떴다: " + Notice.Text);
        }

        [UnityTest]
        public IEnumerator HireHint_CoveredBeforeItCouldBeRead_ComesBackAfterTheCoveringNotice()
        {
            // 한 번짜리 안내가 HintMinSeconds 를 못 채우고 다른 안내에 덮이면 그 안내가 내려간 뒤에 다시 뜬다. 읽을 만큼 떠 있었으면 다시 뜨지 않는다.
            string cheese = Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, StartDay);
            yield return LoadAtelierWith(PlayModeTestHelpers.AtelierJson(FirstLevel, cheese), 0, null);
            GameSettings settings = PlayModeTestHelpers.FindLoadedAsset<GameSettings>();
            EventBus bus = Services.Get<EventBus>();
            StandFacing(_leftOfVat, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.IsTrue(Act(), "꺼내지 못했다");
            Notice.Advance(NoticeTick);
            Notice.Advance(settings.NoticeSeconds);
            Assert.AreEqual(HireText, Notice.Text, "전제: 맡기는 곳의 안내가 떴다");

            // 반 초 만에 다른 안내가 덮는다.
            Notice.Advance(settings.HintMinSeconds * 0.5f);
            bus.Publish(new InventoryFull());
            Assert.AreEqual(BagFullNoticeText, Notice.Text, "전제: 다른 안내가 덮었다");
            Notice.Advance(settings.NoticeSeconds + NoticeTick);
            Assert.IsTrue(Notice.IsVisible, "덮인 안내가 돌아오지 않았다");
            Assert.AreEqual(HireText, Notice.Text);

            // 이번에는 읽을 만큼 (HintMinSeconds) 떠 있은 뒤에 덮인다: 돌아오지 않는다.
            Notice.Advance(settings.HintMinSeconds + NoticeTick);
            bus.Publish(new InventoryFull());
            Notice.Advance(settings.NoticeSeconds + NoticeTick);
            Assert.IsFalse(Notice.IsVisible, "읽은 안내가 다시 떴다: " + Notice.Text);
        }

        [UnityTest]
        public IEnumerator Day_BuyLoadSleepCollect_TheWholeLoopWorksInTheRealScene()
        {
            // 값이 있고 우유 2 와 달걀 1 을 든 채 표지판 앞에 선다.
            yield return LoadAtelierWith(
                PlayModeTestHelpers.AtelierJson(BaseLevel), BuildPrice,
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, 2), PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, 1)));

            // 짓는다 (표지판 → 확인 창 → 짓기).
            yield return OpenConfirm();
            PlayModeTestHelpers.Click(_confirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "짓기로 창이 닫힘");
            Assert.AreEqual(FirstLevel, Atelier.Level);

            // 넣는다: 치즈 통에 우유 하나 (선물 옆의 빈 칸), 절임 항아리에 달걀 하나.
            StandFacing(_leftOfVat, Vector2Int.right);
            yield return null;
            Assert.IsTrue(Act(), "치즈 통에 넣지 못했다");
            StandFacing(_leftOfJar, Vector2Int.right);
            yield return null;
            Assert.IsTrue(Act(), "절임 항아리에 넣지 못했다");
            AssertDots(CheeseVat, FirstLevelSlots, 0, FirstLevelSlots);
            AssertDots(PickleJar, FirstLevelSlots, 0, 1);
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.MilkItemId));
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.EggItemId));

            // 잔다: 아침의 정산에 "공방에서 다 됨 3" (선물 하나, 넣은 둘).
            yield return SleepToSummary();
            StringAssert.Contains(ReadyLinePrefix + "3", SummaryPanel.BodyText);
            yield return DismissSummary();
            Assert.AreEqual(NextDay, Cycle.Day);

            // 목장에 돌아오면 점이 다 됨이고, 꺼내면 가방에 든다.
            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.RanchRegionId, FromFarmSpawnId));
            yield return null;
            AssertDots(CheeseVat, FirstLevelSlots, FirstLevelSlots, 0);
            AssertDots(PickleJar, FirstLevelSlots, 1, 0);

            StandFacing(_leftOfVat, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Collect, Player.Offer.Kind);
            Assert.IsTrue(Act(), "치즈를 꺼내지 못했다");
            StandFacing(_leftOfJar, Vector2Int.right);
            yield return null;
            Assert.IsTrue(Act(), "절임 달걀을 꺼내지 못했다");
            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.CheeseItemId), "선물과 넣은 우유의 치즈");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.PickledEggItemId));
            Assert.AreEqual(0, Atelier.FilledCount);

            // 꺼낸 것까지 디스크에 남는다.
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(PlayModeTestHelpers.AtelierJson(FirstLevel), ReadSaved(AtelierSectionId));
        }

        [UnityTest]
        public IEnumerator Morning_WaitingLine_IsAbsentAtZeroThenCountsWhatWaitsWithoutGrowing()
        {
            // 숙성 선반의 것은 모레 다 된다. 내일 아침에는 공방의 줄이 없다 (0 을 적지 않는다). 모레 아침에는 "1" 이 적힌다.
            yield return LoadAtelierWith(
                PlayModeTestHelpers.AtelierJson(MaxLevel, Slot(AgingShelfId, PlayModeTestHelpers.AgedCheeseItemId, ThirdDay)), 0, null);

            yield return SleepToSummary();
            StringAssert.DoesNotContain(ReadyLinePrefix, SummaryPanel.BodyText);
            yield return DismissSummary();

            yield return SleepToSummary();
            StringAssert.Contains(ReadyLinePrefix + "1", SummaryPanel.BodyText);
            yield return DismissSummary();

            // 할 일을 적는 줄이다 (S18): 꺼내지 않고 하루 더 자면 그 하나가 다음 아침에도 기다린다고 적힌다 (둘로 늘지 않는다).
            yield return SleepToSummary();
            StringAssert.Contains(ReadyLinePrefix + "1", SummaryPanel.BodyText);
            yield return DismissSummary();
            Assert.AreEqual(1, Atelier.CountReady(AgingShelf), "꺼내지 않은 것이 사라졌다");
        }

        [UnityTest]
        public IEnumerator Morning_AfterAwayDays_CountsEverySlotOnce()
        {
            // 내일 다 되는 치즈 둘과 모레 다 되는 숙성 치즈 하나. 사흘을 꺼 두었다 돌아오면 정산 하나에 셋이 한 번씩 세어진다
            // (날마다의 수를 더하지 않는다: 돌아온 아침에 기다리는 수다).
            string cheese = Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, NextDay);
            yield return LoadAtelierWith(
                PlayModeTestHelpers.AtelierJson(MaxLevel, cheese, cheese, Slot(AgingShelfId, PlayModeTestHelpers.AgedCheeseItemId, ThirdDay)), 0,
                null);

            Now += PlayModeTestHelpers.MaxAwayDays * (long)PlayModeTestHelpers.AwayDaySeconds;
            Cycle.Advance(0f);
            yield return WaitForAwaySummary();
            StringAssert.Contains(ReadyLinePrefix + "3", SummaryPanel.BodyText);
            yield return DismissSummary();
            Assert.AreEqual(StartDay + PlayModeTestHelpers.MaxAwayDays, Cycle.Day);
        }

        [UnityTest]
        public IEnumerator LeftoverRecords_WithoutTheAtelier_StayQuietUntilItIsBuilt()
        {
            // 깨진 파일에만 있는 꼴: 공방이 없는데 (0 단계) 든 것이 셋이다. 지우지 않고, 짓기 전에는 어디에도 보이지 않는다.
            yield return LoadAtelierWith(
                PlayModeTestHelpers.AtelierJson(
                    BaseLevel,
                    Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, StartDay),
                    Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, NextDay),
                    Slot(AgingShelfId, PlayModeTestHelpers.AgedCheeseItemId, NextDay)),
                BuildPrice + SecondPrice, null);
            AssertWorld(BaseLevel);
            Assert.AreEqual(ActionKind.None, Atelier.GetAction(CheeseVat));
            Assert.AreEqual(0, Atelier.Collect(CheeseVat), "없는 공방에서 꺼냈다");

            yield return SleepToSummary();
            StringAssert.DoesNotContain(ReadyLinePrefix, SummaryPanel.BodyText, "없는 공방의 다 됨을 알렸다");
            yield return DismissSummary();
            Assert.AreEqual(3, Atelier.FilledCount, "남은 기록이 사라졌다");

            // 지으면 치즈 통의 둘이 다 됨으로 보이고 꺼낼 수 있다. 칸이 이미 찼으므로 집들이 선물은 더 들지 않는다 (칸을 넘기지 않는다).
            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.RanchRegionId, FromFarmSpawnId));
            yield return null;
            Assert.IsTrue(Atelier.BuyExpansion());
            AssertDots(CheeseVat, FirstLevelSlots, FirstLevelSlots, 0);
            Assert.AreEqual(3, Atelier.FilledCount);
            Assert.AreEqual(FirstLevelSlots, Atelier.Collect(CheeseVat));

            // 넓히면 숙성 선반의 하나도 닿는다.
            Assert.IsTrue(Atelier.BuyExpansion());
            AssertDots(AgingShelf, SecondLevelSlots, 1, 0);
            Assert.AreEqual(1, Atelier.Collect(AgingShelf));
        }

        [UnityTest]
        public IEnumerator CountWaiting_BeforeAndAfterCollecting_CountsWhatIsLeftAtTheStations()
        {
            // 기다리는 수는 그 날 설비에 남은 다 된 칸이다 (S18): 익는 중인 것과 이미 꺼낸 것은 세지 않는다.
            string cheese = Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, NextDay);
            yield return LoadAtelierWith(PlayModeTestHelpers.AtelierJson(FirstLevel, cheese, cheese), 0, null);
            Assert.AreEqual(0, Atelier.CountWaiting(StartDay), "익는 중인 것을 기다린다고 셌다");
            Assert.AreEqual(2, Atelier.CountWaiting(NextDay));

            Cycle.SetTime(NextDay, SeededMinute);
            Assert.AreEqual(2, Atelier.Collect(CheeseVat), "전제: 둘을 꺼냈다");
            Assert.AreEqual(0, Atelier.CountWaiting(NextDay), "꺼낸 것을 아직 기다린다고 센다");
            Assert.AreEqual(0, Atelier.CountWaiting(0), "없는 날");
        }

        // ---- 도우미 ----

        // 버튼을 누르고 있는 프레임 수 (반복이 있다면 여러 번 돌 만큼).
        private const int HeldFrames = 40;

        // 공방의 단계와 재화를 심고, 되살린 목장의 표지판 왼쪽에서 [정지] 로 켠다 (날 5). 가방은 진짜 시작 가방이다.
        private IEnumerator LoadAtelier(int level, int coins)
        {
            return LoadAtelierWith(PlayModeTestHelpers.AtelierJson(level), coins, null);
        }

        private IEnumerator LoadAtelierWith(string atelierJson, int coins, string inventoryJson, bool isFrozen = true)
        {
            yield return LoadWild(
                isFrozen, PlayModeTestHelpers.RanchRegionId, _leftOfSign, StartDay, SeededMinute, inventoryJson,
                QuestSectionId, PlayModeTestHelpers.CompletedQuestJson(FirstDay),
                AtelierSectionId, atelierJson,
                EconomySectionId, PlayModeTestHelpers.EconomyJson(coins));
            Bind();
        }

        // 씬을 불러올 때마다 다시 찾는다. 전부 꺼져 있을 수 있어 꺼진 것까지 찾는다.
        private void Bind()
        {
            _confirm = PlayModeTestHelpers.FindPanel(HudCanvasName, ExpandConfirmName);
            _sign = Atelier.GetComponentInChildren<ExpansionSign>(true);
            Assert.IsNotNull(_sign, "게임 씬에 공방의 표지판이 없다");
            Transform hut = Atelier.transform.Find(HutObjectName);
            Assert.IsNotNull(hut, "게임 씬에 공방의 오두막이 없다");
            _hut = hut.GetComponent<SpriteRenderer>();
            _stations = Atelier.GetComponentsInChildren<StationProp>(true);
            Assert.AreEqual(StationCount, _stations.Length, "게임 씬의 설비의 수");
        }

        // 표지판 왼쪽에 서서 오른쪽을 보고 동작 버튼을 누른다. 확인 창이 열릴 때까지 기다린다.
        private IEnumerator OpenConfirm()
        {
            StandFacing(_leftOfSign, Vector2Int.right);
            yield return null;
            Assert.AreSame(_sign, Player.PickOffer().Target, "전제: 표지판을 보고 있다");
            Assert.IsTrue(Act(), "표지판의 동작이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(() => _confirm.IsOpen, "공방의 확인 창이 열림");
        }

        // 치즈 통을 마주 보고 동작 버튼을 누른 채, 절임 항아리의 아래 칸까지 걸어가 위를 (항아리를) 민다. 버튼과 스틱은 쥔 채로 돌아온다.
        private IEnumerator HoldActFromVatToJar()
        {
            StandFacing(_leftOfVat, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Collect, Player.Offer.Kind, "전제: 꺼내기");
            HoldAct();
            yield return PlayModeTestHelpers.WaitUntil(() => Player.IsRepeating, "꺼내기가 반복으로 잠김");
            yield return WalkToCell(_belowJar);
            HoldStick(Vector2.up);
            for (int i = 0; i < HeldFrames; i++)
            {
                yield return null;
            }
        }

        // 재료가 없는 채 그 설비를 마주 보고 누른다: 넣기가 뜨고, 누르면 그 설비의 안내 한 줄과 갸웃이 나오고 칸은 그대로다.
        private IEnumerator AssertNeeds(Vector2Int stand, int station, string text, PlayerCues cues)
        {
            StandFacing(stand, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Load, Player.Offer.Kind, "재료가 없어도 넣기는 뜬다 (눌러야 무엇이 필요한지 안다): " + station);
            Assert.AreSame(_stations[station], Player.Offer.Target);
            int tilts = cues.TiltCount;
            Act();
            Assert.IsTrue(Notice.IsVisible, "무엇이 필요한지 안내가 없다: " + station);
            Assert.AreEqual(text, Notice.Text);
            Assert.AreEqual(tilts + 1, cues.TiltCount, "갸웃하지 않았다: " + station);
            Assert.AreEqual(0, Atelier.CountFilled(station), "재료 없이 칸이 찼다: " + station);
        }

        private static Action PrivateAction(object target, string name)
        {
            MethodInfo method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "메서드가 없다: " + name);
            return (Action)Delegate.CreateDelegate(typeof(Action), target, method);
        }

        private string ReadSaved(string sectionId)
        {
            return PlayModeTestHelpers.ReadSection(SaveDirectory, sectionId);
        }

        private static string Slot(string stationId, string itemId, int readyDay)
        {
            return PlayModeTestHelpers.AtelierSlotJson(stationId, itemId, readyDay);
        }

        private static string Number(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        // 확인 창의 세 줄: 무엇이 생기는지, 값 (동전 그림 옆의 숫자), 모자란 수 (넉넉하면 빈다).
        private void AssertOffer(string opens, string cost, string note)
        {
            Assert.AreEqual(opens, _confirm.BodyText, "무엇이 생기는지");
            Assert.AreEqual(cost, _confirm.CostText, "값");
            Assert.AreEqual(note, _confirm.CostNoteText, "모자란 수");
        }

        // 떠 있는 확인 창의 제목, 본문, 첫 버튼의 글자가 제 상자 안에 있고 본문이 그 줄 수다 (접히지 않았다).
        private void AssertConfirmFits(int bodyLines, string where)
        {
            string[] paths = { ConfirmTitlePath, ConfirmBodyPath, ConfirmPrimaryLabelPath };
            for (int i = 0; i < paths.Length; i++)
            {
                Transform found = _confirm.transform.Find(paths[i]);
                Assert.IsNotNull(found, "확인 창에 글자가 없다: " + paths[i]);
                var text = found.GetComponent<TMP_Text>();
                text.ForceMeshUpdate();
                Assert.IsFalse(string.IsNullOrEmpty(text.text), where + ": 글자가 비었다: " + paths[i]);
                Assert.IsFalse(text.isTextOverflowing, where + ": 세로로 넘친다: " + paths[i] + " = " + text.text);
                Assert.LessOrEqual(
                    text.GetPreferredValues().x, text.rectTransform.rect.width + LayoutTolerance,
                    where + ": 가로로 넘친다: " + paths[i] + " = " + text.text);
                if (paths[i] == ConfirmBodyPath)
                {
                    Assert.AreEqual(bodyLines, text.textInfo.lineCount, where + ": 본문의 줄 수 (접혔다): " + text.text);
                }
            }
        }

        // 지금 지역(목장)에 그 단계의 공방이 서 있는지: 오두막의 그림과 자리와 막는 칸, 그 단계에 있는 설비의 그림과 자리와 막는 칸.
        // 없는 것은 꺼져 있고 그 칸은 걷는 풀이다 (표지판의 칸은 표지판이나 숙성 선반이 막는다).
        private void AssertWorld(int level)
        {
            Region region = World.CurrentRegion;
            Assert.AreEqual(PlayModeTestHelpers.RanchRegionId, region.Id, "공방은 목장에서 본다");
            Assert.AreEqual(level, Atelier.Level, "공방의 단계");

            bool isBuilt = level > BaseLevel;
            Assert.AreEqual(isBuilt, _hut.gameObject.activeInHierarchy, "오두막이 켜져 있는가");
            if (isBuilt)
            {
                Assert.AreEqual(level == FirstLevel ? HutFirstSpriteName : HutSecondSpriteName, _hut.sprite.name, "오두막의 그림");
                Vector3 feet = region.CellToWorld(_hutCell);
                Assert.AreEqual(feet.x, _hut.transform.position.x, PositionTolerance, "오두막의 자리 (x)");
                Assert.AreEqual(feet.y, _hut.transform.position.y, PositionTolerance, "오두막의 자리 (y)");
            }

            for (int y = 0; y < HutSize; y++)
            {
                for (int x = 0; x < HutSize; x++)
                {
                    var cell = new Vector2Int(_hutMin.x + x, _hutMin.y + y);
                    Assert.AreEqual(!isBuilt, region.WalkGrid.IsWalkable(cell), "오두막의 칸을 걸을 수 있는가: " + cell);
                }
            }

            Vector2Int[] cells = { _vatCell, _jarCell, _signCell };
            string[] ids = { CheeseVatId, PickleJarId, AgingShelfId };
            int[] capacities =
            {
                level == BaseLevel ? 0 : (level == FirstLevel ? FirstLevelSlots : SecondLevelSlots),
                level == BaseLevel ? 0 : (level == FirstLevel ? FirstLevelSlots : SecondLevelSlots),
                level == MaxLevel ? SecondLevelSlots : 0,
            };
            for (int i = 0; i < StationCount; i++)
            {
                StationProp prop = _stations[i];
                Assert.AreEqual(capacities[i], Atelier.GetCapacity(i), "설비의 칸의 수: " + ids[i]);
                if (capacities[i] == 0)
                {
                    Assert.IsFalse(prop.gameObject.activeInHierarchy, "아직 없는 설비가 켜져 있다: " + ids[i]);
                    if (cells[i] != _signCell)
                    {
                        Assert.IsTrue(region.WalkGrid.IsWalkable(cells[i]), "아직 없는 설비의 칸을 걸을 수 없다: " + ids[i]);
                        Assert.IsFalse(region.TryGetInteractableAt(cells[i], out _), "아직 없는 설비의 칸에 대상이 있다: " + ids[i]);
                    }

                    continue;
                }

                Assert.IsTrue(prop.gameObject.activeInHierarchy, "있는 설비가 꺼져 있다: " + ids[i]);
                Assert.AreEqual(StationSpritePrefix + ids[i], prop.Picture.sprite.name, "설비의 그림");
                Vector3 feet = region.CellToWorld(cells[i]) + Vector3.down * StationDrop;
                Assert.AreEqual(feet.x, prop.transform.position.x, PositionTolerance, "설비의 자리 (x): " + ids[i]);
                Assert.AreEqual(feet.y, prop.transform.position.y, PositionTolerance, "설비의 자리 (y): " + ids[i]);
                Assert.IsFalse(region.WalkGrid.IsWalkable(cells[i]), "설비의 칸을 지나갈 수 있다: " + ids[i]);
                Assert.IsTrue(region.TryGetInteractableAt(cells[i], out Interactable found), "설비의 칸에 대상이 없다: " + ids[i]);
                Assert.AreSame(prop, found, "설비의 칸의 대상이 그 설비가 아니다: " + ids[i]);
                Assert.AreEqual(capacities[i], prop.ShownDots, "설비 위의 점의 수: " + ids[i]);
            }

            // 설비 사이와 표지판 곁의 서는 칸은 늘 걷는 풀이다.
            Assert.IsTrue(region.WalkGrid.IsWalkable(_leftOfSign), "표지판 왼쪽");
            Assert.IsTrue(region.WalkGrid.IsWalkable(_leftOfVat), "치즈 통 왼쪽");
            Assert.IsTrue(region.WalkGrid.IsWalkable(_leftOfJar), "절임 항아리 왼쪽");
        }

        // ---- 칸의 점과 고양이 (S18) ----

        [UnityTest]
        public IEnumerator CatBehindAStation_TheRowFloatsAboveItsEars_AndNeverCoversIt()
        {
            // 길에서 내려와 설비의 위 칸에 서는 것이 가장 흔한 자리다. 판과 점은 그 고양이를 덮지도, 그 머리 뒤로 숨지도 않는다.
            yield return LoadAtelierWith(
                PlayModeTestHelpers.AtelierJson(MaxLevel, Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, StartDay)), 0, null);
            var cat = Player.GetComponent<SortingGroup>();
            Assert.IsNotNull(cat, "전제: 내 고양이는 발의 자리로 앞뒤가 가려진다");
            for (int i = 0; i < StationCount; i++)
            {
                StationProp prop = _stations[i];
                Vector3 feet = prop.transform.position;
                SpriteRenderer plate = prop.Row.Find(PlateName).GetComponent<SpriteRenderer>();

                // 판과 점은 설비의 그림과 따로, 고양이와 같은 줄에서 제 높이로 가려진다 (한 덩어리로 설비의 발에 묶이면 뒤에 선 고양이를 덮는다).
                var row = prop.Row.GetComponent<SortingGroup>();
                Assert.IsNotNull(row, "판과 점이 따로 묶이지 않았다: " + i);
                Assert.AreEqual(cat.sortingLayerID, row.sortingLayerID, "판과 점의 층: " + i);
                Assert.AreEqual(cat.sortingOrder, row.sortingOrder, "판과 점의 순서: " + i);
                Assert.IsNull(prop.GetComponentInParent<SortingGroup>(), "설비의 뿌리가 판까지 한 덩어리로 묶는다: " + i);
                Assert.AreEqual(0f, prop.Lift, PositionTolerance, "전제: 고양이가 멀리 있으면 판은 쉬는 자리다: " + i);
                float rest = prop.Row.position.y;
                Assert.Greater(plate.bounds.min.y, prop.Picture.bounds.max.y - PositionTolerance, "쉬는 판이 설비의 그림 위에 있지 않다: " + i);

                foreach (float height in s_standHeights)
                {
                    var stand = new Vector3(feet.x, World.CurrentRegion.GridToWorld(new Vector2(0f, RowAboveStations + height), 0f).y, 0f);
                    Mover.Teleport(stand);
                    yield return PlayModeTestHelpers.WaitUntil(() => !prop.IsMakingWay, "판이 비킴");
                    float ears = stand.y + CatHeight;
                    Assert.Greater(plate.bounds.min.y, ears, "판이 뒤에 선 고양이를 덮는다: " + i + " / " + height);
                    Assert.Less(plate.bounds.min.y - ears, MaxFloatGap, "판이 고양이에게서 너무 멀리 떴다: " + i + " / " + height);
                    Assert.Greater(prop.Row.position.y, stand.y, "판이 고양이보다 앞에 그려진다: " + i + " / " + height);
                }

                // 판의 끝에 몸이 걸쳐도 비킨다.
                Mover.Teleport(new Vector3(plate.bounds.max.x + CatHalfWidth * 0.5f, feet.y + 1.05f, 0f));
                yield return PlayModeTestHelpers.WaitUntil(() => !prop.IsMakingWay, "판이 비킴");
                Assert.Greater(prop.Lift, 0f, "판의 끝에 걸친 고양이를 비키지 않는다: " + i);

                // 아래 칸, 옆 칸, 위의 길에 선 고양이는 판에 닿지 않는다: 판은 쉬는 자리로 돌아온다.
                foreach (Vector2 offset in s_clearStands)
                {
                    var stand = new Vector3(feet.x + offset.x, feet.y + offset.y, 0f);
                    Mover.Teleport(stand);
                    yield return PlayModeTestHelpers.WaitUntil(() => !prop.IsMakingWay, "판이 돌아옴");
                    Assert.AreEqual(0f, prop.Lift, PositionTolerance, "닿지 않는 고양이를 비켰다: " + i + " / " + offset);
                    Assert.AreEqual(rest, prop.Row.position.y, HopTolerance, "판이 쉬는 자리로 돌아오지 않았다: " + i + " / " + offset);
                    Bounds bounds = plate.bounds;
                    bool overlaps = bounds.min.x < stand.x + CatHalfWidth && bounds.max.x > stand.x - CatHalfWidth
                        && bounds.min.y < stand.y + CatHeight && bounds.max.y > stand.y;
                    Assert.IsFalse(overlaps, "쉬는 판이 고양이와 겹친다: " + i + " / " + offset);
                }
            }
        }

        [UnityTest]
        public IEnumerator BusyDots_FillNightByNight_OnTheTwoNightShelf()
        {
            // 숙성 선반은 두 밤이다: 어제 넣은 것 (내일 다 됨) 은 거의 찬 점, 오늘 넣은 것 (모레 다 됨) 은 조금 찬 점. 밤이 하나인 치즈 통은 늘 반이다.
            yield return LoadAtelierWith(
                PlayModeTestHelpers.AtelierJson(
                    MaxLevel, Slot(CheeseVatId, PlayModeTestHelpers.CheeseItemId, NextDay),
                    Slot(AgingShelfId, PlayModeTestHelpers.AgedCheeseItemId, NextDay),
                    Slot(AgingShelfId, PlayModeTestHelpers.AgedCheeseItemId, ThirdDay)),
                0, PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CheeseItemId, 1)));
            Assert.AreEqual(DotBusySpriteName, DotSpriteName(CheeseVat, 0));
            Assert.AreEqual(DotBusyHighSpriteName, DotSpriteName(AgingShelf, 0));
            Assert.AreEqual(DotBusyLowSpriteName, DotSpriteName(AgingShelf, 1));
            Assert.AreEqual(DotEmptySpriteName, DotSpriteName(AgingShelf, 2));

            // 하룻밤이 지나면 한 걸음씩 나아간다 (목장에 선 채로 날이 바뀐다): 앞의 것은 다 됐고, 뒤의 것은 거의 찼다.
            yield return SleepInBedToSummary();
            yield return DismissSummary();
            Assert.AreEqual(NextDay, Cycle.Day);
            Assert.AreEqual(DotReadySpriteName, DotSpriteName(CheeseVat, 0));
            Assert.AreEqual(DotReadySpriteName, DotSpriteName(AgingShelf, 0));
            Assert.AreEqual(DotBusyHighSpriteName, DotSpriteName(AgingShelf, 1));

            // 오늘 새로 올린 것은 다시 조금 찬 점에서 시작한다.
            Assert.IsTrue(Atelier.Load(AgingShelf), "전제: 빈 칸에 넣는다");
            Assert.AreEqual(DotBusyLowSpriteName, DotSpriteName(AgingShelf, 2));
        }

        private string DotSpriteName(int station, int dot)
        {
            Transform found = _stations[station].transform.Find(DotNamePrefix + dot.ToString(CultureInfo.InvariantCulture));
            Assert.IsNotNull(found, "설비 아래에 점이 없다: " + dot);
            return found.GetComponent<SpriteRenderer>().sprite.name;
        }

        // 그 설비 위의 점: 칸의 수와, 왼쪽부터 다 됨 (큰 초록), 익는 중 (호박색), 빔 (고리) 의 순서와 그림. 주인이 세는 수와도 같다.
        private void AssertDots(int station, int capacity, int ready, int busy)
        {
            StationProp prop = _stations[station];
            Assert.AreEqual(capacity, prop.ShownDots, "점의 수: " + station);
            Assert.AreEqual(ready, prop.ShownReady, "다 됨으로 보이는 점: " + station);
            Assert.AreEqual(busy, prop.ShownBusy, "익는 중으로 보이는 점: " + station);
            Assert.AreEqual(ready, Atelier.CountReady(station), "주인이 세는 다 된 칸: " + station);
            Assert.AreEqual(ready + busy, Atelier.CountFilled(station), "주인이 세는 찬 칸: " + station);
            float lastX = float.NegativeInfinity;
            for (int i = 0; i < SecondLevelSlots; i++)
            {
                Transform dot = prop.transform.Find(DotNamePrefix + i.ToString(CultureInfo.InvariantCulture));
                Assert.IsNotNull(dot, "설비 아래에 점이 없다: " + i);
                var renderer = dot.GetComponent<SpriteRenderer>();
                Assert.AreEqual(i < capacity, renderer.enabled, "점이 켜져 있는가: " + station + " / " + i);
                if (i >= capacity)
                {
                    continue;
                }

                // 익는 점은 밤마다 차오르는 그림 가운데 하나다 (밤이 하나인 설비는 늘 반이다. 걸음은 BusyDots_FillNightByNight 가 본다).
                string expected = i < ready ? DotReadySpriteName : (i < ready + busy ? DotBusySpriteName : DotEmptySpriteName);
                if (station == AgingShelf && expected == DotBusySpriteName)
                {
                    StringAssert.StartsWith(expected, renderer.sprite.name, "점의 그림: " + station + " / " + i);
                }
                else
                {
                    Assert.AreEqual(expected, renderer.sprite.name, "점의 그림: " + station + " / " + i);
                }

                // 그림의 뿌리 안의 자리로 견준다 (막 선 설비는 솟기 전이라 뿌리의 크기가 0 이다). 점은 판과 점의 뿌리 (Row) 의 높이에 놓인다.
                Assert.Greater(dot.localPosition.x, lastX, "점이 왼쪽부터 놓이지 않았다: " + station + " / " + i);
                Assert.Greater(
                    prop.Row.localPosition.y + dot.localPosition.y, prop.Picture.sprite.bounds.max.y,
                    "점이 설비의 그림 위에 있지 않다: " + station + " / " + i);
                lastX = dot.localPosition.x;
            }
        }
    }
}
