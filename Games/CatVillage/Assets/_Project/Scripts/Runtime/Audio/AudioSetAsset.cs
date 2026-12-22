using System;
using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Core;
using CatGames.Core.Audio;

namespace CatGames.CatVillage.Audio
{
    /// <summary>
    /// 이 게임의 효과음과 목소리, 곡과 환경음, 무엇이 어떻게 겹치는지의 수치 (M10e §3.5). 에셋 SO_AudioSet_Main 은 VillageAudioBuilder 가 만든다. 값의 원본은 그 빌더의 표다.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_AudioSet_New", menuName = "CatGames/CatVillage/Audio Set")]
    public sealed class AudioSetAsset : ScriptableObject
    {
        [Tooltip("Indexed by SoundId.")]
        [SerializeField] private SoundEntry[] _sounds = Array.Empty<SoundEntry>();
        [SerializeField] private ProductSound[] _products = Array.Empty<ProductSound>();

        [Header("Chain (harvest, forage, animal products)")]
        [Tooltip("The next pick within this many real seconds climbs one step.")]
        [SerializeField, Min(0f)] private float _chainSeconds = 1f;

        [Header("Music makes room")]
        [Tooltip("Music scale under a Mid sound (-3 dB).")]
        [SerializeField, Range(0f, 1f)] private float _midDipScale = 0.708f;
        [SerializeField, Min(0f)] private float _midDipSeconds = 0.4f;
        [Tooltip("Music scale under a Big jingle (-8 dB). Holds for the length of the jingle.")]
        [SerializeField, Range(0f, 1f)] private float _bigDipScale = 0.398f;
        [SerializeField, Min(0f)] private float _dipReturnSeconds = 1f;

        [Header("Vibration (which sounds: see each entry)")]
        [Tooltip("Within this many real seconds only a stronger vibration comes through.")]
        [SerializeField, Min(0f)] private float _hapticGapSeconds = 0.12f;

        [Header("Day")]
        [Tooltip("Entering the game plays the morning jingle only from this minute of the day...")]
        [SerializeField] private int _morningFirstMinute = 360;
        [Tooltip("...to this one.")]
        [SerializeField] private int _morningLastMinute = 390;
        [Tooltip("The morning fades out the lullaby and the summary, and a Big jingle the one before it, over this many seconds.")]
        [SerializeField, Min(0f)] private float _jingleCutSeconds = 0.5f;
        [Tooltip("Scale on the lullaby once the summary jingle plays (-12 dB). It gets there over the same seconds.")]
        [SerializeField, Range(0f, 1f)] private float _dayJingleUnderScale = 0.25f;

        [Header("Voices")]
        [SerializeField] private CatVoiceEntry[] _catVoices = Array.Empty<CatVoiceEntry>();
        [SerializeField] private CreatureVoiceEntry[] _creatureVoices = Array.Empty<CreatureVoiceEntry>();
        [Tooltip("Scale on the shared cat voices. Brings their cue volume (0.58) up to 1: the Small tier of the village.")]
        [SerializeField, Min(0f)] private float _catVoiceScale = 1.724f;
        [Tooltip("A small answer: full tummy, stays home (-6 dB).")]
        [SerializeField, Range(0f, 1f)] private float _softVoiceScale = 0.5f;
        [Tooltip("Unprompted calls: a neighbor's greeting, ranch animals (-11 dB: from Small to the Step tier).")]
        [SerializeField, Range(0f, 1f)] private float _callScale = 0.282f;
        [Tooltip("A mouth rests this many real seconds after it starts speaking.")]
        [SerializeField, Min(0f)] private float _voiceRestSeconds = 1.5f;
        [SerializeField, Min(0f)] private float _voiceCutSeconds = 0.03f;
        [Tooltip("Leaving the region fades out whoever was speaking.")]
        [SerializeField, Min(0f)] private float _voiceHushSeconds = 0.3f;
        [Tooltip("Share of meows among answers to a talk. The rest are trills.")]
        [SerializeField, Range(0f, 1f)] private float _talkMeowShare = 0.3f;
        [Tooltip("From this minute of the day a neighbor answers with a yawn.")]
        [SerializeField] private int _nightMinute = 1260;
        [Tooltip("The hero is happy after eating only this often.")]
        [SerializeField, Range(0f, 1f)] private float _eatVoiceChance = 0.5f;
        [Tooltip("The hero speaks after the munching.")]
        [SerializeField, Min(0f)] private float _eatVoiceDelay = 0.45f;
        [Tooltip("The hero yawns into the lullaby.")]
        [SerializeField, Min(0f)] private float _sleepVoiceDelay = 0.35f;
        [Tooltip("A new friend speaks after the jingle has started.")]
        [SerializeField, Min(0f)] private float _friendVoiceDelay = 0.35f;
        [Tooltip("A purr follows a loved gift for this long.")]
        [SerializeField, Min(0f)] private float _purrSeconds = 2f;
        [SerializeField, Min(0f)] private float _purrFadeSeconds = 0.4f;

        [Header("Calls nobody asked for")]
        [Tooltip("Cells. A neighbor greets when the player first comes this near...")]
        [SerializeField, Min(0f)] private float _greetRadius = 1.6f;
        [Tooltip("...and must be left this far behind before it can greet again.")]
        [SerializeField, Min(0f)] private float _greetLeaveRadius = 2.2f;
        [SerializeField, Min(0f)] private float _greetRestSeconds = 90f;
        [Tooltip("One of the ranch animals in view calls after this many seconds...")]
        [SerializeField, Min(0f)] private float _callMinSeconds = 25f;
        [Tooltip("...up to this many.")]
        [SerializeField, Min(0f)] private float _callMaxSeconds = 40f;

