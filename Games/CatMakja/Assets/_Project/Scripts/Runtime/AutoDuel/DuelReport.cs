using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace CatGames.CatMakja.AutoDuel
{
    /// <summary>
    /// 자동 대전의 결과 글. 한 줄에 한 가지 (`이름 값 이름 값 …`) 를 일이 날 때마다 파일 끝에 덧붙인다: 프로세스가 도중에 죽어도 거기까지가 남는다.
    /// 마지막 줄이 `verdict` 다. 그 줄이 없으면 끝내지 못하고 죽은 것이다. 두 프로세스의 글은 밖에서 견준다 (판마다의 `result` 줄의 해시).
    /// </summary>
    public sealed class DuelReport
    {
        /// <summary>글의 모양의 번호. 견주는 도구가 본다.</summary>
        public const int Version = 1;

        private readonly List<string> _lines = new List<string>();
        private readonly StringBuilder _line = new StringBuilder();
        private readonly string _path;

        /// <summary>path 가 없으면 파일 없이 기억에만 적는다 (시험).</summary>
        public DuelReport(string path = null)
        {
            _path = path;
            if (_path != null) File.WriteAllText(_path, string.Empty);
            Begin("duel").Add("version", Version).End();
        }

        public IReadOnlyList<string> Lines => _lines;

        /// <summary>끝났는가와 그 판정. 끝나기 전에는 Running 이다.</summary>
        public DuelVerdict Verdict { get; private set; } = DuelVerdict.Running;

        /// <summary>한 줄을 연다. Add 를 잇고 End 로 닫는다.</summary>
        public DuelReport Begin(string kind)
        {
            _line.Length = 0;
            _line.Append(kind);
            return this;
        }

        public DuelReport Add(string name, long value)
        {
            _line.Append(' ').Append(name).Append(' ').Append(value.ToString(CultureInfo.InvariantCulture));
            return this;
        }

        public DuelReport Add(string name, double value)
        {
            _line.Append(' ').Append(name).Append(' ').Append(value.ToString("0.###", CultureInfo.InvariantCulture));
            return this;
        }

        public DuelReport Add(string name, bool value)
        {
            return Add(name, value ? 1L : 0L);
        }

        /// <summary>글자 값. 빈칸은 밑줄로 바꾼다 (한 줄이 빈칸으로 나뉜다).</summary>
        public DuelReport Add(string name, string value)
        {
            _line.Append(' ').Append(name).Append(' ').Append(string.IsNullOrEmpty(value) ? "-" : value.Replace(' ', '_').Replace('\n', '_'));
            return this;
        }

        public DuelReport AddHex(string name, uint value)
        {
            _line.Append(' ').Append(name).Append(' ').Append(value.ToString("x8", CultureInfo.InvariantCulture));
            return this;
        }

        public void End()
        {
            string text = _line.ToString();
            _lines.Add(text);
            if (_path != null) File.AppendAllText(_path, text + "\n");
        }

        /// <summary>판정을 적고 닫는다. 한 번만 적힌다 (먼저 온 판정이 남는다).</summary>
        public void Close(DuelVerdict verdict, string note, double seconds)
        {
            if (Verdict != DuelVerdict.Running) return;
            if (verdict == DuelVerdict.Running) throw new ArgumentException("끝나지 않은 판정으로 닫을 수 없다", nameof(verdict));
            Verdict = verdict;
            Begin("verdict").Add("is", verdict.ToString()).Add("code", (int)verdict).Add("seconds", seconds).Add("note", note).End();
        }

        /// <summary>kind 로 시작하는 줄들 (시험과 견주는 쪽이 읽는다).</summary>
        public List<string> LinesOf(string kind)
        {
            var found = new List<string>();
            foreach (string line in _lines)
            {
                if (line.StartsWith(kind + " ", StringComparison.Ordinal)) found.Add(line);
            }

            return found;
        }

        /// <summary>한 줄에서 name 의 값. 없으면 null.</summary>
        public static string ValueOf(string line, string name)
        {
            string[] words = line.Split(' ');
            for (int i = 1; i + 1 < words.Length; i += 2)
            {
                if (words[i] == name) return words[i + 1];
            }

            return null;
        }
    }
}
