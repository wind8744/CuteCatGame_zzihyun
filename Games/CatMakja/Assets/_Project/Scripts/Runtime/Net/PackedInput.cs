using System;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 한 프레임의 입력을 3 바이트로 줄인 것 (M2 §3.1): 스틱 둘 (−127..127), 단추 비트. 오가는 것도, 내 시뮬에 넣는 것도 이 값이다:
    /// 줄이는 셈은 보내는 기기에서 한 번만 일어나고, 푸는 셈 (정수 ÷ 127) 은 어느 기기에서나 같다.
    /// </summary>
    public readonly struct PackedInput : IEquatable<PackedInput>
    {
        /// <summary>묶음에 실리는 바이트 수.</summary>
        public const int Bytes = 3;

        /// <summary>단추 비트: 밀치기를 쥐고 있다, 소품 단추를 막 눌렀다, 조준 보정을 켰다.</summary>
        public const int ShoveBit = 1;
        public const int ItemPressBit = 2;
        public const int AimAssistBit = 4;

        private const int Scale = 127;

        public PackedInput(sbyte x, sbyte y, byte bits)
        {
            X = x;
            Y = y;
            Bits = bits;
        }

        public sbyte X { get; }
        public sbyte Y { get; }
        public byte Bits { get; }

        /// <summary>밀치기를 쥐고 있는가.</summary>
        public bool Shove => (Bits & ShoveBit) != 0;

        /// <summary>이 프레임에 소품 단추를 막 눌렀는가.</summary>
        public bool ItemPress => (Bits & ItemPressBit) != 0;
        public bool AimAssist => (Bits & AimAssistBit) != 0;

        /// <summary>
        /// 이 입력 다음 프레임의 예측: 스틱과 쥠 (밀치기, 조준 보정) 은 그대로, 누름 (소품) 은 0.
        /// 누름을 되풀이하면 예측하는 프레임마다 세계의 누름 기억이 다시 채워진다 (M2 검토 1.4).
        /// </summary>
        public PackedInput Predicted => new PackedInput(X, Y, (byte)(Bits & ~ItemPressBit));

        public static PackedInput Pack(SimInput input)
        {
            int bits = (input.Shove ? ShoveBit : 0) | (input.ItemPress ? ItemPressBit : 0) | (input.AimAssist ? AimAssistBit : 0);
            return new PackedInput(Axis(input.MoveX), Axis(input.MoveY), (byte)bits);
        }

        /// <summary>바이트 셋에서 읽는다.</summary>
        public static PackedInput Read(ReadOnlySpan<byte> bytes)
        {
            return new PackedInput((sbyte)bytes[0], (sbyte)bytes[1], bytes[2]);
        }

        /// <summary>바이트 셋에 쓴다.</summary>
        public void Write(Span<byte> bytes)
        {
            bytes[0] = (byte)X;
            bytes[1] = (byte)Y;
            bytes[2] = Bits;
        }

        /// <summary>시뮬에 넣는 입력. 사람은 Item (쥔 소품 단추) 을 쓰지 않는다.</summary>
        public SimInput Unpack()
        {
            return new SimInput
            {
                MoveX = X / (float)Scale,
                MoveY = Y / (float)Scale,
                Shove = Shove,
                ItemPress = ItemPress,
                AimAssist = AimAssist,
            };
        }

        public bool Equals(PackedInput other)
        {
            return X == other.X && Y == other.Y && Bits == other.Bits;
        }

        public override bool Equals(object obj)
        {
            return obj is PackedInput other && Equals(other);
        }

        public override int GetHashCode()
        {
            return (byte)X | ((byte)Y << 8) | (Bits << 16);
        }

        // 반올림해 −127..127 로. 숫자가 아닌 값은 0 이다.
        private static sbyte Axis(float value)
        {
            if (!(value >= -1f)) value = value < 0f ? -1f : 0f;
            if (value > 1f) value = 1f;
            float scaled = value * Scale;
            return (sbyte)(int)(scaled >= 0f ? scaled + 0.5f : scaled - 0.5f);
        }
    }
}
