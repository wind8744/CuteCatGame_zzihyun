using System.Collections;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 축사를 넓히는 길을 Game 씬에서 검증한다 (M11 S4): 단계마다 있는 동물의 수 (3 → 5 → 8), 아직 오지 않은 동물이 꺼져 있고
    /// 돌봄·줍기·일꾼의 몫 어디에서도 세지 않는가, 표지판이 축사 옆에 서서 "열기"가 되는가, 재화가 모자라면 살 수 없는가,
    /// 산 그 호출 안에서 재화·단계·동물·알림·저장이 함께 끝나는가 (바로 다시 켜도 남는가), 옛 저장과 벗어난 단계를 어떻게 읽는가.
    /// 모든 파일은 이 테스트의 임시 폴더에만 쓴다.
    /// </summary>
    public sealed class RanchExpansionTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string FromRanchSpawnId = "FromRanch";
        private const string FromFarmSpawnId = "FromFarm";
        private const string QuestSectionId = "quest";
        private const string RanchSectionId = "ranch";
        private const string EconomySectionId = "economy";
        private const string CorruptSuffix = ".corrupt-";

        private const string ExpandConfirmName = "UI_ExpandConfirm";
        private const string SignSpriteName = "SPR_ExpansionSign_Ranch";
        private const string ChickenSpriteName = "SPR_AnimalChicken_Stand";
        private const string CowSpriteName = "SPR_AnimalCow_Stand";
        private const string AnimalSpriteChildName = "Body/Sprite";

        // 화면 문구 (영어).
        private const string ExpandTitle = "Bigger Barn";
        private const string FirstOfferOpens = "New friends: Chicken x1, Cow x1";
        private const string SecondOfferOpens = "New friends: Chicken x1, Cow x2";
        private const string FirstOfferShort = "500 short";
        private const string RanchExpandedText = "New friends moved in!";
        private const string FiveBroughtLine = "Workers brought: 5";
        private const string ThreeBroughtLine = "Workers brought: 3";

        // 축사를 넓히는 값 (설계 §2.2) 과 시험의 재화.
        private const int FirstPrice = PlayModeTestHelpers.RanchFirstPrice;
        private const int SecondPrice = PlayModeTestHelpers.RanchSecondPrice;
        private const int ShortCoins = 2500;
        private const int SpareCoins = 500;

        // 값의 줄의 글자 (숫자만) 와, 1 단계를 사고 SpareCoins 가 남았을 때 2 단계에 모자란 수의 줄.
        private static readonly string s_firstOfferCost = FirstPrice.ToString(CultureInfo.InvariantCulture);
        private static readonly string s_secondOfferCost = SecondPrice.ToString(CultureInfo.InvariantCulture);
        private static readonly string s_secondOfferShort = (SecondPrice - SpareCoins).ToString(CultureInfo.InvariantCulture) + " short";
        private const int CoinsForTwoWages = 200;

        private const int BaseLevel = 0;
        private const int FirstLevel = 1;
        private const int MaxLevel = 2;
        private const int LevelAboveMax = 5;

        // 단계마다 있는 동물의 수와, 모든 단계를 합친 수.
        private const int BaseAnimalCount = 3;
        private const int FirstLevelAnimalCount = 5;
        private const int AllAnimalCount = 8;

        // 1 단계에 오는 첫 동물 (닭) 과 2 단계에 오는 첫 동물 (닭).
        private const int FirstNewAnimal = 3;
        private const int FirstLastLevelAnimal = 5;

        private const int FirstDay = 1;
        private const int StartDay = 2;
        private const int ThirdDay = 3;

        // 일꾼이 축사 1 에서 하루에 가져오는 것: 닭 셋의 달걀, 소 둘의 우유.
        private const int EggsPerDayAtFirstLevel = 3;
        private const int MilkPerDayAtFirstLevel = 2;

        private const float PositionTolerance = 0.001f;

        // 모든 단계의 동물이 서는 칸과 산출물이 놓이는 칸 (번호 순서). 앞의 셋이 처음부터 있는 동물이다.
        private readonly Vector2Int[] _animalCells =
        {
            new Vector2Int(5, 10), new Vector2Int(8, 10), new Vector2Int(17, 9), new Vector2Int(5, 12), new Vector2Int(20, 7),
            new Vector2Int(8, 12), new Vector2Int(17, 5), new Vector2Int(20, 5),
        };

        private readonly Vector2Int[] _productCells =
        {
            new Vector2Int(5, 9), new Vector2Int(8, 9), new Vector2Int(17, 8), new Vector2Int(5, 11), new Vector2Int(20, 6),
            new Vector2Int(8, 11), new Vector2Int(17, 4), new Vector2Int(20, 4),
        };

        private readonly string[] _spriteNames =
        {
            ChickenSpriteName, ChickenSpriteName, CowSpriteName, ChickenSpriteName, CowSpriteName,
            ChickenSpriteName, CowSpriteName, CowSpriteName,
        };

        // 표지판의 칸 (축사 건물의 왼쪽 아래 모서리의 대각선) 과, 거기서 표지판을 쓰는 자리 둘 (왼쪽에서 오른쪽을 본다, 아래에서 위를 본다).
        private readonly Vector2Int _signCell = new Vector2Int(11, 10);
        private readonly Vector2Int _leftOfSign = new Vector2Int(10, 10);
        private readonly Vector2Int _belowSign = new Vector2Int(11, 9);

        // 1 단계에 오는 닭 (5, 12) 의 왼쪽 칸. 그 닭이 아직 없으면 여기서 오른쪽을 봐도 할 일이 없다.
        private readonly Vector2Int _leftOfFirstNewAnimal = new Vector2Int(4, 12);

        // 집의 일꾼 게시판 앞 (일꾼의 시험이 시작하는 자리), Farm 의 큰길.
        private readonly Vector2Int _boardFront = new Vector2Int(4, 5);
        private readonly Vector2Int _farmRoad = new Vector2Int(25, 8);

        private ModalPanel _confirm;
        private ExpansionSign _sign;

        // ---- 단계마다의 동물 ----

        [UnityTest]
        public IEnumerator Animals_AtEachLevel_AreThreeThenFiveThenEight()
        {
            yield return LoadBarn(BaseLevel, 0);
            Assert.AreEqual(MaxLevel, Ranch.MaxLevel);
            AssertAnimalsShown(BaseAnimalCount);

            // 넓힌 그 호출 안에서 그 단계의 동물이 제 칸에 보인다. 앞의 동물은 그대로다.
            Assert.IsTrue(Ranch.Expand());
            Assert.AreEqual(FirstLevel, Ranch.Level);
            AssertAnimalsShown(FirstLevelAnimalCount);

            Assert.IsTrue(Ranch.Expand());
            Assert.AreEqual(MaxLevel, Ranch.Level);
            AssertAnimalsShown(AllAnimalCount);

            Assert.IsFalse(Ranch.Expand(), "끝 단계에서 더 넓어졌다");
            Assert.AreEqual(MaxLevel, Ranch.Level);
        }

        [UnityTest]
        public IEnumerator Relaunch_AtSavedLevel_ShowsThatManyAnimals()
        {
            yield return LoadBarn(FirstLevel, 0);
            Assert.AreEqual(FirstLevel, Ranch.Level);
            AssertAnimalsShown(FirstLevelAnimalCount);

            // 새로 온 동물도 처음부터 있던 동물처럼 돌보고, 다음 날 산출물을 낸다.
            Assert.IsTrue(Ranch.Tend(FirstNewAnimal), "1 단계에 온 닭을 돌보지 못했다");
            Assert.IsTrue(AnimalObject(FirstNewAnimal).IsHeartShown, "돌본 새 동물에 하트가 없다");
            Cycle.SetTime(ThirdDay, SeededMinute);
            Assert.IsTrue(Ranch.HasProduct(FirstNewAnimal), "새 동물이 다음 날 산출물을 내지 않았다");
            Assert.IsTrue(ProductObject(FirstNewAnimal).gameObject.activeInHierarchy);
            Assert.IsTrue(Ranch.Collect(FirstNewAnimal), "새 동물의 산출물을 줍지 못했다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.EggItemId), "새 닭의 달걀이 가방에 없다");

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            yield return Relaunch(SceneNames.Game);
            BindExpansion();
            Assert.AreEqual(FirstLevel, Ranch.Level, "다시 켜니 축사가 줄었다");
            AssertAnimalsShown(FirstLevelAnimalCount);

            // 2 단계로 심은 저장은 여덟 마리다.
            yield return LoadBarn(MaxLevel, 0);
            Assert.AreEqual(MaxLevel, Ranch.Level);
            AssertAnimalsShown(AllAnimalCount);
        }

        [UnityTest]
        public IEnumerator HiddenAnimals_CannotBeTendedCollectedOrCounted()
        {
            yield return LoadBarn(BaseLevel, 0);
            Assert.AreEqual(BaseAnimalCount, Ranch.AnimalCount, "전제: 넓히지 않은 축사");

            // 아직 오지 않은 동물은 동물이 아니다: 손의 돌봄과 줍기도, 일꾼의 몫도 받지 않는다.
            for (int i = BaseAnimalCount; i < AllAnimalCount; i++)
            {
                Assert.IsFalse(Ranch.Tend(i), "오지 않은 동물을 돌봤다: " + i);
                Assert.IsFalse(Ranch.TendOn(i, StartDay), "일꾼이 오지 않은 동물을 돌봤다: " + i);
                Assert.IsFalse(Ranch.TakeProductOn(i, ThirdDay, out _), "일꾼이 오지 않은 동물의 산출물을 거뒀다: " + i);
                Assert.IsFalse(Ranch.Collect(i), "오지 않은 동물의 산출물을 주웠다: " + i);
                Assert.IsFalse(Ranch.IsTendedToday(i), "오지 않은 동물에 돌봄이 있다: " + i);
                Assert.IsFalse(Ranch.HasProduct(i), "오지 않은 동물에 산출물이 있다: " + i);
            }

            // 날이 지나도 산출물이 생기지 않는다.
            Cycle.SetTime(ThirdDay, SeededMinute);
            for (int i = BaseAnimalCount; i < AllAnimalCount; i++)
            {
                Assert.IsFalse(Ranch.HasProduct(i), "오지 않은 동물이 다음 날 산출물을 냈다: " + i);
                Assert.IsFalse(ProductObject(i).gameObject.activeInHierarchy, "오지 않은 동물의 산출물이 놓였다: " + i);
            }

            Assert.AreEqual(0, Ranch.CollectedToday);

            // 그 동물이 설 칸 옆에서 봐도 할 일이 없다 (꺼진 오브젝트는 대상이 아니다).
            StandFacing(_leftOfFirstNewAnimal, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.IsNull(Player.Offer.Target, "오지 않은 동물이 동작 버튼의 대상이다");

            // 저장에도 빈 기록뿐이다.
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            Assert.AreEqual(PlayModeTestHelpers.RanchJson(), ReadSaved(RanchSectionId));
        }

        // ---- 일꾼 ----

        [UnityTest]
        public IEnumerator Worker_AtFirstLevel_TendsAndBringsFromFiveAnimalsOnly()
        {
            yield return LoadWorkAtLevel(FirstLevel);
            Assert.AreEqual(FirstLevelAnimalCount, Ranch.AnimalCount, "전제: 축사 1");

            // 첫 아침에는 돌보기만 하고, 둘째 아침에 그 돌봄이 낸 것을 상자로 옮긴다.
            yield return SleepToSummary();
            yield return DismissSummary();
            for (int i = 0; i < FirstLevelAnimalCount; i++)
            {
                Assert.IsTrue(Ranch.IsTendedToday(i), "일꾼이 있는 동물을 돌보지 않았다: " + i);
            }

            yield return SleepToSummary();
            string secondBody = SummaryPanel.BodyText;
            yield return DismissSummary();

            Assert.AreEqual(EggsPerDayAtFirstLevel, Work.CountInCrate(PlayModeTestHelpers.EggItemId), "받는 상자의 Egg");
            Assert.AreEqual(MilkPerDayAtFirstLevel, Work.CountInCrate(PlayModeTestHelpers.MilkItemId), "받는 상자의 Milk");
            Assert.AreEqual(FirstLevelAnimalCount, Work.CrateCount, "받는 상자의 합");
            StringAssert.Contains(FiveBroughtLine, secondBody);

            // 아직 오지 않은 세 마리는 저장에도 빈 기록이다 (날을 넘기며 저장됐다).
            RanchSaveData saved = JsonUtility.FromJson<RanchSaveData>(ReadSaved(RanchSectionId));
            Assert.AreEqual(FirstLevel, saved.Level);
            Assert.AreEqual(AllAnimalCount, saved.Animals.Count);
            for (int i = 0; i < AllAnimalCount; i++)
            {
                bool isThere = i < FirstLevelAnimalCount;
                Assert.AreEqual(isThere, saved.Animals[i].TendedDay != 0, "저장된 돌봄: " + i);
                Assert.AreEqual(0, saved.Animals[i].ReadyDay, "저장된 산출물: " + i);
            }
        }

        [UnityTest]
        public IEnumerator Worker_AtBaseLevel_LeavesTheAnimalsNotYetThereUntouched()
        {
            yield return LoadWorkAtLevel(BaseLevel);

            yield return SleepToSummary();
            yield return DismissSummary();
            yield return SleepToSummary();
            string secondBody = SummaryPanel.BodyText;
            yield return DismissSummary();

            Assert.AreEqual(BaseAnimalCount, Work.CrateCount, "받는 상자의 합");
            StringAssert.Contains(ThreeBroughtLine, secondBody);
            RanchSaveData saved = JsonUtility.FromJson<RanchSaveData>(ReadSaved(RanchSectionId));
            Assert.AreEqual(BaseLevel, saved.Level);
            for (int i = BaseAnimalCount; i < AllAnimalCount; i++)
            {
                Assert.AreEqual(0, saved.Animals[i].TendedDay, "일꾼이 오지 않은 동물을 돌봤다: " + i);
                Assert.AreEqual(0, saved.Animals[i].ReadyDay, "오지 않은 동물에 산출물이 있다: " + i);
                Assert.AreEqual(0, saved.Animals[i].CollectedDay, "오지 않은 동물에 주운 날이 있다: " + i);
            }
        }

        // ---- 표지판 ----

        [UnityTest]
        public IEnumerator Sign_BeforeFullyExpanded_StandsBesideTheBarnAndOffersOpen()
        {
            yield return LoadBarn(BaseLevel, FirstPrice);
            Region region = World.CurrentRegion;

            Assert.IsTrue(_sign.gameObject.activeInHierarchy, "넓힐 단계가 남았는데 표지판이 꺼져 있다");
            Assert.AreEqual(ExpansionKind.Ranch, _sign.Kind);
            Assert.AreEqual(_signCell, region.WorldToCell(_sign.transform.position), "표지판의 칸");
            Assert.AreEqual(SignSpriteName, _sign.Picture.sprite.name);
            Assert.IsFalse(region.WalkGrid.IsWalkable(_signCell), "표지판이 선 칸을 지나갈 수 있다");
            Assert.IsTrue(region.TryGetInteractableAt(_signCell, out Interactable found), "표지판이 그 칸의 대상이 아니다");
            Assert.AreSame(_sign, found);

            // 동작 버튼: 옆에서도 아래에서도 표지판을 보면 "열기"다.
            StandFacing(_leftOfSign, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Open, Player.Offer.Kind, "옆에서 본 표지판");
            Assert.AreSame(_sign, Player.Offer.Target);

            StandFacing(_belowSign, Vector2Int.up);
            yield return null;
            Assert.AreEqual(ActionKind.Open, Player.Offer.Kind, "아래에서 본 표지판");
            Assert.AreSame(_sign, Player.Offer.Target);

            // 1 단계에서도 그대로 서 있다.
            Assert.IsTrue(Ranch.Expand());
            Assert.IsTrue(_sign.gameObject.activeInHierarchy, "1 단계에서 표지판이 사라졌다");
            Assert.IsFalse(region.WalkGrid.IsWalkable(_signCell));
        }

        [UnityTest]
        public IEnumerator Sign_AfterFullyExpanded_IsGoneAndItsCellIsWalkable()
        {
            yield return LoadBarn(FirstLevel, SecondPrice);
            Region region = World.CurrentRegion;
            Assert.IsTrue(_sign.gameObject.activeInHierarchy, "전제: 1 단계에서는 표지판이 서 있다");

            Assert.IsTrue(Ranch.BuyExpansion(), "2 단계를 사지 못했다");

            Assert.AreEqual(MaxLevel, Ranch.Level);
            Assert.IsFalse(_sign.gameObject.activeInHierarchy, "다 넓혔는데 표지판이 남았다");
            Assert.IsTrue(region.WalkGrid.IsWalkable(_signCell), "표지판이 사라진 칸을 걸을 수 없다");
            Assert.IsFalse(region.TryGetInteractableAt(_signCell, out _), "사라진 표지판이 아직 대상이다");

            // 늦게 온 요청 (표지판이 사라지기 직전에 누른 것) 은 창을 띄우지 않고 흐름을 바로 놓는다.
            Services.Get<EventBus>().Publish(new ExpansionRequested(ExpansionKind.Ranch));
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "끝 단계의 넓히기 요청이 흐름을 놓음");
            Assert.IsFalse(_confirm.IsOpen, "끝 단계에서 넓히기 확인 창이 떴다");
            Assert.IsTrue(Player.enabled, "끝 단계의 요청 뒤에 입력이 잠긴 채다");

            // 다시 켜도 표지판은 없고 그 칸은 걷는 풀이다.
            yield return Relaunch(SceneNames.Game);
            BindExpansion();
            Assert.AreEqual(MaxLevel, Ranch.Level);
            Assert.IsFalse(_sign.gameObject.activeInHierarchy, "다시 켜니 표지판이 돌아왔다");
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(_signCell));
        }

        [UnityTest]
        public IEnumerator Sign_InOtherRegions_IsHiddenAndComesBackWithTheRanch()
        {
            yield return LoadBarn(BaseLevel, FirstPrice);

            Assert.IsTrue(World.WarpTo(FarmRegionId, FromRanchSpawnId));
            yield return null;
            Assert.IsFalse(_sign.gameObject.activeInHierarchy, "농장에 축사의 표지판이 있다");
            Region farm = World.CurrentRegion;
            Assert.IsFalse(farm.TryGetInteractableAt(_signCell, out Interactable other) && other == _sign, "농장의 같은 칸에서 표지판이 찾아진다");

            // 농장에서 넓혀도 (호출은 지역을 보지 않는다) 표지판과 동물은 목장에 돌아와야 보인다.
            Assert.IsTrue(Ranch.Expand());
            Assert.IsFalse(_sign.gameObject.activeInHierarchy, "농장에서 넓히니 표지판이 켜졌다");
            Assert.IsFalse(AnimalObject(FirstNewAnimal).gameObject.activeInHierarchy, "농장에서 넓히니 동물이 켜졌다");

            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.RanchRegionId, FromFarmSpawnId));
            yield return null;
            Assert.IsTrue(_sign.gameObject.activeInHierarchy, "목장에 돌아왔는데 표지판이 없다");
            Assert.IsFalse(World.CurrentRegion.WalkGrid.IsWalkable(_signCell));
            AssertAnimalsShown(FirstLevelAnimalCount);
        }

        // ---- 확인 창 ----

        [UnityTest]
        public IEnumerator Confirm_Expand_SpendsBringsAnimalsNotifiesAndSaves()
        {
            yield return LoadBarn(BaseLevel, FirstPrice + SpareCoins);

            yield return OpenConfirm();
            Assert.IsTrue(Cycle.IsBusy, "창이 떴는데 흐름이 잠기지 않았다");
            AssertInputLocked("넓히기 확인 창이 뜬 동안");
            Assert.AreEqual(ExpandTitle, _confirm.TitleText);
            AssertOffer(FirstOfferOpens, s_firstOfferCost, string.Empty);
            Assert.IsTrue(_confirm.IsPrimaryInteractable, "재화가 넉넉한데 넓히기가 꺼져 있다");

            PlayModeTestHelpers.Click(_confirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "넓히기로 창이 닫힘");

            Assert.IsFalse(_confirm.IsOpen);
            Assert.AreEqual(SpareCoins, Economy.Coins, "재화가 값만큼 줄지 않았다");
            Assert.AreEqual(FirstLevel, Ranch.Level);
            AssertAnimalsShown(FirstLevelAnimalCount);
            Assert.IsTrue(Notice.IsVisible, "넓어졌다는 알림이 없다");
            Assert.AreEqual(RanchExpandedText, Notice.Text);
            Assert.IsTrue(Player.enabled, "산 뒤에 입력이 잠긴 채다");

            // 저장을 따로 부르지 않았다. 산 그 자리에서 쓴 파일에 줄어든 재화와 넓어진 축사가 함께 있다.
            StringAssert.EndsWith("\"_level\":1}", ReadSaved(RanchSectionId));
            StringAssert.Contains("\"_coins\":500", ReadSaved(EconomySectionId));

            // 다음 창은 2 단계의 값과 그 단계에 오는 동물의 수다.
            yield return OpenConfirm();
            AssertOffer(SecondOfferOpens, s_secondOfferCost, s_secondOfferShort);
            Assert.IsFalse(_confirm.IsPrimaryInteractable);
            PlayModeTestHelpers.Click(_confirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "나중에로 창이 닫힘");
        }

        [UnityTest]
        public IEnumerator Confirm_NotEnoughCoins_DisablesExpandAndChangesNothing()
        {
            yield return LoadBarn(BaseLevel, ShortCoins);
            string ranchBefore = ReadSaved(RanchSectionId);
            string economyBefore = ReadSaved(EconomySectionId);

            yield return OpenConfirm();
            AssertOffer(FirstOfferOpens, s_firstOfferCost, FirstOfferShort);
            Assert.IsFalse(_confirm.IsPrimaryInteractable, "재화가 모자란데 넓히기가 켜져 있다");

            // 버튼의 일이 어떻게든 불려도 (onClick 을 직접 부른다) 사는 쪽이 재화를 다시 본다.
            PlayModeTestHelpers.Click(_confirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "창이 닫힘");
            AssertNothingBought(ShortCoins, BaseLevel, BaseAnimalCount);
            Assert.IsFalse(Notice.IsVisible && Notice.Text == RanchExpandedText, "사지 못했는데 넓어졌다는 알림이 떴다");

            // "나중에"도 아무것도 바꾸지 않는다. 디스크의 두 섹션도 그대로다.
            yield return OpenConfirm();
            PlayModeTestHelpers.Click(_confirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "나중에로 창이 닫힘");
            AssertNothingBought(ShortCoins, BaseLevel, BaseAnimalCount);
            Assert.AreEqual(ranchBefore, ReadSaved(RanchSectionId), "사지 않았는데 디스크의 ranch 가 바뀌었다");
            Assert.AreEqual(economyBefore, ReadSaved(EconomySectionId), "사지 않았는데 디스크의 economy 가 바뀌었다");
        }

        // ---- 사는 그 호출 ----

        [UnityTest]
        public IEnumerator BuyExpansion_InOneCall_ChangesCoinsLevelAnimalsNoticeAndFile()
        {
            yield return LoadBarn(BaseLevel, FirstPrice + SpareCoins);
            StringAssert.EndsWith("\"_level\":0}", ReadSaved(RanchSectionId), "전제: 디스크의 축사는 0 단계다");
            Assert.AreEqual(FirstPrice, Ranch.NextExpansionPrice);

            // 프레임을 넘기지 않고 본다: 호출이 돌아온 때에 다섯이 모두 끝나 있다.
            Assert.IsTrue(Ranch.BuyExpansion());

            Assert.AreEqual(SpareCoins, Economy.Coins);
            Assert.AreEqual(FirstLevel, Ranch.Level);
            AssertAnimalsShown(FirstLevelAnimalCount);
            Assert.IsTrue(Notice.IsVisible, "넓어졌다는 알림이 그 호출 안에서 뜨지 않았다");
            Assert.AreEqual(RanchExpandedText, Notice.Text);
            StringAssert.EndsWith("\"_level\":1}", ReadSaved(RanchSectionId));
            StringAssert.Contains("\"_coins\":500", ReadSaved(EconomySectionId));
            Assert.AreEqual(SecondPrice, Ranch.NextExpansionPrice);

            // 산 직후에 꺼졌다 켜진 것과 같다 (그 뒤의 저장이 없다): 재화와 단계가 함께 남는다.
            yield return Relaunch(SceneNames.Game);
            BindExpansion();
            Assert.AreEqual(SpareCoins, Economy.Coins, "다시 켜니 재화가 돌아왔다");
            Assert.AreEqual(FirstLevel, Ranch.Level, "다시 켜니 축사가 줄었다");
            AssertAnimalsShown(FirstLevelAnimalCount);
        }

        [UnityTest]
        public IEnumerator BuyExpansion_TwiceInARow_BothReachTheFile()
        {
            yield return LoadBarn(BaseLevel, FirstPrice + SecondPrice + SpareCoins);

            Assert.IsTrue(Ranch.BuyExpansion());
            Assert.IsTrue(Ranch.BuyExpansion());

            Assert.AreEqual(MaxLevel, Ranch.Level);
            Assert.AreEqual(SpareCoins, Economy.Coins);
            Assert.AreEqual(0, Ranch.NextExpansionPrice, "끝 단계에는 다음 값이 없다");
            AssertAnimalsShown(AllAnimalCount);
            StringAssert.EndsWith("\"_level\":2}", ReadSaved(RanchSectionId));
            StringAssert.Contains("\"_coins\":500", ReadSaved(EconomySectionId));
        }

        [UnityTest]
        public IEnumerator BuyExpansion_OneCoinShort_ChangesNothing()
        {
            yield return LoadBarn(BaseLevel, FirstPrice - 1);

            Assert.IsFalse(Ranch.BuyExpansion(), "한 닢 모자란데 샀다");

            AssertNothingBought(FirstPrice - 1, BaseLevel, BaseAnimalCount);
            Assert.IsFalse(Notice.IsVisible && Notice.Text == RanchExpandedText, "사지 못했는데 넓어졌다는 알림이 떴다");
            StringAssert.Contains("\"_coins\":2999", ReadSaved(EconomySectionId));
            StringAssert.EndsWith("\"_level\":0}", ReadSaved(RanchSectionId));
        }

        [UnityTest]
        public IEnumerator BuyExpansion_AtMaxLevel_KeepsTheCoins()
        {
            yield return LoadBarn(MaxLevel, SecondPrice);

            Assert.IsFalse(Ranch.BuyExpansion(), "끝 단계에서 샀다");

            AssertNothingBought(SecondPrice, MaxLevel, AllAnimalCount);
            Assert.IsFalse(Notice.IsVisible && Notice.Text == RanchExpandedText, "사지 못했는데 넓어졌다는 알림이 떴다");
        }

        [UnityTest]
        public IEnumerator BuyExpansion_BarnNotRestored_ChangesNothing()
        {
            // 의뢰를 끝내지 않은 저장: 축사는 닫혀 있다. 재화가 넉넉해도 넓히지 않는다.
            yield return LoadWild(
                true, FarmRegionId, _farmRoad, StartDay, SeededMinute, null,
                EconomySectionId, PlayModeTestHelpers.EconomyJson(FirstPrice));
            BindExpansion();
            Assert.IsFalse(Ranch.IsOpen, "전제: 축사가 닫혀 있다");

            Assert.IsFalse(Ranch.BuyExpansion(), "닫힌 축사를 넓혔다");
            Assert.AreEqual(FirstPrice, Economy.Coins, "닫힌 축사에 재화를 썼다");
            Assert.AreEqual(BaseLevel, Ranch.Level);

            // 요청이 와도 창을 띄우지 않고 흐름을 바로 놓는다.
            Services.Get<EventBus>().Publish(new ExpansionRequested(ExpansionKind.Ranch));
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "닫힌 축사의 넓히기 요청이 흐름을 놓음");
            Assert.IsFalse(_confirm.IsOpen, "닫힌 축사에서 넓히기 확인 창이 떴다");
            Assert.IsTrue(Player.enabled);
        }

        // ---- 저장을 읽기 ----

        [UnityTest]
        public IEnumerator Load_RecordOfAnAnimalNotYetThere_RaisesTheLevelAndKeepsIt()
        {
            // 단계는 0 으로 적혔는데 1 단계에 오는 닭에게 어제의 돌봄이 있다 (손댄 저장이나 뒤에 옮긴 표).
            string ranch = PlayModeTestHelpers.RanchLevelJson(
                BaseLevel,
                PlayModeTestHelpers.RanchAnimalJson(0, 0, 0),
                PlayModeTestHelpers.RanchAnimalJson(0, 0, 0),
                PlayModeTestHelpers.RanchAnimalJson(0, 0, 0),
                PlayModeTestHelpers.RanchAnimalJson(FirstDay, 0, 0));

            // 기록을 버리지 않고 그 동물까지 넓힌 것으로 읽는다. 경고 한 줄을 남긴다.
            LogAssert.Expect(LogType.Warning, new Regex("\\[Ranch\\] LevelAdjusted"));
            yield return LoadBarnWith(ranch, 0);

            Assert.AreEqual(FirstLevel, Ranch.Level);
            AssertAnimalsShown(FirstLevelAnimalCount);
            Assert.IsTrue(Ranch.HasProduct(FirstNewAnimal), "저장된 단계보다 뒤에 오는 동물의 돌봄을 버렸다");
        }

        [UnityTest]
        public IEnumerator Load_LevelAboveMax_ClampsToMax()
        {
            LogAssert.Expect(LogType.Warning, new Regex("\\[Ranch\\] LevelAdjusted"));
            yield return LoadBarnWith(PlayModeTestHelpers.RanchLevelJson(LevelAboveMax), 0);

            Assert.AreEqual(MaxLevel, Ranch.Level);
            AssertAnimalsShown(AllAnimalCount);
            Assert.IsFalse(_sign.gameObject.activeInHierarchy, "끝 단계인데 표지판이 서 있다");

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            StringAssert.EndsWith("\"_level\":2}", ReadSaved(RanchSectionId), "자른 단계가 저장되지 않았다");
        }

        [UnityTest]
        public IEnumerator Load_NegativeLevel_StartsEmptyAndPreservesTheFile()
        {
            string ranch = PlayModeTestHelpers.RanchLevelJson(-1, PlayModeTestHelpers.RanchAnimalJson(FirstDay, 0, 0));

            // 목장의 주인이 읽다가 던지고 SaveSystem 이 기록한다. 로그는 씬을 불러오는 중에 난다.
            LogAssert.Expect(LogType.Exception, new Regex("InvalidDataException"));
            yield return LoadBarnWith(ranch, FirstPrice);

            // 목장 섹션만 기본 상태가 된다 (0 단계, 빈 장부). 의뢰와 재화는 그대로다.
            Assert.IsTrue(Ranch.IsOpen);
            Assert.AreEqual(BaseLevel, Ranch.Level);
            Assert.IsFalse(Ranch.HasProduct(0), "던진 복원의 기록이 장부에 남았다");
            Assert.AreEqual(FirstPrice, Economy.Coins);
            AssertAnimalsShown(BaseAnimalCount);

            // 심은 파일은 아직 그대로다. 덮어쓰기 전에 원본이 보존된다.
            string path = PlayModeTestHelpers.SaveFilePath(SaveDirectory);
            string original = File.ReadAllText(path);
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            string aside = path + CorruptSuffix + Now.ToString(CultureInfo.InvariantCulture);
            Assert.IsTrue(File.Exists(aside), "원본이 남아 있지 않다: " + aside);
            Assert.AreEqual(original, File.ReadAllText(aside));
        }

        [UnityTest]
        public IEnumerator Load_OneBrokenRecordInExpandedBarn_KeepsTheLevelAndTheOtherAnimals()
        {
            // 재화를 치르고 끝까지 넓힌 축사의 저장인데 둘째 닭의 날짜 하나가 음수다 (손상된 파일).
            // M11 R2: 던지면 섹션이 통째로 버려져 단계가 0 이 되고 첫 저장이 그것을 덮어쓴다. 단계와 다른 동물의 기록은 살린다.
            string ranch = PlayModeTestHelpers.RanchLevelJson(
                MaxLevel,
                PlayModeTestHelpers.RanchAnimalJson(FirstDay, 0, 0),
                PlayModeTestHelpers.RanchAnimalJson(FirstDay, -1, 0),
                PlayModeTestHelpers.RanchAnimalJson(0, 0, 0),
                PlayModeTestHelpers.RanchAnimalJson(FirstDay, 0, 0));

            // 그 동물만 빈 기록으로 두고 경고 한 줄을 남긴다. 오류는 없다 (나면 테스트 러너가 실패로 만든다).
            LogAssert.Expect(LogType.Warning, new Regex("\\[Ranch\\] RestoreAdjusted"));
            yield return LoadBarnWith(ranch, 0);

            Assert.AreEqual(MaxLevel, Ranch.Level, "기록 하나 때문에 넓힌 단계를 잃었다");
            AssertAnimalsShown(AllAnimalCount);
            Assert.IsTrue(Ranch.HasProduct(0), "잘못된 기록 앞의 정상 기록");
            Assert.IsFalse(Ranch.HasProduct(1), "잘못된 기록이 들어왔다");
            Assert.IsTrue(Ranch.HasProduct(FirstNewAnimal), "잘못된 기록 뒤의 정상 기록");
            Assert.IsFalse(_sign.gameObject.activeInHierarchy, "끝 단계인데 표지판이 서 있다");

            // 첫 저장이 단계를 그대로 적는다 (0 으로 덮어쓰지 않는다).
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            StringAssert.EndsWith("\"_level\":2}", ReadSaved(RanchSectionId), "넓힌 단계가 저장되지 않았다");
        }

        // ---- 도우미 ----

        // 축사의 단계와 재화를 심고, 되살린 목장의 표지판 왼쪽에서 [정지] 로 켠다 (날 2, 봄). 가방은 진짜 시작 가방이다.
        private IEnumerator LoadBarn(int level, int coins)
        {
            return LoadBarnWith(PlayModeTestHelpers.RanchLevelJson(level), coins);
        }

        private IEnumerator LoadBarnWith(string ranchJson, int coins)
        {
            yield return LoadWild(
                true, PlayModeTestHelpers.RanchRegionId, _leftOfSign, StartDay, SeededMinute, null,
                QuestSectionId, PlayModeTestHelpers.CompletedQuestJson(FirstDay),
                RanchSectionId, ranchJson,
                EconomySectionId, PlayModeTestHelpers.EconomyJson(coins));
            BindExpansion();
        }

        // Mochi 가 동물 돌보기를 맡은 저장을 심고 집의 게시판 앞에서 [정지] 로 켠다 (날 3). 축사는 날 1 에 되살렸고 아무도 돌본 적이 없다.
        private IEnumerator LoadWorkAtLevel(int level)
        {
            string work = PlayModeTestHelpers.WorkJson(
                new[] { PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.RanchJobId, MochiId, 0, 0) });
            yield return LoadWork(
                true, PlayModeTestHelpers.HomeRegionId, _boardFront, ThirdDay, null,
                PlayModeTestHelpers.EconomyJson(CoinsForTwoWages), null, work,
                QuestSectionId, PlayModeTestHelpers.CompletedQuestJson(FirstDay),
                RanchSectionId, PlayModeTestHelpers.RanchLevelJson(level));
            BindExpansion();
        }

        // 씬을 불러올 때마다 다시 찾는다. 표지판은 꺼져 있을 수 있어 꺼진 것까지 찾는다.
        private void BindExpansion()
        {
            _confirm = PlayModeTestHelpers.FindPanel(HudCanvasName, ExpandConfirmName);
            _sign = Ranch.GetComponentInChildren<ExpansionSign>(true);
            Assert.IsNotNull(_sign, "게임 씬에 축사의 표지판이 없다");
        }

        // 표지판 왼쪽에 서서 오른쪽을 보고 동작 버튼을 누른다. 확인 창이 열릴 때까지 기다린다.
        private IEnumerator OpenConfirm()
        {
            StandFacing(_leftOfSign, Vector2Int.right);
            yield return null;
            Assert.AreSame(_sign, Player.PickOffer().Target, "전제: 표지판을 보고 있다");
            Assert.IsTrue(Act(), "표지판의 동작이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(() => _confirm.IsOpen, "넓히기 확인 창이 열림");
        }

        private string ReadSaved(string sectionId)
        {
            return PlayModeTestHelpers.ReadSection(SaveDirectory, sectionId);
        }

        private void AssertNothingBought(int coins, int level, int animalCount)
        {
            Assert.AreEqual(coins, Economy.Coins, "사지 않았는데 재화가 바뀌었다");
            Assert.AreEqual(level, Ranch.Level, "사지 않았는데 축사가 넓어졌다");
            AssertAnimalsShown(animalCount);
        }

        // 지금 지역(목장)에 앞의 count 마리만 있는지: 있는 동물은 제 칸에 제 그림으로 켜져 있고 그 칸의 대상이고,
        // 아직 오지 않은 동물과 그 산출물은 꺼져 있고 그 칸에는 대상이 없다. 주인이 세는 수도 count 다.
        private void AssertAnimalsShown(int count)
        {
            Region region = World.CurrentRegion;
            Assert.AreEqual(PlayModeTestHelpers.RanchRegionId, region.Id, "동물은 목장에서 본다");
            Assert.AreEqual(count, Ranch.AnimalCount, "있는 동물의 수");
            for (int i = 0; i < AllAnimalCount; i++)
            {
                Animal animal = AnimalObject(i);
                if (i >= count)
                {
                    Assert.IsFalse(animal.gameObject.activeInHierarchy, "아직 오지 않은 동물이 켜져 있다: " + i);
                    Assert.IsFalse(ProductObject(i).gameObject.activeInHierarchy, "아직 오지 않은 동물의 산출물이 켜져 있다: " + i);
                    Assert.IsFalse(region.TryGetInteractableAt(_animalCells[i], out _), "아직 오지 않은 동물의 칸에 대상이 있다: " + i);
                    Assert.IsFalse(region.TryGetInteractableAt(_productCells[i], out _), "아직 오지 않은 동물의 산출물의 칸에 대상이 있다: " + i);
                    continue;
                }

                Assert.IsTrue(animal.gameObject.activeInHierarchy, "있는 동물이 꺼져 있다: " + i);
                Vector3 expected = region.CellToWorld(_animalCells[i]);
                Assert.AreEqual(expected.x, animal.transform.position.x, PositionTolerance, "동물의 자리 (x): " + i);
                Assert.AreEqual(expected.y, animal.transform.position.y, PositionTolerance, "동물의 자리 (y): " + i);
                Transform sprite = animal.transform.Find(AnimalSpriteChildName);
                Assert.IsNotNull(sprite, "동물 아래에 그림이 없다: " + i);
                Assert.AreEqual(_spriteNames[i], sprite.GetComponent<SpriteRenderer>().sprite.name, "동물의 그림: " + i);
                Assert.IsTrue(region.TryGetInteractableAt(_animalCells[i], out Interactable found), "동물의 칸에 대상이 없다: " + i);
                Assert.AreSame(animal, found, "동물의 칸의 대상이 그 동물이 아니다: " + i);
            }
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
