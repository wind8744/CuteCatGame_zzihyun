using System;
using System.Collections.Generic;
using System.Text;

namespace CatGames.CatPool.UI
{
    /// <summary>받은 라이선스 파일을 폰에서 읽을 장으로 나눈다. 낱말은 하나도 바꾸지 않는다: 문단 가운데에서 끊긴 줄을 잇고, 금으로 그은 줄과 굵은 글씨 표시만 뺀다.</summary>
    internal static class LicenseText
    {
        // 글자 하나가 꼭짓점 넷이라, 한 장이 이보다 길면 글자의 메시 하나에 다 담기지 않는다
        private const int MostLetters = 6000;

        // 이보다 긴 줄은 문단의 가운데에서 끊긴 것이고, 짧은 줄은 제목이거나 문단의 끝이다
        private const int WrappedLength = 60;
        private const char Rule = '-';
        private const string Bold = "**";
        private const string Gap = "\n\n";

        public static List<string> Split(string file)
        {
            var pages = new List<string>();
            var page = new StringBuilder();
            foreach (string paragraph in Join(file).Split(new[] { Gap }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (page.Length > 0 && page.Length + Gap.Length + paragraph.Length > MostLetters)
                {
                    pages.Add(page.ToString());
                    page.Clear();
                }

                if (page.Length > 0) page.Append(Gap);
                page.Append(paragraph.Trim('\n'));
            }

            if (page.Length > 0) pages.Add(page.ToString());
            return pages;
        }

        private static string Join(string file)
        {
            var all = new StringBuilder(file.Length);
            string[] lines = file.Replace("\r", string.Empty).Replace(Bold, string.Empty).Trim().Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].TrimEnd();
                if (line.Length > 0 && line.Trim(Rule).Length == 0) line = string.Empty;
                bool isWrapped = line.Length >= WrappedLength && i + 1 < lines.Length && lines[i + 1].Trim().Length > 0;
                all.Append(line).Append(isWrapped ? ' ' : '\n');
            }

            return all.ToString();
        }
    }
}
