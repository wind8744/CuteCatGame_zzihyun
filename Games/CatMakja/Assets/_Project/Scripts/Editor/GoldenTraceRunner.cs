using System;
using System.IO;
using UnityEditor;
using CatGames.Core;
using CatGames.Core.Editor;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 골든 트레이스 (M2 §3.2) 를 에디터에서 남기고, 같은 데이터를 다른 빌드에서 돌릴 iOS 시뮬레이터 빌드를 뽑는다.
    /// 배치 모드: `-executeMethod CatGames.CatMakja.Editor.GoldenTraceRunner.Run` (CATMAKJA_REPORT_DIR, 없으면 프로젝트의 Temp).
    /// 그 폴더에 데이터 글 (SO 의 값) 과 트레이스를 쓴다. 다른 빌드 (GoldenTraceEntry) 는 그 글을 받아 같은 이름의 트레이스를 쓴다.
    /// </summary>
    public static class GoldenTraceRunner
    {
        /// <summary>골든 트레이스 빌드만 켜는 스크립트 정의 (GoldenTraceEntry).</summary>
        public const string GoldenDefine = "MAKJA_GOLDEN";

        /// <summary>시뮬레이터용 골든 빌드의 Xcode 프로젝트 폴더 (프로젝트 폴더 기준). 게임의 시뮬레이터 빌드와 나눈다.</summary>
        public const string SimulatorOutput = "Builds/iOS-Golden";

        private const string DirVariable = "CATMAKJA_REPORT_DIR";
        private const string DefaultDir = "Temp";

        [MenuItem("CatGames/Makja/Golden Trace")]
        public static void Run()
        {
            string dir = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(dir)) dir = DefaultDir;
            Directory.CreateDirectory(dir);

            // 다른 빌드가 읽는 것과 같은 길 (글 → 데이터) 로 돈다. 글이 SO 와 같은 판을 내는지는 GoldenTraceTests 가 본다.
            string config = SimConfigText.Format(MakjaDataBuilder.LoadFromAssets());
            string trace = GoldenTrace.Run(SimConfigText.Parse(config));
            File.WriteAllText(Path.Combine(dir, GoldenTrace.ConfigFileName), config);
            File.WriteAllText(Path.Combine(dir, GoldenTrace.TraceFileName), trace);
            CatLog.Info("[GoldenTrace] " + Path.GetFullPath(dir) + " " + GoldenTrace.TotalOf(trace));
        }

        /// <summary>MAKJA_GOLDEN 을 넣은 iOS 시뮬레이터 Xcode 프로젝트. 정의는 이 빌드에만 들어가고 프로젝트 설정에 남지 않는다.</summary>
        [MenuItem("CatGames/Makja/Build iOS Golden (Simulator)")]
        public static void BuildIosSimulator()
        {
            IosPlayerBuild.Build(iOSSdkVersion.SimulatorSDK, SimulatorOutput, ProjectSetup.GameScenes(), new[] { GoldenDefine });
        }
    }
}
