using System.Collections.Generic;
using System.IO;
using UnityEngine;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 의뢰와 목장이 지키는 경계를 소스 글자로 확인한다: 순수 모델과 코덱은 엔진과 에셋과 난수를 모르고,
    /// 저장 DTO 에는 정수와 글자와 목록만 있다.
    /// 주석에 적은 것도 센다 (주석과 코드를 가르지 않아야 검사가 단순하다). 경로는 Application.dataPath 에서만 얻는다.
    /// </summary>
    public sealed class RanchModelRulesTests
    {
        private const string ScriptsFolder = "_Project/Scripts";
        private const string RuntimeFolderName = "Runtime";
        private const string GameplayFolderName = "Gameplay";

        [Test]
        public void PureModels_Sources_DoNotKnowEngineOrAssets()
        {
            // 날짜와 수만으로 답하려면 엔진의 네임스페이스와 오브젝트, 에셋, 서비스, 엔진의 시계, 난수, 런타임마다 다른 해시를 몰라야 한다.
            string[] fileNames =
            {
                "QuestProgress.cs",
                "RanchLedger.cs",
                "QuestSaveCodec.cs",
                "RanchSaveCodec.cs",
            };
            string[] forbiddenWords =
            {
                "UnityEngine",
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

            List<string> offenders = FindOffenders(fileNames, forbiddenWords);

            Assert.IsEmpty(offenders, "순수 모델과 코덱에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void SaveDtos_Sources_HoldOnlyIntsStringsAndLists()
        {
            string[] fileNames =
            {
                "QuestSaveData.cs",
                "RanchSaveData.cs",
                "RanchAnimalSaveData.cs",
            };

            // 계절과 날씨는 날짜에서 나온다. 실수와 참거짓, 엔진의 구조체는 파일 형식에 두지 않는다 (돌봤는가는 날짜로 적는다).
            string[] forbiddenWords =
            {
                "Season",
                "Weather",
                "float",
                "bool",
                "enum",
                "Vector2Int",
            };

            List<string> offenders = FindOffenders(fileNames, forbiddenWords);

            Assert.IsEmpty(offenders, "저장 DTO 에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        private static List<string> FindOffenders(string[] fileNames, string[] forbiddenWords)
        {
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

            return offenders;
        }

        private static string ReadSource(string path)
        {
            Assert.IsTrue(File.Exists(path), "파일이 없다: " + path);
            return File.ReadAllText(path);
        }
    }
}
