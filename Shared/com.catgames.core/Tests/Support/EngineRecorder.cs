using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Unity.Collections;
using UnityEngine;

namespace CatGames.Core.TestSupport
{
    /// <summary>
    /// 엔진이 섞은 소리를 16 비트 WAV 로 적는다 (AudioRenderer: 장치로는 나가지 않는다). 프레임을 60 으로 묶고 실제 시간보다 빨리 가지 않게 한다 (재생기의 틈과 페이드는 실제 시간으로 잰다).
    /// 만든 뒤 프레임마다 `yield return recorder.NextFrame()` 을 부르고, 끝나면 Dispose 한다. 게임의 녹음 시험이 함께 쓴다.
    /// </summary>
    public sealed class EngineRecorder : IDisposable
    {
        private const int FramesPerSecond = 60;
        private const int HeaderBytes = 44;
        private const int SampleBytes = 2;

        private readonly BinaryWriter _file;
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private readonly int _rate = AudioSettings.outputSampleRate;
        private readonly int _channels;
        private readonly int _previousFrameRate;
        private long _samples;
        private long _frames;

        /// <summary>path 에 적기 시작한다.</summary>
        public EngineRecorder(string path)
        {
            _channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
            _previousFrameRate = Time.captureFramerate;
            Time.captureFramerate = FramesPerSecond;
            _file = new BinaryWriter(File.Create(path));
            _file.Write(new byte[HeaderBytes]);
            if (AudioRenderer.Start()) return;

            // 만들다 던지면 Dispose 가 불리지 않는다. 묶은 프레임과 열린 파일이 다음 시험으로 넘어가지 않게 여기서 되돌린다
            Time.captureFramerate = _previousFrameRate;
            _file.Dispose();
            throw new InvalidOperationException("AudioRenderer 를 시작하지 못했다");
        }

        /// <summary>지금까지 적은 길이 (초).</summary>
        public float Seconds => _samples / (float)_rate;

        /// <summary>한 프레임을 흘리고 그동안 난 소리를 적는다.</summary>
        public IEnumerator NextFrame()
        {
            yield return null;
            int count = AudioRenderer.GetSampleCountForCaptureFrame();
            using (var buffer = new NativeArray<float>(count * _channels, Allocator.Temp))
            {
                // 받을 것이 없어도 부른다: 부르지 않으면 그 뒤로 하나도 쌓이지 않는다 (실측 6000.6)
                if (AudioRenderer.Render(buffer) && count > 0)
                {
                    for (int i = 0; i < buffer.Length; i++) _file.Write((short)(Mathf.Clamp(buffer[i], -1f, 1f) * short.MaxValue));
                    _samples += count;
                }
            }

            _frames++;
            while (_clock.Elapsed.TotalSeconds < _frames / (double)FramesPerSecond) Thread.Sleep(1);
        }

        /// <summary>녹음을 멈추고 머리말을 채워 파일을 닫는다.</summary>
        public void Dispose()
        {
            AudioRenderer.Stop();
            Time.captureFramerate = _previousFrameRate;
            int bytes = (int)(_samples * _channels * SampleBytes);
            _file.Seek(0, SeekOrigin.Begin);
            _file.Write(new[] { 'R', 'I', 'F', 'F' });
            _file.Write(HeaderBytes - 8 + bytes);
            _file.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
            _file.Write(16);
            _file.Write((short)1);
            _file.Write((short)_channels);
            _file.Write(_rate);
            _file.Write(_rate * _channels * SampleBytes);
            _file.Write((short)(_channels * SampleBytes));
            _file.Write((short)(SampleBytes * 8));
            _file.Write(new[] { 'd', 'a', 't', 'a' });
            _file.Write(bytes);
            _file.Dispose();
        }
    }
}
