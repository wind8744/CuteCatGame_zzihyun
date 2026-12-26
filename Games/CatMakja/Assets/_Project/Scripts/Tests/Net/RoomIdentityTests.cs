using System.Diagnostics;
using System.IO;
using NUnit.Framework;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 방에 들어올 때 견주는 것 (M2 검토 3.1, 7.3): 시뮬 데이터의 지문과 결정성 부류의 열쇠. 같은 데이터를 따로 읽은 두 기기는 같고,
    /// 수치 하나만 달라도 다르다. 빌드 번호는 지문에 섞이지 않는다 (어느 쪽이 업데이트할지 알리는 데만 쓴다).
    /// </summary>
    public sealed class RoomIdentityTests
    {
        [Test]
        public void Measure_OnTwoCopiesOfTheSameData_IsTheSame()
        {
            string text = File.ReadAllText(RealBed.StartValuesPath);
            var watch = Stopwatch.StartNew();
            RoomIdentity a = RoomIdentity.Measure(RealBed.Config(text, 0f), RealBed.Feel(), 12);
            double ms = watch.Elapsed.TotalMilliseconds;
            RoomIdentity b = RoomIdentity.Measure(RealBed.Config(text, 0f), RealBed.Feel(), 15);

            TestContext.WriteLine("[room-identity] 재는 데 " + ms.ToString("0") + " ms (에디터, 골든 판 한 번), 지문 " + a.SimPrint.ToString("x8") + " 부류 " + a.FloatClass.ToString("x8"));
            Assert.AreEqual(a.SimPrint, b.SimPrint);
            Assert.AreEqual(a.FloatClass, b.FloatClass);
            Assert.AreEqual(12, a.Build);
            Assert.AreEqual(15, b.Build);
            Assert.AreNotEqual(0u, a.SimPrint);
            Assert.AreNotEqual(0u, a.FloatClass);
        }

        [Test]
        public void Measure_SeesOneChangedNumber()
        {
            string text = File.ReadAllText(RealBed.StartValuesPath);
            RoomIdentity clean = RoomIdentity.Measure(RealBed.Config(text, 0f), RealBed.Feel(), 1);

            SimConfig tuned = RealBed.Config(text, 0f);
            tuned.Tuning.TimeLimit += 1f;
            RoomIdentity data = RoomIdentity.Measure(tuned, RealBed.Feel(), 1);
            FeelTuning feel = RealBed.Feel();
            feel.SlowScale += 0.01f;
            RoomIdentity felt = RoomIdentity.Measure(RealBed.Config(text, 0f), feel, 1);

            Assert.AreNotEqual(clean.SimPrint, data.SimPrint, "시뮬의 수치");
            Assert.AreNotEqual(clean.SimPrint, felt.SimPrint, "느낌 값 (히트스톱과 슬로모션도 판의 시간을 만진다)");
            Assert.AreEqual(clean.FloatClass, felt.FloatClass, "부류의 열쇠는 이 기기가 실제로 돌린 판에서 나온다");
        }

        [Test]
        public void Limits_Print_SeesEveryList()
        {
            uint clean = RoomBed.Limits().Print();

            Assert.AreEqual(clean, RoomBed.Limits().Print());
            Assert.AreNotEqual(clean, new RoomLimits(new[] { 0, 2, 4 }, 3, 3, 3, 1, ItemKind.Yarn, ItemKind.None, 0).Print(), "코스의 수");
            Assert.AreNotEqual(clean, new RoomLimits(new[] { 0, 2, 4, 7 }, 3, 3, 3, 1, ItemKind.Yarn, ItemKind.None, 0).Print(), "코스의 번호");
            Assert.AreNotEqual(clean, new RoomLimits(new[] { 0, 2, 4, 6 }, 4, 3, 3, 1, ItemKind.Yarn, ItemKind.None, 0).Print(), "고양이");
            Assert.AreNotEqual(clean, new RoomLimits(new[] { 0, 2, 4, 6 }, 3, 4, 3, 1, ItemKind.Yarn, ItemKind.None, 0).Print(), "털");
            Assert.AreNotEqual(clean, new RoomLimits(new[] { 0, 2, 4, 6 }, 3, 3, 4, 1, ItemKind.Yarn, ItemKind.None, 0).Print(), "수준의 수");
            Assert.AreNotEqual(clean, new RoomLimits(new[] { 0, 2, 4, 6 }, 3, 3, 3, 2, ItemKind.Yarn, ItemKind.None, 0).Print(), "AI 의 수준");
            Assert.AreNotEqual(clean, new RoomLimits(new[] { 0, 2, 4, 6 }, 3, 3, 3, 1, ItemKind.Yarn, ItemKind.None, 2).Print(), "협동의 순한 수준");
            Assert.AreNotEqual(clean, new RoomLimits(new[] { 0, 2, 4, 6 }, 3, 3, 3, 1, ItemKind.Box, ItemKind.None, 0).Print(), "들고 가는 소품");
            Assert.AreNotEqual(clean, new RoomLimits(new[] { 0, 2, 4, 6 }, 3, 3, 3, 1, ItemKind.Yarn, ItemKind.Yarn, 0).Print(), "짝꿍의 소품");
        }
    }
}
