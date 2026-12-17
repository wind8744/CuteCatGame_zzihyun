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
