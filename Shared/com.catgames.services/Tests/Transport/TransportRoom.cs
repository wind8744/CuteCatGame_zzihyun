using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace CatGames.Net.Transport.Tests
{
    /// <summary>
    /// 시험의 방: 한 프로세스 안의 진짜 드라이버 여럿을 127.0.0.1 의 빈 포트로 잇는다. 진짜 소켓이라 실제 시간으로 돈다:
    /// 조건이 설 때까지 모두를 돌리고 (Pump → Poll → Flush) 1 ms 씩 쉰다. 끌어온 것은 채널마다 적어 둔다.
    /// </summary>
    internal sealed class TransportRoom : IDisposable
    {
        public const uint Protocol = 0xCA7u;
        public const int WaitMs = 3000;

        private readonly byte[] _buffer = new byte[TransportChannel.PayloadSize];

        public TransportRoom(Action<TransportSettings> tune = null)
        {
            Tune = tune;
            Host = TransportChannel.HostLoopback(Settings(0));
            All.Add(Host);
            Seen.Add(new List<Heard>());
        }

        public Action<TransportSettings> Tune { get; }
        public TransportChannel Host { get; private set; }
        public List<TransportChannel> All { get; } = new List<TransportChannel>();

        /// <summary>채널마다 끌어온 것 (All 과 같은 차례).</summary>
        public List<List<Heard>> Seen { get; } = new List<List<Heard>>();

        /// <summary>돌리지 않는 채널 (멈춘 앱).</summary>
        public HashSet<TransportChannel> Frozen { get; } = new HashSet<TransportChannel>();

        /// <summary>돌리되 끌어오지 않는 채널.</summary>
        public HashSet<TransportChannel> Deaf { get; } = new HashSet<TransportChannel>();

        public TransportSettings Settings(int port)
        {
            var settings = new TransportSettings { Port = port, Protocol = Protocol, ConnectTimeoutMs = 100, MaxConnectAttempts = 20 };
            Tune?.Invoke(settings);
            return settings;
        }

        /// <summary>손님을 하나 더하고 열릴 때까지 돌린다.</summary>
        public TransportChannel Join(Action<TransportSettings> tune = null)
        {
            TransportChannel guest = JoinWithoutWaiting(tune);
            Run(() => guest.State != NetChannelState.Connecting, "손님이 열리거나 거절된다");
            return guest;
        }

        public TransportChannel JoinWithoutWaiting(Action<TransportSettings> tune = null)
        {
            TransportSettings settings = Settings(Host.Port);
            tune?.Invoke(settings);
            TransportChannel guest = TransportChannel.JoinLoopback(settings);
            All.Add(guest);
            Seen.Add(new List<Heard>());
            return guest;
        }

        public List<Heard> SeenBy(TransportChannel channel)
        {
            return Seen[All.IndexOf(channel)];
        }

        /// <summary>모두를 한 번 돌린다: Pump → Poll (끝까지) → Flush.</summary>
        public void Step()
        {
            for (int i = 0; i < All.Count; i++)
            {
                TransportChannel channel = All[i];
                if (Frozen.Contains(channel)) continue;
                channel.Pump();
                if (!Deaf.Contains(channel)) Drain(channel);
                channel.Flush();
            }
        }

        public void Drain(TransportChannel channel)
        {
            List<Heard> seen = SeenBy(channel);
            while (channel.Poll(_buffer, out NetEvent e))
            {
                var bytes = new byte[e.Kind == NetEventKind.Data ? e.Length : 0];
                Buffer.BlockCopy(_buffer, 0, bytes, 0, bytes.Length);
                seen.Add(new Heard(e, bytes));
            }
        }

        /// <summary>조건이 설 때까지 돌린다. 넘기면 던진다. 걸린 시간 (밀리초) 을 돌려준다.</summary>
        public double Run(Func<bool> until, string what, int timeoutMs = WaitMs)
        {
            long start = Stopwatch.GetTimestamp();
            while (true)
            {
                Step();
                double elapsed = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
                if (until()) return elapsed;
                if (elapsed > timeoutMs) throw new TimeoutException("기다리던 일이 일어나지 않았다: " + what);
                Thread.Sleep(1);
            }
        }

        /// <summary>그만큼 (밀리초) 돌린다.</summary>
        public void RunFor(int milliseconds)
        {
            long until = Stopwatch.GetTimestamp() + milliseconds * Stopwatch.Frequency / 1000;
            while (Stopwatch.GetTimestamp() < until)
            {
                Step();
                Thread.Sleep(1);
            }
        }

        public void Dispose()
        {
            foreach (TransportChannel channel in All)
            {
                channel.Close();
            }
        }

        /// <summary>길이가 length 이고 내용이 tag 로 정해지는 바이트.</summary>
        public static byte[] Bytes(int length, int tag)
        {
            var bytes = new byte[length];
            for (int i = 0; i < length; i++)
            {
                bytes[i] = (byte)((tag * 31) + (i * 7) + (i >> 8));
            }

            return bytes;
        }

        internal readonly struct Heard
        {
            public Heard(NetEvent e, byte[] bytes)
            {
                Event = e;
                Bytes = bytes;
            }

            public NetEvent Event { get; }
            public byte[] Bytes { get; }
            public NetEventKind Kind => Event.Kind;
            public int Peer => Event.Peer;
        }
    }
}
