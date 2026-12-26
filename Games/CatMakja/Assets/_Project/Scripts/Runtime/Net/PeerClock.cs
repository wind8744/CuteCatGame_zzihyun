using CatGames.Net;

namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 링크 하나의 왕복 시간과 두 기기 시계의 차를 우리 묶음에 실은 시각으로 잰다 (M2 검토 1.2, 5.2). 전송이 주는 값에 기대지 않는다:
    /// 가짜, 직접, 릴레이에서 같은 코드가 돈다. 묶음마다 (내가 보낸 시각, 상대가 마지막으로 보낸 시각, 그것을 받고 지금까지 쥐고 있던 시간) 을 싣고,
    /// 최근 표본 가운데 왕복이 가장 짧은 것의 차를 쓴다 (흔들림은 늘 늦는 쪽으로만 틀린다). 방에서부터 재고 턴을 넘어 이어 쓴다.
    /// </summary>
    public sealed class PeerClock
    {
        /// <summary>시각 머리의 바이트 수.</summary>
        public const int HeaderBytes = 20;

        private const int SampleCount = 32;
        private const double Micro = 1e-6;
        private const double ToMicro = 1e6;
        private const int MaxHoldMicros = int.MaxValue;

        // 이보다 긴 왕복은 표본으로 쓰지 않는다 (유예를 넘긴 링크는 이미 끊긴 것이다)
        private const double MaxRtt = 10.0;

        // 시각을 마이크로초로 자르는 오차와 두 시계가 쥐고 있던 동안 벌어지는 차의 여유. 이 안의 음수는 0 으로 본다.
        private const double RttSlack = 0.002;

        private readonly double[] _rtt = new double[SampleCount];
        private readonly double[] _offset = new double[SampleCount];
        private int _next;
        private long _theirLastSend;
        private double _theirLastSendAt;
        private bool _hasTheirs;

        /// <summary>모은 표본의 수 (SampleCount 까지).</summary>
        public int Samples { get; private set; }

        /// <summary>
        /// 이 상대와의 왕복을 한 번이라도 쟀는가 (Reset 뒤로). 표본을 비우고 다시 재는 동안에도 (Samples 가 0) 참이다: 그동안은 앞의 값을 쓴다.
        /// </summary>
        public bool IsMeasured { get; private set; }

        /// <summary>버린 표본의 수 (왕복이 음수이거나 터무니없이 길다).</summary>
        public int Rejected { get; private set; }

        /// <summary>왕복 시간 (초). 최근 표본의 가장 짧은 값.</summary>
        public double Rtt { get; private set; }

        /// <summary>상대의 시계 − 나의 시계 (초).</summary>
        public double Offset { get; private set; }

        /// <summary>상대가 보낸 가장 새 묶음의 시각 (상대의 시계, 마이크로초). 그보다 옛 묶음은 순서가 바뀌어 온 것이다.</summary>
        public long TheirLatestSend => _theirLastSend;

        /// <summary>상대의 시각을 나의 시계로 옮긴다.</summary>
        public double ToLocal(double theirSeconds)
        {
            return theirSeconds - Offset;
        }

        public void Reset()
        {
            Samples = 0;
            Rejected = 0;
            IsMeasured = false;
            _next = 0;
            _hasTheirs = false;
            _theirLastSend = 0;
            Rtt = 0.0;
            Offset = 0.0;
        }

        /// <summary>보내는 묶음에 시각 머리를 쓴다. now 는 나의 시계 (초).</summary>
        public void WriteHeader(ref NetWriter w, double now)
        {
            w.Long((long)(now * ToMicro));
            w.Long(_hasTheirs ? _theirLastSend : 0L);
            double hold = _hasTheirs ? (now - _theirLastSendAt) * ToMicro : 0.0;
            w.Int(hold > MaxHoldMicros ? MaxHoldMicros : (int)hold);
        }

        /// <summary>받은 묶음의 시각 머리를 읽는다. 이 묶음이 지금까지 온 것 가운데 가장 새것이면 참 (순서가 바뀐 옛 묶음이 아니다).</summary>
        public bool ReadHeader(ref NetReader r, double now)
        {
            long theirSend = r.Long();
            long echo = r.Long();
            int hold = r.Int();
            if (r.IsBroken) return false;
            bool isNewest = !_hasTheirs || theirSend > _theirLastSend;
            if (isNewest)
            {
                _hasTheirs = true;
                _theirLastSend = theirSend;
                _theirLastSendAt = now;
            }

            // echo 가 0 이면 상대가 아직 내 묶음을 받지 못했다
            if (echo == 0L || hold < 0) return isNewest;
            double rtt = now - echo * Micro - hold * Micro;

            if (rtt > MaxRtt)
            {
                Rejected++;
                return isNewest;
            }

            if (!(rtt >= -RttSlack))
            {
                // 왕복이 음수다: 내 시계가 상대의 시계만큼 흐르지 않았거나 (잠든 동안 선 시계) 망가진 묶음이다. 0 으로 고쳐 쓰면 지어낸 값 하나가
                // 가장 좋은 표본이 되니 쓰지 않는다. 대신 모아 둔 표본도 믿을 수 없으니 비우고 다음 왕복부터 다시 잰다 (그동안은 앞의 값을 쓴다).
                Rejected++;
                Samples = 0;
                _next = 0;
                return isNewest;
            }

            if (rtt < 0.0) rtt = 0.0;
            _rtt[_next] = rtt;
            _offset[_next] = theirSend * Micro + rtt * 0.5 - now;
            _next = (_next + 1) % SampleCount;
            if (Samples < SampleCount) Samples++;
            IsMeasured = true;
            int best = 0;
            for (int i = 1; i < Samples; i++)
            {
                if (_rtt[i] < _rtt[best]) best = i;
            }

            Rtt = _rtt[best];
            Offset = _offset[best];
            return isNewest;
        }
    }
}
