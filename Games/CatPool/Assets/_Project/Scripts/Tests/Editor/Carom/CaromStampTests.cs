using NUnit.Framework;
using CatGames.CatPool.Editor;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>
    /// 옆 당구대에서 잰 숫자가 지금의 글과 코드로 잰 것이고 기준 안이다 (M2 §8 S1). 다시 재지는 않는다.
    /// 깨지면 `Games/CatPool/Tools/PoolRunner/run.sh carom stamp` 를 돌린다.
    /// </summary>
    public sealed class CaromStampTests
    {
        private const string Hint = "수치나 코드가 바뀌었다. Tools/PoolRunner/run.sh carom stamp 를 돌린다";

        private readonly CaromData _data = new CaromData(new PoolData(PoolPaths.DataSources), PoolPaths.DataSources);

        [TestCase(StampBook.DataKey)]
        [TestCase(StampBook.RulesKey)]
        [TestCase(StampBook.BotsKey)]
        public void Prints_AreTheStampedOnes(string key)
        {
            Assert.AreEqual(Stamps().PrintOf(key), CaromStamp.PrintOf(_data, key), Hint);
        }

        [Test]
        public void StampedNumbers_AreWithinTheGoals()
        {
            CollectionAssert.IsEmpty(PoolGoals.FindFaults(_data.PathOf(CaromStamp.GoalsName), Stamps()));
        }

        private StampBook Stamps() => StampBook.Read(_data.PathOf(CaromStamp.FileName));
    }
}
