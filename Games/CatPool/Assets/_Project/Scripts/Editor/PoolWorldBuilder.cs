using UnityEditor;
using CatGames.UI.Editor;

namespace CatGames.CatPool.Editor
{
    /// <summary>
    /// 이 게임의 에셋을 한 번에 다시 만든다: 프로젝트 구성, 데이터, 그림과 아틀라스, 소리, 현지화, 씬 넷. 두 번 돌려도 같다.
    /// 배치 모드에서는 `-executeMethod CatGames.CatPool.Editor.PoolWorldBuilder.Build` 로 부른다.
    /// TMP 필수 리소스가 없으면 TmpEssentials.ImportFromCommandLine 을 먼저 돌린다.
    /// </summary>
    public static class PoolWorldBuilder
    {
        [MenuItem("CatGames/Pool/Rebuild World (overwrites scenes)")]
        public static void Build()
        {
            ProjectSetup.Apply();
            TmpEssentials.BreakHangulAtSpaces();
            PoolDataBuilder.Build();
            CaromDataBuilder.Build();
            PoolArtBuilder.Build();
            PoolLooksBuilder.Build();
            CaromLooksBuilder.Build();
            PoolAudioBuilder.Build();
            PoolLocalization.Build();
            PoolSceneBuilder.Build();
            CaromSceneBuilder.Build();

            // 빌더가 빈 폴더를 채운 뒤에 다시 맞춘다 (처음 돌릴 때와 두 번째가 같게)
            ProjectSetup.SyncKeepFiles();
            AssetDatabase.SaveAssets();
        }
    }
}
