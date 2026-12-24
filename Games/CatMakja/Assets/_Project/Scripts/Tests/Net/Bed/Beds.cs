using CatGames.CatMakja.Net;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>시험이 자주 쓰는 판의 차림.</summary>
    internal static class Beds
    {
        /// <summary>장난감 시뮬, 기기마다 한 자리, 무난한 링크 (30 ± 5 ms), 60 Hz, 시작이 조금씩 어긋난 기기.</summary>
        public static BedOptions Toy(uint seed, int devices, int window = 8, int delay = 2)
        {
            var o = new BedOptions { Seed = seed, Devices = devices, SeatCount = devices < 2 ? 2 : devices, Delay = delay };
            for (int i = 0; i < BedOptions.MaxDevices; i++)
            {
                o.Owners[i] = i < devices ? i : -1;
                o.Links[i] = FakeLinkProfile.Lossy(0.03, 0.005, 0.0);
                o.Profiles[i] = new FakeDeviceProfile { Hz = 60.0, StartSkew = 0.07 * i };
            }

            o.Tune = (t, _) => t.Window = window;
            return o;
        }

        /// <summary>끝까지 돌리고 턴 뒤의 검사를 한다.</summary>
        public static NetBed Play(BedOptions options)
        {
            var bed = new NetBed(options);
            bed.Run();
            bed.Verify();
            return bed;
        }

        public static SessionOutcome Outcome(NetBed bed, int device)
        {
            return bed.Devices[device].Session.Outcome;
        }
    }
}
