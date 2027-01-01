using System;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Bots
{
    /// <summary>
    /// 상대의 글을 읽는다. 꼭 있어야 하는 줄은 `cat 이름`, `reach 앞발`, `hand 배율`, `mind Sight|Planner`, `seat 버릇`, `table 이름`, `rack 이름` 이고,
    /// `direct 배수` (바로 넣기를 쳐주는 값) 와 `slowest 몫` (이보다 약하게는 안 친다) 은 없어도 된다.
    /// </summary>
    public static class RivalText
    {
        private const string PlannerMind = "Planner";
        private const string SightMind = "Sight";

        public static Rival Parse(string text)
        {
            string cat = null;
            string table = null;
            string rack = null;
            string seat = null;
            string mind = null;
            double reach = 0.0;
            double hand = 0.0;
            var style = new BotStyle();
            foreach (string line in DataLines.Read(text))
            {
                string value = DataLines.Words(line, 1)[1];
                switch (DataLines.Key(line))
                {
                    case "cat":
                        cat = value;
                        break;
                    case "reach":
                        reach = DataLines.Number(value);
                        break;
                    case "hand":
                        hand = DataLines.Number(value);
                        break;
                    case "mind":
                        mind = value;
                        break;
                    case "seat":
                        seat = value;
                        break;
                    case "direct":
                        style.DirectWeight = DataLines.Number(value);
                        break;
                    case "slowest":
                        style.SlowestShare = DataLines.Number(value);
                        break;
                    case "table":
                        table = value;
                        break;
                    case "rack":
                        rack = value;
                        break;
                    default:
                        throw new FormatException("모르는 상대 줄: " + line);
                }
            }

            if (cat == null || table == null || rack == null || seat == null || reach <= 0.0 || hand <= 0.0) throw new FormatException("상대의 글에 빠진 줄이 있다: " + text);
            if (mind != PlannerMind && mind != SightMind) throw new FormatException("mind 는 Sight 나 Planner 다: " + mind);
            style.IsPlanner = mind == PlannerMind;
            style.Seat = ParseSeat(seat);
            return new Rival(cat, reach, hand, style, table, rack);
        }

        private static SeatHabit ParseSeat(string word)
        {
            // 숫자로 적은 것과 재는 데만 쓰는 버릇은 받지 않는다
            if (!Enum.TryParse(word, out SeatHabit habit) || habit.ToString() != word || habit == SeatHabit.SecondBest) throw new FormatException("모르는 자리 버릇: " + word);
            return habit;
        }
    }
}
