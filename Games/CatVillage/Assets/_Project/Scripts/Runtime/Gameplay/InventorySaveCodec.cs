using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 가방 모델과 "inventory" 섹션의 DTO 를 오가는 순수 함수. 상태가 없고, 복원 검증을 전부 여기서 한다.
    /// 아이템의 최대 묶음은 델리게이트로 받는다 (에셋을 모른다).
    /// </summary>
    public static class InventorySaveCodec
    {
        /// <summary>괭이와 물뿌리개가 아이템이던 마지막 섹션 버전 (M11 에서 없앴다. §9 171). 이 버전까지의 저장은 그 두 아이템의 칸을 비워 읽는다.</summary>
        public const int LastVersionWithFarmTools = 2;

        // 없앤 두 도구의 아이템 id. 저장 파일에 적힌 글자라 바꾸지 않고, 새 아이템의 id 로 다시 쓰지도 않는다.
        private const string RetiredHoeId = "Hoe";
        private const string RetiredWateringCanId = "WateringCan";

        /// <summary>모든 칸을 빈 칸까지 번호 순서로 담는다.</summary>
        public static InventorySaveData Capture(Inventory inventory)
        {
            if (inventory == null)
            {
                throw new ArgumentNullException(nameof(inventory));
            }

            int slotCount = inventory.SlotCount;
            var slots = new List<InventorySlotSaveData>(slotCount);
            for (int i = 0; i < slotCount; i++)
            {
                slots.Add(new InventorySlotSaveData(inventory.GetItemId(i), inventory.GetCount(i)));
            }

            return new InventorySaveData(slots, inventory.SelectedIndex);
        }

        /// <summary>M11 에서 없앤 밭 도구(괭이, 물뿌리개)의 아이템 id 면 true. 이 id 는 새 아이템에 다시 쓰지 않는다 (옛 저장의 그 칸을 비우기 때문이다).</summary>
        public static bool IsRetiredFarmTool(string itemId)
        {
            return itemId == RetiredHoeId || itemId == RetiredWateringCanId;
        }

        /// <summary>
        /// target 은 방금 만든 빈 가방이다. 검증을 통과한 값만 넣고, 고치거나 버린 곳의 수를 돌려준다.
        /// maxStackOf 는 아이템 id → 최대 묶음이고, 0 이하면 모르는 아이템이다. 던졌다면 target 을 건드리지 않은 것이다.
        /// version 은 그 섹션이 적힌 버전이다. LastVersionWithFarmTools 까지의 저장은 괭이와 물뿌리개의 칸만 비워 읽는다:
        /// 다른 칸을 당기지 않고, 고친 곳으로 세지 않는다 (옮김이지 손상이 아니다). 고른 칸이 그렇게 비워진 칸이면 고른 것이 없는 상태로 읽는다
        /// (새 게임과 같다. 빈 칸을 고른 채로 두면 다음에 그 칸에 들어온 아이템이 고르지 않았는데 든 것이 된다). 다른 칸을 골랐으면 그 번호 그대로다.
        /// </summary>
        public static int Restore(InventorySaveData data, Inventory target, Func<string, int> maxStackOf, int version)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            if (maxStackOf == null)
            {
                throw new ArgumentNullException(nameof(maxStackOf));
            }

            Validate(data);

            List<InventorySlotSaveData> slots = data.Slots;
            bool hadFarmTools = version <= LastVersionWithFarmTools;
            bool isSelectionRetired = false;
            int adjusted = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                InventorySlotSaveData saved = slots[i];
                if (string.IsNullOrEmpty(saved.ItemId))
                {
                    continue;
                }

                // 없앤 도구의 칸은 빈 칸으로 읽는다. 카탈로그가 모르는 아이템이 되기 전에 여기서 거른다 (경고 없이, 고친 곳으로 세지 않고).
                if (hadFarmTools && IsRetiredFarmTool(saved.ItemId))
                {
                    isSelectionRetired |= i == data.SelectedIndex;
                    continue;
                }

                // 가방 칸 수가 줄었다. 넘치는 칸의 아이템은 버린다.
                if (i >= target.SlotCount)
                {
                    adjusted++;
                    continue;
                }

                // 사라진 아이템의 칸은 비워 둔다.
                int maxStack = maxStackOf(saved.ItemId);
                if (maxStack <= 0)
                {
                    adjusted++;
                    continue;
                }

                int count = saved.Count;
                if (count > maxStack)
                {
                    count = maxStack;
                    adjusted++;
                }

                target.SetSlot(i, saved.ItemId, count);
            }

            int selectedIndex = data.SelectedIndex;
            if (isSelectionRetired)
            {
                // 들고 있던 도구가 사라졌다. 빈 칸을 고른 채로 두지 않고 빈손으로 읽는다 (옮김이라 고친 곳으로 세지 않는다).
                selectedIndex = Inventory.NoSelection;
            }
            else if (selectedIndex >= target.SlotCount)
            {
                selectedIndex = Inventory.NoSelection;
                adjusted++;
            }

            target.SetSelection(selectedIndex);
            return adjusted;
        }

        // 이 섹션의 주인이 스스로는 쓰지 않는 값을 찾는다. 가방 칸 수를 넘는 칸까지 전부 본다. 아무것도 바꾸지 않는다.
        private static void Validate(InventorySaveData data)
        {
            if (data == null)
            {
                throw new InvalidDataException("inventory 섹션이 비어 있다");
            }

            List<InventorySlotSaveData> slots = data.Slots;

            // 주인은 언제나 칸 수만큼 쓴다. 목록의 타입이 어긋난 파일도 빈 목록으로 읽혀 여기서 걸린다.
            if (slots == null || slots.Count == 0)
            {
                throw new InvalidDataException("inventory 섹션에 칸이 없다");
            }

            if (data.SelectedIndex < Inventory.NoSelection)
            {
                throw new InvalidDataException("inventory 섹션의 고른 칸이 -1 보다 작다: " + Text(data.SelectedIndex));
            }

            for (int i = 0; i < slots.Count; i++)
            {
                InventorySlotSaveData saved = slots[i];
                if (saved == null)
                {
                    throw new InvalidDataException("inventory 섹션의 칸이 비어 있다: 칸 " + Text(i));
                }

                if (saved.Count < 0)
                {
                    throw new InvalidDataException("inventory 섹션의 수량이 음수다: 칸 " + Text(i) + ", 값 " + Text(saved.Count));
                }

                // 배열의 원소가 객체가 아니었으면 문자열 필드가 빈 문자열이 아니라 null 로 읽힌다. 둘을 같게 본다.
                bool isEmptyId = string.IsNullOrEmpty(saved.ItemId);
                if (isEmptyId && saved.Count != 0)
                {
                    throw new InvalidDataException("inventory 섹션에 아이템 없이 수량만 있다: 칸 " + Text(i) + ", 값 " + Text(saved.Count));
                }

                if (!isEmptyId && saved.Count == 0)
                {
                    throw new InvalidDataException("inventory 섹션에 수량이 0 인 아이템이 있다: 칸 " + Text(i) + ", 아이템 " + saved.ItemId);
                }
            }
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
