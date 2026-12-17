using System;
using System.Globalization;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 숫자의 글을 미리 만들어 둔다. 시계가 프레임마다 바뀌어도 새 문자열을 만들지 않는다.
    /// 완주는 초(소수 둘째 자리), 미완주는 간 거리의 % 로 적는다 (허브 §4.3). 두 팀의 % 가 같으면 소수 한 자리까지 적는다.
    /// </summary>
    internal static class NumberText
    {
        /// <summary>1 초를 나눈 수. 시계와 기록의 단위다.</summary>
        public const int PerSecond = 100;

        /// <summary>1% 를 나눈 수.</summary>
        public const int PerPercent = 10;

        /// <summary>WriteSeconds 가 적는 가장 긴 글의 글자 수 ("99.99").</summary>
        public const int SecondsLength = 5;

        private const float Percent = 100f;
        private const string WholeFormat = "0";
        private const string HundredthFormat = "00";

        // 바뀌지 않는 글이라 실행이 끝나도 남아 있어도 된다
        [NoAutoStaticsCleanup] private static readonly string[] s_whole = Make(100, i => i.ToString(WholeFormat, CultureInfo.InvariantCulture));
        [NoAutoStaticsCleanup] private static readonly string[] s_hundredths = Make(PerSecond, i => "." + i.ToString(HundredthFormat, CultureInfo.InvariantCulture));
        [NoAutoStaticsCleanup] private static readonly string[] s_percents = Make(101, i => i.ToString(WholeFormat, CultureInfo.InvariantCulture) + "%");
        [NoAutoStaticsCleanup] private static readonly string[] s_tenths = Make(101 * PerPercent, i => (i / PerPercent).ToString(WholeFormat, CultureInfo.InvariantCulture) + "." + (i % PerPercent).ToString(WholeFormat, CultureInfo.InvariantCulture) + "%");

        /// <summary>초를 화면의 단위(1/100 초)로. 모든 화면이 같은 값으로 맞춘다.</summary>
        public static int ToHundredths(float seconds)
        {
            return Mathf.RoundToInt(Mathf.Max(0f, seconds) * PerSecond);
        }

        /// <summary>간 거리 (0..1)를 % 로. 다 가지 못했으면 100 이 되지 않게 버린다.</summary>
        public static int ToPercent(float progress)
        {
            return Mathf.Clamp(Mathf.FloorToInt(progress * Percent), 0, 100);
        }

        /// <summary>간 거리 (0..1)를 0.1% 의 수로. 버린다.</summary>
        public static int ToTenths(float progress)
        {
            return Mathf.Clamp(Mathf.FloorToInt(progress * Percent * PerPercent), 0, 100 * PerPercent);
        }

        public static string Whole(int value)
        {
            return s_whole[Mathf.Clamp(value, 0, s_whole.Length - 1)];
        }

        /// <summary>1/100 초의 자리 (".42").</summary>
        public static string Hundredths(int value)
        {
            return s_hundredths[value % PerSecond];
        }

        public static string PercentOf(int value)
        {
            return s_percents[Mathf.Clamp(value, 0, 100)];
        }

        /// <summary>"53.4%".</summary>
        public static string TenthsOf(int value)
        {
            return s_tenths[Mathf.Clamp(value, 0, 100 * PerPercent)];
        }

        /// <summary>"17.42". 새 문자열이라 프레임마다 부르지 않는다.</summary>
        public static string Seconds(int hundredths)
        {
            return Whole(hundredths / PerSecond) + Hundredths(hundredths);
        }

        /// <summary>
        /// "17.42" 를 buffer 에 적고 글자 수를 돌려준다. Seconds 와 같은 글이지만 새 문자열을 만들지 않는다: 프레임마다 바뀌는 시계에 쓴다.
        /// buffer 는 SecondsLength 자보다 짧으면 안 된다.
        /// </summary>
        public static int WriteSeconds(int hundredths, char[] buffer)
        {
            int length = Append(Whole(hundredths / PerSecond), buffer, 0);
            return Append(Hundredths(hundredths), buffer, length);
        }

        private static int Append(string text, char[] buffer, int at)
        {
            for (int i = 0; i < text.Length; i++) buffer[at + i] = text[i];
            return at + text.Length;
        }

        private static string[] Make(int count, Func<int, string> write)
        {
            var texts = new string[count];
            for (int i = 0; i < count; i++) texts[i] = write(i);
            return texts;
        }
    }
}
