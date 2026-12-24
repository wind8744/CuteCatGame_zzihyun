using System.Text;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Tests.Net;
using CatGames.Net.Transport;

namespace CatGames.CatMakja.Tests.NetTransport
{
    /// <summary>진짜 전송 위의 판이 자주 쓰는 차림과 적는 글.</summary>
    internal static class TransportBeds
    {
        /// <summary>일상 시험의 배율: 판의 한 초가 실제 0.25 초다 (60 Hz 기기가 실제로는 240 Hz 로 돈다).</summary>
        public const double DailyScale = 4.0;

        /// <summary>전송이 침묵을 끊김으로 보는 시간 (실제 밀리초). 시험이 오래 기다리지 않게 기본 (30 초) 보다 짧다.</summary>
        public const int DisconnectTimeoutMs = 2000;

        private const int ShortGoal = 150;
        private const int ShortLimitTicks = 240;
        private const double ShortMaxSeconds = 60.0;

        /// <summary>장난감 시뮬의 짧은 턴 (걷는 프레임 240 이하), 기기마다 한 자리, 60 Hz.</summary>
        public static BedOptions ShortToy(uint seed, int devices, int delay = 2)
        {
            BedOptions o = Beds.Toy(seed, devices, 8, delay);
            o.Factory = _ => new ToySimFactory { Goal = ShortGoal, LimitTicks = ShortLimitTicks };
            o.MaxSeconds = ShortMaxSeconds;
            return o;
        }

        /// <summary>끝까지 돌리고 턴 뒤의 검사 (신탁, 방장과 같음) 를 한다.</summary>
        public static NetBed Play(BedOptions options, TransportWire wire)
        {
            var bed = new NetBed(options, wire);
            bed.Run();
            bed.Verify();
            return bed;
        }

        /// <summary>세션이 본 것 (되감기, 멈춤, 묶음) 과 전송이 센 것 (소켓으로 나간 바이트) 을 글로.</summary>
        public static string Describe(BedReport report, TransportStats stats, int devices, double bedSeconds, TransportWire wire)
        {
            var t = new StringBuilder();
            t.Append(report);
            double packet = stats.PacketsSent == 0 ? 0.0 : stats.BytesSent / (double)stats.PacketsSent;
            double message = stats.MessagesSent == 0 ? 0.0 : stats.PayloadSent / (double)stats.MessagesSent;
            double perDevice = bedSeconds <= 0.0 ? 0.0 : stats.BytesSent / (devices * bedSeconds);
            t.Append("전송: 소켓으로 나간 묶음 ").Append(stats.PacketsSent).Append(" 개, 평균 ").Append(packet.ToString("F0")).Append(" 바이트 (전송과 IP·UDP 의 머리 포함), ");
            t.Append("채널에 넘긴 메시지 ").Append(stats.MessagesSent).Append(" 개, 평균 ").Append(message.ToString("F0")).Append(" 바이트\n");
            t.Append("전송: 기기 하나가 보낸 것 초당 ").Append(perDevice.ToString("F0")).Append(" 바이트 (판의 시간으로), 머리와 스스로 보낸 묶음의 몫 ");
            t.Append(stats.BytesSent == 0 ? "0" : ((stats.BytesSent - stats.PayloadSent) * 100.0 / stats.BytesSent).ToString("F0")).Append(" %, Busy ").Append(stats.Busy).Append('\n');
            if (wire != null)
            {
                t.Append("시험 프로세스가 멎어 판의 시계에서 뺀 것 ").Append(wire.Stalls).Append(" 번 ").Append(wire.StalledSeconds.ToString("F2")).Append(" 초 (실제)\n");
            }

            return t.ToString();
        }

        /// <summary>어긋남으로 접힌 세션이 있으면 그 까닭을, 없으면 null.</summary>
        public static string FindDesync(NetBed bed)
        {
            foreach (BedDevice d in bed.Devices)
            {
                foreach (BedTurn t in d.Turns)
                {
                    SessionOutcome outcome = t.Session.Outcome;
                    if (outcome != SessionOutcome.Desync && outcome != SessionOutcome.SetupMismatch) continue;
                    DesyncInfo info = t.Session.Desync;
                    return "기기 " + d.Index + " 턴 " + t.Number + " " + outcome + " (" + info.Cause + ") 프레임 " + info.Frame;
                }
            }

            return null;
        }
    }
}
