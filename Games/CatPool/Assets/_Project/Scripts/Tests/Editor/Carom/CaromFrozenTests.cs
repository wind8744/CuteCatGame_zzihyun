using System;
using NUnit.Framework;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>
    /// 이해 관문을 넘긴 옆 당구대의 수치를 얼린다 (M2 §8 S3, FrozenNumbersTests 와 같은 꼴): 수치, 당구대, 손과 상대, 연습. 미리보기의 길이와 첫 판의 씨앗, 화면의 때는 넣지 않는다.
    /// 에셋이 이 글 그대로인 것은 CaromDataTests 가 본다.
    /// </summary>
    public sealed class CaromFrozenTests
    {
        private const string FrozenTuning = "fb2783198e41e8ef";
        private const string FrozenTable = "033afec0973a10e0";
        private const string FrozenRivals = "54f71164b110dd5c";
        private const string FrozenLessons = "5d66b1e7c22fc15f";
        private const string PreviewKeys = "Preview";
        private const string Why = "얼린 수치가 바뀌었다 (M2 §8 S3). 정말 바꿀 것이면 S1 의 표와 도장, 연습, 첫 판의 씨앗을 다시 잰 뒤에 이 지문을 고친다";

        private readonly PoolData _pool = new PoolData(PoolPaths.DataSources);
        private readonly CaromData _data;

        public CaromFrozenTests()
        {
            _data = new CaromData(_pool, PoolPaths.DataSources);
        }

        [Test]
        public void Tuning_IsTheFrozenOne()
        {
            var hash = new StateHash();
            foreach (string line in DataLines.Read(_data.TuningText)) if (!line.StartsWith(PreviewKeys, StringComparison.Ordinal)) hash.AddText(line);

            Assert.AreEqual(FrozenTuning, StampBook.ToText(hash.Value), Why);
        }

        [Test]
        public void Table_IsTheFrozenOne()
        {
            var hash = new StateHash();
            hash.AddText(_data.TableText);

            Assert.AreEqual(FrozenTable, StampBook.ToText(hash.Value), Why);
        }

        /// <summary>떨리는 만큼의 반은 포켓볼의 손에서 온다. 그것도 함께 묶는다.</summary>
        [Test]
        public void HandsAndRivals_AreTheFrozenOnes()
        {
            var hash = new StateHash();
            foreach (string name in _data.NamesOf(CaromData.Hands)) hash.AddText(_pool.TextOf(PoolDataKind.Hands, name));
            AddAll(ref hash, CaromData.Hands);
            AddAll(ref hash, CaromData.Rivals);

            Assert.AreEqual(FrozenRivals, StampBook.ToText(hash.Value), Why);
        }

        [Test]
        public void Lessons_AreTheFrozenOnes()
        {
            var hash = new StateHash();
            AddAll(ref hash, CaromData.Lessons);

            Assert.AreEqual(FrozenLessons, StampBook.ToText(hash.Value), Why);
        }

        private void AddAll(ref StateHash hash, string kind)
        {
            foreach (string name in _data.NamesOf(kind))
            {
                hash.AddText(name);
                hash.AddText(_data.TextOf(kind, name));
            }
        }
    }
}
