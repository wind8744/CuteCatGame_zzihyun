using System;
using System.Collections.Generic;

namespace CatGames.CatPool.Sim
{
    /// <summary>
    /// 연습의 글을 읽는다. 줄은 `game Four|Three`, `cushions 수` (삼구), `ball x y` (내 공, 상대 공, 빨간 공 차례), `seats 내자리 상대자리` (없으면 -1),
    /// `control Aim|Power|Tip|Seat` (여럿이면 여러 줄), `start x y` (처음이나 잠근 겨눔), `answer x y` (되는 겨눔), `power 가장약한 가장센`,
    /// `tip x y` (되는 당점, 없으면 한가운데), `sit 자리` (되는 자리) 다. 겨눔은 방향의 벡터다: 각도는 주석에 적는다.
    /// </summary>
    public static class CaromLessonText
    {
        private const int FourBalls = 4;
        private const int ThreeBalls = 3;

        public static CaromLesson Parse(string text)
        {
            CaromGame? game = null;
            int cushions = 0;
            var xs = new List<double>();
            var ys = new List<double>();
            int[] seats = null;
            int? answerSeat = null;
            var controls = CaromControl.None;
            double[] start = null;
            double[] answer = null;
            double[] power = null;
            double[] tip = new double[2];
            foreach (string line in DataLines.Read(text))
            {
                switch (DataLines.Key(line))
                {
                    case "game":
                        game = Named<CaromGame>(line);
                        break;
                    case "cushions":
                        cushions = DataLines.Whole(DataLines.Words(line, 1)[1]);
                        break;
                    case "ball":
                        double[] ball = Pair(line);
                        xs.Add(ball[0]);
                        ys.Add(ball[1]);
                        break;
                    case "seats":
                        string[] words = DataLines.Words(line, 2);
                        seats = new[] { DataLines.Whole(words[1]), DataLines.Whole(words[2]) };
                        break;
                    case "control":
                        controls |= Named<CaromControl>(line);
                        break;
                    case "start":
                        start = Pair(line);
                        break;
                    case "answer":
                        answer = Pair(line);
                        break;
                    case "power":
                        power = Pair(line);
                        break;
                    case "tip":
                        tip = Pair(line);
                        break;
                    case "sit":
                        answerSeat = DataLines.Whole(DataLines.Words(line, 1)[1]);
                        break;
                    default:
                        throw new FormatException("모르는 연습 줄: " + line);
                }
            }

            if (game == null || seats == null || start == null || answer == null || power == null || controls == CaromControl.None) throw new FormatException("연습의 글에 빠진 줄이 있다: " + text);
            if (xs.Count != (game == CaromGame.Four ? FourBalls : ThreeBalls)) throw new FormatException("연습의 공의 수가 놀이와 다르다: " + xs.Count);
            return new CaromLesson(
                game.Value,
                cushions,
                xs.ToArray(),
                ys.ToArray(),
                seats[0],
                seats[1],
                controls,
                CaromShot.Toward(start[0], start[1], power[0]),
                CaromShot.Toward(answer[0], answer[1], power[0], tip[0], tip[1]),
                answerSeat ?? seats[0],
                power[1]);
        }

        private static double[] Pair(string line)
        {
            string[] words = DataLines.Words(line, 2);
            return new[] { DataLines.Number(words[1]), DataLines.Number(words[2]) };
        }

        // 숫자로 적은 이름은 받지 않는다
        private static T Named<T>(string line) where T : struct, Enum
        {
            string word = DataLines.Words(line, 1)[1];
            if (!Enum.TryParse(word, out T value) || value.ToString() != word) throw new FormatException("모르는 이름: " + line);
            return value;
        }
    }
}
