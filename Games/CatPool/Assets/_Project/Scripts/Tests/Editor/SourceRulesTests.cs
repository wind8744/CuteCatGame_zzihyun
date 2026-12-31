using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor.Compilation;
using CatGames.CatPool.Editor;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>소스와 어셈블리의 모양으로 지키는 구조 규칙 (CLAUDE.md §5).</summary>
    public sealed class SourceRulesTests
    {
        private const string RuntimeFolder = PoolPaths.ScriptsFolder + "/Runtime";
        private const string SimAssembly = "CatGames.CatPool.Sim";
        private const string BotsAssembly = "CatGames.CatPool.Bots";

        // 나머지 Math 함수와 float 은 실행 환경마다 마지막 자리가 다를 수 있다
        private static readonly Regex InexactMath = new Regex(@"\bMath\.(?!Sqrt\b|Floor\b|Min\b|Max\b|Abs\b)\w+|\bMathF\b|\bMathf\b|\bfloat\b");

        private static readonly Regex UnstableSort = new Regex(@"\bArray\.Sort\b|\.Sort\(|\bOrderBy");

        // 저장은 SaveSystem, 로그는 CatLog, 불러오기는 Addressables, 입력은 Input System 으로만 한다
        private static readonly Regex ForbiddenApi = new Regex(@"\bPlayerPrefs\b|\bDebug\.Log|\bResources\.Load|\bInput\.(Get|mouse|touch)|\bSceneManager\.Load");
        private static readonly Regex RealSaveFolder = new Regex(@"\bpersistentDataPath\b");

        [Test]
        public void SimAndBots_UseOnlyExactMath([Values("Sim", "Bots")] string folder)
        {
            CollectionAssert.IsEmpty(FilesWith(RuntimeFolder + "/" + folder, InexactMath));
        }

        [Test]
        public void SimAndBots_HaveNoStaticFields([Values(SimAssembly, BotsAssembly)] string assembly)
        {
            // 밖에 상태가 없어야 여러 스레드와 다시 보기가 같은 답을 낸다
            const BindingFlags Statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            var offenders = new List<string>();
            foreach (Type type in System.Reflection.Assembly.Load(assembly).GetTypes())
            {
                if (type.IsEnum || type.IsDefined(typeof(CompilerGeneratedAttribute), false)) continue;
                offenders.AddRange(type.GetFields(Statics).Where(field => !field.IsLiteral).Select(field => type.Name + "." + field.Name));
            }

            CollectionAssert.IsEmpty(offenders);
        }

        [Test]
        public void SimAndBots_SortOnlyByHand()
        {
            // 같은 값의 차례가 Mono, IL2CPP, .NET 마다 다르다
            CollectionAssert.IsEmpty(FilesWith(RuntimeFolder + "/Sim", UnstableSort));
            CollectionAssert.IsEmpty(FilesWith(RuntimeFolder + "/Bots", UnstableSort));
        }

        [Test]
        public void Proto_IsNotInThePhoneBuild()
        {
            // 말 창구는 맥의 앱에서만 쓰는 시험 도구다. 출시하는 iOS 빌드에는 한 줄도 들어가지 않는다.
            string[] files = Directory.GetFiles(RuntimeFolder + "/Proto", "*.cs", SearchOption.AllDirectories);
            Assert.IsNotEmpty(files);
            foreach (string file in files)
            {
                string text = File.ReadAllText(file).Trim();
                StringAssert.StartsWith("#if UNITY_EDITOR || UNITY_STANDALONE\n", text, file);
                StringAssert.EndsWith("#endif", text, file);
                Assert.AreEqual(1, Regex.Matches(text, "#endif").Count, file);
            }
        }

        [Test]
        public void SimAndBots_AreInThePlayer()
        {
            string[] player = CompilationPipeline.GetAssemblies(AssembliesType.PlayerWithoutTestAssemblies).Select(assembly => assembly.name).ToArray();

            CollectionAssert.IsSubsetOf(new[] { SimAssembly, BotsAssembly }, player);
        }

        [Test]
        public void Runtime_UsesOnlyTheSharedServices()
        {
            CollectionAssert.IsEmpty(FilesWith(RuntimeFolder, ForbiddenApi));
        }

        /// <summary>단추에 건 것은 같은 파일에서 하나씩 푼다 (.claude/rules/csharp.md). 이름 없는 함수는 풀 수 없으니 걸지 않는다.</summary>
        [Test]
        public void Runtime_EveryListenerIsTakenOffAgain()
        {
            int added = 0;
            foreach (string file in Directory.GetFiles(RuntimeFolder, "*.cs", SearchOption.AllDirectories))
            {
                string text = File.ReadAllText(file);
                string[] on = Calls(text, "AddListener");
                CollectionAssert.AreEquivalent(on, Calls(text, "RemoveListener"), file);
                CollectionAssert.IsEmpty(on.Where(call => call.Contains("=>")), file);
                added += on.Length;
            }

            Assert.Greater(added, 20, "전제: 단추를 거는 데를 찾았다");
        }

        [Test]
        public void RealSaveFolder_IsReadInOnePlace()
        {
            CollectionAssert.AreEqual(new[] { "GameServices.cs" }, FilesWith(RuntimeFolder, RealSaveFolder));
        }

        [Test]
        public void Checks_OnOffendingText_ReportIt()
        {
            // 검사가 늘 통과하는 것은 아닌지 본다
            Assert.IsTrue(InexactMath.IsMatch("double x = Math.Sin(a);"));
            Assert.IsFalse(InexactMath.IsMatch("double x = Math.Sqrt(a);"));
            Assert.IsTrue(ForbiddenApi.IsMatch("PlayerPrefs.SetInt(key, 1);"));
        }

        // `단추.onClick.AddListener(함수)` 를 `단추.onClick 함수` 로
        private static string[] Calls(string text, string method)
        {
            return Regex.Matches(text, @"([\w.\[\]]+)\." + method + @"\((.*)\);").Cast<Match>().Select(match => match.Groups[1].Value + " " + match.Groups[2].Value).ToArray();
        }

        private static string[] FilesWith(string folder, Regex pattern)
        {
            return Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories)
                .Where(file => File.ReadAllLines(file).Any(line => !line.TrimStart().StartsWith("//") && pattern.IsMatch(line)))
                .Select(Path.GetFileName)
                .ToArray();
        }
    }
}
