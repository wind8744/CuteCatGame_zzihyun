using System;
using System.IO;
using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.Core;

namespace CatGames.CatMakja.AutoDuel
{
    /// <summary>
    /// 자동 대전의 입구 (M2 S5a). 이 어셈블리는 에디터와 MAKJA_AUTODUEL 을 넣어 뽑은 빌드에만 있다 (AutoDuelBuild): 배포 빌드에는 컴파일되지 않는다.
    /// 첫 씬보다 먼저 실행 인자 (DuelArgs) 를 본다. 없으면 아무 일도 없고 앱이 평소처럼 켜진다.
    /// 있으면 먼저 저장을 결과 폴더로 돌린다: 서비스를 그 폴더의 것으로 미리 올려 두어 Boot 가 실제 저장 폴더를 읽지도 쓰지도 않는다
    /// (GameServices 가 기기의 저장 폴더를 읽는 것은 SaveSystem 이 없을 때뿐이다). 그 뒤 앱은 평소처럼 Boot → Title 로 가고 러너가 이어받는다.
    /// </summary>
    public static class DuelEntry
    {
        private const string DefaultFolder = "duel";
        private const string DataPrefix = "data-";
        private const string ReportSuffix = ".duel.txt";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RunIfAsked()
        {
            DuelArgs args;
            try
            {
                args = DuelArgs.Parse(Environment.GetCommandLineArgs(), Environment.GetEnvironmentVariable(DuelArgs.EnvVariable));
            }
            catch (ArgumentException exception)
            {
                CatLog.Exception(exception);
                Application.Quit((int)DuelVerdict.Error);
                return;
            }

            if (args == null) return;
            try
            {
                Start(args);
            }
            catch (Exception exception)
            {
                CatLog.Exception(exception);
                Application.Quit((int)DuelVerdict.Error);
            }
        }

        private static void Start(DuelArgs args)
        {
            string dir = string.IsNullOrEmpty(args.OutDir) ? Path.Combine(Application.temporaryCachePath, DefaultFolder) : args.OutDir;
            Directory.CreateDirectory(dir);

            // 저장을 돌리는 것이 먼저다: 이 줄 뒤로는 어느 씬도 실제 저장 폴더를 열지 않는다
            GameServices.EnsureRegistered(Path.Combine(dir, DataPrefix + args.Tag));

            // 창이 뒤에 있어도 돈다 (여러 프로세스가 함께 뜬다). 소리는 내지 않는다: 재생의 길은 그대로 돌고 귀만 닫는다.
            Application.runInBackground = true;
            AudioListener.volume = 0f;

            var report = new DuelReport(Path.Combine(dir, args.Tag + ReportSuffix));
            var runner = new GameObject(nameof(DuelRunner)).AddComponent<DuelRunner>();
            UnityEngine.Object.DontDestroyOnLoad(runner.gameObject);
            runner.Begin(args, report);
        }
    }
}
