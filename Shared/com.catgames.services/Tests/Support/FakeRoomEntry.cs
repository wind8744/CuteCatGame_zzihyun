namespace CatGames.Net.TestSupport
{
    /// <summary>가짜 방 서비스에 들어가는 일 하나. FakeRoomService 의 Create·Join 이 만든다.</summary>
    internal sealed class FakeRoomEntry : IRoomEntry
    {
        private const double NotStarted = double.NaN;

        private readonly FakeRoomService _service;
        private readonly RoomRequest _request;
        private readonly string _wanted;
        private readonly double _timeout;
        private readonly double _answerAt;
        private FakeRoomService.FakeRoom _room;
        private FakeNetChannel _channel;
        private double _startedAt = NotStarted;

        // wanted 가 null 이면 만드는 청이고, 아니면 그 코드로 들어가는 청이다. answerAt 은 답이 나오는 때 (서비스의 시계).
        public FakeRoomEntry(FakeRoomService service, RoomRequest request, string wanted, double timeout, double answerAt)
        {
            _service = service;
            _request = request;
            _wanted = wanted;
            _timeout = timeout;
            _answerAt = answerAt;
            IsHost = wanted == null;
        }

        public RoomEntryState State { get; private set; }
        public RoomFailure Failure { get; private set; }
        public int Detail => 0;
        public bool IsHost { get; }
        public string Code { get; private set; }
        public INetChannel Channel => State == RoomEntryState.Open ? _channel : null;

        public void Update(double now)
        {
            if (State == RoomEntryState.Closed) return;
            if (State == RoomEntryState.Open)
            {
                // 서비스가 방을 닫았다 (자리를 비운 사이의 일도 돌아온 뒤의 첫 Update 가 여기서 안다), 또는 방장이 방을 닫고 나갔다
                if (_room.WasKilled || (!IsHost && _room.IsDead)) Fail(RoomFailure.Lost);
                else if (_channel.State == NetChannelState.Closed) Fail(RoomFailure.None);
                return;
            }

            if (double.IsNaN(_startedAt)) _startedAt = now;
            if (!_service.IsSilent && _service.Now >= _answerAt)
            {
                Resolve();
                return;
            }

            if (now - _startedAt >= _timeout) Fail(RoomFailure.TimedOut);
        }

        public void Close()
        {
            if (State == RoomEntryState.Closed) return;
            if (State == RoomEntryState.Entering)
            {
                Fail(RoomFailure.Canceled);
                return;
            }

            State = RoomEntryState.Closed;
            Leave();
        }

        internal void Fail(RoomFailure failure)
        {
            if (State == RoomEntryState.Closed) return;
            bool wasOpen = State == RoomEntryState.Open;
            State = RoomEntryState.Closed;
            Failure = failure;
            if (wasOpen) Leave();
        }

        private void Resolve()
        {
            _room = IsHost ? _service.Open(_request, out RoomFailure failure) : _service.Enter(_wanted, _request, out failure);
            if (_room == null)
            {
                Fail(failure);
                return;
            }

            _channel = _room.Net.AddPeer();
            _room.Joined++;
            _room.Present++;
            Code = _room.Code;
            State = RoomEntryState.Open;
        }

        private void Leave()
        {
            if (_room == null) return;
            _room.Present--;

            // 만든 쪽이 나가면 방이 닫힌다
            if (IsHost) _room.IsDead = true;
            _channel.Close();
        }
    }
}
