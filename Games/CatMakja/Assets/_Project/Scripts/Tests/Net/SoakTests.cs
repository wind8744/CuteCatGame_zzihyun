using System;
using System.IO;
using System.Text;
using NUnit.Framework;
using CatGames.CatMakja.Net;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 담금 (M2 검토 5.2): 씨앗으로 정해지는 넓은 일정을 많이 돌린다. 판이 갱신마다 불변식을, 턴 뒤에 신탁 (입력 기록만으로 다시 돈 것) 과의
    /// 같음을 본다. 어긋남 (Desync, SetupMismatch) 은 한 번도 없어야 한다. 평소에는 짧게, CATMAKJA_NET_SOAK=1 이면 수천 판이다.
    /// 일정에는 기기마다 다른 수치, 턴 중에 늘어나는 작은 입력 기록, 한 채널에 잇단 두 턴이 섞인다.
    /// 잰 숫자는 net-soak-*.txt 에 남긴다.
    /// </summary>
    public sealed class SoakTests
    {
        private const int ToyDaily = 120;
        private const int ToyLong = 3000;
        private const int RealDaily = 4;
        private const int RealLong = 150;
        private const float RealDailySeconds = 12f;
        private const int MaxMessages = 5;

        [Test]
        public void ToySim_WideSchedules_NeverDiverge([Values(false, true)] bool harsh)
        {
            int count = NetNotes.IsLongSoak ? ToyLong : ToyDaily;

            Soak("toy" + (harsh ? "-harsh" : string.Empty), count, seed => BedOptions.Random(seed, harsh));
        }

        [Test]
        public void RealSim_WideSchedules_NeverDiverge([Values(false, true)] bool harsh)
        {
            // 평소에는 턴의 제한 시간을 줄여 빨리 끝낸다. 긴 담금은 게임의 값 그대로다.
            string text = File.ReadAllText(RealBed.StartValuesPath);
            bool isLong = NetNotes.IsLongSoak;

            Soak("real" + (harsh ? "-harsh" : string.Empty), isLong ? RealLong : RealDaily, seed =>
            {
                BedOptions o = BedOptions.Random(seed, harsh);
                RealBed.Apply(o, seed, text, isLong ? 0f : RealDailySeconds);
                if (!isLong) o.CheckPredictionEvery = 4;
                return o;
            });
        }

        private static void Soak(string name, int count, Func<uint, BedOptions> schedule)
        {
            var report = new BedReport();
            var outcomes = new int[Enum.GetValues(typeof(SessionOutcome)).Length];
            var failures = new StringBuilder();
            int failed = 0;
            for (uint seed = 1; seed <= count; seed++)
            {
                var bed = new NetBed(schedule(seed));
                try
                {
                    bed.Run();
                    bed.Verify();
                    foreach (BedDevice d in bed.Devices)
                    {
                        foreach (BedTurn t in d.Turns)
                        {
                            SessionOutcome outcome = t.Session.Outcome;
                            outcomes[(int)outcome]++;
                            if (outcome == SessionOutcome.Desync || outcome == SessionOutcome.SetupMismatch)
                            {
                                // 기한으로 접은 것 (Stalled) 도 여기 걸린다: 정상인 일정에서 마지막 그물이 닿으면 안 된다
                                DesyncInfo info = t.Session.Desync;
                                throw new BedException("어긋남이 잡혔다: 기기 " + d.Index + " 턴 " + t.Number + " " + outcome + " (" + info.Cause + ") 프레임 " + info.Frame);
                            }
                        }
                    }

                    report.Add(bed);
                }
                catch (Exception e)
                {
                    failed++;
                    if (failed <= MaxMessages) failures.Append("씨앗 ").Append(seed).Append(": ").Append(e.Message).Append('\n').Append(bed.Dump()).Append('\n');
                }
            }

            var notes = new StringBuilder();
            notes.Append(name).Append(": ").Append(count).Append(" 판, 실패 ").Append(failed).Append("\n결과:");
            for (int i = 0; i < outcomes.Length; i++)
            {
                if (outcomes[i] > 0) notes.Append(' ').Append((SessionOutcome)i).Append('=').Append(outcomes[i]);
            }

            notes.Append('\n').Append(report);
            NetNotes.Write("soak-" + name, notes.ToString());
            Assert.AreEqual(0, failed, failures.ToString());
            Assert.Greater(outcomes[(int)SessionOutcome.Finished], count / 2, "끝까지 간 세션이 너무 적다: 일정이 턴을 돌리지 못한다\n" + notes);
            Assert.Greater(report.Rollbacks, count, "되감기가 거의 없다: 일정이 예측을 시험하지 못한다\n" + notes);
        }
    }
}
