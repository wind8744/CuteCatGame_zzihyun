using CatGames.Net;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>가짜 방 위의 선: 가상 시계가 판이 시키는 대로만 흐른다.</summary>
    internal sealed class FakeWire : IBedWire
    {
        public FakeWire(uint seed)
        {
            Net = new FakeNet(seed);
        }

        public FakeNet Net { get; }
        public double Now => Net.Now;

        public INetChannel Open(int device, FakeLinkProfile link)
        {
            FakeNetChannel channel = Net.AddPeer();
            if (device > 0) Net.SetProfile(device, link);
            return channel;
        }

        public void AdvanceTo(double time)
        {
            Net.AdvanceTo(time);
        }

        public void Kill(int device, bool notify)
        {
            Net.Kill(device, notify);
        }
    }
}
