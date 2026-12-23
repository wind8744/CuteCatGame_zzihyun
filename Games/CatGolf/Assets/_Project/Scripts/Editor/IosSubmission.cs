using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using CatGames.Core.Editor;

namespace CatGames.CatGolf.Editor
{
    /// <summary>
    /// 뽑은 Xcode 프로젝트에 이 게임의 이름과 App Store 제출에 필요한 것을 넣는다. 넣는 일은 공통 패키지의 IosStoreFiles 가 한다.
    /// `#if UNITY_IOS` 로 감싸지 않는다 (까닭은 IosStoreFiles 에).
    /// </summary>
    internal sealed class IosSubmission : IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.iOS) return;
            IosStoreFiles.Apply(report.summary.outputPath, GameName.ForIos());
        }
    }
}
