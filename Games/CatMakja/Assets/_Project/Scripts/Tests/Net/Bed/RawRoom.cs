using System.Collections.Generic;
using CatGames.CatMakja.Net;
using CatGames.Net;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>방 규약을 따르지 않는 기기가 방 층에서 들은 것을 날것으로 적는다 (방장의 답을 볼 때).</summary>
    internal sealed class RawRoom : IRoomListener
    {
        public List<int> Kinds { get; } = new List<int>();
        public List<byte[]> Bodies { get; } = new List<byte[]>();
        public List<int> Left { get; } = new List<int>();

        /// <summary>마지막으로 받은 상태 메시지에 실린 답 (그 기기의 마지막 청에 대한 것). 받은 적이 없으면 null.</summary>
        public RoomAnswer? LastAnswer
        {
            get
            {
                for (int i = Kinds.Count - 1; i >= 0; i--)
                {
                    if (Kinds[i] == RoomWire.State) return (RoomAnswer)Bodies[i][1];
                }

                return null;
            }
        }

        /// <summary>마지막으로 받은 거절의 까닭. 없으면 null.</summary>
        public RoomEnd? LastRefusal
        {
            get
            {
                for (int i = Kinds.Count - 1; i >= 0; i--)
                {
                    if (Kinds[i] == RoomWire.Refuse) return (RoomEnd)Bodies[i][0];
                }

                return null;
            }
        }

        public int Count(int kind)
        {
            int count = 0;
            foreach (int k in Kinds)
            {
                if (k == kind) count++;
            }

            return count;
        }

        public void OnRoomMessage(int from, int kind, ref NetReader r)
        {
            Kinds.Add(kind);
            Bodies.Add(r.Bytes(r.Left).ToArray());
        }

        public bool IsMember(int peer)
        {
            return true;
        }

        public void OnPeerJoined(int peer)
        {
        }

        public void OnPeerLeft(int peer, NetLeaveReason reason)
        {
            Left.Add(peer);
        }
    }
}
