using System;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Error;

namespace CatGames.Net.Transport.Tests
{
    /// <summary>
    /// 우리 채널이 아닌 손님: 맨 드라이버로 방장에 맺고 아무 바이트나 보낸다 (망가진 첫 인사, 인사 없는 연결, 너무 큰 메시지).
    /// 파이프라인의 차례만 채널과 같게 만든다 (비신뢰, 신뢰).
    /// </summary>
    internal sealed class RawPeer : IDisposable
    {
        private NetworkDriver _driver;
        private readonly NetworkPipeline _unreliable;
        private readonly NetworkPipeline _reliable;
        private readonly NetworkConnection _connection;

        public RawPeer(int port)
        {
            var settings = new NetworkSettings(Allocator.Temp);
            settings.WithNetworkConfigParameters(connectTimeoutMS: 100, maxConnectAttempts: 20);
            _driver = NetworkDriver.Create(new UDPNetworkInterface(), settings);
            _unreliable = _driver.CreatePipeline(typeof(NullPipelineStage));
            _reliable = _driver.CreatePipeline(typeof(ReliableSequencedPipelineStage));
            _driver.Bind(NetworkEndpoint.LoopbackIpv4.WithPort(0));
            _connection = _driver.Connect(NetworkEndpoint.LoopbackIpv4.WithPort((ushort)port));
        }

        public bool IsConnected { get; private set; }
        public bool IsDisconnected { get; private set; }
        public int LeftReason { get; private set; } = -1;

        /// <summary>마지막으로 받은 메시지.</summary>
        public byte[] LastData { get; private set; }

        public void Pump()
        {
            _driver.ScheduleUpdate().Complete();
            NetworkEvent.Type type;
            while ((type = _driver.PopEvent(out NetworkConnection _, out DataStreamReader reader)) != NetworkEvent.Type.Empty)
            {
                if (type == NetworkEvent.Type.Connect)
                {
                    IsConnected = true;
                }
                else if (type == NetworkEvent.Type.Disconnect)
                {
                    IsDisconnected = true;
                    LeftReason = reader.Length > 0 ? reader.ReadByte() : (int)DisconnectReason.Default;
                }
                else if (type == NetworkEvent.Type.Data)
                {
                    LastData = new byte[reader.Length];
                    reader.ReadBytes(LastData);
                }
            }
        }

        public int Send(bool isReliable, byte[] bytes)
        {
            int code = _driver.BeginSend(isReliable ? _reliable : _unreliable, _connection, out DataStreamWriter writer, bytes.Length);
            if (code != 0) return code;
            writer.WriteBytes(bytes);
            code = _driver.EndSend(writer);
            _driver.ScheduleFlushSend().Complete();
            return code;
        }

        public void Dispose()
        {
            if (!_driver.IsCreated) return;
            _driver.Disconnect(_connection);
            _driver.ScheduleUpdate().Complete();
            _driver.Dispose();
        }
    }
}
