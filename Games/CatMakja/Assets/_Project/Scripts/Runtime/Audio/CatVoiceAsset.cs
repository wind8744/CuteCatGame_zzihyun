using System;
using UnityEngine;
using CatGames.Core.Audio;

namespace CatGames.CatMakja.Audio
{
    /// <summary>고양이 하나의 목소리. 에셋 `SO_CatVoice_<이름>` 은 빌더가 만든다.</summary>
    public sealed class CatVoiceAsset : ScriptableObject
    {
        // CatVoiceId 의 번호 순서
        [SerializeField] private SoundCue[] _cues = Array.Empty<SoundCue>();

        public SoundCue Get(CatVoiceId id)
        {
            return _cues[(int)id];
        }

        /// <summary>처음 트는 순간의 할당을 미리 치른다.</summary>
        public void Prepare(SoundPlayer player)
        {
            foreach (SoundCue cue in _cues) player.Prepare(cue);
        }
    }
}
