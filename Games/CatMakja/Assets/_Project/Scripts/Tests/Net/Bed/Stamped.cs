using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>사건 하나와 그것이 난 틱과 프레임.</summary>
    internal readonly struct Stamped
    {
        public Stamped(SimEvent e, int tick, int frame)
        {
            Event = e;
            Tick = tick;
            Frame = frame;
        }

        public SimEvent Event { get; }
        public int Tick { get; }
        public int Frame { get; }

        /// <summary>장부의 열쇠: 종류, 누가, 누구에게.</summary>
        public int Key => ((int)Event.Type << 16) | ((Event.Actor & 0xFF) << 8) | (Event.Target & 0xFF);

        public override string ToString()
        {
            return Event.Type + "(" + Event.Actor + "→" + Event.Target + ") 틱 " + Tick + " 프레임 " + Frame;
        }
    }
}
