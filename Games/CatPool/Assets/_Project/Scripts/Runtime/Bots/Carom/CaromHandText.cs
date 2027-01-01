using System;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Bots
{
    /// <summary>당점의 떨림의 글을 읽는다. 줄은 `tip 몫` 하나다. 겨눔과 세기의 오차는 이름이 같은 포켓볼의 손에서 온다.</summary>
    public static class CaromHandText
    {
        public static CaromHand Parse(string text, Hand hand)
        {
            double tip = 0.0;
            foreach (string line in DataLines.Read(text))
            {
                if (DataLines.Key(line) != "tip") throw new FormatException("모르는 당점 줄: " + line);
                tip = DataLines.Number(DataLines.Words(line, 1)[1]);
            }

            if (tip <= 0.0) throw new FormatException("tip 이 0 보다 크게 있어야 한다");
            return new CaromHand(hand, tip);
        }
    }
}
