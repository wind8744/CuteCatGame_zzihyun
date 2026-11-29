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

        private const string LockInputStatement = "_player.enabled = false";
        private const string KitchenFlowWord = "Flow.Kitchen";
        private const string BoardFlowWord = "Flow.Board";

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
            string[] relativePaths = { CookingControllerPath, StovePath, KitchenPanelPath };
            string[] forbiddenWords = { "void Update", "void LateUpdate", "void FixedUpdate" };

            List<string> offenders = FindOffenders(relativePaths, forbiddenWords);

            Assert.IsEmpty(offenders, "요리의 스크립트에 프레임마다 도는 메시지가 있다 (주석 포함): " + string.Join(", ", offenders));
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
