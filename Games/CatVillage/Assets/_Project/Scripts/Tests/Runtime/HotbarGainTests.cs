using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// M10c R2 의 접힌 칸과 대사 창을 본다. 전부 [정지] 다.
    /// - 가방에 든 것이 접힌 칸 위에 그림과 "+N" 으로 잠깐 뜨고, 같은 것이 이어 들면 수가 합쳐진다. 펼쳐 있으면 뜨지 않는다.
    /// - 고른 것이 없으면 접힌 칸에 가방 그림과 "찬 칸/칸 수" 가 보인다.
    /// - 대사 창이 떠 있는 동안 월드가 어두워지고 아래 가운데의 안내가 숨는다.
    /// </summary>
    public sealed class HotbarGainTests : SceneTestBase
    {
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CatnipItemId = "Catnip";
        private const string GainFirst = "+1";
        private const string GainMerged = "+3";
        private const int MergedSecondCount = 2;
        private const string BagCountSeparator = "/";

        // 새 게임의 가방: 0 캣닢 씨앗, 1 당근 씨앗, … (M11 S7: 괭이와 물뿌리개가 없다).
        private const int SeedSlotIndex = 0;

        // 대사 창의 바깥 막이 월드를 어둡게 하는 최소 알파.
        private const float MinDimAlpha = 0.2f;

        // 주기 버튼과 창의 테 사이의 최소 틈 (캔버스 단위). 창의 테(굵기 6) 밖으로 숨 쉴 자리가 있다.
        private const float MinGiveInset = 16f;
        private const string DialogueWindowName = "Window";

        private const int CornerCount = 4;
        private const int BottomLeft = 0;
        private const int TopRight = 2;

        // Mochi 의 아침 칸 (8, 16) 의 오른쪽 옆 칸.
        private readonly Vector2Int _rightOfMochi = new Vector2Int(9, 16);

        [UnityTest]
        public IEnumerator Gain_SameItemTwice_MergesIntoOnePopup_OtherItemStartsOver()
        {
            yield return LoadGameFrozen();
            Assert.IsFalse(Hotbar.IsGainShown, "전제: 처음에는 든 것이 뜨지 않는다");

            ItemDefinition seeds = AddToBag(CatnipSeedsItemId, 1);
            Assert.IsTrue(Hotbar.IsGainShown, "가방에 들었는데 접힌 칸 위에 뜨지 않는다");
            Assert.AreEqual(GainFirst, Hotbar.GainCountText, "처음 든 수");
            Assert.AreEqual(seeds.Icon, Hotbar.GainIcon, "뜬 그림");

            AddToBag(CatnipSeedsItemId, MergedSecondCount);
            Assert.AreEqual(GainMerged, Hotbar.GainCountText, "같은 것이 이어 들면 수가 합쳐진다");

            ItemDefinition catnip = AddToBag(CatnipItemId, 1);
            Assert.AreEqual(GainFirst, Hotbar.GainCountText, "다른 것이 들면 그것부터 다시 센다");
            Assert.AreEqual(catnip.Icon, Hotbar.GainIcon, "다른 것의 그림으로 바뀐다");
        }

        [UnityTest]
        public IEnumerator Gain_AfterShowTime_Hides()
        {
            yield return LoadGameFrozen();
            AddToBag(CatnipSeedsItemId, 1);
            Assert.IsTrue(Hotbar.IsGainShown, "전제: 떴다");

            // 시간은 실제 시간으로 잰다 ([정지] 에서도 사라진다).
            GameSettings settings = PlayModeTestHelpers.FindLoadedAsset<GameSettings>();
            yield return PlayModeTestHelpers.WaitForRealSeconds(settings.GainShowSeconds + settings.GainBounceSeconds);
            yield return PlayModeTestHelpers.WaitUntil(() => !Hotbar.IsGainShown, "보이는 시간이 지나면 사라짐");
        }

        [UnityTest]
        public IEnumerator Gain_WhileExpanded_DoesNotShow()
        {
            yield return LoadGameFrozen();
            ExpandHotbar();
            AddToBag(CatnipSeedsItemId, 1);
            Assert.IsFalse(Hotbar.IsGainShown, "펼친 판에 이미 보이는데 또 뜬다");
        }

        [UnityTest]
        public IEnumerator Collapsed_NothingSelected_ShowsBagAndFilledCount()
        {
            yield return LoadGameFrozen();
            Assert.IsTrue(Hotbar.IsBagShown, "고른 것이 없는데 가방 그림이 없다");
            int filled = FilledSlotCount();
            Assert.AreEqual(BagText(filled), Hotbar.BagCountText, "새 게임의 찬 칸");

            AddToBag(CatnipItemId, 1);
            Assert.AreEqual(filled + 1, FilledSlotCount(), "전제: 캣닢이 새 칸에 들었다");
            Assert.AreEqual(BagText(filled + 1), Hotbar.BagCountText, "새 칸이 차면 수가 는다");

            TapSlot(SeedSlotIndex);
            yield return null;
            Assert.IsFalse(Hotbar.IsBagShown, "고르면 가방 그림 대신 든 것이 보인다");
        }

        [UnityTest]
        public IEnumerator Collapsed_SelectedSlotRunsOut_ShowsTheBagUntilItFillsAgain()
        {
            yield return LoadGameFrozen();
            TapSlot(SeedSlotIndex);
            yield return null;
            Assert.IsFalse(Hotbar.IsBagShown, "전제: 고른 것이 보인다");
            Sprite seeds = Hotbar.HeldIcon;
            int filled = FilledSlotCount();

            Assert.IsTrue(Bag.TryRemoveAt(SeedSlotIndex, Bag.GetCount(SeedSlotIndex)));
            Assert.IsTrue(Hotbar.IsBagShown, "다 심은 뒤에 빈 카드가 남았다");
            Assert.AreEqual(BagText(filled - 1), Hotbar.BagCountText);
            Assert.AreEqual(SeedSlotIndex, Hotbar.SelectedIndex, "고른 칸이 바뀌었다");

            string folder = System.Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (!string.IsNullOrEmpty(folder))
            {
                PhoneView view = PhoneView.Begin(PhoneView.SmallWidth, PhoneView.SmallHeight);
                try
                {
                    yield return view.Settle(false);
                    view.Save(System.IO.Path.Combine(folder, "m10f-fix6-bag-empty-slot-1334.png"));
                }
                finally
                {
                    view.End();
                }
            }

            // 가방이 보이는 동안 다른 칸이 비어도 수가 맞는다.
            int other = SeedSlotIndex + 1;
            Assert.IsTrue(Bag.TryRemoveAt(other, Bag.GetCount(other)), "전제: 옆 칸이 차 있다");
            Assert.AreEqual(BagText(filled - 2), Hotbar.BagCountText);

            AddToBag(CatnipSeedsItemId, 1);
            Assert.IsFalse(Hotbar.IsBagShown, "고른 칸이 다시 찼는데 가방이 남았다");
            Assert.AreSame(seeds, Hotbar.HeldIcon);
        }

        [UnityTest]
        public IEnumerator Dialogue_WhileOpen_DimsWorldAndHidesNotice_GiveClearOfBorder()
        {
            yield return LoadGameFrozen();
            Services.Get<EventBus>().Publish(new InventoryFull());
            yield return null;
            Assert.IsTrue(Notice.IsVisible, "전제: 안내가 떴다");

            StandAt(_rightOfMochi);
            RequestTalk(MochiId);
            yield return null;
            Assert.IsTrue(DialoguePanel.IsOpen, "전제: 대사 창이 떴다");

            Image dim = DialoguePanel.transform.Find(PrimaryButtonName).GetComponent<Image>();
            Assert.GreaterOrEqual(dim.color.a, MinDimAlpha, "대사 창의 바깥 막이 월드를 어둡게 하지 않는다");
            Assert.AreEqual(0f, Notice.GetComponent<CanvasGroup>().alpha, "대사 창이 떠 있는데 안내가 보인다");

            // 주기 버튼은 창의 테에 닿지 않는다 (R1 에서 위 테에 붙어 있었다).
            var window = (RectTransform)DialoguePanel.transform.Find(DialogueWindowName);
            var give = (RectTransform)window.Find(DialogueGiveName);
            Assert.IsNotNull(give, "대사 창에 주기 버튼이 없다");
            Rect windowRect = LocalRect(window, window);
            Rect giveRect = LocalRect(window, give);
            Assert.GreaterOrEqual(windowRect.yMax - giveRect.yMax, MinGiveInset, "주기 버튼이 창의 위 테에 붙었다");
            Assert.GreaterOrEqual(windowRect.xMax - giveRect.xMax, MinGiveInset, "주기 버튼이 창의 오른 테에 붙었다");

            yield return CloseDialogue();
            Assert.AreEqual(1f, Notice.GetComponent<CanvasGroup>().alpha, "대사 창이 닫혔는데 안내가 숨어 있다");
        }

        private ItemDefinition AddToBag(string itemId, int count)
        {
            ItemCatalog catalog = PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>();
            Assert.IsTrue(catalog.TryGetItem(itemId, out ItemDefinition item), "카탈로그에 아이템이 없다: " + itemId);
            Assert.IsTrue(Bag.TryAdd(item, count), "가방에 넣지 못했다: " + itemId);
            return item;
        }

        // 펼친 판에서 그림이 있는 칸의 수.
        private int FilledSlotCount()
        {
            int filled = 0;
            for (int i = 0; i < Hotbar.SlotCount; i++)
            {
                filled += Hotbar.HasIcon(i) ? 1 : 0;
            }

            return filled;
        }

        private static string BagText(int filled)
        {
            return filled.ToString(CultureInfo.InvariantCulture) + BagCountSeparator
                + PlayModeTestHelpers.BagSlotCount.ToString(CultureInfo.InvariantCulture);
        }

        private static Rect LocalRect(RectTransform space, RectTransform rect)
        {
            var corners = new Vector3[CornerCount];
            rect.GetWorldCorners(corners);
            Vector3 min = space.InverseTransformPoint(corners[BottomLeft]);
            Vector3 max = space.InverseTransformPoint(corners[TopRight]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
