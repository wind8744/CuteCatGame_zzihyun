using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using CatGames.CatGolf.Audio;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Editor;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>들여온 소리가 표(sounds.json)와 같은지, 섞는 법의 셈이 README 와 같은지 본다.</summary>
    public sealed class GolfAudioTests
    {
        private const int CourseCount = 4;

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
            for (int course = 0; course < CourseCount; course++) AssertLayers(Set.GetCourse(course).Song);
            AssertLayers(Set.EndingSong);
        }

        [Test]
        public void EveryScreen_HasItsOwnSong()
        {
            var songs = new HashSet<AudioClip> { Set.CreditsSong, Set.EndingSong.Low };
            for (int course = 0; course < CourseCount; course++) songs.Add(Set.GetCourse(course).Song.Low);
            foreach (StoryPage page in Enum.GetValues(typeof(StoryPage))) songs.Add(Set.GetStorySong(page));
            Assert.AreEqual(2 + CourseCount + Enum.GetValues(typeof(StoryPage)).Length, songs.Count);
            CollectionAssert.DoesNotContain(songs, null);
            Assert.AreSame(Set.GetCourse(0).Song.Low, Set.TitleSong.Low, "타이틀은 거실의 곡이다");
        }

        [Test]
        public void EveryBall_HasALoopAndACupSound()
        {
            foreach (BallKind ball in Enum.GetValues(typeof(BallKind)))
            {
                BallSounds sounds = Set.GetBall(ball);
                Assert.IsTrue(Set.Get(sounds.Loop).Loop, ball + " 의 고리");
                Assert.IsFalse(Set.Get(sounds.Cup).Loop, ball + " 의 컵");
                if (ball != BallKind.Bell) Assert.AreEqual("Ball" + ball, sounds.Loop.ToString());
            }
        }

        [Test]
        public void BallPitch_FollowsTheSpeedExceptForTunedBalls()
        {
            Assert.AreEqual(1f, Set.BallPitchOf(BallKind.Yarn, 3.4f), 1e-4f);
            Assert.AreEqual(0.75f, Set.BallPitchOf(BallKind.Yarn, 0.5f), 1e-4f);
            Assert.AreEqual(1.25f, Set.BallPitchOf(BallKind.Yarn, 9f), 1e-4f);
            Assert.AreEqual(1f, Set.BallPitchOf(BallKind.Moon, 9f), 1e-4f);
        }

        // 방의 바깥 테와 방 안에 선 벽은 재질이 다르다
        [Test]
        public void RoomRim_TellsTheRimFromAWallInside()
        {
            HoleData hole = HoleText.Parse("size 8 8 / par 3 / tee 0 1 / cup 0 7 / wall high -3 0.4 3 0.4 3 7.6 -3 7.6 close / wall high -3 4 1 4 / box high 1.5 5 2 5.5");
            var rim = new RoomRim(hole);
            Assert.IsTrue(rim.IsRim(new Vector2(2.8f, 3f)), "오른쪽 테");
            Assert.IsTrue(rim.IsRim(new Vector2(0f, 0.6f)), "아래쪽 테");
            Assert.IsTrue(rim.IsRim(new Vector2(-2.8f, 7.4f)), "모서리");
            Assert.IsFalse(rim.IsRim(new Vector2(0f, 3.8f)), "가운데로 나온 벽");
            Assert.IsFalse(rim.IsRim(new Vector2(0f, 4.2f)), "가운데로 나온 벽의 뒤");
            Assert.IsFalse(rim.IsRim(new Vector2(1.75f, 4.8f)), "방 안의 덩이");
        }

        private static void AssertLayers(LayeredSong song)
        {
            Assert.AreEqual(song.Low.samples, song.Top.samples, song.Low.name);
            Assert.AreEqual(song.Low.frequency, song.Top.frequency, song.Low.name);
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
