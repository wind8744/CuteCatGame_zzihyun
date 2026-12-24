namespace CatGames.CatMakja.Net
{
    /// <summary>확정 해시가 어긋난 자리의 기록 (M2 §3.1 탐지 + 기록 + 접기).</summary>
    public readonly struct DesyncInfo
    {
        public DesyncInfo(int frame, int peer, uint mine, uint theirs)
        {
            Frame = frame;
            Peer = peer;
            Mine = mine;
            Theirs = theirs;
        }

        /// <summary>어긋난 것이 처음 잡힌 프레임 수 (그만큼 지난 뒤의 상태가 다르다).</summary>
        public int Frame { get; }

        /// <summary>어긋난 상대 (방장이 본 손님, 손님이 본 방장).</summary>
        public int Peer { get; }

        /// <summary>이 기기의 해시와 상대의 해시. 손님은 방장의 해시를 모르면 0 이다.</summary>
        public uint Mine { get; }
        public uint Theirs { get; }
    }
}
