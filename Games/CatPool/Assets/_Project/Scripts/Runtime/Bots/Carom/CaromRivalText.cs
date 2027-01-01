using System;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Bots
{
    /// <summary>
    /// 옆 당구대의 상대의 글을 읽는다. 줄은 `cat 이름`, `hand 배율`, `tip yes|no` (당점을 쓰나), `cushions 수` (삼구),
    /// `fourSeat 버릇`, `threeSeat 버릇`, `four 상대의목표 내목표셋`, `three 상대의목표 내목표셋` 이고 모두 있어야 한다.
    /// </summary>
    public static class CaromRivalText
    {
        private const string Yes = "yes";
        private const string No = "no";
        private const int Games = 2;

        public static CaromRival Parse(string text)
        {
            string cat = null;
            double hand = 0.0;
            string tip = null;
            int cushions = 0;
            var seats = new CaromSeatHabit?[Games];
            var targets = new int[Games];
            var steps = new int[Games][];
            foreach (string line in DataLines.Read(text))
            {
                string key = DataLines.Key(line);
                switch (key)
                {
                    case "cat":
                        cat = DataLines.Words(line, 1)[1];
                        break;
                    case "hand":
                        hand = DataLines.Number(DataLines.Words(line, 1)[1]);
                        break;
                    case "tip":
                        tip = DataLines.Words(line, 1)[1];
                        break;
                    case "cushions":
                        cushions = DataLines.Whole(DataLines.Words(line, 1)[1]);
                        break;
                    case "fourSeat":
                        seats[(int)CaromGame.Four] = ParseSeat(DataLines.Words(line, 1)[1], CaromSeatHabit.Claim);
                        break;
                    case "threeSeat":
                        seats[(int)CaromGame.Three] = ParseSeat(DataLines.Words(line, 1)[1], CaromSeatHabit.Best);
                        break;
                    case "four":
                        ParseTargets(line, CaromGame.Four, targets, steps);
                        break;
                    case "three":
                        ParseTargets(line, CaromGame.Three, targets, steps);
                        break;
                    default:
                        throw new FormatException("모르는 상대 줄: " + line);
                }
            }

            if (cat == null || hand <= 0.0 || cushions <= 0 || seats[0] == null || seats[1] == null || steps[0] == null || steps[1] == null) throw new FormatException("상대의 글에 빠진 줄이 있다: " + text);
            if (tip != Yes && tip != No) throw new FormatException("tip 은 yes 나 no 다: " + tip);
            var styles = new[] { new CaromStyle(tip == Yes, seats[0].Value), new CaromStyle(tip == Yes, seats[1].Value) };
            return new CaromRival(cat, hand, styles, targets, steps, cushions);
        }

        private static void ParseTargets(string line, CaromGame game, int[] targets, int[][] steps)
        {
            string[] words = DataLines.Words(line, 1 + CaromRival.Steps);
            targets[(int)game] = DataLines.Whole(words[1]);
            var mine = new int[CaromRival.Steps];
            for (int i = 0; i < mine.Length; i++) mine[i] = DataLines.Whole(words[2 + i]);
            steps[(int)game] = mine;
            if (targets[(int)game] <= 0 || Array.Exists(mine, target => target <= 0)) throw new FormatException("목표 점수는 1 부터다: " + line);
        }

        // 그 놀이의 것이 아닌 버릇, 재는 데만 쓰는 버릇, 숫자로 적은 것은 받지 않는다
        private static CaromSeatHabit ParseSeat(string word, CaromSeatHabit own)
        {
            if (!Enum.TryParse(word, out CaromSeatHabit habit) || habit.ToString() != word || (habit != CaromSeatHabit.Stay && habit != CaromSeatHabit.Clockwise && habit != own)) throw new FormatException("모르는 자리 버릇: " + word);
            return habit;
        }
    }
}
