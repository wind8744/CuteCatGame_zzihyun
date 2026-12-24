using System;
using System.Globalization;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Bots
{
    /// <summary>검증 도장: 봇이 푼 홀의 글과 그때 수치의 해시 (허브 §16.2). 배치의 숫자 하나, 수치 하나만 달라도 달라진다.</summary>
    public static class HoleStamp
    {
        // 재는 법을 바꿔 모든 홀을 다시 풀어야 할 때 올린다. 기준만 바꾸면 적힌 값으로 다시 판정하므로 올리지 않는다.
        private const long Version = 3;
        private const char Comment = '#';
        private const string Prefix = "0x";

        /// <summary>
        /// 홀의 글과 수치의 글로 도장을 만든다. 주석(이름, 정하는 것)과 빈칸의 수는 배치가 아니므로 세지 않는다:
        /// 이름을 다듬었다고 홀을 다시 풀지 않는다.
        /// </summary>
        public static string Of(string holeText, string tuningText)
        {
            var hash = new StateHash();
            hash.Add(Version);
            AddLines(ref hash, holeText);
            AddLines(ref hash, tuningText);
            return Prefix + hash.Value.ToString("X16", CultureInfo.InvariantCulture);
        }

        private static void AddLines(ref StateHash hash, string text)
        {
            foreach (string raw in text.Split('\n'))
            {
                int comment = raw.IndexOf(Comment);
                string line = comment >= 0 ? raw.Substring(0, comment) : raw;
                string[] words = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length == 0) continue;
                foreach (string word in words)
                {
                    foreach (char letter in word) hash.Add((long)letter);
                    hash.Add((long)' ');
                }

                hash.Add((long)'\n');
            }

            hash.Add(0L);
        }
    }
}
