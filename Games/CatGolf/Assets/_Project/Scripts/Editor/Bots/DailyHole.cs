using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Bots
{
    /// <summary>
    /// 오늘의 홀의 글 한 줄 (Editor/Data/DailyHoles.txt): `07 flip tee 1.2 1.5 cup 2 9 par 3`. 뒤집지 않으면 flip 대신 same 이다. 놓인 차례가 도는 차례다.
    /// </summary>
    public sealed class DailyHole
    {
        private const char Comment = '#';
        private const string Flipped = "flip";
        private const string Same = "same";
        private const int WordCount = 10;
        private const string Header =
            "# 오늘의 홀 (허브 §9.2). 위에서부터 하루에 하나씩, 끝나면 처음으로. Tools/HoleRunner/run.sh daily 가 만들고 run.sh stamp 가 도장을 준다.\n"
            + "# 바탕 홀, 뒤집나, 티, 컵 (뒤집기 앞의 방 좌표), 파\n";

        public DailyHole(HoleVariant variant)
        {
            Variant = variant;
            Line = string.Format(
                CultureInfo.InvariantCulture,
                "{0:00} {1} tee {2:0.##} {3:0.##} cup {4:0.##} {5:0.##} par {6}",
                variant.Number,
                variant.IsFlipped ? Flipped : Same,
                Plain(variant.TeeX),
                Plain(variant.TeeY),
                Plain(variant.CupX),
                Plain(variant.CupY),
                variant.Par);
        }

        public HoleVariant Variant { get; }

        /// <summary>글의 한 줄. 도장이 이것을 센다.</summary>
        public string Line { get; }

        /// <summary>도장과 예외 표의 이름. 차례를 바꿔도 그대로다.</summary>
        public string Name => "daily_" + Line.Replace(" tee ", "_").Replace(" cup ", "_").Replace(" par ", "_").Replace(' ', '_');

        /// <summary>글을 차례대로 읽는다. 모양이 틀린 줄이 있으면 던진다.</summary>
        public static List<DailyHole> Parse(string text)
        {
            var holes = new List<DailyHole>();
            foreach (string raw in text.Split('\n'))
            {
                int comment = raw.IndexOf(Comment);
                string[] words = (comment >= 0 ? raw.Substring(0, comment) : raw).Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length == 0) continue;
                bool isShaped = words.Length == WordCount && (words[1] == Flipped || words[1] == Same) && words[2] == "tee" && words[5] == "cup" && words[8] == "par";
                if (!isShaped) throw new FormatException("오늘의 홀의 줄은 `07 flip tee x y cup x y par n` 이다: " + raw);
                holes.Add(new DailyHole(new HoleVariant((int)Number(words[0]), words[1] == Flipped, Number(words[3]), Number(words[4]), Number(words[6]), Number(words[7]), (int)Number(words[9]))));
            }

            return holes;
        }

        public static string Format(IEnumerable<DailyHole> holes)
        {
            var text = new StringBuilder(Header);
            foreach (DailyHole hole in holes) text.Append(hole.Line).Append('\n');
            return text.ToString();
        }

        /// <summary>검증 도장: 바탕 방, 이 줄, 수치 가운데 하나만 달라져도 달라진다.</summary>
        public string StampOf(string roomText, string tuningText)
        {
            return HoleStamp.Of(roomText + "\n" + Line, tuningText);
        }

        // 음의 0 을 .NET 은 "-0", Unity 의 Mono 는 "0" 으로 적는다. 글이 다르면 도장도 어긋난다.
        private static double Plain(double value)
        {
            return value == 0.0 ? 0.0 : value;
        }

        private static double Number(string word)
        {
            return double.Parse(word, NumberStyles.Float, CultureInfo.InvariantCulture);
        }
    }
}
