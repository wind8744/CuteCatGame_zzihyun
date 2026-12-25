using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Match
{
    /// <summary>혼자 하는 경기의 다시 보기: 틱마다 적어 둔 모든 고양이의 입력 (TurnTape) 을 다른 세계에 그대로 넣는다.</summary>
    internal sealed class TapeReel : ITurnReel
    {
        private readonly World _world;
        private readonly TurnTape _tape;
        private readonly SimInput[] _inputs = new SimInput[World.MaxCats];

        public TapeReel(World world, TurnTape tape)
        {
            _world = world;
            _tape = tape;
        }

        public World World => _world;
        public int Count => _tape.Count;

        public void Step(int tick)
        {
            _tape.Read(tick, _inputs);
            _world.Step(_inputs);
        }

        public bool IsDozing(int tick, int cat)
        {
            return _tape.IsDozing(tick, cat);
        }

        public bool IsGazing(int tick, int cat)
        {
            return _tape.IsGazing(tick, cat);
        }
    }
}
