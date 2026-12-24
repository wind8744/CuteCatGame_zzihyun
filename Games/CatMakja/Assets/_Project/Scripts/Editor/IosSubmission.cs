using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.iOS.Xcode;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 뽑은 Xcode 프로젝트에 App Store 제출에 필요한 것을 넣는다: 암호화 답, 언어마다의 앱 이름, 개인정보 매니페스트. 사람이 Xcode 에서 손댈 것은 서명뿐이다.
    /// `#if UNITY_IOS` 로 감싸지 않는다. 배치 모드에서 플랫폼을 바꿔 바로 빌드하면 도메인 리로드가 없어 그 코드가 통째로 빠진다 (실측).
    /// </summary>
    internal sealed class IosSubmission : IPostprocessBuildWithReport
    {
        internal const string InfoPlist = "Info.plist";
        internal const string AppFolder = "Unity-iPhone";
        internal const string PrivacyManifest = "PrivacyInfo.xcprivacy";
        internal const string NameStrings = "InfoPlist.strings";

        // 이유가 필요한 API 와 그 이유의 코드. 쓰는 것은 우리 코드가 아니라 Unity 이고, Unity 의 프레임워크가 적은 것을 앱에도 같은 값으로 적는다.
        // C617.1 앱 폴더의 파일 시각, 35F9.1 앱 안에서 흐른 시간, E174.1 쓰기 전의 남은 자리, CA92.1 앱 자신의 UserDefaults.
        internal static readonly string[,] RequiredReasons =
        {
            { "NSPrivacyAccessedAPICategoryFileTimestamp", "C617.1" },
            { "NSPrivacyAccessedAPICategorySystemBootTime", "35F9.1" },
            { "NSPrivacyAccessedAPICategoryDiskSpace", "E174.1" },
            { "NSPrivacyAccessedAPICategoryUserDefaults", "CA92.1" },
        };

        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform == BuildTarget.iOS) Apply(report.summary.outputPath);
        }

        /// <summary>output 의 Xcode 프로젝트를 고친다. 이미 고친 프로젝트에 다시 불러도 같다.</summary>
        internal static void Apply(string output)
        {
            WriteInfo(Path.Combine(output, InfoPlist));

            string projectPath = PBXProject.GetPBXProjectPath(output);
            var project = new PBXProject();
            project.ReadFromFile(projectPath);
            string app = project.GetUnityMainTargetGuid();

            WritePrivacy(Path.Combine(output, AppFolder, PrivacyManifest));
            AddToApp(project, app, AppFolder + "/" + PrivacyManifest, false);
            foreach (string code in MakjaStrings.LocaleCodes())
            {
                string folder = code + ".lproj";
                Directory.CreateDirectory(Path.Combine(output, folder));
                File.WriteAllText(Path.Combine(output, folder, NameStrings), NamesFor(code));
                AddToApp(project, app, folder, true);
            }

            project.WriteToFile(projectPath);
        }

        private static void AddToApp(PBXProject project, string target, string path, bool isFolder)
        {
            if (project.ContainsFileByProjectPath(path)) return;
            string file = isFolder ? project.AddFolderReference(path, path) : project.AddFile(path, path);
            project.AddFileToBuild(target, file);
        }

        internal static void WriteInfo(string path)
        {
            var plist = new PlistDocument();
            plist.ReadFromFile(path);

            // 앱이 스스로 암호를 쓰지 않는다. 이 줄이 없으면 빌드를 올릴 때마다 App Store Connect 가 묻는다.
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            PlistElementArray languages = plist.root.CreateArray("CFBundleLocalizations");
            foreach (string code in MakjaStrings.LocaleCodes()) languages.AddString(code);
            plist.WriteToFile(path);
        }

        // 홈 화면의 이름(DisplayName)과 설정 앱 등에 보이는 이름(Name)
        internal static string NamesFor(string code)
        {
            bool isKorean = code == MakjaStrings.KoreanCode;
            return "CFBundleDisplayName = \"" + (isKorean ? GameName.Korean : GameName.EnglishHome) + "\";\n"
                + "CFBundleName = \"" + (isKorean ? GameName.Korean : GameName.English) + "\";\n";
        }

        // 추적도 수집도 하지 않는다 (NetworkFenceTests 가 지킨다)
        internal static void WritePrivacy(string path)
        {
            var plist = new PlistDocument();
            plist.root.SetBoolean("NSPrivacyTracking", false);
            plist.root.CreateArray("NSPrivacyTrackingDomains");
            plist.root.CreateArray("NSPrivacyCollectedDataTypes");
            PlistElementArray types = plist.root.CreateArray("NSPrivacyAccessedAPITypes");
            for (int i = 0; i < RequiredReasons.GetLength(0); i++)
            {
                PlistElementDict type = types.AddDict();
                type.SetString("NSPrivacyAccessedAPIType", RequiredReasons[i, 0]);
                type.CreateArray("NSPrivacyAccessedAPITypeReasons").AddString(RequiredReasons[i, 1]);
            }

            plist.WriteToFile(path);
        }
    }
}
