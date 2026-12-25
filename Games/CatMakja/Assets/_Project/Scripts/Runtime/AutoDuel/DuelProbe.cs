using System;
using System.Diagnostics;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.AutoDuel
{
    /// <summary>
    /// 이 빌드의 결정성과 롤백 비용을 잰다 (M2 검토 3.2: 배포 부류인 IL2CPP 에서 한 번). 골든 트레이스의 판들을 돌며
    /// (가) 프레임마다 저장 → 걸음 → 되돌림 → 걸음의 바이트가 같은지, (나) 여덟 프레임을 되감아 다시 걸은 바이트가 같은지 보고,
    /// (다) 복사 (쓰기 + 읽기), 해시, 여덟 프레임 다시 돌기의 시간을 잰다. 골든 트레이스의 전체 해시도 적는다 (같은 부류의 기기끼리 같아야 한다).
    /// </summary>
    public static class DuelProbe
    {
        private const int RewindFrames = 8;
        private const double NsPerMs = 1e6;
        private const double UsPerMs = 1e3;

        /// <summary>재고 결과 글에 적는다. 되돌린 세계가 다르면 ProbeMismatch, 아니면 Pass 다.</summary>
        public static DuelVerdict Run(SimConfig config, DuelReport report)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (report == null) throw new ArgumentNullException(nameof(report));

            var watch = Stopwatch.StartNew();
            string trace = GoldenTrace.Run(config);
            watch.Stop();
            report.Begin("golden").Add("version", GoldenTrace.Version).Add("total", GoldenTrace.TotalOf(trace)).Add("turns", GoldenTrace.TurnCount(config))
                .Add("fuses", FloatProbe.FusesMultiplyAdd()).Add("widens", FloatProbe.WidensIntermediates()).Add("ms", watch.Elapsed.TotalMilliseconds).End();

            var before = new StateBuffer();
            var after = new StateBuffer();
            var again = new StateBuffer();
            long frames = 0;
            long rewinds = 0;
            long mismatches = 0;
            int largest = 0;
            double copyMs = 0.0;
            double hashMs = 0.0;
            double stepMs = 0.0;
            double rewindMs = 0.0;
            for (int turn = 0; turn < GoldenTrace.TurnCount(config); turn++)
            {
                // (가) 한 프레임씩: 되돌려 다시 걸은 것이 처음 걸은 것과 같다
                TurnRunner runner = GoldenTrace.Arrange(config, turn, out uint seed);
                runner.Begin(seed, null);
                bool isRunning = true;
                while (isRunning)
                {
                    watch.Restart();
                    SimState.Save(runner, before);
                    watch.Stop();
                    copyMs += watch.Elapsed.TotalMilliseconds;

                    watch.Restart();
                    runner.Step();
                    watch.Stop();
                    stepMs += watch.Elapsed.TotalMilliseconds;
                    SimState.Save(runner, after);

                    watch.Restart();
                    uint hash = SimState.Hash(runner);
                    watch.Stop();
                    hashMs += watch.Elapsed.TotalMilliseconds;

                    watch.Restart();
                    SimState.Load(runner, before);
                    watch.Stop();
                    copyMs += watch.Elapsed.TotalMilliseconds;

                    isRunning = runner.Step();
                    SimState.Save(runner, again);
                    if (!again.SameAs(after) || SimState.Hash(runner) != hash) mismatches++;
                    if (after.Length > largest) largest = after.Length;
                    frames++;
                }

                // (나) 여덟 프레임씩: 되감아 다시 걸은 끝이 처음 걸은 끝과 같다
                runner = GoldenTrace.Arrange(config, turn, out seed);
                runner.Begin(seed, null);
                isRunning = true;
                while (isRunning)
                {
                    SimState.Save(runner, before);
                    int walked = 0;
                    while (isRunning && walked < RewindFrames)
                    {
                        isRunning = runner.Step();
                        walked++;
                    }

                    SimState.Save(runner, after);
                    watch.Restart();
                    SimState.Load(runner, before);
                    for (int i = 0; i < walked; i++) runner.Step();
                    watch.Stop();
                    if (walked == RewindFrames)
                    {
                        rewindMs += watch.Elapsed.TotalMilliseconds;
                        rewinds++;
                    }

                    SimState.Save(runner, again);
                    if (!again.SameAs(after)) mismatches++;
                }
            }

            // 복사는 프레임마다 쓰기 한 번과 읽기 한 번을 쟀다
            report.Begin("synctest").Add("frames", frames).Add("rewinds", rewinds).Add("mismatches", mismatches).Add("stateBytes", largest)
                .Add("copyUs", frames > 0 ? copyMs * UsPerMs / frames : 0.0)
                .Add("hashUs", frames > 0 ? hashMs * UsPerMs / frames : 0.0)
                .Add("stepNs", frames > 0 ? stepMs * NsPerMs / frames : 0.0)
                .Add("rewind8Us", rewinds > 0 ? rewindMs * UsPerMs / rewinds : 0.0).End();
            return mismatches == 0 ? DuelVerdict.Pass : DuelVerdict.ProbeMismatch;
        }
    }
}
