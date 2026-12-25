namespace CatGames.CatMakja.Net
{
    /// <summary>링크의 수치. 시뮬이 모르는 값이라 기기마다 달라도 판은 같다.</summary>
    public sealed class LinkTuning
    {
        /// <summary>그 상대에게 이만큼 (초) 아무 비신뢰 묶음도 보내지 않았으면 빈 묶음을 보낸다: 턴 사이에도 살아 있음과 시계를 잰다.</summary>
        public double KeepAliveSeconds { get; set; } = 0.25;

        /// <summary>받을 세션이 아직 없는 턴의 신뢰 메시지를 이만큼 (초) 든다. 넘으면 버린다 (턴 번호는 256 에서 감긴다).</summary>
        public double HoldSeconds { get; set; } = 10.0;

        /// <summary>들고 있는 메시지의 한도. 넘으면 가장 오래된 것을 버린다.</summary>
        public int HoldCapacity { get; set; } = 32;

        /// <summary>창이 차서 못 보낸 신뢰 메시지의 한도. 넘으면 새것을 받지 않는다 (그 상대는 침묵이나 기한으로 정리된다).</summary>
        public int OutboxCapacity { get; set; } = 64;

        /// <summary>이모트를 이만큼 (초) 에 하나만 보낸다.</summary>
        public double EmoteGapSeconds { get; set; } = 1.0;

        /// <summary>
        /// 같은 기기의 이모트를 이만큼 (초) 에 하나만 받는다 (방장은 넘기지도 않는다). 남의 기기가 간격을 지킨다고 믿지 않는다.
        /// 보내는 간격보다 조금 짧다: 길이 흔들려 두 개가 붙어 와도 지킨 쪽의 것은 버리지 않는다.
        /// </summary>
        public double EmoteAcceptSeconds { get; set; } = 0.75;

        /// <summary>소품 고르기의 상태를 이만큼 (초) 마다 다시 보낸다. 바뀐 순간에는 기다리지 않고 바로 보낸다.</summary>
        public double PickRepeatSeconds { get; set; } = 0.2;
    }
}
