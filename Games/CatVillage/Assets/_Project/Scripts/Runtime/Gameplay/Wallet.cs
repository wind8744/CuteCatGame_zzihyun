using System;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>재화 하나. 0 이상 상한 이하다. 엔진의 오브젝트나 에셋을 모른다.</summary>
    public sealed class Wallet
    {
        private readonly int _maxCoins;

        private int _coins;

        public Wallet(int maxCoins)
        {
            if (maxCoins < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxCoins));
            }

            _maxCoins = maxCoins;
        }

        public int Coins => _coins;

        /// <summary>가질 수 있는 재화의 상한.</summary>
        public int MaxCoins => _maxCoins;

        /// <summary>그 값을 낼 수 있으면 true. 값이 0 이면 언제나 된다. 값이 음수면 ArgumentOutOfRangeException.</summary>
        public bool CanAfford(int price)
        {
            if (price < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(price));
            }

            return _coins >= price;
        }

        /// <summary>그 값을 낸다. 모자라면 false 를 돌려주고 그대로다. 값이 음수면 ArgumentOutOfRangeException.</summary>
        public bool TrySpend(int price)
        {
            if (!CanAfford(price))
            {
                return false;
            }

            _coins -= price;
            return true;
        }

        /// <summary>상한까지만 더한다. 실제로 더해진 수를 돌려준다.</summary>
        public int Add(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            // 남은 자리를 뺄셈으로 구한다. 더한 뒤에 상한과 비교하면 int 가 넘친다.
            int added = Math.Min(amount, _maxCoins - _coins);
            _coins += added;
            return added;
        }

        /// <summary>복원할 때 값을 그대로 넣는다. 0 이상 상한 이하가 아니면 ArgumentOutOfRangeException.</summary>
        public void Set(int coins)
        {
            if (coins < 0 || coins > _maxCoins)
            {
                throw new ArgumentOutOfRangeException(nameof(coins));
            }

            _coins = coins;
        }
    }
}
