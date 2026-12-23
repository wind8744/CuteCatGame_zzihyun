using System;
using System.Collections.Generic;
using System.Text;

namespace CatGames.CatGolf.Bots
{
    /// <summary>
    /// 검증 도장의 글 (Editor/Data 의 HoleStamps.txt, DailyStamps.txt): 홀마다 `이름 도장 잰 값…` 한 줄. 실행기의 stamp 가 쓰고, 빌더와 테스트가 읽어
    /// 도장이 맞는지와 잰 값이 합격 기준 안인지(HoleVerdict)를 본다.
    /// </summary>
    public sealed class StampBook
    {
        private const char Comment = '#';
        private const string Header =
            "# 검증 도장. 손으로 고치지 않는다: Tools/HoleRunner/run.sh stamp 가 바뀐 홀만 다시 풀어 쓴다.\n"
            + "# 이름 도장 잰 값… (뜻은 Editor/Bots/HoleScore.cs, 기준은 HoleVerdict.cs. 비율은 %)\n";

        private readonly SortedDictionary<string, Entry> _entries = new SortedDictionary<string, Entry>(StringComparer.Ordinal);

        public int Count => _entries.Count;
        public IEnumerable<string> Names => _entries.Keys;

        public static StampBook Parse(string text)
        {
            var book = new StampBook();
            foreach (string raw in text.Split('\n'))
            {
                int comment = raw.IndexOf(Comment);
                string line = (comment >= 0 ? raw.Substring(0, comment) : raw).Trim();
                if (line.Length == 0) continue;
                string[] words = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length < 2) throw new FormatException("도장 줄은 이름, 도장, 잰 값이다: " + line);
                book.Set(words[0], words[1], HoleScore.Parse(new ArraySegment<string>(words, 2, words.Length - 2)));
            }

            return book;
        }

        /// <summary>그 홀의 도장이 이것인가. 도장이 없어도 아니다.</summary>
        public bool Has(string name, string stamp)
        {
            return _entries.TryGetValue(name, out Entry kept) && kept.Stamp == stamp;
        }

        /// <summary>도장과 함께 적힌 잰 값. 도장이 없으면 null 이다.</summary>
        public HoleScore ScoreOf(string name)
        {
            return _entries.TryGetValue(name, out Entry kept) ? kept.Score : null;
        }

        public void Set(string name, string stamp, HoleScore score)
        {
            _entries[name] = new Entry(stamp, score);
        }

        public void Remove(string name)
        {
            _entries.Remove(name);
        }

        public string Format()
        {
            var text = new StringBuilder(Header);
            foreach (KeyValuePair<string, Entry> entry in _entries)
            {
                text.Append(entry.Key).Append(' ').Append(entry.Value.Stamp).Append(' ').Append(entry.Value.Score.Format()).Append('\n');
            }

            return text.ToString();
        }

        private readonly struct Entry
        {
            public Entry(string stamp, HoleScore score)
            {
                Stamp = stamp;
                Score = score;
            }

            public string Stamp { get; }
            public HoleScore Score { get; }
        }
    }
}
