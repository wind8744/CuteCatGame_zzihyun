using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 집 꾸미기의 순수 모델과 저장 DTO, 주인과 그 이웃이 지키는 경계를 소스 글자로 확인한다. 주석에 적은 것도 센다 (주석과 코드를 가르지 않아야 검사가 단순하다).
    /// 경로는 Application.dataPath 에서만 얻는다.
    /// </summary>
    public sealed class DecorModelRulesTests
    {
        private const string ScriptsFolder = "_Project/Scripts";
        private const string RuntimeFolderName = "Runtime";
        private const string GameplayFolderName = "Gameplay";
        private const string UiFolderName = "UI";

        private const string DecorWord = "Decor";
        private const string FurnitureWord = "Furniture";

        private const string DayCycleFileName = "DayCycle.cs";
        private const string LockInputStatement = "_player.enabled = false";
        private const string FurnitureShopFlowWord = "Flow.FurnitureShop";
        private const string CraftFlowWord = "Flow.Craft";

        [Test]
        public void PureModels_Sources_DoNotKnowAssetsOrServices()
        {
            // 놓기의 규칙과 복원 검증을 전부 가진 순수 파일들. EditMode 테스트만으로 닫히려면 엔진 오브젝트, 에셋, 서비스, 시간, 난수를 몰라야 한다.
            string[] fileNames =
            {
                "DecorLayout.cs",
                "DecorPiece.cs",
                "DecorCheck.cs",
                "DecorSaveCodec.cs",
            };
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

            List<string> offenders = FindWords(fileNames, forbiddenWords);

            Assert.IsEmpty(offenders, "순수 모델과 코덱에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void SaveDtos_Sources_HoldOnlyIntsStringsAndLists()
        {
            // 저장에는 글자와 정수와 그 목록만 싣는다. 계절과 날씨는 날짜에서 나오고, 길을 막는가는 아이템에서 나온다.
            string[] fileNames =
            {
                "DecorSaveData.cs",
                "DecorPieceSaveData.cs",
            };
            string[] forbiddenWords =
            {
                "Season",
                "Weather",
                "float",
                "bool",
                "enum",
                "Vector2Int",
            };

            List<string> offenders = FindWords(fileNames, forbiddenWords);

            Assert.IsEmpty(offenders, "저장 DTO 에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void DayCycle_Source_LocksInOnePlaceAndKnowsTheTwoFlows()
        {
            string source = ReadSource(GameplayFolderName, DayCycleFileName);

            // 흐름이 둘 늘어도 입력을 잠그는 곳은 TryBeginFlow 하나다.
            Assert.AreEqual(1, CountOf(source, LockInputStatement), "입력을 잠그는 곳의 수: " + LockInputStatement);
            StringAssert.Contains(FurnitureShopFlowWord, source, "가구 가게의 창이 흐름이 아니다");
            StringAssert.Contains(CraftFlowWord, source, "작업대의 창이 흐름이 아니다");
        }

        [Test]
        public void DecorScripts_Sources_HaveNoPerFrameMessages()
        {
            // 꾸미기에는 매 프레임 도는 것이 없다. 탭 한 번과 지역에 들어선 순간, 창의 버튼이 눌린 순간에만 일한다.
            string[] fileNames =
            {
                "DecorController.cs",
                "FurnitureStall.cs",
                "CraftTable.cs",
            };
            string[] forbiddenWords =
            {
                "void Update",
                "void LateUpdate",
                "void FixedUpdate",
            };

            string[] uiFileNames =
            {
                "FurniturePanel.cs",
            };

            List<string> offenders = FindWords(fileNames, forbiddenWords);
            offenders.AddRange(FindWordsIn(UiFolderName, uiFileNames, forbiddenWords));

            Assert.IsEmpty(offenders, "꾸미기의 스크립트에 매 프레임 도는 메시지가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void DecorController_Source_DoesNotFollowTheClockOrSaveByItself()
        {
            // 날마다 바뀌는 것이 없고, 저장은 평소의 시점(지역 전환, 잠, 주기)에 실린다. 날이 시작된 것 (DayStarted) 은 첫 아침의 선물 하나 때문에 듣는다 (M10h).
            string[] fileNames =
            {
                "DecorController.cs",
            };
            string[] forbiddenWords =
            {
                "DayEnded",
                "ClockChanged",
                "WhileAway",
                "_saves.Save",
            };

            List<string> offenders = FindWords(fileNames, forbiddenWords);

            Assert.IsEmpty(offenders, "꾸미기의 주인이 시계를 따르거나 스스로 저장한다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void OtherOwners_Sources_DoNotKnowDecor()
        {
            // 가방, 선물, 요리, 의뢰, 일꾼, 밭의 주인과 두 창은 꾸미기를 모른다. 불릴 뿐이다.
            string[] gameplayFileNames =
            {
                "InventoryController.cs",
                "Inventory.cs",
                "ResidentController.cs",
                "CookingController.cs",
                "QuestController.cs",
                "WorkController.cs",
                "FarmController.cs",
            };
            string[] uiFileNames =
            {
                "ShopPanel.cs",
                "KitchenPanel.cs",
            };
            string[] forbiddenWords =
            {
                DecorWord,
                FurnitureWord,
            };

            List<string> offenders = FindWords(gameplayFileNames, forbiddenWords);
            offenders.AddRange(FindWordsIn(UiFolderName, uiFileNames, forbiddenWords));

            Assert.IsEmpty(offenders, "다른 주인이 꾸미기를 안다 (주석 포함): " + string.Join(", ", offenders));

            // 출하의 주인이 아는 것은 아이템의 종류 하나뿐이다: 고른 칸의 가구도 출하한다는 판정의 그 한 번.
            string economy = ReadSource(GameplayFolderName, "EconomyController.cs");
            Assert.AreEqual(0, CountOf(economy, DecorWord), "EconomyController.cs 에 " + DecorWord + " 가 있다 (주석 포함)");
            Assert.AreEqual(
                1, CountOf(economy, FurnitureWord), "EconomyController.cs 의 " + FurnitureWord + " 는 정확히 한 번이어야 한다 (주석 포함)");
            Assert.AreEqual(
                1, CountOf(economy, "ItemKind.Furniture"), "그 한 번은 종류의 비교(ItemKind.Furniture)여야 한다");
        }

        [Test]
        public void PlayerController_Source_KnowsOnlyTheDecorOwner()
        {
            // 동작 버튼의 갈래는 꾸미기의 주인 하나만 안다. 가구, 가게, 작업대, 확장, 배치의 모델은 그 주인의 일이다.
            string[] fileNames =
            {
                "PlayerController.cs",
            };
            string[] forbiddenWords =
            {
                FurnitureWord,
                "Craft",
                "Shop",
                "Expand",
                "Layout",
            };

            List<string> offenders = FindWords(fileNames, forbiddenWords);

            Assert.IsEmpty(offenders, "PlayerController 에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));

            // 묻는 곳은 칸마다 묻는 한 곳, 하는 곳은 동작 버튼이 그 자리에서 하는 한 곳이다 (M10d S5: 걸어가 도착한 자리가 없어져 둘에서 하나).
            string source = ReadSource(GameplayFolderName, "PlayerController.cs");
            Assert.AreEqual(1, CountOf(source, "_decor.CanUseAt("), "_decor.CanUseAt( 의 수");
            Assert.AreEqual(1, CountOf(source, "_decor.UseAt("), "_decor.UseAt( 의 수");
        }

        [Test]
        public void WorldController_Source_DoesNotKnowDecor()
        {
            // 월드가 아는 것은 "넓힌 프리팹"뿐이다. 누가 왜 넓혔는지는 모른다.
            string[] fileNames =
            {
                "WorldController.cs",
            };
            string[] forbiddenWords =
            {
                DecorWord,
                FurnitureWord,
            };

            List<string> offenders = FindWords(fileNames, forbiddenWords);

            Assert.IsEmpty(offenders, "WorldController 가 꾸미기를 안다 (주석 포함): " + string.Join(", ", offenders));
        }

        // Gameplay 폴더의 그 파일들에서 금지한 글자를 찾아 "파일 의 글자" 로 돌려준다. 파일이 없으면 실패한다.
        private static List<string> FindWords(string[] fileNames, string[] forbiddenWords)
        {
            return FindWordsIn(GameplayFolderName, fileNames, forbiddenWords);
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
            string folder = Path.Combine(Application.dataPath, ScriptsFolder, RuntimeFolderName, folderName);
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