        [Header("Footsteps (player only)")]
        [SerializeField] private FloorSound[] _floors = Array.Empty<FloorSound>();
        [Tooltip("Cells really walked since the last paw landing. Less than this (pushing a wall) is silent.")]
        [SerializeField, Min(0f)] private float _stepMinDistance = 0.3f;

        [Header("Music and ambience")]
        [SerializeField] private MusicSettings _music = new MusicSettings();

        public int SoundCount => _sounds.Length;
        public int ProductCount => _products.Length;
        public float ChainSeconds => _chainSeconds;
        public float MidDipScale => _midDipScale;
        public float MidDipSeconds => _midDipSeconds;
        public float BigDipScale => _bigDipScale;
        public float DipReturnSeconds => _dipReturnSeconds;
        public float HapticGapSeconds => _hapticGapSeconds;
        public int MorningFirstMinute => _morningFirstMinute;
        public int MorningLastMinute => _morningLastMinute;
        public float JingleCutSeconds => _jingleCutSeconds;
        public float DayJingleUnderScale => _dayJingleUnderScale;
        public int CatVoiceCount => _catVoices.Length;
        public int CreatureVoiceCount => _creatureVoices.Length;
        public float CatVoiceScale => _catVoiceScale;
        public float SoftVoiceScale => _softVoiceScale;
        public float CallScale => _callScale;
        public float VoiceRestSeconds => _voiceRestSeconds;
        public float VoiceCutSeconds => _voiceCutSeconds;
        public float VoiceHushSeconds => _voiceHushSeconds;
        public float TalkMeowShare => _talkMeowShare;
        public int NightMinute => _nightMinute;
        public float EatVoiceChance => _eatVoiceChance;
        public float EatVoiceDelay => _eatVoiceDelay;
        public float SleepVoiceDelay => _sleepVoiceDelay;
        public float FriendVoiceDelay => _friendVoiceDelay;
        public float PurrSeconds => _purrSeconds;
        public float PurrFadeSeconds => _purrFadeSeconds;
        public float GreetRadius => _greetRadius;
        public float GreetLeaveRadius => _greetLeaveRadius;
        public float GreetRestSeconds => _greetRestSeconds;
        public float CallMinSeconds => _callMinSeconds;
        public float CallMaxSeconds => _callMaxSeconds;
        public int FloorCount => _floors.Length;
        public float StepMinDistance => _stepMinDistance;

        /// <summary>곡과 환경음, 그 시간표.</summary>
        public MusicSettings Music => _music;

        public SoundEntry Get(SoundId id)
        {
            return _sounds[(int)id];
        }

        /// <summary>아침 징글이 나는 하루의 시작인가. 이어하기는 이른 아침에 들어왔을 때만 아침이다 (§3.4).</summary>
        public bool IsMorning(in DayShown shown)
        {
            return shown.Kind != DayShownKind.Entered || (shown.MinuteOfDay >= _morningFirstMinute && shown.MinuteOfDay <= _morningLastMinute);
        }

        public ProductSound GetProduct(int index)
        {
            return _products[index];
        }

        /// <summary>그 산출물을 주울 때의 소리. 표에 없는 산출물이면 false.</summary>
        public bool TryGetProductSound(string itemId, out SoundId sound)
        {
            for (int i = 0; i < _products.Length; i++)
            {
                if (_products[i].Item.Id == itemId)
                {
                    sound = _products[i].Sound;
                    return true;
                }
            }

            sound = default;
            return false;
        }

        public CatVoiceEntry GetCatVoice(int index)
        {
            return _catVoices[index];
        }

        public CreatureVoiceEntry GetCreatureVoice(int index)
        {
            return _creatureVoices[index];
        }

        public FloorSound GetFloor(int index)
        {
            return _floors[index];
        }

        /// <summary>그 고양이의 목소리. 표에 없는 id 면 false.</summary>
        public bool TryGetCatVoice(string id, out CatVoiceEntry voice)
        {
            for (int i = 0; i < _catVoices.Length; i++)
            {
                if (_catVoices[i].Id == id)
                {
                    voice = _catVoices[i];
                    return true;
                }
            }

            voice = default;
            return false;
        }

        /// <summary>그 동물이나 펫의 목소리. 표에 없는 id (빈 id 포함) 면 false.</summary>
        public bool TryGetCreatureVoice(string id, out CreatureVoiceEntry voice)
        {
            for (int i = 0; i < _creatureVoices.Length; i++)
            {
                if (_creatureVoices[i].Id == id)
                {
                    voice = _creatureVoices[i];
                    return true;
                }
            }

            voice = default;
            return false;
        }

        /// <summary>그 타일을 밟는 소리. 바닥의 표에 없는 타일 (가구, 빈 칸의 null) 이면 false.</summary>
        public bool TryGetStep(TileBase tile, out SoundId step)
        {
            for (int i = 0; i < _floors.Length; i++)
            {
                if (_floors[i].Tile == tile)
                {
                    step = _floors[i].Step;
                    return true;
                }
            }

            step = default;
            return false;
        }

        /// <summary>처음 트는 순간의 할당을 미리 치른다.</summary>
        public void Prepare(SoundPlayer player)
        {
            for (int i = 0; i < _sounds.Length; i++)
            {
                for (int step = 0; step < _sounds[i].CueCount; step++)
                {
                    player.Prepare(_sounds[i].GetCue(step));
                }
            }

            for (int i = 0; i < _catVoices.Length; i++)
            {
                _catVoices[i].Voice.Prepare(player);
            }
        }
    }
}
