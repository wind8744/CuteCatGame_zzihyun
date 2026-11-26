using System.Collections.Generic;
using System.IO;
using UnityEngine;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 주민의 순수 모델과 주민 스크립트가 지키는 경계를 소스 글자로 확인한다. 주석에 적은 것도 센다 (주석과 코드를 가르지 않아야 검사가 단순하다).
    /// 경로는 Application.dataPath 에서만 얻는다.
    /// </summary>
    public sealed class ResidentModelRulesTests
    {
        private const string ScriptsFolder = "_Project/Scripts";
        private const string RuntimeFolderName = "Runtime";
        private const string GameplayFolderName = "Gameplay";

        [Test]
        public void PureResidentFiles_Source_DoesNotUseUnityObjects()
        {
            // 규칙과 복원 검증을 전부 가진 순수 파일들. EditMode 테스트만으로 닫히려면 엔진 오브젝트, 에셋, 서비스, 시간을 몰라야 한다.
            string[] fileNames =
            {
                "Friendship.cs",
                "ResidentRules.cs",
                "ResidentSaveCodec.cs",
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

            AssertNoWords(fileNames, forbiddenWords, "순수 모델과 코덱에 쓰지 않는 글자가 있다 (주석 포함): ");
        }

        [Test]
        public void ResidentScripts_Source_HaveNoPerFrameMessages()
        {
            // 주민은 버스의 두 이벤트로만 움직인다. 프레임마다 도는 메시지를 두지 않는다.
            string[] fileNames =
            {
                "Resident.cs",
                "ResidentController.cs",
            };
            string[] forbiddenWords =
            {
                "void Update",
                "void LateUpdate",
                "void FixedUpdate",
            };

            AssertNoWords(fileNames, forbiddenWords, "주민 스크립트에 프레임마다 도는 메시지가 있다 (주석 포함): ");
        }

        private static void AssertNoWords(string[] fileNames, string[] forbiddenWords, string message)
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

            Assert.IsEmpty(offenders, message + string.Join(", ", offenders));
        }
    }
}
