using System;
using UnityEngine;

namespace CatGames.Core.Audio
{
    /// <summary>
    /// 효과음 하나를 트는 법: 번갈아 쓸 변형들, 음량, 높이의 흔들림, 함께 날 수 있는 수, 다시 나기까지의 틈, 우선순위.
    /// 게임의 ScriptableObject 안에 넣어 쓴다. 실행 중에 바뀌지 않는다 (마지막에 쓴 변형 같은 것은 SoundPlayer 가 기억한다).
    /// </summary>
    [Serializable]
    public sealed class SoundCue
    {
        [SerializeField] private AudioClip[] _clips = Array.Empty<AudioClip>();
        [Range(0f, 1f)]
        [SerializeField] private float _volume = 1f;
        [Tooltip("Random pitch range. 0.04 plays at 0.96 to 1.04. Keep it 0 for sounds with a musical note: the shift takes them off the scale.")]
        [SerializeField] private float _pitchJitter = 0.04f;
        [Tooltip("The oldest one stops when one more than this starts.")]
        [SerializeField] private int _maxVoices = 2;
        [Tooltip("Seconds before the same cue may start again. Earlier requests are dropped.")]
        [SerializeField] private float _minInterval = 0.04f;
        [Tooltip("Higher numbers take a voice from lower ones when all voices are busy.")]
        [SerializeField] private int _priority;
        [SerializeField] private bool _loop;

        /// <summary>직렬화가 쓴다.</summary>
        public SoundCue()
        {
        }

        /// <summary>코드로 만든다 (테스트, 에셋 없이 쓰는 곳).</summary>
        public SoundCue(AudioClip[] clips, float volume = 1f, float pitchJitter = 0f, int maxVoices = 2, float minInterval = 0f, int priority = 0, bool loop = false)
        {
            _clips = clips ?? throw new ArgumentNullException(nameof(clips));
            _volume = volume;
            _pitchJitter = pitchJitter;
            _maxVoices = maxVoices;
            _minInterval = minInterval;
            _priority = priority;
            _loop = loop;
        }

        public int ClipCount => _clips.Length;
        public float Volume => _volume;
        public float PitchJitter => _pitchJitter;
        public int MaxVoices => _maxVoices;
        public float MinInterval => _minInterval;
        public int Priority => _priority;
        public bool Loop => _loop;

        /// <summary>변형 하나.</summary>
        public AudioClip GetClip(int index)
        {
            return _clips[index];
        }
    }
}
