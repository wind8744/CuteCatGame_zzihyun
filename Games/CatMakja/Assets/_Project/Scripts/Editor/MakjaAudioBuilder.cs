using System;
using UnityEditor;
using UnityEngine;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 소리의 들여오기 설정을 이름으로 정한다 (Art/Pipeline/makja/sound/README.md 의 표). 트는 것은 S3b 다.
    /// 설정이 이미 같은 소리는 다시 들여오지 않는다.
    /// </summary>
    public static class MakjaAudioBuilder
    {
        // 맑은 음이라 ADPCM 의 지글거림이 들린다
        private const float ToneQuality = 0.7f;
        private const float MusicQuality = 0.55f;
        private const string MusicPrefix = "BGM_";
        private const string NormalizeProperty = "m_Normalize";

        [MenuItem("CatGames/Makja/Build Audio Imports")]
        public static void Build()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { MakjaPaths.AudioFolder }))
            {
                Import(AssetDatabase.GUIDToAssetPath(guid));
            }
        }

        /// <summary>그 소리의 설정 (이름만 본다).</summary>
        internal static AudioImporterSampleSettings SettingsFor(string clipName)
        {
            var settings = new AudioImporterSampleSettings { sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate };
            if (IsMusic(clipName))
            {
                // 정해진 때에 바로 나와야 하는 셋만 메모리에 둔다
                bool instant = clipName == "BGM_Match_LastLayer" || clipName == "BGM_Win" || clipName == "BGM_Lose";
                settings.loadType = instant ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.Streaming;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = MusicQuality;
                settings.preloadAudioData = instant;
                return settings;
            }

            bool tone = IsTone(clipName);
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = tone ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            settings.quality = tone ? ToneQuality : 1f;
            settings.preloadAudioData = true;
            return settings;
        }

        internal static bool IsMusic(string clipName)
        {
            return clipName.StartsWith(MusicPrefix, StringComparison.Ordinal);
        }

        private static bool IsTone(string clipName)
        {
            if (clipName == "SFX_Cat_Fall" || clipName == "SFX_Wind_Blow") return true;
            string[] voices = { "SFX_Hero_", "SFX_Mochi_", "SFX_Nabi_", "SFX_Kkami_" };
            return Array.Exists(voices, voice => clipName.StartsWith(voice, StringComparison.Ordinal));
        }

        private static void Import(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) throw new InvalidOperationException("소리로 들여올 수 없다: " + path);
            string clipName = System.IO.Path.GetFileNameWithoutExtension(path);
            string before = EditorJsonUtility.ToJson(importer);
            bool music = IsMusic(clipName);
            AudioImporterSampleSettings settings = SettingsFor(clipName);
            importer.forceToMono = !music;
            importer.loadInBackground = settings.loadType == AudioClipLoadType.Streaming;
            importer.ambisonic = false;
            importer.defaultSampleSettings = settings;

            // Force To Mono 가 켜면 함께 켜지는 Normalize 는 공개 프로퍼티가 없다. 소리끼리 맞춰 둔 크기를 지키게 끈다.
            var serialized = new SerializedObject(importer);
            SceneKit.Find(serialized, NormalizeProperty).boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (EditorJsonUtility.ToJson(importer) != before) importer.SaveAndReimport();
        }
    }
}
