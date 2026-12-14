using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 일꾼이 지키는 경계를 소스 글자로 확인한다: 순수 모델과 코덱은 엔진과 에셋과 난수를 모르고,
    /// 저장 DTO 에는 정수와 글자와 목록만 있다. 일꾼 창은 DayCycle 의 흐름이고 잠그는 곳은 여전히 하나다.
    /// 일꾼의 스크립트에는 프레임마다 도는 메시지가 없고, 주인은 하루의 끝과 비운 날을 가리지 않으며, 다른 주인들은 일꾼을 모른다.
    /// 주석에 적은 것도 센다 (주석과 코드를 가르지 않아야 검사가 단순하다). 경로는 Application.dataPath 에서만 얻는다.
    /// </summary>
    public sealed class WorkModelRulesTests
    {
        private const string ScriptsFolder = "_Project/Scripts";
        private const string RuntimeFolderName = "Runtime";
        private const string GameplayFolderName = "Gameplay";
        private const string UiFolderName = "UI";
        private const string DayCycleFileName = "DayCycle.cs";
        private const string WorkControllerFileName = "WorkController.cs";

        private const string LockInputStatement = "_player.enabled = false";
        private const string WorkFlowWord = "Flow.Work";
        private const string RanchOwnerField = "private RanchController _ranch;";
        private const string RanchExpansionCase = "case ExpansionKind.Ranch:";

        [Test]
        public void PureModels_Sources_DoNotKnowEngineOrAssets()
        {
            // 번호와 id 와 날짜만으로 답하려면 엔진의 네임스페이스와 오브젝트, 에셋, 서비스, 엔진의 시계, 난수, 런타임마다 다른 해시를 몰라야 한다.
            string[] fileNames =
            {
                "WorkRoster.cs",
                "WorkSaveCodec.cs",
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
                "WorkSaveData.cs",
                "WorkJobSaveData.cs",
                "WorkCrateEntrySaveData.cs",
            };

            // 계절과 날씨는 날짜에서 나온다. 실수와 참거짓, 엔진의 구조체는 파일 형식에 두지 않는다 (오늘 일했는가는 날짜로 적는다).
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

        [Test]
        public void DayCycle_Source_LocksInOnePlaceAndKnowsTheWorkFlow()
        {
            string folder = Path.Combine(Application.dataPath, ScriptsFolder, RuntimeFolderName, GameplayFolderName);
            string source = ReadSource(Path.Combine(folder, DayCycleFileName));

            // 흐름이 하나 늘어도 입력을 잠그는 곳은 TryBeginFlow 하나다.
            Assert.AreEqual(1, CountOf(source, LockInputStatement), "입력을 잠그는 곳의 수: " + LockInputStatement);
            StringAssert.Contains(WorkFlowWord, source, "일꾼 창이 흐름이 아니다");

            // 하루의 주인은 일꾼이 맡는 일의 대상을 모른다 (일꾼의 주인에게 창을 띄워 달라고만 한다).
            // 넓히기의 축사 줄을 목장의 주인에게 넘기는 참조와 분기만 뺀다 (M11 S4. 그 둘이 하나씩인지는 RanchModelRulesTests 가 센다).
            string rest = source.Replace(RanchOwnerField, string.Empty).Replace(RanchExpansionCase, string.Empty);
            string[] forbiddenWords = { "Ranch", "Animal", "Fishing", "Forage" };
            foreach (string word in forbiddenWords)
            {
                Assert.IsFalse(rest.Contains(word), DayCycleFileName + " 에 쓰지 않는 글자가 있다 (주석 포함): " + word);
            }
        }

        [Test]
        public void WorkScripts_Sources_HaveNoPerFrameMessages()
        {
            // 일꾼의 것은 이벤트와 탭에만 움직인다. 프레임마다 도는 메시지를 두지 않는다.
            string[] gameplayFileNames = { WorkControllerFileName, "WorkBoard.cs" };
            string[] uiFileNames = { "WorkPanel.cs" };
            string[] forbiddenWords =
            {
                "void Update",
                "void LateUpdate",
                "void FixedUpdate",
            };

            List<string> offenders = FindOffenders(gameplayFileNames, forbiddenWords);
            offenders.AddRange(FindOffenders(UiFolderName, uiFileNames, forbiddenWords));

            Assert.IsEmpty(offenders, "일꾼의 스크립트에 프레임마다 도는 메시지가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void WorkController_Source_SettlesOnlyOnDayStartedAndDoesNotTellDaysApart()
        {
            // 하루치는 새 날의 시작에만 치른다. 하루의 끝을 듣지 않고, 깨어서 맞은 날과 비운 날을 가리지 않고, 저장을 따로 부르지 않는다.
            string[] fileNames = { WorkControllerFileName };
            string[] forbiddenWords = { "DayEnded", "WhileAway", "_saves.Save" };

            List<string> offenders = FindOffenders(fileNames, forbiddenWords);

            Assert.IsEmpty(offenders, WorkControllerFileName + " 에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void OtherOwners_Sources_DoNotKnowWork()
        {
            // 재화·가방·주민·탭의 주인은 일꾼을 모른다 (불릴 뿐이다). 게시판은 Interactable 의 길로 간다.
            string[] fileNames =
            {
                "EconomyController.cs",
                "InventoryController.cs",
                "ResidentController.cs",
                "PlayerController.cs",
            };
            string[] forbiddenWords = { "Work" };

            List<string> offenders = FindOffenders(fileNames, forbiddenWords);

            Assert.IsEmpty(offenders, "다른 주인의 소스에 일꾼의 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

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

        private static List<string> FindOffenders(string[] fileNames, string[] forbiddenWords)
        {
            return FindOffenders(GameplayFolderName, fileNames, forbiddenWords);
        }

        private static List<string> FindOffenders(string folderName, string[] fileNames, string[] forbiddenWords)
        {
            string folder = Path.Combine(Application.dataPath, ScriptsFolder, RuntimeFolderName, folderName);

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
