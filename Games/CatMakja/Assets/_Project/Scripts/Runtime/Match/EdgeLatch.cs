namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 되감기에 깜빡일 수 있는 참·거짓을 한 번만 느끼게 잡아 둔다 (온라인의 보이는 세계): 켜지는 것은 바로 따르고,
    /// 꺼지는 것은 그만큼의 프레임 동안 내내 거짓이었을 때 따른다. 그사이에 다시 참이 되면 켜진 채라, 가장자리에서 나는 소리와 진동이 되풀이되지 않는다.
    /// </summary>
    internal struct EdgeLatch
    {
        private int _offSince;
        private bool _isFading;

        public bool IsOn { get; private set; }

        public void Reset()
        {
            IsOn = false;
            _isFading = false;
        }

        /// <summary>이 프레임의 값을 본다. frame 은 뒤로 가지 않는 프레임 번호다.</summary>
        public void Follow(bool value, int frame, int holdFrames)
        {
            if (value)
            {
                IsOn = true;
                _isFading = false;
                return;
            }

            if (!IsOn) return;
            if (!_isFading)
            {
                _isFading = true;
                _offSince = frame;
            }

            if (frame - _offSince >= holdFrames) Reset();
        }
    }
}
