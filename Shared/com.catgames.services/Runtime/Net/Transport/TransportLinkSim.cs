namespace CatGames.Net.Transport
{
    /// <summary>
    /// 전송의 흉내 지연·손실 (Unity Transport 의 시뮬레이터 단계). 이 기기가 보내는 묶음에만 건다: 양쪽이 같은 값을 쓰면 왕복이 두 배가 된다.
    /// 개발용이다. 지연은 드라이버를 돌릴 때 (Pump) 풀리니 렌더 주기만큼 거칠다.
    /// </summary>
    public struct TransportLinkSim
    {
        /// <summary>보내는 묶음마다의 지연과 그 둘레의 흔들림 (밀리초).</summary>
        public int DelayMs { get; set; }
        public int JitterMs { get; set; }

        /// <summary>사라지는 몫과 한 번 더 가는 몫 (백분율, 0–100). 신뢰 길의 묶음은 사라지면 전송이 다시 보낸다.</summary>
        public int DropPercent { get; set; }
        public int DuplicatePercent { get; set; }

        /// <summary>흉내의 씨앗 (0 이면 전송이 고른다).</summary>
        public uint Seed { get; set; }

        /// <summary>무엇이든 흉내 내는가.</summary>
        public bool IsOn => DelayMs > 0 || JitterMs > 0 || DropPercent > 0 || DuplicatePercent > 0;

        /// <summary>지연과 흔들림 (밀리초), 손실 (백분율) 만 정한 흉내.</summary>
        public static TransportLinkSim Lossy(int delayMs, int jitterMs, int dropPercent, uint seed = 0)
        {
            return new TransportLinkSim { DelayMs = delayMs, JitterMs = jitterMs, DropPercent = dropPercent, Seed = seed };
        }
    }
}
