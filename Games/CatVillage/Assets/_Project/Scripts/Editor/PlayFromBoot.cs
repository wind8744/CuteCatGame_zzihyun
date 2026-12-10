using UnityEditor;
using UnityEditor.SceneManagement;

namespace CatGames.CatVillage.Editor
{
    /// <summary>어느 씬이 열려 있든 Boot 씬부터 플레이를 시작한다.</summary>
    public static class PlayFromBoot
    {
        private const string BootScenePath = "Assets/_Project/Scenes/Boot.unity";
        private const string MenuPath = "CatGames/Play From Boot";

        /// <summary>플레이의 시작 씬을 Boot 로 정하고 플레이 모드에 들어간다. 커맨드라인(-executeMethod)에서도 부른다.</summary>
        [MenuItem(MenuPath)]
        public static void Play()
        {
            // 게임의 서비스 초기화가 Boot 에 있어서, 다른 씬에서 바로 시작하면 서비스가 없다.
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootScenePath);

            // 에디터가 막 뜬 직후에는 창이 준비되지 않았을 수 있어 한 박자 뒤에 들어간다.
            EditorApplication.delayCall += EditorApplication.EnterPlaymode;
        }

        [MenuItem(MenuPath, true)]
        private static bool CanPlay()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }
    }
}
