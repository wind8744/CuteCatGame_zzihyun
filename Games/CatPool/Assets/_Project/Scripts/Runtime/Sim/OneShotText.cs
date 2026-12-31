using System;
using System.Collections.Generic;

namespace CatGames.CatPool.Sim
{
    /// <summary>
    /// 한 수의 글을 읽는다. 줄은 `number 번호`, `hour 시각`, `cat 고양이`, `reach 앞발`, `table 당구대`, `seat 내 구멍`, `rival 상대 구멍`, `asks 0또는1` (자리부터 고르나),
    /// `cue x y`, `ball x y` (공마다 한 줄), `answer 구멍 dx dy 세기` 다. 구멍은 0부터고 자리는 당구대의 것이다.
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
            int asks = DataLines.Whole(Find("asks")[1]);
            if (asks != 0 && asks != 1) throw new FormatException("asks 는 0 이나 1 이다: " + asks);
            string[] answer = Find("answer");
            var problem = new OneShot(
                DataLines.Whole(Find("number")[1]),
                DataLines.Whole(Find("hour")[1]),
                Find("cat")[1],
                DataLines.Number(Find("reach")[1]),
                Find("table")[1],
                DataLines.Whole(Find("seat")[1]),
                asks == 1,
                DataLines.Whole(Find("rival")[1]),
                x,
                y,
                DataLines.Whole(answer[1]),
                DataLines.Number(answer[2]),
                DataLines.Number(answer[3]),
                DataLines.Number(answer[4]));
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
