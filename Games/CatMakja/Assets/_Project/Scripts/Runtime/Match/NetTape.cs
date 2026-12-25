using System;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 온라인 턴 하나의 확정된 입력을 프레임마다 적는다: 자리마다의 손 입력, 그 프레임에 사람의 입력을 쓴 자리, 그 프레임부터 두뇌가 맡은 자리.
    /// 넷 스텝은 같은 차림과 같은 이 셋에서 같은 판을 낸다 (두뇌, 히트스톱, 슬로모션이 모두 그 안에 있다): 같은 차림의 새 넷 스텝에 넣으면
    /// 확정 세계가 그대로 되살아난다. 예측 세계의 입력은 적지 않는다. 자리는 미리 잡아 둔다 (세션의 입력 기록과 같은 길이).
    /// </summary>
    internal sealed class NetTape
    {
        private readonly PackedInput[] _inputs;
        private readonly byte[] _hands;
        private readonly byte[] _takeOvers;

        public NetTape(int frames)
        {
            if (frames < 1) throw new ArgumentOutOfRangeException(nameof(frames));
            _inputs = new PackedInput[frames * World.MaxCats];
            _hands = new byte[frames];
            _takeOvers = new byte[frames];
        }

        /// <summary>적힌 프레임의 수와 그 가운데 세계가 걸은 프레임 (틱) 의 수.</summary>
        public int Frames { get; private set; }
        public int Ticks { get; private set; }

        /// <summary>턴의 처음부터 빠짐없이 적혔는가. 자리가 모자랐거나 프레임을 건너뛰었으면 거짓이고 다시 보기에 쓰지 않는다.</summary>
        public bool IsWhole { get; private set; } = true;

        public void Clear()
        {
            Frames = 0;
            Ticks = 0;
            IsWhole = true;
        }

        /// <summary>세션이 방금 확정한 프레임을 그 입력 기록에서 옮겨 적는다. walked 는 그 프레임에 확정 세계가 걸었는가다.</summary>
        public void Add(InputLog log, int frame, bool walked)
        {
            if (!Reserve(frame)) return;
            int hands = log.HandMask(frame);
            for (int seat = 0; seat < log.SeatCount; seat++)
            {
                if ((hands & (1 << seat)) != 0) _inputs[(frame * World.MaxCats) + seat] = log.Get(seat, frame);
            }

            Close(hands, log.TakeOverMask(frame), walked);
        }

        /// <summary>혼자 도는 턴의 한 프레임을 적는다.</summary>
        public void Add(PackedInput[] inputs, int handMask, int takeOverMask, bool walked)
        {
            if (!Reserve(Frames)) return;
            Array.Copy(inputs, 0, _inputs, Frames * World.MaxCats, World.MaxCats);
            Close(handMask, takeOverMask, walked);
        }

        public void Read(int frame, PackedInput[] into, out int handMask, out int takeOverMask)
        {
            Array.Copy(_inputs, frame * World.MaxCats, into, 0, World.MaxCats);
            handMask = _hands[frame];
            takeOverMask = _takeOvers[frame];
        }

        private bool Reserve(int frame)
        {
            if (frame != Frames || Frames >= _hands.Length) IsWhole = false;
            return IsWhole;
        }

        private void Close(int handMask, int takeOverMask, bool walked)
        {
            _hands[Frames] = (byte)handMask;
            _takeOvers[Frames] = (byte)takeOverMask;
            Frames++;
            if (walked) Ticks++;
        }
    }
}
