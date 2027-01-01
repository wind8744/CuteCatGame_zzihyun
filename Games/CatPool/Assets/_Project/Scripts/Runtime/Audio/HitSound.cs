namespace CatGames.CatPool.Audio
{
    /// <summary>틀 부딪힘 하나.</summary>
    public readonly struct HitSound
    {
        public HitSound(PoolSoundId id, float volume, float pitch, float pan, float peak)
        {
            Id = id;
            Volume = volume;
            Pitch = pitch;
            Pan = pan;
            Peak = peak;
        }

        public PoolSoundId Id { get; }
        public float Volume { get; }
        public float Pitch { get; }
        public float Pan { get; }

        /// <summary>이 소리의 가장 큰 표본 (소리 표의 음량을 곱하기 전).</summary>
        public float Peak { get; }

        public HitSound Scaled(float scale) => new HitSound(Id, Volume * scale, Pitch, Pan, Peak * scale);
    }
}
