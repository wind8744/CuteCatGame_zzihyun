using System;
using System.Collections.Generic;
using System.Text;

namespace CatGames.CatGolf.Bots
{
    /// <summary>검증 도장의 글 (Editor/Data/HoleStamps.txt): 홀마다 `이름 도장 # 잰 값` 한 줄. 실행기의 stamp 가 쓰고 빌더와 테스트가 읽는다.</summary>
    public sealed class StampBook
    {
        private const char Comment = '#';
        private const string Header =
            "# 검증 도장. 손으로 고치지 않는다: Tools/HoleRunner/run.sh stamp 가 바뀐 홀만 다시 풀어 쓴다.\n"
            + "# 이름 도장 # 파, 한 수 (전문/사람/초보 %), 덮치기 없는 사람 %, 보이는 봇이 파+1 안에 끝낸 판 %, 봇이 못 끝낸 판 (600 가운데)\n";

        private readonly SortedDictionary<string, string> _stamps = new SortedDictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _notes = new Dictionary<string, string>();

        public int Count => _stamps.Count;
        public IEnumerable<string> Names => _stamps.Keys;

        public static StampBook Parse(string text)
        {
            var book = new StampBook();
            foreach (string raw in text.Split('\n'))
            {
                int comment = raw.IndexOf(Comment);
                string line = (comment >= 0 ? raw.Substring(0, comment) : raw).Trim();
                if (line.Length == 0) continue;
                string[] words = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length != 2) throw new FormatException("도장 줄은 이름과 도장이다: " + line);
                book.Set(words[0], words[1], comment >= 0 ? raw.Substring(comment + 1).Trim() : string.Empty);
            }

            return book;
        }

        /// <summary>그 홀의 도장이 이것인가. 도장이 없어도 아니다.</summary>
        public bool Has(string name, string stamp)
        {
            return _stamps.TryGetValue(name, out string kept) && kept == stamp;
        }

        public void Set(string name, string stamp, string note)
        {
            _stamps[name] = stamp;
            _notes[name] = note;
        }

        public void Remove(string name)
        {
            _stamps.Remove(name);
            _notes.Remove(name);
        }

        public string Format()
        {
            var text = new StringBuilder(Header);
            foreach (KeyValuePair<string, string> stamp in _stamps)
            {
                text.Append(stamp.Key).Append(' ').Append(stamp.Value).Append(" # ").Append(_notes[stamp.Key]).Append('\n');
            }

            return text.ToString();
        }
    }
}
