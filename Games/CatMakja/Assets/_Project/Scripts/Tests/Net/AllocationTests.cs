using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using CatGames.CatMakja.Net;
using CatGames.Net.TestSupport;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 꾸준한 상태의 할당 0 (불변식 10): 받기, 입력 찍기, 확정 걷기, 되감아 다시 돌기, 사건 장부, 묶음 보내기가 프레임마다 돈다.
    /// 손실과 흔들림이 있는 링크라 재는 동안에도 되감기가 계속 일어난다.
    /// </summary>
    public sealed class AllocationTests
    {
        private const int WarmUpdates = 600;
        private const int MeasuredUpdates = 300;

        [Test]
        public void SteadyState_ToySim_AllocatesNothing([Values(2, 4)] int devices)
        {
            BedOptions o = Options(devices);
            o.Factory = _ => new ToySimFactory { Goal = 1000000, LimitTicks = 100000 };

            AssertNoAllocation(new LeanRoom(o), devices);
        }

        [Test]
        public void SteadyState_RealSim_AllocatesNothing([Values(2, 4)] int devices)
        {
            BedOptions o = Options(devices);
            RealBed.Apply(o, 5, System.IO.File.ReadAllText(RealBed.StartValuesPath), 0f);
            o.Challenge = null;

            AssertNoAllocation(new LeanRoom(o), devices);
        }

        private static BedOptions Options(int devices)
        {
            BedOptions o = Beds.Toy(5, devices, 8, 1);
            o.WithLinks(FakeLinkProfile.Lossy(0.05, 0.02, 0.03));
            return o;
        }

        private static void AssertNoAllocation(LeanRoom room, int devices)
        {
            room.Update(WarmUpdates * devices);
            long rollbacksBefore = Rollbacks(room);
            int updates = MeasuredUpdates * devices;

            TestDelegate run = () => room.Update(updates);

            Assert.That(run, Is.Not.AllocatingGCMemory());

            Assert.IsTrue(room.IsEveryoneRunning, "재는 동안 턴이 끝났다: 꾸준한 상태를 재지 못했다");
            Assert.Greater(Rollbacks(room) - rollbacksBefore, 20, "재는 동안 되감기가 거의 없었다");
        }

        private static long Rollbacks(LeanRoom room)
        {
            long sum = 0;
            foreach (RollbackSession s in room.Sessions)
            {
                sum += s.Stats.Rollbacks;
            }

            return sum;
        }
    }
}
