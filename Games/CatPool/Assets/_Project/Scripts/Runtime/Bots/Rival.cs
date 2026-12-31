namespace CatGames.CatPool.Bots
{
    /// <summary>하룻밤의 상대 하나 (허브 §8): 고양이, 앞발, 손의 배율, 버릇, 그 판의 당구대와 그림. 바뀌지 않는다.</summary>
    public sealed class Rival
    {
        internal Rival(string cat, double reach, double handScale, BotStyle style, string table, string rack)
        {
            Cat = cat;
            Reach = reach;
            HandScale = handScale;
            Style = style;
            Table = table;
            Rack = rack;
        }

        /// <summary>진심인 같은 상대 (허브 §8.3): 버릇을 버리고 6시의 상대처럼 내다본다. 앞발과 당구대는 그대로다.</summary>
        public Rival InEarnest(double handScale) => new Rival(Cat, Reach, handScale, BotStyle.Planner(), Table, Rack);

        /// <summary>치지 않고 앉아만 있는 상대. 한 수에 나온다.</summary>
        public static Rival Watching(string cat, double reach, string table) => new Rival(cat, reach, 1.0, BotStyle.Sight(SeatHabit.Stay), table, string.Empty);

        /// <summary>로스터의 이름. 창에 비친 나는 Reflection 이다.</summary>
        public string Cat { get; }

        /// <summary>앞발이 닿는 거리.</summary>
        public double Reach { get; }

        /// <summary>보통 손의 오차에 곱하는 배율. 난이도는 이것 하나로 맞춘다.</summary>
        public double HandScale { get; }
        public BotStyle Style { get; }

        /// <summary>당구대와 여는 그림의 이름 (Editor/Data 의 파일 이름).</summary>
        public string Table { get; }
        public string Rack { get; }
    }
}
