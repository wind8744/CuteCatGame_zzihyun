using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;
using TMPro;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 출하(가방의 수확물 -> 상자)와 하루 끝의 판매(상자 -> 재화, 정산 줄), 재화 표시를 Game 씬에서 확인한다.
    /// 재화, 상자, 가방, 밭의 처음 상태는 저장을 심어 만든다. 걸어가서 하는 출하 둘만 [8배속] 이고 나머지는 [정지] 다:
    /// [정지] 에서는 고양이가 상자에 도착하지 못하므로 출하를 버스의 요청으로 낸다.
    /// </summary>
    public sealed class ShippingTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string HomeRegionId = "Home";
        private const string EconomySectionId = "economy";

        private const string HoeItemId = "Hoe";
        private const string WateringCanItemId = "WateringCan";
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CarrotSeedsItemId = "CarrotSeeds";
        private const string PumpkinSeedsItemId = "PumpkinSeeds";
        private const string CatnipItemId = "Catnip";
        private const string CarrotItemId = "Carrot";
        private const string PumpkinItemId = "Pumpkin";
        private const string NoItemId = "";

        private const string CatnipCropId = "Catnip";
        private const string CarrotCropId = "Carrot";

        // 안내의 글자.
        private const string NothingToShipText = "Nothing to ship";
        private const string ShippedFiveText = "Shipped 5";
        private const string ShippedOneText = "Shipped 1";

        // 정산의 줄. 라벨과, 화면 본문에 찍히는 글자.
        private const string HarvestedLabel = "Harvested";
        private const string GrewLabel = "Crops grew";
        private const string ShippedLabel = "Shipped";
        private const string EarnedLabel = "Earned";
        private const string ShippedTwoLine = "Shipped: 2";
        private const string EarnedFiftyLine = "Earned: 50";

        // 새 게임의 "economy" 섹션. 저장 형식의 골든 문자열이다.
        private const string NewGameEconomyJson = "{\"_coins\":0,\"_bin\":[]}";

        // UI_Hud/Coins 아래의 이름과, 동전 그림의 스프라이트 이름.
        private const string IconName = "Icon";
        private const string LabelName = "Label";
        private const string CoinSpriteName = "SPR_Icon_Coin";

        // 새 게임의 가방: 칸 0 호미, 1 물뿌리개, 2~4 씨앗, 5~7 빈 칸. 도구는 하나씩, 씨앗은 여섯 개씩이다.
        private const int HoeSlot = 0;
        private const int WateringCanSlot = 1;
        private const int CatnipSeedsSlot = 2;
        private const int CarrotSeedsSlot = 3;
        private const int PumpkinSeedsSlot = 4;
        private const int FirstExtraSlot = 5;
        private const int SecondExtraSlot = 6;
        private const int StarterToolCount = 1;
        private const int StarterSeedCount = 6;
        private const int EmptyCount = 0;

        // 가방에 심어 두는 수확물의 수.
        private const int BagCatnipCount = 3;
        private const int BagPumpkinCount = 2;
        private const int BagProduceTotal = 5;
        private const int BagCarrotCount = 2;

        // 수확 한 번에 가방에 들어오는 수와, 그것까지 상자에 넣은 뒤의 Catnip 의 수.
        private const int HarvestedCount = 1;
        private const int MergedCatnipCount = 4;

        // 7번: 재화 5 에서 상자의 Catnip 3 (25 씩) 과 Pumpkin 1 (130) 이 팔린다. 넷이 팔려 205 를 벌고 210 이 된다.
        private const int SaleStartCoins = 5;
        private const int SaleCatnipCount = 3;
        private const int SalePumpkinCount = 1;
        private const int SaleEndCoins = 210;
        private const string SaleStartCoinsText = "5";
        private const string SaleItemCountText = "4";
        private const string SaleEarnedText = "205";
        private const string SaleEndCoinsText = "210";

        // 9~11번: 수확 1, 자란 작물 1, 상자의 Carrot 2 (60 씩) 가 팔려 120.
        private const int FarmWorkCarrotCount = 2;
        private const string OneText = "1";
        private const string TwoText = "2";
        private const string FarmWorkEarnedText = "120";
        private const int FarmWorkLineCount = 4;

        // 12번: 상한에서 9 모자란 재화에서 Pumpkin 1 (130) 이 팔린다. 실제로 는 것은 9 다.
        private const int NearCapCoins = 999990;
        private const string CappedEarnedText = "9";

        // 재화가 이미 상한일 때: 상자의 Catnip 3 (SaleCatnipCount) 이 팔리지만 는 재화는 0 이다.
        private const string AtCapShippedText = "3";

        // 13·14번: 상자의 Catnip 2 (25 씩) 가 팔려 50.
        private const int PairCatnipCount = 2;
        private const int PairEarnedCoins = 50;
        private const string PairEarnedCoinsText = "50";

        // 15번: 저장된 재화.
        private const int SavedCoins = 1234;
        private const string SavedCoinsText = "1234";

        private const string ZeroCoinsText = "0";

        // Catnip 이 다 자라는 데 걸리는 물 준 날의 수.
        private const int CatnipDays = 2;

        // 저장의 물 표시.
        private const int Dry = 0;
        private const int Watered = 1;

        // 아침에 깨는 시각 (분). SO_DaySettings_Main 의 값과 같다.
        private const int WakeMinute = 360;

        // 닿았다고 보는 거리 (칸, 대각선 포함).
        private const int ReachCells = 1;

        // "일어나지 않는다"를 볼 때 기다리는 실제 시간 (초).
        private const float NothingHappensSeconds = 0.3f;

        // 칸의 중심에 섰다고 보는 오차 (유닛).
        private const float CenterTolerance = 0.01f;

        // 테스트가 쓰는 칸. Vector2Int 는 const 가 될 수 없고 테스트는 static 필드를 두지 않으므로 인스턴스의 readonly 필드로 둔다.
        // BIN: Farm 의 출하 상자. 막힌 칸이다.
        private readonly Vector2Int _bin = new Vector2Int(18, 3);

        // BH: 상자 바로 아래의 풀밭. FromHome 에서 상자를 탭하면 서는 칸이다.
        private readonly Vector2Int _besideBin = new Vector2Int(18, 2);

        // Farm 의 스폰 FromHome. 상자에 닿지 않는다.
        private readonly Vector2Int _homeDoorSpawn = new Vector2Int(16, 1);

        // S: Farm 의 흙. S2: 그 오른쪽의 흙.
        private readonly Vector2Int _soil = new Vector2Int(3, 7);
        private readonly Vector2Int _secondSoil = new Vector2Int(4, 7);

        // N: Farm 의 풀밭. 닿는 흙은 S 하나뿐이다.
        private readonly Vector2Int _besideSoil = new Vector2Int(2, 6);

        // A: Farm 의 풀밭. S 와 S2 에 모두 닿는다.
        private readonly Vector2Int _belowSoils = new Vector2Int(4, 6);

        // Home 의 침대 옆(스폰 BedSide).
        private readonly Vector2Int _bedSide = new Vector2Int(1, 4);

        // 테스트가 구독한 동안 받은 CoinsChanged 의 수.
        private int _coinsChangedCount;

        [UnityTest]
        public IEnumerator ShipRequested_ProduceInBag_MovesAllProduceToBin()
        {
            yield return LoadBesideBin(
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(CatnipItemId, BagCatnipCount),
                    PlayModeTestHelpers.SlotJson(PumpkinItemId, BagPumpkinCount)),
                null);
            AssertSlot(FirstExtraSlot, CatnipItemId, BagCatnipCount);
            AssertSlot(SecondExtraSlot, PumpkinItemId, BagPumpkinCount);
            Assert.IsTrue(Hotbar.HasIcon(FirstExtraSlot), "전제: 출하하기 전에는 수확물의 아이콘이 보인다");
            Assert.AreEqual(0, Economy.ShippedCount, "전제: 상자가 비어 있다");

            RequestShip();

            // 그 호출 안에서 끝난다. 프레임을 넘기지 않고 본다. 수확물은 전부 가방에서 빠져 상자에 든다.
            Assert.AreEqual(0, Bag.CountOf(CatnipItemId), "출하했는데 Catnip 이 가방에 남았다");
            Assert.AreEqual(0, Bag.CountOf(PumpkinItemId), "출하했는데 Pumpkin 이 가방에 남았다");
            AssertSlot(FirstExtraSlot, NoItemId, EmptyCount);
            AssertSlot(SecondExtraSlot, NoItemId, EmptyCount);
            Assert.AreEqual(BagCatnipCount, Economy.CountShipped(CatnipItemId), "상자의 Catnip");
            Assert.AreEqual(BagPumpkinCount, Economy.CountShipped(PumpkinItemId), "상자의 Pumpkin");
            Assert.AreEqual(BagProduceTotal, Economy.ShippedCount, "상자에 든 수의 합");

            // 씨앗과 도구는 옮기지 않는다.
            Assert.AreEqual(StarterSeedCount, Bag.CountOf(CatnipSeedsItemId), "씨앗이 함께 출하됐다");
            Assert.AreEqual(HoeItemId, Bag.GetItemId(HoeSlot), "호미가 칸에서 사라졌다");

            // 상자에 넣었을 뿐 아직 팔리지 않았다.
            Assert.AreEqual(0, Economy.Coins, "출하만 했는데 재화가 늘었다");
            Assert.IsTrue(Notice.IsVisible, "출하했는데 안내가 뜨지 않았다");
            Assert.AreEqual(ShippedFiveText, Notice.Text);
            Assert.IsFalse(Hotbar.HasIcon(FirstExtraSlot), "비워진 칸에 아이콘이 남았다");
        }

        [UnityTest]
        public IEnumerator ShipRequested_NoProduce_ShowsNothingToShip()
        {
            yield return LoadGameFrozen();
            Assert.IsFalse(Notice.IsVisible, "전제: 안내가 떠 있지 않다");

            RequestShip();

            Assert.AreEqual(0, Economy.ShippedCount, "옮길 것이 없는데 상자에 무언가 들었다");
            AssertStarterBag();
            Assert.IsTrue(Notice.IsVisible, "옮길 것이 없다는 안내가 뜨지 않았다");
            Assert.AreEqual(NothingToShipText, Notice.Text);
        }

        [UnityTest]
        public IEnumerator ShipRequested_SecondShipment_MergesIntoSameBin()
        {
            yield return LoadGameWithEconomy(
                true,
                FarmRegionId,
                _besideSoil,
                PlayModeTestHelpers.FarmJson(0, Plot(_soil, CatnipCropId, CatnipDays, Dry)),
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CatnipItemId, BagCatnipCount)),
                null);

            RequestShip();
            Assert.AreEqual(BagCatnipCount, Economy.CountShipped(CatnipItemId), "전제: 첫 출하로 Catnip 셋이 상자에 들었다");

            // 다 자란 칸을 수확해 Catnip 하나를 가방에 넣고 다시 출하한다.
            Assert.IsTrue(TapCell(_soil), "다 자란 칸의 탭이 거절됐다");
            Assert.AreEqual(HarvestedCount, Bag.CountOf(CatnipItemId), "전제: 수확물 하나가 가방에 들어왔다");
            RequestShip();

            // 같은 아이템은 같은 항목에 더해진다. 안내의 수는 상자의 합이 아니라 그 번에 옮긴 수다.
            Assert.AreEqual(MergedCatnipCount, Economy.CountShipped(CatnipItemId), "둘째 출하가 상자에 더해지지 않았다");
            Assert.AreEqual(ShippedOneText, Notice.Text);

            Assert.IsTrue(Saver.SaveNow(), "세이브 파일을 쓰지 못했다");

            // 디스크의 섹션에 항목이 하나다.
            Assert.AreEqual(
                PlayModeTestHelpers.EconomyJson(0, PlayModeTestHelpers.SlotJson(CatnipItemId, MergedCatnipCount)),
                ReadSection(EconomySectionId));
        }

        [UnityTest]
        public IEnumerator ShipRequested_SelectedProduceSlot_EmptiesSlotAndKeepsSelection()
        {
            yield return LoadBesideBin(
                PlayModeTestHelpers.InventoryJson(
                    FirstExtraSlot,
                    PlayModeTestHelpers.SlotJson(HoeItemId, StarterToolCount),
                    PlayModeTestHelpers.SlotJson(WateringCanItemId, StarterToolCount),
                    PlayModeTestHelpers.SlotJson(CatnipSeedsItemId, StarterSeedCount),
                    PlayModeTestHelpers.SlotJson(CarrotSeedsItemId, StarterSeedCount),
                    PlayModeTestHelpers.SlotJson(PumpkinSeedsItemId, StarterSeedCount),
                    PlayModeTestHelpers.SlotJson(CatnipItemId, BagCatnipCount)),
                null);
            Assert.AreEqual(FirstExtraSlot, Bag.SelectedIndex, "전제: 수확물이 든 칸을 골라 둔 채로 불러왔다");
            AssertSlot(FirstExtraSlot, CatnipItemId, BagCatnipCount);
            Assert.IsNotNull(Bag.SelectedItem, "전제: 고른 칸에 아이템이 있다");
            Assert.IsTrue(Hotbar.HasIcon(FirstExtraSlot), "전제: 고른 칸의 아이콘이 보인다");

            RequestShip();

            // 고른 칸이 비워져도 선택은 그 칸에 그대로다 (빈 칸을 고른 상태).
            Assert.AreEqual(NoItemId, Bag.GetItemId(FirstExtraSlot), "고른 칸의 수확물이 출하되지 않았다");
            Assert.AreEqual(FirstExtraSlot, Bag.SelectedIndex, "출하했더니 선택이 바뀌었다");
            Assert.IsNull(Bag.SelectedItem, "빈 칸을 골랐는데 고른 아이템이 있다");
            Assert.IsTrue(Hotbar.IsSelected(FirstExtraSlot), "핫바의 선택 표시가 사라졌다");
            Assert.IsFalse(Hotbar.HasIcon(FirstExtraSlot), "비워진 칸에 아이콘이 남았다");
        }

        [UnityTest]
        public IEnumerator Bin_Tapped_WalksNextToBinAndShips()
        {
            yield return LoadWalkingFromHomeDoor();
            ShippingBin bin = FindBin();

            Assert.IsTrue(Player.RequestMoveTo(bin.transform.position), "상자 옆까지 가는 길을 찾지 못했다");
            Assert.AreEqual(0, Economy.ShippedCount, "상자에 닿기 전에 출하됐다");

            // 걷기의 시작이나 끝이 아니라 결과(상자에 든 수)로 기다린다.
            yield return PlayModeTestHelpers.WaitUntil(
                () => Economy.ShippedCount == BagCarrotCount, "상자 옆까지 걸어가 Carrot 둘을 출하함");

            // 막힌 칸의 대상은 그 칸에서 가장 가깝고 고양이에게 더 가까운 걸을 수 있는 칸(BH)에서 실행된다.
            Assert.IsFalse(Mover.IsMoving, "출하한 뒤에도 계속 걷는다");
            Assert.AreEqual(_besideBin, PlayerCell, "상자 바로 아래 칸(BH)에 서야 한다");
            AssertCatAtCenterOf(_besideBin);
        }

        [UnityTest]
        public IEnumerator Bin_TappedThenMovedElsewhere_DoesNotShip()
        {
            yield return LoadWalkingFromHomeDoor();
            ShippingBin bin = FindBin();

            Assert.IsTrue(Player.RequestMoveTo(bin.transform.position), "상자 옆까지 가는 길을 찾지 못했다");

            // 둘째 목적지는 상자에 닿는 칸이다. 기다리던 상자가 지워지지 않으면 도착하자마자 출하돼 이 테스트가 실패한다.
            // (상자에 닿지 않는 칸으로 가면 도착 때의 거리 검사가 대신 막아, 지우는 줄이 빠져도 통과한다.)
            Assert.IsTrue(InReach(_besideBin, _bin), "전제: 둘째 목적지(BH)가 상자에 닿는다");

            // 같은 프레임의 받아들여진 이동 요청이 걷던 길과 기다리던 상호작용을 대체한다.
            Assert.IsTrue(
                Player.RequestMoveTo(World.CurrentRegion.CellToWorld(_besideBin)), "걸을 수 있는 칸인데 요청이 거절됐다");

            yield return PlayModeTestHelpers.WaitUntil(
                () => !Mover.IsMoving && PlayerCell == _besideBin, "상자 아래 칸(BH)에 도착해 멈춤");
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.AreEqual(0, Economy.ShippedCount, "걷기만 골랐는데 기다리던 출하가 실행됐다");
            Assert.AreEqual(BagCarrotCount, Bag.CountOf(CarrotItemId), "걷기만 골랐는데 가방의 수확물이 줄었다");
        }

        [UnityTest]
        public IEnumerator DayEnded_BinHasProduce_SellsAllAndAddsShippedThenEarned()
        {
            yield return LoadBesideBin(
                null,
                PlayModeTestHelpers.EconomyJson(
                    SaleStartCoins,
                    PlayModeTestHelpers.SlotJson(CatnipItemId, SaleCatnipCount),
                    PlayModeTestHelpers.SlotJson(PumpkinItemId, SalePumpkinCount)));
            Assert.AreEqual(SaleStartCoinsText, CoinsDisplay.Text, "불러온 재화가 HUD 에 보이지 않는다");

            DaySummary summary = PublishDayEnded();

            // 상자가 전부 팔려 비고, 그 값이 재화에 더해진다. 줄은 출하한 수 다음에 번 재화다.
            Assert.AreEqual(SaleEndCoins, Economy.Coins, "판 값이 재화에 더해지지 않았다");
            Assert.AreEqual(0, Economy.ShippedCount, "팔았는데 상자가 비지 않았다");
            Assert.AreEqual(2, summary.Lines.Count, "정산 줄은 출하와 수입 둘이어야 한다");
            AssertLine(summary, 0, ShippedLabel, SaleItemCountText);
            AssertLine(summary, 1, EarnedLabel, SaleEarnedText);
            Assert.AreEqual(SaleEndCoinsText, CoinsDisplay.Text, "늘어난 재화가 HUD 에 보이지 않는다");
        }

        [UnityTest]
        public IEnumerator DayEnded_EmptyBin_AddsNoLinesAndKeepsCoins()
        {
            yield return LoadBesideBin(null, PlayModeTestHelpers.EconomyJson(SaleStartCoins));
            Assert.AreEqual(SaleStartCoins, Economy.Coins, "전제: 저장된 재화로 시작한다");
            Assert.AreEqual(0, Economy.ShippedCount, "전제: 상자가 비어 있다");

            // 구독하는 동안 프레임을 넘기지 않으므로 finally 가 반드시 해제한다.
            EventBus bus = Services.Get<EventBus>();
            DaySummary summary;
            _coinsChangedCount = 0;
            bus.Subscribe<CoinsChanged>(OnCoinsChanged);
            try
            {
                summary = PublishDayEnded();
            }
            finally
            {
                // 버스는 테스트 사이에 살아남는다. 구독을 남기지 않는다.
                bus.Unsubscribe<CoinsChanged>(OnCoinsChanged);
            }

            Assert.AreEqual(0, summary.Lines.Count, "팔 것이 없는데 정산 줄이 생겼다");
            Assert.AreEqual(SaleStartCoins, Economy.Coins, "팔 것이 없는데 재화가 바뀌었다");
            Assert.AreEqual(0, _coinsChangedCount, "재화가 그대로인데 CoinsChanged 가 나왔다");
        }

        [UnityTest]
        public IEnumerator DayEnded_FarmWorkAndBin_ListsHarvestedGrewShippedEarned()
        {
            yield return LoadHarvestedFarmWithFilledBin();

            DaySummary summary = PublishDayEnded();

            AssertFarmWorkLines(summary);
        }

        [UnityTest]
        public IEnumerator DayEnded_FarmResubscribedLast_KeepsLineOrder()
        {
            yield return LoadHarvestedFarmWithFilledBin();

            // 껐다 켜면 구독 목록의 끝으로 간다: 농사의 핸들러가 경제의 것보다 뒤에 불린다.
            Farm.enabled = false;
            Farm.enabled = true;

            DaySummary summary = PublishDayEnded();

            // 줄의 자리는 구독 순서가 아니라 순서 값이 정한다.
            AssertFarmWorkLines(summary);
        }

        [UnityTest]
        public IEnumerator DayEnded_EconomyResubscribedLast_KeepsLineOrder()
        {
            yield return LoadHarvestedFarmWithFilledBin();

            // 이번에는 경제의 핸들러가 농사의 것보다 뒤에 불린다. 앞 테스트와 이 테스트 가운데 하나는 씬의 원래 순서와 반대다.
            Economy.enabled = false;
            Economy.enabled = true;

            DaySummary summary = PublishDayEnded();

            AssertFarmWorkLines(summary);
        }

        [UnityTest]
        public IEnumerator DayEnded_CoinsNearCap_StopsAtMaxCoins()
        {
            yield return LoadBesideBin(
                null,
                PlayModeTestHelpers.EconomyJson(
                    NearCapCoins, PlayModeTestHelpers.SlotJson(PumpkinItemId, SalePumpkinCount)));
            Assert.AreEqual(NearCapCoins, Economy.Coins, "전제: 상한 바로 아래의 재화로 시작한다");

            DaySummary summary = PublishDayEnded();

            // 재화는 상한에서 멈추고, 수입 줄에는 값의 합이 아니라 실제로 는 만큼만 적힌다.
            Assert.AreEqual(PlayModeTestHelpers.MaxCoins, Economy.Coins, "재화가 상한에서 멈추지 않았다");
            Assert.AreEqual(2, summary.Lines.Count, "정산 줄은 출하와 수입 둘이어야 한다");
            AssertLine(summary, 0, ShippedLabel, OneText);
            AssertLine(summary, 1, EarnedLabel, CappedEarnedText);
        }

        [UnityTest]
        public IEnumerator DayEnded_CoinsAlreadyAtCap_ListsShippedWithoutEarned()
        {
            yield return LoadBesideBin(
                null,
                PlayModeTestHelpers.EconomyJson(
                    PlayModeTestHelpers.MaxCoins, PlayModeTestHelpers.SlotJson(CatnipItemId, SaleCatnipCount)));
            Assert.AreEqual(PlayModeTestHelpers.MaxCoins, Economy.Coins, "전제: 재화가 이미 상한이다");
            Assert.AreEqual(SaleCatnipCount, Economy.ShippedCount, "전제: 상자에 Catnip 셋이 들어 있다");

            // 구독하는 동안 프레임을 넘기지 않으므로 finally 가 반드시 해제한다.
            EventBus bus = Services.Get<EventBus>();
            DaySummary summary;
            _coinsChangedCount = 0;
            bus.Subscribe<CoinsChanged>(OnCoinsChanged);
            try
            {
                summary = PublishDayEnded();
            }
            finally
            {
                // 버스는 테스트 사이에 살아남는다. 구독을 남기지 않는다.
                bus.Unsubscribe<CoinsChanged>(OnCoinsChanged);
            }

            // 상자는 팔려 비지만 재화는 하나도 늘지 않는다. 출하 줄만 나오고 수입 줄은 없다.
            Assert.AreEqual(1, summary.Lines.Count, "는 재화가 없으면 정산 줄은 출하 하나여야 한다");
            AssertLine(summary, 0, ShippedLabel, AtCapShippedText);
            Assert.AreEqual(PlayModeTestHelpers.MaxCoins, Economy.Coins, "재화가 상한에서 벗어났다");
            Assert.AreEqual(0, Economy.ShippedCount, "팔았는데 상자가 비지 않았다");
            Assert.AreEqual(0, _coinsChangedCount, "재화가 그대로인데 CoinsChanged 가 나왔다");
        }

        [UnityTest]
        public IEnumerator DayEnded_TwiceInARow_SellsOnlyOnce()
        {
            yield return LoadBesideBin(
                null, PlayModeTestHelpers.EconomyJson(0, PlayModeTestHelpers.SlotJson(CatnipItemId, PairCatnipCount)));

            DaySummary first = PublishDayEnded();
            Assert.AreEqual(2, first.Lines.Count, "전제: 첫 번째 하루의 끝에 상자가 팔렸다");

            DaySummary second = PublishDayEnded();

            // 상자는 첫 번째에 비워졌다. 둘째에는 팔 것이 없다.
            Assert.AreEqual(PairEarnedCoins, Economy.Coins, "같은 상자가 두 번 팔렸다");
            Assert.AreEqual(0, second.Lines.Count, "빈 상자인데 둘째 정산에 줄이 생겼다");
        }

        [UnityTest]
        public IEnumerator Sleep_InBedWithFilledBin_SavesSaleBeforeSummary()
        {
            yield return LoadGameWithEconomy(
                true,
                HomeRegionId,
                _bedSide,
                PlayModeTestHelpers.FarmJson(0),
                null,
                PlayModeTestHelpers.EconomyJson(0, PlayModeTestHelpers.SlotJson(CatnipItemId, PairCatnipCount)));
            Assert.AreEqual(PairCatnipCount, Economy.ShippedCount, "전제: 상자에 Catnip 둘이 들어 있다");
            Assert.AreEqual(ZeroCoinsText, CoinsDisplay.Text, "전제: 재화 0 으로 시작한다");

            RequestSleep(false);
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠자기 확인 패널이 뜸");

            PlayModeTestHelpers.Click(SleepConfirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 패널이 뜸");

            // 정산이 열린 것을 처음 본 프레임이다. 판매와 정산 줄이 하루를 넘기는 그 저장에 실려 이미 디스크에 있어야 한다.
            string body = SummaryPanel.BodyText;
            int shippedAt = body.IndexOf(ShippedTwoLine, StringComparison.Ordinal);
            int earnedAt = body.IndexOf(EarnedFiftyLine, StringComparison.Ordinal);
            Assert.GreaterOrEqual(shippedAt, 0, "정산 본문에 출하 줄이 없다: " + body);
            Assert.Greater(earnedAt, shippedAt, "정산 본문에 수입 줄이 없거나 출하 줄보다 앞에 있다: " + body);
            Assert.AreEqual(PlayModeTestHelpers.EconomyJson(PairEarnedCoins), ReadSection(EconomySectionId));

            yield return DismissSummary();

            AssertClock(SeededDay + 1, WakeMinute);
            Assert.AreEqual(PairEarnedCoinsText, CoinsDisplay.Text, "번 재화가 HUD 에 보이지 않는다");
        }

        [UnityTest]
        public IEnumerator Start_SavedCoins_ShowsCoinsInHud()
        {
            yield return LoadBesideBin(null, PlayModeTestHelpers.EconomyJson(SavedCoins));

            Assert.AreEqual(SavedCoins, Economy.Coins, "저장된 재화가 복원되지 않았다");
            Assert.AreEqual(SavedCoinsText, CoinsDisplay.Text, "HUD 가 스스로 말하는 글자");

            // 계층에서 직접 읽는다. 글자는 Coins/Label 에, 동전 그림은 Coins/Icon 에 있어야 한다.
            Transform label = FindCoinsPart(LabelName);
            Assert.IsTrue(label.TryGetComponent(out TMP_Text text), CoinsName + "/" + LabelName + " 에 글자가 없다");
            Assert.AreEqual(SavedCoinsText, text.text, CoinsName + "/" + LabelName + " 의 글자");

            Transform icon = FindCoinsPart(IconName);
            Assert.IsTrue(icon.TryGetComponent(out Image image), CoinsName + "/" + IconName + " 에 Image 가 없다");
            Assert.IsTrue(image.sprite != null, CoinsName + "/" + IconName + " 에 그림이 없다");
            Assert.AreEqual(CoinSpriteName, image.sprite.name, CoinsName + "/" + IconName + " 의 그림");
        }

        [UnityTest]
        public IEnumerator Start_NewGame_HasZeroCoinsAndEmptyBin()
        {
            yield return LoadGameFrozen();

            Assert.AreEqual(0, Economy.Coins, "새 게임의 재화");
            Assert.AreEqual(0, Economy.ShippedCount, "새 게임의 상자");
            Assert.AreEqual(ZeroCoinsText, CoinsDisplay.Text, "새 게임의 HUD");

            Assert.IsTrue(Saver.SaveNow(), "세이브 파일을 쓰지 못했다");

            Assert.AreEqual(NewGameEconomyJson, ReadSection(EconomySectionId));
        }

        // [정지] 로 Farm 을 불러온다: 고양이는 상자 아래 칸(BH), 밭은 비어 있다.
        // inventoryJson 이 null 이면 시작 물품이고 economyJson 이 null 이면 그 섹션을 쓰지 않는다 (재화 0, 빈 상자).
        private IEnumerator LoadBesideBin(string inventoryJson, string economyJson)
        {
            return LoadGameWithEconomy(
                true, FarmRegionId, _besideBin, PlayModeTestHelpers.FarmJson(0), inventoryJson, economyJson);
        }

        // [8배속] 으로 Farm 을 불러온다: 고양이는 상자에 닿지 않는 스폰(FromHome), 가방은 시작 물품과 Carrot 둘이다.
        private IEnumerator LoadWalkingFromHomeDoor()
        {
            yield return LoadGameWithEconomy(
                false,
                FarmRegionId,
                _homeDoorSpawn,
                PlayModeTestHelpers.FarmJson(0),
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CarrotItemId, BagCarrotCount)),
                null);
            Time.timeScale = FastTimeScale;
            Assert.AreEqual(_homeDoorSpawn, PlayerCell, "전제: 고양이가 FromHome 에 있다");
            Assert.IsFalse(InReach(_homeDoorSpawn, _bin), "전제: 출발 칸은 상자에 닿지 않는다");
            Assert.AreEqual(BagCarrotCount, Bag.CountOf(CarrotItemId), "전제: 가방에 Carrot 둘이 있다");
        }

        // [정지] 로 Farm 을 불러온다: 고양이는 두 흙에 닿는 풀밭(A), S 에 다 자란 Catnip, S2 에 물 준 Carrot, 상자에 Carrot 둘.
        // 그리고 S 를 수확한다. 하루가 끝나면 수확 1, 자란 작물 1, 출하 2, 수입 120 이 정산에 실린다.
        private IEnumerator LoadHarvestedFarmWithFilledBin()
        {
            yield return LoadGameWithEconomy(
                true,
                FarmRegionId,
                _belowSoils,
                PlayModeTestHelpers.FarmJson(
                    0, Plot(_soil, CatnipCropId, CatnipDays, Dry), Plot(_secondSoil, CarrotCropId, 0, Watered)),
                null,
                PlayModeTestHelpers.EconomyJson(0, PlayModeTestHelpers.SlotJson(CarrotItemId, FarmWorkCarrotCount)));

            Assert.IsTrue(TapCell(_soil), "다 자란 칸의 탭이 거절됐다");
            Assert.AreEqual(HarvestedCount, Farm.HarvestedToday, "전제: 오늘 하나를 수확했다");
            Assert.AreEqual(FarmWorkCarrotCount, Economy.ShippedCount, "전제: 상자에 Carrot 둘이 들어 있다");
        }

        // 하루의 끝을 알리는 이벤트만 버스에 낸다. 하루는 넘어가지 않고 저장도 없다. 구독자가 줄을 더한 정산을 돌려준다.
        private static DaySummary PublishDayEnded()
        {
            var summary = new DaySummary(SeededDay, SeededMinute, false);
            Services.Get<EventBus>().Publish(new DayEnded(summary));
            return summary;
        }

        private void OnCoinsChanged(CoinsChanged message)
        {
            _coinsChangedCount++;
        }

        // 디스크의 세이브에서 섹션의 JSON 을 꺼낸다. 메모리의 SaveSystem 이 아니라 파일을 읽는다.
        private string ReadSection(string sectionId)
        {
            return PlayModeTestHelpers.ReadSection(SaveDirectory, sectionId);
        }

        // 지금 지역(Farm)의 출하 상자. 상자의 칸이 BIN 이고 걸을 수 없는 칸인지도 본다.
        private ShippingBin FindBin()
        {
            Region region = World.CurrentRegion;
            ShippingBin bin = region.GetComponentInChildren<ShippingBin>();
            Assert.IsTrue(bin != null, "Farm 에 출하 상자가 없다");
            Assert.AreEqual(_bin, region.WorldToCell(bin.transform.position), "출하 상자의 칸");
            Assert.IsFalse(region.WalkGrid.IsWalkable(_bin), "출하 상자의 칸은 걸을 수 없어야 한다");
            return bin;
        }

        // UI_Hud/Coins 아래의 자식을 이름으로 찾는다. CoinsHud 가 쥔 참조를 거치지 않는다.
        private static Transform FindCoinsPart(string childName)
        {
            GameObject canvas = GameObject.Find(HudCanvasName);
            Assert.IsTrue(canvas != null, "게임 씬에 캔버스가 없다: " + HudCanvasName);
            string path = CoinsName + "/" + childName;
            Transform part = canvas.transform.Find(path);
            Assert.IsTrue(part != null, HudCanvasName + " 아래에 없다: " + path);
            return part;
        }

        private static string Plot(Vector2Int cell, string cropId, int growthDays, int watered)
        {
            return PlayModeTestHelpers.PlotJson(FarmRegionId, cell.x, cell.y, cropId, growthDays, watered);
        }

        private static bool InReach(Vector2Int from, Vector2Int to)
        {
            return Mathf.Max(Mathf.Abs(from.x - to.x), Mathf.Abs(from.y - to.y)) <= ReachCells;
        }

        private void AssertSlot(int index, string itemId, int count)
        {
            string slot = "가방의 칸 " + index.ToString(CultureInfo.InvariantCulture);
            Assert.AreEqual(itemId, Bag.GetItemId(index), slot + " 의 아이템");
            Assert.AreEqual(count, Bag.GetCount(index), slot + " 의 수량");
        }

        // 가방이 새 게임의 시작 물품 그대로다: 도구 둘, 씨앗 셋, 나머지는 빈 칸.
        private void AssertStarterBag()
        {
            AssertSlot(HoeSlot, HoeItemId, StarterToolCount);
            AssertSlot(WateringCanSlot, WateringCanItemId, StarterToolCount);
            AssertSlot(CatnipSeedsSlot, CatnipSeedsItemId, StarterSeedCount);
            AssertSlot(CarrotSeedsSlot, CarrotSeedsItemId, StarterSeedCount);
            AssertSlot(PumpkinSeedsSlot, PumpkinSeedsItemId, StarterSeedCount);
            for (int i = FirstExtraSlot; i < Bag.SlotCount; i++)
            {
                AssertSlot(i, NoItemId, EmptyCount);
            }
        }

        private static void AssertLine(DaySummary summary, int index, string label, string value)
        {
            Assert.Greater(summary.Lines.Count, index, "정산 줄이 모자라다");
            Assert.AreEqual(label, summary.Lines[index].Label, "정산 줄의 라벨");
            Assert.AreEqual(value, summary.Lines[index].Value, "정산 줄의 값");
        }

        // 수확 1, 자란 작물 1, 출하 2, 수입 120 의 네 줄이 이 순서로 있다.
        private static void AssertFarmWorkLines(DaySummary summary)
        {
            Assert.AreEqual(FarmWorkLineCount, summary.Lines.Count, "정산 줄은 수확, 성장, 출하, 수입 넷이어야 한다");
            AssertLine(summary, 0, HarvestedLabel, OneText);
            AssertLine(summary, 1, GrewLabel, OneText);
            AssertLine(summary, 2, ShippedLabel, TwoText);
            AssertLine(summary, 3, EarnedLabel, FarmWorkEarnedText);
        }

        private void AssertCatAtCenterOf(Vector2Int cell)
        {
            Vector3 center = World.CurrentRegion.CellToWorld(cell);
            Vector3 position = Player.transform.position;
            Assert.AreEqual(center.x, position.x, CenterTolerance, "고양이의 x 가 칸의 중심이 아니다");
            Assert.AreEqual(center.y, position.y, CenterTolerance, "고양이의 y 가 칸의 중심이 아니다");
        }
    }
}
