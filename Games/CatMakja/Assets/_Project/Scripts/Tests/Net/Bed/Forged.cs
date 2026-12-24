using System;
using CatGames.CatMakja.Net;
using CatGames.Net;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 세션을 거치지 않고 날것으로 보내는 메시지 (망가진 빌드, 장난, 퍼즈). 규약의 모양을 안다:
    /// 첫 바이트가 층과 종류, 비신뢰 길이면 그 뒤에 시각 머리, 경기 층이면 그 뒤에 턴 번호.
    /// </summary>
    internal static class Forged
    {
        /// <summary>신뢰 길로 갈 경기 메시지의 머리 (종류, 턴). 몸은 돌려준 것에 이어 쓴다.</summary>
        public static NetWriter Reliable(byte[] buffer, MessageKind kind, int turn)
        {
            var w = new NetWriter(buffer);
            w.Byte(Wire.Head(Wire.MatchLayer, (int)kind));
            w.Byte(turn);
            return w;
        }

        /// <summary>비신뢰 길로 갈 경기 메시지의 머리 (종류, 시각 머리, 턴). sentAt 은 보내는 기기의 시계다.</summary>
        public static NetWriter Unreliable(byte[] buffer, MessageKind kind, int turn, double sentAt)
        {
            var w = new NetWriter(buffer);
            w.Byte(Wire.Head(Wire.MatchLayer, (int)kind));
            new PeerClock().WriteHeader(ref w, sentAt);
            w.Byte(turn);
            return w;
        }

        /// <summary>방 층의 신뢰 메시지 (S6 의 방이 쓸 모양).</summary>
        public static NetWriter Room(byte[] buffer, int kind)
        {
            var w = new NetWriter(buffer);
            w.Byte(Wire.Head(Wire.RoomLayer, kind));
            return w;
        }

        /// <summary>그 기기의 채널로 곧바로 보내고 밀어낸다.</summary>
        public static NetSendResult Send(NetBed bed, int from, int to, NetDelivery delivery, ReadOnlySpan<byte> bytes)
        {
            NetSendResult result = bed.Devices[from].Channel.Send(to, delivery, bytes);
            bed.Devices[from].Channel.Flush();
            return result;
        }
    }
}
