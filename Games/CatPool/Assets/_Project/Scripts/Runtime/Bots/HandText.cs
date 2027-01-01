using System;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Bots
{
    /// <summary>손의 글을 읽는다. 줄은 `aim 바탕(도)`, `ball 공마다(도)`, `power 비율` 이다.</summary>
    public static class HandText
    {
        public static Hand Parse(string text)
        {
            double aim = 0.0;
            double ball = 0.0;
            double power = 0.0;
            foreach (string line in DataLines.Read(text))
            {
                double value = DataLines.Number(DataLines.Words(line, 1)[1]);
                switch (DataLines.Key(line))
                {
                    case "aim":
                        aim = value;
                        break;
                    case "ball":
                        ball = value;
                        break;
                    case "power":
                        power = value;
                        break;
                    default:
                        throw new FormatException("모르는 손 줄: " + line);
                }
            }

            if (aim <= 0.0 || ball <= 0.0 || power <= 0.0) throw new FormatException("손에는 aim, ball, power 가 0 보다 크게 있어야 한다");
            return new Hand(aim, ball, power);
        }
    }
}
