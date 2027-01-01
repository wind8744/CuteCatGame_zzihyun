#if UNITY_EDITOR || UNITY_STANDALONE
using System;
using System.Globalization;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Proto
{
    /// <summary>
    /// 옆 당구대의 창구가 알아듣는 말 한 줄을 푼 것. "연습 1", "판 나비 삼구 2", "공 A 비낌 -40 당점 0 -80 세기 50", "각도 35 세기 60", "당점 아래", "자리 4", "보기 자리 4", "보기 공 A 세기 75", "단추 넘기기", "그림", "끝".
    /// </summary>
    internal readonly struct CaromOrder
    {
        private const string Lesson = "연습";
        private const string Match = "판";
        private const string Seed = "씨앗";
        private const string Ball = "공";
        private const string Aside = "비낌";
        private const string Angle = "각도";
        private const string Tip = "당점";
        private const string Power = "세기";
        private const string Seat = "자리";
        private const string Look = "보기";
        private const string Picture = "그림";
        private const string Quit = "끝";
        private const string Press = "단추";

        private const double Most = 100.0;

        /// <summary>낱말로 말한 당점은 끝에서 조금 안쪽이다.</summary>
        private const double WordTip = 80.0;
        private const int LessonCount = 6;
        private const int StepCount = 3;

        private CaromOrder(string text)
        {
            LessonNumber = null;
            Rival = null;
            Game = CaromGame.Four;
            Step = 1;
            SeedNumber = null;
            BallName = null;
            AsidePercent = 0.0;
            Degrees = null;
            TipX = null;
            TipY = null;
            PowerPercent = null;
            SeatNumber = null;
            ButtonText = null;
            IsLook = false;
            IsQuit = false;
            bool isPicture = false;
            bool hasAside = false;

            // 단추의 글에는 다른 말도 들 수 있어 뒤를 통째로 읽는다
            string whole = text.Trim();
            if (whole.StartsWith(Press, StringComparison.Ordinal))
            {
                ButtonText = whole.Substring(Press.Length).Trim();
                IsUnderstood = ButtonText.Length > 0;
                return;
            }

            bool isRight = true;
            var words = new Words(text);
            while (isRight && words.TryNext(out string word))
            {
                switch (word)
                {
                    case Look:
                        IsLook = true;
                        break;
                    case Picture:
                        isPicture = true;
                        break;
                    case Quit:
                        IsQuit = true;
                        break;
                    case Lesson:
                        LessonNumber = words.Whole();
                        isRight = LessonNumber >= 1 && LessonNumber <= LessonCount;
                        break;
                    case Match:
                        Rival = RivalOf(words.Word());
                        string game = words.Word();
                        isRight = Rival != null && (game == "사구" || game == "삼구");
                        Game = game == "삼구" ? CaromGame.Three : CaromGame.Four;
                        Step = words.Whole() ?? 1;
                        isRight &= Step >= 1 && Step <= StepCount;
                        break;
                    case Seed:
                        SeedNumber = words.Whole();
                        isRight = SeedNumber >= 0;
                        break;
                    case Ball:
                        BallName = words.Word();
                        isRight = BallName == "A" || BallName == "B" || BallName == "C";
                        break;
                    case Aside:
                        hasAside = true;
                        AsidePercent = words.Number() ?? double.NaN;
                        isRight = Math.Abs(AsidePercent) <= Most;
                        break;
                    case Angle:
                        Degrees = words.Number();
                        isRight = Degrees != null;
                        break;
                    case Tip:
                        isRight = TryTip(ref words, out double x, out double y);
                        TipX = x;
                        TipY = y;
                        break;
                    case Power:
                        PowerPercent = words.Number();
                        isRight = PowerPercent > 0.0 && PowerPercent <= Most;
                        break;
                    case Seat:
                        SeatNumber = words.Whole();
                        isRight = SeatNumber != null;
                        break;
                    default:
                        isRight = false;
                        break;
                }
            }

            bool isShot = BallName != null || Degrees != null || TipX != null || PowerPercent != null;
            int kinds = (isShot ? 1 : 0) + (SeatNumber != null ? 1 : 0) + (LessonNumber != null ? 1 : 0) + (Rival != null ? 1 : 0) + (isPicture ? 1 : 0) + (IsQuit ? 1 : 0);
            bool isMixed = (BallName != null && Degrees != null) || (hasAside && BallName == null) || (SeedNumber != null && Rival == null);
            IsUnderstood = isRight && kinds == 1 && !isMixed;
        }

        /// <summary>연습의 번호 1–6. 앞의 셋이 사구다.</summary>
        public int? LessonNumber { get; }

        /// <summary>판을 열 상대 (쉬운 쪽부터 0).</summary>
        public int? Rival { get; }
        public CaromGame Game { get; }

        /// <summary>목표의 칸 1–3.</summary>
        public int Step { get; }
        public int? SeedNumber { get; }

        /// <summary>겨눌 공의 표: A, B 는 빨간 공, C 는 저쪽 공.</summary>
        public string BallName { get; }

        /// <summary>그 공을 비껴 맞히는 만큼. 0 이 한가운데, 오른쪽이 +, 100 이면 스치기만 한다.</summary>
        public double AsidePercent { get; }

        /// <summary>화면의 위쪽에서 시계 방향으로 잰 도.</summary>
        public double? Degrees { get; }

        /// <summary>당점. 오른쪽과 위가 +, 끝이 100. 말하지 않았으면 지금 것 그대로다.</summary>
        public double? TipX { get; }
        public double? TipY { get; }

        /// <summary>1–100. 없으면 겨눠 보기만 한다.</summary>
        public double? PowerPercent { get; }
        public int? SeatNumber { get; }
        public string ButtonText { get; }

        /// <summary>해 보기만 하고 정하지 않는다: 그 자리, 또는 그 세기의 선.</summary>
        public bool IsLook { get; }
        public bool IsQuit { get; }
        public bool IsUnderstood { get; }

        public static CaromOrder Parse(string text) => new CaromOrder(text);

        private static int? RivalOf(string name)
        {
            switch (name)
            {
                case "모찌": return 0;
                case "나비": return 1;
                case "까미": return 2;
                default: return null;
            }
        }

        private static bool TryTip(ref Words words, out double x, out double y)
        {
            x = 0.0;
            y = 0.0;
            double? first = words.Number();
            if (first != null)
            {
                double? second = words.Number();
                x = first.Value;
                y = second ?? double.NaN;
                return Math.Sqrt(x * x + y * y) <= Most;
            }

            switch (words.Word())
            {
                case "가운데": return true;
                case "위":
                    y = WordTip;
                    return true;
                case "아래":
                    y = -WordTip;
                    return true;
                case "왼쪽":
                    x = -WordTip;
                    return true;
                case "오른쪽":
                    x = WordTip;
                    return true;
                default: return false;
            }
        }

        private struct Words
        {
            private readonly string[] _all;
            private int _next;

            public Words(string text)
            {
                _all = text.Replace(",", " ").Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                _next = 0;
            }

            public bool TryNext(out string word)
            {
                word = _next < _all.Length ? _all[_next] : null;
                _next++;
                return word != null;
            }

            public string Word() => TryNext(out string word) ? word : null;

            /// <summary>다음 낱말이 수면 그것을 꺼내고, 아니면 그대로 두고 null 이다.</summary>
            public double? Number()
            {
                if (_next >= _all.Length || !double.TryParse(_all[_next], NumberStyles.Float, CultureInfo.InvariantCulture, out double read)) return null;
                _next++;
                return read;
            }

            public int? Whole()
            {
                double? read = Number();
                return read != null && read == Math.Floor(read.Value) ? (int?)read : null;
            }
        }
    }
}
#endif
