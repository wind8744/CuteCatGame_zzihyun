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
using TMPro;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 핫바와 안내를 입력 기기 없이 버스와 HUD 의 상태로 확인한다. 전부 [정지] 다.
    /// HotbarHud 의 접근자는 컴포넌트가 쥔 배열을 그대로 읽으므로, 빌더가 배열을 어긋나게 채워도 접근자끼리는 맞아떨어진다.
    /// 그래서 그림이 실제로 어느 오브젝트에 놓였는지는 계층에서 이름으로 찾아 따로 읽는다.
    /// </summary>
    public sealed class HotbarTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string HoeItemId = "Hoe";
        private const string WateringCanItemId = "WateringCan";
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CarrotSeedsItemId = "CarrotSeeds";
        private const string PumpkinSeedsItemId = "PumpkinSeeds";
        private const string CatnipItemId = "Catnip";
        private const string CatnipCropId = "Catnip";

        // 빈 칸의 아이템 id, 갈린 빈 흙의 작물 id, 도구와 빈 칸의 수량 글자.
        private const string NoItemId = "";
        private const string NoCropId = "";
        private const string NoCountText = "";

        // 새 게임의 씨앗 칸에 보이는 글자, 하나 남은 묶음과 처음 들어온 수확물에 보이는 글자.
        private const string StarterSeedCountText = "6";
        private const string SingleCountText = "1";
        private const string BagFullText = "Bag is full";

        // UI_Hud/Hotbar 아래의 이름. 칸은 Slot0 … Slot11 이고 칸마다 Selection, Icon, Count 가 있다.
        private const string SlotNamePrefix = "Slot";
        private const string SelectionName = "Selection";
        private const string IconName = "Icon";
        private const string CountName = "Count";

        // 새 게임의 가방: 칸 0 괭이, 1 물뿌리개, 2 캣닢 씨앗, 3 당근 씨앗, 4~7 빈 칸.
        private const int CatnipSeedsSlot = 2;
        private const int FirstEmptySlot = 4;
        private const int EmptySlot = 6;

        // 선택을 옮겨 보는 두 칸. 빈 칸도 골라지므로 칸에 든 것과 무관하다 (M11 S6: 호미·물뿌리개 칸의 이름을 뺐다).
        private const int FirstSlot = 0;
        private const int SecondSlot = 1;

        // 고른 칸이 없을 때의 번호. 가방의 칸 번호보다 하나 작은 번호이기도 하다.
        private const int NoSelectedIndex = -1;
        private const int BelowRangeIndex = -1;

        // 심는 저장의 수량: 마지막 씨앗 하나, 나머지 씨앗 여섯. 빈 칸의 수량은 0 이다.
        private const int LastSeedCount = 1;
        private const int StarterSeedCount = 6;
        private const int NoCount = 0;

        // Farm 의 풀밭 (4, 9) 에 서면 닿는 흙은 (5, 10) 하나뿐이다.
        private const int NearCellX = 4;
        private const int NearCellY = 9;
        private const int SoilCellX = 5;
        private const int SoilCellY = 10;

        // 심는 밭 기록의 값: 캣닢은 물 준 날이 2일이면 다 자란다.
        private const int NoGrowthDays = 0;
        private const int CatnipDaysToGrow = 2;
        private const int NotWatered = 0;
        private const int NothingHarvestedToday = 0;

        // 안내가 떠 있는 시간의 이만큼씩 흘린다. 한 번으로는 모자라고 두 번이면 넘는다.
        private const float NoticeStepFraction = 0.6f;

        [UnityTest]
        public IEnumerator Start_NewGame_ShowsStarterKit()
        {
            yield return LoadGameFrozen();
            ItemCatalog catalog = PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>();
            string[] itemIds =
            {
                HoeItemId, WateringCanItemId, CatnipSeedsItemId, CarrotSeedsItemId,
                NoItemId, NoItemId, NoItemId, NoItemId,
                NoItemId, NoItemId, NoItemId, PlayModeTestHelpers.RodItemId,
            };
            string[] countTexts =
            {
                NoCountText, NoCountText, StarterSeedCountText, StarterSeedCountText,
                NoCountText, NoCountText, NoCountText, NoCountText,
                NoCountText, NoCountText, NoCountText, NoCountText,
            };

            Assert.AreEqual(PlayModeTestHelpers.BagSlotCount, Hotbar.SlotCount, "핫바의 칸 수");
            Assert.AreEqual(PlayModeTestHelpers.BagSlotCount, Bag.SlotCount, "가방의 칸 수");
            Assert.AreEqual(NoSelectedIndex, Bag.SelectedIndex, "새 게임은 고른 칸이 없다");

            for (int i = 0; i < PlayModeTestHelpers.BagSlotCount; i++)
            {
                string slot = SlotName(i);
                bool hasItem = itemIds[i].Length > 0;

                // HUD 가 스스로 말하는 값.
                Assert.AreEqual(itemIds[i], Hotbar.GetItemId(i), slot + " 에 보이는 아이템");
                Assert.AreEqual(hasItem, Hotbar.HasIcon(i), slot + " 의 아이콘이 보이는가");
                Assert.AreEqual(countTexts[i], Hotbar.GetCountText(i), slot + " 의 수량 글자");
                Assert.IsFalse(Hotbar.IsSelected(i), slot + " 에 선택 표시가 보인다");

                // 계층에서 직접 읽은 값. 아이콘은 그 칸의 Icon 에, 카탈로그의 그 아이템 그림으로 놓여야 한다.
                Image icon = FindSlotImage(i, IconName);
                Assert.AreEqual(hasItem, icon.enabled, slot + "/" + IconName + " 이 켜져 있는가");
                if (hasItem)
                {
                    Assert.IsTrue(catalog.TryGetItem(itemIds[i], out ItemDefinition item), "카탈로그에 아이템이 없다: " + itemIds[i]);
                    Assert.IsTrue(item.Icon != null, "카탈로그의 아이템에 아이콘이 없다: " + itemIds[i]);
                    Assert.AreEqual(item.Icon, icon.sprite, slot + "/" + IconName + " 의 그림이 카탈로그의 아이콘과 다르다");
                }

                Assert.AreEqual(countTexts[i], FindSlotCount(i).text, slot + "/" + CountName + " 의 글자");
                Assert.IsFalse(FindSlotImage(i, SelectionName).enabled, slot + "/" + SelectionName + " 이 켜져 있다");
                Assert.IsTrue(FindSlotImage(i, null).enabled, slot + " 자신의 그림이 꺼져 있다");
            }
        }

        [UnityTest]
        public IEnumerator HotbarSlotTapped_UnselectedSlot_SelectsIt()
        {
            yield return LoadGameFrozen();

            TapSlot(CatnipSeedsSlot);

            Assert.AreEqual(CatnipSeedsSlot, Bag.SelectedIndex, "탭한 칸이 골라지지 않았다");
            Assert.IsTrue(Bag.SelectedItem != null, "고른 칸의 아이템 정의가 없다");
            Assert.AreEqual(CatnipSeedsItemId, Bag.SelectedItem.Id);
            AssertSelectionShown(CatnipSeedsSlot);
            AssertSelectionShownInHierarchy(CatnipSeedsSlot);
        }

        [UnityTest]
        public IEnumerator HotbarSlotTapped_SelectedSlot_ClearsSelection()
        {
            yield return LoadGameFrozen();
            TapSlot(CatnipSeedsSlot);
            Assert.AreEqual(CatnipSeedsSlot, Bag.SelectedIndex, "첫 탭이 칸을 고르지 않았다");

            TapSlot(CatnipSeedsSlot);

            Assert.AreEqual(NoSelectedIndex, Bag.SelectedIndex, "고른 칸을 다시 탭해도 선택이 풀리지 않았다");
            AssertSelectionShown(NoSelectedIndex);
            AssertSelectionShownInHierarchy(NoSelectedIndex);
        }

        [UnityTest]
        public IEnumerator HotbarSlotTapped_OtherSlot_MovesSelection()
        {
            yield return LoadGameFrozen();
            TapSlot(FirstSlot);
            Assert.AreEqual(FirstSlot, Bag.SelectedIndex, "첫 탭이 칸을 고르지 않았다");

            TapSlot(SecondSlot);

            Assert.AreEqual(SecondSlot, Bag.SelectedIndex, "다른 칸을 탭해도 선택이 옮겨 가지 않았다");
            AssertSelectionShown(SecondSlot);
            AssertSelectionShownInHierarchy(SecondSlot);
        }

        [UnityTest]
        public IEnumerator HotbarSlotTapped_EmptySlot_SelectsWithNoItem()
        {
            yield return LoadGameFrozen();
            Assert.AreEqual(NoItemId, Bag.GetItemId(EmptySlot), "빈 칸이어야 하는 칸에 아이템이 있다");

            TapSlot(EmptySlot);

            // 선택은 번호다. 빈 칸도 골라지고, 고른 아이템만 없다.
            Assert.AreEqual(EmptySlot, Bag.SelectedIndex, "빈 칸이 골라지지 않았다");
            Assert.IsTrue(Bag.SelectedItem == null, "빈 칸을 골랐는데 고른 아이템이 있다");
            Assert.IsTrue(Hotbar.IsSelected(EmptySlot), "빈 칸에 선택 표시가 보이지 않는다");
            AssertSelectionShown(EmptySlot);
        }

        [UnityTest]
        public IEnumerator HotbarSlotTapped_IndexOutOfRange_IsIgnored()
        {
            yield return LoadGameFrozen();

            TapSlot(BelowRangeIndex);
            TapSlot(PlayModeTestHelpers.BagSlotCount);

            // 범위 밖의 번호는 조용히 무시한다. 오류 로그가 나면 테스트 러너가 이 테스트를 실패시킨다 (LogAssert.Expect 가 없다).
            Assert.AreEqual(NoSelectedIndex, Bag.SelectedIndex, "범위 밖의 번호가 선택을 바꿨다");
            AssertSelectionShown(NoSelectedIndex);
            AssertSelectionShownInHierarchy(NoSelectedIndex);
        }

        [UnityTest]
        public IEnumerator Plant_LastSeed_EmptiesSlotAndKeepsSelection()
        {
            var nearCell = new Vector2Int(NearCellX, NearCellY);
            var soilCell = new Vector2Int(SoilCellX, SoilCellY);

            // 갈린 빈 흙 하나와, 캣닢 씨앗만 하나 남은 가방. 앞 두 칸은 비었다 (M11 S6: 호미·물뿌리개를 빼고 씨앗을 칸 2 에 둔다).
            string farm = PlayModeTestHelpers.FarmJson(
                NothingHarvestedToday,
                PlayModeTestHelpers.PlotJson(FarmRegionId, SoilCellX, SoilCellY, NoCropId, NoGrowthDays, NotWatered));
            string bag = PlayModeTestHelpers.InventoryJson(
                NoSelectedIndex,
                PlayModeTestHelpers.SlotJson(NoItemId, NoCount),
                PlayModeTestHelpers.SlotJson(NoItemId, NoCount),
                PlayModeTestHelpers.SlotJson(CatnipSeedsItemId, LastSeedCount),
                PlayModeTestHelpers.SlotJson(CarrotSeedsItemId, StarterSeedCount),
                PlayModeTestHelpers.SlotJson(PumpkinSeedsItemId, StarterSeedCount));
            yield return LoadGameWithFarm(true, FarmRegionId, nearCell, farm, bag);
            Assert.AreEqual(nearCell, PlayerCell, "고양이가 심은 칸에 놓이지 않았다");

            SelectItem(CatnipSeedsItemId);
            Assert.AreEqual(CatnipSeedsSlot, Bag.SelectedIndex, "캣닢 씨앗이 칸 2 에 있지 않다");
            Assert.AreEqual(SingleCountText, Hotbar.GetCountText(CatnipSeedsSlot), "하나 남은 씨앗의 수량 글자");

            Assert.IsTrue(UseCell(soilCell), "닿는 칸에 심는 동작이 받아들여지지 않았다");

            Assert.AreEqual(CatnipCropId, PlotAt(FarmRegionId, soilCell).CropId, "씨앗이 심기지 않았다");
            Assert.AreEqual(NoItemId, Bag.GetItemId(CatnipSeedsSlot), "마지막 씨앗을 쓴 칸이 비지 않았다");
            Assert.AreEqual(NoCount, Bag.GetCount(CatnipSeedsSlot), "마지막 씨앗을 쓴 칸의 수량");
            Assert.AreEqual(CatnipSeedsSlot, Bag.SelectedIndex, "씨앗이 떨어져도 선택은 그 칸에 남는다");

            // 핫바: 빈 칸으로 그려지고 선택 표시만 남는다.
            Assert.AreEqual(NoItemId, Hotbar.GetItemId(CatnipSeedsSlot), "핫바의 칸에 아이템이 남아 있다");
            Assert.IsFalse(Hotbar.HasIcon(CatnipSeedsSlot), "빈 칸에 아이콘이 보인다");
            Assert.AreEqual(NoCountText, Hotbar.GetCountText(CatnipSeedsSlot), "빈 칸에 수량 글자가 남아 있다");
            Assert.IsTrue(Hotbar.IsSelected(CatnipSeedsSlot), "빈 칸의 선택 표시가 사라졌다");
        }

        [UnityTest]
        public IEnumerator Harvest_IntoEmptySlot_ShowsIconAndCount()
        {
            var nearCell = new Vector2Int(NearCellX, NearCellY);
            var soilCell = new Vector2Int(SoilCellX, SoilCellY);

            // 다 자란 캣닢 하나와 시작 물품 (inventory 섹션을 쓰지 않는다).
            string farm = PlayModeTestHelpers.FarmJson(
                NothingHarvestedToday,
                PlayModeTestHelpers.PlotJson(FarmRegionId, SoilCellX, SoilCellY, CatnipCropId, CatnipDaysToGrow, NotWatered));
            yield return LoadGameWithFarm(true, FarmRegionId, nearCell, farm, null);
            Assert.AreEqual(nearCell, PlayerCell, "고양이가 심은 칸에 놓이지 않았다");
            Assert.AreEqual(NoItemId, Hotbar.GetItemId(FirstEmptySlot), "수확하기 전에 칸 4 가 비어 있지 않다");
            Assert.IsFalse(Hotbar.HasIcon(FirstEmptySlot), "수확하기 전에 칸 4 에 아이콘이 보인다");

            // 다 자란 칸은 고른 것이 없어도 수확이다.
            Assert.IsTrue(UseCell(soilCell), "닿는 칸의 수확 동작이 받아들여지지 않았다");

            // 첫 수확물은 번호가 가장 낮은 빈 칸(4)에 놓인다. 쌓이는 아이템은 하나여도 수량을 보인다.
            Assert.AreEqual(CatnipItemId, Hotbar.GetItemId(FirstEmptySlot), "수확물이 칸 4 에 보이지 않는다");
            Assert.IsTrue(Hotbar.HasIcon(FirstEmptySlot), "수확물의 아이콘이 보이지 않는다");
            Assert.AreEqual(SingleCountText, Hotbar.GetCountText(FirstEmptySlot), "수확물의 수량 글자");
        }

        [UnityTest]
        public IEnumerator Notice_InventoryFull_StaysForNoticeSecondsThenHides()
        {
            yield return LoadGameFrozen();
            Assert.IsFalse(Notice.IsVisible, "안내가 처음부터 떠 있다");
            float noticeSeconds = PlayModeTestHelpers.FindLoadedAsset<GameSettings>().NoticeSeconds;
            float step = noticeSeconds * NoticeStepFraction;
            EventBus bus = Services.Get<EventBus>();

            // 아래 다섯 걸음은 프레임을 넘기지 않고 잇달아 한다. 사이에 Update 가 끼면 흐른 시간이 달라진다.
            bus.Publish(new InventoryFull());
            Assert.IsTrue(Notice.IsVisible, "가방이 가득 찼다는 안내가 뜨지 않았다");
            Assert.AreEqual(BagFullText, Notice.Text);

            Notice.Advance(step);
            Assert.IsTrue(Notice.IsVisible, "안내가 정해진 시간보다 일찍 사라졌다");

            // 떠 있는 중에 다시 오면 처음부터 다시 잰다. 다시 재지 않으면 다음 걸음에서 꺼진다.
            bus.Publish(new InventoryFull());
            Notice.Advance(step);
            Assert.IsTrue(Notice.IsVisible, "떠 있는 중에 다시 온 안내가 시간을 다시 재지 않았다");

            Notice.Advance(step);
            Assert.IsFalse(Notice.IsVisible, "안내가 정해진 시간이 지나도 사라지지 않았다");

            // Update 의 경로. [정지] 에서도 실제 시간으로 사라진다.
            bus.Publish(new InventoryFull());
            Assert.IsTrue(Notice.IsVisible, "사라진 뒤에 다시 온 안내가 뜨지 않았다");
            yield return PlayModeTestHelpers.WaitUntil(() => !Notice.IsVisible, "[정지] 에서도 안내가 실제 시간으로 사라짐");
        }

        private static string SlotName(int index)
        {
            return SlotNamePrefix + index.ToString(CultureInfo.InvariantCulture);
        }

        // UI_Hud/Hotbar/Panel/Slot<index> 를 (M10c S5 에 칸이 펼친 판 아래로 갔다), childName 을 주면 그 아래의 자식을 이름으로 찾는다. HotbarHud 가 쥔 배열을 거치지 않는다.
        private static Transform FindSlotPart(int index, string childName)
        {
            GameObject canvas = GameObject.Find(HudCanvasName);
            Assert.IsTrue(canvas != null, "게임 씬에 캔버스가 없다: " + HudCanvasName);
            Transform bar = canvas.transform.Find(HotbarName);
            Assert.IsTrue(bar != null, HudCanvasName + " 아래에 없다: " + HotbarName);

            string path = childName == null ? SlotName(index) : SlotName(index) + "/" + childName;
            Transform part = bar.Find(HotbarPanelName + "/" + path);
            Assert.IsTrue(part != null, HotbarName + " 아래에 없다: " + path);
            return part;
        }

        // childName 이 null 이면 칸 자신의 Image 다.
        private static Image FindSlotImage(int index, string childName)
        {
            Transform part = FindSlotPart(index, childName);
            string path = childName == null ? SlotName(index) : SlotName(index) + "/" + childName;
            Assert.IsTrue(part.TryGetComponent(out Image image), path + " 에 Image 가 없다");
            return image;
        }

        private static TMP_Text FindSlotCount(int index)
        {
            Transform part = FindSlotPart(index, CountName);
            Assert.IsTrue(part.TryGetComponent(out TMP_Text text), SlotName(index) + "/" + CountName + " 에 글자가 없다");
            return text;
        }

        // HUD 의 접근자로 본다: 선택 표시가 expectedIndex 의 칸에만 보인다. NoSelectedIndex 면 어느 칸에도 없다.
        private void AssertSelectionShown(int expectedIndex)
        {
            for (int i = 0; i < Hotbar.SlotCount; i++)
            {
                Assert.AreEqual(i == expectedIndex, Hotbar.IsSelected(i), SlotName(i) + " 의 선택 표시");
            }
        }

        // 계층에서 직접 본다: Selection 은 expectedIndex 의 칸에서만 켜져 있고, 칸 자신의 그림은 전부 켜져 있다.
        // 빌더가 선택 표시의 자리에 칸 자신의 Image 를 넣었다면 칸의 그림이 꺼진다.
        private static void AssertSelectionShownInHierarchy(int expectedIndex)
        {
            for (int i = 0; i < PlayModeTestHelpers.BagSlotCount; i++)
            {
                string slot = SlotName(i);
                Assert.AreEqual(
                    i == expectedIndex, FindSlotImage(i, SelectionName).enabled, slot + "/" + SelectionName + " 이 켜져 있는가");
                Assert.IsTrue(FindSlotImage(i, null).enabled, slot + " 자신의 그림이 꺼져 있다");
            }
        }
    }
}
