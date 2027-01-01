using System.Collections.Generic;
using System.IO;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Editor
{
    /// <summary>잰 숫자마다의 기준 (PoolGoals.txt 의 `이름 아래 위`). 아직 기준이 없어 적어만 두는 숫자는 `이름 open open` 이다.</summary>
    internal static class PoolGoals
    {
        private const string Open = "open";

        /// <summary>기준을 벗어났거나, 재지 않았거나, 기준이 없는 숫자마다 한 줄. 다 맞으면 비었다.</summary>
        public static List<string> FindFaults(string path, StampBook book)
        {
            var faults = new List<string>();
            var measured = new Dictionary<string, double>();
            foreach (KeyValuePair<string, double> number in book.Numbers) measured.Add(number.Key, number.Value);
            foreach (string line in DataLines.Read(File.ReadAllText(path)))
            {
                string[] words = DataLines.Words(line, 2);
                if (!measured.TryGetValue(words[0], out double value))
                {
                    faults.Add(words[0] + " 를 재지 않았다");
                    continue;
                }

                measured.Remove(words[0]);
                if (words[1] == Open && words[2] == Open) continue;
                if (value < DataLines.Number(words[1]) || value > DataLines.Number(words[2])) faults.Add($"{line} 인데 {value}");
            }

            foreach (string name in measured.Keys) faults.Add(name + " 의 기준이 없다");
            return faults;
        }
    }
}
