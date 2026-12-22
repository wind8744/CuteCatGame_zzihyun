using System;
using UnityEngine;
using CatGames.Core.Audio;

namespace CatGames.Cats
{
    /// <summary>
    /// 고양이 하나의 목소리. 에셋 `Runtime/Voices/SO_CatVoice_&lt;이름&gt;` 은 에디터의 CatVoiceBuilder 가 만든다. 모든 게임이 같은 목소리를 쓴다.
    /// CatDefinition 은 이것을 가리키지 않는다: 목소리를 쓰는 게임의 빌드에만 실린다. 게임마다의 크기는 틀 때 SoundPlayer.Play 의 volume 으로 곱한다.
    /// </summary>
    public sealed class CatVoice : ScriptableObject
    {
        // CatVoiceId 의 번호 순서
        [SerializeField] private SoundCue[] _cues = Array.Empty<SoundCue>();

        // 힘주는 소리와 놀란 소리는 이만큼 쉬고 나서야 또 낸다 (초). 무심한 고양이일수록 길다.
        [SerializeField] private float _restSeconds = 0.5f;

        /// <summary>힘주는 소리와 놀란 소리를 낸 뒤 쉬는 시간 (초). 지키는 것은 게임이다.</summary>
        public float RestSeconds => _restSeconds;

        /// <summary>그 종류의 소리.</summary>
        public SoundCue Get(CatVoiceId id)
        {
            return _cues[(int)id];
        }

        /// <summary>처음 트는 순간의 할당을 미리 치른다.</summary>
        public void Prepare(SoundPlayer player)
        {
            foreach (SoundCue cue in _cues) player.Prepare(cue);
        }

        // 빌더만 쓴다. cues 는 CatVoiceId 의 번호 순서다.
        internal void SetCues(SoundCue[] cues, float restSeconds)
        {
            _cues = cues;
            _restSeconds = restSeconds;
        }
    }
}
