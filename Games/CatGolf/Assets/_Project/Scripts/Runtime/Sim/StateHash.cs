using System;

namespace CatGames.CatGolf.Sim
{
    /// <summary>상태의 지문 (FNV-1a 를 8바이트씩). 두 판이 마지막 자리까지 같은지 본다.</summary>
    public struct StateHash
    {
        private const ulong Offset = 14695981039346656037UL;
        private const ulong Prime = 1099511628211UL;

        private ulong _value;

        public ulong Value => _value ^ Offset;

        public void Add(long value)
        {
            _value = (_value ^ (ulong)value) * Prime;
            _value ^= _value >> 32;
        }

        public void Add(double value)
        {
            Add(BitConverter.DoubleToInt64Bits(value));
        }

        /// <summary>한 틱의 공과 고양이를 더한다.</summary>
        public void Add(in BallState ball, in CatState cat)
        {
            Add(ball.X);
            Add(ball.Y);
            Add(ball.VelocityX);
            Add(ball.VelocityY);
            Add((long)ball.Touch | ((long)ball.Bounces << 8) | ((long)ball.AirTicks << 24) | ((long)ball.HoldTicks << 40));
            Add(cat.X);
            Add(cat.Y);
            Add((long)cat.Mode | (cat.HasCatnip ? 256L : 0L));
        }
    }
}
