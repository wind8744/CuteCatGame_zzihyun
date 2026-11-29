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

        /// <summary>
        /// 여러 아이템을 빼고 한 아이템을 넣는다. 전부 아니면 전무다: 뺄 것이 하나라도 모자라거나, 뺀 뒤의 가방에 넣을 자리가 없으면
        /// false 를 돌려주고 어느 칸도 바뀌지 않는다. 뺄 것은 줄마다 번호가 낮은 칸부터 가져간다 (고른 칸과 무관하다).
        /// 넣을 자리는 같은 아이템의 묶음에 남은 자리, 빈 칸, 그리고 빼면서 통째로 비는 칸이다. 선택은 건드리지 않는다. 할당이 없다.
        /// 앞의 lineCount 줄만 본다. 배열이 null 이면 ArgumentNullException. lineCount 가 1 보다 작거나 배열보다 길면,
        /// addCount 나 addMaxStack 이 1 보다 작으면 ArgumentOutOfRangeException. 줄의 id 가 비었거나, 수가 1 보다 작거나,
        /// 같은 id 가 두 줄에 있거나, addId 가 비었거나 줄의 id 와 같으면 ArgumentException.
        /// </summary>
        public bool TryExchange(string[] removeIds, int[] removeCounts, int lineCount, string addId, int addCount, int addMaxStack)
        {
            RequireExchange(removeIds, removeCounts, lineCount, addId, addCount, addMaxStack);

            // 뺄 것이 하나라도 모자라면 아무것도 바꾸지 않는다.
            for (int k = 0; k < lineCount; k++)
            {
                if (CountOf(removeIds[k]) < removeCounts[k])
                {
                    return false;
                }
            }

            // 뺀 뒤의 가방에 넣을 자리를 센다. 칸마다 최대 묶음만큼 더하므로 int 로는 넘칠 수 있다.
            long room = 0L;
            for (int i = 0; i < _itemIds.Length; i++)
            {
                if (_itemIds[i] == addId)
                {
                    room += Math.Max(0, addMaxStack - _counts[i]);
                }
                else if (_counts[i] == 0)
                {
                    room += addMaxStack;
                }
            }

            // 통째로 빠지는 칸만 자리다. 일부만 빠지는 칸은 그 아이템이 남는다.
            int freed = 0;
            for (int k = 0; k < lineCount; k++)
            {
                int remaining = removeCounts[k];
                for (int i = 0; i < _itemIds.Length && remaining > 0; i++)
                {
                    if (_itemIds[i] != removeIds[k])
                    {
                        continue;
                    }

                    int take = Math.Min(_counts[i], remaining);
                    remaining -= take;
                    if (take == _counts[i])
                    {
                        freed++;
                    }
                }
            }

            room += (long)freed * addMaxStack;
            if (room < addCount)
            {
                return false;
            }

            // 여기부터 바꾼다. 위에서 센 것과 같은 걸음으로 뺀다.
            for (int k = 0; k < lineCount; k++)
            {
                int remaining = removeCounts[k];
                for (int i = 0; i < _itemIds.Length && remaining > 0; i++)
                {
                    if (_itemIds[i] != removeIds[k])
                    {
                        continue;
                    }

                    int take = Math.Min(_counts[i], remaining);
                    remaining -= take;
                    _counts[i] -= take;
                    if (_counts[i] == 0)
                    {
                        _itemIds[i] = string.Empty;
                    }
                }
            }

            // 자리를 위에서 확인했으므로 반드시 들어간다.
            TryAdd(addId, addCount, addMaxStack);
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

        // TryExchange 의 인자 검증. 던질 때는 어느 칸도 바뀌기 전이다.
        private static void RequireExchange(string[] removeIds, int[] removeCounts, int lineCount, string addId, int addCount, int addMaxStack)
        {
            if (removeIds == null)
            {
                throw new ArgumentNullException(nameof(removeIds));
            }

            if (removeCounts == null)
            {
                throw new ArgumentNullException(nameof(removeCounts));
            }

            if (lineCount < 1 || lineCount > removeIds.Length || lineCount > removeCounts.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(lineCount));
            }

            if (addCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(addCount));
            }

            if (addMaxStack < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(addMaxStack));
            }

            if (string.IsNullOrEmpty(addId))
            {
                throw new ArgumentException("addId 가 비어 있다", nameof(addId));
            }

            for (int k = 0; k < lineCount; k++)
            {
                if (string.IsNullOrEmpty(removeIds[k]))
                {
                    throw new ArgumentException("뺄 줄의 id 가 비어 있다", nameof(removeIds));
                }

                if (removeCounts[k] < 1)
                {
                    throw new ArgumentException("뺄 줄의 수가 1 보다 작다", nameof(removeCounts));
                }

                if (removeIds[k] == addId)
                {
                    throw new ArgumentException("넣을 아이템이 뺄 줄에도 있다", nameof(addId));
                }

                for (int j = 0; j < k; j++)
                {
                    if (removeIds[j] == removeIds[k])
                    {
                        throw new ArgumentException("같은 id 가 두 줄에 있다", nameof(removeIds));
                    }
                }
            }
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
