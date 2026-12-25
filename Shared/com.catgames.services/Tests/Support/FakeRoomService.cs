using System;
using System.Collections.Generic;

namespace CatGames.Net.TestSupport
{
    /// <summary>
    /// 한 프로세스 안의 가짜 방 서비스 (M2 §3.6, 검토 6.1). 방 하나가 FakeNet 하나다. 가상 시계 위에서 서비스가 낼 수 있는 일을 재현한다:
    /// 느린 응답 (CreateSeconds·JoinSeconds), 영영 오지 않는 답 (IsSilent: 청한 쪽의 기한이 TimedOut 을 낸다), 연결 없음 (IsOnline),
    /// 서비스의 거절 (NextFailure), 틀린 코드, 찬 방, 다른 규약, 취소, 그리고 자리를 비운 사이 방이 죽음 (KillRoom).
    /// 시계는 둘이다: 서비스의 시각 (AdvanceTo. 응답이 걸리는 시간과 방의 FakeNet 이 이것을 본다) 과 기기의 시각 (IRoomEntry.Update 의 now. 기한만 잰다).
    /// </summary>
    public sealed class FakeRoomService : IRoomService
    {
        /// <summary>가짜 코드의 길이.</summary>
        public const int CodeLength = 6;

        // 헷갈리는 글자 (0·O, 1·I) 를 뺀 것
        private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        private const double DefaultTimeoutSeconds = 15.0;
        private const int MinPeers = 2;

        private readonly List<FakeRoom> _rooms = new List<FakeRoom>();
        private readonly uint _seed;
        private FakeRandom _random;

        public FakeRoomService(uint seed)
        {
            _seed = seed;
            _random = new FakeRandom(seed);
        }

        public bool IsAvailable { get; set; } = true;
        public RoomCodeShape CodeShape => new RoomCodeShape(CodeLength, CodeLength, false);

        /// <summary>서비스의 가상 시각 (초).</summary>
        public double Now { get; private set; }

        /// <summary>방을 만드는 데, 들어가는 데 걸리는 시간 (서비스의 시계로, 초).</summary>
        public double CreateSeconds { get; set; }
        public double JoinSeconds { get; set; }

        /// <summary>거짓이면 서비스에 닿지 못한다: 그동안 답이 나오는 청은 NoConnection 으로 닫힌다.</summary>
        public bool IsOnline { get; set; } = true;

        /// <summary>참이면 답이 영영 오지 않는다: 청한 쪽의 기한이 지나 TimedOut 이 된다.</summary>
        public bool IsSilent { get; set; }

        /// <summary>None 이 아니면 다음에 답이 나오는 청 하나가 이 까닭으로 닫힌다 (서비스의 거절, 한도 따위).</summary>
        public RoomFailure NextFailure { get; set; }

        /// <summary>지금까지 만들어진 방과 그 가운데 살아 있는 방의 수.</summary>
        public int Created => _rooms.Count;

        public int Alive
        {
            get
            {
                int count = 0;
                foreach (FakeRoom room in _rooms)
                {
                    if (!room.IsDead) count++;
                }

                return count;
            }
        }

        public IRoomEntry Create(RoomRequest request)
        {
            if (request.MaxPeers < MinPeers || request.MaxPeers > NetLimits.MaxPeers) throw new ArgumentOutOfRangeException(nameof(request), "MaxPeers 는 2 이상 " + NetLimits.MaxPeers + " 이하다");
            var entry = new FakeRoomEntry(this, request, null, Timeout(request), Now + CreateSeconds);
            if (!IsAvailable) entry.Fail(RoomFailure.Refused);
            return entry;
        }

        public IRoomEntry Join(string code, RoomRequest request)
        {
            string clean = CodeShape.Fits(code) ? code.Trim().ToUpperInvariant() : null;
            var entry = new FakeRoomEntry(this, request, clean ?? string.Empty, Timeout(request), Now + JoinSeconds);
            if (!IsAvailable) entry.Fail(RoomFailure.Refused);
            else if (clean == null) entry.Fail(RoomFailure.BadCode);
            return entry;
        }

