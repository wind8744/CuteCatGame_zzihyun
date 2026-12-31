using UnityEngine;

namespace CatGames.Core.Audio
{
    /// <summary>효과음 하나를 담은 에셋. 소리 표(게임마다 다르다)를 모르는 공통 부품이 이것으로 소리를 받는다.</summary>
    [CreateAssetMenu(menuName = "CatGames/Audio/Sound Cue", fileName = "SO_SoundCue_")]
    public sealed class SoundCueAsset : ScriptableObject
    {
        [SerializeField] private SoundCue _cue = new SoundCue();

        public SoundCue Cue => _cue;
    }
}
