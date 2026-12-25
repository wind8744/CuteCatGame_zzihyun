using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using NUnit.Framework;
using CatGames.CatMakja.Editor;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>소스의 글자로 지키는 구조 규칙 (CLAUDE.md §5, .claude/rules/localization.md, testing.md).</summary>
    public sealed class SourceRulesTests
    {
        private const string ScriptsFolder = MakjaPaths.ProjectRoot + "/Scripts";
        private const string RuntimeFolder = ScriptsFolder + "/Runtime";
        private const string PlayModeFolder = ScriptsFolder + "/Tests/PlayMode";
        private const string SimFolder = RuntimeFolder + "/Sim";
        private const string HeadlessFolder = SimFolder + "/Headless";

        // 개발용 자동 대전 (M2 S5a). 배포 빌드에 컴파일되지 않는다 (NetworkFenceTests.AutoDuel_… 이 지킨다): 사람 대신 방과 경기를 여는 러너라
        // 표를 만들고 경기의 컴포넌트를 직접 걷게 한다. 아래 두 규칙은 이 폴더만 빼고 본다.
        private const string AutoDuelFolder = RuntimeFolder + "/AutoDuel";

        [Test]
        public void Runtime_DoesNotUsePlayerPrefsOrSystemLanguage()
        {
            CollectionAssert.IsEmpty(FilesWith(RuntimeFolder, @"\bPlayerPrefs\b|Application\.systemLanguage"));
        }

        [Test]
        public void Runtime_ReadsPersistentDataPath_OnlyInGameServices()
        {
            CollectionAssert.AreEqual(new[] { "GameServices.cs" }, FilesWith(RuntimeFolder, @"Application\.persistentDataPath"));
        }

        [Test]
        public void Runtime_AssignsSelectedLocale_OnlyInLanguagePicker()
        {
            CollectionAssert.AreEqual(new[] { "LanguagePicker.cs" }, FilesWith(RuntimeFolder, @"\bSelectedLocale\s*=(?![=>])"));
        }

        [Test]
        public void Runtime_HasNoHangulStringsExceptLogsAndExceptions()
        {
            // 화면의 글자는 표에서 온다. 한글 리터럴은 로그와 예외 메시지에만 있다.
            var literal = new Regex("\"[^\"\\n]*[\uAC00-\uD7A3][^\"\\n]*\"");
            var offenders = new List<string>();
            foreach (string file in Directory.GetFiles(RuntimeFolder, "*.cs", SearchOption.AllDirectories))
            {
                foreach (string line in File.ReadAllLines(file))
                {
                    bool isMessage = line.Contains("Exception(") || line.Contains("CatLog.") || line.TrimStart().StartsWith("//");
                    if (!isMessage && literal.IsMatch(line)) offenders.Add(Path.GetFileName(file) + ": " + line.Trim());
                }
            }

            CollectionAssert.IsEmpty(offenders);
        }

        [Test]
        public void PlayModeFixtures_LoadGameScenes_OnlyThroughTheIsolatedBase()
        {
            // 임시 저장 폴더를 먼저 올리는 GameSceneTestBase 밖에서 Boot·Title·Game 을 열면 실제 저장 폴더에 닿는다
            CollectionAssert.IsSubsetOf(
                FilesWith(PlayModeFolder, @"LoadScene(Async)?\("), new[] { "GameSceneTestBase.cs", "ProtoSceneTestBase.cs" });
            CollectionAssert.IsEmpty(FilesWith(PlayModeFolder, @"persistentDataPath|\bPlayerPrefs\b|OneTimeSetUp"));
        }

        [Test]
        public void Sim_HasNoStaticFields()
        {
            // 시뮬레이션의 결정성: 세계 밖에 상태가 없다. 다시 보기와 헤드리스 묶음(여러 스레드)이 같은 틱에 같은 답을 낸다.
            var offenders = new List<string>();
            foreach (Type type in typeof(World).Assembly.GetTypes())
            {
                if (type.IsEnum || type.IsDefined(typeof(CompilerGeneratedAttribute), false)) continue;
                const BindingFlags Statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
                foreach (FieldInfo field in type.GetFields(Statics))
                {
                    if (!field.IsLiteral) offenders.Add(type.Name + "." + field.Name);
                }
            }

            CollectionAssert.IsEmpty(offenders);
        }

        [Test]
        public void Sim_UsesNoLibraryTranscendentals()
        {
            // 초월함수는 런타임의 C 라이브러리를 불러 Mono·IL2CPP·기기마다 마지막 비트가 다를 수 있다 (M2 §3.2). 시뮬은 DetMath 만 쓴다.
            // Sqrt·Abs·Min·Max·Floor 는 IEEE 754 가 정확히 반올림하므로 된다.
            const string Pattern = @"\b(MathF|Mathf|Math)\s*\.\s*(Sin|Cos|Tan|Atan|Atan2|Asin|Acos|Sinh|Cosh|Tanh|Asinh|Acosh|Atanh|Log|Log10|Log2|Exp|Pow|Cbrt|FusedMultiplyAdd)\b";
            CollectionAssert.IsEmpty(CodeLinesWith(SimFolder, Pattern, null));
        }

        [Test]
        public void Sim_UsesNoUnorderedCollectionsClocksOrSharedRandom()
        {
            // 도는 차례가 정해지지 않은 모음, 시계, 밖의 난수는 기기마다 판을 가른다 (M2 §3.2). 헤드리스 보고서 (Headless) 만 Dictionary 를 쓴다.
            const string Pattern = @"\b(Dictionary|HashSet|ConcurrentDictionary|DateTime|Stopwatch|Environment|Guid)\b|System\.Random|new Random\(|System\.Linq|\.GetHashCode\(";
            CollectionAssert.IsEmpty(CodeLinesWith(SimFolder, Pattern, HeadlessFolder));
        }

        [Test]
        public void Runtime_NamesTheSoloMatch_OnlyWhereItIsRun()
        {
            // 듣는 쪽 (소리, 진동, 중계, HUD, 그림, 하이라이트) 은 경기를 읽는 창 (MatchFeed, IMatchState, IMatchScene, IMatchCast) 만 안다.
            // 온라인 경기가 같은 창을 채우면 그대로 돈다 (M2 S4a). 혼자 하는 경기의 타입을 부르는 것은 그 경기를 돌리는 넷뿐이다.
            string[] files = CodeLinesWith(RuntimeFolder, @"\b(MatchDirector|MatchRunner|GameSession)\b", AutoDuelFolder)
                .Select(line => line.Substring(0, line.IndexOf(':')))
                .Distinct()
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();
            CollectionAssert.AreEqual(new[] { "GameSession.cs", "MatchDirector.cs", "MatchRunner.cs", "PracticeSession.cs" }, files);
        }

        [Test]
        public void Runtime_EntersTheOnlineMatch_OnlyThroughTheRoom()
        {
            // 온라인 경기로 들어가는 길은 방 하나다 (M2 S6b): 표를 만들고 올리는 Runtime 코드는 방의 주인의 두 줄 (RoomDesk.OpenMatch) 뿐이고,
            // 표를 읽는 한 줄은 빌드의 스위치 뒤에 있다. 개발용 자동 대전은 제 어셈블리에서 따로 만든다 (NetworkFenceTests 가 그 조건을 지킨다).
            CollectionAssert.AreEqual(
                new[] { "RoomDesk.cs: _ticket = new OnlineTicket(_pending, _link, _tuning, _clock) { IsHeld = true };", "RoomDesk.cs: Services.Register(_ticket);" },
                CodeLinesWith(RuntimeFolder, @"new OnlineTicket\b|Register(<OnlineTicket>)?\([^)]*[Tt]icket", AutoDuelFolder),
                "방의 주인 말고 표를 만들거나 올리는 곳이 생겼다");
            CollectionAssert.IsNotEmpty(CodeLinesWith(AutoDuelFolder, @"new OnlineTicket\b", null), "뺀 폴더가 엉뚱하다: 자동 대전이 표를 만드는 줄이 거기에 없다");
            string[] readers = CodeLinesWith(RuntimeFolder, @"(TryGet|Get|IsRegistered)\b.*\bOnlineTicket\b", null).ToArray();
            CollectionAssert.AreEqual(
                new[] { "GameSession.cs: if (BuildFeatures.HasOnlineMatch && Services.TryGet(out OnlineTicket ticket))" },
                readers,
                "표를 부르는 줄: " + string.Join(" | ", CodeLinesWith(RuntimeFolder, "OnlineTicket", null)));

            // 스위치는 방 서비스가 있는 빌드와 같다: 에디터와 Development 빌드. 맵 골라 보기의 정의 (MAKJA_MAP_PICKER) 로는 켜지지 않는다.
            StringAssert.IsMatch(
                @"#if UNITY_EDITOR \|\| DEVELOPMENT_BUILD\s+public const bool HasOnlineMatch = true;\s+#else\s+public const bool HasOnlineMatch = false;\s+#endif",
                File.ReadAllText(RuntimeFolder + "/Core/BuildFeatures.cs"));

            // 타이틀의 문은 그 스위치와 쓸 수 있는 방 서비스가 함께 있을 때만 열린다. 방 서비스를 올리는 Runtime 코드는 개발용 조립의 한 줄뿐이다.
            CollectionAssert.AreEqual(
                new[] { "RoomDesk.cs: public static bool IsAvailable => BuildFeatures.HasOnlineMatch && Services.TryGet(out IRoomService service) && service.IsAvailable;" },
                CodeLinesWith(RuntimeFolder + "/Match", @"\bIsAvailable =>", null));
            CollectionAssert.AreEqual(
                new[] { "TitleMenu.cs: _onlineButton.gameObject.SetActive(RoomDesk.IsAvailable);" },
                CodeLinesWith(RuntimeFolder, @"_onlineButton\.gameObject\.SetActive", null));
            CollectionAssert.AreEqual(
                new[] { "DevRoomEntry.cs: if (service.IsAvailable) Services.Register<IRoomService>(service);" },
                CodeLinesWith(RuntimeFolder, @"Register<IRoomService>", null));
        }

        [Test]
        public void Runtime_ReadsDevOptions_OnlyBehindTheBuildSwitch()
        {
            // 출시 빌드에서 견줄 값이 경기에 닿는 길이 없다: 읽는 줄마다 BuildFeatures.HasDevOptions 가 앞에 있다
            var offenders = new List<string>();
            foreach (string file in Directory.GetFiles(RuntimeFolder, "*.cs", SearchOption.AllDirectories))
            {
                if (Path.GetFileName(file) == "TitleMenu.cs" || Path.GetFileName(file) == "DevOptions.cs") continue;
                foreach (string line in File.ReadAllLines(file))
                {
                    bool reads = line.Contains("IsWhiffShort") || line.Contains("ShoveRecoverShort");
                    bool isData = Path.GetFileName(file) == "SimTuningAsset.cs" || Path.GetFileName(file) == "SimTuning.cs" || line.TrimStart().StartsWith("//");
                    if (reads && !isData && !line.Contains("BuildFeatures.HasDevOptions &&")) offenders.Add(Path.GetFileName(file) + ": " + line.Trim());
                }
            }

            CollectionAssert.AreEqual(new[] { "MatchRunner.cs: _config.Tuning.ShoveRecover = _config.Tuning.ShoveRecoverShort;" }, offenders, "MatchRunner 의 그 줄은 바로 위의 if 가 막는다");
            StringAssert.Contains("if (BuildFeatures.HasDevOptions && Services.TryGet(out DevOptions dev) && dev.IsWhiffShort)", File.ReadAllText(RuntimeFolder + "/Match/MatchRunner.cs"));
            StringAssert.Contains("_whiffButton.gameObject.SetActive(BuildFeatures.HasDevOptions);", File.ReadAllText(RuntimeFolder + "/UI/TitleMenu.cs"));
        }

        // 주석을 뺀 코드 줄에서 찾는다. skipFolder 아래는 보지 않는다.
        private static List<string> CodeLinesWith(string folder, string pattern, string skipFolder)
        {
            var regex = new Regex(pattern);
            var found = new List<string>();
            foreach (string file in Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories))
            {
                if (skipFolder != null && file.Replace('\\', '/').StartsWith(skipFolder + "/", StringComparison.Ordinal)) continue;
                foreach (string line in File.ReadAllLines(file))
                {
                    int comment = line.IndexOf("//", StringComparison.Ordinal);
                    string code = comment < 0 ? line : line.Substring(0, comment);
                    if (regex.IsMatch(code)) found.Add(Path.GetFileName(file) + ": " + line.Trim());
                }
            }

            return found;
        }

        private static string[] FilesWith(string folder, string pattern)
        {
            var regex = new Regex(pattern);
            return Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories)
                .Where(file => regex.IsMatch(File.ReadAllText(file)))
                .Select(Path.GetFileName)
                .OrderBy(name => name)
                .ToArray();
        }
    }
}
