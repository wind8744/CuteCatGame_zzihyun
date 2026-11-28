using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 낚시와 채집이 지키는 경계를 소스 글자로 확인한다: 주사위와 순수 모델은 엔진과 에셋과 난수를 모르고,
    /// 저장 DTO 에는 정수와 글자와 목록만 있고, 새 async void 가 없고, 하루의 흐름은 낚시도 채집도 모른다.
    /// 주석에 적은 것도 센다 (주석과 코드를 가르지 않아야 검사가 단순하다). 경로는 Application.dataPath 에서만 얻는다.
    /// </summary>
    public sealed class WildModelRulesTests
    {
        private const string ScriptsFolder = "_Project/Scripts";
        private const string RuntimeFolderName = "Runtime";
        private const string CoreFolderName = "Core";
        private const string GameplayFolderName = "Gameplay";
        private const string DayCycleFileName = "DayCycle.cs";
        private const string FishingControllerFileName = "FishingController.cs";
        private const string EngineWord = "UnityEngine";
        private const string AsyncVoidWord = "async void";

        // M6b 를 시작하기 전의 수. 새 async 메서드가 없으므로 그대로여야 한다.
        private const int AsyncVoidCount = 5;
        private const int NotFound = -1;

        [Test]
        public void PureModels_Sources_DoNotKnowEngineOrAssets()
        {
            // 날짜만으로 답하고 테스트가 초를 직접 넣으려면 엔진 오브젝트, 에셋, 서비스, 엔진의 시계, 난수, 런타임마다 다른 해시를 몰라야 한다.
            string[] relativePaths =
            {
                Path.Combine(CoreFolderName, "DailyRoll.cs"),
                Path.Combine(GameplayFolderName, "FishingLine.cs"),
                Path.Combine(GameplayFolderName, "FishingTally.cs"),
                Path.Combine(GameplayFolderName, "ForageLedger.cs"),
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
                "Random",
                "GetHashCode",
            };

            // 장부만은 칸의 좌표(Vector2Int) 때문에 엔진의 네임스페이스를 쓴다. 밭 모델과 같다.
            string[] engineFreePaths =
            {
                Path.Combine(CoreFolderName, "DailyRoll.cs"),
                Path.Combine(GameplayFolderName, "FishingLine.cs"),
                Path.Combine(GameplayFolderName, "FishingTally.cs"),
            };
            string folder = Path.Combine(Application.dataPath, ScriptsFolder, RuntimeFolderName);

            var offenders = new List<string>();
            foreach (string relativePath in relativePaths)
            {
                string source = ReadSource(Path.Combine(folder, relativePath));
                foreach (string word in forbiddenWords)
                {
                    if (source.Contains(word))
                    {
                        offenders.Add(relativePath + " 의 " + word);
                    }
                }
            }

            foreach (string relativePath in engineFreePaths)
            {
                if (ReadSource(Path.Combine(folder, relativePath)).Contains(EngineWord))
                {
                    offenders.Add(relativePath + " 의 " + EngineWord);
                }
            }

            Assert.IsEmpty(offenders, "순수 모델에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void SaveDtos_Sources_HoldOnlyIntsStringsAndLists()
        {
            string[] fileNames =
            {
                "FishingSaveData.cs",
                "ForageSaveData.cs",
                "ForageSpotSaveData.cs",
            };

            // 계절과 날씨는 날짜에서 나온다. 실수와 참거짓, 엔진의 구조체는 파일 형식에 두지 않는다 (칸은 정수 둘로 적는다).
            string[] forbiddenWords =
            {
                "float",
                "bool",
                "enum",
                "Season",
                "Weather",
                "Vector2Int",
            };
            string folder = Path.Combine(Application.dataPath, ScriptsFolder, RuntimeFolderName, GameplayFolderName);

            var offenders = new List<string>();
            foreach (string fileName in fileNames)
            {
                string source = ReadSource(Path.Combine(folder, fileName));
                foreach (string word in forbiddenWords)
                {
                    if (source.Contains(word))
                    {
                        offenders.Add(fileName + " 의 " + word);
                    }
                }
            }

            Assert.IsEmpty(offenders, "저장 DTO 에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void Runtime_AsyncVoidCount_IsUnchanged()
        {
            string folder = Path.Combine(Application.dataPath, ScriptsFolder, RuntimeFolderName);
            Assert.IsTrue(Directory.Exists(folder), "폴더가 없다: " + folder);
            string[] files = Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories);
            Assert.IsNotEmpty(files, "런타임 소스를 하나도 찾지 못했다: " + folder);

            // 낚시와 채집은 새 async 메서드를 더하지 않는다. 탭을 받는 기다림은 흐름이 아니라 플레이어의 상태다.
            int count = 0;
            foreach (string file in files)
            {
                count += CountOccurrences(File.ReadAllText(file), AsyncVoidWord);
            }

            Assert.AreEqual(
                AsyncVoidCount, count,
                "런타임의 " + AsyncVoidWord + " 수가 달라졌다: " + count.ToString(CultureInfo.InvariantCulture));

            // 하루의 흐름은 낚시도 채집도 모른다. 낚시 중에도 시계가 흐른다.
            string dayCycle = ReadSource(Path.Combine(folder, GameplayFolderName, DayCycleFileName));
            Assert.IsFalse(dayCycle.Contains("Fishing"), DayCycleFileName + " 가 낚시를 안다");
            Assert.IsFalse(dayCycle.Contains("Forage"), DayCycleFileName + " 가 채집을 안다");
        }

        [Test]
        public void FishingController_Source_AdvancesLineOnlyInLateUpdate()
        {
            string folder = Path.Combine(Application.dataPath, ScriptsFolder, RuntimeFolderName, GameplayFolderName);
            string source = ReadSource(Path.Combine(folder, FishingControllerFileName));

            // 줄의 초는 그 프레임의 탭(PlayerController.Update)보다 뒤에, 게임의 시간으로 흐른다.
            // Update 나 FixedUpdate 로 옮기면 입질이 끝나는 프레임의 탭이 스크립트 실행 순서에 맡겨지고,
            // 실제 시간으로 흘리면 정지와 배속에서 시계와 어긋난다.
            string[] forbiddenWords =
            {
                "void Update",
                "void FixedUpdate",
                "unscaledDeltaTime",
            };

            var offenders = new List<string>();
            foreach (string word in forbiddenWords)
            {
                if (source.Contains(word))
                {
                    offenders.Add(word);
                }
            }

            Assert.IsEmpty(
                offenders,
                FishingControllerFileName + " 에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
            Assert.IsTrue(
                source.Contains("void LateUpdate"), FishingControllerFileName + " 가 LateUpdate 에서 줄을 흘리지 않는다");
        }

        private static string ReadSource(string path)
        {
            Assert.IsTrue(File.Exists(path), "파일이 없다: " + path);
            return File.ReadAllText(path);
        }

        private static int CountOccurrences(string source, string word)
        {
            int count = 0;
            int index = source.IndexOf(word, StringComparison.Ordinal);
            while (index != NotFound)
            {
                count++;
                index = source.IndexOf(word, index + word.Length, StringComparison.Ordinal);
            }

            return count;
        }
    }
}
