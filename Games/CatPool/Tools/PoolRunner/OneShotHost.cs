using System.Collections.Generic;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>한 수에 앉아 있을 상대: 하룻밤의 그 시각의 고양이와 앞발, 당구대다.</summary>
    internal readonly struct OneShotHost
    {
        private OneShotHost(int hour, Rival rival)
        {
            Hour = hour;
            Cat = rival.Cat;
            Reach = rival.Reach;
            Table = rival.Table;
        }

        public int Hour { get; }
        public string Cat { get; }
        public double Reach { get; }
        public string Table { get; }

        /// <summary>묶음의 상대 하나 (그 묶음의 수업과 같다).</summary>
        public static OneShotHost[] OfBook(PoolData data, OneShotKind kind)
        {
            return FromHours(data, new[] { 9, 10, 11, 1, 2, 4, 3 }[(int)kind]);
        }

        /// <summary>오늘의 한 수에 나올 수 있는 상대들. 6시의 상대는 이야기의 끝이라 넣지 않는다.</summary>
        public static OneShotHost[] OfDays(PoolData data, OneShotKind kind)
        {
            switch (kind)
            {
                case OneShotKind.Sleeper: return FromHours(data, 2, 5);
                case OneShotKind.MouseHole: return FromHours(data, 3);
                default: return FromHours(data, 9, 11, 12, 1, 4);
            }
        }

        private static OneShotHost[] FromHours(PoolData data, params int[] hours)
        {
            var hosts = new List<OneShotHost>();
            string[] rivals = data.NamesOf(PoolDataKind.Rivals);
            foreach (int hour in hours) hosts.Add(new OneShotHost(hour, data.Rival(rivals[(hour + 3) % 12])));
            return hosts.ToArray();
        }
    }
}
