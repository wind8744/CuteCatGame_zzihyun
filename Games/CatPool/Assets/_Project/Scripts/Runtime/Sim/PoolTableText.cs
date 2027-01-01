using System;
using System.Collections.Generic;

namespace CatGames.CatPool.Sim
{
    /// <summary>
    /// 당구대의 글을 읽는다. 줄은 `size 폭 길이`, `cue x y`, `seats 내자리 상대자리`, `pocket x y 반지름 어귀` (왼아래부터 시계 방향), `sleeper x y 반지름` 이다.
    /// 난간 위에 꼭 놓인 구멍은 그 난간의 한가운데 구멍으로 읽는다.
    /// </summary>
    public static class PoolTableText
    {
        private const int Sides = 2;

        public static PoolTable Parse(string text)
        {
            double[] size = null;
            double[] cue = null;
            int[] seats = null;
            var spots = new List<double[]>();
            var sleepers = new List<SoftBody>();
            foreach (string line in DataLines.Read(text))
            {
                string key = DataLines.Key(line);
                switch (key)
                {
                    case "size":
                        size = Numbers(line, 2);
                        break;
                    case "cue":
                        cue = Numbers(line, 2);
                        break;
                    case "seats":
                        string[] words = DataLines.Words(line, Sides);
                        seats = new[] { DataLines.Whole(words[1]), DataLines.Whole(words[2]) };
                        break;
                    case "pocket":
                        double[] spot = Numbers(line, 4);
                        if (spot[3] < spot[2]) throw new FormatException("구멍의 어귀가 반지름보다 좁다: " + line);
                        spots.Add(spot);
                        break;
                    case "sleeper":
                        double[] body = Numbers(line, 3);
                        sleepers.Add(new SoftBody(body[0], body[1], body[2]));
                        break;
                    default:
                        throw new FormatException("모르는 당구대 줄: " + line);
                }
            }

            if (size == null || cue == null || seats == null) throw new FormatException("당구대에는 size, cue, seats 가 있어야 한다");
            foreach (int seat in seats)
            {
                if (seat < 0 || seat >= spots.Count) throw new FormatException("처음 자리가 없는 구멍이다: " + seat);
            }

            if (seats[0] == seats[1]) throw new FormatException("두 고양이의 처음 자리가 같다");
            var pockets = new List<Pocket>();
            foreach (double[] spot in spots)
            {
                bool facesX = spot[0] <= 0.0 || spot[0] >= size[0];
                pockets.Add(new Pocket(spot[0], spot[1], spot[2], spot[3], facesX, !facesX && (spot[1] <= 0.0 || spot[1] >= size[1])));
            }

            return new PoolTable(size[0], size[1], cue[0], cue[1], pockets, sleepers, seats);
        }

        private static double[] Numbers(string line, int count)
        {
            string[] words = DataLines.Words(line, count);
            var numbers = new double[count];
            for (int i = 0; i < count; i++) numbers[i] = DataLines.Number(words[i + 1]);
            return numbers;
        }
    }
}
