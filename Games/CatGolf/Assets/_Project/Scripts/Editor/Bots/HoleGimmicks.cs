using System;
using System.Collections.Generic;
using System.Text;

namespace CatGames.CatGolf.Bots
{
    /// <summary>
    /// 홀의 글에서 장치를 하나씩 뺀다. 장치는 벽과 티와 컵이 아닌 모든 것과 낮은 벽이고, 같은 종류는 한꺼번에 뺀다.
    /// 둘을 함께 빼면 하나가 노는 것을 놓치므로 종류마다 따로 빼 본다 (허브 §17.2).
    /// </summary>
    public static class HoleGimmicks
    {
        /// <summary>낮은 벽과 낮은 덩이를 부르는 이름.</summary>
        public const string LowWall = "low";

        private const string GimmickMark = "!";
        private const string StandInMark = "?";
        private const char Comment = '#';
        private static string[] Kinds => new[] { "nabi", "kkami", "mochi", "water", "sand", "slope", "sun", "nip", "foil", "tele" };

        /// <summary>글에 있는 장치의 이름. 처음 나온 차례다.</summary>
        public static List<string> Of(string text)
        {
            var found = new List<string>();
            foreach (Statement line in Read(text))
            {
                if (line.Mark != StandInMark && line.Gimmick != null && !found.Contains(line.Gimmick)) found.Add(line.Gimmick);
            }

            return found;
        }

        /// <summary>그 장치를 뺀 글. 뺀 것이 `!` 줄이면 `?` 줄이 그 자리에 들어온다: 낮은 벽은 치우는 대신 높아진다.</summary>
        public static string Without(string text, string gimmick)
        {
            List<Statement> lines = Read(text);
            bool isReplaced = lines.Exists(line => line.Mark == GimmickMark && line.Gimmick == gimmick);
            var rest = new StringBuilder();
            foreach (Statement line in lines)
            {
                bool isKept = line.Mark == StandInMark ? isReplaced : line.Gimmick != gimmick;
                if (isKept) rest.Append(line.Body).Append('\n');
            }

            return rest.ToString();
        }

        private static List<Statement> Read(string text)
        {
            var lines = new List<Statement>();
            foreach (string raw in text.Split('\n'))
            {
                int comment = raw.IndexOf(Comment);
                foreach (string part in (comment >= 0 ? raw.Substring(0, comment) : raw).Split('/'))
                {
                    string[] words = part.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                    if (words.Length > 0) lines.Add(new Statement(words));
                }
            }

            return lines;
        }

        private readonly struct Statement
        {
            public Statement(string[] words)
            {
                int first = words[0] == GimmickMark || words[0] == StandInMark ? 1 : 0;
                Mark = first > 0 ? words[0] : null;
                Body = string.Join(" ", words, first, words.Length - first);
                string kind = words.Length > first ? words[first] : null;
                bool isLow = (kind == "wall" || kind == "box") && words.Length > first + 1 && words[first + 1] == LowWall;
                Gimmick = isLow ? LowWall : Array.IndexOf(Kinds, kind) >= 0 ? kind : null;
            }

            public string Mark { get; }
            public string Body { get; }

            /// <summary>장치의 이름. 장치가 아니면 null 이다.</summary>
            public string Gimmick { get; }
        }
    }
}
