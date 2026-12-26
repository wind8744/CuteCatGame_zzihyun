using System.Collections.Generic;
using CatGames.CatMakja.Net;
using CatGames.Net;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>방 층에 닿은 것을 적는 가짜 방 (진짜 방은 S6).</summary>
    internal sealed class BedRoom : IRoomListener
    {
        /// <summary>받은 방 메시지: (보낸 기기, 종류, 첫 바이트).</summary>
        public List<int[]> Messages { get; } = new List<int[]>();
        public List<int> Joined { get; } = new List<int>();
        public List<int> Left { get; } = new List<int>();
        public List<NetLeaveReason> LeftReasons { get; } = new List<NetLeaveReason>();

        public void OnRoomMessage(int from, int kind, ref NetReader r)
        {
            Messages.Add(new[] { from, kind, r.Byte() });
        }

        /// <summary>방 밖의 기기로 칠 번호들 (비트). 기본은 모두 방 안이다.</summary>
        public int Outsiders { get; set; }

        public bool IsMember(int peer)
        {
            return (Outsiders & (1 << peer)) == 0;
        }

        public void OnPeerJoined(int peer)
        {
            Joined.Add(peer);
        }

        public void OnPeerLeft(int peer, NetLeaveReason reason)
        {
            Left.Add(peer);
            LeftReasons.Add(reason);
        }
    }
}
