using System;

namespace CatGames.Core.Save
{
    /// <summary>저장 파일의 참거짓: 0 과 1 만 쓴다. 다른 값은 우리가 쓴 것이 아니므로 던져서 원본이 남게 한다 (ADR 0002).</summary>
    public static class SaveFlag
    {
        /// <summary>필드의 처음 값으로 둔다. JsonUtility 는 빠진 키를 알리지 않으므로 이 값이 남은 것으로 알아본다.</summary>
        public const int Missing = -1;

        private const int No = 0;
        private const int Yes = 1;

        public static int Write(bool value)
        {
            return value ? Yes : No;
        }

        /// <param name="field">던질 때 적을 이름.</param>
        public static bool Read(int value, string field)
        {
            if (value != No && value != Yes) throw new FormatException("참거짓이 아닌 값이다: " + field + " = " + value);
            return value == Yes;
        }
    }
}
