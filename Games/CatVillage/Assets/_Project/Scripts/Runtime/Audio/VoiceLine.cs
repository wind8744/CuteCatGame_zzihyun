using CatGames.Core.Audio;

namespace CatGames.CatVillage.Audio
{
    /// <summary>한 입이 할 말 하나.</summary>
    public readonly struct VoiceLine
    {
        public VoiceLine(VoiceMouth mouth, SoundCue cue, float volume, VoiceRank rank, float delaySeconds = 0f, SoundCue tail = null)
        {
            Mouth = mouth;
            Cue = cue;
            Volume = volume;
            Rank = rank;
            DelaySeconds = delaySeconds;
            Tail = tail;
        }

        public VoiceMouth Mouth { get; }

        public SoundCue Cue { get; }

        /// <summary>cue 의 음량에 곱하는 크기.</summary>
        public float Volume { get; }

        public VoiceRank Rank { get; }

        /// <summary>먼저 난 소리(냠냠, 자장가) 뒤에 나오도록 기다리는 실제 시간. 0 이면 누른 그 프레임의 답이다.</summary>
        public float DelaySeconds { get; }

        /// <summary>말이 끝나면 이어서 잠깐 내는 고리 소리 (골골). 없으면 null.</summary>
        public SoundCue Tail { get; }
    }
}
