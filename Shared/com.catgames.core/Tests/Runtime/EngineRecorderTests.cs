using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.Core.TestSupport;
using Object = UnityEngine.Object;

namespace CatGames.Core.Tests
{
    /// <summary>엔진 녹음기: 엔진이 섞은 소리가 읽을 수 있는 WAV 로 남고, 끝나면 프레임 묶기를 되돌린다.</summary>
    public sealed class EngineRecorderTests
    {
        private const int Rate = 44100;
        private const int HeaderBytes = 44;
        private const int DataSizeOffset = 40;
        private const float Seconds = 0.5f;
        private const float Loudness = 0.5f;

        private string _path;
        private GameObject _listener;
        private AudioClip _tone;

        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine(Application.temporaryCachePath, "EngineRecorderTests.wav");
            _listener = new GameObject("Listener", typeof(AudioListener), typeof(AudioSource));
            var samples = new float[Rate];
            for (int i = 0; i < samples.Length; i++) samples[i] = Loudness * Mathf.Sin(2f * Mathf.PI * 440f * i / Rate);
            _tone = AudioClip.Create("Tone", Rate, 1, Rate, false);
            _tone.SetData(samples, 0);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_listener);
            Object.DestroyImmediate(_tone);
            File.Delete(_path);
        }

        [UnityTest]
        public IEnumerator Record_Tone_WritesItAsWav()
        {
            int frameRate = Time.captureFramerate;
            var source = _listener.GetComponent<AudioSource>();
            source.clip = _tone;
            source.loop = true;
            using (var recorder = new EngineRecorder(_path))
            {
                source.Play();
                for (int i = 0; recorder.Seconds < Seconds; i++)
                {
                    Assert.Less(i, 600, "소리가 쌓이지 않는다");
                    yield return recorder.NextFrame();
                }
            }

            Assert.AreEqual(frameRate, Time.captureFramerate);
            byte[] file = File.ReadAllBytes(_path);
            Assert.AreEqual(file.Length - HeaderBytes, BitConverter.ToInt32(file, DataSizeOffset), "머리말의 길이가 맞다");
            int loudest = 0;
            for (int i = HeaderBytes; i + 1 < file.Length; i += 2) loudest = Mathf.Max(loudest, Mathf.Abs((int)BitConverter.ToInt16(file, i)));
            Assert.Greater(loudest, short.MaxValue / 10, "소리가 담겼다");
        }
    }
}
