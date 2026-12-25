namespace CatGames.CatMakja.Core
{
    /// <summary>상대의 이모트를 껐거나 다시 켰다. 이 경기 동안만 살고 저장하지 않는다 (M2 §3.9).</summary>
    public readonly struct EmoteMuteChanged
    {
        public EmoteMuteChanged(bool isMuted)
        {
            IsMuted = isMuted;
        }

        public bool IsMuted { get; }
    }
}
