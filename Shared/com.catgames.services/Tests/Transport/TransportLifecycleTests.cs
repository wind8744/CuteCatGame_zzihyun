using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.TestTools;

namespace CatGames.Net.Transport.Tests
{
    /// <summary>
    /// 닫기와 다시 열기, 그리고 네이티브 자원이 새지 않는가: 닫으면 포트가 곧 풀리고, 닫지 않은 채널은 플레이 모드를 나갈 때와
    /// 스크립트를 다시 읽기 직전에 스스로 닫힌다 (샜다면 같은 포트에 다시 묶지 못한다).
    /// </summary>
    public sealed class TransportLifecycleTests
    {
        private const string PortKey = "CatGames.Net.Transport.Tests.Port";

        private TransportRoom _room;

        [TearDown]
        public void TearDown()
        {
            _room?.Dispose();
            _room = null;
            TransportChannel.CloseAll();
        }

        [Test]
        public void Room_ClosedAndReopenedOnTheSamePort_WorksAgain()
        {
            _room = new TransportRoom();
            int port = _room.Host.Port;
            TransportChannel guest = _room.Join();
            Assert.AreEqual(1, guest.LocalId);

            for (int round = 0; round < 3; round++)
            {
                _room.Dispose();
                Assert.AreEqual(0, TransportChannel.LiveCount);
                _room = new TransportRoom(s => s.Port = s.Port == 0 ? port : s.Port);
                Assert.AreEqual(NetChannelState.Open, _room.Host.State, "닫은 포트에 곧바로 다시 묶인다");
                Assert.AreEqual(port, _room.Host.Port);
                guest = _room.Join();
                Assert.AreEqual(NetChannelState.Open, guest.State);
                Assert.AreEqual(1, guest.LocalId);
                guest.Send(0, NetDelivery.Reliable, new byte[] { (byte)round });
                _room.Run(() => _room.SeenBy(_room.Host).Count == 2, "다시 연 방에서 말이 닿는다");
            }
        }

        [Test]
        public void Close_CalledTwiceOrAfterTheHostLeft_IsHarmless()
        {
            _room = new TransportRoom();
            TransportChannel guest = _room.Join();
            _room.Host.Close();
            _room.Host.Close();
            _room.Run(() => guest.State == NetChannelState.Closed, "손님이 닫힌다");

            Assert.AreEqual(1, TransportChannel.LiveCount, "방장을 잃은 손님의 드라이버는 주인이 닫을 때까지 산다");
            guest.Close();
            guest.Dispose();
            Assert.AreEqual(0, TransportChannel.LiveCount);
            guest.Pump();
            guest.Flush();
            Assert.IsFalse(guest.Poll(new byte[TransportChannel.PayloadSize], out NetEvent _));
        }

        [Test]
        public void Host_OnAPortInUse_FailsWithLocalErrorAndHoldsNothing()
        {
            _room = new TransportRoom();
            int before = TransportChannel.LiveCount;
            LogAssert.ignoreFailingMessages = true;

            TransportChannel second = TransportChannel.HostLoopback(_room.Settings(_room.Host.Port));
            LogAssert.ignoreFailingMessages = false;

            Assert.AreEqual(NetChannelState.Closed, second.State);
            Assert.AreEqual(NetOpenFailure.LocalError, second.OpenFailure);
            Assert.AreEqual(before, TransportChannel.LiveCount, "열지 못한 채널은 드라이버를 쥐지 않는다");
            Assert.AreEqual(1, _room.Join().LocalId, "먼저 연 방은 그대로다");
        }

        [Test]
        public void CloseAll_WithChannelsLeftOpen_ReleasesTheirPorts()
        {
            TransportChannel host = TransportChannel.HostLoopback(new TransportSettings());
            TransportChannel guest = TransportChannel.JoinLoopback(new TransportSettings { Port = host.Port });
            int port = host.Port;
            Assert.AreEqual(2, TransportChannel.LiveCount);

            TransportChannel.CloseAll();

            Assert.AreEqual(0, TransportChannel.LiveCount);
            Assert.AreEqual(NetChannelState.Closed, host.State);
            Assert.AreEqual(NetChannelState.Closed, guest.State);
            TransportChannel again = TransportChannel.HostLoopback(new TransportSettings { Port = port });
            Assert.AreEqual(NetChannelState.Open, again.State, "닫힌 포트에 다시 묶인다");
            again.Close();
        }

        [UnityTest]
        public IEnumerator PlayMode_ExitedWithAChannelOpen_ClosesIt()
        {
            yield return new EnterPlayMode();
            TransportChannel host = TransportChannel.HostLoopback(new TransportSettings());
            SessionState.SetInt(PortKey, host.Port);
            Assert.AreEqual(NetChannelState.Open, host.State);
            yield return new ExitPlayMode();

            int port = SessionState.GetInt(PortKey, 0);
            SessionState.EraseInt(PortKey);
            Assert.AreEqual(0, TransportChannel.LiveCount, "플레이 모드를 나가며 닫혔다");
            TransportChannel again = TransportChannel.HostLoopback(new TransportSettings { Port = port });
            Assert.AreEqual(NetChannelState.Open, again.State, "샜다면 같은 포트에 묶지 못한다");
            again.Close();
        }

        [UnityTest]
        public IEnumerator ScriptReload_WithAChannelOpen_ClosesItFirst()
        {
            TransportChannel host = TransportChannel.HostLoopback(new TransportSettings());
            SessionState.SetInt(PortKey, host.Port);
            EditorUtility.RequestScriptReload();
            yield return new WaitForDomainReload();

            int port = SessionState.GetInt(PortKey, 0);
            SessionState.EraseInt(PortKey);
            Assert.Greater(port, 0);
            Assert.AreEqual(0, TransportChannel.LiveCount);
            TransportChannel again = TransportChannel.HostLoopback(new TransportSettings { Port = port });
            Assert.AreEqual(NetChannelState.Open, again.State, "샜다면 같은 포트에 묶지 못한다");
            again.Close();
        }
    }
}
