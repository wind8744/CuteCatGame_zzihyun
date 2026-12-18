using System.Collections.Generic;
using System.IO;
using UnityEngine;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 공방이 지키는 경계를 소스 글자로 확인한다 (M11b S10): 순수 모델과 코덱은 엔진과 에셋과 난수를 모르고,
    /// 저장 DTO 에는 정수와 글자와 목록만 있다. 공방의 주인에는 프레임마다 도는 메시지가 없다.
    /// 주석에 적은 것도 센다 (주석과 코드를 가르지 않아야 검사가 단순하다). 경로는 Application.dataPath 에서만 얻는다.
    /// </summary>
    public sealed class AtelierModelRulesTests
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
                "AtelierStation.cs",
                "AtelierLedger.cs",
                "AtelierShift.cs",
                "AtelierSaveCodec.cs",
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
                "AtelierSaveData.cs",
                "AtelierSlotSaveData.cs",
            };

            // 다 됐는가는 날짜에서 나온다. 실수와 참거짓, 엔진의 구조체, 진행 정도는 파일 형식에 두지 않는다.
            string[] forbiddenWords =
            {
                "Season",
                "Weather",
                "float",
                "bool",
                "enum",
                "Vector2Int",
                "Progress",
                "Timer",
            };

            List<string> offenders = FindOffenders(fileNames, forbiddenWords);

            Assert.IsEmpty(offenders, "저장 DTO 에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void AtelierController_Source_HasNoPerFrameMessages()
        {
            // 공방은 이벤트에만 움직인다 (다 됐는가는 물을 때 날짜로 답한다). 프레임마다 도는 메시지를 두지 않는다.
            string[] fileNames = { "AtelierController.cs" };
            string[] forbiddenWords =
            {
                "void Update",
                "void LateUpdate",
                "void FixedUpdate",
            };

            List<string> offenders = FindOffenders(fileNames, forbiddenWords);

            Assert.IsEmpty(offenders, "공방의 주인에 프레임마다 도는 메시지가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        private static List<string> FindOffenders(string[] fileNames, string[] forbiddenWords)
        {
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

            return offenders;
        }
    }
}
