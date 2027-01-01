using System;
using System.Collections.Generic;

namespace CatGames.CatPool.Sim
{
    /// <summary>옆 당구대의 글을 읽는다. 줄은 `size 폭 길이`, `seats 내자리 상대자리`, `seat x y` (왼아래부터 시계 방향) 이다. 자리는 난간 위에 꼭 놓인다.</summary>
    public static class CaromTableText
    {
        public static CaromTable Parse(string text)
        {
            double width = 0.0;
            double length = 0.0;
            int[] starts = null;
            var xs = new List<double>();
            var ys = new List<double>();
            foreach (string line in DataLines.Read(text))
            {
                string[] words = DataLines.Words(line, 2);
                switch (words[0])
                {
                    case "size":
                        width = DataLines.Number(words[1]);
                        length = DataLines.Number(words[2]);
                        break;
                    case "seats":
                        starts = new[] { DataLines.Whole(words[1]), DataLines.Whole(words[2]) };
                        break;
                    case "seat":
                        xs.Add(DataLines.Number(words[1]));
                        ys.Add(DataLines.Number(words[2]));
                        break;
                    default:
                        throw new FormatException("모르는 당구대 줄: " + line);
                }
            }

            if (width <= 0.0 || length <= 0.0 || starts == null) throw new FormatException("당구대에는 size 와 seats 가 있어야 한다");
            foreach (int seat in starts)
            {
                if (seat < 0 || seat >= xs.Count) throw new FormatException("처음 자리가 없는 자리다: " + seat);
            }

            if (starts[0] == starts[1]) throw new FormatException("두 고양이의 처음 자리가 같다");
            for (int i = 0; i < xs.Count; i++)
            {
                bool isOnSide = xs[i] == 0.0 || xs[i] == width;
                bool isOnEnd = ys[i] == 0.0 || ys[i] == length;
                if (isOnSide == isOnEnd || xs[i] < 0.0 || xs[i] > width || ys[i] < 0.0 || ys[i] > length) throw new FormatException("난간 위에 있지 않은 자리다: " + i);
            }

            return new CaromTable(width, length, xs.ToArray(), ys.ToArray(), starts);
        }
    }
}
