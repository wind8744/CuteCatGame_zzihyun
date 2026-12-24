using CatGames.Net;

namespace CatGames.CatMakja.Net
{
    /// <summary>링크에서 경기 층의 메시지를 받는 쪽: 턴 하나의 세션. 링크는 한 번에 하나만 붙인다.</summary>
    internal interface IMatchListener
    {
        /// <summary>이 턴의 메시지만 받는다. 다른 턴의 신뢰 메시지는 링크가 그 턴의 세션이 붙을 때까지 든다.</summary>
        int Turn { get; }

        /// <summary>이 턴의 메시지 하나. r 은 종류와 턴 번호 (와 시각 머리) 를 지난 자리다. 부르는 동안만 읽을 수 있다.</summary>
        void OnMatchMessage(int from, int kind, ref NetReader r);

        /// <summary>전송이 그 기기의 끊김을 알렸다.</summary>
        void OnPeerLeft(int peer);
    }
}
