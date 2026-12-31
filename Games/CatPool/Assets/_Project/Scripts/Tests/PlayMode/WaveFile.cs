#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>EngineRecorder 가 적은 WAV 를 읽어 잰다 (왼쪽과 오른쪽을 섞지 않고 둘 다 본다).</summary>
    internal sealed class WaveFile
    {
        private const int HeaderBytes = 44;
        private const int ChannelsAt = 22;
        private const int RateAt = 24;

        private readonly float[] _samples;

        public WaveFile(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            Channels = BitConverter.ToInt16(bytes, ChannelsAt);
            Rate = BitConverter.ToInt32(bytes, RateAt);
            _samples = new float[(bytes.Length - HeaderBytes) / 2];
            for (int i = 0; i < _samples.Length; i++) _samples[i] = BitConverter.ToInt16(bytes, HeaderBytes + i * 2) / (float)short.MaxValue;
        }

        public int Channels { get; }
        public int Rate { get; }
        public float Seconds => _samples.Length / (float)(Rate * Channels);

        public float PeakOf(float from, float to)
        {
            float most = 0f;
            for (int i = At(from); i < At(to); i++) most = Mathf.Max(most, Mathf.Abs(_samples[i]));
            return most;
        }

        public float RmsOf(float from, float to)
        {
            double sum = 0.0;
            int first = At(from);
            int last = At(to);
            for (int i = first; i < last; i++) sum += _samples[i] * _samples[i];
            return last > first ? (float)Math.Sqrt(sum / (last - first)) : 0f;
        }

        /// <summary>이웃한 두 표본의 가장 큰 차이. 끊긴 데가 있으면 크다.</summary>
        public float StepOf(float from, float to)
        {
            float most = 0f;
            for (int i = At(from) + Channels; i < At(to); i++) most = Mathf.Max(most, Mathf.Abs(_samples[i] - _samples[i - Channels]));
            return most;
        }

        /// <summary>한도에 닿은 표본의 수. 녹음기가 1 에서 자르므로 하나라도 있으면 찌그러진 것이다.</summary>
        public int CountClipped()
        {
            const float Most = 0.9999f;
            int count = 0;
            foreach (float sample in _samples)
            {
                if (Mathf.Abs(sample) >= Most) count++;
            }

            return count;
        }

        private int At(float seconds) => Mathf.Clamp((int)(seconds * Rate), 0, _samples.Length / Channels) * Channels;
    }
}
#endif
