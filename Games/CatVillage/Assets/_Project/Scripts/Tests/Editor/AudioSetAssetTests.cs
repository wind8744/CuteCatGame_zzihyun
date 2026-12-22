using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using CatGames.CatVillage.Audio;
using CatGames.Core.Audio;
using CatGames.Core.Editor;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>소리 묶음 SO_AudioSet_Main 과 효과음의 들여오기 (M10e §4.6).</summary>
    public sealed class AudioSetAssetTests
    {
        private const int ChainSteps = 6;
        private const string ClipPrefix = "SFX_";

        private AudioSetAsset _audio;

        [SetUp]
        public void SetUp()
        {
            _audio = AssetDatabase.LoadAssetAtPath<AudioSetAsset>(VillageAudioBuilder.AudioSetPath);
            Assert.IsNotNull(_audio, "소리 묶음이 없다");
        }

        [Test]
        public void Sounds_EveryId_HasNamedClips()
        {
            Assert.AreEqual(Enum.GetValues(typeof(SoundId)).Length, _audio.SoundCount, "소리의 수");
            foreach ((SoundId id, SoundCue cue) in Cues())
            {
                Assert.Greater(cue.ClipCount, 0, id + " 에 파일이 없다");
                Assert.IsFalse(cue.Loop, id + " 가 고리다");
                Assert.Greater(cue.Volume, 0f, id + " 의 음량");

                // SoundId 의 이름이 파일의 이름이다 (밑줄과 변형의 번호를 뺀 것)
                for (int i = 0; i < cue.ClipCount; i++)
                {
                    AudioClip clip = cue.GetClip(i);
                    Assert.IsNotNull(clip, id + " 의 파일이 비었다");
                    StringAssert.StartsWith(ClipPrefix, clip.name);
                    string plain = clip.name.Substring(ClipPrefix.Length).Replace("_", string.Empty).TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
                    StringAssert.AreEqualIgnoringCase(id.ToString(), plain, id + " 에 다른 소리가 들었다");
                }
            }
        }

        [Test]
        public void Files_InSoundFolder_AreEachUsedOnce()
        {
            var used = new List<string>();
            foreach ((SoundId _, SoundCue cue) in Cues())
            {
                for (int i = 0; i < cue.ClipCount; i++)
                {
                    used.Add(AssetDatabase.GetAssetPath(cue.GetClip(i)));
                }
            }

            var files = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { VillageAudioBuilder.SoundFolder }))
            {
                files.Add(AssetDatabase.GUIDToAssetPath(guid));
            }

            CollectionAssert.AreEquivalent(files, used);
        }

        [Test]
        public void Chains_HaveOneCuePerStep_AndOthersHaveOne()
        {
            foreach (SoundId id in Enum.GetValues(typeof(SoundId)))
            {
                bool isChain = id == SoundId.FarmHarvest || id == SoundId.ForagePick || id == SoundId.RanchEgg || id == SoundId.RanchMilk;
                Assert.AreEqual(isChain ? ChainSteps : 1, _audio.Get(id).CueCount, id + " 의 칸");
            }
        }

        [Test]
        public void PitchJitter_IsZeroForTones()
        {
            // 음이 있는 소리의 높이를 흔들면 음계 밖으로 나간다 (S1). 흔드는 것은 음이 없는 손일뿐이다
            var noisy = new HashSet<SoundId>
            {
                SoundId.FarmTill, SoundId.FarmPlant, SoundId.FarmWater, SoundId.AtelierLoad, SoundId.FishCast, SoundId.FishReel, SoundId.PetPat,
                SoundId.EatMunch, SoundId.DecorPlace, SoundId.DecorTake, SoundId.ShipDrop, SoundId.DoorOpen, SoundId.DoorClose,
            };
            foreach ((SoundId id, SoundCue cue) in Cues())
            {
                Assert.AreEqual(noisy.Contains(id), cue.PitchJitter > 0f, id + " 의 높이 흔들기");
            }
        }

        [TestCase(SoundId.FishReel, SoundTier.Step)]
        [TestCase(SoundId.UiSelect, SoundTier.Step)]
        [TestCase(SoundId.UiSoftNo, SoundTier.Ui)]
        [TestCase(SoundId.UiPage, SoundTier.Ui)]
        [TestCase(SoundId.FarmHarvest, SoundTier.Small)]
        [TestCase(SoundId.ShopCoin, SoundTier.Small)]
        [TestCase(SoundId.MapTravel, SoundTier.Small)]
        [TestCase(SoundId.FishCatch, SoundTier.Mid)]
        [TestCase(SoundId.GiftLoved, SoundTier.Mid)]
        [TestCase(SoundId.QuestDeliver, SoundTier.Mid)]
        [TestCase(SoundId.JingleFestivalThanks, SoundTier.Mid)]
        [TestCase(SoundId.JingleSleep, SoundTier.Day)]
        [TestCase(SoundId.JingleMorningWinter, SoundTier.Day)]
        [TestCase(SoundId.JingleFriend, SoundTier.Big)]
        [TestCase(SoundId.JingleFestival, SoundTier.Big)]
        public void Tier_OfSound_FollowsTheTable(SoundId id, SoundTier expected)
        {
            Assert.AreEqual(expected, _audio.Get(id).Tier);
        }

        [Test]
        public void Extras_AreOnlyTheAlmanacSparkle()
        {
            foreach (SoundId id in Enum.GetValues(typeof(SoundId)))
            {
                Assert.AreEqual(id == SoundId.AlmanacNew, _audio.Get(id).IsExtra, id.ToString());
            }
        }

        [Test]
        public void Products_OfEveryAnimal_HaveASound()
        {
            foreach (string id in new[] { PlaceholderRanch.EggId, PlaceholderRanch.MilkId })
            {
                Assert.IsTrue(_audio.TryGetProductSound(id, out SoundId _), id + " 를 줍는 소리가 없다");
            }

            Assert.IsFalse(_audio.TryGetProductSound("Carrot", out SoundId _), "산출물이 아닌 것에 소리가 있다");
        }

        [Test]
        public void Imports_FollowNameAndLength()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { VillageAudioBuilder.SoundFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string clipName = Path.GetFileNameWithoutExtension(path);
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                bool isJingle = VillageAudioBuilder.IsJingle(clipName);
                
                // 들여온 소리의 길이는 압축 묶음만큼 늘어난다. 원본의 길이로 견준다
                bool isInstant = !isJingle && SoundImport.WavSeconds(path) <= 0.4f;

                Assert.AreEqual(!isJingle, importer.forceToMono, clipName + " 의 모노");
                Assert.AreEqual(isJingle ? 2 : 1, clip.channels, clipName + " 의 채널");
                Assert.IsTrue(settings.preloadAudioData, clipName + " 을 미리 읽지 않는다");
                Assert.IsFalse(importer.loadInBackground, clipName + " 을 뒤에서 읽는다");
                Assert.AreEqual(isInstant ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory, settings.loadType, clipName);
                bool isPlainNoise = isInstant && !VillageAudioBuilder.IsTone(clipName);
                Assert.AreEqual(isPlainNoise ? AudioCompressionFormat.ADPCM : AudioCompressionFormat.Vorbis, settings.compressionFormat, clipName);
            }
        }

        private IEnumerable<(SoundId, SoundCue)> Cues()
        {
            foreach (SoundId id in Enum.GetValues(typeof(SoundId)))
            {
                SoundEntry entry = _audio.Get(id);
                Assert.Greater(entry.CueCount, 0, id + " 에 소리가 없다");
                for (int i = 0; i < entry.CueCount; i++)
                {
                    yield return (id, entry.GetCue(i));
                }
            }
        }
    }
}
