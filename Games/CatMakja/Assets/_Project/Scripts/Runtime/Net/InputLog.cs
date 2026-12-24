using System;
using CatGames.Net;

namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 턴 하나의 입력 기록 (M2 §3.1). 입력 자리마다 프레임 → 입력, 이어서 받은 끝 (Known), "F 부터 AI" (AiFrom).
    /// 한 번 적힌 프레임은 바뀌지 않고, 이어지는 프레임만 받는다: 그래서 중복과 순서 바뀜이 해롭지 않다.
    /// 턴 내내 지우지 않는다 (신탁, 어긋남의 재현). 시뮬 상태가 아니다: 되감아 다시 돌 때도 같은 기록과 같은 F 를 본다.
    /// </summary>
    public sealed class InputLog
    {
        /// <summary>그 자리는 넘겨받지 않았다.</summary>
        public const int NoTakeOver = int.MaxValue;

        private readonly byte[][] _bytes = new byte[TurnSetup.MaxSeats][];
        private readonly int[] _known = new int[TurnSetup.MaxSeats];
        private readonly int[] _aiFrom = new int[TurnSetup.MaxSeats];
        private readonly bool[] _isInput = new bool[TurnSetup.MaxSeats];
        private int _capacity;

        public InputLog(int capacityFrames)
        {
            if (capacityFrames < 1) throw new ArgumentOutOfRangeException(nameof(capacityFrames));
            _capacity = capacityFrames;
            for (int i = 0; i < _bytes.Length; i++)
            {
                _bytes[i] = new byte[capacityFrames * PackedInput.Bytes];
            }
        }

        public int SeatCount { get; private set; }

        /// <summary>입력 자리의 비트 (턴 시작에 사람이 앉은 자리).</summary>
        public int InputMask { get; private set; }

        /// <summary>받은 입력이 이미 적힌 것과 달랐던 횟수. 0 이어야 한다 (한 번 보낸 프레임의 입력은 바뀌지 않는다).</summary>
        public int Conflicts { get; private set; }

        /// <summary>턴을 차린다. 입력 자리의 프레임 0..D−1 은 빈 입력으로 확정이다.</summary>
        public void Begin(TurnSetup setup)
        {
            if (setup == null) throw new ArgumentNullException(nameof(setup));
            SeatCount = setup.SeatCount;
            InputMask = 0;
            Conflicts = 0;
            for (int i = 0; i < TurnSetup.MaxSeats; i++)
            {
                _isInput[i] = setup.IsInputSeat(i);
                _aiFrom[i] = NoTakeOver;
                _known[i] = 0;
                if (!_isInput[i]) continue;
                InputMask |= 1 << i;
                Reserve(setup.Delay);
                Array.Clear(_bytes[i], 0, setup.Delay * PackedInput.Bytes);
                _known[i] = setup.Delay;
            }
        }

        public bool IsInputSeat(int seat)
        {
            return _isInput[seat];
        }

        /// <summary>그 자리에서 이어서 받은 프레임의 수: 프레임 0..Known−1 의 입력이 있다.</summary>
        public int Known(int seat)
        {
            return _known[seat];
        }

        /// <summary>그 자리를 AI 가 맡는 첫 프레임 (없으면 NoTakeOver).</summary>
        public int AiFrom(int seat)
        {
            return _aiFrom[seat];
        }

        /// <summary>그 자리의 그 프레임에 적힌 입력. frame 은 Known 보다 작아야 한다.</summary>
        public PackedInput Get(int seat, int frame)
        {
            if (frame < 0 || frame >= _known[seat]) throw new ArgumentOutOfRangeException(nameof(frame));
            return PackedInput.Read(new ReadOnlySpan<byte>(_bytes[seat], frame * PackedInput.Bytes, PackedInput.Bytes));
        }

        /// <summary>
        /// 시뮬에 넣을 입력: 적힌 것이 있으면 그것, 없으면 예측 (스틱과 쥠은 마지막 값, 누름은 0). AI 가 맡은 프레임이면 쓰이지 않는다.
        /// </summary>
        public PackedInput Predict(int seat, int frame)
        {
            int known = _known[seat];
            if (frame < known) return Get(seat, frame);
            return known > 0 ? Get(seat, known - 1).Predicted : default;
        }

        /// <summary>
        /// 바로 다음 프레임 (Known) 의 입력을 적는다. 다른 프레임이거나 AI 가 맡은 뒤면 적지 않고 거짓이다 (넘겨받기는 번복하지 않는다).
        /// </summary>
        public bool Append(int seat, int frame, PackedInput input)
        {
            if (!_isInput[seat] || frame != _known[seat] || frame >= _aiFrom[seat]) return false;
            Reserve(frame + 1);
            input.Write(new Span<byte>(_bytes[seat], frame * PackedInput.Bytes, PackedInput.Bytes));
            _known[seat] = frame + 1;
            return true;
        }

        /// <summary>
        /// 받은 묶음 (start 부터 count 프레임) 을 적는다. 이미 있는 프레임은 견주기만 하고 (다르면 Conflicts), Known 에 이어지는 것만 더한다.
        /// 사이가 빈 묶음은 버린다. 새로 적힌 프레임의 수를 돌려준다.
        /// </summary>
        public int Accept(int seat, int start, int count, ReadOnlySpan<byte> bytes)
        {
            if (seat < 0 || seat >= SeatCount || !_isInput[seat] || start < 0 || count < 0) return 0;
            if (bytes.Length < count * PackedInput.Bytes || start > _known[seat]) return 0;
            int added = 0;
            for (int i = 0; i < count; i++)
            {
                int frame = start + i;
                PackedInput input = PackedInput.Read(bytes.Slice(i * PackedInput.Bytes, PackedInput.Bytes));
                if (frame < _known[seat])
                {
                    if (!Get(seat, frame).Equals(input)) Conflicts++;
                    continue;
                }

                if (!Append(seat, frame, input)) break;
                added++;
            }

            return added;
        }

        /// <summary>그 자리를 frame 부터 AI 가 맡는다. 이미 정해졌으면 그대로 둔다 (번복하지 않는다).</summary>
        public bool SetAiFrom(int seat, int frame)
        {
            if (!_isInput[seat] || _aiFrom[seat] != NoTakeOver) return false;
            _aiFrom[seat] = frame;
            return true;
        }

        /// <summary>그 프레임이 확정됐는가: 입력 자리 모두가 그 프레임의 입력이나 AI 표시를 가졌다.</summary>
        public bool IsConfirmed(int frame)
        {
            for (int i = 0; i < SeatCount; i++)
            {
                if (_isInput[i] && frame >= _known[i] && frame < _aiFrom[i]) return false;
            }

            return true;
        }

        /// <summary>그 프레임에 입력이 아직 없는 자리의 비트 (누구를 기다리는가).</summary>
        public int WaitingMask(int frame)
        {
            int mask = 0;
            for (int i = 0; i < SeatCount; i++)
            {
                if (_isInput[i] && frame >= _known[i] && frame < _aiFrom[i]) mask |= 1 << i;
            }

            return mask;
        }

        /// <summary>그 프레임에 사람의 입력을 쓰는 자리의 비트.</summary>
        public int HandMask(int frame)
        {
            int mask = 0;
            for (int i = 0; i < SeatCount; i++)
            {
                if (_isInput[i] && frame < _aiFrom[i]) mask |= 1 << i;
            }

            return mask;
        }

        /// <summary>그 프레임부터 AI 가 맡는 자리의 비트.</summary>
        public int TakeOverMask(int frame)
        {
            int mask = 0;
            for (int i = 0; i < SeatCount; i++)
            {
                if (_isInput[i] && _aiFrom[i] == frame) mask |= 1 << i;
            }

            return mask;
        }

        /// <summary>
        /// 그 자리의 start 부터 count 프레임을 묶음에 옮겨 적는다. 적힌 프레임 (0..Known−1) 안이어야 한다:
        /// 부르는 쪽이 남이 보낸 값 (받았다고 알려 온 끝) 을 제 기록 안으로 자른 뒤에 부른다.
        /// </summary>
        internal void CopyRun(int seat, int start, int count, ref NetWriter w)
        {
            if (count <= 0) return;
            if (start < 0 || start + count > _known[seat]) throw new ArgumentOutOfRangeException(nameof(start));
            w.Bytes(new ReadOnlySpan<byte>(_bytes[seat], start * PackedInput.Bytes, count * PackedInput.Bytes));
        }

        // 턴이 어림보다 길면 늘린다 (히트스톱이 아주 많은 턴). 보통은 일어나지 않는다.
        private void Reserve(int frames)
        {
            if (frames <= _capacity) return;
            int capacity = _capacity;
            while (capacity < frames) capacity *= 2;
            for (int i = 0; i < _bytes.Length; i++)
            {
                Array.Resize(ref _bytes[i], capacity * PackedInput.Bytes);
            }

            _capacity = capacity;
        }
    }
}
