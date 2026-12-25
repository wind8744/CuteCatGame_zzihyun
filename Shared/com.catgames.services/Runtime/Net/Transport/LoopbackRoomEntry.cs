#if UNITY_EDITOR || DEVELOPMENT_BUILD
namespace CatGames.Net.Transport
{
    /// <summary>
    /// 루프백 방에 들어가는 일 하나 (에디터와 Development 빌드에만 있다). 방장은 만들자마자 열려 있고, 손님은 첫 인사의 답을 받을 때까지 Update 가 채널을 돌린다.
    /// 열린 뒤에는 채널을 건드리지 않는다 (주인의 것이다): 닫혔는지만 본다.
    /// </summary>
    internal sealed class LoopbackRoomEntry : IRoomEntry
    {
        // 전송의 기본 (500 ms × 10 번) 이 먼저 답한다: 이 기한은 그것이 답하지 못할 때의 그물이다
        private const double DefaultTimeoutSeconds = 10.0;
        private const double NotStarted = double.NaN;

        private readonly TransportChannel _channel;
        private readonly double _timeout;
        private double _startedAt = NotStarted;

        public LoopbackRoomEntry(TransportSettings settings, bool isHost, double timeoutSeconds)
        {
            IsHost = isHost;
            _timeout = timeoutSeconds > 0.0 ? timeoutSeconds : DefaultTimeoutSeconds;
            _channel = isHost ? TransportChannel.HostLoopback(settings) : TransportChannel.JoinLoopback(settings);
            if (!isHost) Code = LoopbackRoomService.CodeOf(settings.Port);
            Watch();
        }

        public RoomEntryState State { get; private set; }
        public RoomFailure Failure { get; private set; }
        public int Detail { get; private set; }
        public bool IsHost { get; }
        public string Code { get; private set; }
        public INetChannel Channel => State == RoomEntryState.Open ? _channel : null;

        public void Update(double now)
        {
            if (State == RoomEntryState.Closed) return;
            if (State == RoomEntryState.Open)
            {
                // 방장을 잃은 손님의 채널은 스스로 닫힌다 (방장의 채널은 스스로 닫히지 않는다: 닫혔다면 주인이 링크로 닫은 것이다)
                if (_channel.State == NetChannelState.Closed) Fail(IsHost ? RoomFailure.None : RoomFailure.Lost);
                return;
            }

            if (double.IsNaN(_startedAt)) _startedAt = now;
            _channel.Pump();
            Watch();
            if (State == RoomEntryState.Entering && now - _startedAt >= _timeout) Fail(RoomFailure.TimedOut);
        }

        public void Close()
        {
            if (State == RoomEntryState.Closed) return;
            Fail(State == RoomEntryState.Entering ? RoomFailure.Canceled : RoomFailure.None);
        }

        private void Watch()
        {
            if (_channel.State == NetChannelState.Open)
            {
                if (IsHost) Code = LoopbackRoomService.CodeOf(_channel.Port);
                State = RoomEntryState.Open;
            }
            else if (_channel.State == NetChannelState.Closed)
            {
                Detail = (int)_channel.OpenFailure;
                Fail(FailureOf(_channel.OpenFailure));
            }
        }

        private void Fail(RoomFailure failure)
        {
            State = RoomEntryState.Closed;
            Failure = failure;
            _channel.Close();
        }

        private static RoomFailure FailureOf(NetOpenFailure failure)
        {
            switch (failure)
            {
                // 이 컴퓨터 안에서 답이 없다는 것은 그 포트에 방이 없다는 뜻이다
                case NetOpenFailure.Unreachable:
                    return RoomFailure.BadCode;
                case NetOpenFailure.RoomFull:
                    return RoomFailure.RoomFull;
                case NetOpenFailure.VersionMismatch:
                    return RoomFailure.VersionMismatch;
                case NetOpenFailure.LocalError:
                    return RoomFailure.NoConnection;
                default:
                    return RoomFailure.Refused;
            }
        }
    }
}
#endif
