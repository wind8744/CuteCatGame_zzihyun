using System.Collections.Generic;
using System.IO;
using UnityEngine;
using NUnit.Framework;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>소스 글자로 확인할 수 있는 구조 규칙. 경로는 Application.dataPath 와 패키지 해석 결과에서만 얻는다.</summary>
    public sealed class ArchitectureRulesTests
    {
        private const string ScriptsFolder = "_Project/Scripts";
        private const string CorePackageName = "com.catgames.core";
        private const string GameServicesFileName = "GameServices.cs";

        // 실제 앱에서 세이브 폴더의 위치를 정하는 줄. GameServices.cs 에 글자 그대로 있어야 한다.
        private const string RealDataRootCall =
            "EnsureRegistered(Services.IsRegistered<SaveSystem>() ? null : Application.persistentDataPath);";

        [Test]
        public void UiScripts_DoNotReferenceGameplayNamespace()
        {
            foreach (string file in SourceFiles(Path.Combine(Application.dataPath, ScriptsFolder, "Runtime", "UI")))
            {
                StringAssert.DoesNotContain("CatVillage.Gameplay", File.ReadAllText(file), file);
            }
        }

        [Test]
        public void PersistentDataPath_IsReadOnlyInGameServices()
        {
            var folders = new List<string>
            {
                Path.Combine(Application.dataPath, ScriptsFolder, "Runtime"),
                Path.Combine(Application.dataPath, ScriptsFolder, "Tests", "Runtime"),
            };
            PackageInfo core = PackageInfo.FindForPackageName(CorePackageName);
            Assert.IsNotNull(core, "패키지를 찾지 못했다: " + CorePackageName);
            folders.Add(Path.Combine(core.resolvedPath, "Runtime"));

            var offenders = new List<string>();
            foreach (string folder in folders)
            {
                foreach (string file in SourceFiles(folder))
                {
                    // 글자로만 본다. 주석에 적은 것도 센다 (주석과 코드를 가르지 않아야 검사가 단순하다).
                    if (Path.GetFileName(file) != GameServicesFileName && File.ReadAllText(file).Contains("persistentDataPath"))
                    {
                        offenders.Add(file);
                    }
                }
            }

            Assert.IsEmpty(
                offenders,
                "persistentDataPath 라는 글자는 GameServices.cs 에만 쓴다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void GameServices_PassesPersistentDataPathToRegistration()
        {
            // 테스트는 이 줄을 실행하지 않는다 (임시 폴더의 SaveSystem 이 먼저 올라가 있다). 빠지면 기기에서만 드러나므로 글자로 지킨다.
            string path = Path.Combine(Application.dataPath, ScriptsFolder, "Runtime", "Core", GameServicesFileName);
            Assert.IsTrue(File.Exists(path), "파일이 없다: " + path);
            StringAssert.Contains(RealDataRootCall, File.ReadAllText(path), "실제 저장 경로로 서비스를 등록하는 줄이 없다");
        }

        [Test]
        public void EnsureRegistered_IsCalledOnlyFromSceneEntryPoints()
        {
            var allowed = new HashSet<string> { "GameServices.cs", "GameBootstrap.cs", "TitleScreen.cs", "GameSession.cs" };
            var offenders = new List<string>();
            foreach (string file in SourceFiles(Path.Combine(Application.dataPath, ScriptsFolder, "Runtime")))
            {
                if (!allowed.Contains(Path.GetFileName(file)) && File.ReadAllText(file).Contains("EnsureRegistered"))
                {
                    offenders.Add(file);
                }
            }

            Assert.IsEmpty(offenders, "서비스 등록은 씬 진입점만 부른다: " + string.Join(", ", offenders));
        }

        private static string[] SourceFiles(string folder)
        {
            Assert.IsTrue(Directory.Exists(folder), "폴더가 없다: " + folder);
            return Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories);
        }
    }
}
