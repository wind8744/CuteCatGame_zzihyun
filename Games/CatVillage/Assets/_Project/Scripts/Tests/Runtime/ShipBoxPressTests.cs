using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 출하 상자 앞에서 동작 버튼을 누른다 (M10f S1 나, 결정 195): 씨앗이나 가구는 무엇이 몇 개 팔리는지 보인 뒤 한 번 더 눌러야 간다.
    /// 물음은 다른 칸을 고르거나 상자 앞을 떠나거나 시간이 지나면 풀리고, 연타는 답이 되지 않는다. 가득 찬 가방으로 고른 것 없이 누르면 팔 것을 고르게 한다.
    /// 의뢰에 낼 것은 남기고 나머지만 간다 (결정 201). 의뢰의 것뿐이면 한 번 더 물은 뒤에만 가고, 의뢰를 모르는 동안과 게시판을 일찍 보기만 한 며칠에는 남기지 않는다 (들의 것은 안내가 모으라 하는 날부터, 작물은 그 이튿날부터 남긴다).
    /// 누름은 가상 손가락이다. 두 언어의 화면은 CATVILLAGE_CAPTURE_DIR 이 있을 때만 찍는다.
    /// </summary>
    public sealed class ShipBoxPressTests : SceneTestBase
    {
        private const string FarmRegionId = PlayModeTestHelpers.FarmRegionId;
        private const string CatnipSeeds = "CatnipSeeds";
        private const string CarrotSeeds = "CarrotSeeds";
        private const string CatnipItemId = "Catnip";
        private const string CloverItemId = "Clover";
        private const string MinnowItemId = "Minnow";

        // 의뢰가 받지 않는 수확물.
        private const string PumpkinItemId = "Pumpkin";
        private const string KoreanCode = "ko";
        private const string EnglishCode = "en";
        private const string CaptureFilePrefix = "m10f-fix1-box-";
        private const string PngExtension = ".png";
        private const string AskText = "Press again to sell 6";
        private const string PickText = "Pick what goes in the box";
        private const string NothingText = "Nothing to ship";
        private const int CatnipInBag = 12;
        private const int CatnipOverQuest = CatnipInBag - PlayModeTestHelpers.QuestCatnip;
        private const int SeedCount = 6;
        private const int ProduceCount = 3;
        private const int WildCount = 2;
        private const int MashPresses = 8;

        // 상자의 아래 칸에서 위를 본다. 옆으로 돌아선 칸은 상자의 일이 아니다.
        private readonly Vector2Int _boxFront = new Vector2Int(24, 3);

        private static ActionPadButton Button => Object.FindAnyObjectByType<ActionPadButton>();

        [UnityTest]
        public IEnumerator Press_HeldSeeds_ShowsWhatWillBeSoldThenSells()
        {
            yield return LoadAtBox(PlayModeTestHelpers.StarterBagJson());
            SelectItem(CatnipSeeds);
            yield return null;
            AssertButton(ActionDetail.None, null, "묻기 전부터 딱지가 붙었다");

            yield return TouchActionButton();
            Assert.AreEqual(SeedCount, Bag.CountOf(CatnipSeeds), "한 번 눌렀는데 씨앗이 팔렸다");
            Assert.AreEqual(AskText, Notice.Text);
            AssertButton(ActionDetail.Sell, CatnipSeeds, "무엇이 팔릴지 버튼에 보이지 않는다");

            yield return WaitForShipConfirmGap();
            Assert.IsTrue(Notice.IsVisible, "답을 기다리는 동안 물음이 내려갔다");
            yield return TouchActionButton();
            Assert.AreEqual(SeedCount, Economy.CountShipped(CatnipSeeds));
            Assert.AreEqual(SeedCount, Bag.CountOf(CarrotSeeds), "고르지 않은 씨앗까지 팔렸다");
            Assert.AreEqual("Shipped 6", Notice.Text);
            AssertButton(ActionDetail.None, null, "팔고도 딱지가 남았다");
        }

        [UnityTest]
        public IEnumerator Press_ProduceWhileHoldingSeeds_KeepsTheSeeds()
        {
            // 첫날의 일: 씨앗을 심다가 그대로 상자에 온다. 연달아 눌러도 씨앗이 남는다.
            yield return LoadAtBox(PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CatnipItemId, ProduceCount)));
            SelectItem(CatnipSeeds);
            yield return null;
            for (int i = 0; i < MashPresses; i++)
            {
                Player.Act();
                yield return null;
            }

            Assert.AreEqual(ProduceCount, Economy.CountShipped(CatnipItemId));
            Assert.AreEqual(ProduceCount, Economy.ShippedCount, "연타가 씨앗을 팔았다");
            Assert.AreEqual("Shipped 3", Notice.Text, "연타가 넣은 수의 안내를 덮었다");
        }

        [UnityTest]
        public IEnumerator Box_NothingToPutIn_IsShownSoftly()
        {
            yield return LoadAtBox(PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CatnipItemId, ProduceCount)));
            Assert.IsFalse(Button.IsSoftShown, "넣을 수확물이 있는데 옅다");
            SelectItem(CatnipSeeds);
            yield return TouchActionButton();
            Assert.AreEqual(ProduceCount, Economy.CountShipped(CatnipItemId), "전제: 수확물을 넣었다");
            Assert.AreEqual(ActionKind.Ship, Button.ShownKind);
            Assert.IsTrue(Button.IsSoftShown, "씨앗만 남았는데 상자가 할 일처럼 또렷하다");

            // 옅어도 누르면 묻고, 묻는 동안에는 또렷하다.
            yield return WaitForShipConfirmGap();
            yield return TouchActionButton();
            Assert.AreEqual(AskText, Notice.Text);
            Assert.IsFalse(Button.IsSoftShown, "한 번 더 누르라면서 옅다");
        }

        [UnityTest]
        public IEnumerator Press_QuestGoodsAmongProduce_KeepsWhatTheBoardWants()
        {
            // 게시판이 생기기 전부터 지내던 저장이다 (안내의 장부가 없다). 의뢰를 아는 것으로 친다.
            yield return LoadAtBox(PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(CatnipItemId, CatnipInBag), PlayModeTestHelpers.SlotJson(PumpkinItemId, ProduceCount)), null);
            Assert.IsFalse(Button.IsSoftShown, "넣을 것이 있는데 옅다");
            yield return TouchActionButton();
            Assert.AreEqual(CatnipOverQuest, Economy.CountShipped(CatnipItemId), "의뢰에 남는 만큼만 가야 한다");
            Assert.AreEqual(ProduceCount, Economy.CountShipped(PumpkinItemId));
            Assert.AreEqual(PlayModeTestHelpers.QuestCatnip, Bag.CountOf(CatnipItemId), "의뢰에 낼 것을 남기지 않았다");
            Assert.AreEqual("5 shipped, 10 left to give", Notice.Text);
            yield return null;
            Assert.IsTrue(Button.IsSoftShown, "남긴 것뿐인데 상자가 할 일처럼 또렷하다");
        }

        [UnityTest]
        public IEnumerator Press_OnlyQuestGoods_AsksThenSells()
        {
            yield return LoadAtBox(PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CatnipItemId, ProduceCount)), null);
            for (int i = 0; i < MashPresses; i++)
            {
                Player.Act();
                yield return null;
            }

            Assert.AreEqual(0, Economy.ShippedCount, "연타가 의뢰의 것을 팔았다");
            Assert.AreEqual("Quest item! Still sell 3?", Notice.Text);
            AssertButton(ActionDetail.Sell, CatnipItemId, "무엇이 팔릴지 버튼에 보이지 않는다");

            yield return WaitForShipConfirmGap();
            yield return TouchActionButton();
            Assert.AreEqual(ProduceCount, Economy.CountShipped(CatnipItemId), "스스로 팔 수 없다");
            Assert.AreEqual("Shipped 3", Notice.Text);
        }

        [UnityTest]
        public IEnumerator Press_OnlyQuestGoodsWhileHoldingSeeds_SaysKeptBeforeAskingAboutTheSeeds()
        {
            // 거둔 것을 넣으러 온 손에 씨앗이 들려 있다. 첫 누름의 답이 "씨앗을 팔까요" 면 넣으려던 것의 답인 줄 알고 씨앗을 판다.
            yield return LoadAtBox(PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CatnipItemId, ProduceCount)), null);
            SelectItem(CatnipSeeds);
            yield return null;
            yield return TouchActionButton();
            Assert.AreEqual("Kept 3 for the board", Notice.Text);
            AssertButton(ActionDetail.None, null, "남겼다고 했는데 팔 딱지가 붙었다");
            yield return WaitForShipConfirmGap();
            yield return TouchActionButton();
            Assert.AreEqual(0, Economy.ShippedCount);
            Assert.AreEqual(AskText, Notice.Text);
            yield return WaitForShipConfirmGap();
            yield return TouchActionButton();
            Assert.AreEqual(SeedCount, Economy.CountShipped(CatnipSeeds));
            Assert.AreEqual(ProduceCount, Bag.CountOf(CatnipItemId), "씨앗을 팔겠다는 답에 의뢰의 것이 함께 갔다");
        }

        [UnityTest]
        public IEnumerator Press_QuestNotKnownYet_SellsAll_UntilTheBoardIsSeen([Values(true, false)] bool isGuideOn)
        {
            // 남기기 시작하는 날이 됐어도 게시판을 본 적이 없으면 다 간다. 한 번 본 뒤부터 남긴다. 안내를 꺼 두어도, 껐다 켜도 같다.
            yield return LoadAtBox(ProduceBag(), GuideJson(isGuideOn), KeepFromDay(CatnipItemId));
            yield return TouchActionButton();
            Assert.AreEqual(ProduceCount, Economy.CountShipped(CatnipItemId), "의뢰를 모르는데 남겼다");
            Assert.AreEqual("Shipped 3", Notice.Text);

            Assert.IsTrue(PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>().TryGetItem(CatnipItemId, out ItemDefinition catnip));
            Assert.IsTrue(Bag.TryAdd(catnip, ProduceCount), "전제");
            yield return OpenBoard();
            yield return CloseBoard();
            yield return FaceBox();
            RequestShip();
            Assert.AreEqual(ProduceCount, Economy.ShippedCount, "게시판을 봤는데 의뢰의 것이 한 번에 팔렸다");
            Assert.AreEqual(ProduceCount, Bag.CountOf(CatnipItemId));

            Assert.IsTrue(Saver.SaveNow());
            yield return Relaunch(SceneNames.Game);
            RequestShip();
            Assert.AreEqual(ProduceCount, Bag.CountOf(CatnipItemId), "껐다 켰더니 의뢰를 잊었다");
        }

        [UnityTest]
        public IEnumerator Press_BoardSeenEarly_SellsAll_UntilTheKeepingDayOfEach([Values(true, false)] bool isGuideOn)
        {
            // 첫 며칠의 수확은 첫 수입이다. 게시판을 스스로 일찍 열어 본 것만으로는 막히지 않고, 저마다의 날이 되면 남긴다: 들의 것이 하루 먼저다.
            string bag = PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(CatnipItemId, ProduceCount), PlayModeTestHelpers.SlotJson(CloverItemId, WildCount),
                PlayModeTestHelpers.SlotJson(MinnowItemId, WildCount));
            int wildDay = KeepFromDay(CloverItemId);
            Assert.AreEqual(wildDay, KeepFromDay(MinnowItemId), "전제: 줍는 것과 낚는 것의 날이 같다");
            Assert.Less(wildDay, KeepFromDay(CatnipItemId), "전제: 작물의 날이 더 늦다");
            yield return LoadAtBox(bag, GuideJson(isGuideOn), wildDay - 1);
            yield return OpenBoard();
            yield return CloseBoard();
            yield return FaceBox();
            yield return TouchActionButton();
            Assert.AreEqual(ProduceCount + WildCount + WildCount, Economy.ShippedCount, "게시판을 일찍 봤더니 첫 수입이 막혔다");

            // 안내가 들의 것을 모으라 하기 시작하는 날이다. 작물은 아직 첫 수입이고, 모은 것은 말없이 팔리지 않는다.
            yield return LoadAtBox(bag, GuideJson(isGuideOn, GuideGoal.BoardSeenId), wildDay);
            yield return TouchActionButton();
            Assert.AreEqual(ProduceCount, Economy.CountShipped(CatnipItemId), "작물의 날이 아직인데 남겼다");
            Assert.AreEqual(ProduceCount, Economy.ShippedCount, "모은 것이 작물과 함께 팔렸다");
            Assert.AreEqual(WildCount, Bag.CountOf(CloverItemId));
            Assert.AreEqual(WildCount, Bag.CountOf(MinnowItemId));
            Assert.AreEqual("3 shipped, 4 left to give", Notice.Text);

            yield return LoadAtBox(bag, GuideJson(isGuideOn, GuideGoal.BoardSeenId), KeepFromDay(CatnipItemId));
            yield return TouchActionButton();
            Assert.AreEqual(0, Economy.ShippedCount, "그날이 됐는데 의뢰의 것이 한 번에 팔렸다");
        }

        [UnityTest]
        public IEnumerator Press_OnlyWhatWasGathered_OnTheDayTheBoardIsShown_Asks()
        {
            // 넷째 날에 모으다 말고 온 사람의 가방이다. 팔 수는 있지만 한 번 더 물은 뒤다.
            yield return LoadAtBox(
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CloverItemId, WildCount)),
                GuideJson(true, GuideGoal.BoardSeenId), KeepFromDay(CloverItemId));
            Assert.IsTrue(Button.IsSoftShown, "남길 것뿐인데 상자가 할 일처럼 또렷하다");
            yield return TouchActionButton();
            Assert.AreEqual(0, Economy.ShippedCount, "묻지 않고 팔았다");
            Assert.AreEqual("Quest item! Still sell 2?", Notice.Text);
            yield return WaitForShipConfirmGap();
            yield return TouchActionButton();
            Assert.AreEqual(WildCount, Economy.CountShipped(CloverItemId), "스스로 팔 수 없다");
        }

        [UnityTest]
        public IEnumerator Press_SomethingDeliveredEarly_KeepsFromThen()
        {
            // 첫날에 하나를 냈다. 모으는 중인 사람이므로 날을 기다리지 않는다. 장부에 게시판이 없어도 의뢰의 진행이 안다.
            yield return LoadAtBox(ProduceBag(), GuideJson(true), SeededDay, PlayModeTestHelpers.QuestJson(0, 0, 0, 1, 0, 0));
            yield return TouchActionButton();
            Assert.AreEqual(0, Economy.ShippedCount, "모으는 중인데 의뢰의 것이 한 번에 팔렸다");
        }

        [UnityTest]
        public IEnumerator Offer_WithQuestGoodsOnly_DoesNotAllocate()
        {
            // 보통의 길이다: 장부가 있고 게시판을 봤고 아직 낸 것이 없다. 장부가 없는 저장이면 id 를 찾기 전에 답이 난다.
            yield return LoadAtBox(ProduceBag(), GuideJson(true, GuideGoal.BoardSeenId), KeepFromDay(CatnipItemId));
            Assert.IsTrue(Economy.IsBoxIdle(), "전제: 상자가 남길 것뿐이다");
            TestDelegate frame = () => Economy.IsBoxIdle();
            frame();
            Assert.That(frame, Is.Not.AllocatingGCMemory());
        }

        [UnityTest]
        public IEnumerator Press_MashingOnSeeds_SellsNothing()
        {
            yield return LoadAtBox(PlayModeTestHelpers.StarterBagJson());
            SelectItem(CatnipSeeds);
            yield return null;
            float end = Time.realtimeSinceStartup + ShipConfirmSeconds() * 0.5f;
            while (Time.realtimeSinceStartup < end)
            {
                Player.Act();
                yield return null;
            }

            Assert.AreEqual(0, Economy.ShippedCount, "연타가 씨앗을 팔았다");
        }

        [UnityTest]
        public IEnumerator Question_LeavingTheBox_IsWithdrawn()
        {
            yield return LoadAtBox(PlayModeTestHelpers.StarterBagJson());
            SelectItem(CatnipSeeds);
            yield return null;
            yield return TouchActionButton();
            Assert.AreEqual(AskText, Notice.Text, "전제: 물었다");

            StandFacing(_boxFront + Vector2Int.down, Vector2Int.down);
            yield return null;
            yield return null;
            Assert.AreNotEqual(ActionKind.Ship, Player.Offer.Kind, "전제: 상자 앞을 떠났다");
            Assert.IsFalse(Notice.IsVisible, "떠났는데 한 번 더 누르라고 한다");

            yield return FaceBox();
            AssertButton(ActionDetail.None, null, "돌아왔더니 앞의 물음이 살아 있다");
            yield return WaitForShipConfirmGap();
            yield return TouchActionButton();
            Assert.AreEqual(0, Economy.ShippedCount, "떠났다 돌아와 한 번 눌렀는데 팔렸다");
        }

        [UnityTest]
        public IEnumerator Question_AnotherSlotChosen_AsksForThatOne()
        {
            yield return LoadAtBox(PlayModeTestHelpers.StarterBagJson());
            SelectItem(CatnipSeeds);
            yield return null;
            yield return TouchActionButton();
            SelectItem(CarrotSeeds);
            yield return null;
            Assert.IsFalse(Notice.IsVisible, "다른 씨앗을 들었는데 앞의 물음이 떠 있다");
            AssertButton(ActionDetail.None, null, "다른 씨앗을 들었는데 앞의 딱지가 남았다");

            yield return WaitForShipConfirmGap();
            yield return TouchActionButton();
            Assert.AreEqual(0, Economy.ShippedCount, "다른 씨앗의 첫 누름이 팔았다");
            AssertButton(ActionDetail.Sell, CarrotSeeds, "새로 고른 씨앗을 묻지 않는다");
        }

        [UnityTest]
        public IEnumerator Question_TimePassed_IsAskedAgain()
        {
            yield return LoadAtBox(PlayModeTestHelpers.StarterBagJson());
            SelectItem(CatnipSeeds);
            yield return null;
            yield return TouchActionButton();
            yield return PlayModeTestHelpers.WaitForRealSeconds(ShipConfirmSeconds());
            yield return null;
            AssertButton(ActionDetail.None, null, "시간이 지났는데 딱지가 남았다");
            yield return TouchActionButton();
            Assert.AreEqual(0, Economy.ShippedCount, "시간이 지난 뒤의 누름이 팔았다");
            AssertButton(ActionDetail.Sell, CatnipSeeds, "다시 묻지 않는다");
        }

        [UnityTest]
        public IEnumerator Press_FullBagNothingHeld_OpensBagToChooseThenSells()
        {
            yield return LoadAtBox(PlayModeTestHelpers.AllSeedsBagJson());
            if (Bag.SelectedIndex != Inventory.NoSelection)
            {
                TapSlot(Bag.SelectedIndex);
                yield return null;
            }

            Assert.IsTrue(Button.IsItemBadgeShown, "가방이 펼쳐질 것을 버튼이 알리지 않는다");
            Assert.AreEqual(ActionDetail.OpensBag, Button.ShownDetail);
            yield return TouchActionButton();
            Assert.IsTrue(Hotbar.IsExpanded, "가득 찬 가방인데 팔 것을 고르게 하지 않는다");
            Assert.AreEqual(PickText, Notice.Text);
            for (int i = 0; i < Hotbar.SlotCount; i++)
            {
                Assert.AreEqual(Bag.GetItemId(i) == PlayModeTestHelpers.RodItemId, Hotbar.IsDimmed(i), "칸 " + i + " 의 옅기");
            }

            int chosen = SlotOf(CatnipSeeds);
            int count = Bag.GetCount(chosen);
            yield return PlayModeTestHelpers.TouchAt(ControlTouch, PlayModeTestHelpers.ScreenPointOfUi(HotbarSlot(chosen)));
            yield return null;
            Assert.AreEqual(chosen, Bag.SelectedIndex, "펼친 판에서 고른 것을 들지 않았다");
            yield return TouchActionButton();
            Assert.AreEqual(0, Economy.ShippedCount, "고르고 한 번 눌렀는데 팔렸다");
            yield return WaitForShipConfirmGap();
            yield return TouchActionButton();
            Assert.AreEqual(count, Economy.ShippedCount);
            Assert.AreEqual(0, Bag.GetCount(chosen), "팔았는데 칸이 비지 않았다");
        }

        [UnityTest]
        public IEnumerator Press_RoomLeftNothingHeld_SaysNothingToShip()
        {
            yield return LoadAtBox(PlayModeTestHelpers.StarterBagJson());
            AssertButton(ActionDetail.None, null, "자리가 있는데 가방을 펼치려 한다");
            yield return TouchActionButton();
            Assert.AreEqual(NothingText, Notice.Text);
            Assert.IsFalse(Hotbar.IsExpanded);
        }

        [UnityTest]
        public IEnumerator RefreshOffer_WhileAsking_DoesNotAllocate()
        {
            yield return LoadAtBox(PlayModeTestHelpers.StarterBagJson());
            SelectItem(CatnipSeeds);
            yield return null;
            yield return TouchActionButton();
            AssertButton(ActionDetail.Sell, CatnipSeeds, "전제: 물었다");
            MethodInfo method = typeof(PlayerController).GetMethod("RefreshOffer", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "PlayerController.RefreshOffer 가 없다");
            var refresh = (Action)Delegate.CreateDelegate(typeof(Action), Player, method);
            TestDelegate frame = () => refresh();
            frame();
            Assert.That(frame, Is.Not.AllocatingGCMemory());
        }

        [UnityTest]
        public IEnumerator Capture_ShipBox_InBothPhonesAndLocales([Values(false, true)] bool isWide)
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);
            yield return Shoot(directory, "ask-", isWide, PlayModeTestHelpers.StarterBagJson(), CatnipSeeds);
            yield return Shoot(directory, "pick-", isWide, PlayModeTestHelpers.AllSeedsBagJson(), null);
        }

        // 한 번 누른 뒤의 화면을 두 언어로 찍는다. 글은 띄울 때 정해지므로 언어마다 새로 누른다.
        private IEnumerator Shoot(string directory, string name, bool isWide, string bag, string heldItemId)
        {
            foreach (string code in new[] { KoreanCode, EnglishCode })
            {
                yield return LoadAtBox(bag);
                SelectLocale(code);
                yield return null;
                if (heldItemId != null)
                {
                    SelectItem(heldItemId);
                }
                else if (Bag.SelectedIndex != Inventory.NoSelection)
                {
                    TapSlot(Bag.SelectedIndex);
                }

                yield return null;
                yield return TouchActionButton();
                PhoneView view = isWide
                    ? PhoneView.Begin(PhoneView.WideWidth, PhoneView.WideHeight)
                    : PhoneView.Begin(PhoneView.SmallWidth, PhoneView.SmallHeight);
                try
                {
                    yield return view.Settle(isWide);
                    view.Save(Path.Combine(directory, CaptureFilePrefix + name + (isWide ? "wide-" : "small-") + code + PngExtension));
                }
                finally
                {
                    view.End();
                    SelectLocale(EnglishCode);
                }
            }
        }

        // [정지] 상자 아래 칸에서 상자를 본다. 밭은 비었고 재화는 0 이다. 의뢰를 아직 모르는 사람이다 (WriteSeededSave).
        private IEnumerator LoadAtBox(string inventoryJson)
        {
            yield return LoadGameWithEconomy(true, FarmRegionId, _boxFront, PlayModeTestHelpers.FarmJson(0), inventoryJson, null);
            yield return FaceBox();
        }

        // guideJson 이 null 이면 안내의 장부가 없는 저장이다: 의뢰를 아는 것으로 친다.
        private IEnumerator LoadAtBox(string inventoryJson, string guideJson, int day = SeededDay, string questJson = null)
        {
            var sections = new List<string> { "economy", PlayModeTestHelpers.EconomyJson(0) };
            if (guideJson != null)
            {
                sections.Add("guide");
                sections.Add(guideJson);
            }

            if (questJson != null)
            {
                sections.Add("quest");
                sections.Add(questJson);
            }

            yield return LoadWild(true, FarmRegionId, _boxFront, day, SeededMinute, inventoryJson, sections.ToArray());
            yield return FaceBox();
        }

        // 첫 목표와 goalId 를 끝낸 사람의 장부. goalId 를 주지 않으면 게시판을 아직 보지 않았다.
        private static string GuideJson(bool isOn, string goalId = "plant")
        {
            return "{\"_isOn\":" + (isOn ? "true" : "false") + ",\"_goalIds\":[\"harvest\",\"" + goalId + "\"],\"_lineIds\":[]}";
        }

        private static string ProduceBag()
        {
            return PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CatnipItemId, ProduceCount));
        }

        // 게시판을 보기만 한 사람의 상자가 그것을 남기기 시작하는 날.
        private static int KeepFromDay(string itemId)
        {
            var quest = PlayModeTestHelpers.FindLoadedAsset<QuestDefinition>();
            for (int i = 0; i < quest.EntryCount; i++)
            {
                if (quest.GetItem(i).Id == itemId)
                {
                    return quest.GetKeepFromDay(i);
                }
            }

            Assert.Fail("의뢰의 것이 아니다: " + itemId);
            return 0;
        }

        private IEnumerator FaceBox()
        {
            StandFacing(_boxFront, Vector2Int.up);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Ship, Player.Offer.Kind, "전제: 상자를 본다");
        }

        private static float ShipConfirmSeconds()
        {
            return PlayModeTestHelpers.FindLoadedAsset<GameSettings>().ShipConfirmSeconds;
        }

        private static void AssertButton(ActionDetail detail, string itemId, string message)
        {
            ActionPadButton button = Button;
            Assert.AreEqual(ActionKind.Ship, button.ShownKind, "버튼이 상자가 아니다");
            Assert.AreEqual(detail, button.ShownDetail, message);
            Assert.AreEqual(itemId != null, button.IsItemBadgeShown, message);
            if (itemId != null)
            {
                Assert.IsTrue(PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>().TryGetItem(itemId, out ItemDefinition item));
                Assert.AreSame(item.Icon, button.ItemBadgeIcon, message);
            }
        }
    }
}
