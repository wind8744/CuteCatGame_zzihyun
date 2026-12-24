namespace CatGames.Net.TestSupport
{
    /// <summary>가짜 채널의 손님 ↔ 방장 링크 하나의 사정. 두 방향이 같은 값을 쓴다 (끊김과 UpDelay·DownDelay 만 방향마다 다르다).</summary>
    public struct FakeLinkProfile
    {
        /// <summary>한쪽 지연의 바닥 (초).</summary>
        public double Delay { get; set; }

        /// <summary>손님 → 방장 방향에만 더하는 지연 (초). 두 방향이 다른 링크: 왕복의 반으로 잰 시계의 차가 이 값의 반만큼 틀린다.</summary>
        public double UpDelay { get; set; }

        /// <summary>방장 → 손님 방향에만 더하는 지연 (초). 손님이 잰 시계의 차가 이 값의 반만큼 늦는 쪽으로 틀린다.</summary>
        public double DownDelay { get; set; }

        /// <summary>묶음마다 0..Jitter 초를 더한다. 보내는 틈보다 크면 순서가 바뀐다.</summary>
        public double Jitter { get; set; }

        /// <summary>비신뢰 묶음이 사라지는 몫 (0..1). 신뢰 묶음은 사라지는 대신 Resend 초씩 늦는다 (많아야 <see cref="FakeNet.MaxResends"/> 번). 1 이면 비신뢰는 하나도 닿지 않고 신뢰만 늦게 닿는다.</summary>
        public double Loss { get; set; }

        /// <summary>비신뢰 묶음이 한 번 더 닿는 몫 (0..1).</summary>
        public double Duplicate { get; set; }

        /// <summary>비신뢰 묶음이 ReorderDelay 초만큼 뒤로 밀리는 몫 (0..1).</summary>
        public double Reorder { get; set; }
        public double ReorderDelay { get; set; }

        /// <summary>신뢰 묶음이 한 번 사라질 때마다 다시 보내는 데 드는 시간 (초).</summary>
        public double Resend { get; set; }

        /// <summary>아무 일도 없는 링크 (지연 0).</summary>
        public static FakeLinkProfile Perfect => new FakeLinkProfile { Resend = 0.1 };

        /// <summary>지연과 흔들림 (초), 손실만 정한 링크.</summary>
        public static FakeLinkProfile Lossy(double delay, double jitter, double loss)
        {
            return new FakeLinkProfile { Delay = delay, Jitter = jitter, Loss = loss, Resend = 0.1 };
        }
    }
}