        /// <summary>서비스의 시계를 그 시각으로 옮긴다 (뒤로는 가지 않는다). 모든 방의 가짜 채널도 함께 간다.</summary>
        public void AdvanceTo(double now)
        {
            if (now > Now) Now = now;
            foreach (FakeRoom room in _rooms)
            {
                room.Net.AdvanceTo(Now);
            }
        }

        /// <summary>그 코드의 방의 가짜 채널 (링크의 사정, 끊김을 정할 때). 없는 코드면 null.</summary>
        public FakeNet NetOf(string code)
        {
            FakeRoom room = Find(code);
            return room?.Net;
        }

        /// <summary>
        /// 서비스가 그 방을 닫는다 (방장이 자리를 비운 사이 서비스의 기한이 지났다). 그 코드로는 더 들어가지 못한다 (BadCode).
        /// 안에 있던 기기의 IRoomEntry 는 다음 Update 에 Closed 가 되고 Failure 가 Lost 이며 그때 채널도 닫힌다. 없는 코드면 거짓.
        /// </summary>
        public bool KillRoom(string code)
        {
            FakeRoom room = Find(code);
            if (room == null || room.IsDead) return false;
            room.IsDead = true;
            room.WasKilled = true;

            // 길이 끊긴다: 방장의 채널이 죽고 손님들의 채널은 방장이 나갔다고 듣는다. 입장들은 다음 Update 에 제 채널을 닫는다.
            room.Net.Kill(0, true);
            return true;
        }

        // 답이 나올 때가 됐다: 방을 만든다
        internal FakeRoom Open(RoomRequest request, out RoomFailure failure)
        {
            failure = Answer();
            if (failure != RoomFailure.None) return null;
            string code;
            do
            {
                code = NewCode();
            }
            while (Find(code) != null);

            var room = new FakeRoom(code, request, new FakeNet(_seed + (uint)_rooms.Count + 1u));
            room.Net.AdvanceTo(Now);
            _rooms.Add(room);
            return room;
        }

        // 답이 나올 때가 됐다: 그 코드의 방을 찾는다
        internal FakeRoom Enter(string code, RoomRequest request, out RoomFailure failure)
        {
            failure = Answer();
            if (failure != RoomFailure.None) return null;
            FakeRoom room = Find(code);
            if (room == null || room.IsDead) failure = RoomFailure.BadCode;
            else if (room.Request.Protocol != request.Protocol) failure = RoomFailure.VersionMismatch;
            else if (room.Present >= room.Request.MaxPeers || room.Joined >= NetLimits.MaxPeers) failure = RoomFailure.RoomFull;
            return failure == RoomFailure.None ? room : null;
        }

        private RoomFailure Answer()
        {
            if (!IsOnline) return RoomFailure.NoConnection;
            RoomFailure forced = NextFailure;
            NextFailure = RoomFailure.None;
            return forced;
        }

        private static double Timeout(RoomRequest request)
        {
            return request.TimeoutSeconds > 0.0 ? request.TimeoutSeconds : DefaultTimeoutSeconds;
        }

        private FakeRoom Find(string code)
        {
            if (code == null) return null;
            foreach (FakeRoom room in _rooms)
            {
                if (string.Equals(room.Code, code.Trim(), StringComparison.OrdinalIgnoreCase)) return room;
            }

            return null;
        }

        private string NewCode()
        {
            var chars = new char[CodeLength];
            for (int i = 0; i < chars.Length; i++)
            {
                chars[i] = Alphabet[_random.Below(Alphabet.Length)];
            }

            return new string(chars);
        }

        // 가짜 서비스가 아는 방 하나
        internal sealed class FakeRoom
        {
            public FakeRoom(string code, RoomRequest request, FakeNet net)
            {
                Code = code;
                Request = request;
                Net = net;
            }

            public string Code { get; }
            public RoomRequest Request { get; }
            public FakeNet Net { get; }

            /// <summary>방장이 닫았거나 서비스가 닫았다. 더 들어가지 못한다.</summary>
            public bool IsDead { get; set; }

            /// <summary>서비스가 닫았다 (KillRoom): 안에 있던 기기에게는 Lost 다.</summary>
            public bool WasKilled { get; set; }

            /// <summary>지금까지 들어온 기기의 수 (가짜 채널의 번호가 여기서 나온다) 와 지금 안에 있는 수.</summary>
            public int Joined { get; set; }
            public int Present { get; set; }
        }
    }
}
