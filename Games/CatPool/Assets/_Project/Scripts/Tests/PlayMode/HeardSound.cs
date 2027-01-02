#if UNITY_EDITOR
namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>난 소리 하나와 그 프레임.</summary>
    internal readonly struct HeardSound
    {
        public HeardSound(string name, int frame, float volume, float pitch)
        {
            Name = name;
            Frame = frame;
            Volume = volume;
            Pitch = pitch;
        }

        public string Name { get; }
        public int Frame { get; }
        public float Volume { get; }
        public float Pitch { get; }
    }
}
#endif
