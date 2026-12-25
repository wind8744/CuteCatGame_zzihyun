using NUnit.Framework;
using CatGames.CatMakja.Net;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 나쁜 링크 아래의 방 (지연, 흔들림, 손실, 겹침, 순서 바뀜): 기기 둘·셋·넷이 아무 때나 아무 일을 해도, 멎은 뒤에는 모두가 방장과 같은 상태를 보고
    /// 그 상태는 앞뒤가 맞는다. 둘인 방은 그 사이 경기가 여러 번 열리고, 두 기기가 들은 경기의 조건이 차례까지 같다.
    /// </summary>
    public sealed class RoomConvergeTests
    {
        private const int Frames = 3600;

        [Test]
        public void RandomMoves_UnderABadLink_ConvergeOnEveryDevice([Values(2, 3, 4)] int devices, [Values(1u, 2u, 3u, 4u, 5u, 6u)] uint seed)
        {
            var profile = new FakeLinkProfile { Delay = 0.06, Jitter = 0.04, Loss = 0.15, Duplicate = 0.1, Reorder = 0.2, ReorderDelay = 0.05, Resend = 0.1 };
            RoomBed bed = RoomBed.Crowd(devices, seed, profile);
            var random = new FakeRandom((seed * 977u) + (uint)devices);
            int leaver = devices > 2 && random.Chance(0.7) ? 1 + random.Below(devices - 1) : -1;
            int leaveAt = Frames / 2;
            int moves = 0;

            for (int frame = 0; frame < Frames; frame++)
            {
                if (frame == leaveAt && leaver > 0)
                {
                    // 손님 하나가 도중에 나간다 (반은 알리고, 반은 말없이)
                    if (random.Chance(0.5))
                    {
                        bed.Links[leaver].Close();
                        bed.Frozen[leaver] = true;
                    }
                    else
                    {
                        bed.Kill(leaver, false);
                    }
                }

                if (random.Chance(0.12))
                {
                    int device = random.Below(devices);
                    if (!bed.Frozen[device] && bed.Rooms[device].Status == RoomStatus.Joined)
                    {
                        Move(bed.Rooms[device], ref random);
                        moves++;
                    }
                }

                bed.Step();
                if (frame % 600 == 0) RoomBed.AssertSound(bed.HostRoom.State, "프레임 " + frame);
            }

            // 말없이 사라진 손님을 방장이 정리할 때까지
            bed.Run(11.0);
            bed.Sync();

            RoomState truth = bed.HostRoom.State;
            RoomBed.AssertSound(truth, "끝");
            int joined = 1;
            for (int i = 1; i < devices; i++)
            {
                if (bed.Frozen[i]) continue;
                Room room = bed.Rooms[i];
                Assert.AreEqual(RoomStatus.Joined, room.Status, "기기 " + i + " " + room.End + "\n" + bed.Describe());
                Assert.IsTrue(room.State.SameAs(truth), "기기 " + i + "\n" + bed.Describe());
                Assert.AreEqual(0, room.Stats.Broken, "방장이 보낸 것은 모두 읽힌다");
                joined++;

                // 방 안에 있던 동안 들은 경기는 방장이 연 것과 차례까지 같다
                RoomLog log = bed.Logs[i];
                Assert.LessOrEqual(log.Starts.Count, bed.Logs[0].Starts.Count);
                if (leaver < 0 || devices == 2) Assert.AreEqual(bed.Logs[0].Starts.Count, log.Starts.Count, "기기 " + i + " 가 들은 경기의 수");
                for (int k = 0; k < log.Starts.Count; k++)
                {
                    int at = bed.Logs[0].Starts.Count - log.Starts.Count + k;
                    Assert.AreEqual(bed.Logs[0].Starts[at].ToString(), log.Starts[k].ToString(), "기기 " + i + " 의 경기 " + k);
                }
            }

            Assert.AreEqual(joined, truth.PeopleCount, bed.Describe());
            RoomStats stats = bed.HostRoom.Stats;
            TestContext.WriteLine("[room-converge] 기기 " + devices + " 씨앗 " + seed + ": 일 " + moves + " 경기 " + bed.Logs[0].Starts.Count + " 상태 " + stats.StatesSent
                + " 거절 " + stats.Rejected + " 나감 " + stats.Departed + " 침묵 " + stats.Dropped + " / " + RoomBed.Describe(truth));
            if (devices == 2) Assert.Greater(bed.Logs[0].Starts.Count, 2, "둘인 방에서 경기가 거의 열리지 않았다: 시작과 한 판 더를 보지 못했다");
        }

        // 그 기기의 사람이 아무 일이나 한다 (방의 창으로: 제 상태로 안 되는 일은 보내지 않는다)
        private static void Move(Room room, ref FakeRandom random)
        {
            RoomState s = room.State;
            if (room.IsHost)
            {
                switch (random.Below(8))
                {
                    case 0:
                        room.SetCourse(random.Chance(0.3) ? RoomState.AnyCourse : random.Below(5) * 2);
                        break;
                    case 1:
                        room.AskMate(random.Below(RoomState.SeatCount), random.Below(3));
                        break;
                    case 2:
                        room.AskFur(random.Below(3));
                        break;
                    case 3:
                        // 자리를 옮기지 않는 때에는 판을 차렸다고 알린다 (경기를 여는 동안에만 받아들여진다)
                        if (random.Chance(0.3)) room.AskSeat(random.Below(RoomState.SeatCount));
                        else room.AskLoaded();
                        break;
                    case 4:
                        room.EndMatch(0);
                        break;
                    case 5:
                        room.AskVote(random.Chance(0.75) ? RoomVote.Again : RoomVote.Lobby);
                        break;
                    default:
                        room.Start();
                        break;
                }

                return;
            }

            switch (random.Below(8))
            {
                case 0:
                    if (random.Chance(0.3)) room.AskSeat(random.Below(RoomState.SeatCount));
                    else room.AskLoaded();
                    break;
                case 1:
                    room.AskFur(random.Below(3));
                    break;
                case 2:
                    room.AskMate(random.Below(RoomState.SeatCount), random.Below(3));
                    break;
                case 3:
                    room.AskReady(false);
                    break;
                case 4:
                    room.AskVote(random.Chance(0.75) ? RoomVote.Again : RoomVote.Lobby);
                    break;
                case 5:
                    // 방장만 하는 일을 눌러 본다
                    room.SetCourse(2);
                    room.Start();
                    break;
                default:
                    if (s.Phase == RoomPhase.Lobby) room.AskReady(true);
                    else room.AskVote(RoomVote.Again);
                    break;
            }
        }
    }
}
