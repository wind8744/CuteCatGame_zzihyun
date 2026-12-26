using System;
using NUnit.Framework;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.Net;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 망가진 말 (불변식: 상대가 보낸 값은 믿지 않는다): 방 층으로 무엇이 오든 던지지 않고, 세고 버리고, 방의 상태는 늘 앞뒤가 맞는다.
    /// 방장에게 오는 것 (방 안의 손님과 방 밖의 기기가 보내는 날것) 과 손님에게 오는 것 (방장이 보내는 날것) 을 모두 턴다.
    /// </summary>
    public sealed class RoomFuzzTests
    {
        private const int Messages = 4000;

        // 상태 메시지에서 번호 뒤의 첫 바이트: 종류 1, 청 번호 1, 답 1, 번호 4
        private const int StateBody = 7;

        [Test]
        public void Garbage_ToTheHost_NeverThrows_AndTheRoomStaysSound([Values(1u, 2u, 3u, 4u)] uint seed)
        {
            // 방장, 규약을 지키는 손님 (1), 방 안에서 날것을 보내는 손님 (2), 인사도 없이 날것을 보내는 기기 (3)
            var bed = new RoomBed(seed, 3);
            bed.Add();
            bed.Add();
            bed.Sync();
            int member = bed.AddRaw();
            bed.Hello(member);
            int outsider = bed.AddRaw();
            bed.Run(0.2);
            Assert.AreEqual(3, bed.HostRoom.State.PeopleCount);
            var random = new FakeRandom(seed * 7919u);
            var bytes = new byte[96];

            for (int i = 0; i < Messages; i++)
            {
                int from = random.Chance(0.7) ? member : outsider;
                int length = Forge(ref random, bytes, true);
                while (bed.Channels[from].Send(RoomBed.Host, NetDelivery.Reliable, bytes.AsSpan(0, length)) == NetSendResult.Busy)
                {
                    bed.Step();
                }

                bed.Channels[from].Flush();
                if (i % 4 == 0) bed.Step();
                if (i % 100 == 0)
                {
                    RoomBed.AssertSound(bed.HostRoom.State, "메시지 " + i);

                    // 그 사이에도 규약을 지키는 손님의 일은 된다
                    if (bed.HostRoom.State.Phase == RoomPhase.Lobby && !bed.HostRoom.State.IsReady(bed.Rooms[1].MySeat)) bed.Rooms[1].AskFur(i / 100 % 3);
                }
            }

            bed.Sync();
            RoomStats stats = bed.HostRoom.Stats;
            TestContext.WriteLine("[room-fuzz] 방장: 망가짐 " + stats.Broken + " 모름 " + stats.Unknown + " 방 밖 " + stats.Unwelcome + " 거절 " + stats.Rejected + " 옛것 " + stats.Stale
                + " 상태 " + stats.StatesSent + " / " + RoomBed.Describe(bed.HostRoom.State));
            RoomBed.AssertSound(bed.HostRoom.State, "끝");
            Assert.Greater(stats.Broken, 100);
            Assert.Greater(stats.Unknown, 100);
            Assert.Greater(stats.Unwelcome, 100);
            Assert.Greater(stats.Rejected, 20);
            Assert.AreEqual(RoomStatus.Joined, bed.Rooms[1].Status);
            Assert.IsTrue(bed.Rooms[1].State.SameAs(bed.HostRoom.State), bed.Describe());
            Assert.AreEqual(0, bed.Rooms[1].Stats.Broken, "방장이 보낸 것은 모두 읽힌다");
            Assert.AreEqual(RoomState.NoSeat, bed.HostRoom.State.SeatOf(outsider), "인사하지 않은 기기는 들어오지 못한다");
        }

        [Test]
        public void Garbage_ToAGuest_NeverThrows_AndItsStateStaysSound([Values(1u, 2u, 3u, 4u)] uint seed)
        {
            // 방장의 자리에 날것을 보내는 기기가 있다 (망가진 빌드의 방장)
            var bed = new RoomBed(seed);
            int host = bed.AddRaw();
            int guest = bed.Add();
            var state = new RoomState { Revision = 1u };
            state.SetHuman(0, host, 0);
            state.SetAi(1, 0);
            state.SetHuman(2, guest, 0);
            state.SetAi(3, 2);
            var bytes = new byte[96];
            SendState(bed, bytes, state, guest, bytes.Length);
            bed.Run(0.2);
            Room room = bed.Rooms[guest];
            Assert.AreEqual(RoomStatus.Joined, room.Status);
            var random = new FakeRandom(seed * 104729u);
            int accepted = 0;

            for (int i = 0; i < Messages; i++)
            {
                int length;
                if (random.Chance(0.3))
                {
                    // 앞뒤가 맞는 새 상태: 받아야 한다
                    state.Revision++;
                    state.SetFur(0, random.Below(3));
                    state.SetReady(2, random.Chance(0.5));
                    state.Course = random.Chance(0.5) ? RoomState.AnyCourse : random.Below(4) * 2;
                    length = WriteState(bytes, state);
                    accepted++;
                }
                else if (random.Chance(0.5))
                {
                    // 옳은 상태에서 한 바이트를 바꾸거나, 자르거나, 늘린다. 번호는 올려 둔다 (옛것이라 버려지지 않게. 바꾼 것이 우연히 옳으면 받는다).
                    state.Revision++;
                    length = WriteState(bytes, state);
                    int how = random.Below(3);
                    if (how == 0) bytes[StateBody + random.Below(length - StateBody)] = (byte)random.Below(256);
                    else if (how == 1) length = 1 + random.Below(length - 1);
                    else length += 1 + random.Below(8);
                }
                else
                {
                    length = Forge(ref random, bytes, false);
                }

                while (bed.Channels[host].Send(guest, NetDelivery.Reliable, bytes.AsSpan(0, length)) == NetSendResult.Busy)
                {
                    bed.Step();
                }

                bed.Channels[host].Flush();
                if (i % 4 == 0) bed.Step();
                if (room.Status != RoomStatus.Joined) break;
                AssertSoundFor(room.State, host, guest, "메시지 " + i);
            }

            bed.Run(0.5);
            TestContext.WriteLine("[room-fuzz] 손님: 망가짐 " + room.Stats.Broken + " 모름 " + room.Stats.Unknown + " 옛것 " + room.Stats.Stale + " 받음 " + room.Stats.StatesApplied
                + " (옳은 것 " + accepted + ") " + room.Status + " " + room.End);
            Assert.AreEqual(RoomStatus.Joined, room.Status, "날것의 거절은 까닭의 범위 밖이라 방을 닫지 못한다");
            Assert.Greater(room.Stats.Broken, 500);
            Assert.Greater(room.Stats.Unknown, 100);
            Assert.GreaterOrEqual(room.Stats.StatesApplied, accepted, "옳은 상태는 모두 받는다");

            // 옳은 거절은 닫는다
            bed.SendRaw(host, guest, RoomWire.Refuse, (byte)RoomEnd.Dropped, 1, 0, 0, 0);
            bed.Run(0.2);
            Assert.AreEqual(RoomEnd.Dropped, room.End);
        }

        [Test]
        public void State_CutAnywhere_OrWithATail_IsDropped([Values(RoomPhase.Lobby, RoomPhase.Match)] RoomPhase phase)
        {
            var bed = new RoomBed(9u);
            int host = bed.AddRaw();
            int guest = bed.Add();
            var state = new RoomState { Revision = 1u };
            state.SetHuman(0, host, 1);
            state.SetAi(1, 0);
            state.SetHuman(2, guest, 2);
            state.SetAi(3, 2);
            var bytes = new byte[96];
            SendState(bed, bytes, state, guest, bytes.Length);
            bed.Run(0.2);
            Room room = bed.Rooms[guest];
            Assert.AreEqual(RoomStatus.Joined, room.Status);

            state.Revision = 2u;
            state.Phase = phase;
            state.Match.Number = 3;
            state.Match.Seed = 99u;
            state.Match.Course = 2;
            state.Match.Level = 1;
            state.Match.FirstTeam = 1;
            state.Match.FirstTurn = 6;
            state.Match.Delay = 2;
            state.Match.SetSeat(0, host, 1, RoomState.NoMate, ItemKind.Yarn);
            state.Match.SetSeat(1, RoomState.NoPeer, 0, 0, ItemKind.None);
            state.Match.SetSeat(2, guest, 2, RoomState.NoMate, ItemKind.Yarn);
            state.Match.SetSeat(3, RoomState.NoPeer, 0, 2, ItemKind.None);
            int full = WriteState(bytes, state);
            for (int length = 1; length < full; length++)
            {
                SendState(bed, bytes, state, guest, length);
            }

            bytes[full] = 0;
            SendState(bed, bytes, state, guest, full + 1);
            bed.Run(0.5);

            Assert.AreEqual(full, room.Stats.Broken, "잘린 것 " + (full - 1) + " 개와 꼬리가 붙은 것 하나");
            Assert.AreEqual(1u, room.State.Revision);
            Assert.AreEqual(0, bed.Logs[guest].Starts.Count);

            // 온전한 것은 받는다
            SendState(bed, bytes, state, guest, full);
            bed.Run(0.2);
            Assert.AreEqual(2u, room.State.Revision);
            Assert.IsTrue(room.State.SameAs(state), "쓴 것과 읽은 것이 같다");
            Assert.AreEqual(phase == RoomPhase.Match ? 1 : 0, bed.Logs[guest].Starts.Count);
        }

        [Test]
        public void State_WithValuesOutsideTheLists_IsDropped()
        {
            var bed = new RoomBed(10u);
            int host = bed.AddRaw();
            int guest = bed.Add();
            var good = new RoomState { Revision = 1u };
            good.SetHuman(0, host, 0);
            good.SetAi(1, 0);
            good.SetHuman(2, guest, 0);
            good.SetAi(3, 2);
            var bytes = new byte[96];
            SendState(bed, bytes, good, guest, bytes.Length);
            bed.Run(0.2);
            Room room = bed.Rooms[guest];
            int sent = 0;

            // 머리 (종류 1, 청 번호 1, 답 1) 뒤로: 번호 4, 단계 1, 도장 1, 코스 1, 협동의 순한 맛 1 (규약 4), 자리 넷 × (사람, 털, 고양이, 깃발)
            const int Body = 3;
            const int Seats = Body + 8;
            RoomState source = good;
            void Bad(string what, int at, int value)
            {
                good.Revision++;
                source.Revision = good.Revision;
                int length = WriteState(bytes, source);
                Assert.Less(at, length, what);
                bytes[at] = (byte)value;
                Assert.AreEqual(NetSendResult.Sent, bed.Channels[host].Send(guest, NetDelivery.Reliable, bytes.AsSpan(0, length)), what);
                bed.Channels[host].Flush();
                bed.Run(0.1);
                sent++;
                Assert.AreEqual(sent, room.Stats.Broken, what);
            }

            Bad("없는 단계", Body + 4, 3);
            Bad("고를 수 없는 코스 (B 코스)", Body + 6, 1);
            Bad("없는 코스", Body + 6, 9);
            Bad("순한 맛의 없는 값", Body + 7, 2);
            Bad("없는 기기 번호", Seats, 16);
            Bad("한 사람이 두 자리", Seats + 8, host);
            Bad("없는 털", Seats + 1, 3);
            Bad("사람 자리의 고양이", Seats + 2, 1);
            Bad("없는 고양이", Seats + 4 + 2, 3);
            Bad("같은 고양이가 두 자리", Seats + 4 + 2, 2);
            Bad("AI 의 준비", Seats + 4 + 3, 1);
            // 뜻의 두 비트는 네 값이 모두 쓰인다 (S7c 에서 "따른다" 가 들어왔다): 없는 뜻은 선 위에 없다
            Bad("모르는 깃발", Seats + 3, 16);
            Bad("내가 없는 방", Seats + 8, 5);
            Bad("방장이 없는 방", Seats, 5);
            Bad("없는 답", 2, 10);

            // 경기가 실린 상태: 방의 자리 뒤로 번호 4, 씨앗 4, 코스, 수준, 먼저 달리는 팀, 첫 턴, 지연,
            // 시리즈 일곱 (길이, 몇째 판, 승수 둘, 이긴 팀, 달리는 자리 둘. 규약 3), 자리 넷 × (사람, 털, 고양이, 소품)
            var playing = new RoomState { Phase = RoomPhase.Match };
            playing.SetHuman(0, host, 0);
            playing.SetAi(1, 0);
            playing.SetHuman(2, guest, 0);
            playing.SetAi(3, 2);
            playing.Match.Number = 1;
            playing.Match.Seed = 7u;
            playing.Match.Course = 2;
            playing.Match.Level = 1;
            playing.Match.FirstTeam = 1;
            playing.Match.FirstTurn = 2;
            playing.Match.Delay = 3;
            playing.Match.SetSeat(0, host, 1, RoomState.NoMate, ItemKind.Yarn);
            playing.Match.SetSeat(1, RoomState.NoPeer, 0, 0, ItemKind.None);
            playing.Match.SetSeat(2, guest, 2, RoomState.NoMate, ItemKind.Yarn);
            playing.Match.SetSeat(3, RoomState.NoPeer, 0, 2, ItemKind.None);
            source = playing;
            const int MatchBody = Seats + 16;
            const int Series = MatchBody + 13;
            const int MatchSeats = Series + 7;
            Bad("경기가 실린 없는 단계", Body + 4, 3);
            Bad("경기 번호가 음수", MatchBody + 3, 0x80);
            Bad("경기의 코스가 목록 밖", MatchBody + 8, 1);
            Bad("경기의 없는 수준", MatchBody + 9, 3);
            Bad("순한 맛을 고르지 않은 방의 순한 경기", MatchBody + 9, 0);
            Bad("경기의 없는 팀", MatchBody + 10, 2);
            Bad("경기의 지연이 한도 밖", MatchBody + 12, RoomMatch.MaxDelay + 1);
            Bad("경기의 없는 털", MatchSeats + 1, 3);
            Bad("경기의 사람 자리에 고양이", MatchSeats + 2, 1);
            Bad("경기의 없는 소품", MatchSeats + 3, 6);
            Bad("경기의 같은 고양이가 두 자리", MatchSeats + 4 + 2, 2);
            Bad("경기의 한 사람이 두 자리", MatchSeats + 8, host);
            Bad("없는 시리즈 길이 (0)", Series, 0);
            Bad("없는 시리즈 길이 (2)", Series, 2);
            Bad("치른 판보다 앞선 판 번호", Series + 1, 1);
            Bad("판 번호보다 많은 승수", Series + 2, 1);
            Bad("한 판짜리에서 이미 이긴 팀", Series + 3, 1);
            Bad("흐르는 경기의 이긴 팀", Series + 4, 0);
            Bad("흐르는 경기가 접혔다", Series + 4, RoomMatch.Voided);
            Bad("사람이 있는 팀에서 AI 가 달린다", Series + 5, 1);
            Bad("남의 팀 자리가 달린다", Series + 5, 2);
            Bad("없는 자리가 달린다", Series + 5, 4);
            Bad("없는 자리가 달린다 (255)", Series + 6, 255);
            Bad("남의 팀 자리가 달린다 (팀 1)", Series + 6, 0);

            Assert.AreEqual(1u, room.State.Revision, "하나도 받지 않았다");
            Assert.AreEqual(RoomStatus.Joined, room.Status);
            Assert.AreEqual(0, bed.Logs[guest].Starts.Count);

            // 같은 것을 고치지 않고 보내면 받는다 (위의 것들이 떨어진 까닭이 바꾼 한 바이트다)
            playing.Revision = good.Revision + 1;
            SendState(bed, bytes, playing, guest, bytes.Length);
            bed.Run(0.2);
            Assert.AreEqual(playing.Revision, room.State.Revision);
            Assert.AreEqual(sent, room.Stats.Broken);
            Assert.AreEqual(1, bed.Logs[guest].Starts.Count);
        }

        [Test]
        public void State_OlderThanTheOneHeld_OrTheSameNumberAgain_ChangesNothing()
        {
            var bed = new RoomBed(11u);
            int host = bed.AddRaw();
            int guest = bed.Add();
            var state = new RoomState { Revision = 5u };
            state.SetHuman(0, host, 2);
            state.SetAi(1, 0);
            state.SetHuman(2, guest, 0);
            state.SetAi(3, 2);
            var bytes = new byte[96];
            SendState(bed, bytes, state, guest, bytes.Length);
            bed.Run(0.2);
            Room room = bed.Rooms[guest];
            Assert.AreEqual(5u, room.State.Revision);
            int changes = bed.Logs[guest].Changes;
            int applied = room.Stats.StatesApplied;

            // 신뢰 있는 줄에서는 없는 일이지만 번호가 지켜 준다: 옛 번호는 버리고 센다
            state.Revision = 3u;
            state.SetFur(0, 1);
            SendState(bed, bytes, state, guest, bytes.Length);
            bed.Run(0.2);
            Assert.AreEqual(5u, room.State.Revision);
            Assert.AreEqual(2, room.State.Fur(0), "옛 상태가 새 상태를 덮었다");
            Assert.AreEqual(1, room.Stats.Stale);

            // 같은 번호는 같은 상태다: 다시 옮기지도 알리지도 않는다
            state.Revision = 5u;
            SendState(bed, bytes, state, guest, bytes.Length);
            bed.Run(0.2);
            Assert.AreEqual(2, room.State.Fur(0));
            Assert.AreEqual(applied, room.Stats.StatesApplied);
            Assert.AreEqual(changes, bed.Logs[guest].Changes);

            // 번호가 한 바퀴 돌아도 (2^32) 앞선 것으로 안다
            state.Revision = 6u;
            SendState(bed, bytes, state, guest, bytes.Length);
            bed.Run(0.2);
            Assert.AreEqual(1, room.State.Fur(0));
        }

        // 방 층의 날것 하나를 bytes 에 쓰고 길이를 돌려준다. toHost 면 방장에게 갈 것 (인사, 청) 을, 아니면 손님에게 갈 것 (상태, 거절) 을 더 자주 만든다.
        private static int Forge(ref FakeRandom random, byte[] bytes, bool toHost)
        {
            int mode = random.Below(6);
            int kind;
            int length;
            if (mode == 0)
            {
                // 아무 종류, 아무 바이트
                kind = random.Below(64);
                length = random.Below(80);
                Fill(ref random, bytes, 1, length);
            }
            else if (mode == 1)
            {
                // 길이가 맞는 청에 아무 값
                kind = RoomWire.Ask;
                length = 4;
                Fill(ref random, bytes, 1, length);
            }
            else if (mode == 2)
            {
                // 청의 모양에 그럴듯한 값: 일은 아는 것, 값은 작은 수
                kind = RoomWire.Ask;
                length = 4;
                bytes[1] = (byte)random.Below(256);
                bytes[2] = (byte)random.Below(10);
                bytes[3] = (byte)random.Below(6);
                bytes[4] = (byte)random.Below(6);
            }
            else if (mode == 3)
            {
                // 길이가 어긋난 청과 인사
                kind = random.Chance(0.5) ? RoomWire.Ask : RoomWire.Hello;
                length = random.Below(24);
                Fill(ref random, bytes, 1, length);
            }
            else if (mode == 4)
            {
                // 인사의 모양에 아무 값 (규약 번호는 반쯤 맞춘다)
                kind = RoomWire.Hello;
                length = 18;
                Fill(ref random, bytes, 1, length);
                if (random.Chance(0.5)) bytes[1] = RoomWire.Version;
            }
            else
            {
                // 이 역할이 받지 않는 종류
                kind = toHost ? (random.Chance(0.5) ? RoomWire.State : RoomWire.Refuse) : (random.Chance(0.5) ? RoomWire.Ask : RoomWire.Hello);
                length = random.Below(60);
                Fill(ref random, bytes, 1, length);
            }

            if (!toHost && mode < 5 && random.Chance(0.6))
            {
                // 손님에게: 상태나 거절의 종류에 아무 바이트 (거절의 까닭은 범위 밖으로 둔다: 옳은 거절은 따로 본다)
                kind = random.Chance(0.7) ? RoomWire.State : RoomWire.Refuse;
                if (kind == RoomWire.Refuse && length > 0 && bytes[1] >= (byte)RoomEnd.Version && bytes[1] <= (byte)RoomEnd.Dropped) bytes[1] = 0;
            }

            bytes[0] = (byte)Wire.Head(Wire.RoomLayer, kind);
            return length + 1;
        }

        private static void Fill(ref FakeRandom random, byte[] bytes, int at, int length)
        {
            for (int i = 0; i < length; i++)
            {
                bytes[at + i] = (byte)random.Below(256);
            }
        }

        private static int WriteState(byte[] bytes, RoomState state)
        {
            NetWriter w = Forged.Room(bytes, RoomWire.State);
            w.Byte(0);
            w.Byte((int)RoomAnswer.Ok);
            state.Write(ref w);
            return w.Length;
        }

        // 상태 메시지를 쓰고 앞의 length 바이트만 보낸다 (length 가 넘치면 통째로)
        private static void SendState(RoomBed bed, byte[] bytes, RoomState state, int to, int length)
        {
            int full = WriteState(bytes, state);
            if (length > full + 1) length = full;
            while (bed.Channels[RoomBed.Host].Send(to, NetDelivery.Reliable, bytes.AsSpan(0, length)) == NetSendResult.Busy)
            {
                bed.Step();
            }

            bed.Channels[RoomBed.Host].Flush();
        }

        private static void AssertSoundFor(RoomState state, int host, int me, string what)
        {
            RoomBed.AssertSound(state, what);
            Assert.AreNotEqual(RoomState.NoSeat, state.SeatOf(host), what + ": 방장이 없다");
            Assert.AreNotEqual(RoomState.NoSeat, state.SeatOf(me), what + ": 내가 없다");
            Assert.IsTrue(state.Course == RoomState.AnyCourse || RoomBed.Limits().HasCourse(state.Course), what + ": 코스 " + state.Course);
            for (int seat = 0; seat < RoomState.SeatCount; seat++)
            {
                Assert.Less(state.Fur(seat), 3, what + ": 털");
            }
        }
    }
}
