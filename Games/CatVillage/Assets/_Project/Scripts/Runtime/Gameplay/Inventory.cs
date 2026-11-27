using System;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 가방 = 핫바. 칸마다 아이템 id 와 수량을 갖고, 고른 칸은 하나다. 선택은 번호일 뿐이라 빈 칸도 고를 수 있다.
    /// 아이템의 최대 묶음은 부르는 쪽이 넘긴다 (에셋을 모른다). 생성자 뒤로는 할당이 없다.
    /// </summary>
    public sealed class Inventory
    {
        /// <summary>고른 칸이 없을 때의 SelectedIndex.</summary>
        public const int NoSelection = -1;

        // 빈 칸은 (빈 문자열, 0) 이다. null 을 넣지 않는다.
        private readonly string[] _itemIds;
        private readonly int[] _counts;

        private int _selectedIndex = NoSelection;

        public Inventory(int slotCount)
        {
            if (slotCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(slotCount));
            }

            _itemIds = new string[slotCount];
            _counts = new int[slotCount];
            for (int i = 0; i < slotCount; i++)
            {
                _itemIds[i] = string.Empty;
            }
        }

        public int SlotCount => _itemIds.Length;

        /// <summary>고른 칸의 번호. 없으면 NoSelection.</summary>
        public int SelectedIndex => _selectedIndex;

        /// <summary>고른 칸의 아이템 id. 고른 칸이 없거나 비었으면 빈 문자열.</summary>
        public string SelectedItemId => _selectedIndex == NoSelection ? string.Empty : _itemIds[_selectedIndex];

        /// <summary>그 칸의 아이템 id. 빈 칸은 빈 문자열이다 (null 을 돌려주지 않는다).</summary>
        public string GetItemId(int index)
        {
            RequireSlot(index);
            return _itemIds[index];
        }

        /// <summary>그 칸의 수량. 빈 칸은 0.</summary>
        public int GetCount(int index)
        {
            RequireSlot(index);
            return _counts[index];
        }

        /// <summary>모든 칸에 든 그 아이템의 합. id 가 null 이거나 비었으면 0.</summary>
        public int CountOf(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return 0;
            }

            long total = 0L;
            for (int i = 0; i < _itemIds.Length; i++)
            {
                if (_itemIds[i] == itemId)
                {
                    total += _counts[i];
                }
            }

            return (int)Math.Min(total, int.MaxValue);
        }

        /// <summary>
        /// count 개가 전부 들어갈 자리가 있으면 true. 같은 아이템의 묶음에 남은 자리와 빈 칸을 센다.
        /// 아무것도 바꾸지 않고 할당이 없다.
        /// </summary>
        public bool CanAdd(string itemId, int count, int maxStack)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                throw new ArgumentException("itemId 가 비어 있다", nameof(itemId));
            }

            if (count < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            if (maxStack < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxStack));
            }

            // 칸마다 최대 묶음만큼 더하므로 int 로는 넘칠 수 있다.
            long room = 0L;
            for (int i = 0; i < _itemIds.Length; i++)
            {
                if (_itemIds[i] == itemId)
                {
                    room += Math.Max(0, maxStack - _counts[i]);
                }
                else if (_counts[i] == 0)
                {
                    room += maxStack;
                }

                if (room >= count)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// count 개를 넣을 때 빈 칸을 하나라도 새로 쓰면 true. 같은 아이템의 묶음에 남은 자리에 전부 들어가면 false 다 (TryAdd 가 묶음부터 채운다).
        /// 빈 칸이 실제로 있는지는 보지 않는다 (그것은 CanAdd 가 답한다). 아무것도 바꾸지 않고 할당이 없다.
        /// </summary>
        public bool NeedsNewSlot(string itemId, int count, int maxStack)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                throw new ArgumentException("itemId 가 비어 있다", nameof(itemId));
            }

            if (count < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            if (maxStack < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxStack));
            }

            // 칸마다 최대 묶음만큼 더하므로 int 로는 넘칠 수 있다.
            long stackRoom = 0L;
            for (int i = 0; i < _itemIds.Length; i++)
            {
                if (_itemIds[i] == itemId)
                {
                    stackRoom += Math.Max(0, maxStack - _counts[i]);
                    if (stackRoom >= count)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// 전부 들어갈 때만 넣는다 (전부 아니면 전무).
        /// 같은 아이템의 묶음을 번호가 낮은 칸부터 채우고, 남으면 번호가 낮은 빈 칸부터 놓는다.
        /// </summary>
        public bool TryAdd(string itemId, int count, int maxStack)
        {
            if (!CanAdd(itemId, count, maxStack))
            {
                return false;
            }

            int left = count;
            for (int i = 0; i < _itemIds.Length && left > 0; i++)
            {
                if (_itemIds[i] == itemId && _counts[i] < maxStack)
                {
                    int put = Math.Min(left, maxStack - _counts[i]);
                    _counts[i] += put;
                    left -= put;
                }
            }

            for (int i = 0; i < _itemIds.Length && left > 0; i++)
            {
                if (_counts[i] == 0)
                {
                    int put = Math.Min(left, maxStack);
                    _itemIds[i] = itemId;
                    _counts[i] = put;
                    left -= put;
                }
            }

            return true;
        }

        /// <summary>그 칸에 count 개 이상 있을 때만 뺀다. 0 이 되면 빈 칸이 된다. 선택은 건드리지 않는다.</summary>
        public bool TryRemoveAt(int index, int count)
        {
            RequireSlot(index);
            if (count < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            if (_counts[index] < count)
            {
                return false;
            }

            _counts[index] -= count;
            if (_counts[index] == 0)
            {
                _itemIds[index] = string.Empty;
            }

            return true;
        }

        /// <summary>고른 칸이면 선택을 풀고, 아니면 그 칸을 고른다. 빈 칸도 고를 수 있다.</summary>
        public void ToggleSelection(int index)
        {
            RequireSlot(index);
            _selectedIndex = _selectedIndex == index ? NoSelection : index;
        }

        /// <summary>
        /// 복원용. 칸의 내용을 그대로 정한다. 빈 id 와 수량 0 은 함께여야 한다.
        /// 모르는 id 나 최대 묶음은 부르는 쪽이 본다.
        /// </summary>
        public void SetSlot(int index, string itemId, int count)
        {
            RequireSlot(index);
            bool isEmptyId = string.IsNullOrEmpty(itemId);
            if (count < 0 || isEmptyId != (count == 0))
            {
                throw new ArgumentException("아이템 id 와 수량이 어긋난다", nameof(count));
            }

            _itemIds[index] = isEmptyId ? string.Empty : itemId;
            _counts[index] = count;
        }

        /// <summary>복원용. 고른 칸을 정한다. NoSelection 도 받는다.</summary>
        public void SetSelection(int index)
        {
            if (index != NoSelection)
            {
                RequireSlot(index);
            }

            _selectedIndex = index;
        }

        private void RequireSlot(int index)
        {
            if (index < 0 || index >= _itemIds.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
        }
    }
}
