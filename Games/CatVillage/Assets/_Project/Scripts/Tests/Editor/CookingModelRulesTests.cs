using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 요리가 지키는 경계를 소스 글자로 확인한다: 가방은 빼고 넣을 뿐 요리의 뜻을 모른다.
    /// 요리 창은 DayCycle 의 흐름이고 잠그는 곳은 여전히 하나다. 요리의 스크립트에는 프레임마다 도는 메시지가 없다.
    /// 저장하는 것은 정수 하나고, 동작의 길은 먹기의 주인만 알고, 걷기는 왜 빨라지는지 모른다.
    /// 주석에 적은 것도 센다 (주석과 코드를 가르지 않아야 검사가 단순하다). 경로는 Application.dataPath 에서만 얻는다.
    /// </summary>
    public sealed class CookingModelRulesTests
    {
        private const string ScriptsFolder = "_Project/Scripts";
        private const string RuntimeFolderName = "Runtime";
        private const string InventoryPath = "Gameplay/Inventory.cs";
        private const string DayCyclePath = "Gameplay/DayCycle.cs";
        private const string CookingControllerPath = "Gameplay/CookingController.cs";
        private const string StovePath = "Gameplay/Stove.cs";
        private const string KitchenPanelPath = "UI/KitchenPanel.cs";
        private const string FedHudPath = "UI/FedHud.cs";
        private const string SaveDtoPath = "Gameplay/CookingSaveData.cs";
        private const string PlayerControllerPath = "Gameplay/PlayerController.cs";
        private const string CatMoverPath = "Gameplay/CatMover.cs";
        private const string EatConfirmPath = "Gameplay/EatConfirm.cs";

        private const string LockInputStatement = "_player.enabled = false";
        private const string KitchenFlowWord = "Flow.Kitchen";
        private const string BoardFlowWord = "Flow.Board";
        private const string CanEatCall = "_cooking.CanEat()";
        private const string EatCall = "_cooking.EatSelected()";

        [Test]
        public void Inventory_Source_DoesNotKnowCooking()
        {
            // 엔진과 에셋의 글자는 FarmModelRulesTests 가 본다. 여기는 요리의 글자만 본다.
            string[] relativePaths = { InventoryPath };
            string[] forbiddenWords = { "Recipe", "Cook", "Dish" };

            List<string> offenders = FindOffenders(relativePaths, forbiddenWords);

            Assert.IsEmpty(offenders, "가방에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void DayCycle_Source_LocksInOnePlaceAndKnowsTheKitchenFlow()
        {
            string source = ReadSource(DayCyclePath);

            // 흐름이 하나 늘어도 입력을 잠그는 곳은 TryBeginFlow 하나다.
            Assert.AreEqual(1, CountOf(source, LockInputStatement), "입력을 잠그는 곳의 수: " + LockInputStatement);
            StringAssert.Contains(KitchenFlowWord, source, "요리 창이 흐름이 아니다");
            StringAssert.Contains(BoardFlowWord, source, "게시판 창의 흐름이 사라졌다");
        }

        [Test]
        public void CookingScripts_Sources_HaveNoPerFrameMessages()
        {
            // 조리는 버튼을 누를 때만, 창은 열려 있는 동안의 흐름으로만 돈다.
            string[] relativePaths = { CookingControllerPath, StovePath, KitchenPanelPath, FedHudPath };
            string[] forbiddenWords = { "void Update", "void LateUpdate", "void FixedUpdate" };

            List<string> offenders = FindOffenders(relativePaths, forbiddenWords);

            Assert.IsEmpty(offenders, "요리의 스크립트에 프레임마다 도는 메시지가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void SaveDto_Source_HoldsOnlyInts()
        {
            // 저장하는 것은 먹은 날짜 하나다. 먹은 상태와 속도는 날짜에서 나온다.
            string[] relativePaths = { SaveDtoPath };
            string[] forbiddenWords = { "float", "bool", "enum", "Vector2Int", "string", "List" };

            List<string> offenders = FindOffenders(relativePaths, forbiddenWords);

            Assert.IsEmpty(offenders, "저장 DTO 에 정수가 아닌 것이 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void PlayerController_Source_KnowsOnlyTheEatingOwner()
        {
            string[] relativePaths = { PlayerControllerPath };
            string[] forbiddenWords = { "Recipe", "Kitchen", "Stove" };

            List<string> offenders = FindOffenders(relativePaths, forbiddenWords);

            Assert.IsEmpty(offenders, "탭의 길에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));

            // 먹기의 갈래는 하나다. 묻는 곳도 먹는 곳도 한 번씩이다.
            string source = ReadSource(PlayerControllerPath);
            Assert.AreEqual(1, CountOf(source, CanEatCall), "먹을 수 있는지 묻는 곳의 수: " + CanEatCall);
            Assert.AreEqual(1, CountOf(source, EatCall), "먹는 곳의 수: " + EatCall);
        }

        [Test]
        public void EatConfirm_Source_IsPureLogic()
        {
            // 확인은 넘겨받은 시각만 본다. 엔진의 시계도, 버스도, 가방도 모른다.
            string[] relativePaths = { EatConfirmPath };
            string[] forbiddenWords = { "using UnityEngine", "Time.", "MonoBehaviour", "Services", "EventBus", "Inventory" };

            List<string> offenders = FindOffenders(relativePaths, forbiddenWords);

            Assert.IsEmpty(offenders, "먹기의 확인에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void CatMover_Source_DoesNotKnowWhyItIsFaster()
        {
            // 걷는 것은 배율만 안다. 누가 왜 바꾸는지는 모른다.
            string[] relativePaths = { CatMoverPath };
            string[] forbiddenWords = { "Fed", "Cook", "Dish", "Services", "EventBus" };

            List<string> offenders = FindOffenders(relativePaths, forbiddenWords);

            Assert.IsEmpty(offenders, "걷기에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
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

        private static List<string> FindOffenders(string[] relativePaths, string[] forbiddenWords)
        {
            var offenders = new List<string>();
            foreach (string relativePath in relativePaths)
            {
                string source = ReadSource(relativePath);
                foreach (string word in forbiddenWords)
                {
                    if (source.Contains(word))
                    {
                        offenders.Add(relativePath + " 의 " + word);
                    }
                }
            }

            return offenders;
        }

        // Runtime 폴더를 기준으로 한 상대 경로(Gameplay/…, UI/…)의 소스를 읽는다.
        private static string ReadSource(string relativePath)
        {
            string path = Path.Combine(Path.Combine(Application.dataPath, ScriptsFolder, RuntimeFolderName), relativePath);
            Assert.IsTrue(File.Exists(path), "파일이 없다: " + path);
            return File.ReadAllText(path);
        }
    }
}
