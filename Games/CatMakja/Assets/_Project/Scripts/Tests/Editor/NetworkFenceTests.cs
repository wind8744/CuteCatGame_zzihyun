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
    /// 네트워크의 울타리 (M2 §3.11). 네트워크를 쓰는 코드는 허락된 어셈블리 하나 (CatGames.Net.Transport) 에만 있고, 오프라인 길의 어셈블리는
    /// 그것을 참조하지 않는다. 온라인 패키지는 허용 목록의 것뿐이고, 광고·분석·결제 SDK 와 Unity 의 분석·진단, 웹 요청, 기기 식별자는 어디에도 없다.
    /// App Store 의 개인정보 답이 여기에 기댄다: 하나라도 깨지면 Docs/CatMakja/store/answers.md 의 답과 처리방침부터 다시 쓴다.
    /// 오프라인 한 판이 전송을 열지 않는지는 PlayMode 의 NetworkFencePlayTests 가 본다. UGS (S8) 를 넣을 때 허용 목록을 여기서 넓힌다.
    /// </summary>
    public sealed class NetworkFenceTests
    {
        private const string TransportFolder = "../../Shared/com.catgames.services/Runtime/Net/Transport";
        private const string TransportAssembly = "CatGames.Net.Transport";
        private const string TransportPackage = "com.unity.transport";
        private const string TransportVersion = "6.6.0";

        private static readonly string[] RuntimeFolders =
        {
            MakjaPaths.ProjectRoot + "/Scripts/Runtime",
            "../../Shared/com.catgames.core/Runtime",
            "../../Shared/com.catgames.cats/Runtime",
            "../../Shared/com.catgames.ui/Runtime",
            "../../Shared/com.catgames.services/Runtime",
        };

        // 전송을 참조해도 되는 런타임 어셈블리. 방 서비스 (S5·S6) 가 생기면 여기에 더한다: 경기, 화면, 저장의 어셈블리는 들어오지 않는다.
        private static readonly string[] MayReferenceTheTransport = { TransportAssembly };

        // 전송 패키지가 끌고 오는 것 (모두 에디터에 든 패키지다)
        private static readonly string[] TransportDependencies = { "com.unity.collections", "com.unity.burst", "com.unity.mathematics" };

        // 어디에도 없어야 하는 것: 웹 요청, 소켓을 직접 쓰기, Unity 의 서비스와 분석, 기기 식별자 (허락된 폴더에도 없다)
        private static readonly Regex WebOrIdentifierCode = new Regex(
            @"UnityWebRequest|\bWWW\b|System\.Net|HttpClient|WebSocket|TcpClient|UdpClient|\bPing\b|Unity\.Services|UnityEngine\.Analytics|CrashReport"
            + @"|NSURL(Session|Connection|Request)|CFNetwork|Network/Network\.h|ASIdentifierManager|AppTrackingTransparency|identifierForVendor"
            + @"|OpenURL|deviceUniqueIdentifier|advertisingIdentifier");

        // 허락된 폴더 밖에는 없어야 하는 것: 전송 패키지와 그것을 감싼 채널
        private static readonly Regex TransportCode = new Regex(
            @"Unity\.Networking|\bNetworkDriver\b|\bNetworkEndpoint\b|\bNetworkConnection\b|\bNetworkSettings\b|\bNetworkPipeline\b|CatGames\.Net\.Transport|\bTransportChannel\b");

        // 허용 목록에 없는 온라인 패키지 (전송 하나만 뺐다)
        private static readonly Regex OnlinePackage = new Regex(
            @"""com\.unity\.(ads|analytics|purchasing|services\.|modules\.unityanalytics|collab|remote-config|mobile\.notifications|netcode|multiplayer|insights)"
            + @"|firebase|admob|applovin|facebook|appsflyer|adjust|sentry|gameanalytics", RegexOptions.IgnoreCase);

        private static readonly Regex TransportLock = new Regex(
            @"""com\.unity\.transport"": \{\s*""version"": ""([^""]+)"",\s*""depth"": \d+,\s*""source"": ""([^""]+)"",\s*""dependencies"": \{([^}]*)\}");

        private static readonly Regex PackageName = new Regex(@"""(com\.[^""]+)""\s*:");

        private static readonly Regex SwitchedOnService = new Regex(@"^\s*(m_Enabled|m_EnableCloudDiagnosticsReporting): 1\s*$", RegexOptions.Multiline);

        [Test]
        public void RuntimeCode_HasNoWebOrIdentifierApi()
        {
            var offenders = new List<string>();
            int files = 0;
            foreach (string file in RuntimeCode())
            {
                files++;
                System.Text.RegularExpressions.Match match = WebOrIdentifierCode.Match(File.ReadAllText(file));
                if (match.Success) offenders.Add(Path.GetFileName(file) + ": " + match.Value);
            }

            Assert.Greater(files, 100, "소스를 찾지 못했다");
            CollectionAssert.IsEmpty(offenders);
        }

        [Test]
        public void RuntimeCode_UsesTheTransportOnlyInItsOwnAssembly()
        {
            var offenders = new List<string>();
            int inside = 0;
            string allowed = Path.GetFullPath(TransportFolder) + Path.DirectorySeparatorChar;
            foreach (string file in RuntimeCode())
            {
                System.Text.RegularExpressions.Match match = TransportCode.Match(File.ReadAllText(file));
                if (!match.Success) continue;
                if (Path.GetFullPath(file).StartsWith(allowed, System.StringComparison.Ordinal)) inside++;
                else offenders.Add(Path.GetFileName(file) + ": " + match.Value);
            }

            Assert.Greater(inside, 0, "허락된 폴더에서 전송을 찾지 못했다: 검사가 엉뚱한 곳을 본다");
            CollectionAssert.IsEmpty(offenders, "전송은 " + TransportAssembly + " 에서만 쓴다 (게임 코드에는 전송의 using 이 없다)");
        }

        [Test]
        public void RuntimeAssemblies_OnTheOfflinePath_DoNotReferenceTheTransport()
        {
            var offenders = new List<string>();
            int seen = 0;
            foreach (string folder in RuntimeFolders)
            {
                foreach (string file in Directory.GetFiles(folder, "*.asmdef", SearchOption.AllDirectories))
                {
                    seen++;
                    string text = File.ReadAllText(file);
                    string name = Path.GetFileNameWithoutExtension(file);
                    if (name == TransportAssembly)
                    {
                        // 스스로 끼어들지 않는다: 이름을 적은 어셈블리만 참조하고, 전송 패키지가 있는 프로젝트에서만 컴파일된다
                        StringAssert.IsMatch("\"autoReferenced\"\\s*:\\s*false", text, name);
                        StringAssert.IsMatch("\"defineConstraints\"\\s*:\\s*\\[\\s*\"CATGAMES_HAS_TRANSPORT\"", text, name);
                        StringAssert.Contains("\"name\": \"" + TransportPackage + "\"", text, name);
                        continue;
                    }

                    if (!text.Contains("\"" + TransportAssembly + "\"") && !text.Contains("\"Unity.Networking.Transport\"")) continue;
                    if (!MayReferenceTheTransport.Contains(name)) offenders.Add(name);
                }
            }

            Assert.Greater(seen, 5, "어셈블리 정의를 찾지 못했다");
            CollectionAssert.IsEmpty(offenders, "오프라인 길의 어셈블리가 전송을 참조한다");
        }

        [Test]
        public void Packages_HaveOnlyTheAllowedOnlinePackage()
        {
            string manifest = File.ReadAllText("Packages/manifest.json");
            string packagesLock = File.ReadAllText("Packages/packages-lock.json");
            Assert.IsFalse(OnlinePackage.IsMatch(manifest), "manifest.json");
            Assert.IsFalse(OnlinePackage.IsMatch(packagesLock), "packages-lock.json");

            // 허락된 것은 Unity Transport 하나, 정해 둔 판, 에디터에 든 것 (받아 오는 것이 없다)
            StringAssert.Contains("\"" + TransportPackage + "\": \"" + TransportVersion + "\"", manifest);
            System.Text.RegularExpressions.Match entry = TransportLock.Match(packagesLock);
            Assert.IsTrue(entry.Success, "packages-lock.json 에 전송이 없다");
            Assert.AreEqual(TransportVersion, entry.Groups[1].Value);
            Assert.AreEqual("builtin", entry.Groups[2].Value);
            string[] dependencies = PackageName.Matches(entry.Groups[3].Value).Cast<System.Text.RegularExpressions.Match>().Select(m => m.Groups[1].Value).ToArray();
            CollectionAssert.IsSubsetOf(dependencies, TransportDependencies, "전송이 끌고 오는 패키지가 달라졌다");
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
            Assert.IsTrue(WebOrIdentifierCode.IsMatch("using var r = UnityWebRequest.Get(url);"));
            Assert.IsTrue(WebOrIdentifierCode.IsMatch("var socket = new System.Net.Sockets.UdpClient(0);"));
            Assert.IsTrue(TransportCode.IsMatch("using Unity.Networking.Transport;"));
            Assert.IsTrue(TransportCode.IsMatch("var channel = TransportChannel.HostLoopback(settings);"));
            Assert.IsTrue(OnlinePackage.IsMatch("\"com.unity.services.core\": \"1.0.0\""));
            Assert.IsTrue(OnlinePackage.IsMatch("\"com.unity.netcode.gameobjects\": \"2.0.0\""));
            Assert.IsTrue(OnlinePackage.IsMatch("\"com.unity.services.multiplayer\": \"1.0.0\""));
            Assert.IsFalse(OnlinePackage.IsMatch("\"com.unity.transport\": \"6.6.0\""), "허락된 패키지다");
            Assert.IsTrue(SwitchedOnService.IsMatch("  UnityAnalyticsSettings:\n    m_Enabled: 1\n"));
        }

        private static IEnumerable<string> RuntimeCode()
        {
            foreach (string folder in RuntimeFolders)
            {
                Assert.IsTrue(Directory.Exists(folder), folder);
                foreach (string file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Where(IsCode))
                {
                    yield return file;
                }
            }
        }

        private static bool IsCode(string path)
        {
            string extension = Path.GetExtension(path);
            return extension == ".cs" || extension == ".mm" || extension == ".m" || extension == ".h" || extension == ".swift";
        }
    }
}
