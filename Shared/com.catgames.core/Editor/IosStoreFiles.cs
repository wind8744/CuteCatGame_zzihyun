using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor.iOS.Xcode;

namespace CatGames.Core.Editor
{
    /// <summary>
    /// 뽑은 Xcode 프로젝트에 App Store 제출에 필요한 것을 넣는다: 암호화 답, 언어마다의 앱 이름, 개인정보 매니페스트. 사람이 Xcode 에서 손댈 것은 서명뿐이다.
    /// 추적도 수집도 하지 않고 암호를 쓰지 않는 게임에만 맞다. 게임의 IPostprocessBuildWithReport 가 부른다. 그 클래스를 `#if UNITY_IOS` 로 감싸지 않는다:
    /// 배치 모드에서 플랫폼을 바꿔 바로 빌드하면 도메인 리로드가 없어 그 코드가 통째로 빠진다 (실측).
    /// </summary>
    public static class IosStoreFiles
    {
        /// <summary>개인정보 매니페스트의 파일 이름.</summary>
        public const string PrivacyManifest = "PrivacyInfo.xcprivacy";

        private const string InfoPlist = "Info.plist";
        private const string AppFolder = "Unity-iPhone";
        private const string NameStrings = "InfoPlist.strings";

        /// <summary>output 의 Xcode 프로젝트를 고친다. 이미 고친 프로젝트에 다시 불러도 같다.</summary>
        public static void Apply(string output, IReadOnlyList<IosAppName> names)
        {
            WriteInfo(Path.Combine(output, InfoPlist), names);

            string projectPath = PBXProject.GetPBXProjectPath(output);
            var project = new PBXProject();
            project.ReadFromFile(projectPath);
            string app = project.GetUnityMainTargetGuid();

            WritePrivacy(Path.Combine(output, AppFolder, PrivacyManifest));
            AddToApp(project, app, AppFolder + "/" + PrivacyManifest, false);
            foreach (IosAppName name in names)
            {
                string folder = name.LocaleCode + ".lproj";
                Directory.CreateDirectory(Path.Combine(output, folder));
                File.WriteAllText(Path.Combine(output, folder, NameStrings), NamesFor(name));
                AddToApp(project, app, folder, true);
            }

            project.WriteToFile(projectPath);
        }

        /// <summary>Info.plist 에 암호화 답과 언어 목록을 적는다. 다른 값은 그대로 둔다.</summary>
        public static void WriteInfo(string path, IReadOnlyList<IosAppName> names)
        {
            if (names == null || names.Count == 0) throw new ArgumentException("앱의 이름이 하나도 없다", nameof(names));
            var plist = new PlistDocument();
            plist.ReadFromFile(path);

            // 앱이 스스로 암호를 쓰지 않는다. 이 줄이 없으면 빌드를 올릴 때마다 App Store Connect 가 묻는다.
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            PlistElementArray languages = plist.root.CreateArray("CFBundleLocalizations");
            foreach (IosAppName name in names) languages.AddString(name.LocaleCode);
            plist.WriteToFile(path);
        }

        /// <summary>그 언어의 InfoPlist.strings 의 글.</summary>
        public static string NamesFor(IosAppName name)
        {
            return "CFBundleDisplayName = \"" + Escape(name.HomeName) + "\";\nCFBundleName = \"" + Escape(name.FullName) + "\";\n";
        }

        /// <summary>개인정보 매니페스트를 쓴다: 추적 없음, 수집 없음, 이유가 필요한 API 넷.</summary>
        public static void WritePrivacy(string path)
        {
            var plist = new PlistDocument();
            plist.root.SetBoolean("NSPrivacyTracking", false);
            plist.root.CreateArray("NSPrivacyTrackingDomains");
            plist.root.CreateArray("NSPrivacyCollectedDataTypes");
            PlistElementArray types = plist.root.CreateArray("NSPrivacyAccessedAPITypes");

            // 쓰는 것은 우리 코드가 아니라 Unity 이고, Unity 의 프레임워크가 적은 것을 앱에도 같은 값으로 적는다.
            // C617.1 앱 폴더의 파일 시각, 35F9.1 앱 안에서 흐른 시간, E174.1 쓰기 전의 남은 자리, CA92.1 앱 자신의 UserDefaults.
            AddReason(types, "NSPrivacyAccessedAPICategoryFileTimestamp", "C617.1");
            AddReason(types, "NSPrivacyAccessedAPICategorySystemBootTime", "35F9.1");
            AddReason(types, "NSPrivacyAccessedAPICategoryDiskSpace", "E174.1");
            AddReason(types, "NSPrivacyAccessedAPICategoryUserDefaults", "CA92.1");
            plist.WriteToFile(path);
        }

        private static void AddReason(PlistElementArray types, string category, string reason)
        {
            PlistElementDict type = types.AddDict();
            type.SetString("NSPrivacyAccessedAPIType", category);
            type.CreateArray("NSPrivacyAccessedAPITypeReasons").AddString(reason);
        }

        private static void AddToApp(PBXProject project, string target, string path, bool isFolder)
        {
            if (project.ContainsFileByProjectPath(path)) return;
            string file = isFolder ? project.AddFolderReference(path, path) : project.AddFile(path, path);
            project.AddFileToBuild(target, file);
        }

        private static string Escape(string text)
        {
            return text.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }
    }
}
