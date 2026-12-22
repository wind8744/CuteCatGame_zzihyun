namespace CatGames.OtherAudio
{
    /// <summary>정해 준 대로 답한다. 테스트가 다른 앱의 음악을 켜고 끌 때 끼운다. Set 한 값은 진짜처럼 다음 Refresh 에 보인다.</summary>
    public sealed class FixedOtherAudio : IOtherAudio
    {
        private bool _next;

        /// <summary>처음의 답을 정해 만든다.</summary>
        public FixedOtherAudio(bool isPlaying)
        {
            _next = isPlaying;
            IsPlaying = isPlaying;
        }

        public bool IsSupported => true;
        public bool IsPlaying { get; private set; }

        /// <summary>다른 앱의 음악이 시작했거나 끝난 것으로 한다.</summary>
        public void Set(bool isPlaying)
        {
            _next = isPlaying;
        }

        public bool Refresh()
        {
            if (_next == IsPlaying) return false;
            IsPlaying = _next;
            return true;
        }
    }
}
