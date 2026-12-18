using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;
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
        private const float InstantSeconds = 0.4f;

        // 우리 WAV 는 44.1 kHz 16 비트고 머리말이 44 바이트다 (dsp.write_wav). 효과음은 모노다.
        private const int WavHeader = 44;
        private const int SoundBytesPerSecond = 88200;
        private const string MusicPrefix = "BGM_";
        private const string MatchPrefix = "BGM_Match_";
        private const string LayerPrefix = "BGM_Rush_";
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

        /// <summary>그 소리의 설정: 이름과 길이만 본다.</summary>
        internal static AudioImporterSampleSettings SettingsFor(string clipName, float seconds)
        {
            var settings = new AudioImporterSampleSettings { sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate };
            if (IsMusic(clipName))
            {
                // 승패의 짧은 곡은 정해진 때에 바로 나와야 한다: 미리 읽어 둔다.
                // 맵의 곡과 막판의 층은 같은 표본에서 시작해야 한다: 통째로 메모리에 올리되, 미리 읽지 않고 그 맵을 할 때만 읽는다 (SoundPlayer 가 끝나면 내린다).
                bool isResult = clipName.StartsWith("BGM_Win", StringComparison.Ordinal) || clipName.StartsWith("BGM_Lose", StringComparison.Ordinal);
                bool isLayered = clipName.StartsWith(MatchPrefix, StringComparison.Ordinal) || clipName.StartsWith(LayerPrefix, StringComparison.Ordinal);
                settings.loadType = isResult || isLayered ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.Streaming;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = MusicQuality;
                settings.preloadAudioData = isResult;
                return settings;
            }

            bool tone = IsTone(clipName);
            // 짧고 잦은 소리는 풀어 두고 바로 튼다. 긴 것은 누른 채로 두고 틀 때 푼다 (다 풀면 10 MB 다).
            settings.loadType = seconds <= InstantSeconds ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory;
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
            SceneKit.SetObject(set, "_endingMusic", LoadClip(MusicFolder, "BGM_Ending"));

            // MapKind 의 순서
            string[] maps = Enum.GetNames(typeof(MapKind));
            SceneKit.SetObjects(set, "_matchMusic", Array.ConvertAll(maps, map => (UnityEngine.Object)LoadClip(MusicFolder, MatchPrefix + map)));
            SceneKit.SetObjects(set, "_rushLayers", Array.ConvertAll(maps, map => (UnityEngine.Object)LoadClip(MusicFolder, LayerPrefix + map)));
            SceneKit.SetObjects(set, "_winMusic", FindVariants(MusicFolder, "BGM_Win").ToArray());
            SceneKit.SetObjects(set, "_loseMusic", FindVariants(MusicFolder, "BGM_Lose").ToArray());
            set.ApplyModifiedPropertiesWithoutUndo();

            foreach (string cat in new[] { BalanceReport.Hero, BalanceReport.Mochi, BalanceReport.Nabi, BalanceReport.Kkami })
            {
                CatVoiceAsset voice = MakjaDataBuilder.LoadOrCreate<CatVoiceAsset>(MakjaPaths.CatVoice(cat));
                var serialized = new SerializedObject(voice);
                SerializedProperty rest = SceneKit.Find(serialized, "_restSeconds");
                if (SceneKit.Find(serialized, "_cues").arraySize <= (int)CatVoiceId.Purr) rest.floatValue = RestOf(cat);

                // 목소리는 한 마리에 하나씩만, 잇달아 맞아도 말을 잇대지 않는다
                Fill(SceneKit.Find(serialized, "_cues"), Enum.GetNames(typeof(CatVoiceId)),
                    name => name == nameof(CatVoiceId.Purr)
                        ? new CueStart("SFX_" + cat + "_" + name, 1f, 0f, 1, 0f, 0, true)
                        : new CueStart("SFX_" + cat + "_" + name, 1f, 0.04f, 1, 0.5f, 1));
                serialized.ApplyModifiedPropertiesWithoutUndo();

                var persona = new SerializedObject(MakjaDataBuilder.LoadRequired<PersonaAsset>(MakjaPaths.Persona(cat)));
                SceneKit.SetObject(persona, "_voice", voice);
                persona.ApplyModifiedPropertiesWithoutUndo();
            }

            AssetDatabase.SaveAssets();
        }

        // 모찌는 느긋하고 까미는 드물게만 소리를 낸다 (Docs/cat-roster.md)
        private static float RestOf(string cat)
        {
            switch (cat)
            {
                case BalanceReport.Mochi: return 0.9f;
                case BalanceReport.Kkami: return 1.8f;
                default: return 0.5f;
            }
        }

        private static void Fill(SerializedProperty cues, string[] ids, Func<string, CueStart> startOf)
        {
            int kept = cues.arraySize;
            cues.arraySize = ids.Length;
            for (int i = 0; i < ids.Length; i++)
            {
                CueStart start = startOf(ids[i]);
                SerializedProperty cue = cues.GetArrayElementAtIndex(i);
                List<AudioClip> variants = FindVariants(SoundFolder, start.Clip);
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
                case SoundId.UiCard: return new CueStart("SFX_UI_Card", 1f, 0.02f, 1, 0.03f, 3);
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
                case SoundId.Bowl: return new CueStart("SFX_Bowl", 1f, 0.04f, 1, 0.1f, 3);
                case SoundId.GritOff: return new CueStart("SFX_Grit_Off", 1f, 0.03f, 1, 0.1f, 2);
                case SoundId.YarnReturn: return new CueStart("SFX_Yarn_Return", 1f, 0.04f, 2, 0.05f, 3);
                case SoundId.PropGone: return new CueStart("SFX_Prop_Gone", 1f, 0.04f, 2, 0.06f, 1);
                case SoundId.PropSucked: return new CueStart("SFX_Prop_Sucked", 1f, 0.04f, 2, 0.06f, 2);
                case SoundId.ItemRefill: return new CueStart("SFX_Item_Refill", 1f, 0f, 1, 0.1f, 3);
                case SoundId.BalloonFly: return new CueStart("SFX_Balloon_Fly", 1f, 0.05f, 2, 0.1f, 1);
                case SoundId.GiantYarnWarn: return new CueStart("SFX_GiantYarn_Warn", 1f, 0f, 1, 0.1f, 2);
                case SoundId.GiantYarnRoll: return new CueStart("SFX_GiantYarn_Roll", 1f, 0f, 1, 0f, 2, true);
                case SoundId.GiantYarnBump: return new CueStart("SFX_GiantYarn_Bump", 1f, 0.04f, 2, 0.05f, 3);
                case SoundId.BootBump: return new CueStart("SFX_Boot_Bump", 1f, 0.04f, 2, 0.05f, 3);
                case SoundId.Sparrow: return new CueStart("SFX_Sparrow", 1f, 0.06f, 1, 0.5f, 0);
                case SoundId.RushStart: return new CueStart("SFX_Rush_Start", 1f, 0f, 1, 0.1f, 3);
                case SoundId.RecordBroken: return new CueStart("SFX_Match_Broken", 1f, 0f, 1, 0f, 3);
                case SoundId.SlowIn: return new CueStart("SFX_Slow_In", 1f, 0f, 1, 0.1f, 3);
                case SoundId.ReplayIn: return new CueStart("SFX_Replay_In", 1f, 0f, 1, 0f, 3);
                case SoundId.ReplayLoop: return new CueStart("SFX_Replay_Loop", 1f, 0f, 1, 0f, 2, true);
                case SoundId.ReplayHit: return new CueStart("SFX_Replay_Hit", 1f, 0f, 1, 0f, 3);
                case SoundId.ReplayOut: return new CueStart("SFX_Replay_Out", 1f, 0f, 1, 0f, 3);
                case SoundId.UiDeny: return new CueStart("SFX_UI_Deny", 1f, 0f, 1, 0.25f, 3);
                case SoundId.UiPage: return new CueStart("SFX_UI_Page", 1f, 0.03f, 1, 0.05f, 2);
                case SoundId.UiCaption: return new CueStart("SFX_UI_Caption", 1f, 0.02f, 1, 0.3f, 0);
                case SoundId.UiCount: return new CueStart("SFX_UI_Count", 1f, 0f, 1, 0f, 3);
                case SoundId.PracticeNext: return new CueStart("SFX_Practice_Next", 1f, 0f, 1, 0f, 3);
                case SoundId.PracticeRetry: return new CueStart("SFX_Practice_Retry", 1f, 0f, 1, 0f, 3);
                case SoundId.PracticeGood: return new CueStart("SFX_Practice_Good", 1f, 0f, 1, 0f, 3);
                case SoundId.PracticeDone: return new CueStart("SFX_Practice_Done", 1f, 0f, 1, 0f, 3);

                // 승패의 곡이 흐르는 밑에 깔린다: 북은 곡보다 10 dB 아래, 찍히는 소리는 하루의 도장보다 조금 작게
                case SoundId.RaceRoll: return new CueStart("SFX_Race_Roll", 0.17f, 0f, 1, 0f, 3, true);
                case SoundId.RaceEnd: return new CueStart("SFX_News_Stamp", 0.4f, 0f, 1, 0f, 3);
                case SoundId.ItemGet: return new CueStart("SFX_Item_Get", 1f, 0f, 1, 0f, 3);
                case SoundId.NewsCrown: return new CueStart("SFX_News_Crown", 1f, 0f, 1, 0f, 3);
                case SoundId.NewsSticker: return new CueStart("SFX_UI_Sticker", 1f, 0.04f, 1, 0.03f, 3);
                case SoundId.NewsStamp: return new CueStart("SFX_News_Stamp", 1f, 0f, 1, 0f, 3);
                case SoundId.NewsRecord: return new CueStart("SFX_News_Record", 1f, 0f, 1, 0f, 3);
                default: throw new ArgumentOutOfRangeException(nameof(id), id, "시작값이 없는 소리다");
            }
        }

        // 이름 하나짜리거나, 이름 뒤에 _01 부터 이어지는 변형들
        private static List<AudioClip> FindVariants(string folder, string clip)
        {
            var found = new List<AudioClip>();
            for (int i = 1; ; i++)
            {
                var variant = AssetDatabase.LoadAssetAtPath<AudioClip>(ClipPath(folder, clip + "_" + i.ToString("00")));
                if (variant == null) break;
                found.Add(variant);
            }

            if (found.Count == 0) found.Add(LoadClip(folder, clip));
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

        /// <summary>효과음 파일의 길이 (초).</summary>
        internal static float SecondsOf(string path)
        {
            return (new System.IO.FileInfo(path).Length - WavHeader) / (float)SoundBytesPerSecond;
        }

        // 목소리와, ADPCM 으로 누르면 빈 대역에 남는 잡음이 −35 dB 보다 큰 맑은 소리들 (실측)
        private static bool IsTone(string clipName)
        {
            string[] tones =
            {
                "SFX_Hero_", "SFX_Mochi_", "SFX_Nabi_", "SFX_Kkami_", "SFX_Cat_Fall", "SFX_Wind_Blow", "SFX_Sparrow", "SFX_Charge_Ready", "SFX_News_Record",
                "SFX_Boot_Warn", "SFX_Balloon_Fly", "SFX_Match_Tick", "SFX_Practice_",
            };
            return Array.Exists(tones, tone => clipName.StartsWith(tone, StringComparison.Ordinal));
        }

        private static void Import(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) throw new InvalidOperationException("소리로 들여올 수 없다: " + path);
            string clipName = System.IO.Path.GetFileNameWithoutExtension(path);
            string before = EditorJsonUtility.ToJson(importer);
            bool music = IsMusic(clipName);
            bool layer = clipName.StartsWith(LayerPrefix, StringComparison.Ordinal);
            AudioImporterSampleSettings settings = SettingsFor(clipName, SecondsOf(path));
            importer.forceToMono = !music || layer;
            importer.loadInBackground = music && !settings.preloadAudioData;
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
