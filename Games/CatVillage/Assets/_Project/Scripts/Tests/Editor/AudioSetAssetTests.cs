using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Audio;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Cats;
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
        public void Volumes_AreNeverAboveOne()
        {
            // 재생기의 크기는 1 에서 잘린다. 넘으면 층과 비율이 소리 없이 어긋난다
            foreach ((SoundId id, SoundCue cue) in Cues())
            {
                Assert.LessOrEqual(cue.Volume, 1f, id + " 의 음량");
            }

            for (int i = 0; i < _audio.CatVoiceCount; i++)
            {
                CatVoiceEntry cat = _audio.GetCatVoice(i);
                foreach (CatVoiceId voice in Enum.GetValues(typeof(CatVoiceId)))
                {
                    Assert.LessOrEqual(cat.Voice.Get(voice).Volume * _audio.CatVoiceScale, 1f, cat.Id + " 의 " + voice);
                }
            }

            Assert.LessOrEqual(_audio.Music.SongVolume, 1f, "곡");
            Assert.LessOrEqual(_audio.Music.AmbienceVolume * _audio.Music.AloneScale, 1f, "곡이 없을 때의 환경음");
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
            // 음이 있는 소리의 높이를 흔들면 음계 밖으로 나간다 (S1). 흔드는 것은 음이 없는 손일과 걸음, 음계가 없는 생물의 목소리다
            var noisy = new HashSet<SoundId>
            {
                SoundId.FarmTill, SoundId.FarmPlant, SoundId.FarmWater, SoundId.AtelierLoad, SoundId.FishCast, SoundId.FishReel, SoundId.PetPat,
                SoundId.EatMunch, SoundId.DecorPlace, SoundId.DecorTake, SoundId.ShipDrop, SoundId.DoorOpen, SoundId.DoorClose,
            };
            for (SoundId id = SoundId.ChickenCluck; id <= SoundId.StepPath; id++)
            {
                noisy.Add(id);
            }

            foreach ((SoundId id, SoundCue cue) in Cues())
            {
                Assert.AreEqual(noisy.Contains(id), cue.PitchJitter > 0f, id + " 의 높이 흔들기");
            }
        }

        [TestCase(SoundId.FishReel, SoundTier.Step)]
        [TestCase(SoundId.UiSelect, SoundTier.Step)]
        [TestCase(SoundId.StepGrass, SoundTier.Step)]
        [TestCase(SoundId.StepPath, SoundTier.Step)]
        [TestCase(SoundId.CowMoo, SoundTier.Small)]
        [TestCase(SoundId.OtterHuff, SoundTier.Small)]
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
        public void Vibration_OfSound_IsForRewardsAndTheTwoTheHandMustKnow()
        {
            foreach (SoundId id in Enum.GetValues(typeof(SoundId)))
            {
                SoundEntry entry = _audio.Get(id);
                SoundVibration expected = entry.Tier == SoundTier.Big ? SoundVibration.Success
                    : entry.Tier == SoundTier.Mid || id == SoundId.FishBite || id == SoundId.AlmanacNew ? SoundVibration.Light
                    : SoundVibration.None;
                Assert.AreEqual(expected, entry.Vibration, id.ToString());
            }
        }

        [Test]
        public void Volume_IsLoweredOnlyWhereHeldWorkOverlaps()
        {
            // 누른 채 걸으면 겹쳐 커지는 밭일 셋. 나머지의 크기는 파일에 구워 있다
            foreach ((SoundId id, SoundCue cue) in Cues())
            {
                bool isHeldWork = id == SoundId.FarmTill || id == SoundId.FarmPlant || id == SoundId.FarmWater;
                Assert.AreEqual(isHeldWork, cue.Volume < 1f, id + " 의 음량");
            }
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
        public void CatVoices_AreTheVillageCats_AndOnlyKkamiIsShy()
        {
            var ids = new List<string>();
            for (int i = 0; i < _audio.CatVoiceCount; i++)
            {
                CatVoiceEntry cat = _audio.GetCatVoice(i);
                ids.Add(cat.Id);
                Assert.AreEqual("SO_CatVoice_" + cat.Id, cat.Voice.name, cat.Id + " 의 목소리");
                Assert.AreEqual(cat.Id == "Kkami" ? 0.5f : 1f, cat.TalkChance, cat.Id + " 의 말수");
            }

            CollectionAssert.AreEquivalent(new[] { "Hero", "Mochi", "Nabi", "Kkami" }, ids);
            Assert.IsFalse(_audio.TryGetCatVoice("Ghost", out CatVoiceEntry _), "없는 고양이에게 목소리가 있다");
        }

        [Test]
        public void CreatureVoices_CoverEveryAnimalAndPet()
        {
            // 에셋의 표가 원본이다: 동물이나 펫이 늘면 목소리도 있어야 한다
            var ids = new List<string>();
            RanchSettings ranch = AssetDatabase.LoadAssetAtPath<RanchSettings>("Assets/_Project/Data/SO_RanchSettings_Main.asset");
            for (int i = 0; i < ranch.AnimalCount; i++)
            {
                ids.Add(ranch.GetAnimal(i).Id);
            }

            PetSettings pets = AssetDatabase.LoadAssetAtPath<PetSettings>("Assets/_Project/Data/SO_PetSettings_Main.asset");
            for (int i = 0; i < pets.PetCount; i++)
            {
                ids.Add(pets.GetPet(i).Id);
            }

            Assert.IsNotEmpty(ids);
            foreach (string id in ids)
            {
                Assert.IsTrue(_audio.TryGetCreatureVoice(id, out CreatureVoiceEntry voice), id + " 의 목소리가 없다");
                foreach (SoundId sound in new[] { voice.Happy, voice.Beg, voice.Sulk, voice.Huff })
                {
                    StringAssert.StartsWith(id, sound.ToString(), id + " 가 남의 소리를 낸다");
                }
            }

            Assert.IsFalse(_audio.TryGetCreatureVoice(null, out CreatureVoiceEntry _), "id 가 없는 알림에 목소리가 있다");
        }

        [TestCase("TILE_Path", SoundId.StepPath)]
        [TestCase("TILE_Portal", SoundId.StepPath)]
        [TestCase("TILE_Soil", SoundId.StepDirt)]
        [TestCase("TILE_Floor", SoundId.StepWood)]
        [TestCase("TILE_Door", SoundId.StepWood)]
        public void Floor_OfTile_HasItsStep(string tile, SoundId expected)
        {
            AssertStep(PlaceholderArt.TilesFolder + "/" + tile + ".asset", expected);
        }

        [Test]
        public void Floor_OfGrass_IsSnowOnlyInWinter()
        {
            for (int i = 0; i < GameCalendar.SeasonCount; i++)
            {
                var season = (Season)i;
                AssertStep(PlaceholderSeasons.GetGrassTilePath(season), season == Season.Winter ? SoundId.StepSnow : SoundId.StepGrass);
            }

            Assert.IsFalse(_audio.TryGetStep(null, out SoundId _), "빈 칸에 걸음 소리가 있다");
        }

        private void AssertStep(string tilePath, SoundId expected)
        {
            var tile = AssetDatabase.LoadAssetAtPath<TileBase>(tilePath);
            Assert.IsNotNull(tile, "타일이 없다: " + tilePath);
            Assert.IsTrue(_audio.TryGetStep(tile, out SoundId step), "걸음 소리가 없다: " + tilePath);
            Assert.AreEqual(expected, step, tilePath);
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

        [Test]
        public void Music_EveryId_HasItsFile_AndEveryFileIsUsedOnce()
        {
            MusicSettings music = _audio.Music;
            var used = new List<string>();
            foreach (SongId id in Enum.GetValues(typeof(SongId)))
            {
                AddMusic(used, id == SongId.None, id.ToString(), music.GetSong(id), "BGM_");
            }

            foreach (AmbienceId id in Enum.GetValues(typeof(AmbienceId)))
            {
                AddMusic(used, id == AmbienceId.None, id.ToString(), music.GetAmbience(id), "BGM_Amb_");
            }

            var files = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { VillageAudioBuilder.MusicFolder }))
            {
                files.Add(AssetDatabase.GUIDToAssetPath(guid));
            }

            CollectionAssert.AreEquivalent(files, used);
            Assert.AreEqual("Village", music.FestivalRegion.Id, "축제 곡이 나는 지역");
        }

        [Test]
        public void MusicImports_StreamSongsAndLoadAmbienceOnDemand()
        {
            // 북과 셰이커가 든 세 곡은 다른 곡보다 덜 누른다 (S9)
            string[] busySongs = { "BGM_Day_Spring_Full", "BGM_Day_Summer_Full", "BGM_Day_Autumn_Full" };
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { VillageAudioBuilder.MusicFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                bool isAmbience = clip.name.StartsWith("BGM_Amb_", StringComparison.Ordinal);
                Assert.AreEqual(isAmbience ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.Streaming, settings.loadType, clip.name);
                Assert.AreEqual(AudioCompressionFormat.Vorbis, settings.compressionFormat, clip.name);
                Assert.AreEqual(isAmbience || Array.IndexOf(busySongs, clip.name) >= 0 ? 0.45f : 0.4f, settings.quality, 0.001f, clip.name + " 의 품질");
                Assert.IsFalse(settings.preloadAudioData, clip.name + " 을 미리 읽는다");
                Assert.IsTrue(importer.loadInBackground, clip.name + " 을 앞에서 읽는다");
                Assert.AreEqual(clip.name == "BGM_Amb_Water" ? 1 : 2, clip.channels, clip.name + " 의 채널");
                Assert.AreEqual(44100, clip.frequency, clip.name + " 의 표본율");
                Assert.AreEqual(SoundImport.WavSeconds(path), clip.length, 0.05f, clip.name + " 의 길이");
            }
        }

        // 번호의 이름이 파일의 이름이다 (밑줄과 접두어를 뺀 것)
        private static void AddMusic(List<string> used, bool isNone, string id, AudioClip clip, string prefix)
        {
            Assert.AreEqual(isNone, clip == null, id + " 의 파일");
            if (isNone)
            {
                return;
            }

            StringAssert.StartsWith(prefix, clip.name);
            Assert.AreEqual(id, clip.name.Substring(prefix.Length).Replace("_", string.Empty), id + " 에 다른 파일이 들었다");
            used.Add(AssetDatabase.GetAssetPath(clip));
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
