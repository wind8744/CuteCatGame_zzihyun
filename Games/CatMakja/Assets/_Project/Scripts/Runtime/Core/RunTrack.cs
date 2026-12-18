using System;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Core
{
    /// <summary>턴 하나에서 깃발 고양이가 간 거리를 시각마다 적은 것. 진행 막대의 유령 표식과 결과 카드의 나란한 달리기가 읽는다.</summary>
    public sealed class RunTrack
    {
        // 이만큼의 틱마다 하나를 적는다
        private const int Stride = 6;

        private readonly float[] _progress;
        private int _count;

        /// <summary>ticks 는 턴의 가장 긴 길이다.</summary>
        public RunTrack(int ticks)
        {
            _progress = new float[ticks / Stride + 2];
        }

        public void Clear()
        {
            _count = 0;
        }

        public void Add(int clockTicks, float progress)
        {
            int slot = clockTicks / Stride;
            if (slot >= _progress.Length) return;
            _progress[slot] = progress;
            if (slot >= _count) _count = slot + 1;
        }

        /// <summary>그 시각까지 간 거리 (0..1). 턴이 끝난 뒤의 시각이면 마지막 거리다.</summary>
        public float At(int clockTicks)
        {
            return _count == 0 ? 0f : _progress[Math.Min(clockTicks / Stride, _count - 1)];
        }

        /// <summary>그 시각까지 간 거리를 사이를 이어 읽는다.</summary>
        public float At(float seconds)
        {
            float ticks = Math.Max(0f, seconds) * SimTuning.TicksPerSecond;
            float from = At((int)ticks);
            float share = ticks / Stride;
            return from + (At((int)ticks + Stride) - from) * (share - (int)share);
        }
    }
}
