using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using CatGames.CatGolf.Audio;
using CatGames.CatGolf.Editor;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>들여온 소리가 표(sounds.json)와 같은지, 섞는 법의 셈이 README 와 같은지 본다.</summary>
    public sealed class GolfAudioTests
    {
        private static SoundSetAsset Set => AssetDatabase.LoadAssetAtPath<SoundSetAsset>(GolfPaths.SoundSet);

        [Test]
        public void Clips_AreImportedAsTheTableSays()
        {
            foreach (KeyValuePair<string, JToken> pair in GolfAudioBuilder.ReadSounds())
            {
                var sound = (JObject)pair.Value;
                string path = GolfAudioBuilder.PathOf(sound);
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                AudioImporterSampleSettings expected = GolfAudioBuilder.SettingsOf(sound);
                Assert.AreEqual(expected.loadType, importer.defaultSampleSettings.loadType, path);
                Assert.AreEqual(expected.compressionFormat, importer.defaultSampleSettings.compressionFormat, path);
                Assert.AreEqual(expected.preloadAudioData, importer.defaultSampleSettings.preloadAudioData, path);
                Assert.AreEqual((bool)sound["forceToMono"], importer.forceToMono, path);
            }
        }

        [Test]
        public void EverySoundId_HasClips()
        {
            foreach (GolfSoundId id in Enum.GetValues(typeof(GolfSoundId))) Assert.IsNotNull(Set.Get(id), id.ToString());
        }

        [Test]
        public void Music_TwoLayers_HaveTheSameLength()
        {
            Assert.AreEqual(Set.MusicLow.samples, Set.MusicTop.samples);
        }

        [Test]
        public void BellMix_AtAnySpeed_KeepsTheSamePower()
        {
            SoundSetAsset set = Set;
            for (float speed = 0f; speed < 9f; speed += 0.1f) Assert.AreEqual(1f, set.BellMixOf(speed).sqrMagnitude, 1e-4f, "빠르기 " + speed);
        }

        [Test]
        public void Tap_ByStrength_HasThreeSounds()
        {
            Assert.AreEqual(GolfSoundId.TapSoft, Set.TapOf(0.1f));
            Assert.AreEqual(GolfSoundId.TapMid, Set.TapOf(0.5f));
            Assert.AreEqual(GolfSoundId.TapHard, Set.TapOf(0.9f));
        }
    }
}
