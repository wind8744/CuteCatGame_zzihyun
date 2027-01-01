using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;

namespace CatGames.CatPool.Sim
{
    /// <summary>`이름 = 값` 줄로 적은 옆 당구대의 수치를 읽는다 (PoolTuningText 와 같은 꼴). 게임은 SO 를 읽고 이것을 부르지 않는다.</summary>
    public static class CaromTuningText
    {
        private const char Separator = '=';

        /// <summary>글을 읽어 한 벌을 만든다. 모르는 이름, 빠진 값은 예외다.</summary>
        public static CaromTuning Parse(string text)
        {
            var tuning = new CaromTuning();
            var missing = new List<string>();
            foreach (PropertyInfo property in typeof(CaromTuning).GetProperties()) missing.Add(property.Name);

            foreach (string line in DataLines.Read(text))
            {
                int split = line.IndexOf(Separator);
                if (split < 0) throw new FormatException("수치 줄에 = 이 없다: " + line);
                string name = line.Substring(0, split).Trim();
                PropertyInfo target = typeof(CaromTuning).GetProperty(name) ?? throw new FormatException("모르는 수치: " + name);
                if (!missing.Remove(name)) throw new FormatException("두 번 적힌 수치: " + name);
                target.SetValue(tuning, double.Parse(line.Substring(split + 1), NumberStyles.Float, CultureInfo.InvariantCulture));
            }

            if (missing.Count > 0) throw new FormatException("빠진 수치: " + string.Join(", ", missing));
            return tuning;
        }
    }
}
