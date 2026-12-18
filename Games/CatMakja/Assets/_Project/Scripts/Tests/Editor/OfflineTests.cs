using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using CatGames.CatMakja.Editor;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>
    /// App Store 의 개인정보 답 "수집 없음" 을 지킨다: 네트워크를 쓰는 코드, 광고·분석·결제 SDK, Unity 의 분석과 진단이 없다.
    /// 하나라도 깨지면 Docs/CatMakja/store/answers.md 의 답과 처리방침부터 다시 쓴다.
    /// </summary>
    public sealed class OfflineTests
    {
        private static readonly string[] RuntimeFolders =
        {
            MakjaPaths.ProjectRoot + "/Scripts/Runtime",
            "../../Shared/com.catgames.core/Runtime",
            "../../Shared/com.catgames.cats/Runtime",
            "../../Shared/com.catgames.ui/Runtime",
            "../../Shared/com.catgames.services/Runtime",
        };

        private static readonly Regex NetworkCode = new Regex(
            @"UnityWebRequest|\bWWW\b|System\.Net|HttpClient|WebSocket|TcpClient|UdpClient|\bPing\b|Unity\.Services|UnityEngine\.Analytics|CrashReport"
            + @"|NSURL(Session|Connection|Request)|CFNetwork|Network/Network\.h|ASIdentifierManager|AppTrackingTransparency|identifierForVendor"
            + @"|OpenURL|deviceUniqueIdentifier|advertisingIdentifier");

        private static readonly Regex OnlinePackage = new Regex(
            @"""com\.unity\.(ads|analytics|purchasing|services\.|modules\.unityanalytics|collab|remote-config|mobile\.notifications|netcode|transport|insights)"
            + @"|firebase|admob|applovin|facebook|appsflyer|adjust|sentry|gameanalytics", RegexOptions.IgnoreCase);

        private static readonly Regex SwitchedOnService = new Regex(@"^\s*(m_Enabled|m_EnableCloudDiagnosticsReporting): 1\s*$", RegexOptions.Multiline);

        [Test]
        public void RuntimeCode_HasNoNetworkOrIdentifierApi()
        {
            var offenders = new List<string>();
            foreach (string folder in RuntimeFolders)
            {
                Assert.IsTrue(Directory.Exists(folder), folder);
                foreach (string file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Where(IsCode))
                {
                    System.Text.RegularExpressions.Match match = NetworkCode.Match(File.ReadAllText(file));
                    if (match.Success) offenders.Add(Path.GetFileName(file) + ": " + match.Value);
                }
            }

            CollectionAssert.IsEmpty(offenders);
        }

        [Test]
        public void Packages_HaveNoOnlineSdk()
        {
            Assert.IsFalse(OnlinePackage.IsMatch(File.ReadAllText("Packages/manifest.json")), "manifest.json");
            Assert.IsFalse(OnlinePackage.IsMatch(File.ReadAllText("Packages/packages-lock.json")), "packages-lock.json");
        }

        [Test]
        public void UnityServices_AreAllSwitchedOff()
        {
            string settings = File.ReadAllText("ProjectSettings/UnityConnectSettings.asset");
            StringAssert.Contains("UnityAnalyticsSettings:", settings);
            Assert.IsFalse(SwitchedOnService.IsMatch(settings), "Unity 의 서비스가 켜져 있다 (Project Settings > Services)");

            SerializedProperty statistics = ProjectSetup.OpenPlayerSettings().FindProperty(ProjectSetup.StatisticsSetting);
            Assert.IsFalse(statistics.boolValue, "기기 통계를 Unity 에 보낸다");
        }

        [Test]
        public void Addressables_LoadOnlyFromTheApp()
        {
            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
            Assert.IsFalse(settings.BuildRemoteCatalog);
            foreach (AddressableAssetGroup group in settings.groups)
            {
                var schema = group.GetSchema<BundledAssetGroupSchema>();
                if (schema == null) continue;
                StringAssert.DoesNotContain("://", schema.LoadPath.GetValue(settings), group.Name);
            }
        }

        [Test]
        public void Checks_OnOffendingText_ReportIt()
        {
            // 검사가 늘 통과하는 것은 아닌지 본다
            Assert.IsTrue(NetworkCode.IsMatch("using var r = UnityWebRequest.Get(url);"));
            Assert.IsTrue(OnlinePackage.IsMatch("\"com.unity.services.core\": \"1.0.0\""));
            Assert.IsTrue(SwitchedOnService.IsMatch("  UnityAnalyticsSettings:\n    m_Enabled: 1\n"));
        }

        private static bool IsCode(string path)
        {
            string extension = Path.GetExtension(path);
            return extension == ".cs" || extension == ".mm" || extension == ".m" || extension == ".h" || extension == ".swift";
        }
    }
}
