using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>기준을 다 넘은 배치 하나. 후보의 파일은 한 줄에 하나고, 앞의 열 낱말이 번호와 잰 값, 나머지가 문제다.</summary>
    internal sealed class OneShotCandidate
    {
        private const int Measured = 10;

        public OneShotCandidate(int index, OneShot problem, OneShotMeasure measure)
        {
            Index = index;
            Problem = problem;
            Measure = measure;
        }

        /// <summary>그 씨앗에서 몇째로 놓아 본 배치인가.</summary>
        public int Index { get; }
        public OneShot Problem { get; }
        public OneShotMeasure Measure { get; }

        public static void Write(string path, string title, List<OneShotCandidate> candidates)
        {
            using var file = new StreamWriter(path);
            file.Write("# " + title + "\n# 번호 자리수 알고 아무렇게나 첫생각 고양이없이 부딪힘 흰공꺾임 색공꺾임 초 | 문제\n");
            foreach (OneShotCandidate found in candidates)
            {
                OneShotMeasure m = found.Measure;
                file.Write(string.Format(CultureInfo.InvariantCulture, "{0} {1} {2:0.##} {3:0.###} {4:0.##} {5} {6} {7} {8} {9:0.##} ", found.Index, m.Seats, m.Hand, m.Blind, m.Naive, m.WithoutCat, m.Knocks, m.CueCushions, m.BallCushions, m.Seconds));
                file.Write(OneShotWriter.ToLine(found.Problem) + "\n");
            }
        }

        /// <summary>후보 하나를 number 번 문제로 삼아 글로 적는다. 앞서 있던 그 번호의 글은 지운다.</summary>
        public static void Keep(string path, int index, int number, string note, string folder)
        {
            OneShotCandidate kept = Read(path).Find(one => one.Index == index) ?? throw new ArgumentException("없는 후보다: " + index);
            OneShot problem = OneShotText.ParseLine(OneShotWriter.ToLine(kept.Problem), number);
            string prefix = number.ToString("00", CultureInfo.InvariantCulture) + "_";
            foreach (string old in Directory.GetFiles(folder, prefix + "*.txt")) File.Delete(old);
            File.WriteAllText(Path.Combine(folder, prefix + problem.Kind + ".txt"), OneShotWriter.ToFile(problem, $"{note} ({Path.GetFileNameWithoutExtension(path)} 의 {index})"));
        }

        public static List<OneShotCandidate> Read(string path)
        {
            var candidates = new List<OneShotCandidate>();
            foreach (string line in DataLines.Read(File.ReadAllText(path)))
            {
                string[] words = line.Split(new[] { ' ' }, Measured + 1);
                var measure = new OneShotMeasure
                {
                    IsRobust = true,
                    UsesKind = true,
                    Seats = DataLines.Whole(words[1]),
                    Hand = DataLines.Number(words[2]),
                    Blind = DataLines.Number(words[3]),
                    Naive = DataLines.Number(words[4]),
                    WithoutCat = DataLines.Whole(words[5]),
                    Knocks = DataLines.Whole(words[6]),
                    CueCushions = DataLines.Whole(words[7]),
                    BallCushions = DataLines.Whole(words[8]),
                    Seconds = DataLines.Number(words[9]),
                };
                candidates.Add(new OneShotCandidate(DataLines.Whole(words[0]), OneShotText.ParseLine(words[Measured], 1), measure));
            }

            return candidates;
        }
    }
}
