namespace CatGames.OtherAudio
{
    /// <summary>다른 앱의 소리를 알 수 없는 곳 (에디터, 아직 구현이 없는 플랫폼). 늘 나지 않는 것으로 본다.</summary>
    public sealed class NullOtherAudio : IOtherAudio
    {
        public bool IsSupported => false;
        public bool IsPlaying => false;

        public bool Refresh()
        {
            return false;
        }
    }
}
