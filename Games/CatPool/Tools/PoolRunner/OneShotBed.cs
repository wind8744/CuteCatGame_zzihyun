using System.Collections.Generic;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>한 수를 재는 데 드는 수치, 당구대, 보통 손. 한 번만 읽고 여러 스레드가 함께 쓴다.</summary>
    internal sealed class OneShotBed
    {
        private readonly Dictionary<string, PoolTable> _tables = new Dictionary<string, PoolTable>();

        public OneShotBed(PoolData data)
        {
            Tuning = data.Tuning;
            NormalHand = data.Hand(PoolData.NormalHand);
            foreach (string name in data.NamesOf(PoolDataKind.Tables)) _tables.Add(name, data.Table(name));
        }

        public PoolTuning Tuning { get; }
        public Hand NormalHand { get; }

        public PoolTable Table(string name) => _tables[name];
    }
}
