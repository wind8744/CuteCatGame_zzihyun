using System;
using System.Globalization;
using System.IO;
using UnityEditor;
using CatGames.CatMakja.Sim.Headless;
using CatGames.Core;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 헤드리스 밸런스 보고 (허브 §14.4): SO 의 값으로 AI 끼리 묶음 실행을 돌려 지표와 목표 범위를 글로 남긴다.
    /// 배치 모드: `-executeMethod CatGames.CatMakja.Editor.BalanceReportRunner.Run`.
    /// 환경 변수 CATMAKJA_REPORT_DIR (없으면 프로젝트의 Temp), CATMAKJA_REPORT_TURNS (없으면 300).
    /// 같은 폴더에 SO 의 값을 글로 내보낸 `tuning-from-so.ini` 도 남긴다 (Unity 밖의 묶음 실행이 읽는다).
    /// </summary>
    public static class BalanceReportRunner
    {
        private const string DirVariable = "CATMAKJA_REPORT_DIR";
        private const string TurnsVariable = "CATMAKJA_REPORT_TURNS";
        private const string DefaultDir = "Temp";
        private const string ReportName = "balance-report.md";
        private const string MapReportName = "map-report.md";
        private const string ExportName = "tuning-from-so.ini";
        private const int DefaultTurns = 300;
        private const uint Seed = 1000u;

        [MenuItem("CatGames/Makja/Balance Report")]
        public static void Run()
        {
            string dir = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(dir)) dir = DefaultDir;
            Directory.CreateDirectory(dir);

            int turns = DefaultTurns;
            string turnsText = Environment.GetEnvironmentVariable(TurnsVariable);
            if (!string.IsNullOrEmpty(turnsText)) turns = int.Parse(turnsText, CultureInfo.InvariantCulture);

            SimConfig config = MakjaDataBuilder.LoadFromAssets();
            File.WriteAllText(Path.Combine(dir, ExportName), SimConfigText.Format(config));

            BalanceReport report = BalanceReport.Run(config, turns, Seed);
            string path = Path.Combine(dir, ReportName);
            File.WriteAllText(path, report.Text);
            CatLog.Info("밸런스 보고: " + Path.GetFullPath(path) + " (범위 밖 " + report.FailedCount + " / " + report.Checks.Count + ")");

            // 코스 여덟, 변형 규칙 넷, 맵마다의 소품, 대회의 실제 대진
            MapReport maps = MapReport.Run(config, turns, Seed);
            path = Path.Combine(dir, MapReportName);
            File.WriteAllText(path, maps.Text);
            CatLog.Info("맵 보고: " + Path.GetFullPath(path) + " (범위 밖 " + maps.FailedCount + " / " + maps.Checks.Count + ")");
        }
    }
}
