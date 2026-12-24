using UnityEditor;
using CatGames.UI.Editor;

namespace CatGames.CatGolf.Editor
{
    /// <summary>
    /// 이 게임의 에셋을 한 번에 다시 만든다: 프로젝트 구성, 수치, 그림, 볼 때만 읽는 묶음, 소리, 홀의 에셋, 현지화, 씬 셋. 두 번 돌려도 같다 (씬은 fileID 만 다르다).
    /// 배치 모드에서는 `-executeMethod CatGames.CatGolf.Editor.GolfWorldBuilder.Build` 로 부른다.
    /// TMP 필수 리소스가 없으면 TmpEssentials.ImportFromCommandLine 을 먼저 돌린다.
    /// </summary>
    public static class GolfWorldBuilder
    {
        [MenuItem("CatGames/Golf/Rebuild World (overwrites scenes)")]
        public static void Build()
        {
            ProjectSetup.Apply();
            TmpEssentials.BreakHangulAtSpaces();
            GolfDataBuilder.Build();
            GolfArtBuilder.Build();
            GolfAudioBuilder.Build();
            PictureBuilder.Build();
            HoleBuilder.Build();
            GolfLocalization.Build();
            GolfSceneBuilder.Build();

            // 빌더가 빈 폴더를 채운 뒤에 다시 맞춘다 (처음 돌릴 때와 두 번째가 같게)
            ProjectSetup.SyncKeepFiles();
            AssetDatabase.SaveAssets();
        }
    }
}
