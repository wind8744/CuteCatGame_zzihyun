using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using CatGames.CatPool.Audio;
using CatGames.CatPool.Editor;
using CatGames.Core.Audio;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>소리의 표와 에셋이 맞고, 부딪히는 소리를 섞는 셈이 한도를 지킨다.</summary>
    public sealed class PoolAudioTests
    {
        private const float Frame = 1f / 60f;
        private const int PackSamples = 64;
        private static readonly PoolSoundId[] s_balls = { PoolSoundId.BallSoft, PoolSoundId.BallMid, PoolSoundId.BallHard };

        [Test]
        public void Files_AndTheTable_AreTheSameSet_AndImportedAsItSays()
        {
            JObject sounds = PoolAudioBuilder.ReadSounds();
            string[] told = sounds.Properties().Select(sound => PoolAudioBuilder.PathOf((JObject)sound.Value)).OrderBy(path => path, StringComparer.Ordinal).ToArray();
            string[] files = Directory.GetFiles(PoolPaths.AudioFolder, "*.wav", SearchOption.AllDirectories).Select(path => path.Replace('\\', '/')).OrderBy(path => path, StringComparer.Ordinal).ToArray();
            CollectionAssert.AreEqual(files, told);
            foreach (JProperty sound in sounds.Properties())
            {
                var row = (JObject)sound.Value;
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(PoolAudioBuilder.PathOf(row));
                var importer = (AudioImporter)AssetImporter.GetAtPath(PoolAudioBuilder.PathOf(row));

                // ADPCM 은 표본을 묶음으로 채운다. 고리는 Vorbis 라 꼭 같아야 이음매가 산다.
                var samples = (int)row["samples"];
                bool isPacked = importer.defaultSampleSettings.compressionFormat == AudioCompressionFormat.ADPCM;
                Assert.AreEqual(isPacked ? (samples + PackSamples - 1) / PackSamples * PackSamples : samples, clip.samples, sound.Name);
                Assert.AreEqual(PoolAudioBuilder.SettingsOf(row), importer.defaultSampleSettings, sound.Name);
                Assert.AreEqual((bool)row["forceToMono"], importer.forceToMono, sound.Name);
            }
        }

        [Test]
        public void SoundSet_HasEverySoundAndBothSongs()
        {
            var set = AssetDatabase.LoadAssetAtPath<SoundSetAsset>(PoolPaths.SoundSet);
            foreach (PoolSoundId id in Enum.GetValues(typeof(PoolSoundId)))
            {
                SoundCue cue = set.Get(id);
                Assert.Greater(cue.ClipCount, 0, id.ToString());
                for (int i = 0; i < cue.ClipCount; i++) Assert.IsNotNull(cue.GetClip(i), id.ToString());
            }

            Assert.IsNotNull(set.Night);
            Assert.IsNotNull(set.Morning);
            Assert.AreNotSame(set.Night, set.Morning);
            foreach (string id in new[] { PoolAudioBuilder.TapCue, PoolAudioBuilder.BackCue })
            {
                Assert.AreEqual(1, AssetDatabase.LoadAssetAtPath<SoundCueAsset>(PoolPaths.SoundCues + id + ".asset").Cue.ClipCount, id);
            }
        }

        [Test]
        public void Hits_MoreThanSixInAFrame_KeepTheSixStrongest()
        {
            var mix = new HitMix();
            mix.Begin(Frame);
            foreach (float strength in new[] { 0.2f, 0.9f, 0.05f, 0.5f, 0.3f, 0.7f, 0.02f, 0.6f, 0.4f }) mix.AddBall(strength, 0f);
            for (int i = 0; i < 3; i++) mix.AddCushion(0.01f, 0f);
            mix.Settle();

            Assert.AreEqual(HitMix.MostPerFrame, mix.Count);
            for (int i = 0; i < mix.Count; i++) CollectionAssert.DoesNotContain(new[] { PoolSoundId.BallSoft, PoolSoundId.Cushion }, mix[i].Id);
        }

        [Test]
        public void Hits_InRowsOfFrames_NeverAddUpToMoreThanTheRoom()
        {
            // 공 아홉이 네 프레임에 걸쳐 흩어지는 것을 가장 나쁘게 잡은 것: 꼭대기가 모두 겹친다
            const float MostLoad = 1.25f;
            var mix = new HitMix();
            for (int frame = 0; frame < 4; frame++)
            {
                mix.Begin(Frame);
                for (int i = 0; i < 9; i++) mix.AddBall(1f, 0f);
                mix.Settle();
                float sum = 0f;
                for (int i = 0; i < mix.Count; i++) sum += mix[i].Peak;
                Assert.LessOrEqual(sum, MostLoad + 0.001f, "프레임 " + frame);
                Assert.Greater(sum, 0.3f, "뒤의 부딪힘이 사라졌다: 프레임 " + frame);
            }
        }

        [Test]
        public void Ball_TheHarder_TheLouder_WithoutAStepBetweenTheLayers()
        {
            // 표의 크기와 트는 크기를 더한 것이 빠르기를 따라 이어진다
            var levels = new Dictionary<PoolSoundId, float>();
            foreach (JProperty sound in PoolAudioBuilder.ReadSounds().Properties())
            {
                foreach (PoolSoundId id in s_balls)
                {
                    if ("Ball" + ((string)sound.Value["cue"] ?? string.Empty).Replace("Ball_", string.Empty) == id.ToString()) levels[id] = (float)sound.Value["lufs"];
                }
            }

            const float MostStep = 1.5f;

            // 아주 느린 데에서는 한 칸이 곱절이라 데시벨의 걸음이 원래 크다. 층은 그 위에서 바뀐다.
            const int Crawl = 8;
            float before = float.NegativeInfinity;
            float pitch = 0f;
            PoolSoundId layer = PoolSoundId.BallSoft;
            var mix = new HitMix();
            for (int i = 1; i <= 100; i++)
            {
                mix.Begin(1f);
                mix.AddBall(i / 100f, 0f);
                mix.Settle();
                Assert.AreEqual(1, mix.Count);
                float level = levels[mix[0].Id] + 20f * Mathf.Log10(mix[0].Volume);
                Assert.Greater(level, before - 0.6f, "빠르기 " + i + " 에서 작아진다");
                if (i > Crawl) Assert.Less(level - before, MostStep, "빠르기 " + i + " 에서 튄다");
                if (mix[0].Id == layer) Assert.GreaterOrEqual(mix[0].Pitch, pitch, "빠르기 " + i);
                before = level;
                pitch = mix[0].Pitch;
                layer = mix[0].Id;
            }

            Assert.AreEqual(PoolSoundId.BallHard, layer);
        }
    }
}
