using UnityEditor;
using UnityEngine;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;

namespace CatGames.CatVillage.Editor
{
    /// <summary>플레이 중에 날을 건너뛰는 에디터 전용 메뉴. 빌드에 들어가지 않는다 (Editor 어셈블리). DayCycle.SkipAhead 를 부를 뿐이다.</summary>
    public static class DebugMenu
    {
        private const string SkipOneDayPath = "CatGames/Debug/Skip 1 Day";
        private const string SkipSevenDaysPath = "CatGames/Debug/Skip 7 Days";
        private const string SkipToNextSeasonPath = "CatGames/Debug/Skip To Next Season";
        private const int OneDay = 1;
        private const int SevenDays = 7;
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
            if (cycle == null || !cycle.SkipAhead(days))
            {
                Debug.LogWarning(CannotSkipText);
            }
        }
    }
}
