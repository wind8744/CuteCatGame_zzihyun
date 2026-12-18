using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using CatGames.Core;

namespace CatGames.CatMakja.Editor
{
    /// <summary>맥에서 해 보는 앱을 만든다 (출시용이 아니다). 맵 골라 보기가 보인다.</summary>
    public static class MacPlayBuild
    {
        private const string OutputPath = "Builds/Mac/Makja.app";
        private const string MapPickerDefine = "MAKJA_MAP_PICKER";

        /// <summary>배치 모드에서 -buildTarget StandaloneOSX -executeMethod CatGames.CatMakja.Editor.MacPlayBuild.Build 로 부른다.</summary>
        public static void Build()
        {
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneOSX,
                targetGroup = BuildTargetGroup.Standalone,
                extraScriptingDefines = new[] { MapPickerDefine },
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded) throw new InvalidOperationException("맥 빌드가 실패했다: " + report.summary.result);
            CatLog.Info("[MacPlayBuild] " + OutputPath);
        }
    }
}
