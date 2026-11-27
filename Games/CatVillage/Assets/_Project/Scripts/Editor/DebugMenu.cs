using UnityEditor;
using UnityEngine;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 플레이 중에 날을 건너뛰는 에디터 전용 메뉴. 빌드에 들어가지 않는다 (Editor 어셈블리). DayCycle.SkipAhead 를 부를 뿐이다.
    /// 깨어서 맞은 날처럼 건너뛴다: 계절의 첫날을 지나면 밭이 정리된다 (오프라인으로 지난 날에는 정리하지 않으므로 여기서만 눈으로 볼 수 있다).
    /// </summary>
    public static class DebugMenu
    {
        private const string SkipOneDayPath = "CatGames/Debug/Skip 1 Day";
        private const string SkipSevenDaysPath = "CatGames/Debug/Skip 7 Days";
        private const string SkipToNextSeasonPath = "CatGames/Debug/Skip To Next Season";
        private const int OneDay = 1;
        private const int SevenDays = 7;
        // 건너뛴 날을 자리를 비운 사이의 날로 알리지 않는다. 계절의 정리가 일어난다.
        private const bool SkipWhileAway = false;
        private const string CannotSkipText = "[DebugMenu] 지금은 건너뛸 수 없다: 다른 창이 떠 있거나 지역을 옮기는 중이다";

        [MenuItem(SkipOneDayPath)]
        public static void SkipOneDay()
        {
            Skip(Object.FindAnyObjectByType<DayCycle>(), OneDay);
        }

        [MenuItem(SkipSevenDaysPath)]
        public static void SkipSevenDays()
        {
            Skip(Object.FindAnyObjectByType<DayCycle>(), SevenDays);
        }

        [MenuItem(SkipToNextSeasonPath)]
        public static void SkipToNextSeason()
        {
            var cycle = Object.FindAnyObjectByType<DayCycle>();
            var settings = AssetDatabase.LoadAssetAtPath<SeasonSettings>(PlaceholderSeasons.SettingsAssetPath);
            if (cycle == null || settings == null)
            {
                Debug.LogWarning(CannotSkipText);
                return;
            }

            // 다음 계절의 첫날에 닿는 날 수. 1 이상이고 한 계절의 날 수 이하다.
            Skip(cycle, settings.DaysPerSeason - settings.GetDayOfSeason(cycle.Day) + 1);
        }

        [MenuItem(SkipOneDayPath, true)]
        private static bool ValidateSkipOneDay()
        {
            return EditorApplication.isPlaying;
        }

        [MenuItem(SkipSevenDaysPath, true)]
        private static bool ValidateSkipSevenDays()
        {
            return EditorApplication.isPlaying;
        }

        [MenuItem(SkipToNextSeasonPath, true)]
        private static bool ValidateSkipToNextSeason()
        {
            return EditorApplication.isPlaying;
        }

        private static void Skip(DayCycle cycle, int days)
        {
            if (cycle == null || !cycle.SkipAhead(days, SkipWhileAway))
            {
                Debug.LogWarning(CannotSkipText);
            }
        }
    }
}
