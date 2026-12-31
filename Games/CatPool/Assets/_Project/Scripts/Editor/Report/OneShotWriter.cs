using System.Globalization;
using System.Text;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Editor
{
    /// <summary>한 수를 글로 적는다. OneShotText 가 읽는 두 모양 그대로다.</summary>
    internal static class OneShotWriter
    {
        private const string Exact = "0.#####";

        /// <summary>한 줄: 시각, 고양이, 앞발, 당구대, 내 자리, 자리부터 고르나, 상대 자리, 답 (구멍, 방향, 세기), 흰 공, 색 공들.</summary>
        public static string ToLine(OneShot problem)
        {
            var line = new StringBuilder();
            line.Append(problem.Hour).Append(' ').Append(problem.Cat).Append(' ').Append(Text(problem.Reach)).Append(' ').Append(problem.Table);
            line.Append(' ').Append(problem.Seat).Append(' ').Append(problem.AsksSeat ? 1 : 0).Append(' ').Append(problem.RivalSeat);
            line.Append(' ').Append(AnswerOf(problem));
            for (int ball = 0; ball <= problem.ColourCount; ball++) line.Append(' ').Append(PlaceOf(problem, ball));
            return line.ToString();
        }

        /// <summary>한 파일. 맨 위에 note 를 주석으로 단다.</summary>
        public static string ToFile(OneShot problem, string note)
        {
            var text = new StringBuilder();
            text.Append("# ").Append(note).Append('\n');
            text.Append("number ").Append(problem.Number).Append("\nhour ").Append(problem.Hour).Append("\ncat ").Append(problem.Cat).Append("\nreach ").Append(Text(problem.Reach));
            text.Append("\ntable ").Append(problem.Table).Append("\nseat ").Append(problem.Seat).Append("\nasks ").Append(problem.AsksSeat ? 1 : 0).Append("\nrival ").Append(problem.RivalSeat);
            for (int ball = 0; ball <= problem.ColourCount; ball++) text.Append(ball == BallSet.Cue ? "\ncue " : "\nball ").Append(PlaceOf(problem, ball));
            return text.Append("\nanswer ").Append(AnswerOf(problem)).Append('\n').ToString();
        }

        private static string AnswerOf(OneShot problem)
        {
            return problem.AnswerSeat.ToString(CultureInfo.InvariantCulture) + " " + Text(problem.AnswerX) + " " + Text(problem.AnswerY) + " " + Text(problem.AnswerPower);
        }

        private static string PlaceOf(OneShot problem, int ball) => Text(problem.X(ball)) + " " + Text(problem.Y(ball));

        // -0 은 0 으로 적는다
        private static string Text(double value) => (value + 0.0).ToString(Exact, CultureInfo.InvariantCulture);
    }
}
