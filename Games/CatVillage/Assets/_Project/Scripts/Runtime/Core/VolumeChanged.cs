namespace CatGames.CatVillage.Core
{
    /// <summary>설정 창에서 음량을 한 칸이라도 바꿨다 (M10e S10b). 값은 이미 DeviceSettings 에 저장됐다. 고른 크기를 들려주는 쪽이 듣는다.</summary>
    public readonly struct VolumeChanged
    {
        public VolumeChanged(VolumeKind kind, float volume)
        {
            Kind = kind;
            Volume = volume;
        }

        /// <summary>어느 줄인가.</summary>
        public VolumeKind Kind { get; }

        /// <summary>새 음량 (0..1).</summary>
        public float Volume { get; }
    }
}
