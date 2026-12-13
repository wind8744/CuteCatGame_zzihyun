using UnityEditor;
using UnityEngine;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 플레이 중에 날을 건너뛰는 에디터 전용 메뉴. 빌드에 들어가지 않는다 (Editor 어셈블리). DayCycle.SkipAhead 를 부를 뿐이다.
    /// 털 색 메뉴는 플레이어의 털을 바꿔 그림이 바로 바뀌는 것을 본다 (고르는 화면은 M10b S5). PlayerFurController.SetFur 를 부를 뿐이다.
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
        private const string FurCheeseTabbyPath = "CatGames/Debug/Player Fur/Cheese Tabby";
        private const string FurTuxedoPath = "CatGames/Debug/Player Fur/Tuxedo";
        private const string FurGreyTabbyPath = "CatGames/Debug/Player Fur/Grey Tabby";
        private const string CannotSetFurText = "[DebugMenu] 털을 바꿀 수 없다: 게임 씬이 아니거나 후보에 없는 털이다";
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

        [MenuItem(FurCheeseTabbyPath)]
        public static void SetFurCheeseTabby()
        {
            SetFur(PaintedCats.DefaultFurId);
        }

        [MenuItem(FurTuxedoPath)]
        public static void SetFurTuxedo()
        {
            SetFur(PaintedCats.FurIds()[1]);
        }

        [MenuItem(FurGreyTabbyPath)]
        public static void SetFurGreyTabby()
        {
            SetFur(PaintedCats.FurIds()[2]);
        }

        [MenuItem(FurCheeseTabbyPath, true)]
        [MenuItem(FurTuxedoPath, true)]
        [MenuItem(FurGreyTabbyPath, true)]
        private static bool ValidateSetFur()
        {
            return EditorApplication.isPlaying;
        }

        private static void SetFur(string furId)
        {
            var fur = Object.FindAnyObjectByType<PlayerFurController>();
            if (fur == null || !fur.SetFur(furId))
            {
                Debug.LogWarning(CannotSetFurText);
            }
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
