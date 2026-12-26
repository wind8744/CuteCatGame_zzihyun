using System.Collections.Generic;
using NUnit.Framework;
using CatGames.CatMakja.Net;
using CatGames.Net;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 이모트의 줄 (M2 §3.7): 링크 층의 잃어도 되는 말. 방장이 넘기고 보낸 이를 정한다, 간격은 보내는 쪽과 받는 쪽이 따로 지킨다,
    /// 망가진 것과 모르는 값은 조용히 버린다, 턴의 경계와 경기의 끝을 넘어 오가고 판 (확정 해시) 에 닿지 않는다.
    /// </summary>
    public sealed class EmoteTests
    {
        private const double Frame = 1.0 / 60.0;
        private const int Host = 0;
        private const int Meow = 0;
        private const int Sad = 3;

        // 기기 셋: 방장, 손님 둘. 프레임마다 손님 → 방장 → 손님의 차례로 돌려 같은 프레임에 두 홉을 건넌다.
        private sealed class Trio
        {
            private readonly FakeNet _net;

            public Trio(uint seed, LinkTuning tuning = null)
            {
                _net = new FakeNet(seed);
                for (int i = 0; i < Links.Length; i++)
                {
                    Links[i] = new NetLink(_net.AddPeer(), tuning);
                    Heard[i] = new List<int[]>();
                    List<int[]> heard = Heard[i];
                    Links[i].Emotes.Heard += (from, emote) => heard.Add(new[] { from, emote });
                }

                Step();
            }

            public NetLink[] Links { get; } = new NetLink[3];
            public List<int[]>[] Heard { get; } = new List<int[]>[3];
            public FakeNet Net => _net;
            public double Now => _net.Now;

            public void Step()
            {
                _net.AdvanceTo(_net.Now + Frame);
                foreach (int i in new[] { 1, 2, 0, 1, 2 })
                {
                    Links[i].Pump(_net.Now);
                    Links[i].Flush();
                }
            }

            public void Run(double seconds)
            {
                double until = _net.Now + seconds;
                while (_net.Now < until) Step();
            }
        }

        private static byte[] Raw(int sender, int emote, double sentAt, params byte[] extra)
        {
            var bytes = new byte[64];
            var w = new NetWriter(bytes);
            w.Byte(Wire.Head(Wire.LinkLayer, Wire.LinkEmote));
            new PeerClock().WriteHeader(ref w, sentAt);
            w.Byte(sender);
            w.Byte(emote);
            w.Bytes(extra);
            return w.AsSpan().ToArray();
        }

        [Test]
        public void GuestsEmote_ReachesTheHostAndTheOtherGuest_ButNotItself()
        {
            var trio = new Trio(11);

            Assert.IsTrue(trio.Links[1].Emotes.Send(Sad));
            trio.Run(0.1);

            CollectionAssert.AreEqual(new[] { 1, Sad }, trio.Heard[Host][0], "방장이 듣는다");
            CollectionAssert.AreEqual(new[] { 1, Sad }, trio.Heard[2][0], "방장이 다른 손님에게 넘긴다");
            Assert.AreEqual(1, trio.Heard[Host].Count);
            Assert.AreEqual(1, trio.Heard[2].Count);
            Assert.AreEqual(0, trio.Heard[1].Count, "보낸 쪽에는 돌아오지 않는다");
            Assert.AreEqual(1, trio.Links[Host].Stats.EmotesRelayed);
        }

        [Test]
        public void DeviceOutsideTheRoom_IsNeitherHeardNorSentTo()
        {
            // 방에 받지 않은 채 이어져 있는 기기 (S7c): 그 기기의 이모트는 방장이 듣지도 넘기지도 않고, 방 사람의 이모트는 그 기기에 가지 않는다
            var trio = new Trio(19);
            trio.Links[Host].Room = new BedRoom { Outsiders = 1 << 2 };

            Assert.IsTrue(trio.Links[2].Emotes.Send(Sad));
            trio.Run(0.1);
            Assert.AreEqual(0, trio.Heard[Host].Count, "방 밖의 기기의 이모트는 듣지 않는다");
            Assert.AreEqual(0, trio.Heard[1].Count, "넘기지도 않는다");
            Assert.AreEqual(1, trio.Links[Host].Stats.Stray);

            Assert.IsTrue(trio.Links[1].Emotes.Send(Meow));
            Assert.IsTrue(trio.Links[Host].Emotes.Send(Meow));
            trio.Run(0.1);
            CollectionAssert.AreEqual(new[] { 1, Meow }, trio.Heard[Host][0]);
            CollectionAssert.AreEqual(new[] { Host, Meow }, trio.Heard[1][0]);
            Assert.AreEqual(0, trio.Heard[2].Count, "방 사람의 이모트를 방 밖의 기기에 보내지 않는다");
        }

        [Test]
        public void HostsEmote_ReachesEveryGuest()
        {
            var trio = new Trio(12);

            Assert.IsTrue(trio.Links[Host].Emotes.Send(Meow));
            trio.Run(0.1);

            CollectionAssert.AreEqual(new[] { Host, Meow }, trio.Heard[1][0]);
            CollectionAssert.AreEqual(new[] { Host, Meow }, trio.Heard[2][0]);
            Assert.AreEqual(0, trio.Heard[Host].Count);
        }

        [Test]
        public void SendingTooSoon_IsRefused_AndGoesAgainAfterTheGap()
        {
            var trio = new Trio(13);
            double gap = new LinkTuning().EmoteGapSeconds;

            Assert.IsTrue(trio.Links[1].Emotes.Send(Meow));
            trio.Run(gap - 0.1);
            Assert.IsFalse(trio.Links[1].Emotes.IsReady);
            Assert.IsFalse(trio.Links[1].Emotes.Send(Sad), "1 초에 하나다");
            trio.Run(0.2);
            Assert.IsTrue(trio.Links[1].Emotes.IsReady);
            Assert.IsTrue(trio.Links[1].Emotes.Send(Sad));
            trio.Run(0.1);

            Assert.AreEqual(2, trio.Heard[Host].Count);
            Assert.AreEqual(2, trio.Heard[2].Count);
            Assert.AreEqual(2, trio.Links[1].Stats.EmotesSent);
        }

        [Test]
        public void UnknownValue_IsNotSent()
        {
            var trio = new Trio(14);

            Assert.IsFalse(trio.Links[1].Emotes.Send(EmoteLine.Count));
            Assert.IsFalse(trio.Links[1].Emotes.Send(-1));
            Assert.IsTrue(trio.Links[1].Emotes.Send(EmoteLine.Count - 1), "거절된 것은 간격을 쓰지 않는다");
        }

        [Test]
        public void Flood_FromADeviceThatIgnoresTheGap_IsCutByTheHost_AndNotRelayed()
        {
            // 간격을 지키지 않는 손님: 보내는 쪽의 간격을 없앤 링크로 프레임마다 보낸다 (받는 쪽의 간격은 그대로다)
            const double Seconds = 3.0;
            var open = new LinkTuning { EmoteGapSeconds = 0.0 };
            var flood = new Trio(16, open);
            double until = flood.Now + Seconds;
            int sent = 0;
            while (flood.Now < until)
            {
                if (flood.Links[1].Emotes.Send(Meow)) sent++;
                flood.Step();
            }

            Assert.Greater(sent, 100, "프레임마다 보냈어야 시험이 된다");
            double accept = new LinkTuning().EmoteAcceptSeconds;
            int most = (int)(Seconds / accept) + 1;
            Assert.LessOrEqual(flood.Heard[Host].Count, most, "방장이 받는 쪽에서 간격을 지킨다");
            Assert.GreaterOrEqual(flood.Heard[Host].Count, 2);
            Assert.AreEqual(flood.Heard[Host].Count, flood.Heard[2].Count, "버린 것은 넘기지도 않는다");
            Assert.AreEqual(flood.Heard[Host].Count, flood.Links[Host].Stats.EmotesRelayed);
            Assert.Greater(flood.Links[Host].Stats.EmotesDropped, 100);
            Assert.AreEqual(0, flood.Links[Host].Stats.Broken);
        }

        [Test]
        public void Flood_FromTheHost_IsCutByTheGuest()
        {
            var open = new LinkTuning { EmoteGapSeconds = 0.0 };
            var trio = new Trio(17, open);
            const double Seconds = 3.0;
            double until = trio.Now + Seconds;
            while (trio.Now < until)
            {
                trio.Links[Host].Emotes.Send(Sad);
                trio.Step();
            }

            int most = (int)(Seconds / open.EmoteAcceptSeconds) + 1;
            Assert.LessOrEqual(trio.Heard[1].Count, most, "손님도 받는 쪽에서 간격을 지킨다 (방장을 믿지 않는다)");
            Assert.GreaterOrEqual(trio.Heard[1].Count, 2);
        }

        [Test]
        public void SenderWrittenByAGuest_IsIgnored_TheHostNamesTheSender()
        {
            // 방장의 링크: 손님 1 이 "손님 2 가 보냈다" 고 적어 보낸다
            var channel = new StubChannel(Host, Host);
            var host = new NetLink(channel);
            var heard = new List<int[]>();
            host.Emotes.Heard += (from, emote) => heard.Add(new[] { from, emote });
            channel.Arrive(NetEventKind.PeerJoined, 1);
            channel.Arrive(NetEventKind.PeerJoined, 2);
            host.Pump(1.0);
            channel.Outgoing.Clear();

            channel.Arrive(1, NetDelivery.Unreliable, Raw(2, Sad, 1.0));
            host.Pump(1.1);
            host.Flush();

            Assert.AreEqual(1, heard.Count);
            CollectionAssert.AreEqual(new[] { 1, Sad }, heard[0], "보낸 이는 전송이 아는 번호다");
            StubChannel.Sent relayed = channel.Outgoing.Find(s => s.Bytes[0] == Wire.Head(Wire.LinkLayer, Wire.LinkEmote));
            Assert.AreEqual(2, relayed.To, "보낸 손님이 아닌 손님에게만 넘긴다");
            Assert.AreEqual(NetDelivery.Unreliable, relayed.Delivery);
            Assert.AreEqual(1, relayed.Bytes[1 + PeerClock.HeaderBytes], "넘기는 메시지에도 방장이 정한 번호를 적는다");
            Assert.AreEqual(Sad, relayed.Bytes[2 + PeerClock.HeaderBytes]);
            Assert.AreEqual(1, channel.Outgoing.FindAll(s => s.Bytes[0] == Wire.Head(Wire.LinkLayer, Wire.LinkEmote)).Count);
        }

        [Test]
        public void BrokenAndUnknown_AreDroppedSilently()
        {
            var channel = new StubChannel(1, Host);
            var guest = new NetLink(channel);
            var heard = new List<int[]>();
            guest.Emotes.Heard += (from, emote) => heard.Add(new[] { from, emote });
            double now = 1.0;

            void Arrive(NetDelivery delivery, byte[] bytes)
            {
                // 받는 쪽의 간격에 걸리지 않게 넉넉히 띄운다
                now += 2.0;
                channel.Arrive(Host, delivery, bytes);
                guest.Pump(now);
            }

            // 모르는 값 둘, 내가 보냈다는 것, 범위 밖의 보낸 이
            Arrive(NetDelivery.Unreliable, Raw(Host, EmoteLine.Count, now));
            Arrive(NetDelivery.Unreliable, Raw(Host, 255, now));
            Arrive(NetDelivery.Unreliable, Raw(1, Meow, now));
            Arrive(NetDelivery.Unreliable, Raw(NetLimits.MaxPeers, Meow, now));
            Assert.AreEqual(4, guest.Stats.EmotesDropped);
            Assert.AreEqual(0, guest.Stats.Broken);

            // 몸이 모자란 것, 남는 것, 신뢰 길로 온 것 (시각 머리가 없는 모양)
            byte[] whole = Raw(Host, Meow, now);
            byte[] cut = new byte[whole.Length - 1];
            System.Array.Copy(whole, cut, cut.Length);
            Arrive(NetDelivery.Unreliable, cut);
            Arrive(NetDelivery.Unreliable, Raw(Host, Meow, now, 9));
            Arrive(NetDelivery.Reliable, new[] { (byte)Wire.Head(Wire.LinkLayer, Wire.LinkEmote), (byte)Host, (byte)Meow });
            Assert.AreEqual(3, guest.Stats.Broken);
            Assert.AreEqual(0, heard.Count, "아무것도 알리지 않는다");

            // 그 뒤의 멀쩡한 것은 듣는다. 방장이 넘긴 다른 손님의 것도.
            Arrive(NetDelivery.Unreliable, whole);
            Arrive(NetDelivery.Unreliable, Raw(2, Sad, now));
            Assert.AreEqual(2, heard.Count);
            CollectionAssert.AreEqual(new[] { Host, Meow }, heard[0]);
            CollectionAssert.AreEqual(new[] { 2, Sad }, heard[1]);
            Assert.AreEqual(2, guest.Stats.EmotesHeard);
        }

        [Test]
        public void GuestHearsOnlyTheHost()
        {
            var channel = new StubChannel(1, Host);
            var guest = new NetLink(channel);
            int heard = 0;
            guest.Emotes.Heard += (from, emote) => heard++;

            channel.Arrive(2, NetDelivery.Unreliable, Raw(2, Meow, 1.0));
            guest.Pump(1.0);

            Assert.AreEqual(0, heard, "별 모양: 다른 손님이 곧바로 보낸 것은 듣지 않는다");
            Assert.AreEqual(1, guest.Stats.Stray);
        }

        [Test]
        public void DelayedEmote_StillArrives_AndALostOneIsNotSentAgain()
        {
            var trio = new Trio(18);
            trio.Net.SetProfile(1, new FakeLinkProfile { Delay = 0.3 });
            trio.Net.SetProfile(2, new FakeLinkProfile { Delay = 0.2 });

            Assert.IsTrue(trio.Links[1].Emotes.Send(Meow));
            trio.Run(0.25);
            Assert.AreEqual(0, trio.Heard[Host].Count, "아직 길 위에 있다");
            trio.Run(0.1);
            Assert.AreEqual(1, trio.Heard[Host].Count);
            Assert.AreEqual(0, trio.Heard[2].Count);
            trio.Run(0.25);
            Assert.AreEqual(1, trio.Heard[2].Count, "두 홉의 지연 뒤에 닿는다");

            // 길이 끊긴 동안 보낸 것은 사라지고, 길이 풀려도 다시 가지 않는다
            trio.Run(1.0);
            trio.Net.BlockBoth(1, trio.Now + 1.0);
            Assert.IsTrue(trio.Links[1].Emotes.Send(Sad), "보내는 쪽은 잃을지 모른다");
            trio.Run(3.0);
            Assert.AreEqual(1, trio.Heard[Host].Count, "잃은 것은 잃은 것이다");
            Assert.AreEqual(1, trio.Heard[2].Count);

            Assert.IsTrue(trio.Links[1].Emotes.Send(Sad));
            trio.Run(1.0);
            Assert.AreEqual(2, trio.Heard[2].Count, "그 뒤의 것은 다시 간다");
        }

        // 세 턴을 잇는 판에 이모트를 끼운다: 턴이 도는 중, 턴 사이 (다음 턴을 열기 전과 장벽), 모든 턴이 끝난 뒤
        private static NetBed Chain(bool withEmotes, List<int[]>[] heard, out double endedAt)
        {
            BedOptions o = Beds.Toy(570, 3);
            o.Turns = 3;
            o.MaxSeconds = 240.0;
            o.Factory = _ => new ToySimFactory { Goal = 200, LimitTicks = 300 };
            for (int i = 0; i < BedOptions.MaxDevices; i++) o.OpenGaps[i] = i == 0 ? 2.0 : 0.25;
            var bed = new NetBed(o);
            for (int i = 0; i < bed.Devices.Length; i++)
            {
                List<int[]> mine = heard[i];
                bed.Devices[i].Link.Emotes.Heard += (from, emote) => mine.Add(new[] { from, emote });
            }

            int sent = 0;
            double next = 0.5;
            bed.Updated = (b, d) =>
            {
                if (!withEmotes || b.Now < next) return;
                next = b.Now + 1.3;
                int from = sent % b.Devices.Length;
                if (b.Devices[from].Link.Emotes.Send(sent % EmoteLine.Count)) sent++;
            };
            bed.Run();
            endedAt = bed.Now;
            return bed;
        }

        [Test]
        public void Emotes_CrossTurnBoundaries_AndDoNotTouchTheMatch()
        {
            var none = new[] { new List<int[]>(), new List<int[]>(), new List<int[]>() };
            var heard = new[] { new List<int[]>(), new List<int[]>(), new List<int[]>() };
            NetBed plain = Chain(false, none, out _);
            NetBed chatty = Chain(true, heard, out double endedAt);
            plain.Verify();
            chatty.Verify();

            // 판은 같다: 턴마다 끝난 까닭, 기록, 확정 프레임마다의 해시
            for (int d = 0; d < plain.Devices.Length; d++)
            {
                Assert.AreEqual(plain.Devices[d].Turns.Count, chatty.Devices[d].Turns.Count);
                for (int t = 0; t < plain.Devices[d].Turns.Count; t++)
                {
                    BedTurn a = plain.Devices[d].Turns[t];
                    BedTurn b = chatty.Devices[d].Turns[t];
                    Assert.AreEqual(SessionOutcome.Finished, b.Session.Outcome, chatty.Dump());
                    Assert.AreEqual(a.Session.Result.Finished, b.Session.Result.Finished, "기기 " + d + " 턴 " + t);
                    Assert.AreEqual(a.Session.Result.Seconds, b.Session.Result.Seconds, "기기 " + d + " 턴 " + t);
                    Assert.AreEqual(a.Session.Result.Progress, b.Session.Result.Progress, "기기 " + d + " 턴 " + t);
                    CollectionAssert.AreEqual(a.Sink.Hashes, b.Sink.Hashes, "기기 " + d + " 턴 " + t + " 의 확정 해시");
                }

                Assert.AreEqual(0, none[d].Count);
                Assert.AreEqual(0, chatty.Devices[d].Link.Stats.Broken, "이모트가 망가진 것으로 세이지 않는다");
            }

            // 보낸 것은 다른 두 기기에 다 닿았다 (완벽한 길이다). 턴이 도는 중의 것도 턴 사이의 것도.
            int sentAll = 0;
            foreach (BedDevice d in chatty.Devices) sentAll += d.Link.Stats.EmotesSent;
            Assert.Greater(sentAll, 6, "세 턴에 걸쳐 여러 번 보냈어야 시험이 된다");
            int heardAll = heard[0].Count + heard[1].Count + heard[2].Count;
            Assert.AreEqual(sentAll * 2, heardAll, chatty.Dump());
            bool betweenTurns = false;
            foreach (BedDevice d in chatty.Devices) betweenTurns |= d.Link.Stats.EmotesHeard > 0 && d.Turns.Count == 3;
            Assert.IsTrue(betweenTurns);

            // 모든 턴이 끝난 뒤에도 링크가 사는 동안 오간다
            int before = heard[0].Count;
            chatty.Updated = null;
            chatty.RunUntil(endedAt + 2.0);
            NetLink guest = chatty.Devices[2].Link;
            guest.Pump(chatty.Devices[2].Clock.Local(chatty.Now));
            Assert.IsTrue(guest.Emotes.Send(Sad));
            guest.Flush();
            chatty.Net.AdvanceTo(chatty.Now + 0.5);
            NetLink host = chatty.Host.Link;
            host.Pump(chatty.Host.Clock.Local(chatty.Net.Now));
            host.Flush();
            Assert.AreEqual(before + 1, heard[0].Count, "경기가 끝난 뒤의 이모트");
            CollectionAssert.AreEqual(new[] { 2, Sad }, heard[0][heard[0].Count - 1]);
        }
    }
}
