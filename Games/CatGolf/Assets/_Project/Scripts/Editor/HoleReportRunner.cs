using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using CatGames.CatGolf.Bots;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Sim;
using CatGames.Core;

namespace CatGames.CatGolf.Editor
{
    /// <summary>
    /// 홀 보고: SO 의 수치로 저장소의 홀을 봇에게 풀리고 M1 §7.4 모양의 표를 글로 남긴다. 빠른 길은 Unity 밖의 Tools/HoleRunner/run.sh 다.
    /// 배치 모드: `-executeMethod CatGames.CatGolf.Editor.HoleReportRunner.Run`.
    /// 환경 변수 CATGOLF_REPORT_DIR (없으면 프로젝트의 Temp), CATGOLF_REPORT_HOLES (쉼표로 나눈 이름의 앞부분, 없으면 전부).
    /// </summary>
    public static class HoleReportRunner
    {
        private const string DirVariable = "CATGOLF_REPORT_DIR";
        private const string HolesVariable = "CATGOLF_REPORT_HOLES";
        private const string DefaultDir = "Temp";
        private const string ReportName = "hole-report.md";

        [MenuItem("CatGames/Golf/Hole Report")]
        public static void Run()
        {
            string dir = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(dir)) dir = DefaultDir;
            Directory.CreateDirectory(dir);
            string wanted = Environment.GetEnvironmentVariable(HolesVariable);
            string[] prefixes = string.IsNullOrEmpty(wanted) ? new[] { string.Empty } : wanted.Split(',');

            ShotTuning tuning = AssetDatabase.LoadAssetAtPath<ShotTuningAsset>(GolfPaths.ShotTuning).ToTuning();
            string[] files = Directory.GetFiles(GolfPaths.HolesFolder, "*.txt");
            Array.Sort(files, StringComparer.Ordinal);
            var reports = new List<HoleReport>();
            foreach (string file in files)
            {
                string name = Path.GetFileNameWithoutExtension(file);
                if (!Array.Exists(prefixes, prefix => name.StartsWith(prefix, StringComparison.Ordinal))) continue;
                reports.Add(HoleReport.Solve(name, File.ReadAllText(file), tuning, new ReportOptions()));
            }

            string path = Path.Combine(dir, ReportName);
            File.WriteAllText(path, HoleReportText.FormatHoles(reports));
            CatLog.Info("홀 보고: " + Path.GetFullPath(path) + " (" + reports.Count + "홀)");
        }
    }
}
