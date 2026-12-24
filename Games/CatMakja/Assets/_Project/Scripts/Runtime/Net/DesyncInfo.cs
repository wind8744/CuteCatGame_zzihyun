namespace CatGames.CatMakja.Net
{
    /// <summary>확정 세계가 어긋난 자리의 기록 (M2 §3.1 탐지 + 기록 + 접기).</summary>
    public readonly struct DesyncInfo
    {
        public DesyncInfo(int frame, int peer, uint mine, uint theirs, DesyncCause cause)
        {
            Frame = frame;
            Peer = peer;
            Mine = mine;
            Theirs = theirs;
            Cause = cause;
        }

        /// <summary>어긋난 것이 처음 잡힌 프레임 수 (그만큼 지난 뒤의 상태가 다르다). 기한으로 접었으면 그때의 확정 프레임.</summary>
        public int Frame { get; }

        /// <summary>어긋난 상대 (방장이 본 손님, 손님이 본 방장).</summary>
        public int Peer { get; }

        /// <summary>이 기기의 해시와 상대의 해시. 모르면 0 이다.</summary>
        public uint Mine { get; }
        public uint Theirs { get; }

        /// <summary>어떻게 알았는가.</summary>
        public DesyncCause Cause { get; }
    }
}
