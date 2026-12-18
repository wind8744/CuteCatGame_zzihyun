namespace CatGames.Haptics
{
    /// <summary>아무것도 하지 않는 진동 (에디터, 진동이 없는 기기).</summary>
    public sealed class NullHaptics : IHaptics
    {
        public bool IsSupported => false;

        public void Play(HapticKind kind)
        {
        }
    }
}
