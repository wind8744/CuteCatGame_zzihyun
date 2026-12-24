using System;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 장난감 시뮬: 정수 몇 개로 된 결정적 세계. 세션의 규칙을 넓은 일정으로 털 때 쓴다 (M2 검토 5.3).
    /// 넷 스텝이 가진 성질을 흉내 낸다: 입력 하나하나에 민감하다, 사람 자리와 AI 자리가 다르게 간다, 넘겨받는 프레임에 두뇌를 준비한다,
    /// 멈추는 프레임이 있고 그동안의 누름을 모은다, 사건은 걸은 프레임에만 난다, 끝난 세계는 더 걷지 않는다.
    /// </summary>
    internal sealed class ToySim : INetSim
    {
        private const int MaxSeats = TurnSetup.MaxSeats;
        private const int MaxEvents = 12;
        private const int StopFrames = 3;
        private const uint Prime = 16777619u;

        private readonly SimEvent[] _events = new SimEvent[MaxEvents];
        private readonly int[] _pos = new int[MaxSeats];
        private readonly uint[] _brain = new uint[MaxSeats];
        private readonly bool[] _held = new bool[MaxSeats];
        private readonly int _seats;
        private readonly int _goal;
        private readonly int _limit;
        private readonly int _glitchFrame;
        private readonly uint _seed;
        private readonly uint _salt;
        private uint _a;
        private int _frame;
        private int _tick;
        private int _stop;
        private int _eventCount;
        private bool _isDone;
        private bool _isFinished;
        private bool _walked;

        /// <summary>glitchFrame 이 0 이상이면 그 프레임에 상태가 한 비트 틀어진다 (억지 어긋남). salt 는 프레임 0 의 상태를 바꾼다 (다른 데이터).</summary>
        public ToySim(TurnSetup setup, int goal, int limitTicks, int glitchFrame, uint salt)
        {
            _seats = setup.SeatCount;
            _goal = goal;
            _limit = limitTicks;
            _glitchFrame = glitchFrame;
            _seed = setup.Seed;
            _salt = salt;
            _a = setup.Seed ^ 0x5bd1e995u;
            for (int i = 0; i < MaxSeats; i++)
            {
                _brain[i] = Mix(setup.Seed, (uint)(i + 1), 0x1234u) | 1u;
            }
        }

        public int Frame => _frame;
        public bool IsDone => _isDone;
        public bool Walked => _walked;
        public int Tick => _tick;
        public int EventCount => _walked ? _eventCount : 0;
        public TurnRecord Record => new TurnRecord(_isFinished, _tick, Math.Min(1f, _pos[0] / (float)_goal));

        /// <summary>두뇌가 생각한 횟수 (걸은 프레임에만 생각하는가).</summary>
        public int Thoughts { get; private set; }

        public SimEvent GetEvent(int index)
        {
            if (index < 0 || index >= EventCount) throw new ArgumentOutOfRangeException(nameof(index));
            return _events[index];
        }

        public void Advance(PackedInput[] inputs, int handMask, int takeOverMask)
        {
            _walked = false;
            _eventCount = 0;
            for (int s = 0; s < _seats; s++)
            {
                if ((takeOverMask & (1 << s)) == 0) continue;
                _brain[s] = Mix(_seed, (uint)_frame, (uint)(s + 77)) | 1u;
                _held[s] = false;
            }

            int frame = _frame++;
            if (_isDone) return;
            if (frame == _glitchFrame) _a ^= 0x40u;
            if (_stop > 0)
            {
                _stop--;
                for (int s = 0; s < _seats; s++)
                {
                    if ((handMask & (1 << s)) != 0 && inputs[s].ItemPress) _held[s] = true;
                }

                return;
            }

            for (int s = 0; s < _seats; s++)
            {
                PackedInput input;
                if ((handMask & (1 << s)) != 0)
                {
                    input = inputs[s];
                    if (_held[s]) input = new PackedInput(input.X, input.Y, (byte)(input.Bits | 2));
                    _held[s] = false;
                }
                else
                {
                    input = Think(s);
                }

                _a = (_a ^ ((uint)(byte)input.X | ((uint)(byte)input.Y << 8) | ((uint)input.Bits << 16) | ((uint)s << 24))) * Prime;
                if (input.Y > 0) _pos[s] += input.Y > 100 ? 2 : 1;
                if (input.ItemPress) Emit(SimEventType.ItemUsed, s, -1);
                if (!input.Shove || ((_a >> 3) & 7u) != 0u) continue;
                Emit(SimEventType.Hit, s, (s + 1) % _seats);
                _stop = StopFrames;
            }

            _tick++;
            _walked = true;
            if (_pos[0] >= _goal)
            {
                _isDone = true;
                _isFinished = true;
                Emit(SimEventType.Finish, 0, -1);
            }
            else if (_tick >= _limit)
            {
                _isDone = true;
                Emit(SimEventType.TimeUp, -1, -1);
            }
        }

        public void CopyFrom(INetSim source)
        {
            var other = (ToySim)source;
            if (other._seats != _seats || other._seed != _seed) throw new ArgumentException("차림이 다른 시뮬이다", nameof(source));
            Array.Copy(other._pos, _pos, MaxSeats);
            Array.Copy(other._brain, _brain, MaxSeats);
            Array.Copy(other._held, _held, MaxSeats);
            _a = other._a;
            _frame = other._frame;
            _tick = other._tick;
            _stop = other._stop;
            _isDone = other._isDone;
            _isFinished = other._isFinished;
            _walked = false;
            _eventCount = 0;
        }

        public uint Hash()
        {
            uint h = 2166136261u;
            h = (h ^ _salt) * Prime;
            h = (h ^ _seed) * Prime;
            h = (h ^ _a) * Prime;
            h = (h ^ (uint)_frame) * Prime;
            h = (h ^ (uint)_tick) * Prime;
            h = (h ^ (uint)_stop) * Prime;
            h = (h ^ (_isDone ? 1u : 0u) ^ (_isFinished ? 2u : 0u)) * Prime;
            for (int i = 0; i < MaxSeats; i++)
            {
                h = (h ^ (uint)_pos[i]) * Prime;
                h = (h ^ _brain[i]) * Prime;
                h = (h ^ (_held[i] ? 1u : 0u)) * Prime;
            }

            return h;
        }

        private PackedInput Think(int s)
        {
            Thoughts++;
            uint x = _brain[s];
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _brain[s] = x;
            int bits = (int)((x >> 16) & 1u) | (((x >> 20) & 63u) == 0u ? 2 : 0);
            return new PackedInput((sbyte)((int)(x & 0xFFu) % 128), (sbyte)((int)((x >> 8) & 0xFFu) - 100), (byte)bits);
        }

        private void Emit(SimEventType type, int actor, int target)
        {
            if (_eventCount == MaxEvents) return;
            _events[_eventCount++] = new SimEvent { Type = type, Actor = actor, Target = target, Value = _tick };
        }

        private static uint Mix(uint a, uint b, uint c)
        {
            uint h = (a ^ 0x9E3779B9u) * Prime;
            h = (h ^ b) * Prime;
            h = (h ^ c) * Prime;
            return h ^ (h >> 15);
        }
    }
}
