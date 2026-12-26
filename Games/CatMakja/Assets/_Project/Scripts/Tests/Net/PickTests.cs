using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.Net;
using CatGames.Net.TestSupport;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 소품 고르기의 줄 (M2 §3.7 의 대진 카드): 링크 층의 되풀이하는 상태. 방장이 모든 사람의 상태를 손님들에게 넘기고 보낸 이를 정한다,
    /// 잃은 것은 되풀이가 채우고, 겹친 것과 늦게 온 옛것은 표를 바꾸지 않는다, 망가진 것과 모르는 값은 조용히 버린다,
    /// 잠근 것은 풀리지 않고 나간 사람은 돌아오지 않는다, 다른 경기의 것은 듣지 않는다. 판 (확정 해시) 에 닿지 않는다.
    /// </summary>
    public sealed class PickTests
    {
        private const double Frame = 1.0 / 60.0;
        private const int Host = 0;
        private const int Round = 7;

        // 기기 셋: 방장, 손님 둘 (사람이 셋·넷으로 늘 때의 규약). 프레임마다 손님 → 방장 → 손님의 차례로 돌려 같은 프레임에 두 홉을 건넌다.
        private sealed class Trio
        {
            // 손님 → 방장 → 손님: 같은 프레임에 두 홉을 건넌다
            private static readonly int[] Order = { 1, 2, 0, 1, 2 };

            private readonly FakeNet _net;

            public Trio(uint seed, bool begins = true)
            {
                _net = new FakeNet(seed);
                for (int i = 0; i < Links.Length; i++)
                {
                    Links[i] = new NetLink(_net.AddPeer());
                    Changes[i] = new List<int>();
                    List<int> changes = Changes[i];
                    Links[i].Picks.Changed += changes.Add;
                }

                Step();
                if (!begins) return;
                foreach (NetLink link in Links) link.Picks.Begin(Round, ItemKind.Yarn);
                Run(0.1);
                foreach (List<int> changes in Changes) changes.Clear();
            }

            public NetLink[] Links { get; } = new NetLink[3];
            public List<int>[] Changes { get; } = new List<int>[3];
            public FakeNet Net => _net;
            public double Now => _net.Now;

            public void Step()
            {
                _net.AdvanceTo(_net.Now + Frame);
                for (int k = 0; k < Order.Length; k++)
                {
                    NetLink link = Links[Order[k]];
                    link.Pump(_net.Now);
                    link.Picks.Update();
                    link.Flush();
                }
            }

            public void Run(double seconds)
            {
                double until = _net.Now + seconds;
                while (_net.Now < until) Step();
            }

            public void AssertEveryoneSees(int about, ItemKind pick, PickState state, string what)
            {
                for (int i = 0; i < Links.Length; i++)
                {
                    Assert.AreEqual(pick, Links[i].Picks.Pick(about), what + ": 기기 " + i + " 가 아는 기기 " + about + " 의 소품");
                    Assert.AreEqual(state, Links[i].Picks.State(about), what + ": 기기 " + i + " 가 아는 기기 " + about + " 의 상태");
                }
            }
        }

        private static byte[] Raw(int round, int about, PickState state, int pick, int version, params byte[] extra)
        {
            var bytes = new byte[64];
            var w = new NetWriter(bytes);
            w.Byte(Wire.Head(Wire.LinkLayer, Wire.LinkPick));
            new PeerClock().WriteHeader(ref w, 1.0);
            w.Byte(round);
            w.Byte(about);
            w.Byte((int)state);
            w.Byte(pick);
            w.Int(version);
            w.Bytes(extra);
            return w.AsSpan().ToArray();
        }

        // 손으로 움직이는 채널 위의 링크 하나: 받을 것을 넣고 표를 본다
        private static NetLink Alone(int me, out StubChannel channel, List<int> changes = null)
        {
            channel = new StubChannel(me, Host);
            var link = new NetLink(channel);
            if (changes != null) link.Picks.Changed += changes.Add;
            for (int peer = 0; peer < 3; peer++)
            {
                if (peer != me) channel.Arrive(NetEventKind.PeerJoined, peer);
            }

            link.Pump(1.0);
            link.Picks.Begin(Round, ItemKind.Yarn);
            link.Flush();
            channel.Outgoing.Clear();
            return link;
        }

        [Test]
        public void Begin_TellsEveryoneMyFirstPick()
        {
            var trio = new Trio(21);

            for (int about = 0; about < 3; about++) trio.AssertEveryoneSees(about, ItemKind.Yarn, PickState.Choosing, "처음");
        }

        [Test]
        public void GuestsPick_ReachesTheHostAndTheOtherGuest_AndTheHostsReachesEveryGuest()
        {
            var trio = new Trio(22);

            Assert.IsTrue(trio.Links[1].Picks.Choose(ItemKind.Box));
            trio.Run(0.1);
            trio.AssertEveryoneSees(1, ItemKind.Box, PickState.Choosing, "손님이 고름");
            CollectionAssert.AreEqual(new[] { 1 }, trio.Changes[Host], "방장이 한 번 듣는다 (되풀이는 바뀜이 아니다)");
            CollectionAssert.AreEqual(new[] { 1 }, trio.Changes[2], "방장이 다른 손님에게 넘긴다");
            Assert.AreEqual(0, trio.Changes[1].Count, "제 것은 돌아오지 않는다");

            Assert.IsTrue(trio.Links[1].Picks.Lock());
            Assert.IsTrue(trio.Links[Host].Picks.Choose(ItemKind.Vacuum));
            Assert.IsTrue(trio.Links[Host].Picks.Lock());
            trio.Run(0.1);
            trio.AssertEveryoneSees(1, ItemKind.Box, PickState.Locked, "손님이 잠금");
            trio.AssertEveryoneSees(Host, ItemKind.Vacuum, PickState.Locked, "방장이 잠금");
            trio.AssertEveryoneSees(2, ItemKind.Yarn, PickState.Choosing, "가만히 있던 손님");
            foreach (NetLink link in trio.Links) Assert.AreEqual(0, link.Stats.Broken + link.Stats.PicksDropped, "멀쩡한 말이 버려졌다");
        }

        [Test]
        public void LostMessages_AreFilledByTheRepeat()
        {
            var trio = new Trio(23);

            // 길이 막힌 동안 고르고 잠근다: 그 순간의 말은 모두 사라진다
            trio.Net.BlockBoth(1, trio.Now + 1.0);
            Assert.IsTrue(trio.Links[1].Picks.Choose(ItemKind.Spring));
            Assert.IsTrue(trio.Links[1].Picks.Lock());
            trio.Run(0.5);
            Assert.AreEqual(PickState.Choosing, trio.Links[Host].Picks.State(1), "아직 막혀 있다");

            trio.Run(1.0);
            trio.AssertEveryoneSees(1, ItemKind.Spring, PickState.Locked, "길이 풀린 뒤");
        }

        [Test]
        public void DuplicatedAndReorderedMessages_EndAtTheSameTable()
        {
            var trio = new Trio(24);
            var rough = new FakeLinkProfile { Delay = 0.04, Jitter = 0.08, Duplicate = 0.5, Reorder = 0.5, ReorderDelay = 0.15, Loss = 0.2, Resend = 0.1 };
            trio.Net.SetProfile(1, rough);
            trio.Net.SetProfile(2, rough);

            // 손님이 빠르게 여러 번 바꾼 뒤 잠근다: 옛 말이 새 말 뒤에 닿는다
            var order = new[] { ItemKind.Box, ItemKind.Spring, ItemKind.Cucumber, ItemKind.Vacuum, ItemKind.Box, ItemKind.Cucumber };
            foreach (ItemKind pick in order)
            {
                Assert.IsTrue(trio.Links[1].Picks.Choose(pick));
                trio.Run(0.05);
            }

            Assert.IsTrue(trio.Links[1].Picks.Lock());
            Assert.IsTrue(trio.Links[2].Picks.Choose(ItemKind.Spring));
            trio.Run(3.0);

            trio.AssertEveryoneSees(1, ItemKind.Cucumber, PickState.Locked, "겹치고 뒤섞인 길");
            trio.AssertEveryoneSees(2, ItemKind.Spring, PickState.Choosing, "겹치고 뒤섞인 길");
            Assert.Greater(trio.Net.Duplicated, 5, "겹친 묶음이 있었어야 시험이 된다");
            foreach (NetLink link in trio.Links) Assert.AreEqual(0, link.Stats.Broken + link.Stats.PicksDropped);
        }

        [Test]
        public void LateOldMessage_DoesNotOverwriteANewerOne_AndARepeatIsNotAChange()
        {
            var changes = new List<int>();
            NetLink guest = Alone(1, out StubChannel channel, changes);

            channel.Arrive(Host, NetDelivery.Unreliable, Raw(Round, Host, PickState.Choosing, (int)ItemKind.Vacuum, 5));
            guest.Pump(1.1);
            Assert.AreEqual(ItemKind.Vacuum, guest.Picks.Pick(Host));

            // 늦게 온 옛 말 (판 번호가 작다) 과 같은 말의 되풀이
            channel.Arrive(Host, NetDelivery.Unreliable, Raw(Round, Host, PickState.Choosing, (int)ItemKind.Box, 3));
            channel.Arrive(Host, NetDelivery.Unreliable, Raw(Round, Host, PickState.Choosing, (int)ItemKind.Vacuum, 5));
            channel.Arrive(Host, NetDelivery.Unreliable, Raw(Round, Host, PickState.Locked, (int)ItemKind.Box, 4));
            guest.Pump(1.2);

            Assert.AreEqual(ItemKind.Vacuum, guest.Picks.Pick(Host), "옛 말이 새 말을 덮었다");
            Assert.AreEqual(PickState.Choosing, guest.Picks.State(Host));
            CollectionAssert.AreEqual(new[] { Host }, changes, "바뀜은 한 번이다");
            Assert.AreEqual(1, guest.Stats.PicksHeard);
            Assert.AreEqual(0, guest.Stats.PicksDropped + guest.Stats.Broken, "늦은 말과 되풀이는 망가진 것이 아니다");
        }

        [Test]
        public void BrokenAndUnknown_AreDroppedSilently_AndTheNextGoodOneIsHeard()
        {
            var changes = new List<int>();
            NetLink guest = Alone(1, out StubChannel channel, changes);
            double now = 1.0;

            void Arrive(NetDelivery delivery, byte[] bytes)
            {
                now += 0.1;
                channel.Arrive(Host, delivery, bytes);
                guest.Pump(now);
            }

            // 모르는 소품 둘, 모르는 상태 둘, 없는 판 번호 둘, 내가 보냈다는 것, 범위 밖의 사람
            Arrive(NetDelivery.Unreliable, Raw(Round, Host, PickState.Locked, 0, 2));
            Arrive(NetDelivery.Unreliable, Raw(Round, Host, PickState.Locked, (int)ItemKind.Vacuum + 1, 2));
            Arrive(NetDelivery.Unreliable, Raw(Round, Host, PickState.None, (int)ItemKind.Box, 2));
            Arrive(NetDelivery.Unreliable, Raw(Round, Host, (PickState)4, (int)ItemKind.Box, 2));
            Arrive(NetDelivery.Unreliable, Raw(Round, Host, PickState.Locked, (int)ItemKind.Box, 0));
            Arrive(NetDelivery.Unreliable, Raw(Round, Host, PickState.Locked, (int)ItemKind.Box, -3));
            Arrive(NetDelivery.Unreliable, Raw(Round, 1, PickState.Locked, (int)ItemKind.Box, 2));
            Arrive(NetDelivery.Unreliable, Raw(Round, NetLimits.MaxPeers, PickState.Locked, (int)ItemKind.Box, 2));
            Assert.AreEqual(8, guest.Stats.PicksDropped);
            Assert.AreEqual(0, guest.Stats.Broken);

            // 몸이 모자란 것, 남는 것, 신뢰 길로 온 것 (시각 머리가 없는 모양)
            byte[] whole = Raw(Round, Host, PickState.Locked, (int)ItemKind.Box, 2);
            byte[] cut = new byte[whole.Length - 1];
            System.Array.Copy(whole, cut, cut.Length);
            Arrive(NetDelivery.Unreliable, cut);
            Arrive(NetDelivery.Unreliable, Raw(Round, Host, PickState.Locked, (int)ItemKind.Box, 2, 9));
            Arrive(NetDelivery.Reliable, new[] { (byte)Wire.Head(Wire.LinkLayer, Wire.LinkPick), (byte)Round, (byte)Host, (byte)PickState.Locked, (byte)ItemKind.Box, (byte)2 });
            Assert.AreEqual(3, guest.Stats.Broken);
            Assert.AreEqual(0, changes.Count, "아무것도 알리지 않는다");
            Assert.AreEqual(PickState.None, guest.Picks.State(Host), "표가 바뀌었다");
            Assert.AreEqual(ItemKind.Yarn, guest.Picks.Pick(1), "내 것이 바뀌었다");
            Assert.AreEqual(PickState.Choosing, guest.Picks.State(1));

            // 그 뒤의 멀쩡한 것은 듣는다. 방장이 넘긴 다른 손님의 것도.
            Arrive(NetDelivery.Unreliable, whole);
            Arrive(NetDelivery.Unreliable, Raw(Round, 2, PickState.Choosing, (int)ItemKind.Spring, 1));
            CollectionAssert.AreEqual(new[] { Host, 2 }, changes);
            Assert.AreEqual(ItemKind.Box, guest.Picks.Pick(Host));
            Assert.AreEqual(PickState.Locked, guest.Picks.State(Host));
            Assert.AreEqual(ItemKind.Spring, guest.Picks.Pick(2));
        }

        [Test]
        public void SenderWrittenByAGuest_IsIgnored_TheHostNamesTheSender_AndPassesItOn()
        {
            NetLink host = Alone(Host, out StubChannel channel);

            // 손님 1 이 "손님 2 가 잠갔다" 고 적어 보낸다
            channel.Arrive(1, NetDelivery.Unreliable, Raw(Round, 2, PickState.Locked, (int)ItemKind.Cucumber, 2));
            host.Pump(1.1);
            host.Flush();

            Assert.AreEqual(PickState.Locked, host.Picks.State(1), "보낸 이는 전송이 아는 번호다");
            Assert.AreEqual(ItemKind.Cucumber, host.Picks.Pick(1));
            Assert.AreEqual(PickState.None, host.Picks.State(2), "남의 자리를 대신 잠갔다");
            List<StubChannel.Sent> sent = channel.Outgoing.FindAll(s => s.Bytes[0] == Wire.Head(Wire.LinkLayer, Wire.LinkPick));
            Assert.AreEqual(1, sent.Count, "바뀐 것을 그 손님이 아닌 손님에게 바로 넘긴다");
            Assert.AreEqual(2, sent[0].To);
            Assert.AreEqual(NetDelivery.Unreliable, sent[0].Delivery);
            Assert.AreEqual(1, sent[0].Bytes[2 + PeerClock.HeaderBytes], "넘기는 말에도 방장이 정한 번호를 적는다");
        }

        [Test]
        public void GuestHearsOnlyTheHost()
        {
            NetLink guest = Alone(1, out StubChannel channel);

            channel.Arrive(2, NetDelivery.Unreliable, Raw(Round, 2, PickState.Locked, (int)ItemKind.Box, 2));
            guest.Pump(1.1);

            Assert.AreEqual(PickState.None, guest.Picks.State(2), "별 모양: 다른 손님이 곧바로 보낸 것은 듣지 않는다");
            Assert.AreEqual(1, guest.Stats.Stray);
        }

        [Test]
        public void Locked_IsNotUndoneByTheSender_AndGoneDoesNotComeBack()
        {
            var changes = new List<int>();
            NetLink host = Alone(Host, out StubChannel channel, changes);
            double now = 1.0;

            void Arrive(PickState state, ItemKind pick, int version)
            {
                now += 0.1;
                channel.Arrive(1, NetDelivery.Unreliable, Raw(Round, 1, state, (int)pick, version));
                host.Pump(now);
            }

            Arrive(PickState.Locked, ItemKind.Box, 2);
            Assert.AreEqual(PickState.Locked, host.Picks.State(1));

            // 규칙을 지키지 않는 기기: 잠근 뒤에 풀거나 바꾼다
            Arrive(PickState.Choosing, ItemKind.Vacuum, 3);
            Arrive(PickState.Locked, ItemKind.Vacuum, 4);
            Assert.AreEqual(PickState.Locked, host.Picks.State(1));
            Assert.AreEqual(ItemKind.Box, host.Picks.Pick(1), "잠근 것이 바뀌었다");
            Assert.AreEqual(2, host.Stats.PicksDropped);

            // 나가는 것은 잠근 뒤에도 된다. 그 뒤로는 아무것도 듣지 않는다.
            Arrive(PickState.Gone, ItemKind.Vacuum, 5);
            Assert.AreEqual(PickState.Gone, host.Picks.State(1));
            Assert.AreEqual(ItemKind.Box, host.Picks.Pick(1), "나간 사람의 소품은 마지막으로 고른 것이다");
            Arrive(PickState.Choosing, ItemKind.Yarn, 6);
            Arrive(PickState.Locked, ItemKind.Yarn, 7);
            Assert.AreEqual(PickState.Gone, host.Picks.State(1), "나간 사람이 돌아왔다");
            Assert.AreEqual(4, host.Stats.PicksDropped);
            CollectionAssert.AreEqual(new[] { 1, 1 }, changes, "잠금과 나감만 알린다");
        }

        [Test]
        public void GoneHeardWithoutAnyChoosing_IsStillPassedOnToTheOtherGuests()
        {
            // 손님 1 의 "고르는 중" 은 하나도 닿지 않았고 (올라가는 길이 끊겨 있었다) "나갔다" 만 닿았다. 방장이 소품 없는 상태로 넘기면
            // 받는 손님이 규약에 없는 모양이라 버린다: 실려 온 소품을 적어 넘긴다 (S7c).
            var trio = new Trio(41u, false);
            trio.Net.Block(1, Host, trio.Now + 0.5);
            foreach (NetLink link in trio.Links) link.Picks.Begin(Round, ItemKind.Yarn);
            trio.Run(0.3);
            Assert.AreEqual(PickState.None, trio.Links[Host].Picks.State(1), "전제: 방장은 손님 1 의 말을 아직 못 들었다");

            Assert.IsTrue(trio.Links[1].Picks.Leave());
            trio.Run(0.8);

            Assert.AreEqual(PickState.Gone, trio.Links[Host].Picks.State(1));
            Assert.AreEqual(ItemKind.Yarn, trio.Links[Host].Picks.Pick(1));
            Assert.AreEqual(PickState.Gone, trio.Links[2].Picks.State(1), "다른 손님도 나간 것을 안다");
            Assert.AreEqual(0, trio.Links[2].Stats.PicksDropped);
        }

        [Test]
        public void DeviceOutsideTheRoom_IsNeitherHeardNorSentTo()
        {
            // 방장의 채널에는 방에 받지 않은 기기도 잠깐 이어져 있다 (인사 전, 거절한 뒤, 나간 손님의 번호를 물려받은 기기):
            // 그 기기의 고르기는 듣지도 넘기지도 않고, 방 사람들의 고르기를 그 기기에 보내지도 않는다 (S7c)
            var trio = new Trio(43u, false);
            trio.Links[Host].Room = new BedRoom { Outsiders = 1 << 2 };
            foreach (NetLink link in trio.Links) link.Picks.Begin(Round, ItemKind.Yarn);
            trio.Run(0.3);
            Assert.IsTrue(trio.Links[1].Picks.Choose(ItemKind.Box));
            Assert.IsTrue(trio.Links[2].Picks.Choose(ItemKind.Vacuum));
            trio.Run(0.5);

            Assert.AreEqual(ItemKind.Box, trio.Links[Host].Picks.Pick(1));
            Assert.AreEqual(PickState.None, trio.Links[Host].Picks.State(2), "방 밖의 기기의 말은 듣지 않는다");
            Assert.AreEqual(PickState.None, trio.Links[1].Picks.State(2), "넘기지도 않는다");
            Assert.AreEqual(PickState.None, trio.Links[2].Picks.State(1), "방 사람의 고르기를 방 밖의 기기에 보내지 않는다");
            Assert.AreEqual(PickState.None, trio.Links[2].Picks.State(Host));
            Assert.Greater(trio.Links[Host].Stats.Stray, 0);
        }

        [Test]
        public void MyOwnRules_ChooseThenLock_AndNothingAfter()
        {
            var trio = new Trio(25, begins: false);
            PickLine mine = trio.Links[1].Picks;
            Assert.IsFalse(mine.Choose(ItemKind.Box), "열기 전에는 고를 수 없다");
            Assert.IsFalse(mine.Lock());
            Assert.IsFalse(mine.IsOpen);

            foreach (NetLink link in trio.Links) link.Picks.Begin(Round, ItemKind.Cucumber);
            Assert.IsTrue(mine.IsOpen);
            Assert.AreEqual(ItemKind.Cucumber, mine.Pick(1), "처음 것은 방이 정해 준 소품이다");
            Assert.IsFalse(mine.Choose(ItemKind.None), "없는 소품");
            Assert.IsFalse(mine.Choose((ItemKind)6));
            Assert.IsTrue(mine.Choose(ItemKind.Cucumber), "같은 것을 다시 골라도 된다");
            Assert.IsTrue(mine.Choose(ItemKind.Box));
            Assert.IsTrue(mine.Lock());
            Assert.IsFalse(mine.Lock(), "두 번 잠글 수 없다");
            Assert.IsFalse(mine.Choose(ItemKind.Yarn), "잠근 뒤에는 바꿀 수 없다");
            Assert.AreEqual(ItemKind.Box, mine.Pick(1));
            trio.Run(0.1);
            trio.AssertEveryoneSees(1, ItemKind.Box, PickState.Locked, "잠근 뒤");

            Assert.IsTrue(mine.Leave(), "잠근 뒤에도 나갈 수 있다");
            Assert.IsFalse(mine.Leave());
            Assert.IsFalse(mine.Choose(ItemKind.Yarn));
            trio.Run(0.1);
            trio.AssertEveryoneSees(1, ItemKind.Box, PickState.Gone, "나간 뒤");

            mine.End();
            Assert.IsFalse(mine.IsOpen);
            Assert.AreEqual(ItemKind.Box, mine.Pick(1), "닫은 뒤에도 표는 읽을 수 있다");
        }

        [Test]
        public void AnotherMatchesMessages_AndMessagesAfterTheEnd_AreNotHeard()
        {
            var trio = new Trio(26, begins: false);
            trio.Links[Host].Picks.Begin(Round, ItemKind.Yarn);
            trio.Links[1].Picks.Begin(Round + 1, ItemKind.Box);
            trio.Links[2].Picks.Begin(Round, ItemKind.Spring);
            trio.Run(0.5);

            Assert.AreEqual(PickState.None, trio.Links[Host].Picks.State(1), "다른 경기의 말을 들었다");
            Assert.AreEqual(PickState.None, trio.Links[1].Picks.State(Host));
            Assert.AreEqual(PickState.Choosing, trio.Links[Host].Picks.State(2), "같은 경기의 말은 듣는다");
            Assert.Greater(trio.Links[Host].Stats.PicksLate, 0);
            Assert.Greater(trio.Links[1].Stats.PicksLate, 0);
            Assert.AreEqual(0, trio.Links[Host].Stats.PicksDropped + trio.Links[1].Stats.PicksDropped, "다른 경기의 말은 망가진 것이 아니다");

            // 방장이 닫은 뒤: 손님이 잠가도 방장의 표는 그대로다. 닫은 쪽은 더 보내지도 않는다.
            trio.Links[Host].Picks.End();
            int sent = trio.Links[Host].Stats.PicksSent;
            Assert.IsTrue(trio.Links[2].Picks.Lock());
            trio.Run(0.5);
            Assert.AreEqual(PickState.Choosing, trio.Links[Host].Picks.State(2), "닫은 뒤에 온 말이 표를 바꿨다");
            Assert.AreEqual(sent, trio.Links[Host].Stats.PicksSent, "닫은 뒤에도 보낸다");

            // 다음 경기를 열면 표가 처음으로 돌아간다
            trio.Links[Host].Picks.Begin(Round + 2, ItemKind.Vacuum);
            Assert.AreEqual(PickState.None, trio.Links[Host].Picks.State(2));
            Assert.AreEqual(ItemKind.Vacuum, trio.Links[Host].Picks.Pick(Host));
        }

        [Test]
        public void Repeat_RunsAtTheTunedPace_AndAllocatesNothing()
        {
            var trio = new Trio(27);
            double pace = new LinkTuning().PickRepeatSeconds;
            int before = trio.Links[1].Stats.PicksSent;
            trio.Run(2.0);

            int sent = trio.Links[1].Stats.PicksSent - before;
            Assert.That(sent, NUnit.Framework.Is.InRange((int)(2.0 / pace) - 2, (int)(2.0 / pace) + 2), "손님은 제 상태 하나를 간격마다 보낸다");

            // 방장은 손님마다 다른 두 사람의 상태를 보낸다
            before = trio.Links[Host].Stats.PicksSent;
            trio.Run(2.0);
            Assert.That(trio.Links[Host].Stats.PicksSent - before, NUnit.Framework.Is.InRange(4 * ((int)(2.0 / pace) - 2), 4 * ((int)(2.0 / pace) + 2)));

            trio.Run(0.5);
            Assert.That(() => trio.Run(1.0), Is.Not.AllocatingGCMemory(), "되풀이와 받기에 할당이 있다");
        }

        [Test]
        public void Picks_WhileTurnsRun_AndBetweenThem_DoNotBreakTheMatch()
        {
            // 경기는 고르기를 턴이 열리기 전에만 쓰지만, 규칙을 지키지 않는 기기나 늦게 닿은 말은 턴이 도는 중에도 온다.
            // 세 턴을 잇는 판 내내 세 기기가 고르기를 열고, 바꾸고, 잠근다: 턴은 모두 끝까지 가고 기기들의 확정 세계가 같다.
            // (고르기가 없는 판과 틱까지 같지는 않다: 비신뢰 말마다 붙는 시각 머리가 시계 맞춤의 표본이 되어 프레임의 박자가 달라진다. 이모트도 같다.)
            BedOptions o = Beds.Toy(571, 3);
            o.Turns = 3;
            o.MaxSeconds = 240.0;
            o.Factory = _ => new ToySimFactory { Goal = 200, LimitTicks = 300 };
            for (int i = 0; i < BedOptions.MaxDevices; i++) o.OpenGaps[i] = i == 0 ? 2.0 : 0.25;
            var bed = new NetBed(o);
            int turn = 0;
            double next = 0.5;
            bed.Updated = (b, d) =>
            {
                d.Link.Picks.Update();
                if (b.Now < next) return;
                next = b.Now + 0.7;
                turn++;
                foreach (BedDevice device in b.Devices)
                {
                    if (turn % 5 == 1) device.Link.Picks.Begin(turn % 200, ItemKind.Yarn);
                    else if (turn % 5 == 4) device.Link.Picks.Lock();
                    else device.Link.Picks.Choose((ItemKind)(1 + ((turn + device.Index) % 5)));
                }
            };
            bed.Run();
            bed.Verify();

            int heard = 0;
            foreach (BedDevice device in bed.Devices)
            {
                Assert.AreEqual(3, device.Turns.Count);
                foreach (BedTurn played in device.Turns) Assert.AreEqual(SessionOutcome.Finished, played.Session.Outcome, bed.Dump());
                heard += device.Link.Stats.PicksHeard;
                Assert.AreEqual(0, device.Link.Stats.Broken, "고르기의 말이 망가진 것으로 세였다");
                Assert.AreEqual(0, device.Link.Stats.PicksDropped, "멀쩡한 말이 버려졌다");
            }

            for (int t = 0; t < 3; t++)
            {
                for (int d = 1; d < bed.Devices.Length; d++)
                {
                    CollectionAssert.AreEqual(bed.Host.Turns[t].Sink.Hashes, bed.Devices[d].Turns[t].Sink.Hashes, "턴 " + t + " 의 확정 해시가 기기 " + d + " 에서 다르다");
                }
            }

            Assert.Greater(turn, 15, "세 턴에 걸쳐 여러 번 열고 닫았어야 시험이 된다");
            Assert.Greater(heard, 20, "세 턴에 걸쳐 여러 번 오갔어야 시험이 된다");
        }
    }
}
