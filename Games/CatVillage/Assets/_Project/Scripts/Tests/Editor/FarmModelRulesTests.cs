using System.Collections.Generic;
using System.IO;
using UnityEngine;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 농사의 순수 모델과 UI 가 지키는 경계를 소스 글자로 확인한다. 주석에 적은 것도 센다 (주석과 코드를 가르지 않아야 검사가 단순하다).
    /// 경로는 Application.dataPath 에서만 얻는다.
    /// </summary>
    public sealed class FarmModelRulesTests
    {
        private const string ScriptsFolder = "_Project/Scripts";
        private const string RuntimeFolderName = "Runtime";
        private const string GameplayFolderName = "Gameplay";
        private const string UiFolderName = "UI";

        // UI 는 Core 와 Data 만 안다. 같은 루트 네임스페이스라 using 없이 이렇게 써도 컴파일되므로 글자로 막는다.
        private const string QualifiedGameplayPrefix = "Gameplay.";

        [Test]
        public void PureModelFiles_Source_DoesNotUseUnityObjects()
        {
            // 규칙과 복원 검증을 전부 가진 순수 파일들. EditMode 테스트만으로 닫히려면 엔진 오브젝트, 에셋, 서비스, 시간을 몰라야 한다.
            string[] fileNames =
            {
                "Inventory.cs",
                "FarmField.cs",
                "FarmPlot.cs",
                "FarmAction.cs",
                "InventorySaveCodec.cs",
                "FarmSaveCodec.cs",
            };
            string[] forbiddenWords =
            {
                "MonoBehaviour",
                "ScriptableObject",
                "GameObject",
                "Definition",
                "Catalog",
                "Services",
                "JsonUtility",
                "Time.",
                "CatLog",
            };
            string folder = Path.Combine(Application.dataPath, ScriptsFolder, RuntimeFolderName, GameplayFolderName);

            var offenders = new List<string>();
            foreach (string fileName in fileNames)
            {
                string path = Path.Combine(folder, fileName);
                Assert.IsTrue(File.Exists(path), "파일이 없다: " + path);

                string source = File.ReadAllText(path);
                foreach (string word in forbiddenWords)
                {
                    if (source.Contains(word))
                    {
                        offenders.Add(fileName + " 의 " + word);
                    }
                }
            }

            Assert.IsEmpty(offenders, "순수 모델과 코덱에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void UiScripts_Source_DoesNotQualifyGameplayNamespace()
        {
            string folder = Path.Combine(Application.dataPath, ScriptsFolder, RuntimeFolderName, UiFolderName);
            Assert.IsTrue(Directory.Exists(folder), "폴더가 없다: " + folder);
            string[] files = Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories);
            Assert.IsNotEmpty(files, "UI 소스를 하나도 찾지 못했다: " + folder);

            var offenders = new List<string>();
            foreach (string file in files)
            {
                if (File.ReadAllText(file).Contains(QualifiedGameplayPrefix))
                {
                    offenders.Add(Path.GetFileName(file));
                }
            }

            Assert.IsEmpty(
                offenders,
                "UI 는 가방과 밭의 값을 이벤트로만 받는다. " + QualifiedGameplayPrefix + " 라는 글자를 쓰지 않는다 (주석 포함): "
                + string.Join(", ", offenders));
        }
    }
}
