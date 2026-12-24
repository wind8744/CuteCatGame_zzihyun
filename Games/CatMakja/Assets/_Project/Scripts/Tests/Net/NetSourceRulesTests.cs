using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;
using CatGames.Net;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 세션과 채널 인터페이스가 지키는 울타리 (불변식 8): 엔진을 모르고, 벽시계·기기 설정·저장·난수를 읽지 않고, static 상태가 없다.
    /// 엔진을 모르는 어셈블리에는 Unity 의 static 정리 표시를 붙일 수 없으니 static 필드를 아예 두지 않는다 (도메인 리로드를 끈 채로 둔다).
    /// 넷 스텝의 필드는 표로 지킨다: 새 필드는 상태 (Visit 에 더한다) 이거나 까닭과 함께 "상태 아님" 이다.
    /// 전송 어셈블리 (채널 폴더 아래의 Transport) 는 엔진을 알아야 해서 규칙이 따로다: 이 컴퓨터 밖에 묶지 않고, 벽시계·설정·저장을 읽지 않고,
    /// 남은 static 에는 정리 표시가 있다.
    /// </summary>
    public sealed class NetSourceRulesTests
    {
        private const string SessionFolder = "Assets/_Project/Scripts/Runtime/Net";
        private const string ChannelFolder = "../../Shared/com.catgames.services/Runtime/Net";
        private const string TransportFolder = ChannelFolder + "/Transport";
        private const BindingFlags Statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        private static readonly Regex Forbidden = new Regex(
            @"\bUnityEngine\b|\bUnityEditor\b|\bDateTime\b|\bStopwatch\b|\bEnvironment\.|\bSystem\.Random\b|new Random\(|\bGuid\b|\bSystem\.IO\b|\bFile\.|\bThread\b|\bTask\b|\bPlayerPrefs\b|\bDeviceSettings\b|\bServices\.Get\b");

        // 전송 어셈블리가 읽지 않는 것. Stopwatch 는 쓴다 (첫 인사를 기다리는 기한: 단조 시계이고 판의 시간이 아니다).
        // 에디터의 것은 스크립트를 다시 읽기 직전의 정리 하나만 쓴다.
        private static readonly Regex TransportForbidden = new Regex(
            @"\bDateTime\b|\bEnvironment\.|\bSystem\.Random\b|new Random\(|\bGuid\b|\bSystem\.IO\b|\bFile\.|\bThread\b|\bTask\b|\bPlayerPrefs\b|\bDeviceSettings\b|\bServices\.Get\b"
            + @"|\bTime\.|\bApplication\.|\bDebug\.|\bUnityEditor\b(?!\.AssemblyReloadEvents\b)");

        // 이 컴퓨터 밖에 닿는 주소와 길. 릴레이 (S8) 를 얹을 때 이 표를 그 입구에 맞춰 고친다.
        private static readonly Regex BeyondLoopback = new Regex(
            @"\bAnyIpv4\b|\bAnyIpv6\b|\bLoopbackIpv6\b|NetworkEndpoint\.(Parse|TryParse)|\bWithAddress\b|new NetworkEndpoint|\bWithRelayParameters\b|\bRelayServerData\b"
            + @"|\bWebSocketNetworkInterface\b|\bTCPNetworkInterface\b|\bIPCNetworkInterface\b");

        private static readonly Regex EndpointMember = new Regex(@"NetworkEndpoint\.(\w+)");
        private static readonly Regex Interface = new Regex(@"\b(\w*NetworkInterface)\b");
        private static readonly Regex StaticsMark = new Regex(@"\[(No)?AutoStaticsCleanup\]");

        private static readonly string[] StepState =
        {
            "_heldShove", "_heldItem", "_lastShove", "_frame", "_stopLeft", "_sinceStop", "_slowLeft", "_slowRest", "_slowUsed", "_slowSum", "_lastY", "_isRising",
        };

        private static readonly string[] StepNotState =
        {
            "_runner", "_world", // 상태는 러너의 Visit 이 지난다
            "_feel", "_feelPrint", "_seed", // 차림 (Check 로 견준다)
            "_repeatFrames", "_slowFrames", "_restFrames", "_slowPercent", // 생성자가 느낌 값에서 정한 프레임 수
            "_scratch", "_hands", // 걸음마다 다시 채우는 작업 공간
            "_walked", // 마지막 Advance 의 결과 (사건처럼 다음 Advance 가 지운다)
        };

        private static IEnumerable<Assembly> Assemblies()
        {
            yield return typeof(RollbackSession).Assembly;
            yield return typeof(INetChannel).Assembly;
        }

        [Test]
        public void Assemblies_DoNotKnowTheEngine()
        {
            foreach (Assembly assembly in Assemblies())
            {
                string[] engine = assembly.GetReferencedAssemblies().Select(a => a.Name).Where(n => n.StartsWith("Unity", StringComparison.Ordinal)).ToArray();
                Assert.IsEmpty(engine, assembly.GetName().Name + " 이 엔진을 참조한다");
            }

            foreach (string folder in new[] { SessionFolder, ChannelFolder })
            {
                string asmdef = File.ReadAllText(Directory.GetFiles(folder, "*.asmdef").Single());
                StringAssert.IsMatch("\"noEngineReferences\"\\s*:\\s*true", asmdef, folder);
            }
        }

        [Test]
        public void Assemblies_HaveNoStaticState()
        {
            var found = new List<string>();
            foreach (Assembly assembly in Assemblies())
            {
                foreach (Type type in assembly.GetTypes())
                {
                    // 배열 초기값의 바이트 (컴파일러가 만든 읽기 전용 자료)
                    if (type.FullName.StartsWith("<PrivateImplementationDetails>", StringComparison.Ordinal)) continue;
                    foreach (FieldInfo field in type.GetFields(Statics))
                    {
                        if (!field.IsLiteral) found.Add(type.FullName + "." + field.Name);
                    }
                }
            }

            Assert.IsEmpty(found, "static 필드 (const 만 둔다): " + string.Join(", ", found));
        }

        [Test]
        public void Sources_DoNotReadClocksSettingsOrFiles()
        {
            var found = new List<string>();
            int files = 0;
            foreach (string folder in new[] { SessionFolder, ChannelFolder })
            {
                foreach (string path in Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories))
                {
                    // 전송 어셈블리의 규칙은 아래의 Transport_* 시험이 따로 본다
                    if (IsTransportSource(path)) continue;
                    files++;
                    foreach (KeyValuePair<int, string> line in CodeLines(path))
                    {
                        if (Forbidden.IsMatch(line.Value)) found.Add(Path.GetFileName(path) + ":" + line.Key + " " + line.Value.Trim());
                    }
                }
            }

            Assert.Greater(files, 20, "소스를 찾지 못했다");
            Assert.IsEmpty(found, string.Join("\n", found));
        }

        [Test]
        public void Transport_DoesNotReadWallClocksSettingsOrFiles()
        {
            var found = new List<string>();
            string[] sources = TransportSources();
            foreach (string path in sources)
            {
                foreach (KeyValuePair<int, string> line in CodeLines(path))
                {
                    if (TransportForbidden.IsMatch(line.Value)) found.Add(Path.GetFileName(path) + ":" + line.Key + " " + line.Value.Trim());
                }
            }

            Assert.Greater(sources.Length, 3, "소스를 찾지 못했다");
            Assert.IsEmpty(found, string.Join("\n", found));
        }

        [Test]
        public void Transport_BindsAndConnectsOnlyInsideThisComputer()
        {
            // 직접 UDP 는 개발용이다: 127.0.0.1 에만 묶고 127.0.0.1 로만 맺는다. 다른 주소, 다른 길 (TCP, 웹소켓, 릴레이) 을 쓰는 줄이 없다.
            var found = new List<string>();
            int loopback = 0;
            foreach (string path in TransportSources())
            {
                foreach (KeyValuePair<int, string> line in CodeLines(path))
                {
                    string where = Path.GetFileName(path) + ":" + line.Key + " " + line.Value.Trim();
                    if (BeyondLoopback.IsMatch(line.Value)) found.Add(where);
                    foreach (Match match in EndpointMember.Matches(line.Value))
                    {
                        if (match.Groups[1].Value == "LoopbackIpv4") loopback++;
                        else found.Add(where);
                    }

                    foreach (Match match in Interface.Matches(line.Value))
                    {
                        if (match.Groups[1].Value != "UDPNetworkInterface") found.Add(where);
                    }
                }
            }

            Assert.GreaterOrEqual(loopback, 2, "묶는 곳과 맺는 곳을 찾지 못했다: 검사가 엉뚱한 곳을 본다");
            Assert.IsEmpty(found, string.Join("\n", found));
        }

        [Test]
        public void Transport_EveryStaticFieldIsMarkedForCleanup()
        {
            // 도메인 리로드를 끈 채로 둔다: const 가 아닌 static 에는 정리 표시가 있다. 분석기가 컴파일에서 잡게 켜 두고, 꺼져도 여기서 잡는다.
            var unmarked = new List<string>();
            int fields = 0;
            foreach (string path in TransportSources())
            {
                foreach (KeyValuePair<int, string> line in CodeLines(path))
                {
                    if (!IsStaticField(line.Value)) continue;
                    fields++;
                    if (!StaticsMark.IsMatch(line.Value)) unmarked.Add(Path.GetFileName(path) + ":" + line.Key + " " + line.Value.Trim());
                }
            }

            Assert.Greater(fields, 0, "static 을 찾지 못했다: 검사가 엉뚱한 곳을 본다");
            Assert.IsEmpty(unmarked, string.Join("\n", unmarked));
            string config = File.ReadAllText(Directory.GetFiles(TransportFolder, "*.globalconfig").Single());
            StringAssert.Contains("build_property.UnityEnableAutoStaticsCleanupAnalysis = true", config);
        }

        [Test]
        public void TransportRules_OnOffendingLines_ReportThem()
        {
            // 검사가 늘 통과하는 것은 아닌지 본다
            Assert.IsTrue(BeyondLoopback.IsMatch("driver.Bind(NetworkEndpoint.AnyIpv4.WithPort(7777));"));
            Assert.IsTrue(BeyondLoopback.IsMatch("NetworkEndpoint.TryParse(address, port, out NetworkEndpoint endpoint);"));
            Assert.AreEqual("AnyIpv4", EndpointMember.Match("NetworkEndpoint.AnyIpv4").Groups[1].Value);
            Assert.IsTrue(TransportForbidden.IsMatch("double now = Time.realtimeSinceStartupAsDouble;"));
            Assert.IsTrue(TransportForbidden.IsMatch("UnityEditor.EditorApplication.update += Tick;"));
            Assert.IsFalse(TransportForbidden.IsMatch("UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += CloseAll;"));
            Assert.IsTrue(IsStaticField("        private static int s_count;"));
            Assert.IsTrue(IsStaticField("        private static readonly List<int> Live = new List<int>();"));
            Assert.IsFalse(IsStaticField("        public static int LiveCount => Live.Count;"));
            Assert.IsFalse(IsStaticField("        public static void CloseAll()"));
            Assert.IsFalse(IsStaticField("        private const int Magic = 3;"));
        }

        private static string[] TransportSources()
        {
            return Directory.GetFiles(TransportFolder, "*.cs", SearchOption.AllDirectories);
        }

        private static bool IsTransportSource(string path)
        {
            return Path.GetFullPath(path).StartsWith(Path.GetFullPath(TransportFolder) + Path.DirectorySeparatorChar, StringComparison.Ordinal);
        }

        // (줄 번호, 주석을 뺀 코드)
        private static IEnumerable<KeyValuePair<int, string>> CodeLines(string path)
        {
            string[] lines = File.ReadAllLines(path);
            for (int i = 0; i < lines.Length; i++)
            {
                string code = lines[i];
                int comment = code.IndexOf("//", StringComparison.Ordinal);
                if (comment >= 0) code = code.Substring(0, comment);
                yield return new KeyValuePair<int, string>(i + 1, code);
            }
        }

        private static bool IsStaticField(string code)
        {
            if (code.Contains("=>") || !code.TrimEnd().EndsWith(";", StringComparison.Ordinal)) return false;
            int assign = code.IndexOf('=');
            string declaration = assign >= 0 ? code.Substring(0, assign) : code;
            return Regex.IsMatch(declaration, @"\bstatic\b") && !declaration.Contains("(") && !Regex.IsMatch(declaration, @"\b(const|class|event|using)\b");
        }

        [Test]
        public void Session_TakesTimeOnlyAsAnArgument()
        {
            // 세션의 공개 면에서 시각을 받는 곳은 Host, Join, Update 의 now 뿐이다
            MethodInfo update = typeof(RollbackSession).GetMethod("Update");
            Assert.AreEqual(typeof(double), update.GetParameters()[0].ParameterType);
            Assert.AreEqual(typeof(PackedInput), update.GetParameters()[1].ParameterType);
        }

        [Test]
        public void NetStep_EveryFieldIsListed()
        {
            string[] actual = typeof(NetStep).GetFields(Fields).Select(f => f.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray();
            string[] listed = StepState.Concat(StepNotState).OrderBy(n => n, StringComparer.Ordinal).ToArray();

            CollectionAssert.AreEqual(listed, actual, "넷 스텝의 필드가 표와 다르다: 상태면 Visit 과 StepState 에, 아니면 까닭과 함께 StepNotState 에 적는다");
        }

        [Test]
        public void NetStep_EveryStateFieldIsHashedAndCopied()
        {
            NetStep step = NewStep();
            NetStep twin = NewStep();
            var inputs = new PackedInput[TurnSetup.MaxSeats];
            for (int i = 0; i < 90; i++)
            {
                step.Advance(inputs, 0b0011, 0);
                twin.Advance(inputs, 0b0011, 0);
            }

            uint clean = step.Hash();
            Assert.AreEqual(clean, twin.Hash());
            foreach (string name in StepState)
            {
                FieldInfo field = typeof(NetStep).GetField(name, Fields);
                object value = field.GetValue(step);
                if (value is int n) field.SetValue(step, n + 1);
                else if (value is bool b) field.SetValue(step, !b);
                else if (value is float f) field.SetValue(step, f + 1f);
                else if (value is bool[] flags) flags[1] = !flags[1];
                else Assert.Fail(name + ": 흔들 줄 모르는 타입 " + field.FieldType);

                Assert.AreNotEqual(clean, step.Hash(), name + " 을 해시가 보지 않는다");
                step.CopyFrom(twin);
                Assert.AreEqual(clean, step.Hash(), name + " 을 복사가 되돌리지 않는다");
            }
        }

        private static NetStep NewStep()
        {
            SimConfig config = RealBed.Config(File.ReadAllText(RealBed.StartValuesPath), 0f);
            var setup = new TurnSetup { Turn = 1, Seed = 9u, Delay = 2, SeatCount = 4, Course = 0 };
            for (int i = 0; i < 4; i++)
            {
                setup.SetSeat(i, i < 2 ? i : TurnSetup.NoOwner, 0, 0, ItemKind.None);
            }

            return (NetStep)new NetStepFactory(config, RealBed.Feel()).Create(setup);
        }
    }
}
