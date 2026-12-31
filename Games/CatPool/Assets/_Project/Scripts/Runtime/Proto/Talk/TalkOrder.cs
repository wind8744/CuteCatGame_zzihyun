#if UNITY_EDITOR || UNITY_STANDALONE
using System;
using System.Globalization;

namespace CatGames.CatPool.Proto
{
    /// <summary>말 한 줄을 푼 것. "공 3 구멍 2 세기 45", "각도 35 세기 60", "자리 4", "보기 자리 4", "판 9", "단추 다음 시각", "그림", "끝".</summary>
    internal readonly struct TalkOrder
    {
        private const string Ball = "공";
        private const string Pocket = "구멍";
        private const string Power = "세기";
        private const string Angle = "각도";
        private const string Seat = "자리";
        private const string Look = "보기";
        private const string Match = "판";
        private const string Seed = "씨앗";
        private const string Picture = "그림";
        private const string Quit = "끝";
        private const string Press = "단추";

        private TalkOrder(string text)
        {
            BallNumber = null;
            PocketNumber = null;
            PowerPercent = null;
            Degrees = null;
            SeatNumber = null;
            Hour = null;
            SeedNumber = null;
            IsLook = false;
            IsQuit = false;
            IsUnderstood = true;
            ButtonText = null;
            bool isPicture = false;

            // 단추의 글에는 다른 말도 들 수 있어 뒤를 통째로 읽는다
            string whole = text.Trim();
            if (whole.StartsWith(Press, StringComparison.Ordinal))
            {
                ButtonText = whole.Substring(Press.Length).Trim();
                IsUnderstood = ButtonText.Length > 0;
                return;
            }

            string[] words = text.Replace(",", " ").Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < words.Length; i++)
            {
                switch (words[i])
                {
                    case Look:
                        IsLook = true;
                        continue;
                    case Picture:
                        isPicture = true;
                        continue;
                    case Quit:
                        IsQuit = true;
                        continue;
                }

                double? number = i + 1 < words.Length && double.TryParse(words[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out double read) ? read : (double?)null;
                switch (words[i])
                {
                    case Ball:
                        BallNumber = (int?)number;
                        break;
                    case Pocket:
                        PocketNumber = (int?)number;
                        break;
                    case Power:
                        PowerPercent = number;
                        break;
                    case Angle:
                        Degrees = number;
                        break;
                    case Seat:
                        SeatNumber = (int?)number;
                        break;
                    case Match:
                        Hour = (int?)number;
                        break;
                    case Seed:
                        SeedNumber = (int?)number;
                        break;
                    default:
                        number = null;
                        break;
                }

                if (number == null) IsUnderstood = false;
                i++;
            }

            bool isShot = BallNumber != null || Degrees != null;
            int kinds = (isShot ? 1 : 0) + (SeatNumber != null ? 1 : 0) + (Hour != null ? 1 : 0) + (isPicture ? 1 : 0) + (IsQuit ? 1 : 0);
            if (kinds != 1 || (BallNumber != null && Degrees != null)) IsUnderstood = false;
            if ((PocketNumber != null && BallNumber == null) || (PowerPercent != null && !isShot) || (SeedNumber != null && Hour == null)) IsUnderstood = false;
            if (PowerPercent <= 0.0 || PowerPercent > 100.0) IsUnderstood = false;
        }

        public int? BallNumber { get; }
        public int? PocketNumber { get; }

        /// <summary>1–100. 없으면 겨누기만 한다.</summary>
        public double? PowerPercent { get; }

        /// <summary>화면의 위쪽에서 시계 방향으로 잰 도.</summary>
        public double? Degrees { get; }
        public int? SeatNumber { get; }
        public int? Hour { get; }
        public int? SeedNumber { get; }

        /// <summary>누를 단추에 적힌 글.</summary>
        public string ButtonText { get; }

        /// <summary>해 보기만 하고 정하지 않는다.</summary>
        public bool IsLook { get; }
        public bool IsQuit { get; }

        /// <summary>쓰는 법에 맞는 말인가.</summary>
        public bool IsUnderstood { get; }

        public static TalkOrder Parse(string text) => new TalkOrder(text);
    }
}
#endif
