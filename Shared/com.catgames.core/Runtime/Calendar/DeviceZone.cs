using System;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace CatGames.Core.Calendar
{
    /// <summary>기기의 시간대를 읽는 한 자리. iOS 에서는 시스템에 바로 묻는다 (Plugins/iOS/CatGamesDeviceZone.mm).</summary>
    public static class DeviceZone
    {
        /// <summary>그 순간(유닉스 초)에 기기의 시간대가 UTC 보다 앞선 초. 여름 시간도 든다.</summary>
        public static int ReadOffset(long utc)
        {
#if UNITY_IOS && !UNITY_EDITOR
            return CatGamesUtcOffset(utc);
#else
            // .NET 은 시간대를 한 번 읽고 기억한다. 앱을 켜 둔 채 비행기에서 내린 사람의 오늘이 맞게 다시 읽는다.
            TimeZoneInfo.ClearCachedData();
            return OffsetOf(TimeZoneInfo.Local, utc);
#endif
        }

        /// <summary>그 순간에 그 시간대가 UTC 보다 앞선 초.</summary>
        public static int OffsetOf(TimeZoneInfo zone, long utc)
        {
            if (zone == null) throw new ArgumentNullException(nameof(zone));
            return (int)zone.GetUtcOffset(DateTimeOffset.FromUnixTimeSeconds(utc)).TotalSeconds;
        }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern int CatGamesUtcOffset(long utcSeconds);
#endif
    }
}
