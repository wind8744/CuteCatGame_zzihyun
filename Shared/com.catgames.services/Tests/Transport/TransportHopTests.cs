using System;
using System.Diagnostics;
using System.Text;
using System.Threading;
using NUnit.Framework;

namespace CatGames.Net.Transport.Tests
{
    /// <summary>
    /// 홉마다 한 프레임이 늘지 않는다 (계약 2): 세 기기가 실제 60 Hz 로 돈다 (손님 1 → 방장 → 손님 2, 프레임의 때가 5.5 ms 씩 어긋나 있다).
    /// 프레임마다 Pump → Poll → Send → Flush 이면, 손님 1 이 보낸 것은 방장의 바로 다음 프레임에 닿고 방장이 그 프레임에 넘긴 것은 손님 2 의
    /// 바로 다음 프레임에 닿는다. 돌아오는 길도 같다: 네 홉의 왕복이 프레임의 때가 정하는 두 프레임이다. 잰 값은 net-transport-hop-*.txt 에 남긴다.
    /// </summary>
    public sealed class TransportHopTests
    {
        private const double FrameMs = 1000.0 / 60.0;
        private const double PhaseMs = 5.5;
        private const int Frames = 90;
        private const int FirstPing = 10;
        private const int LastPing = 80;
        private const int Hops = 4;
        private const double OnTimeShare = 0.95;
        private const double SleepAboveMs = 2.0;
        private const byte Ping = 1;
        private const byte Pong = 2;

        private readonly byte[] _buffer = new byte[TransportChannel.PayloadSize];
        private readonly byte[] _message = new byte[2];
        private TransportRoom _room;

        [TearDown]
        public void TearDown()
        {
            _room?.Dispose();
            _room = null;
            Assert.AreEqual(0, TransportChannel.LiveCount, "닫지 않은 채널이 남았다");
        }

        [Test]
        public void RelayThroughTheHost_AtSixtyHertz_AddsNoFramePerHop([Values(NetDelivery.Unreliable, NetDelivery.Reliable)] NetDelivery delivery)
        {
            _room = new TransportRoom();
            TransportChannel first = _room.Join();
            TransportChannel second = _room.Join();
            _room.Run(() => _room.Host.PeerCount == 2, "방장이 두 손님을 안다");
            _room.RunFor(50);
            _room.Step();

            // 차례: 손님 1 (0 ms) → 방장 (5.5 ms) → 손님 2 (11 ms). 핑 n 이 닿은 프레임의 번호를 홉마다 적는다.
            var atHost = new int[Frames];
            var atSecond = new int[Frames];
            var backAtHost = new int[Frames];
            var backAtFirst = new int[Frames];
            var backMs = new double[Frames];
            var sentMs = new double[Frames];
            for (int i = 0; i < Frames; i++)
            {
                atHost[i] = atSecond[i] = backAtHost[i] = backAtFirst[i] = -1;
            }

            long start = Stopwatch.GetTimestamp();
            for (int frame = 0; frame < Frames; frame++)
            {
                // 손님 1: 돌아온 퐁을 적고 핑을 보낸다
                WaitUntil(start, frame * FrameMs);
                first.Pump();
                while (first.Poll(_buffer, out NetEvent e))
                {
                    if (e.Kind != NetEventKind.Data || _buffer[0] != Pong) continue;
                    backAtFirst[_buffer[1]] = frame;
                    backMs[_buffer[1]] = Elapsed(start);
                }

                if (frame >= FirstPing && frame < LastPing)
                {
                    sentMs[frame] = Elapsed(start);
                    Say(first, 0, delivery, Ping, frame);
                }

                first.Flush();

                // 방장: 받은 프레임에 반대쪽 손님에게 넘긴다
                WaitUntil(start, (frame * FrameMs) + PhaseMs);
                _room.Host.Pump();
                while (_room.Host.Poll(_buffer, out NetEvent e))
                {
                    if (e.Kind != NetEventKind.Data) continue;
                    byte kind = _buffer[0];
                    int id = _buffer[1];
                    if (kind == Ping) atHost[id] = frame;
                    else backAtHost[id] = frame;
                    Say(_room.Host, kind == Ping ? second.LocalId : first.LocalId, delivery, kind, id);
                }

                _room.Host.Flush();

                // 손님 2: 받은 프레임에 답한다
                WaitUntil(start, (frame * FrameMs) + (2.0 * PhaseMs));
                second.Pump();
                while (second.Poll(_buffer, out NetEvent e))
                {
                    if (e.Kind != NetEventKind.Data || _buffer[0] != Ping) continue;
                    atSecond[_buffer[1]] = frame;
                    Say(second, 0, delivery, Pong, _buffer[1]);
                }

                second.Flush();
            }

            // 프레임의 때만으로 정해지는 값: 핑 n 은 방장의 프레임 n, 손님 2 의 프레임 n, 방장의 프레임 n + 1, 손님 1 의 프레임 n + 2 에 닿는다
            int pings = LastPing - FirstPing;
            int onTime = 0;
            int lost = 0;
            int worst = 0;
            double sumMs = 0.0;
            for (int n = FirstPing; n < LastPing; n++)
            {
                if (backAtFirst[n] < 0)
                {
                    lost++;
                    continue;
                }

                if (atHost[n] == n) onTime++;
                if (atSecond[n] == atHost[n]) onTime++;
                if (backAtHost[n] == atSecond[n] + 1) onTime++;
                if (backAtFirst[n] == backAtHost[n] + 1) onTime++;
                worst = Math.Max(worst, backAtFirst[n] - n);
                sumMs += backMs[n] - sentMs[n];
            }

            int arrived = pings - lost;
            var notes = new StringBuilder();
            notes.Append(delivery).Append(": 핑 ").Append(pings).Append(" 개 (60 Hz, 손님 1 → 방장 → 손님 2 → 방장 → 손님 1), 돌아온 것 ").Append(arrived).Append('\n');
            notes.Append("첫 프레임에 닿은 홉 ").Append(onTime).Append(" / ").Append(arrived * Hops).Append(", 왕복이 가장 길었던 것 ").Append(worst).Append(" 프레임 (때가 정하는 값 2)\n");
            notes.Append("왕복 평균 ").Append(arrived == 0 ? "-" : (sumMs / arrived).ToString("F1")).Append(" ms (때가 정하는 값 ").Append((2.0 * FrameMs).ToString("F1")).Append(" ms)\n");
            TransportWindowTests.Note("hop-" + delivery, notes.ToString());

            // 이 컴퓨터 안이라 잃을 까닭이 없지만, 비신뢰 길과 바쁜 컴퓨터를 생각해 조금은 봐준다
            Assert.GreaterOrEqual(arrived, pings * OnTimeShare, notes.ToString());
            Assert.GreaterOrEqual(onTime, arrived * Hops * OnTimeShare, "홉이 프레임을 더 먹는다\n" + notes);
        }

        private void Say(TransportChannel from, int to, NetDelivery delivery, byte kind, int id)
        {
            _message[0] = kind;
            _message[1] = (byte)id;
            Assert.AreEqual(NetSendResult.Sent, from.Send(to, delivery, _message));
        }

        private static double Elapsed(long start)
        {
            return (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
        }

        private static void WaitUntil(long start, double atMs)
        {
            while (true)
            {
                double left = atMs - Elapsed(start);
                if (left <= 0.0) return;
                if (left > SleepAboveMs) Thread.Sleep(1);
                else Thread.SpinWait(20);
            }
        }
    }
}
