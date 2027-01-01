using NUnit.Framework;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>재미 관문을 넘긴 수치를 얼린다 (허브 §6.6): 당구대, 공, 고양이, 차례의 한도. 미리보기의 길이와 상대, 그림은 넣지 않는다.</summary>
    public sealed class FrozenNumbersTests
    {
        private const string Frozen = "35fa7e4c4a8cbed2";
        private const string PreviewKeys = "Preview";

        [Test]
        public void TableBallsAndCats_AreTheFrozenOnes()
        {
            var data = new PoolData(PoolPaths.DataSources);

            Assert.AreEqual(Frozen, StampBook.ToText(PrintOf(data)),
                "얼린 수치가 바뀌었다 (허브 §6.6). 정말 바꿀 것이면 첫 샷, 열 판의 배율, 도장, 한 수 문제를 다시 만든 뒤에 이 지문을 고친다");
        }

        private static ulong PrintOf(PoolData data)
        {
            var hash = new StateHash();
            foreach (string line in DataLines.Read(data.TuningText)) if (!line.StartsWith(PreviewKeys, System.StringComparison.Ordinal)) hash.AddText(line);
            foreach (string name in data.NamesOf(PoolDataKind.Tables))
            {
                hash.AddText(name);
                foreach (string line in DataLines.Read(data.TextOf(PoolDataKind.Tables, name))) hash.AddText(line);
            }

            return hash.Value;
        }
    }
}
