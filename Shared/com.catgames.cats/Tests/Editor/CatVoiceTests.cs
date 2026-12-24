using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using CatGames.Core.Audio;

namespace CatGames.Cats.Editor.Tests
{
    /// <summary>
    /// CatVoiceBuilder 가 들여온 목소리와 만든 모음이 표대로인지 본다. 에셋이 없거나 다르면 메뉴 CatGames/Cats/Rebuild Voices 를 실행한다. 소리의 내용은 보지 않는다.
    /// </summary>
    public sealed class CatVoiceTests
    {
        private const float Tolerance = 0.001f;

        // 게임의 씬과 모음이 번호로 저장한다. 더하기만 하고, 가운데에 넣거나 바꾸지 않는다.
        [TestCase(CatVoiceId.Effort, 0)]
        [TestCase(CatVoiceId.Fling, 1)]
        [TestCase(CatVoiceId.Startle, 2)]
        [TestCase(CatVoiceId.Hiss, 3)]
        [TestCase(CatVoiceId.Meow, 4)]
        [TestCase(CatVoiceId.Happy, 5)]
        [TestCase(CatVoiceId.Sad, 6)]
        [TestCase(CatVoiceId.Purr, 7)]
        [TestCase(CatVoiceId.Trill, 8)]
        [TestCase(CatVoiceId.Yawn, 9)]
        public void Ids_KeepTheNumbersAssetsAreSavedWith(CatVoiceId id, int number)
        {
            Assert.AreEqual(number, (int)id);
        }

        [Test]
        public void Voices_EveryCat_HasEveryKindWithItsOwnClips()
        {
            var heard = new HashSet<AudioClip>();
            foreach (string cat in CatVoiceBuilder.Cats())
            {
                CatVoice voice = Load(cat);
                Assert.AreEqual(CatVoiceBuilder.RestSeconds(cat), voice.RestSeconds, Tolerance, cat);
                foreach (CatVoiceId id in CatVoiceBuilder.Ids())
                {
                    SoundCue cue = voice.Get(id);
                    Assert.AreEqual(CatVoiceBuilder.VariantCount(id), cue.ClipCount, cat + " " + id);
                    for (int i = 0; i < cue.ClipCount; i++)
                    {
                        AudioClip clip = cue.GetClip(i);
                        Assert.IsNotNull(clip, cat + " " + id + " " + i);
                        Assert.AreEqual(CatVoiceBuilder.ClipPath(cat, id, i), AssetDatabase.GetAssetPath(clip));
                        Assert.IsTrue(heard.Add(clip), clip.name + " 을 둘이 쓴다");
                    }
                }
            }
        }

        [Test]
        public void Voices_EveryCue_IsOneMouthAndOnlyThePurrLoops()
        {
            foreach (string cat in CatVoiceBuilder.Cats())
            {
                CatVoice voice = Load(cat);
                foreach (CatVoiceId id in CatVoiceBuilder.Ids())
                {
                    SoundCue cue = voice.Get(id);
                    Assert.AreEqual(1, cue.MaxVoices, cat + " " + id);
                    Assert.AreEqual(id == CatVoiceId.Purr, cue.Loop, cat + " " + id);
                    Assert.AreEqual(id == CatVoiceId.Purr, cue.PitchJitter == 0f, cat + " " + id);
                }
            }
        }

        [Test]
        public void Folder_HasNoClipTheVoicesDoNotUse()
        {
            var known = new HashSet<string>();
            foreach (string cat in CatVoiceBuilder.Cats())
            {
                foreach (CatVoiceId id in CatVoiceBuilder.Ids())
                {
                    for (int i = 0; i < CatVoiceBuilder.VariantCount(id); i++) known.Add(CatVoiceBuilder.ClipPath(cat, id, i));
                }
            }

            var found = new HashSet<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { CatVoiceBuilder.VoicesFolder })) found.Add(AssetDatabase.GUIDToAssetPath(guid));
            Assert.That(found, Is.EquivalentTo(known));
        }

        [Test]
        public void Clips_EveryFile_IsImportedByItsLength()
        {
            foreach (string cat in CatVoiceBuilder.Cats())
            {
                foreach (CatVoiceId id in CatVoiceBuilder.Ids())
                {
                    for (int i = 0; i < CatVoiceBuilder.VariantCount(id); i++)
                    {
                        string path = CatVoiceBuilder.ClipPath(cat, id, i);
                        var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                        AudioImporterSampleSettings actual = importer.defaultSampleSettings;
                        AudioImporterSampleSettings expected = CatVoiceBuilder.SettingsFor(clip.length);
                        Assert.AreEqual(expected.loadType, actual.loadType, path);
                        Assert.AreEqual(expected.compressionFormat, actual.compressionFormat, path);
                        Assert.AreEqual(expected.quality, actual.quality, Tolerance, path);
                        Assert.IsTrue(actual.preloadAudioData, path);
                        Assert.IsTrue(importer.forceToMono, path);
                        Assert.IsFalse(new SerializedObject(importer).FindProperty("m_Normalize").boolValue, path);
                    }
                }
            }
        }

        [TestCase(0.2f, AudioClipLoadType.DecompressOnLoad)]
        [TestCase(0.6f, AudioClipLoadType.CompressedInMemory)]
        public void SettingsFor_Length_ChoosesHowItWaits(float seconds, AudioClipLoadType loadType)
        {
            AudioImporterSampleSettings settings = CatVoiceBuilder.SettingsFor(seconds);

            Assert.AreEqual(loadType, settings.loadType);
            Assert.AreEqual(AudioCompressionFormat.Vorbis, settings.compressionFormat);
            Assert.IsTrue(settings.preloadAudioData);
        }

        // 빌더가 표에서 만든 것과 저장된 에셋이 같다: 두 번 돌려도 파일이 바뀌지 않는다
        [Test]
        public void Build_Again_LeavesTheFilesAsTheyAre()
        {
            var before = new Dictionary<string, string>();
            foreach (string file in Directory.GetFiles(Path.GetFullPath(CatVoiceBuilder.VoicesFolder), "*", SearchOption.AllDirectories))
            {
                if (!file.EndsWith(".wav")) before.Add(file, File.ReadAllText(file));
            }

            CatVoiceBuilder.Build();

            foreach (KeyValuePair<string, string> pair in before) Assert.AreEqual(pair.Value, File.ReadAllText(pair.Key), pair.Key);
        }

        private static CatVoice Load(string cat)
        {
            var voice = AssetDatabase.LoadAssetAtPath<CatVoice>(CatVoiceBuilder.VoicePath(cat));
            Assert.IsNotNull(voice, cat + " 의 목소리 모음이 없다");
            return voice;
        }
    }
}
