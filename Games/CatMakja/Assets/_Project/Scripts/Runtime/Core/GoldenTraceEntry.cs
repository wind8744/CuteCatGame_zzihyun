#if MAKJA_GOLDEN
using System;
using System.IO;
using UnityEngine;
using CatGames.Core;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Core
{
    /// <summary>
    /// 골든 트레이스 빌드의 입구 (M2 §3.2). MAKJA_GOLDEN 을 넣어 뽑은 빌드에만 있다 (에디터의 GoldenTraceRunner.BuildIosSimulator).
    /// 첫 씬보다 먼저, 폴더에 데이터 글 (GoldenTrace.ConfigFileName) 이 있으면 그 데이터로 트레이스를 돌려 GoldenTrace.TraceFileName 에 쓰고 끝낸다.
    /// 폴더는 `-makjaGoldenDir <폴더>` 인자, 없으면 Application.temporaryCachePath (iOS 시뮬레이터는 앱 컨테이너의 Library/Caches).
    /// </summary>
    public static class GoldenTraceEntry
    {
        private const string DirArgument = "-makjaGoldenDir";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RunIfAsked()
        {
            string dir = DirFromArguments() ?? Application.temporaryCachePath;
            string configPath = Path.Combine(dir, GoldenTrace.ConfigFileName);
            if (!File.Exists(configPath)) return;
            try
            {
                string trace = GoldenTrace.Run(SimConfigText.Parse(File.ReadAllText(configPath)));
                File.WriteAllText(Path.Combine(dir, GoldenTrace.TraceFileName), trace);
                CatLog.Info("[GoldenTrace] " + Application.platform + " " + GoldenTrace.TotalOf(trace));
            }
            catch (Exception e)
            {
                CatLog.Exception(e);
            }

            Application.Quit();
        }

        private static string DirFromArguments()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
            {
                if (args[i] == DirArgument) return args[i + 1];
            }

            return null;
        }
    }
}
#endif
