using NUnit.Framework;
using CatGames.CatMakja.Net;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>방 시험이 자주 하는 일.</summary>
    internal static class RoomMoves
    {
        /// <summary>모든 손님이 준비하고 방장이 시작할 수 있을 때까지 (지연을 잴 때까지) 돌린다.</summary>
        public static void Ready(RoomBed bed)
        {
            for (int i = 1; i < bed.Rooms.Count; i++)
            {
                Room room = bed.Rooms[i];
                if (room == null || room.Status != RoomStatus.Joined || bed.Frozen[i]) continue;
                if (!room.State.IsReady(room.MySeat)) Assert.AreEqual(RoomAnswer.Sent, room.AskReady(true), "기기 " + i);
            }

            bed.Sync();
            bed.RunUntil(() => bed.HostRoom.StartBlock != RoomStartBlock.Measuring, 5.0);
        }

        /// <summary>준비하고 방장이 경기를 시작한다. 모든 기기가 시작을 들을 때까지 돌린다.</summary>
        public static void Begin(RoomBed bed)
        {
            Ready(bed);
            Assert.AreEqual(RoomStartBlock.None, bed.HostRoom.Start(), bed.Describe());
            bed.Sync();
            Assert.AreEqual(RoomPhase.Match, bed.HostRoom.State.Phase);
        }

        /// <summary>방장이 경기를 끝내고 모두가 한 판 더를 고른다.</summary>
        public static void Again(RoomBed bed)
        {
            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.EndMatch(), bed.Describe());
            bed.Sync();
            for (int i = 1; i < bed.Rooms.Count; i++)
            {
                Room room = bed.Rooms[i];
                if (room == null || room.Status != RoomStatus.Joined || bed.Frozen[i]) continue;
                Assert.AreEqual(RoomAnswer.Sent, room.AskVote(RoomVote.Again), "기기 " + i);
            }

            bed.Sync();
            Assert.AreEqual(RoomAnswer.Ok, bed.HostRoom.AskVote(RoomVote.Again));
            bed.Sync();
        }
    }
}
