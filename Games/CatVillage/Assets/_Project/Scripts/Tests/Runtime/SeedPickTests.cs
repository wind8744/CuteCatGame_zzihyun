using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Settings;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 갈린 빈 흙 앞의 씨앗 고르기 (M10f S1): 심을 수 있는 씨앗이 한 종류면 바로 들고, 둘 이상이면 가방 판이 펼쳐지며 그 칸들만 또렷하다.
    /// 고른 뒤 다시 누르면 심기고, 다 떨어지면 다음 씨앗을 권한다. 누름은 가상 손가락·키보드·게임패드다. 두 언어의 화면은 CATVILLAGE_CAPTURE_DIR 이 있을 때만 찍는다.
    /// </summary>
    public sealed class SeedPickTests : SceneTestBase
    {
        private const string FarmRegionId = PlayModeTestHelpers.FarmRegionId;
        private const string CatnipSeeds = "CatnipSeeds";
        private const string CarrotSeeds = "CarrotSeeds";
        private const string PumpkinSeeds = "PumpkinSeeds";
        private const string RadishSeeds = "RadishSeeds";
        private const string CarrotItemId = "Carrot";
        private const string KoreanCode = "ko";
        private const string EnglishCode = "en";
        private const string CaptureFilePrefix = "m10f-fix1-seed-";
        private const string PngExtension = ".png";
        private const int SeedCount = 5;
        private const int PressFrames = 2;
        private const int RowLength = 6;
        private const int SlotFinger = 3;
        private const string PickText = "Pick a seed to plant";

        // 밭의 가운데 줄 (5..10, 11) 이 전부 갈린 빈 흙이다. 그 왼쪽 풀밭에 서서 본다 (발밑에 밭일이 없다).
        private readonly Vector2Int _stand = new Vector2Int(4, 11);
        private readonly Vector2Int _first = new Vector2Int(5, 11);
        private readonly Vector2Int _second = new Vector2Int(6, 11);

        [UnityTest]
        public IEnumerator Press_OneKindOfSeed_HoldsItThenPlants()
        {
            // 철 지난 호박(봄에 못 심는다)은 세지 않는다: 심을 수 있는 것은 캣닢 하나다.
            yield return LoadTilled(Inventory.NoSelection, Slot(PumpkinSeeds), Slot(CarrotItemId), Slot(CatnipSeeds));
            AssertPickOffered(CatnipSeeds, false);

            yield return TouchActionButton();
            Assert.AreEqual(SlotOf(CatnipSeeds), Bag.SelectedIndex, "한 종류뿐인 씨앗을 바로 들지 않았다");
            Assert.IsFalse(Hotbar.IsExpanded, "한 종류인데 가방이 펼쳐졌다");
            Assert.AreEqual(SeedCount, Bag.CountOf(CatnipSeeds), "고르기만 했는데 씨앗이 줄었다");
            Assert.AreEqual(ActionKind.Plant, Player.Offer.Kind, "고른 뒤 버튼이 심기가 아니다");

            yield return TouchActionButton();
            Assert.AreEqual(SeedCount - 1, Bag.CountOf(CatnipSeeds), "다시 눌렀는데 심지 않았다");
        }

        [UnityTest]
        public IEnumerator Press_TwoKinds_OpensBagWithOnlyPlantableSeedsBright()
        {
            yield return LoadTilled(
                Inventory.NoSelection, Slot(CatnipSeeds), Slot(PumpkinSeeds), Slot(CarrotSeeds), Slot(CarrotItemId), Slot(RadishSeeds));
            AssertPickOffered(CatnipSeeds, true);

            using (var presses = new EventLog<ButtonPressed>())
            {
                yield return TouchActionButton();
                Assert.AreEqual(1, presses.Count, "가방이 펼쳐지는 톡이 한 번이 아니다");
            }

            Assert.IsTrue(Hotbar.IsExpanded, "씨앗이 두 종류인데 가방이 펼쳐지지 않았다");
            Assert.AreEqual(PickText, Notice.IsVisible ? Notice.Text : string.Empty, "가방만 펼쳐지고 말이 없다");
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "고르기 전에 무언가를 들었다");
            AssertDimmedExcept(CatnipSeeds, CarrotSeeds);

            // 화면의 칸을 손가락으로 고른다.
            yield return PlayModeTestHelpers.TouchAt(
                ControlTouch, RectTransformUtility.WorldToScreenPoint(null, HotbarSlot(SlotOf(CarrotSeeds)).position));
            yield return null;
            Assert.AreEqual(SlotOf(CarrotSeeds), Bag.SelectedIndex, "펼친 판에서 고른 씨앗을 들지 않았다");
            Assert.AreEqual(ActionKind.Plant, Player.Offer.Kind, "고른 뒤 버튼이 심기가 아니다");
            Assert.IsFalse(Notice.IsVisible, "골랐는데 고르라는 글이 남았다");

            // 다음 누름은 심고, 판을 접고, 옅기를 푼다.
            yield return TouchActionButton();
            Assert.AreEqual(SeedCount - 1, Bag.CountOf(CarrotSeeds), "고른 씨앗을 심지 않았다");
            Assert.IsFalse(Hotbar.IsExpanded, "심었는데 가방이 펼쳐진 채다");
            AssertNothingDimmed();
        }

        [UnityTest]
        public IEnumerator Press_Repeatedly_KeepsBagOpenAndHoldsNothing()
        {
            yield return LoadTilled(Inventory.NoSelection, Slot(CatnipSeeds), Slot(CarrotSeeds));
            using (var ends = new EventLog<BagChoiceEnded>())
            {
                for (int i = 0; i < 3; i++)
                {
                    yield return TouchActionButton();
                    Assert.IsTrue(Hotbar.IsExpanded, "연달아 누르니 가방이 접혔다 (" + i + ")");
                    Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "연달아 누르니 씨앗을 들었다");
                }

                yield return PressKey(Key.Space);
                Assert.IsTrue(Hotbar.IsExpanded, "스페이스로 다시 누르니 가방이 접혔다");
                Assert.AreEqual(0, ends.Count, "다시 누를 때마다 접혔다 펼쳐진다 (깜빡인다)");
            }

            Hotbar.Collapse();
            AssertNothingDimmed();
            Hotbar.Expand();
            AssertNothingDimmed();
        }

        [UnityTest]
        public IEnumerator Choosing_WordsStayUntilItEnds_AndSlotsPulse()
        {
            yield return LoadTilled(Inventory.NoSelection, Slot(CatnipSeeds), Slot(CarrotSeeds), Slot(CarrotItemId));
            yield return TouchActionButton();
            Notice.Advance(60f);
            Assert.IsTrue(Notice.IsVisible, "고르는 중인데 글이 내려갔다");

            // 고를 칸만 커졌다 돌아온다. 흔들림을 줄이면 가만히 있는다.
            int bright = SlotOf(CatnipSeeds);
            int dim = SlotOf(CarrotItemId);
            yield return PlayModeTestHelpers.WaitUntil(() => Hotbar.GetIconScale(bright) > 1.08f, "고를 칸의 그림이 커짐");
            Assert.AreEqual(1f, Hotbar.GetIconScale(dim), "옅은 칸도 커졌다");
            Action update = (Action)Delegate.CreateDelegate(
                typeof(Action), Hotbar, typeof(HotbarHud).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic));
            TestDelegate frame = () => update();
            frame();
            Assert.That(frame, Is.Not.AllocatingGCMemory());

            // 걸어가면 접히고 글도 내려간다.
            HoldStick(Vector2.left);
            yield return PlayModeTestHelpers.WaitUntil(() => !Hotbar.IsExpanded, "걸으면 접힘");
            ReleaseStick();
            Assert.IsFalse(Notice.IsVisible, "그만뒀는데 고르라는 글이 남았다");
            Assert.AreEqual(1f, Hotbar.GetIconScale(bright), "접었는데 그림이 커진 채다");
        }

        [UnityTest]
        public IEnumerator Choosing_ReduceShake_SlotsStayStill()
        {
            yield return LoadTilled(Inventory.NoSelection, Slot(CatnipSeeds), Slot(CarrotSeeds));
            Services.Get<DeviceSettings>().SetReduceShake(true);
            yield return TouchActionButton();
            for (int i = 0; i < 20; i++)
            {
                yield return PlayModeTestHelpers.WaitForRealSeconds(0.02f);
                Assert.AreEqual(1f, Hotbar.GetIconScale(SlotOf(CatnipSeeds)));
            }

            AssertDimmedExcept(CatnipSeeds, CarrotSeeds);
        }

        [UnityTest]
        public IEnumerator Choosing_WindowOpens_FoldsTheBag()
        {
            yield return LoadTilled(Inventory.NoSelection, Slot(CatnipSeeds), Slot(CarrotSeeds));
            yield return TouchActionButton();
            Assert.IsTrue(Hotbar.IsChoosing, "전제: 고르는 중이다");
            Services.Get<EventBus>().Publish(new ControlsLockChanged(true));
            Assert.IsFalse(Hotbar.IsExpanded, "창 뒤에 고르라는 판이 남았다");
            Assert.IsFalse(Notice.IsVisible, "창 위에 고르라는 글이 남았다");
        }

        [UnityTest]
        public IEnumerator Choosing_WorkChangesUnderTheFinger_FoldsWhenItLetsGo([Values(false, true)] bool isOnSlot)
        {
            yield return LoadTilled(Inventory.NoSelection, Slot(CatnipSeeds), Slot(CarrotSeeds));
            yield return TouchActionButton();
            Vector2 slot = RectTransformUtility.WorldToScreenPoint(null, HotbarSlot(SlotOf(CarrotSeeds)).position);
            PlayModeTestHelpers.QueueTouch(ControlTouch, SlotFinger, TouchPhase.Began, slot);
            yield return null;
            yield return null;

            // 이웃이 앞에 왔다. 칸에 댄 손가락은 고르는 중이므로 두고 본다.
            Services.Get<EventBus>().Publish(new ActionOfferChanged(ActionKind.Talk));
            Assert.IsTrue(Hotbar.IsExpanded, "고르는 손가락 밑에서 판이 접혔다");
            Vector2 end = isOnSlot ? slot : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            PlayModeTestHelpers.QueueTouch(ControlTouch, SlotFinger, TouchPhase.Moved, end);
            yield return null;
            PlayModeTestHelpers.QueueTouch(ControlTouch, SlotFinger, TouchPhase.Ended, end);
            for (int i = 0; i < 4; i++)
            {
                yield return null;
            }

            Assert.IsFalse(Hotbar.IsExpanded, "할 일이 달라졌는데 고르라는 판이 남았다");
            Assert.IsFalse(Notice.IsVisible, "고르라는 글이 남았다");
            Assert.AreEqual(isOnSlot ? SlotOf(CarrotSeeds) : Inventory.NoSelection, Bag.SelectedIndex);
        }

        [UnityTest]
        public IEnumerator Press_AfterLastSeedPlanted_OffersNextSeed()
        {
            yield return LoadTilled(0, PlayModeTestHelpers.SlotJson(CatnipSeeds, 1), Slot(CarrotSeeds));
            Assert.AreEqual(ActionKind.Plant, Player.Offer.Kind, "전제: 든 씨앗을 심는다");
            yield return TouchActionButton();
            Assert.AreEqual(0, Bag.CountOf(CatnipSeeds), "전제: 마지막 씨앗을 심었다");

            StandFacing(_first, Vector2Int.right);
            yield return null;

            // 발밑은 방금 심은 마른 칸이라 물 주기가 먼저다. 물을 준 뒤 앞의 빈 흙에 남은 씨앗을 권한다.
            Assert.AreEqual(ActionKind.Water, Player.Offer.Kind, "씨앗 고르기가 물 주기를 가렸다");
            yield return TouchActionButton();
            AssertPickOffered(CarrotSeeds, false);
            Assert.AreEqual(_second, Player.Offer.Cell);
            yield return TouchActionButton();
            Assert.AreEqual(SlotOf(CarrotSeeds), Bag.SelectedIndex, "다음 씨앗을 들지 않았다");
            yield return TouchActionButton();
            Assert.AreEqual(SeedCount - 1, Bag.CountOf(CarrotSeeds), "다음 씨앗을 심지 않았다");
        }

        [UnityTest]
        public IEnumerator Offer_NoPlantableSeedInBag_ShowsNothing()
        {
            // 봄: 호박과 순무는 못 심는다. 수확물도 씨앗이 아니다.
            yield return LoadTilled(Inventory.NoSelection, Slot(PumpkinSeeds), Slot(RadishSeeds), Slot(CarrotItemId));
            Assert.IsFalse(Player.Offer.HasAction, "심을 수 있는 씨앗이 없는데 버튼이 떴다: " + Player.Offer.Kind);
        }

        [UnityTest]
        public IEnumerator HoldAndWalk_AfterPicking_DoesNotPlantAlongTheRow()
        {
            yield return LoadTilledFlowing(Slot(CatnipSeeds));
            AssertPickOffered(CatnipSeeds, false);
            HoldAct();
            yield return PlayModeTestHelpers.WaitUntil(() => Bag.SelectedIndex == SlotOf(CatnipSeeds), "씨앗을 듦");
            HoldStick(Vector2.right);
            yield return PlayModeTestHelpers.WaitUntil(() => PlayerCell.x >= _second.x, "쥔 채 밭으로 걸음");
            Assert.IsFalse(Player.IsRepeating, "씨앗 고르기가 쥔 채 이어졌다");
            Assert.AreEqual(SeedCount, Bag.CountOf(CatnipSeeds), "고른 누름을 쥔 채 걸었는데 심었다");
            ReleaseStick();
            ReleaseAct();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Keyboard_SpaceThenNumber_PicksAndPlants()
        {
            yield return LoadTilled(Inventory.NoSelection, Slot(PumpkinSeeds), Slot(CatnipSeeds), Slot(CarrotSeeds));
            yield return PressKey(Key.Space);
            Assert.IsTrue(Hotbar.IsExpanded, "스페이스로 가방이 펼쳐지지 않았다");
            AssertDimmedExcept(CatnipSeeds, CarrotSeeds);
            yield return PressKey(Key.Digit3);
            Assert.AreEqual(SlotOf(CarrotSeeds), Bag.SelectedIndex, "숫자 3 으로 셋째 칸의 씨앗을 들지 않았다");
            yield return PressKey(Key.Space);
            Assert.AreEqual(SeedCount - 1, Bag.CountOf(CarrotSeeds), "스페이스로 심지 않았다");
            Assert.IsFalse(Hotbar.IsExpanded, "심었는데 가방이 펼쳐진 채다");
        }

        [UnityTest]
        public IEnumerator RefreshOffer_InFrontOfTilledSoil_DoesNotAllocate()
        {
            yield return LoadTilled(Inventory.NoSelection, Slot(CatnipSeeds), Slot(PumpkinSeeds), Slot(CarrotSeeds), Slot(CatnipSeeds));
            AssertPickOffered(CatnipSeeds, true);
            MethodInfo method = typeof(PlayerController).GetMethod("RefreshOffer", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "PlayerController.RefreshOffer 가 없다");
            var refresh = (Action)Delegate.CreateDelegate(typeof(Action), Player, method);
            TestDelegate frame = () => refresh();
            frame();
            Assert.That(frame, Is.Not.AllocatingGCMemory());
        }

        [UnityTest]
        public IEnumerator Capture_SeedPick_InBothPhonesAndLocales([Values(false, true)] bool isWide)
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);
            string size = isWide ? "wide-" : "small-";
            yield return LoadTilled(Inventory.NoSelection, Slot(CatnipSeeds));
            yield return Shoot(directory, "one-" + size, isWide);

            yield return LoadTilled(
                Inventory.NoSelection, Slot(CatnipSeeds), Slot(CarrotSeeds), Slot(PumpkinSeeds), Slot(CarrotItemId), Slot(RadishSeeds));
            yield return Shoot(directory, "two-" + size, isWide);
            yield return TouchActionButton();
            Assert.IsTrue(Hotbar.IsExpanded, "전제: 가방이 펼쳐졌다");
            yield return Shoot(directory, "bag-" + size, isWide);
            TapSlot(SlotOf(CarrotSeeds));
            yield return null;
            yield return Shoot(directory, "picked-" + size, isWide);
        }

        // 지금 화면을 두 언어로 찍는다.
        private IEnumerator Shoot(string directory, string name, bool isWide)
        {
            PhoneView view = isWide
                ? PhoneView.Begin(PhoneView.WideWidth, PhoneView.WideHeight)
                : PhoneView.Begin(PhoneView.SmallWidth, PhoneView.SmallHeight);
            try
            {
                yield return view.Settle(isWide);
                foreach (string code in new[] { KoreanCode, EnglishCode })
                {
                    SelectLocale(code);
                    yield return null;
                    if (Hotbar.IsChoosing)
                    {
                        // 글은 띄울 때의 언어로 정해지고 언어를 바꾸면 내려간다. 그 언어로 다시 누른다.
                        Player.Act();
                        Notice.Advance(0f);
                        Assert.AreEqual(GameText.Get(GameText.CurrentTable(), TextKeys.NoticeSeedPick), Notice.IsVisible ? Notice.Text : string.Empty);
                    }

                    yield return null;
                    view.Save(Path.Combine(directory, CaptureFilePrefix + name + code + PngExtension));
                }
            }
            finally
            {
                view.End();
                SelectLocale(EnglishCode);
            }

            yield return null;
        }

        // [정지] 갈린 빈 흙 앞의 풀밭에 서서 흙을 본다. 봄의 첫날이다.
        private IEnumerator LoadTilled(int selectedIndex, params string[] slots)
        {
            yield return LoadGameWithFarm(
                true, FarmRegionId, _stand, TilledRow(), PlayModeTestHelpers.InventoryJson(selectedIndex, slots));
            yield return FaceSoil();
        }

        private IEnumerator LoadTilledFlowing(params string[] slots)
        {
            yield return LoadGameWithFarm(
                false, FarmRegionId, _stand, TilledRow(), PlayModeTestHelpers.InventoryJson(Inventory.NoSelection, slots));
            yield return FaceSoil();
        }

        private IEnumerator FaceSoil()
        {
            StandFacing(_stand, Vector2Int.right);
            yield return null;
            yield return null;
            Assert.AreEqual(Vector2Int.right, Player.Facing, "전제: 흙을 본다");
        }

        // 줄의 모든 칸이 전부 갈린 빈 흙이다.
        private string TilledRow()
        {
            var plots = new string[RowLength];
            for (int i = 0; i < plots.Length; i++)
            {
                plots[i] = PlayModeTestHelpers.PlotJson(FarmRegionId, _first.x + i, _first.y, string.Empty, 0, 0);
            }

            return PlayModeTestHelpers.FarmJson(0, plots);
        }

        private static string Slot(string itemId)
        {
            return PlayModeTestHelpers.SlotJson(itemId, SeedCount);
        }

        // 버튼이 그 씨앗의 그림을 옅게 보이고, 가방이 펼쳐질 때만 가방 딱지가 붙는다.
        private void AssertPickOffered(string itemId, bool opensBag)
        {
            Assert.AreEqual(ActionKind.PickSeed, Player.Offer.Kind, "갈린 빈 흙 앞인데 씨앗 고르기가 아니다");
            ActionPadButton button = Object.FindAnyObjectByType<ActionPadButton>();
            Assert.AreEqual(ActionKind.PickSeed, button.ShownKind, "버튼이 제안을 따르지 않았다");
            Assert.IsFalse(button.IsSoftShown, "씨앗 고르기의 그림이 꺼진 버튼처럼 옅다");
            ItemCatalog catalog = PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>();
            Assert.IsTrue(catalog.TryGetItem(itemId, out ItemDefinition item), "아이템이 없다: " + itemId);
            Assert.AreSame(item.Icon, button.ShownIcon, "버튼의 그림이 그 씨앗이 아니다");
            Assert.AreEqual(opensBag, button.IsItemBadgeShown, "가방 딱지");
        }

        private void AssertDimmedExcept(params string[] brightItemIds)
        {
            for (int i = 0; i < Hotbar.SlotCount; i++)
            {
                bool isBright = Array.IndexOf(brightItemIds, Bag.GetItemId(i)) >= 0;
                Assert.AreEqual(!isBright, Hotbar.IsDimmed(i), "칸 " + i + " (" + Bag.GetItemId(i) + ") 의 옅기");
            }
        }

        private void AssertNothingDimmed()
        {
            for (int i = 0; i < Hotbar.SlotCount; i++)
            {
                Assert.IsFalse(Hotbar.IsDimmed(i), "칸 " + i + " 이 옅은 채로 남았다");
            }
        }

        private IEnumerator PressKey(Key key)
        {
            HoldKeys(key);
            for (int i = 0; i < PressFrames; i++)
            {
                yield return null;
            }

            HoldKeys();
            yield return null;
        }
    }
}
