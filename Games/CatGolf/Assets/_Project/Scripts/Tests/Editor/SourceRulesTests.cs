using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor.Compilation;
using CatGames.CatGolf.Editor;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>소스와 어셈블리의 모양으로 지키는 구조 규칙 (CLAUDE.md §5, 허브 §16.1–16.3).</summary>
    public sealed class SourceRulesTests
    {
        private const string SimFolder = GolfPaths.ScriptsFolder + "/Runtime/Sim";
        private const string SimAssembly = "CatGames.CatGolf.Sim";
        private const string BotsAssembly = "CatGames.CatGolf.Bots";

        [Test]
        public void Sim_UsesOnlyExactMath()
        {
            // 나머지 Math 함수는 실행 환경마다 마지막 자리가 다를 수 있다. 손가락의 값을 눈금에 맞추는 AimGrid 에만 있다.
            var inexact = new Regex(@"\bMath\.(?!Sqrt\b|Floor\b|Min\b|Max\b|Abs\b)\w+|\bMathF\b|\bMathf\b|\bfloat\b");
            string[] offenders = Directory.GetFiles(SimFolder, "*.cs")
                .Where(file => File.ReadAllLines(file).Any(line => !line.TrimStart().StartsWith("//") && inexact.IsMatch(line)))
                .Select(Path.GetFileName)
                .ToArray();

            CollectionAssert.AreEqual(new[] { "AimGrid.cs" }, offenders);
        }

        [Test]
        public void Sim_HasNoStaticFields()
        {
            // 시뮬레이션 밖에 상태가 없어야 여러 스레드와 다시 보기가 같은 답을 낸다
            const BindingFlags Statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            var offenders = new List<string>();
            foreach (Type type in typeof(Field).Assembly.GetTypes())
            {
                if (type.IsEnum || type.IsDefined(typeof(CompilerGeneratedAttribute), false)) continue;
                offenders.AddRange(type.GetFields(Statics).Where(field => !field.IsLiteral).Select(field => type.Name + "." + field.Name));
            }

            CollectionAssert.IsEmpty(offenders);
        }

        [Test]
        public void Sim_KnowsNothingOfTheEngine()
        {
            string[] references = typeof(Field).Assembly.GetReferencedAssemblies().Select(name => name.Name).ToArray();

            Assert.IsFalse(references.Any(name => name.StartsWith("Unity") || name.StartsWith("CatGames")), string.Join(", ", references));
        }

        [Test]
        public void Bots_AreNotInThePlayer()
        {
            string[] player = CompilationPipeline.GetAssemblies(AssembliesType.PlayerWithoutTestAssemblies).Select(assembly => assembly.name).ToArray();

            CollectionAssert.Contains(player, SimAssembly);
            CollectionAssert.DoesNotContain(player, BotsAssembly);
        }
    }
}
