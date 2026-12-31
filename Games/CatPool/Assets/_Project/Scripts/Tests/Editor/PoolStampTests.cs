using System.IO;
using NUnit.Framework;
using CatGames.CatPool.Editor;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>
    /// 봇이 잰 숫자가 지금의 수치와 코드로 잰 것이고 기준 안이다 (M1 §7.4, §7.6, 허브 §18.2).
    /// 다시 재지는 않는다. 깨지면 `Games/CatPool/Tools/PoolRunner/run.sh stamp` 를 돌린다.
    /// </summary>
    public sealed class PoolStampTests
    {
        private const string Hint = "수치나 코드가 바뀌었다. Tools/PoolRunner/run.sh stamp 를 돌린다";

        private readonly PoolData _data = new PoolData(PoolPaths.DataSources);

        [Test]
        public void Stamps_AreOfTheseTexts()
        {
            Assert.AreEqual(Stamps().PrintOf(StampBook.DataKey), StampBook.ToText(StampBook.OfData(_data)), Hint);
        }

        [Test]
        public void Rules_DoExactlyWhatTheStampedOnesDid()
        {
            Assert.AreEqual(Stamps().PrintOf(StampBook.RulesKey), StampBook.ToText(PoolFingerprint.OfRules(_data)), Hint);
        }

        [Test]
        public void Bots_DoExactlyWhatTheStampedOnesDid()
        {
            Assert.AreEqual(Stamps().PrintOf(StampBook.BotsKey), StampBook.ToText(PoolFingerprint.OfBots(_data)), Hint);
        }

        [Test]
        public void StampedNumbers_AreWithinTheGoals()
        {
            CollectionAssert.IsEmpty(PoolGoals.FindFaults(PoolPaths.Goals, Stamps()));
        }

        [Test]
        public void Goals_OnAWorseNumber_ReportIt()
        {
            // 검사가 늘 통과하는 것은 아닌지 본다
            string folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(folder);
            try
            {
                string goals = Path.Combine(folder, "goals.txt");
                File.WriteAllText(goals, "a 1 2\nb 1 2\nc 1 2\ne open open");
                var book = new StampBook();
                book.Add("a", 1.5);
                book.Add("b", 2.5);
                book.Add("d", 1.0);
                book.Add("e", 100.0);

                Assert.AreEqual(3, PoolGoals.FindFaults(goals, book).Count);
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        private static StampBook Stamps() => StampBook.Read(PoolPaths.Stamps);
    }
}
