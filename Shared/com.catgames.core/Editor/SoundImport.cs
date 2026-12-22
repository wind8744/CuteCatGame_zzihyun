using System;
using System.IO;
using UnityEditor;

namespace CatGames.Core.Editor
{
    /// <summary>
    /// 소리 파일의 들여오기 설정을 넣는 절차. 어떤 소리를 어떻게 들여올지는 부르는 빌더의 표가 정한다.
    /// 설정이 이미 같은 파일은 다시 들여오지 않으므로 몇 번을 돌려도 같다.
    /// </summary>
    public static class SoundImport
    {
        // 우리 파이프라인의 WAV 는 머리말이 44 바이트다 (Art/Pipeline/sound/dsp.py 의 write_wav). 초당 바이트 수는 28 번째부터다.
        private const int WavHeaderBytes = 44;
        private const int ByteRateOffset = 28;
        private const string NormalizeProperty = "m_Normalize";

        /// <summary>path 의 소리에 설정을 넣는다. Force To Mono 와 함께 켜지는 Normalize 는 늘 끈다: 파일끼리 맞춰 둔 크기를 지킨다.</summary>
        public static void Apply(string path, AudioImporterSampleSettings settings, bool forceToMono, bool loadInBackground)
        {
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) throw new InvalidOperationException("소리로 들여올 수 없다: " + path);
            string before = EditorJsonUtility.ToJson(importer);
            importer.forceToMono = forceToMono;
            importer.loadInBackground = loadInBackground;
            importer.ambisonic = false;
            importer.defaultSampleSettings = settings;

            // Normalize 는 공개 프로퍼티가 없다
            var serialized = new SerializedObject(importer);
            serialized.FindProperty(NormalizeProperty).boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (EditorJsonUtility.ToJson(importer) != before) importer.SaveAndReimport();
        }

        /// <summary>WAV 파일의 길이 (초). 들여오기 전에도 읽을 수 있게 파일의 머리말로 잰다.</summary>
        public static float WavSeconds(string path)
        {
            using var file = new BinaryReader(File.OpenRead(path));
            file.BaseStream.Seek(ByteRateOffset, SeekOrigin.Begin);
            int bytesPerSecond = file.ReadInt32();
            return (file.BaseStream.Length - WavHeaderBytes) / (float)bytesPerSecond;
        }
    }
}
