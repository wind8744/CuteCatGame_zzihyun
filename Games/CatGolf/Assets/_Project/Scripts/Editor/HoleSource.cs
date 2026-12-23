using System;
using System.Collections.Generic;
using System.IO;
using CatGames.CatGolf.Bots;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Editor
{
    /// <summary>
    /// 저장소의 홀 글 하나 (Editor/Data/Holes/NN_Name.txt): 첫 줄이 `# 한국어 / English`, 둘째 줄이 `# 정하는 것: …`, 나머지가 배치다.
    /// </summary>
    internal sealed class HoleSource
    {
        private const string Comment = "# ";
        private const string NameSeparator = " / ";
        private const string DecisionMark = "# 정하는 것: ";
        private const int NumberLength = 2;

        private HoleSource(int number, string fileName, string text, string korean, string english, string decision)
        {
            Number = number;
            FileName = fileName;
            Text = text;
            Korean = korean;
            English = english;
            Decision = decision;
        }

        public int Number { get; }

        /// <summary>확장자 없는 파일 이름 ("01_FirstTap"). 도장과 에셋의 이름이다.</summary>
        public string FileName { get; }
        public string Text { get; }
        public string Korean { get; }
        public string English { get; }

        /// <summary>그 홀에서 정하는 것 (허브 §4.2 의 여섯 가지 가운데 하나).</summary>
        public string Decision { get; }
        public string AssetPath => GolfPaths.HoleAssetsFolder + "/SO_Hole_" + FileName + ".asset";

        // 허브 §4.2
        private static string[] Decisions => new[] { "꺾을 곳", "넘을 곳", "고양이를 데려갈 곳", "맡길 고양이", "세울 곳", "어느 길" };

        /// <summary>모든 홀을 번호 순서로 읽는다. 번호가 빠지거나 글의 모양이 틀리면 던진다.</summary>
        public static List<HoleSource> ReadAll()
        {
            string[] files = Directory.GetFiles(GolfPaths.HolesFolder, "*.txt");
            Array.Sort(files, StringComparer.Ordinal);
            var holes = new List<HoleSource>();
            foreach (string file in files)
            {
                HoleSource hole = Parse(Path.GetFileNameWithoutExtension(file), File.ReadAllText(file));
                if (hole.Number != HoleNumbers.First + holes.Count) throw new InvalidDataException("홀의 번호가 이어지지 않는다: " + hole.FileName);
                holes.Add(hole);
            }

            if (holes.Count != HoleNumbers.Last) throw new InvalidDataException("홀이 " + holes.Count + "개다. HoleNumbers.Last 는 " + HoleNumbers.Last);
            return holes;
        }

        /// <summary>홀의 글 하나를 읽는다. 배치도 읽어 보아 틀린 줄이 있으면 던진다.</summary>
        public static HoleSource Parse(string fileName, string text)
        {
            string[] lines = text.Split('\n');
            string[] names = lines[0].StartsWith(Comment, StringComparison.Ordinal)
                ? lines[0].Substring(Comment.Length).Split(new[] { NameSeparator }, StringSplitOptions.None)
                : Array.Empty<string>();
            if (names.Length != 2) throw new InvalidDataException("첫 줄은 `# 한국어 / English` 다: " + fileName);
            if (lines.Length < 2 || !lines[1].StartsWith(DecisionMark, StringComparison.Ordinal)) throw new InvalidDataException("둘째 줄은 `# 정하는 것: …` 이다: " + fileName);
            string decision = lines[1].Substring(DecisionMark.Length).Trim();
            if (Array.IndexOf(Decisions, decision) < 0) throw new InvalidDataException("모르는 결정이다: " + fileName + " " + decision);
            HoleText.Parse(text);
            return new HoleSource(int.Parse(fileName.Substring(0, NumberLength)), fileName, text, names[0].Trim(), names[1].Trim(), decision);
        }

        /// <summary>이웃한 두 홀이 같은 것을 정하는 곳. 없으면 null 이다 (허브 §4.2).</summary>
        public static string FindRepeatedDecision(IReadOnlyList<HoleSource> holes)
        {
            for (int i = 1; i < holes.Count; i++)
            {
                if (holes[i].Decision == holes[i - 1].Decision) return holes[i - 1].FileName + ", " + holes[i].FileName + ": " + holes[i].Decision;
            }

            return null;
        }

        /// <summary>도장에 적힌 잰 값이 합격 기준(허브 §17.2)을 못 넘고 예외 표에도 없는 것들. 홀마다의 것과 서른여섯을 함께 본 것.</summary>
        public static List<string> FindFaults(IReadOnlyList<HoleSource> holes, StampBook stamps)
        {
            var faults = new List<string>();
            var scores = new List<HoleScore>();
            foreach (HoleSource hole in holes)
            {
                HoleScore score = stamps.ScoreOf(hole.FileName) ?? new HoleScore();
                scores.Add(score);
                foreach (HoleFault fault in HoleVerdict.FindFaults(hole.FileName, hole.Number, score)) faults.Add(hole.FileName + " " + fault);
            }

            faults.AddRange(HoleVerdict.FindSetFaults(scores));
            return faults;
        }

        /// <summary>도장이 지금의 글과 수치에 맞지 않는 홀의 이름들.</summary>
        public static List<string> FindStale(IReadOnlyList<HoleSource> holes, StampBook stamps, string tuningText)
        {
            var stale = new List<string>();
            foreach (HoleSource hole in holes)
            {
                if (!stamps.Has(hole.FileName, HoleStamp.Of(hole.Text, tuningText))) stale.Add(hole.FileName);
            }

            return stale;
        }
    }
}
