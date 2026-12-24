using System.Collections.Generic;
using CatGames.CatMakja.Net;
using CatGames.Net;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>링크에 붙는 가짜 세션: 받은 경기 메시지의 (보낸 기기, 종류, 첫 바이트) 와 나감을 적는다.</summary>
    internal sealed class StubMatch : IMatchListener
    {
        public StubMatch(int turn)
        {
            Turn = turn;
        }

        public int Turn { get; }
        public List<int[]> Messages { get; } = new List<int[]>();
        public List<int> Left { get; } = new List<int>();

        /// <summary>이 종류를 받으면 링크에서 떨어진다 (세션이 메시지를 받다가 끝나는 것).</summary>
        public int DetachOn { get; set; } = -1;
        public NetLink Link { get; set; }

        public void OnMatchMessage(int from, int kind, ref NetReader r)
        {
            Messages.Add(new[] { from, kind, r.Byte() });
            if (kind == DetachOn) Link.Detach(this);
        }

        public void OnPeerLeft(int peer)
        {
            Left.Add(peer);
        }
    }
}
