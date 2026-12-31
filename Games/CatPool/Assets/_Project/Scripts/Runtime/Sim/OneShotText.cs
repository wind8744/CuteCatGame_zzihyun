using System;
using System.Collections.Generic;

namespace CatGames.CatPool.Sim
{
    /// <summary>
    /// 한 수의 글을 읽는다. 줄은 `number 번호`, `hour 시각`, `cat 고양이`, `reach 앞발`, `table 당구대`, `seat 내 구멍`, `rival 상대 구멍`, `asks 0또는1` (자리부터 고르나),
    /// `cue x y`, `ball x y` (공마다 한 줄), `answer 구멍 dx dy 세기` 다. 구멍은 0부터고 자리는 당구대의 것이다.
    /// 오늘의 한 수는 많아서 문제 하나를 한 줄에 적는다: `시각 고양이 앞발 당구대 내구멍 asks 상대구멍 답구멍 dx dy 세기 흰공x y 공x y …`.
    /// </summary>
    public static class OneShotText
    {
        public static OneShot Parse(string text)
        {
            var words = new Dictionary<string, string[]>();
            var x = new List<double> { 0.0 };
            var y = new List<double> { 0.0 };
            foreach (string line in DataLines.Read(text))
            {
                string key = DataLines.Key(line);
                string[] parts = DataLines.Words(line, CountOf(key));
                if (key == "ball")
                {
                    x.Add(DataLines.Number(parts[1]));
                    y.Add(DataLines.Number(parts[2]));
                }
                else if (!words.TryAdd(key, parts))
                {
                    throw new FormatException("두 번 적힌 줄: " + line);
                }
            }

            string[] Find(string key) => words.TryGetValue(key, out string[] found) ? found : throw new FormatException("한 수에 " + key + " 줄이 없다");
            if (x.Count < 2) throw new FormatException("한 수에 공이 없다");
            x[0] = DataLines.Number(Find("cue")[1]);
            y[0] = DataLines.Number(Find("cue")[2]);
            string[] answer = Find("answer");
            return Check(new OneShot(
                DataLines.Whole(Find("number")[1]),
                DataLines.Whole(Find("hour")[1]),
                Find("cat")[1],
                DataLines.Number(Find("reach")[1]),
                Find("table")[1],
                DataLines.Whole(Find("seat")[1]),
                ReadAsks(Find("asks")[1]),
                DataLines.Whole(Find("rival")[1]),
                x,
                y,
                DataLines.Whole(answer[1]),
                DataLines.Number(answer[2]),
                DataLines.Number(answer[3]),
                DataLines.Number(answer[4])));
        }

        /// <summary>한 줄에 적힌 문제를 읽는다. 번호는 줄에 없으므로 받는다.</summary>
        public static OneShot ParseLine(string line, int number)
        {
            const int Fixed = 11;
            string[] words = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length < Fixed + 4 || (words.Length - Fixed) % 2 != 0) throw new FormatException("한 수의 줄이 짧거나 짝이 안 맞는다: " + line);
            var x = new List<double>();
            var y = new List<double>();
            for (int i = Fixed; i < words.Length; i += 2)
            {
                x.Add(DataLines.Number(words[i]));
                y.Add(DataLines.Number(words[i + 1]));
            }

            return Check(new OneShot(
                number,
                DataLines.Whole(words[0]),
                words[1],
                DataLines.Number(words[2]),
                words[3],
                DataLines.Whole(words[4]),
                ReadAsks(words[5]),
                DataLines.Whole(words[6]),
                x,
                y,
                DataLines.Whole(words[7]),
                DataLines.Number(words[8]),
                DataLines.Number(words[9]),
                DataLines.Number(words[10])));
        }

        private static bool ReadAsks(string word)
        {
            int asks = DataLines.Whole(word);
            return asks == 0 || asks == 1 ? asks == 1 : throw new FormatException("asks 는 0 이나 1 이다: " + asks);
        }

        private static OneShot Check(OneShot problem)
        {
            if (problem.Number < 1) throw new FormatException("한 수의 번호는 1 부터다: " + problem.Number);
            if (problem.Seat == problem.RivalSeat || problem.AnswerSeat == problem.RivalSeat) throw new FormatException("상대가 앉은 구멍에는 못 앉는다: " + problem.RivalSeat);
            if ((problem.AnswerX == 0.0 && problem.AnswerY == 0.0) || problem.AnswerPower <= 0.0 || problem.AnswerPower > 1.0) throw new FormatException("칠 수 없는 답이다");
            return problem;
        }

        private static int CountOf(string key)
        {
            switch (key)
            {
                case "number":
                case "hour":
                case "cat":
                case "reach":
                case "table":
                case "seat":
                case "rival":
                case "asks":
                    return 1;
                case "cue":
                case "ball":
                    return 2;
                case "answer":
                    return 4;
                default:
                    throw new FormatException("모르는 한 수 줄: " + key);
            }
        }
    }
}
