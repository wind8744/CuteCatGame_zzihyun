using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Ai;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 온라인의 다시 보기: 확정된 프레임의 입력 (NetTape) 을 같은 차림의 새 넷 스텝에 넣어 확정 세계를 되살린다.
    /// 한 틱은 세계가 걸을 때까지의 프레임들이다: 히트스톱과 슬로모션으로 서 있던 프레임은 조용히 지나간다 (혼자 하는 경기의 다시 보기와 같은 모습).
    /// 졸음과 한눈팔기는 되살린 세계의 두뇌에서 읽는다.
    /// </summary>
    internal sealed class NetReel : ITurnReel
    {
        private readonly NetTape _tape;
        private readonly PackedInput[] _inputs = new PackedInput[World.MaxCats];
        private NetStep _step;
        private int _frame;

        public NetReel(NetTape tape, NetStep step)
        {
            _tape = tape;
            _step = step;
        }

        public World World => _step.World;
        public int Count => _tape.Ticks;

        /// <summary>돌린 프레임의 수.</summary>
        public int Frame => _frame;

        /// <summary>되살릴 턴의 세계를 건다: 그 턴의 차림으로 막 차린 넷 스텝이다.</summary>
        public void Load(NetStep step)
        {
            _step = step;
            _frame = 0;
        }

        public void Step(int tick)
        {
            while (_frame < _tape.Frames)
            {
                _tape.Read(_frame, _inputs, out int hands, out int takeOvers);
                _frame++;
                _step.Advance(_inputs, hands, takeOvers);
                if (_step.Walked) return;
            }
        }

        /// <summary>테이프의 남은 프레임을 끝까지 돌린다. 되살린 세계가 확정 세계와 같은 끝에 닿는지 볼 때 쓴다.</summary>
        public void Finish()
        {
            while (_frame < _tape.Frames)
            {
                _tape.Read(_frame, _inputs, out int hands, out int takeOvers);
                _frame++;
                _step.Advance(_inputs, hands, takeOvers);
            }
        }

        public bool IsDozing(int tick, int cat)
        {
            return _step.Runner.BrainOf(cat) is BlockerBrain brain && brain.Dozing;
        }

        public bool IsGazing(int tick, int cat)
        {
            return _step.Runner.BrainOf(cat) is BrainBase brain && brain.Gazing;
        }

        /// <summary>되살린 세계의 지금 해시. 두 기기가 같은 장면을 봤는지 견준다.</summary>
        public uint Hash()
        {
            return _step.Hash();
        }
    }
}
