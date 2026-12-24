using System;
using System.IO;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 시험이 잰 숫자를 글로 남긴다 (되감기 깊이, 멈춤, 시계, 비용). 시험 결과 폴더 (CATGAMES_TEST_OUT) 가 있으면 거기, 없으면 임시 폴더다.
    /// 저장소와 게임의 저장 폴더에는 쓰지 않는다.
    /// </summary>
    internal static class NetNotes
    {
        /// <summary>긴 담금을 돌리는가. 켜기: 환경 변수 CATMAKJA_NET_SOAK=1 (평소에는 같은 시험을 짧게 돈다).</summary>
        public static bool IsLongSoak => Environment.GetEnvironmentVariable("CATMAKJA_NET_SOAK") == "1";

        public static string Write(string name, string text)
        {
            string folder = Environment.GetEnvironmentVariable("CATGAMES_TEST_OUT");
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) folder = Path.GetTempPath();
            string path = Path.Combine(folder, "net-" + name + ".txt");
            File.WriteAllText(path, text);
            return path;
        }
    }
}
