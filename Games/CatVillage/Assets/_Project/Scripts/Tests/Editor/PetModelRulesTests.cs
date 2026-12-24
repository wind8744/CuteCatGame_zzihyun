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

        private const string UiFolderName = "UI";
        private const string PetFileName = "Pet.cs";
        private const string PetControllerFileName = "PetController.cs";
        private const string PlayerControllerFileName = "PlayerController.cs";
        private const string NoticeHudFileName = "NoticeHud.cs";
        private const string LateUpdateDeclaration = "void LateUpdate";
        private const int LateUpdateCount = 1;
        private const string PetCanUseCall = "_pets.CanUseAt(";
        private const int PetCanUseCount = 1;
        private const string PetUseCall = "_pets.UseAt(";
        private const int PetUseCount = 1;
        private const string PetAttendCall = "_pets.Attend(";
        private const string PetUnattendCall = "_pets.Unattend(";
        private const string DecorCanUseCall = "_decor.CanUseAt(";
        private const string GeneralTargetReturn = "return UseTargetInPlace(target);";
        private const string NoticeValueWord = "PetNotice";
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
                "Gameplay/Pet.cs",
                "Gameplay/PetController.cs",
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

        [Test]
        public void Pet_Source_IsNotATapTargetAndHasNoFrameMessages()
        {
            // 오브젝트는 상태가 없다. 지역이 탭으로 찾아 주는 대상이 아니고, 스스로 움직이지 않는다 (주인이 한 걸음씩 옮긴다).
            string[] fileNames = { PetFileName };
            string[] forbiddenWords = { "Interactable", "void Update", "void LateUpdate", "void FixedUpdate" };

            List<string> offenders = FindWordsIn(GameplayFolderName, fileNames, forbiddenWords);

            Assert.IsEmpty(offenders, PetFileName + " 에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void PetController_Source_NeverChangesPathsOrGivesThings()
        {
            // 주인은 길을 바꾸지 않고 (격자, 방문자, 가구의 타일, 고양이의 길과 자리), 가방에 넣거나 재화를 바꾸지 않고, 저장을 스스로 부르지 않는다.
            // 프레임마다의 일은 고양이가 움직인 뒤의 한 곳뿐이다.
            string source = ReadSource(GameplayFolderName, PetControllerFileName);
            string[] fileNames = { PetControllerFileName };
            string[] forbiddenWords =
            {
                "SetWalkable",
                "AddVisitor",
                "SetDecorTile",
                "SetPath(",
                "Teleport(",
                "TryAdd",
                "TryExchange",
                "Coins",
                "Economy",
                "void Update",
                "void FixedUpdate",
                "async",
                "_saves.Save",
            };

            List<string> offenders = FindWordsIn(GameplayFolderName, fileNames, forbiddenWords);

            Assert.IsEmpty(
                offenders, PetControllerFileName + " 에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
            Assert.AreEqual(
                LateUpdateCount, CountOf(source, LateUpdateDeclaration), PetControllerFileName + " 의 " + LateUpdateDeclaration);
        }

        [Test]
        public void PlayerController_Source_AsksThePetOwnerInOnePlace()
        {
            // 애완동물의 주인을 부르는 곳은 판정 하나(칸마다 묻는 한 곳)와 실행 하나(동작 버튼이 그 자리에서)다.
            // M10d S5: 탭 길의 "걸어가 도착한 자리의 실행" 과 평소의 이동이 없어져 실행은 둘에서 하나다. 대상 일반(그 자리의 Interact)으로 떨어지는 줄도 하나다.
            // 칸 안의 순서(꾸미기 > 애완동물 > 대상 일반)는 소스의 줄 순서가 아니라 ActionPicker 가 정한다: 묻는 곳은 비트를 모으기만 하고
            // 실행은 고른 종류의 switch 다. 그래서 순서는 EditMode ActionPickerTests (KindOf_FrontCell_FollowsInCellPriority,
            // KindOf_FrontPetWithFurnitureHeld_PlacesFirst, KindOf_Companion_OnlyFrontOrOwnNotNeighbor) 의 표가 지킨다 (M10d R1).
            // M11b S15 "멈추면 대상": 동반이 맨 마지막 대상이 되어도 묻는 곳과 하는 곳은 그대로 하나씩이다. 늘어난 부름은 대상이 된 애완동물이 고양이를 보게 하는 것 (M11c S21 부터 그 순간의 반응도) 과 그것을 놓는 것 하나씩뿐이고,
            // 순서(맨 마지막)는 Pick_CompanionOfferedAfterWait_IsLastOfAll 의 표가 지킨다.
            string source = ReadSource(GameplayFolderName, PlayerControllerFileName);

            Assert.AreEqual(PetCanUseCount, CountOf(source, PetCanUseCall), PlayerControllerFileName + " 의 " + PetCanUseCall);
            Assert.AreEqual(PetUseCount, CountOf(source, PetUseCall), PlayerControllerFileName + " 의 " + PetUseCall);
            Assert.AreEqual(1, CountOf(source, PetAttendCall), PlayerControllerFileName + " 의 " + PetAttendCall);
            Assert.AreEqual(1, CountOf(source, PetUnattendCall), PlayerControllerFileName + " 의 " + PetUnattendCall);
            Assert.AreEqual(1, CountOf(source, GeneralTargetReturn), PlayerControllerFileName + " 의 " + GeneralTargetReturn);
            Assert.AreEqual(1, CountOf(source, DecorCanUseCall), PlayerControllerFileName + " 의 " + DecorCanUseCall);
        }

        [Test]
        public void NoticeHud_Source_KnowsOnlyTheNoticeValue()
        {
            // 안내는 버스의 값만 안다. 주인도 장부도 게임플레이의 네임스페이스도 모른다.
            string source = ReadSource(UiFolderName, NoticeHudFileName);
            string[] forbiddenWords = { "PetController", "PetRoster", "Gameplay." };

            Assert.IsTrue(source.Contains(NoticeValueWord), NoticeHudFileName + " 에 없다: " + NoticeValueWord);
            foreach (string word in forbiddenWords)
            {
                Assert.IsFalse(source.Contains(word), NoticeHudFileName + " 에 쓰지 않는 글자가 있다 (주석 포함): " + word);
            }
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
