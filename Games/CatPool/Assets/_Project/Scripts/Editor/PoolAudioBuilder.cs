using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CatGames.CatPool.Audio;
using CatGames.Core.Audio;
using CatGames.Core.Editor;
using CatGames.UI;
using CatGames.UI.SceneBuilding;

namespace CatGames.CatPool.Editor
{
    /// <summary>
    /// 소리를 표(`sounds.json`)대로 들여오고 SO_SoundSet_Main 과 단추의 소리(SO_SoundCue_*)를 채운다. 설정이 이미 같은 소리는 다시 들여오지 않는다.
    /// 곡의 크기와 때(SoundSetAsset 의 나머지 칸)는 코드의 기본값이고, 에셋에서 고친 값은 지킨다.
    /// </summary>
    internal static class PoolAudioBuilder
    {
        public const string TapCue = "UiTap";
        public const string BackCue = "UiBack";
        private const string NightSong = "BGM_Night";
        private const string MorningSong = "BGM_Morning";
        private const float FullQuality = 1f;

        // 뒤로 가거나 그만두는 단추
        private static readonly string[] s_backs = { "BackButton", "MenuButton", "FoldNoButton", "CreditsDoneButton" };

        // 누르면 고른 크기의 소리를 들려주는 단추. 단추의 소리까지 나면 둘이 겹친다.
        private static readonly string[] s_samples = { "EffectsLessButton", "EffectsMoreButton" };

        public static void Build()
        {
            JObject sounds = ReadSounds();
            var cues = new Dictionary<string, List<JObject>>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, JToken> pair in sounds)
            {
                var sound = (JObject)pair.Value;
                SoundImport.Apply(PathOf(sound), SettingsOf(sound), (bool)sound["forceToMono"], (bool)sound["loadInBackground"]);
                string cue = (string)sound["cue"];
                if (cue == null) continue;
                string id = cue.Replace("_", string.Empty);
                if (!cues.TryGetValue(id, out List<JObject> variants)) cues.Add(id, variants = new List<JObject>());
                variants.Add(sound);
            }

            foreach (string id in new[] { TapCue, BackCue })
            {
                var button = new SerializedObject(PoolDataBuilder.LoadOrCreate<SoundCueAsset>(PoolPaths.SoundCues + id + ".asset"));
                Fill(SceneFields.Find(button, "_cue"), Take(cues, id));
                button.ApplyModifiedPropertiesWithoutUndo();
            }

            var set = new SerializedObject(PoolDataBuilder.LoadOrCreate<SoundSetAsset>(PoolPaths.SoundSet));
            SerializedProperty array = SceneFields.Find(set, "_cues");
            var ids = (PoolSoundId[])Enum.GetValues(typeof(PoolSoundId));
            array.arraySize = ids.Length;
            foreach (PoolSoundId id in ids) Fill(array.GetArrayElementAtIndex((int)id), Take(cues, id.ToString()));
            if (cues.Count > 0) throw new InvalidDataException("게임이 모르는 소리가 표에 있다: " + string.Join(", ", cues.Keys));

            var night = (JObject)sounds[NightSong];
            var morning = (JObject)sounds[MorningSong];
            if ((float)night["volume"] != (float)morning["volume"]) throw new InvalidDataException("두 곡의 음량이 다르다");
            SceneFields.Find(set, "_night").objectReferenceValue = Clip(night);
            SceneFields.Find(set, "_morning").objectReferenceValue = Clip(morning);
            SceneFields.Find(set, "_songVolume").floatValue = (float)night["volume"];
            set.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        /// <summary>씬의 모든 단추에 소리를 단다. 단추를 만드는 데마다 다는 것보다 빠뜨리기 어렵다.</summary>
        public static void AddButtonCues(Scene scene)
        {
            var tap = PoolArtBuilder.Load<SoundCueAsset>(PoolPaths.SoundCues + TapCue + ".asset");
            var back = PoolArtBuilder.Load<SoundCueAsset>(PoolPaths.SoundCues + BackCue + ".asset");
            foreach (Button button in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Button>(true)))
            {
                if (IsSilent(button.name)) continue;
                SceneFields.Fill(button.gameObject.AddComponent<ButtonCue>(), ("_sound", IsBack(button.name) ? back : tap));
            }
        }

        /// <summary>제 소리를 스스로 내는 단추인가.</summary>
        internal static bool IsSilent(string button) => s_samples.Contains(button);

        internal static bool IsBack(string button) => s_backs.Any(button.EndsWith);

        internal static JObject ReadSounds()
        {
            return (JObject)JObject.Parse(File.ReadAllText(PoolPaths.SoundManifest))["sounds"];
        }

        internal static string PathOf(JObject sound) => PoolPaths.AudioFolder + "/" + (string)sound["path"];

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

        private static List<JObject> Take(Dictionary<string, List<JObject>> cues, string id)
        {
            if (!cues.Remove(id, out List<JObject> variants)) throw new InvalidDataException("소리 표에 없는 소리다: " + id);
            return variants;
        }

        private static void Fill(SerializedProperty cue, List<JObject> variants)
        {
            SerializedProperty clips = cue.FindPropertyRelative("_clips");
            clips.arraySize = variants.Count;
            for (int i = 0; i < variants.Count; i++) clips.GetArrayElementAtIndex(i).objectReferenceValue = Clip(variants[i]);
            JObject first = variants[0];
            cue.FindPropertyRelative("_volume").floatValue = (float)first["volume"];
            cue.FindPropertyRelative("_pitchJitter").floatValue = (float)first["pitchJitter"];
            cue.FindPropertyRelative("_maxVoices").intValue = (int)first["maxVoices"];
            cue.FindPropertyRelative("_minInterval").floatValue = (float)first["minInterval"];
            cue.FindPropertyRelative("_priority").intValue = (int)first["priority"];
            cue.FindPropertyRelative("_loop").boolValue = (bool)first["loop"];
        }

        private static AudioClip Clip(JObject sound) => PoolArtBuilder.Load<AudioClip>(PathOf(sound));
    }
}
