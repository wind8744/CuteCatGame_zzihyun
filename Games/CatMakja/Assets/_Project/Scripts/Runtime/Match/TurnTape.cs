using System;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 턴 하나의 입력을 틱마다 적는다. 세계는 같은 입력에서 같은 판이 나오므로 (허브 §7.1), 이것만 있으면 다시 보기가 그 턴을 그대로 되살린다.
    /// 자리는 미리 잡아 둔다.
    /// </summary>
    internal sealed class TurnTape
    {
        // 한 바이트의 아래 네 비트는 졸기, 위 네 비트는 한눈팔기 (고양이 번호가 비트의 자리)
        private const int GazeShift = 4;

        private readonly SimInput[] _inputs;
        private readonly byte[] _moods;

        public TurnTape(int ticks)
        {
            _inputs = new SimInput[ticks * World.MaxCats];
            _moods = new byte[ticks];
        }

        /// <summary>적힌 틱의 수.</summary>
        public int Count { get; private set; }

        public void Clear()
        {
            Count = 0;
        }

        /// <summary>한 틱의 입력을 적는다. dozing 과 gazing 은 그 틱에 보이던 모습이다 (두뇌의 것이라 입력만으로는 모른다).</summary>
        public void Add(SimInput[] inputs, int dozing, int gazing)
        {
            if (Count >= _moods.Length) return;
            Array.Copy(inputs, 0, _inputs, Count * World.MaxCats, World.MaxCats);
            _moods[Count] = (byte)(dozing | (gazing << GazeShift));
            Count++;
        }

        public void Read(int tick, SimInput[] into)
        {
            Array.Copy(_inputs, tick * World.MaxCats, into, 0, World.MaxCats);
        }

        public bool IsDozing(int tick, int cat)
        {
            return tick >= 0 && tick < Count && (_moods[tick] & (1 << cat)) != 0;
        }

        public bool IsGazing(int tick, int cat)
        {
            return tick >= 0 && tick < Count && (_moods[tick] & (1 << (cat + GazeShift))) != 0;
        }
    }
}
