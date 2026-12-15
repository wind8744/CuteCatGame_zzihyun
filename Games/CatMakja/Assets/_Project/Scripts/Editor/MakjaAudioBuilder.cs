using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 소리의 들여오기 설정을 이름으로 정한다 (Art/Pipeline/makja/sound/README.md 의 표). 그리고 게임이 트는 소리의 SO 를 채운다 (BuildSets).
    /// 설정이 이미 같은 소리는 다시 들여오지 않는다.
    /// </summary>
    public static class MakjaAudioBuilder
    {
        // 맑은 음이라 ADPCM 의 지글거림이 들린다
        private const float ToneQuality = 0.7f;
        private const float MusicQuality = 0.55f;
        private const string MusicPrefix = "BGM_";
        private const string MusicFolder = "BGM";
        private const string SoundFolder = "SFX";
        private const string NormalizeProperty = "m_Normalize";

        // 파일의 크기 그대로 다 겹치면 한 경기에서 0 dBFS 를 3.5 dB 넘긴다 (실측). 효과음과 음악(AudioSetAsset 의 0.37)을 같은 비율로 낮춰 찌그러지지 않게 한다.
        private const float Headroom = 0.58f;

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

        /// <summary>소리의 SO: 게임의 효과음과 음악(`SO_AudioSet_Main`), 고양이마다의 목소리(`SO_CatVoice_*`). 크기와 겹침의 수는 처음에만 넣고, 있으면 사람이 고친 값을 지킨다.</summary>
        internal static void BuildSets()
        {
            var set = new SerializedObject(MakjaDataBuilder.LoadOrCreate<AudioSetAsset>(MakjaPaths.AudioSet));
            Fill(SceneKit.Find(set, "_cues"), Enum.GetNames(typeof(SoundId)), name => CueOf((SoundId)Enum.Parse(typeof(SoundId), name)));
            SceneKit.SetObject(set, "_titleMusic", LoadClip(MusicFolder, "BGM_Title"));

            // MapKind 의 순서. 곡은 둘이라 골목과 시장이 한 곡, 높은 곳과 실내가 한 곡이다.
            string[] matchMusic = { "BGM_Match_A", "BGM_Match_B", "BGM_Match_A", "BGM_Match_B" };
            SceneKit.SetObjects(set, "_matchMusic", Array.ConvertAll(matchMusic, name => (UnityEngine.Object)LoadClip(MusicFolder, name)));
            SceneKit.SetObject(set, "_rushMusic", LoadClip(MusicFolder, "BGM_Match_Rush"));
            SceneKit.SetObject(set, "_winMusic", LoadClip(MusicFolder, "BGM_Win"));
            SceneKit.SetObject(set, "_loseMusic", LoadClip(MusicFolder, "BGM_Lose"));
            set.ApplyModifiedPropertiesWithoutUndo();

            foreach (string cat in new[] { BalanceReport.Hero, BalanceReport.Mochi, BalanceReport.Nabi, BalanceReport.Kkami })
            {
                CatVoiceAsset voice = MakjaDataBuilder.LoadOrCreate<CatVoiceAsset>(MakjaPaths.CatVoice(cat));
                var serialized = new SerializedObject(voice);

                // 목소리는 한 마리에 하나씩만, 잇달아 맞아도 말을 잇대지 않는다
                Fill(SceneKit.Find(serialized, "_cues"), Enum.GetNames(typeof(CatVoiceId)),
                    name => new CueStart("SFX_" + cat + "_" + name, 1f, 0.04f, 1, 0.5f, 1));
                serialized.ApplyModifiedPropertiesWithoutUndo();

                var persona = new SerializedObject(MakjaDataBuilder.LoadRequired<PersonaAsset>(MakjaPaths.Persona(cat)));
                SceneKit.SetObject(persona, "_voice", voice);
                persona.ApplyModifiedPropertiesWithoutUndo();
            }

            AssetDatabase.SaveAssets();
        }

        private static void Fill(SerializedProperty cues, string[] ids, Func<string, CueStart> startOf)
        {
            int kept = cues.arraySize;
            cues.arraySize = ids.Length;
            for (int i = 0; i < ids.Length; i++)
            {
                CueStart start = startOf(ids[i]);
                SerializedProperty cue = cues.GetArrayElementAtIndex(i);
                List<AudioClip> variants = FindVariants(start.Clip);
                SerializedProperty clips = cue.FindPropertyRelative("_clips");
                clips.arraySize = variants.Count;
                for (int v = 0; v < variants.Count; v++) clips.GetArrayElementAtIndex(v).objectReferenceValue = variants[v];
                if (i < kept) continue;
                cue.FindPropertyRelative("_volume").floatValue = start.Volume * Headroom;
                cue.FindPropertyRelative("_pitchJitter").floatValue = start.PitchJitter;
                cue.FindPropertyRelative("_maxVoices").intValue = start.MaxVoices;
                cue.FindPropertyRelative("_minInterval").floatValue = start.MinInterval;
                cue.FindPropertyRelative("_priority").intValue = start.Priority;
                cue.FindPropertyRelative("_loop").boolValue = start.IsLoop;
            }
        }

        // 소리마다의 시작값. 크기는 파일에 맞춰져 있어 음량의 시작값은 전부 1 이다 (Art/Pipeline/makja/sound/README.md). 우선순위는 0 배경, 1 목소리, 2 판의 소리, 3 내 손에 닿는 소리와 신호다.
        private static CueStart CueOf(SoundId id)
        {
            switch (id)
            {
                case SoundId.ShoveDash: return new CueStart("SFX_Shove_Dash", 1f, 0.04f, 3, 0.03f, 2);
                case SoundId.ShoveWhiff: return new CueStart("SFX_Shove_Whiff", 1f, 0.04f, 2, 0.05f, 2);
                case SoundId.HitLight: return new CueStart("SFX_Hit_Light", 1f, 0.04f, 2, 0.04f, 3);
                case SoundId.HitHeavy: return new CueStart("SFX_Hit_Heavy", 1f, 0.04f, 2, 0.04f, 3);
                case SoundId.HitCharge: return new CueStart("SFX_Hit_Charge", 1f, 0.04f, 2, 0.04f, 3);
                case SoundId.Clash: return new CueStart("SFX_Clash", 1f, 0.04f, 1, 0.06f, 3);
                case SoundId.WallBounce: return new CueStart("SFX_Wall_Bounce", 1f, 0.04f, 2, 0.06f, 2);
                case SoundId.WallSlam: return new CueStart("SFX_Wall_Slam", 1f, 0.04f, 2, 0.06f, 2);
                case SoundId.GritDeflect: return new CueStart("SFX_Grit_Deflect", 1f, 0.04f, 1, 0.06f, 3);
                case SoundId.GritStep1: return new CueStart("SFX_Grit_Step1", 1f, 0f, 1, 0f, 3);
                case SoundId.GritStep2: return new CueStart("SFX_Grit_Step2", 1f, 0f, 1, 0f, 3);
                case SoundId.GritStep3: return new CueStart("SFX_Grit_Step3", 1f, 0f, 1, 0f, 3);
                case SoundId.GritBurst: return new CueStart("SFX_Grit_Burst", 1f, 0f, 1, 0f, 3);
                case SoundId.CatGetUp: return new CueStart("SFX_Cat_GetUp", 1f, 0.04f, 2, 0.05f, 1);
                case SoundId.CatRoll: return new CueStart("SFX_Cat_Roll", 1f, 0f, 3, 0f, 1, true);
                case SoundId.CatReturn: return new CueStart("SFX_Cat_Return", 1f, 0f, 1, 0f, 2);
                case SoundId.ChargeBuild: return new CueStart("SFX_Charge_Build", 1f, 0f, 1, 0f, 3);
                case SoundId.ChargeReady: return new CueStart("SFX_Charge_Ready", 1f, 0f, 1, 0f, 3);
                case SoundId.BoxTilt: return new CueStart("SFX_BoxPile_Tilt", 1f, 0.04f, 2, 0.05f, 2);
                case SoundId.BoxCollapse: return new CueStart("SFX_BoxPile_Collapse", 1f, 0.04f, 1, 0.05f, 2);
                case SoundId.MatchReady: return new CueStart("SFX_Match_Ready", 1f, 0f, 1, 0f, 3);
                case SoundId.MatchGo: return new CueStart("SFX_Match_Go", 1f, 0f, 1, 0f, 3);
                case SoundId.MatchTick: return new CueStart("SFX_Match_Tick", 1f, 0f, 1, 0f, 3);
                case SoundId.MatchFinish: return new CueStart("SFX_Match_Finish", 1f, 0f, 1, 0f, 3);
                case SoundId.MatchTimeUp: return new CueStart("SFX_Match_TimeUp", 1f, 0f, 1, 0f, 3);
                case SoundId.MatchWin: return new CueStart("SFX_Match_Win", 1f, 0f, 1, 0f, 3);
                case SoundId.MatchLose: return new CueStart("SFX_Match_Lose", 1f, 0f, 1, 0f, 3);
                case SoundId.Confetti: return new CueStart("SFX_Crowd_Confetti", 1f, 0f, 1, 0f, 1);
                case SoundId.UiTap: return new CueStart("SFX_UI_Tap", 1f, 0.02f, 2, 0.03f, 3);
                case SoundId.UiBack: return new CueStart("SFX_UI_Back", 1f, 0.02f, 2, 0.03f, 3);
                case SoundId.UiStart: return new CueStart("SFX_UI_Start", 1f, 0f, 1, 0.03f, 3);
                case SoundId.UiCard: return new CueStart("SFX_UI_Sticker", 1f, 0.04f, 1, 0.03f, 3);
                case SoundId.YarnThrow: return new CueStart("SFX_Yarn_Throw", 1f, 0.04f, 2, 0.04f, 2);
                case SoundId.YarnBounce: return new CueStart("SFX_Yarn_Bounce", 1f, 0.04f, 2, 0.05f, 1);
                case SoundId.YarnHit: return new CueStart("SFX_Yarn_Hit", 1f, 0.04f, 2, 0.04f, 3);
                case SoundId.BoxPutOn: return new CueStart("SFX_Box_PutOn", 1f, 0.04f, 2, 0.05f, 2);
                case SoundId.BoxBlock: return new CueStart("SFX_Box_Block", 1f, 0.04f, 2, 0.05f, 3);
                case SoundId.BoxBurst: return new CueStart("SFX_Box_Burst", 1f, 0.04f, 2, 0.05f, 2);
                case SoundId.SpringPlace: return new CueStart("SFX_Spring_Place", 1f, 0.04f, 2, 0.05f, 2);
                case SoundId.SpringLaunch: return new CueStart("SFX_Spring_Launch", 1f, 0.04f, 2, 0.05f, 3);
                case SoundId.SpringLand: return new CueStart("SFX_Spring_Land", 1f, 0.04f, 2, 0.05f, 2);
                case SoundId.CucumberPlace: return new CueStart("SFX_Cucumber_Place", 1f, 0.04f, 2, 0.05f, 2);
                case SoundId.CucumberScare: return new CueStart("SFX_Cucumber_Scare", 1f, 0.04f, 2, 0.05f, 3);
                case SoundId.VacuumStart: return new CueStart("SFX_Vacuum_Start", 1f, 0f, 2, 0.05f, 2);
                case SoundId.VacuumLoop: return new CueStart("SFX_Vacuum_Loop", 1f, 0f, 2, 0f, 1, true);
                case SoundId.VacuumStop: return new CueStart("SFX_Vacuum_Stop", 1f, 0f, 2, 0.05f, 2);
                case SoundId.VacuumBump: return new CueStart("SFX_Vacuum_Bump", 1f, 0.04f, 2, 0.05f, 3);
                case SoundId.WindWarn: return new CueStart("SFX_Wind_Warn", 1f, 0f, 1, 0.1f, 2);
                case SoundId.WindBlow: return new CueStart("SFX_Wind_Blow", 1f, 0f, 1, 0.1f, 2);
                case SoundId.BootWarn: return new CueStart("SFX_Boot_Warn", 1f, 0f, 1, 0.1f, 2);
                case SoundId.BootStep: return new CueStart("SFX_Boot_Step", 1f, 0.04f, 2, 0.05f, 2);
                case SoundId.PatrolWarn: return new CueStart("SFX_RobotVac_Warn", 1f, 0f, 1, 0.1f, 2);
                case SoundId.CatFall: return new CueStart("SFX_Cat_Fall", 1f, 0.03f, 2, 0.05f, 3);
                default: throw new ArgumentOutOfRangeException(nameof(id), id, "시작값이 없는 소리다");
            }
        }

        // 이름 하나짜리거나, 이름 뒤에 _01 부터 이어지는 변형들
        private static List<AudioClip> FindVariants(string clip)
        {
            var found = new List<AudioClip>();
            for (int i = 1; ; i++)
            {
                var variant = AssetDatabase.LoadAssetAtPath<AudioClip>(ClipPath(SoundFolder, clip + "_" + i.ToString("00")));
                if (variant == null) break;
                found.Add(variant);
            }

            if (found.Count == 0) found.Add(LoadClip(SoundFolder, clip));
            return found;
        }

        private static AudioClip LoadClip(string folder, string name)
        {
            return MakjaDataBuilder.LoadRequired<AudioClip>(ClipPath(folder, name));
        }

        private static string ClipPath(string folder, string name)
        {
            return MakjaPaths.AudioFolder + "/" + folder + "/" + name + ".wav";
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

        /// <summary>소리 하나의 시작값.</summary>
        private readonly struct CueStart
        {
            public CueStart(string clip, float volume, float pitchJitter, int maxVoices, float minInterval, int priority, bool isLoop = false)
            {
                Clip = clip;
                Volume = volume;
                PitchJitter = pitchJitter;
                MaxVoices = maxVoices;
                MinInterval = minInterval;
                Priority = priority;
                IsLoop = isLoop;
            }

            public string Clip { get; }
            public float Volume { get; }
            public float PitchJitter { get; }
            public int MaxVoices { get; }
            public float MinInterval { get; }
            public int Priority { get; }
            public bool IsLoop { get; }
        }
    }
}
