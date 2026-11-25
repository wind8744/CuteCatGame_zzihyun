using System;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>재화 하나의 상한, 더하기, 쓰기 규칙을 Unity 없이 확인한다.</summary>
    public sealed class WalletTests
    {
        private const int Cap = 100;

        // 값의 경계를 볼 때 가진 재화. 씨앗 하나의 값과 같은 크기다.
        private const int BoundaryCoins = 20;

        // "그대로"를 볼 때 미리 넣어 두는 재화. 0 과도 상한과도 다르다.
        private const int HeldCoins = 40;

        [Test]
        public void Constructor_MaxBelowOne_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Wallet(0));
        }

        [Test]
        public void Add_BelowCap_IncreasesCoinsAndReturnsAmount()
        {
            var wallet = new Wallet(Cap);

            int added = wallet.Add(30);

            Assert.AreEqual(30, added);
            Assert.AreEqual(30, wallet.Coins);
        }

        [Test]
        public void Add_AboveCap_StopsAtCapAndReturnsAddedPart()
        {
            Wallet wallet = CreateWallet(Cap, 90);

            int added = wallet.Add(30);

            Assert.AreEqual(10, added, "실제로 더해진 만큼만 돌려준다");
            Assert.AreEqual(Cap, wallet.Coins);
        }

        [Test]
        public void Add_AtCap_ReturnsZero()
        {
            Wallet wallet = CreateWallet(Cap, Cap);

            int added = wallet.Add(5);

            Assert.AreEqual(0, added);
            Assert.AreEqual(Cap, wallet.Coins);
        }

        [Test]
        public void Add_NegativeAmount_Throws()
        {
            Wallet wallet = CreateWallet(Cap, HeldCoins);

            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.Add(-1));

            Assert.AreEqual(HeldCoins, wallet.Coins, "던진 호출은 재화를 바꾸지 않는다");
        }

        [Test]
        public void Add_IntMaxAmount_DoesNotOverflow()
        {
            Wallet wallet = CreateWallet(int.MaxValue, 10);

            // 더한 뒤에 상한과 견주는 구현은 int 가 넘쳐 음수가 된다.
            int added = wallet.Add(int.MaxValue);

            Assert.AreEqual(int.MaxValue - 10, added);
            Assert.AreEqual(int.MaxValue, wallet.Coins);
        }

        [Test]
        public void TrySpend_EnoughCoins_Subtracts()
        {
            Wallet wallet = CreateWallet(Cap, 50);

            bool spent = wallet.TrySpend(20);

            Assert.IsTrue(spent);
            Assert.AreEqual(30, wallet.Coins);
        }

        [Test]
        public void TrySpend_NotEnough_ReturnsFalseAndChangesNothing()
        {
            Wallet wallet = CreateWallet(Cap, 19);

            bool spent = wallet.TrySpend(20);

            Assert.IsFalse(spent);
            Assert.AreEqual(19, wallet.Coins);
        }

        [TestCase(19, true)]
        [TestCase(20, true)]
        [TestCase(21, false)]
        public void CanAfford_PriceAroundCoins_FollowsBoundary(int price, bool expected)
        {
            Wallet wallet = CreateWallet(Cap, BoundaryCoins);

            bool canAfford = wallet.CanAfford(price);

            Assert.AreEqual(expected, canAfford);
            Assert.AreEqual(BoundaryCoins, wallet.Coins, "묻는 것만으로는 재화가 바뀌지 않는다");
        }

        [Test]
        public void TrySpend_ExactCoins_LeavesZero()
        {
            Wallet wallet = CreateWallet(Cap, BoundaryCoins);

            bool spent = wallet.TrySpend(BoundaryCoins);

            Assert.IsTrue(spent);
            Assert.AreEqual(0, wallet.Coins, "가진 만큼을 다 쓰면 0 이다. 음수가 되지 않는다");
        }

        [Test]
        public void TrySpend_NegativePrice_Throws()
        {
            Wallet wallet = CreateWallet(Cap, HeldCoins);

            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.TrySpend(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.CanAfford(-1));

            Assert.AreEqual(HeldCoins, wallet.Coins, "던진 호출은 재화를 바꾸지 않는다");
        }

        [TestCase(-1)]
        [TestCase(Cap + 1)]
        public void Set_OutOfRange_Throws(int coins)
        {
            Wallet wallet = CreateWallet(Cap, HeldCoins);

            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.Set(coins));

            Assert.AreEqual(HeldCoins, wallet.Coins, "던진 호출은 재화를 바꾸지 않는다");
        }

        // 상한이 maxCoins 이고 coins 를 가진 지갑. 복원과 같은 길(Set)로 넣는다.
        private static Wallet CreateWallet(int maxCoins, int coins)
        {
            var wallet = new Wallet(maxCoins);
            wallet.Set(coins);
            Assert.AreEqual(coins, wallet.Coins, "준비: 재화");
            Assert.AreEqual(maxCoins, wallet.MaxCoins, "준비: 상한");
            return wallet;
        }
    }
}
