using System;
using System.Globalization;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 숫자의 글을 미리 만들어 둔다. 시계가 프레임마다 바뀌어도 새 문자열을 만들지 않는다.
    /// 완주는 초(소수 둘째 자리), 미완주는 간 거리의 % 로 적는다 (허브 §4.3).
    /// </summary>
    internal static class NumberText
    {
        /// <summary>1 초를 나눈 수. 시계와 기록의 단위다.</summary>
        public const int PerSecond = 100;

        private const float Percent = 100f;
        private const string WholeFormat = "0";
        private const string HundredthFormat = "00";

        // 바뀌지 않는 글이라 실행이 끝나도 남아 있어도 된다
        [NoAutoStaticsCleanup] private static readonly string[] s_whole = Make(100, i => i.ToString(WholeFormat, CultureInfo.InvariantCulture));
        [NoAutoStaticsCleanup] private static readonly string[] s_hundredths = Make(PerSecond, i => "." + i.ToString(HundredthFormat, CultureInfo.InvariantCulture));
        [NoAutoStaticsCleanup] private static readonly string[] s_percents = Make(101, i => i.ToString(WholeFormat, CultureInfo.InvariantCulture) + "%");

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

        /// <summary>"17.42". 새 문자열이라 프레임마다 부르지 않는다.</summary>
        public static string Seconds(int hundredths)
        {
            return Whole(hundredths / PerSecond) + Hundredths(hundredths);
        }

        private static string[] Make(int count, Func<int, string> write)
        {
            var texts = new string[count];
            for (int i = 0; i < count; i++) texts[i] = write(i);
            return texts;
        }
    }
}
