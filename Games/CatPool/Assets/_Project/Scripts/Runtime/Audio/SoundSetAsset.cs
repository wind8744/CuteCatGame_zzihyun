using UnityEngine;
using CatGames.Core;
using CatGames.Core.Audio;

namespace CatGames.CatPool.Audio
{
    /// <summary>
    /// 게임의 소리 전부와 곡의 크기. 소리는 빌더(PoolAudioBuilder)가 `Art/Pipeline/pool/sound/sounds.json` 에서 채우고, 곡의 크기는 여기서 고친다.
    /// </summary>
    [CreateAssetMenu(menuName = "CatPool/Sound Set", fileName = "SO_SoundSet_")]
    public sealed class SoundSetAsset : ScriptableObject
    {
        [SerializeField] private SoundCue[] _cues = new SoundCue[0];

        [Header("Songs")]
        [SerializeField] private AudioClip _night;
        [SerializeField] private AudioClip _morning;
        [Tooltip("Volume of both songs at full level.")]
        [SerializeField] private float _songVolume = 0.5f;

        [Header("Song levels, as a share of the full level")]
        [Tooltip("While someone aims, thinks or picks a seat.")]
        [SerializeField] private float _calmLevel = 0.65f;
        [Tooltip("While the balls roll.")]
        [SerializeField] private float _rollLevel = 0.25f;
        [Tooltip("While a slow ball decides whether it reaches a paw.")]
        [SerializeField] private float _teeterLevel = 0.08f;

        [Header("Song fades (seconds)")]
        [SerializeField] private float _sinkSeconds = 0.35f;
        [Tooltip("The song reaches zero over this time, ending when the last ball stops.")]
        [SerializeField] private float _hushSeconds = 0.5f;
        [SerializeField] private float _returnSeconds = 1.2f;
        [SerializeField] private float _changeSeconds = 1.5f;

        public AudioClip Night => _night;
        public AudioClip Morning => _morning;
        public float SongVolume => _songVolume;
        public float CalmLevel => _calmLevel;
        public float RollLevel => _rollLevel;
        public float TeeterLevel => _teeterLevel;
        public float SinkSeconds => _sinkSeconds;
        public float HushSeconds => _hushSeconds;
        public float ReturnSeconds => _returnSeconds;

        /// <summary>한 곡에서 다른 곡으로, 또는 곡이 처음 들어오는 초.</summary>
        public float ChangeSeconds => _changeSeconds;

        public SoundCue Get(PoolSoundId id) => _cues[(int)id];

        /// <summary>소리 하나를 낸다. 재생기가 없으면 조용하다.</summary>
        public SoundHandle Play(PoolSoundId id, float volume = 1f, float pitch = 1f, float pan = 0f)
        {
            return Services.TryGet(out SoundPlayer player) ? player.Play(Get(id), volume, pitch, pan) : default;
        }

        /// <summary>모든 소리의 기억 자리를 미리 만든다. 판을 치는 동안 할당이 없게 씬의 첫머리에 부른다.</summary>
        public void Prepare(SoundPlayer player)
        {
            foreach (SoundCue cue in _cues) player.Prepare(cue);
        }
    }
}
