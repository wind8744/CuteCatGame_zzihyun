using System;
using System.Collections.Generic;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 도감의 장부. 칸이 있는 아이템 가운데 얻은 것과, 칸이 있는 (주민, 선물) 쌍 가운데 알아낸 것을 기록한 순서로 갖는다.
    /// 분류를 다 채워 받을 자격을 얻은 기념 가구도 적는다 (S18): 뒤에 그 분류에 칸이 늘어도 이미 얻은 자격은 남는다.
    /// 기록은 늘기만 한다 (지우는 길이 없다). 칸이 없는 것은 기록되지 않는다. 엔진의 오브젝트나 에셋을 모른다.
    /// </summary>
    public sealed class AlmanacLedger
    {
        // 칸이 있는 것. 만든 뒤로는 바뀌지 않는다.
        private readonly HashSet<string> _trackedItems = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, HashSet<string>> _trackedGifts =
            new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        private readonly int _trackedGiftCount;

        // 기록한 것. 집합은 "이미 있는가"를, 목록은 기록한 순서를 답한다.
        private readonly HashSet<string> _items = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<string> _itemOrder = new List<string>();

        // 주민마다의 집합은 생성자에서 미리 만들어 둔다 (기록할 때 새로 만들지 않는다).
        private readonly Dictionary<string, HashSet<string>> _gifts =
            new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        private readonly List<string> _giftResidentOrder = new List<string>();
        private readonly List<string> _giftItemOrder = new List<string>();

        // 분류의 기념 가구 (표에 있는 것) 와, 그 가운데 받을 자격을 얻은 것.
        private readonly HashSet<string> _trackedTrophies = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _earned = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<string> _earnedOrder = new List<string>();

        /// <summary>기념 가구가 없는 장부. 인자는 네 인자의 생성자와 같다.</summary>
        public AlmanacLedger(string[] trackedItemIds, string[] giftResidentIds, string[] giftItemIds)
            : this(trackedItemIds, giftResidentIds, giftItemIds, Array.Empty<string>())
        {
        }

        /// <summary>
        /// trackedItemIds 는 도감의 칸이 있는 아이템, giftResidentIds[i]·giftItemIds[i] 는 칸이 있는 선물의 쌍, trophyIds 는 분류의 기념 가구다.
        /// null 인자는 ArgumentNullException, null·빈 id 와 길이가 다른 쌍 배열과 겹치는 id·쌍은 ArgumentException.
        /// </summary>
        public AlmanacLedger(string[] trackedItemIds, string[] giftResidentIds, string[] giftItemIds, string[] trophyIds)
        {
            if (trophyIds == null)
            {
                throw new ArgumentNullException(nameof(trophyIds));
            }

            if (trackedItemIds == null)
            {
                throw new ArgumentNullException(nameof(trackedItemIds));
            }

            if (giftResidentIds == null)
            {
                throw new ArgumentNullException(nameof(giftResidentIds));
            }

            if (giftItemIds == null)
            {
                throw new ArgumentNullException(nameof(giftItemIds));
            }

            if (giftResidentIds.Length != giftItemIds.Length)
            {
                throw new ArgumentException("선물의 두 배열의 길이가 다르다", nameof(giftItemIds));
            }

            for (int i = 0; i < trackedItemIds.Length; i++)
            {
                string itemId = trackedItemIds[i];
                if (string.IsNullOrEmpty(itemId))
                {
                    throw new ArgumentException("아이템의 id 가 비어 있다", nameof(trackedItemIds));
                }

                if (!_trackedItems.Add(itemId))
                {
                    throw new ArgumentException("아이템의 id 가 겹친다: " + itemId, nameof(trackedItemIds));
                }
            }

            for (int i = 0; i < giftResidentIds.Length; i++)
            {
                string residentId = giftResidentIds[i];
                string itemId = giftItemIds[i];
                if (string.IsNullOrEmpty(residentId))
                {
                    throw new ArgumentException("선물의 주민 id 가 비어 있다", nameof(giftResidentIds));
                }

                if (string.IsNullOrEmpty(itemId))
                {
                    throw new ArgumentException("선물의 아이템 id 가 비어 있다", nameof(giftItemIds));
                }

                if (!_trackedGifts.TryGetValue(residentId, out HashSet<string> tracked))
                {
                    tracked = new HashSet<string>(StringComparer.Ordinal);
                    _trackedGifts.Add(residentId, tracked);
                    _gifts.Add(residentId, new HashSet<string>(StringComparer.Ordinal));
                }

                if (!tracked.Add(itemId))
                {
                    throw new ArgumentException("선물의 쌍이 겹친다: " + residentId + ", " + itemId, nameof(giftItemIds));
                }
            }

            _trackedGiftCount = giftResidentIds.Length;
            for (int i = 0; i < trophyIds.Length; i++)
            {
                string trophyId = trophyIds[i];
                if (string.IsNullOrEmpty(trophyId))
                {
                    throw new ArgumentException("기념 가구의 id 가 비어 있다", nameof(trophyIds));
                }

                if (!_trackedTrophies.Add(trophyId))
                {
                    throw new ArgumentException("기념 가구의 id 가 겹친다: " + trophyId, nameof(trophyIds));
                }
            }
        }

        /// <summary>칸이 있는 아이템의 수.</summary>
        public int TrackedItemCount => _trackedItems.Count;

        /// <summary>칸이 있는 선물의 쌍의 수.</summary>
        public int TrackedGiftCount => _trackedGiftCount;

        /// <summary>기록한 아이템의 수.</summary>
        public int ItemCount => _itemOrder.Count;

        /// <summary>기록한 선물의 쌍의 수.</summary>
        public int GiftCount => _giftItemOrder.Count;

        /// <summary>받을 자격을 얻은 기념 가구의 수.</summary>
        public int EarnedCount => _earnedOrder.Count;

        /// <summary>그 아이템에 도감의 칸이 있으면 true. null·빈 글자는 false.</summary>
        public bool IsTrackedItem(string itemId)
        {
            return !string.IsNullOrEmpty(itemId) && _trackedItems.Contains(itemId);
        }

        /// <summary>그 (주민, 선물) 쌍에 도감의 칸이 있으면 true. null·빈 글자는 false.</summary>
        public bool IsTrackedGift(string residentId, string itemId)
        {
            if (string.IsNullOrEmpty(residentId) || string.IsNullOrEmpty(itemId))
            {
                return false;
            }

            return _trackedGifts.TryGetValue(residentId, out HashSet<string> tracked) && tracked.Contains(itemId);
        }

        /// <summary>처음 기록했으면 true. 이미 있거나 칸이 없는 id 거나 null·빈 글자면 false (던지지 않는다). 이미 있는 것에는 할당이 없다.</summary>
        public bool MarkItem(string itemId)
        {
            if (!IsTrackedItem(itemId) || !_items.Add(itemId))
            {
                return false;
            }

            _itemOrder.Add(itemId);
            return true;
        }

        /// <summary>그 아이템을 기록했으면 true. 할당이 없다.</summary>
        public bool HasItem(string itemId)
        {
            return !string.IsNullOrEmpty(itemId) && _items.Contains(itemId);
        }

        /// <summary>index 번째로 기록한 아이템의 id. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public string GetItemId(int index)
        {
            if (index < 0 || index >= _itemOrder.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _itemOrder[index];
        }

        /// <summary>처음 기록했으면 true. 이미 있거나 칸이 없는 쌍이거나 null·빈 글자면 false (던지지 않는다). 이미 있는 것에는 할당이 없다.</summary>
        public bool MarkGift(string residentId, string itemId)
        {
            if (!IsTrackedGift(residentId, itemId) || !_gifts[residentId].Add(itemId))
            {
                return false;
            }

            _giftResidentOrder.Add(residentId);
            _giftItemOrder.Add(itemId);
            return true;
        }

        /// <summary>그 (주민, 선물) 쌍을 기록했으면 true. 할당이 없다.</summary>
        public bool HasGift(string residentId, string itemId)
        {
            if (string.IsNullOrEmpty(residentId) || string.IsNullOrEmpty(itemId))
            {
                return false;
            }

            return _gifts.TryGetValue(residentId, out HashSet<string> known) && known.Contains(itemId);
        }

        /// <summary>index 번째로 기록한 선물의 주민 id. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public string GetGiftResidentId(int index)
        {
            if (index < 0 || index >= _giftResidentOrder.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _giftResidentOrder[index];
        }

        /// <summary>index 번째로 기록한 선물의 아이템 id. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public string GetGiftItemId(int index)
        {
            if (index < 0 || index >= _giftItemOrder.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _giftItemOrder[index];
        }

        /// <summary>그 주민의 알아낸 선물의 수. 모르는 주민과 null·빈 글자는 0.</summary>
        public int CountGifts(string residentId)
        {
            if (string.IsNullOrEmpty(residentId))
            {
                return 0;
            }

            return _gifts.TryGetValue(residentId, out HashSet<string> known) ? known.Count : 0;
        }

        /// <summary>그 아이템이 어느 분류의 기념 가구면 true. null·빈 글자는 false.</summary>
        public bool IsTrackedTrophy(string trophyId)
        {
            return !string.IsNullOrEmpty(trophyId) && _trackedTrophies.Contains(trophyId);
        }

        /// <summary>그 기념 가구를 받을 자격을 처음 적었으면 true. 이미 있거나 표에 없는 id 거나 null·빈 글자면 false (던지지 않는다). 이미 있는 것에는 할당이 없다.</summary>
        public bool MarkEarned(string trophyId)
        {
            if (!IsTrackedTrophy(trophyId) || !_earned.Add(trophyId))
            {
                return false;
            }

            _earnedOrder.Add(trophyId);
            return true;
        }

        /// <summary>그 기념 가구를 받을 자격을 얻었으면 true. 할당이 없다.</summary>
        public bool HasEarned(string trophyId)
        {
            return !string.IsNullOrEmpty(trophyId) && _earned.Contains(trophyId);
        }

        /// <summary>index 번째로 자격을 얻은 기념 가구의 id. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public string GetEarnedId(int index)
        {
            if (index < 0 || index >= _earnedOrder.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _earnedOrder[index];
        }
    }
}
