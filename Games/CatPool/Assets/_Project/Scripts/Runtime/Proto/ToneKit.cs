using UnityEngine;
using CatGames.Core.Audio;

namespace CatGames.CatPool.Proto
{
    /// <summary>시제품의 소리를 코드로 만든다: 딱(공), 퉁(쿠션), 툭(앞발), 똑(벽시계). 진짜 소리는 S8b 에서 만든다. 씬을 열 때 한 번 만든다.</summary>
    internal static class ToneKit
    {
        private const int Rate = 44100;
        private const ulong NoiseSeed = 7;

        /// <summary>공끼리. 진짜에 가까운 것은 짧고 단단하고, 나무는 낮고 둥글고, 유리는 높고 오래 운다.</summary>
        public static SoundCue Ball(BallSound sound)
        {
            const int Voices = 6;
            const float Jitter = 0.03f;
            AudioClip clip;
            switch (sound)
            {
                case BallSound.Wood:
                    clip = Strike("BallWood", 0.09f, 0.25f, 0.004f, (820f, 0.022f, 0.8f), (1730f, 0.012f, 0.4f), (2650f, 0.006f, 0.2f));
                    break;
                case BallSound.Glass:
                    clip = Strike("BallGlass", 0.22f, 0.15f, 0.001f, (3150f, 0.06f, 0.5f), (5240f, 0.04f, 0.35f), (7910f, 0.02f, 0.2f));
                    break;
                default:
                    clip = Strike("BallReal", 0.07f, 0.5f, 0.0015f, (1950f, 0.009f, 0.7f), (3420f, 0.006f, 0.55f), (5600f, 0.003f, 0.35f));
                    break;
            }

            return new SoundCue(new[] { clip }, 1f, Jitter, Voices);
        }

        public static SoundCue Cushion()
        {
            const int Voices = 3;
            const float Volume = 0.8f;
            const float Jitter = 0.04f;
            return new SoundCue(new[] { Strike("Cushion", 0.18f, 0.18f, 0.008f, (118f, 0.045f, 0.9f), (236f, 0.02f, 0.35f)) }, Volume, Jitter, Voices);
        }

        public static SoundCue Tap()
        {
            return new SoundCue(new[] { Strike("Tap", 0.16f, 0.3f, 0.006f, (285f, 0.03f, 0.9f), (510f, 0.014f, 0.35f)) });
        }

        public static SoundCue Tick()
        {
            const float Volume = 0.45f;
            return new SoundCue(new[] { Strike("Tick", 0.05f, 0.2f, 0.001f, (1480f, 0.006f, 0.7f), (2900f, 0.003f, 0.3f)) }, Volume);
        }

        // 맞은 순간의 짧은 잡음과, 저마다의 빠르기로 잦아드는 음 몇
        private static AudioClip Strike(string name, float seconds, float noise, float noiseDecay, params (float Hertz, float Decay, float Level)[] tones)
        {
            const float Attack = 0.0006f;
            const float Peak = 0.85f;
            var samples = new float[(int)(seconds * Rate)];
            var random = new Sim.PoolRandom(NoiseSeed);
            float loudest = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float time = (float)i / Rate;
                float value = noise * (float)random.NextSigned() * Mathf.Exp(-time / noiseDecay);
                foreach ((float hertz, float decay, float level) in tones) value += level * Mathf.Sin(2f * Mathf.PI * hertz * time) * Mathf.Exp(-time / decay);
                float edge = Mathf.Min(1f, time / Attack) * Mathf.Min(1f, (seconds - time) / (seconds * 0.2f));
                samples[i] = value * edge;
                loudest = Mathf.Max(loudest, Mathf.Abs(samples[i]));
            }

            for (int i = 0; i < samples.Length; i++) samples[i] *= Peak / loudest;
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
