using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using CatGames.CatMakja.Editor;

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
