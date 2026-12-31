using System;
using System.Collections.Generic;

namespace CatGames.CatPool.Sim
{
    /// <summary>여는 그림의 글을 읽는다. 줄은 `height 길이의몫`, `target 이기는점수`, `ball 0 y` (한가운데 하나), `pair x y` (좌우 짝, 왼쪽이 먼저) 다.</summary>
    public static class RackText
    {
        public static Rack Parse(string text)
        {
            double height = 0.0;
            int target = 0;
            var x = new List<double>();
            var y = new List<double>();
            foreach (string line in DataLines.Read(text))
            {
                switch (DataLines.Key(line))
                {
                    case "height":
                        height = DataLines.Number(DataLines.Words(line, 1)[1]);
                        break;
                    case "target":
                        target = DataLines.Whole(DataLines.Words(line, 1)[1]);
                        break;
                    case "ball":
                        string[] spot = DataLines.Words(line, 2);
                        Add(DataLines.Number(spot[1]), DataLines.Number(spot[2]));
                        break;
                    case "pair":
                        string[] twin = DataLines.Words(line, 2);
                        Add(-DataLines.Number(twin[1]), DataLines.Number(twin[2]));
                        Add(DataLines.Number(twin[1]), DataLines.Number(twin[2]));
                        break;
                    default:
                        throw new FormatException("모르는 그림 줄: " + line);
                }
            }

            if (height <= 0.0) throw new FormatException("그림에 height 가 없다");

            // 이 짝이어야 공이 다 떨어지기 전에 꼭 한 쪽이 이긴다
            if (x.Count != 2 * target - 1) throw new FormatException("색 공의 수는 이기는 점수의 두 배에서 하나 뺀 것이다: 공 " + x.Count + ", 점수 " + target);
            return new Rack(height, target, x, y);

            void Add(double ballX, double ballY)
            {
                x.Add(ballX);
                y.Add(ballY);
            }
        }
    }
}
