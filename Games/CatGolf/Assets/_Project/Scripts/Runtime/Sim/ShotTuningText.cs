using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;

namespace CatGames.CatGolf.Sim
{
    /// <summary>`이름 = 값` 줄로 적은 수치를 읽는다. SO 의 시작값과 Unity 밖의 실행기가 같은 글을 쓴다.</summary>
    public static class ShotTuningText
    {
        private const char Comment = '#';
        private const char Separator = '=';

        /// <summary>글을 읽어 한 벌을 만든다. 모르는 이름, 빠진 값은 예외다.</summary>
        public static ShotTuning Parse(string text)
        {
            var tuning = new ShotTuning();
            var missing = new List<string>();
            foreach (PropertyInfo property in typeof(ShotTuning).GetProperties()) missing.Add(property.Name);

            foreach (string raw in text.Split('\n'))
            {
                int comment = raw.IndexOf(Comment);
                string line = (comment >= 0 ? raw.Substring(0, comment) : raw).Trim();
                if (line.Length == 0) continue;
                int split = line.IndexOf(Separator);
                if (split < 0) throw new FormatException("수치 줄에 = 이 없다: " + line);
                string name = line.Substring(0, split).Trim();
                PropertyInfo target = typeof(ShotTuning).GetProperty(name) ?? throw new FormatException("모르는 수치: " + name);
                target.SetValue(tuning, double.Parse(line.Substring(split + 1), NumberStyles.Float, CultureInfo.InvariantCulture));
                missing.Remove(name);
            }

            if (missing.Count > 0) throw new FormatException("빠진 수치: " + string.Join(", ", missing));
            return tuning;
        }
    }
}
