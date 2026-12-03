using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 애완동물의 순수 모델과 저장 DTO, 그 이웃이 지키는 경계를 소스 글자로 확인한다. 주석에 적은 것도 센다 (주석과 코드를 가르지 않아야 검사가 단순하다).
    /// 경로는 Application.dataPath 에서만 얻는다.
    /// </summary>
    public sealed class PetModelRulesTests
    {
        private const string ScriptsFolder = "_Project/Scripts";
        private const string RuntimeFolderName = "Runtime";
        private const string CoreFolderName = "Core";
        private const string GameplayFolderName = "Gameplay";

        private const string VisitsFileName = "PetVisits.cs";
        private const string RollCall = "DailyRoll.Roll(";
        private const int RollCallCount = 2;

        private const string StaticWord = "static";
        private const string PetWord = "Pet";

        [Test]
        public void PureModels_Sources_DoNotKnowEngineOrAssets()
        {
            // 먹이·시무룩·따라가기의 규칙과 복원 검증을 전부 가진 순수 파일들. EditMode 테스트만으로 닫히려면 엔진 오브젝트, 에셋, 서비스, 시간, 난수를 몰라야 한다.
            string[] gameplayFileNames =
            {
                "PetRoster.cs",
                "PetFeedResult.cs",
                "FollowTrail.cs",
                "FollowStep.cs",
                "PetSaveCodec.cs",
            };
            string[] coreFileNames = { VisitsFileName };
            string[] forbiddenWords =
            {
                "MonoBehaviour",
                "ScriptableObject",
                "GameObject",
                "Definition",
                "Catalog",
                "Settings",
                "Services",
                "JsonUtility",
                "Time.",
                "CatLog",
                "Random",
                "GetHashCode",
            };

            List<string> offenders = FindWordsIn(GameplayFolderName, gameplayFileNames, forbiddenWords);
            offenders.AddRange(FindWordsIn(CoreFolderName, coreFileNames, forbiddenWords));

            Assert.IsEmpty(offenders, "순수 모델과 코덱에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void SaveDtos_Sources_HoldOnlyIntsStringsAndLists()
        {
            // 저장에는 글자와 정수와 그 목록만 싣는다. 위치·시무룩·하트는 적지 않는다 (날짜와 수에서 나온다).
            // 필드 이름 _id 는 쓰지 않는다: 섹션의 수를 세는 기존 테스트가 그 글자를 센다.
            string[] fileNames =
            {
                "PetSaveData.cs",
                "PetsSaveData.cs",
            };
            string[] forbiddenWords =
            {
                "float",
                "bool",
                "enum",
                "Vector2Int",
                "Season",
                "Weather",
                "private string _id",
            };

            List<string> offenders = FindWordsIn(GameplayFolderName, fileNames, forbiddenWords);

            Assert.IsEmpty(offenders, "저장 DTO 에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void PetVisits_Source_RollsOnlyThroughDailyRoll()
        {
            // 나타남은 (날짜, 종의 번호, 씨앗)의 함수다. 주사위 둘(첫 날, 둘째 날)이 전부이고 다른 난수·시계를 쓰지 않는다.
            string source = ReadSource(CoreFolderName, VisitsFileName);
            string[] forbiddenWords = { "Random", "Time.", "GetHashCode", "DateTime" };

            Assert.AreEqual(RollCallCount, CountOf(source, RollCall), VisitsFileName + " 의 " + RollCall);
            foreach (string word in forbiddenWords)
            {
                Assert.IsFalse(source.Contains(word), VisitsFileName + " 에 쓰지 않는 글자가 있다 (주석 포함): " + word);
            }
        }

        [Test]
        public void PetSources_DeclareNoStaticFields()
        {
            // 이 마일스톤의 새 런타임 파일. 정적인 것은 메서드, 클래스, 상수뿐이다 (플레이 사이에 남는 상태가 없다).
            string[] relativePaths =
            {
                "Core/PetVisits.cs",
                "Core/PetNoticeKind.cs",
                "Core/PetNotice.cs",
                "Data/PetDefinition.cs",
                "Data/PetSettings.cs",
                "Gameplay/PetFeedResult.cs",
                "Gameplay/PetRoster.cs",
                "Gameplay/FollowStep.cs",
                "Gameplay/FollowTrail.cs",
                "Gameplay/PetSaveData.cs",
                "Gameplay/PetsSaveData.cs",
                "Gameplay/PetSaveCodec.cs",
            };
            string folder = Path.Combine(Application.dataPath, ScriptsFolder, RuntimeFolderName);
            var offenders = new List<string>();

            foreach (string relativePath in relativePaths)
            {
                string path = Path.Combine(folder, relativePath);
                Assert.IsTrue(File.Exists(path), "파일이 없다: " + path);

                string[] lines = File.ReadAllLines(path);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (!line.Contains(StaticWord))
                    {
                        continue;
                    }

                    bool isAllowed = line.Contains("(") || line.Contains("class") || line.Contains("const");
                    if (!isAllowed)
                    {
                        offenders.Add(relativePath + ":" + (i + 1));
                    }
                }
            }

            Assert.IsEmpty(offenders, "정적 필드로 보이는 줄이 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void OtherOwners_Sources_DoNotKnowPets()
        {
            // 애완동물을 아는 런타임은 탭을 넘기는 쪽 하나다. 하루, 지역, 길, 꾸미기, 주민, 가방과 그 밖의 주인들은 모른다.
            string[] fileNames =
            {
                "DayCycle.cs",
                "DecorLayout.cs",
                "DecorController.cs",
                "WorldController.cs",
                "Region.cs",
                "WalkGrid.cs",
                "ResidentController.cs",
                "InventoryController.cs",
                "Inventory.cs",
                "EconomyController.cs",
                "CookingController.cs",
                "QuestController.cs",
                "WorkController.cs",
                "FarmController.cs",
                "ForageController.cs",
                "FishingController.cs",
                "RanchController.cs",
            };
            string[] forbiddenWords = { PetWord };

            List<string> offenders = FindWordsIn(GameplayFolderName, fileNames, forbiddenWords);

            Assert.IsEmpty(offenders, "애완동물을 몰라야 하는 파일에 그 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        // Runtime 아래 그 폴더의 파일을 읽는다. 파일이 없으면 실패한다.
        private static string ReadSource(string folderName, string fileName)
        {
            string path = Path.Combine(Application.dataPath, ScriptsFolder, RuntimeFolderName, folderName, fileName);
            Assert.IsTrue(File.Exists(path), "파일이 없다: " + path);
            return File.ReadAllText(path);
        }

        // 글자가 나오는 횟수 (겹치지 않게 센다).
        private static int CountOf(string source, string word)
        {
            int count = 0;
            int index = source.IndexOf(word, StringComparison.Ordinal);
            while (index >= 0)
            {
                count++;
                index = source.IndexOf(word, index + word.Length, StringComparison.Ordinal);
            }

            return count;
        }

        // Runtime 아래 그 폴더의 그 파일들에서 금지한 글자를 찾아 "파일 의 글자" 로 돌려준다. 파일이 없으면 실패한다.
        private static List<string> FindWordsIn(string folderName, string[] fileNames, string[] forbiddenWords)
        {
            var offenders = new List<string>();
            foreach (string fileName in fileNames)
            {
                string source = ReadSource(folderName, fileName);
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
