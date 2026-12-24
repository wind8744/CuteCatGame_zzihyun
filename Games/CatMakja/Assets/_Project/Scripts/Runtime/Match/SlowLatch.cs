namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 온라인에서 화면이 느끼는 슬로모션 (음높이, 줌, 관중, 참새). 예측 세계가 걸면 바로 켜지고, 꺼지는 것은 확정을 본다:
    /// 확정 세계도 그 슬로모션을 걸었으면 예측이 끝낸 때에 끝나고, 예측이 물렸으면 확정 세계가 그 자리를 지나칠 때까지 켜 둔다 (그사이 다시 걸면 이어진다).
    /// 그래서 되감기가 걸었다 물렸다 해도 켜짐과 꺼짐이 한 번씩이다.
    /// </summary>
    internal struct SlowLatch
    {
        private int _ordinal;
        private int _frame;

        public bool IsOn { get; private set; }

        public void Reset()
        {
            IsOn = false;
            _ordinal = 0;
            _frame = 0;
        }

        /// <summary>
        /// isSlow·used 는 예측 세계의 것 (지금 늦추는가, 이 턴에 건 수), confirmedUsed·confirmedFrame 은 확정 세계의 것, frame 은 예측 세계의 프레임, window 는 창 W 다.
        /// </summary>
        public void Follow(bool isSlow, int used, int confirmedUsed, int confirmedFrame, int frame, int window)
        {
            if (isSlow)
            {
                if (!IsOn || used != _ordinal)
                {
                    _ordinal = used;
                    _frame = frame;
                }

                IsOn = true;
                return;
            }

            if (!IsOn) return;
            if (confirmedUsed >= _ordinal || confirmedFrame > _frame + window) IsOn = false;
        }
    }
}
