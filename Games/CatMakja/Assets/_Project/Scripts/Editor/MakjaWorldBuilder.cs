using System;
using UnityEditor;
using CatGames.Core;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 이 게임의 에셋을 한 번에 다시 만든다: 프로젝트 구성, 현지화, 그림과 소리의 들여오기, 수치 SO, 그림 SO 와 프리팹, 씬 넷. 두 번 돌려도 같다 (씬은 fileID 만 다르다).
    /// 배치 모드에서는 `-executeMethod CatGames.CatMakja.Editor.MakjaWorldBuilder.Build` 로 부른다.
    /// </summary>
    public static class MakjaWorldBuilder
    {
        private const string RewordKeysArg = "-rewordKeys";

        [MenuItem("CatGames/Makja/Rebuild World (overwrites scenes)")]
        public static void Build()
        {
            ProjectSetup.Apply();
            TmpEssentialsImporter.BreakHangulAtSpaces();
            MakjaLocalization.Build();
            MakjaArtBuilder.Build();
            MakjaAudioBuilder.Build();
            ProtoWorldBuilder.Build();
            MakjaAudioBuilder.BuildSets();
            MakjaViewBuilder.Build();
            MakjaSceneBuilder.Build();

            // 빌더가 빈 폴더를 채운 뒤에 다시 맞춘다 (처음 돌릴 때와 두 번째가 같게)
            ProjectSetup.SyncKeepFiles();
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// 표에 이미 있는 글을 고쳤을 때 쓴다 (빌더는 표의 글을 두고 알리기만 한다): 고른 키의 글을 시작 글 (MakjaStrings) 로 다시 쓴다.
        /// 배치 모드: `-executeMethod CatGames.CatMakja.Editor.MakjaWorldBuilder.RewordStrings -rewordKeys room.move,online.intro.meet`.
        /// </summary>
        public static void RewordStrings()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, RewordKeysArg);
            if (at < 0 || at + 1 >= args.Length) throw new ArgumentException("고칠 키가 없다: " + RewordKeysArg + " a,b,c");
            int written = MakjaStrings.Reword(args[at + 1].Split(','));
            CatLog.Info("[MakjaWorldBuilder] RewordStrings: 표의 칸 " + written + " 개를 다시 썼다");
        }
    }
}
