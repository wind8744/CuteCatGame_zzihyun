using System;

namespace CatGames.CatMakja.Progress
{
    /// <summary>저장 파일의 참거짓: 0 과 1 만 쓴다. 다른 값은 우리가 쓴 것이 아니므로 던져서 원본이 남게 한다 (ADR 0002).</summary>
    internal static class SaveFlag
    {
        /// <summary>키가 빠진 글을 읽었을 때 남는 값.</summary>
        public const int Missing = -1;

        private const int No = 0;
        private const int Yes = 1;

        public static int Write(bool value)
        {
            return value ? Yes : No;
        }

        public static bool Read(int value, string field)
        {
            if (value != No && value != Yes) throw new FormatException("참거짓이 아닌 값이다: " + field + " = " + value);
            return value == Yes;
        }
    }
}
