using System;
using System.Collections.Generic;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>출하 상자에 든 것 (수확물과 씨앗). 아이템 id 마다 항목 하나다. 넣을 수만 있고, 팔면 전부 비워진다.</summary>
    public sealed class Shipment
    {
        // 하루에 상자에 드는 종류는 대개 몇 가지다. 넘으면 목록이 스스로 늘어난다.
        private const int InitialCapacity = 8;

        // 두 목록은 같은 번호의 항목을 가리킨다. 비울 때 버퍼는 그대로 두고 다시 쓴다.
        private readonly List<string> _itemIds = new List<string>(InitialCapacity);
        private readonly List<int> _counts = new List<int>(InitialCapacity);

        /// <summary>항목(아이템의 종류)의 수.</summary>
        public int EntryCount => _itemIds.Count;

        /// <summary>모든 항목에 든 아이템의 합. int 의 끝에서 멈춘다.</summary>
        public int TotalCount
        {
            get
            {
                long total = 0L;
                for (int i = 0; i < _counts.Count; i++)
                {
                    total += _counts[i];
                }

                return (int)Math.Min(total, int.MaxValue);
            }
        }

        /// <summary>index 번째 항목의 아이템 id. 처음 넣은 순서이고 저장 순서다. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public string GetItemId(int index)
        {
            RequireEntry(index);
            return _itemIds[index];
        }

        /// <summary>index 번째 항목의 수. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetCount(int index)
        {
            RequireEntry(index);
            return _counts[index];
        }

        /// <summary>상자에 든 그 아이템의 수. 없거나 id 가 null 이거나 비었으면 0.</summary>
        public int CountOf(string itemId)
        {
            int index = IndexOf(itemId);
            return index < 0 ? 0 : _counts[index];
        }

        /// <summary>
        /// count 개를 넣는다. 같은 id 의 항목이 있으면 그 수에 더하고(int 의 끝에서 멈춘다) 없으면 끝에 새 항목을 만든다.
        /// id 가 비었으면 ArgumentException, count 가 1 보다 작으면 ArgumentOutOfRangeException.
        /// </summary>
        public void Add(string itemId, int count)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                throw new ArgumentException("itemId 가 비어 있다", nameof(itemId));
            }

            if (count < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            int index = IndexOf(itemId);
            if (index < 0)
            {
                _itemIds.Add(itemId);
                _counts.Add(count);
                return;
            }

            _counts[index] = (int)Math.Min((long)_counts[index] + count, int.MaxValue);
        }

        /// <summary>전부 판다. 값의 합을 돌려주고 비운다. itemCount 는 팔린 아이템의 수다. sellPriceOf 가 0 이하를 주는 아이템은 0 으로 센다.</summary>
        public int SellAll(Func<string, int> sellPriceOf, out int itemCount)
        {
            if (sellPriceOf == null)
            {
                throw new ArgumentNullException(nameof(sellPriceOf));
            }

            // 항목마다 int 의 끝에서 멈춘다. 그래서 long 의 덧셈은 넘치지 않는다.
            long coins = 0L;
            long items = 0L;
            for (int i = 0; i < _itemIds.Count; i++)
            {
                int count = _counts[i];
                int price = sellPriceOf(_itemIds[i]);
                if (price > 0)
                {
                    coins = Math.Min(coins + ((long)price * count), int.MaxValue);
                }

                items = Math.Min(items + count, int.MaxValue);
            }

            // 값을 다 센 뒤에 비운다. 값을 묻다가 던져지면 상자는 그대로다.
            _itemIds.Clear();
            _counts.Clear();
            itemCount = (int)items;
            return (int)coins;
        }

        // 서수 비교로 찾는다. 없거나 id 가 비었으면 -1.
        private int IndexOf(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return -1;
            }

            for (int i = 0; i < _itemIds.Count; i++)
            {
                if (string.Equals(_itemIds[i], itemId, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        private void RequireEntry(int index)
        {
            if (index < 0 || index >= _itemIds.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
        }
    }
}
