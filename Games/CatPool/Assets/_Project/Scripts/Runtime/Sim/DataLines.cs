using System;
using System.Collections.Generic;
using System.Globalization;

namespace CatGames.CatPool.Sim
{
    /// <summary>데이터 글의 공통 모양: 한 줄에 하나, `#` 뒤는 주석, 낱말은 빈칸으로 가른다.</summary>
    public static class DataLines
    {
        private const char Comment = '#';

        /// <summary>주석과 빈 줄을 뺀 줄들.</summary>
        public static List<string> Read(string text)
        {
            var lines = new List<string>();
            foreach (string raw in text.Split('\n'))
            {
                int comment = raw.IndexOf(Comment);
                string line = (comment >= 0 ? raw.Substring(0, comment) : raw).Trim();
                if (line.Length > 0) lines.Add(line);
            }

            return lines;
        }

        /// <summary>한 줄의 낱말들. 첫 낱말이 그 줄의 뜻이고, 뒤에 count 개가 있어야 한다.</summary>
        public static string[] Words(string line, int count)
        {
            string[] words = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length != count + 1) throw new FormatException("'" + words[0] + "' 뒤에는 " + count + "개가 온다: " + line);
            return words;
        }

        /// <summary>줄의 첫 낱말.</summary>
        public static string Key(string line)
        {
            return line.Split((char[])null, 2, StringSplitOptions.RemoveEmptyEntries)[0];
        }

        public static double Number(string word)
        {
            return double.Parse(word, NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        public static int Whole(string word)
        {
            return int.Parse(word, NumberStyles.Integer, CultureInfo.InvariantCulture);
        }
    }
}
