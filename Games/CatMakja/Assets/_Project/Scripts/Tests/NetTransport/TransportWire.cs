using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using CatGames.CatMakja.Tests.Net;
using CatGames.Net;
using CatGames.Net.TestSupport;
using CatGames.Net.Transport;

namespace CatGames.CatMakja.Tests.NetTransport
{
    /// <summary>
    /// 진짜 전송 위의 선: 기기마다 Unity Transport 드라이버 하나를 이 컴퓨터 안 (127.0.0.1) 에서 잇는다. 판의 시계는 실제 시간이다.
    /// 배율을 주면 판의 한 초가 실제로는 그만큼 짧다 (60 Hz 기기가 실제로는 더 자주 돈다): 전송의 흉내 지연 (실제 밀리초) 은 판에서 그 배로 보인다.
    /// 시험 프로세스가 통째로 멎은 시간은 판의 시계에 넣지 않는다 (다른 일로 바쁜 컴퓨터에서 시험이 흔들리지 않게).
    /// 손님과 방장 사이의 사정은 모든 기기가 같은 흉내를 쓴다: 드라이버 하나가 상대마다 다른 흉내를 내지 못한다.
    /// </summary>
    internal sealed class TransportWire : IBedWire, IDisposable
    {
        public const uint Protocol = 0xCA7u;

        private const double MaxStepSeconds = 0.05;
        private const double SleepAboveSeconds = 0.002;
        private const int SpinIterations = 20;
        private const int OpenTimeoutMs = 5000;

        private readonly List<TransportChannel> _channels = new List<TransportChannel>();
        private readonly Stopwatch _watch = Stopwatch.StartNew();
        private readonly TransportLinkSim _sim;
        private readonly double _scale;
        private readonly int _disconnectTimeoutMs;
        private long _lastTicks;
        private bool _hasStarted;

        public TransportWire(TransportLinkSim sim, double timeScale, int disconnectTimeoutMs)
        {
            if (timeScale <= 0.0) throw new ArgumentOutOfRangeException(nameof(timeScale));
            _sim = sim;
            _scale = timeScale;
            _disconnectTimeoutMs = disconnectTimeoutMs;
        }

        public double Now { get; private set; }

        /// <summary>시험 프로세스가 멎어 판의 시계에서 뺀 횟수와 시간 (실제 초).</summary>
        public int Stalls { get; private set; }
        public double StalledSeconds { get; private set; }

        /// <summary>지금까지 흐른 실제 시간 (초).</summary>
        public double RealSeconds => _watch.Elapsed.TotalSeconds;
        public IReadOnlyList<TransportChannel> Channels => _channels;

        public INetChannel Open(int device, FakeLinkProfile link)
        {
            if (device != _channels.Count) throw new BedException("기기는 번호 차례대로 연다");
            var settings = new TransportSettings
            {
                Protocol = Protocol,
                MaxPeers = BedOptions.MaxDevices,
                DisconnectTimeoutMs = _disconnectTimeoutMs,
                Sim = _sim,
            };
            if (_sim.IsOn && _sim.Seed != 0)
            {
                TransportLinkSim sim = _sim;
                sim.Seed = _sim.Seed + (uint)device;
                settings.Sim = sim;
            }

            if (device == 0)
            {
                TransportChannel host = TransportChannel.HostLoopback(settings);
                _channels.Add(host);
                if (host.State != NetChannelState.Open) throw new BedException("방을 열지 못했다: " + host.OpenFailure);
                return host;
            }

            settings.Port = _channels[0].Port;
            TransportChannel guest = TransportChannel.JoinLoopback(settings);
            _channels.Add(guest);
            long deadline = _watch.ElapsedMilliseconds + OpenTimeoutMs;
            while (guest.State == NetChannelState.Connecting)
            {
                if (_watch.ElapsedMilliseconds > deadline) throw new BedException("기기 " + device + " 가 방에 들어가지 못했다 (시간 초과)");

                // 방장의 줄에 쌓이는 들어옴은 방장의 링크가 첫 Pump 에 읽는다
                _channels[0].Pump();
                guest.Pump();
                Thread.Sleep(1);
            }

            if (guest.State != NetChannelState.Open || guest.LocalId != device)
            {
                throw new BedException("기기 " + device + " 가 방에 들어가지 못했다: " + guest.OpenFailure + " (번호 " + guest.LocalId + ")");
            }

            return guest;
        }

        public void AdvanceTo(double time)
        {
            while (true)
            {
                Sample();
                double left = (time - Now) / _scale;
                if (left <= 0.0) return;
                if (left > SleepAboveSeconds) Thread.Sleep(1);
                else Thread.SpinWait(SpinIterations);
            }
        }

        public void Kill(int device, bool notify)
        {
            // 알리지 않고 죽은 기기는 판이 더 돌리지 않는다: 드라이버가 답하지 않으니 남은 쪽의 전송이 침묵으로 끊는다
            if (notify) _channels[device].Close();
        }

        /// <summary>모든 채널의 통계를 더한 것 (닫힌 채널은 닫을 때의 값).</summary>
        public TransportStats ReadStats()
        {
            var sum = default(TransportStats);
            foreach (TransportChannel channel in _channels)
            {
                TransportStats s = channel.ReadStats();
                sum.PacketsSent += s.PacketsSent;
                sum.BytesSent += s.BytesSent;
                sum.PacketsReceived += s.PacketsReceived;
                sum.BytesReceived += s.BytesReceived;
                sum.MessagesSent += s.MessagesSent;
                sum.PayloadSent += s.PayloadSent;
                sum.Busy += s.Busy;
                sum.Oversized += s.Oversized;
                sum.EarlyDropped += s.EarlyDropped;
                sum.Stray += s.Stray;
                sum.Refused += s.Refused;
                sum.GreetTimeouts += s.GreetTimeouts;
            }

            return sum;
        }

        public void Dispose()
        {
            for (int i = _channels.Count - 1; i >= 0; i--)
            {
                _channels[i].Close();
            }
        }

        private void Sample()
        {
            long ticks = _watch.ElapsedTicks;

            // 판의 시계는 처음 움직일 때 선다: 그 전 (채널을 열고 기기를 만든 시간) 은 흐른 것이 아니다
            double step = _hasStarted ? (ticks - _lastTicks) / (double)Stopwatch.Frequency : 0.0;
            _hasStarted = true;
            _lastTicks = ticks;
            if (step > MaxStepSeconds)
            {
                Stalls++;
                StalledSeconds += step - MaxStepSeconds;
                step = MaxStepSeconds;
            }

            Now += step * _scale;
        }
    }
}
