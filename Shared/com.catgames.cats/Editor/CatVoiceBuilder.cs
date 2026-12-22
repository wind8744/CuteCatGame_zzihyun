using System;
using UnityEditor;
using UnityEngine;
using CatGames.Core.Audio;
using CatGames.Core.Editor;

namespace CatGames.Cats.Editor
{
    /// <summary>
    /// 고양이 목소리(Runtime/Voices/&lt;이름&gt;/SFX_*.wav)를 들여오고 목소리 모음(Runtime/Voices/SO_CatVoice_*)을 만든다. 아래 표가 값의 원본이다: 고칠 때는 에셋이 아니라 표를 고치고 다시 실행한다.
    /// 소리는 Art/Pipeline 의 성대 모델(sound/catvoice.py)이 만든다. 모든 게임이 같은 파일을 쓰고, 게임마다의 크기는 틀 때 SoundPlayer.Play 의 volume 으로 곱한다.
    /// 같은 경로를 덮어쓰므로 두 번 돌려도 같은 에셋이다.
    /// </summary>
    public static class CatVoiceBuilder
    {
        /// <summary>목소리 모음의 폴더. 소리 파일은 고양이마다 하위 폴더 하나에 있다.</summary>
        public const string VoicesFolder = "Packages/com.catgames.cats/Runtime/Voices";

        private const string VoicePrefix = "SO_CatVoice_";
        private const string ClipPrefix = "SFX_";
        private const string AssetExtension = ".asset";
        private const string ClipExtension = ".wav";
        private const string Mochi = "Mochi";
        private const string Nabi = "Nabi";
        private const string Kkami = "Kkami";

        // 이보다 짧은 것은 풀어 두고 바로 튼다. 긴 것은 누른 채로 두고 틀 때 푼다.
        private const float InstantSeconds = 0.4f;

        // 목소리는 맑은 음이라 ADPCM 의 지글거림이 들린다
        private const float VorbisQuality = 0.7f;

        // 파일의 크기 그대로 다 겹치면 0 dBFS 를 넘는다 (CatMakja 실측 3.5 dB). 게임의 효과음과 같은 여유다.
        private const float Volume = 0.58f;
        private const float PitchJitter = 0.04f;
        private const float MinInterval = 0.5f;
        private const int Priority = 1;

        [MenuItem("CatGames/Cats/Rebuild Voices (overwrites)")]
        public static void Build()
        {
            foreach (string cat in Cats())
            {
                foreach (CatVoiceId id in Ids())
                {
                    for (int i = 0; i < VariantCount(id); i++)
                    {
                        string path = ClipPath(cat, id, i);
                        SoundImport.Apply(path, SettingsFor(SoundImport.WavSeconds(path)), true, false);
                    }
                }

                BuildVoice(cat);
            }

            AssetDatabase.SaveAssets();
        }

        /// <summary>목소리가 있는 고양이: 주인공과 로스터의 고양이 (cat-roster.md 의 코드 이름).</summary>
        public static string[] Cats()
        {
            return new[] { CatPoseSetBuilder.HeroName, Mochi, Nabi, Kkami };
        }

        /// <summary>소리의 종류 (CatVoiceId 의 번호 순서).</summary>
        public static CatVoiceId[] Ids()
        {
            return (CatVoiceId[])Enum.GetValues(typeof(CatVoiceId));
        }

        /// <summary>그 종류의 변형의 수. 고양이마다 같다.</summary>
        public static int VariantCount(CatVoiceId id)
        {
            switch (id)
            {
                case CatVoiceId.Effort:
                case CatVoiceId.Startle:
                case CatVoiceId.Meow:
                    return 3;
                case CatVoiceId.Fling:
                case CatVoiceId.Happy:
                case CatVoiceId.Sad:
                case CatVoiceId.Trill:
                    return 2;
                case CatVoiceId.Hiss:
                case CatVoiceId.Purr:
                case CatVoiceId.Yawn:
                    return 1;
                default:
                    throw new ArgumentOutOfRangeException(nameof(id), id, "변형의 수를 모르는 소리다");
            }
        }

        /// <summary>그 고양이의 목소리 모음 경로.</summary>
        public static string VoicePath(string cat)
        {
            return VoicesFolder + "/" + VoicePrefix + cat + AssetExtension;
        }

        /// <summary>그 고양이의 그 소리의 variant 번째 (0 부터) 파일 경로. 변형이 하나뿐이면 이름에 번호가 없다.</summary>
        public static string ClipPath(string cat, CatVoiceId id, int variant)
        {
            string number = VariantCount(id) > 1 ? "_" + (variant + 1).ToString("00") : string.Empty;
            return VoicesFolder + "/" + cat + "/" + ClipPrefix + cat + "_" + id + number + ClipExtension;
        }

        /// <summary>
        /// 힘주는 소리와 놀란 소리를 낸 뒤 쉬는 시간 (초). 모찌는 느긋하고 까미는 드물게만 소리를 낸다 (Docs/cat-roster.md).
        /// </summary>
        public static float RestSeconds(string cat)
        {
            switch (cat)
            {
                case Mochi: return 0.9f;
                case Kkami: return 1.8f;
                default: return 0.5f;
            }
        }

        /// <summary>그 길이의 목소리를 들여오는 설정.</summary>
        public static AudioImporterSampleSettings SettingsFor(float seconds)
        {
            return new AudioImporterSampleSettings
            {
                sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate,
                loadType = seconds <= InstantSeconds ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory,
                compressionFormat = AudioCompressionFormat.Vorbis,
                quality = VorbisQuality,
                preloadAudioData = true,
            };
        }

        private static void BuildVoice(string cat)
        {
            CatVoiceId[] ids = Ids();
            var cues = new SoundCue[ids.Length];
            for (int i = 0; i < ids.Length; i++) cues[i] = CreateCue(cat, ids[i]);

            string path = VoicePath(cat);
            var voice = AssetDatabase.LoadAssetAtPath<CatVoice>(path);
            if (voice == null)
            {
                voice = ScriptableObject.CreateInstance<CatVoice>();
                AssetDatabase.CreateAsset(voice, path);
            }

            voice.SetCues(cues, RestSeconds(cat));
            EditorUtility.SetDirty(voice);
        }

        // 한 마리의 입은 하나다: 같은 소리는 하나만 나고, 잇달아 불러도 말을 잇대지 않는다
        private static SoundCue CreateCue(string cat, CatVoiceId id)
        {
            var clips = new AudioClip[VariantCount(id)];
            for (int i = 0; i < clips.Length; i++)
            {
                string path = ClipPath(cat, id, i);
                clips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clips[i] == null) throw new InvalidOperationException("[CatVoiceBuilder] 소리가 없다: " + path);
            }

            // 고롱고롱은 고리라 높이를 흔들지 않고, 배경이라 다른 소리에 자리를 내준다
            return id == CatVoiceId.Purr
                ? new SoundCue(clips, Volume, 0f, 1, 0f, 0, true)
                : new SoundCue(clips, Volume, PitchJitter, 1, MinInterval, Priority);
        }
    }
}
