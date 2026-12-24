using System;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>의뢰 묶음 하나의 진행: 줄마다 낸 수, 낸 재화, 완수한 날. 가방도 지갑도 에셋도 모른다.</summary>
    public sealed class QuestProgress
    {
        /// <summary>아직 완수하지 않았을 때의 완수한 날짜.</summary>
        public const int NotCompleted = 0;

        private const int NotFound = -1;

        // 나란한 배열 셋. 의뢰의 줄 순서다.
        private readonly string[] _itemIds;
        private readonly int[] _requiredCounts;
        private readonly int[] _deliveredCounts;
        private readonly int _requiredCoins;

        private int _deliveredCoins;
        private int _completedDay = NotCompleted;

        /// <summary>
        /// itemIds 와 requiredCounts 는 같은 길이여야 하고 (아니면 ArgumentException), null 이면 ArgumentNullException.
        /// id 가 비었거나 겹치면 ArgumentException, 필요 수나 재화가 음수면 ArgumentOutOfRangeException. 두 배열은 복사해 둔다.
        /// </summary>
        public QuestProgress(string[] itemIds, int[] requiredCounts, int requiredCoins)
        {
            if (itemIds == null)
            {
                throw new ArgumentNullException(nameof(itemIds));
            }

            if (requiredCounts == null)
            {
                throw new ArgumentNullException(nameof(requiredCounts));
            }

            if (itemIds.Length != requiredCounts.Length)
            {
                throw new ArgumentException("아이템과 필요 수의 길이가 다르다", nameof(requiredCounts));
            }

            if (requiredCoins < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(requiredCoins));
            }

            for (int i = 0; i < itemIds.Length; i++)
            {
                if (string.IsNullOrEmpty(itemIds[i]))
                {
                    throw new ArgumentException("아이템 id 가 비어 있다", nameof(itemIds));
                }

                if (requiredCounts[i] < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(requiredCounts));
                }

                // 줄은 넷 안팎이라 앞의 것을 전부 다시 훑어도 된다.
                for (int earlier = 0; earlier < i; earlier++)
                {
                    if (string.Equals(itemIds[earlier], itemIds[i], StringComparison.Ordinal))
                    {
                        throw new ArgumentException("아이템 id 가 겹친다: " + itemIds[i], nameof(itemIds));
                    }
                }
            }

            _itemIds = (string[])itemIds.Clone();
            _requiredCounts = (int[])requiredCounts.Clone();
            _deliveredCounts = new int[itemIds.Length];
            _requiredCoins = requiredCoins;
        }

        /// <summary>아이템 줄의 수.</summary>
        public int EntryCount => _itemIds.Length;

        /// <summary>필요한 재화.</summary>
        public int RequiredCoins => _requiredCoins;

        /// <summary>지금까지 낸 재화. 재화는 한 번에 내므로 0 이거나 필요한 재화 전부다 (손으로 고친 저장만 그 사이일 수 있다).</summary>
        public int DeliveredCoins => _deliveredCoins;

        /// <summary>더 내야 하는 재화 (0 이상).</summary>
        public int RemainingCoins => _requiredCoins - _deliveredCoins;

        /// <summary>완수한 날짜. 아직이면 NotCompleted.</summary>
        public int CompletedDay => _completedDay;

        /// <summary>완수했으면 true. 한 번 완수하면 되돌아가지 않는다.</summary>
        public bool IsComplete => _completedDay >= 1;

        /// <summary>아이템 줄이 모두 찼으면 true. 재화는 그 뒤에만 낼 수 있다 (결정 202: 먼저 받으면 남은 작물의 씨앗 값이 없어진다). 줄이 없어도 true.</summary>
        public bool AreItemsDelivered
        {
            get
            {
                for (int i = 0; i < _itemIds.Length; i++)
                {
                    if (_deliveredCounts[i] < _requiredCounts[i])
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        /// <summary>모든 줄과 재화가 찼으면 true. 줄이 없고 재화가 0 이어도 true.</summary>
        public bool IsSatisfied => _deliveredCoins >= _requiredCoins && AreItemsDelivered;

        /// <summary>index 번째 줄의 아이템 id. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public string GetItemId(int index)
        {
            RequireIndex(index);
            return _itemIds[index];
        }

        /// <summary>index 번째 줄의 필요 수. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetRequired(int index)
        {
            RequireIndex(index);
            return _requiredCounts[index];
        }

        /// <summary>index 번째 줄에 지금까지 낸 수. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetDelivered(int index)
        {
            RequireIndex(index);
            return _deliveredCounts[index];
        }

        /// <summary>index 번째 줄에 더 내야 하는 수 (0 이상). 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetRemaining(int index)
        {
            RequireIndex(index);
            return _requiredCounts[index] - _deliveredCounts[index];
        }

        /// <summary>그 아이템의 줄 번호. 없거나 id 가 비었으면 -1. 할당이 없다.</summary>
        public int IndexOf(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return NotFound;
            }

            for (int i = 0; i < _itemIds.Length; i++)
            {
                if (string.Equals(_itemIds[i], itemId, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return NotFound;
        }

        /// <summary>의뢰가 그 아이템을 더 바라는 수. 의뢰의 것이 아니거나 완수했으면 0. 할당이 없다.</summary>
        public int CountWanted(string itemId)
        {
            int index = IsComplete ? NotFound : IndexOf(itemId);
            return index == NotFound ? 0 : _requiredCounts[index] - _deliveredCounts[index];
        }

        /// <summary>index 번째 줄에 count 개를 낸다. 남은 수까지만 받고 받은 수를 돌려준다. 완수한 뒤에는 0. count 가 1 보다 작으면 ArgumentOutOfRangeException.</summary>
        public int Deliver(int index, int count)
        {
            RequireIndex(index);
            if (count < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            if (IsComplete)
            {
                return 0;
            }

            int accepted = Math.Min(count, _requiredCounts[index] - _deliveredCounts[index]);
            _deliveredCounts[index] += accepted;
            return accepted;
        }

        /// <summary>
        /// 가진 재화 amount 로 남은 재화를 한 번에 낸다. 아이템 줄이 모두 찼고 amount 가 남은 재화 이상일 때만 남은 재화 전부를 받고 그 수를 돌려준다.
        /// 아이템이 모자라거나 (결정 202) 재화가 모자라면 한 푼도 받지 않고 0 이다 (나눠 내지 못한다). 완수한 뒤에도 0. amount 가 1 보다 작으면 ArgumentOutOfRangeException.
        /// </summary>
        public int DeliverCoins(int amount)
        {
            if (amount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            int remaining = _requiredCoins - _deliveredCoins;
            if (IsComplete || !AreItemsDelivered || amount < remaining)
            {
                return 0;
            }

            _deliveredCoins += remaining;
            return remaining;
        }

        /// <summary>다 찼고 아직 완수 전이면 그날을 완수한 날로 적고 true. 아니면 false 이고 그대로다. day 가 1 보다 작으면 ArgumentOutOfRangeException.</summary>
        public bool TryComplete(int day)
        {
            if (day < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(day));
            }

            if (IsComplete || !IsSatisfied)
            {
                return false;
            }

            _completedDay = day;
            return true;
        }

        /// <summary>복원용. index 번째 줄에 낸 수를 적는다. 0 이상 필요 수 이하가 아니면 ArgumentOutOfRangeException.</summary>
        public void SetDelivered(int index, int delivered)
        {
            RequireIndex(index);
            if (delivered < 0 || delivered > _requiredCounts[index])
            {
                throw new ArgumentOutOfRangeException(nameof(delivered));
            }

            _deliveredCounts[index] = delivered;
        }

        /// <summary>복원용. 낸 재화를 적는다. 0 이상 필요한 재화 이하가 아니면 ArgumentOutOfRangeException.</summary>
        public void SetDeliveredCoins(int coins)
        {
            if (coins < 0 || coins > _requiredCoins)
            {
                throw new ArgumentOutOfRangeException(nameof(coins));
            }

            _deliveredCoins = coins;
        }

        /// <summary>복원용. 완수한 날짜를 적는다 (낸 수가 모자라도 완수다). 음수면 ArgumentOutOfRangeException.</summary>
        public void SetCompletedDay(int day)
        {
            if (day < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(day));
            }

            _completedDay = day;
        }

        private void RequireIndex(int index)
        {
            if (index < 0 || index >= _itemIds.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
        }
    }
}
