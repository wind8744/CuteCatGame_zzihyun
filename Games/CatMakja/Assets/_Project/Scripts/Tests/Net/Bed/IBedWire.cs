using CatGames.Net;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 판이 기기들을 잇는 선: 채널을 내주고 판의 시계를 움직인다. 가짜 방 (FakeWire, 가상 시계) 과 진짜 전송 (실제 시간) 이 같은 판을 돌리게 한다.
    /// 기기 0 이 방장이고, 번호 차례대로 연다. 내준 채널은 이미 열려 있고 그 번호가 기기의 번호다.
    /// </summary>
    internal interface IBedWire
    {
        /// <summary>판의 시각 (초). AdvanceTo 를 부를 때만 흐른다.</summary>
        double Now { get; }

        /// <summary>그 기기의 채널을 연다. link 는 그 손님과 방장 사이의 사정이다 (선이 흉내 낼 수 있는 만큼만 따른다).</summary>
        INetChannel Open(int device, FakeLinkProfile link);

        /// <summary>판의 시각을 적어도 그때까지 보낸다.</summary>
        void AdvanceTo(double time);

        /// <summary>그 기기의 프로세스가 죽는다. notify 면 남은 쪽이 곧 안다. 아니면 전송이 침묵으로 알아챌 때까지 모른다.</summary>
        void Kill(int device, bool notify);
    }
}
