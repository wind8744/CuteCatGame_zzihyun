using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using CatGames.CatGolf.Audio;
using CatGames.CatGolf.Core;
using CatGames.Cats;
using CatGames.Cats.Editor;
using CatGames.Core.Editor;
using CatGames.UI.SceneBuilding;

namespace CatGames.CatGolf.Editor
{
    /// <summary>
    /// 소리를 표(`sounds.json`)대로 들여오고 SO_SoundSet_Main 을 채운다. 설정이 이미 같은 소리는 다시 들여오지 않는다.
    /// 섞는 법의 수치(SoundSetAsset 의 나머지 칸)는 코드의 기본값이고, 에셋에서 고친 값은 지킨다.
    /// </summary>
    internal static class GolfAudioBuilder
    {
        private const string EndingSong = "Ending";
        private const string CreditsSong = "BGM_Credits";
        private const string HeroVoice = "Hero";
        private const float FullQuality = 1f;

        public static void Build()
        {
            var cues = new Dictionary<GolfSoundId, List<JObject>>();
            JObject sounds = ReadSounds();
            foreach (KeyValuePair<string, JToken> pair in sounds)
            {
                var sound = (JObject)pair.Value;
                Import(sound);
                string cue = (string)sound["cue"];
                if (cue == null) continue;
                GolfSoundId id = IdOf(cue);
                if (!cues.TryGetValue(id, out List<JObject> variants)) cues.Add(id, variants = new List<JObject>());
                variants.Add(sound);
            }

            var set = new SerializedObject(GolfDataBuilder.LoadOrCreate<SoundSetAsset>(GolfPaths.SoundSet));
            SerializedProperty array = SceneFields.Find(set, "_cues");
            var ids = (GolfSoundId[])Enum.GetValues(typeof(GolfSoundId));
            array.arraySize = ids.Length;
            foreach (GolfSoundId id in ids)
            {
                if (!cues.TryGetValue(id, out List<JObject> variants)) throw new InvalidDataException("소리 표에 없는 소리다: " + id);
                Fill(array.GetArrayElementAtIndex((int)id), variants);
            }

            SceneFields.Find(set, "_heroVoice").objectReferenceValue = GolfArtBuilder.Load<CatVoice>(CatVoiceBuilder.VoicePath(HeroVoice));
            FillSongs(set, sounds);
            set.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        /// <summary>코스마다의 곡의 이름. 코스의 차례다.</summary>
        internal static string[] CourseSongs => new[] { "LivingRoom", "Backyard", "Alley", "Lawn" };

        // 곡의 음량은 모두 같다: 듣는 크기는 만들 때 맞췄다
        private static void FillSongs(SerializedObject set, JObject sounds)
        {
            SerializedProperty courses = SceneFields.Find(set, "_courses");
            for (int i = 0; i < CourseSongs.Length; i++) FillLayers(courses.GetArrayElementAtIndex(i).FindPropertyRelative("_song"), sounds, CourseSongs[i]);
            FillLayers(SceneFields.Find(set, "_endingSong"), sounds, EndingSong);
            SceneFields.Find(set, "_creditsSong").objectReferenceValue = Song(sounds, CreditsSong);
            string[] pages = Enum.GetNames(typeof(StoryPage));
            SerializedProperty stories = SceneFields.Find(set, "_storySongs");
            stories.arraySize = pages.Length;
            for (int i = 0; i < pages.Length; i++) stories.GetArrayElementAtIndex(i).objectReferenceValue = Song(sounds, "BGM_Story_" + pages[i]);

            var volumes = new HashSet<float>();
            foreach (KeyValuePair<string, JToken> pair in sounds)
            {
                if ((string)pair.Value["cue"] == null) volumes.Add((float)pair.Value["volume"]);
            }

            if (volumes.Count != 1) throw new InvalidDataException("곡의 음량이 서로 다르다: " + string.Join(", ", volumes));
            SceneFields.Find(set, "_musicVolume").floatValue = volumes.First();
        }

        private static void FillLayers(SerializedProperty song, JObject sounds, string name)
        {
            song.FindPropertyRelative("_low").objectReferenceValue = Song(sounds, "BGM_" + name + "_Low");
            song.FindPropertyRelative("_top").objectReferenceValue = Song(sounds, "BGM_" + name + "_Top");
        }

        private static AudioClip Song(JObject sounds, string name)
        {
            return Clip((JObject)sounds[name] ?? throw new InvalidDataException("소리 표에 없는 곡이다: " + name));
        }

        internal static JObject ReadSounds()
        {
            return (JObject)JObject.Parse(File.ReadAllText(GolfPaths.SoundManifest))["sounds"];
        }

        internal static string PathOf(JObject sound)
        {
            return GolfPaths.AudioFolder + "/" + (string)sound["path"];
        }

        /// <summary>표의 cue(`Tap_Soft`)는 밑줄을 뺀 이름의 GolfSoundId 다. 모르는 이름이면 던진다.</summary>
        internal static GolfSoundId IdOf(string cue)
        {
            return (GolfSoundId)Enum.Parse(typeof(GolfSoundId), cue.Replace("_", string.Empty), true);
        }

        internal static AudioImporterSampleSettings SettingsOf(JObject sound)
        {
            return new AudioImporterSampleSettings
            {
                sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate,
                loadType = (AudioClipLoadType)Enum.Parse(typeof(AudioClipLoadType), (string)sound["loadType"]),
                compressionFormat = (AudioCompressionFormat)Enum.Parse(typeof(AudioCompressionFormat), (string)sound["compression"]),
                quality = (float?)sound["quality"] ?? FullQuality,
                preloadAudioData = (bool)sound["preload"],
            };
        }

        private static void Import(JObject sound)
        {
            SoundImport.Apply(PathOf(sound), SettingsOf(sound), (bool)sound["forceToMono"], (bool)sound["loadInBackground"]);
        }

        private static void Fill(SerializedProperty cue, List<JObject> variants)
        {
            SerializedProperty clips = cue.FindPropertyRelative("_clips");
            clips.arraySize = variants.Count;
            for (int i = 0; i < variants.Count; i++) clips.GetArrayElementAtIndex(i).objectReferenceValue = Clip(variants[i]);
            JObject first = variants.First();
            cue.FindPropertyRelative("_volume").floatValue = (float)first["volume"];
            cue.FindPropertyRelative("_pitchJitter").floatValue = (float)first["pitchJitter"];
            cue.FindPropertyRelative("_maxVoices").intValue = (int)first["maxVoices"];
            cue.FindPropertyRelative("_minInterval").floatValue = (float)first["minInterval"];
            cue.FindPropertyRelative("_priority").intValue = (int)first["priority"];
            cue.FindPropertyRelative("_loop").boolValue = (bool)first["loop"];
        }

        private static AudioClip Clip(JObject sound)
        {
            return GolfArtBuilder.Load<AudioClip>(PathOf(sound));
        }
    }
}
