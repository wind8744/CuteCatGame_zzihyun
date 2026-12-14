using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 의뢰와 목장이 지키는 경계를 소스 글자로 확인한다: 순수 모델과 코덱은 엔진과 에셋과 난수를 모르고,
    /// 저장 DTO 에는 정수와 글자와 목록만 있다. 게시판 창은 DayCycle 의 흐름이고 잠그는 곳은 여전히 하나다.
    /// 의뢰와 목장의 스크립트에는 프레임마다 도는 메시지가 없고, 동작의 주인(PlayerController)은 의뢰도 목장도 모른다.
    /// 주석에 적은 것도 센다 (주석과 코드를 가르지 않아야 검사가 단순하다). 경로는 Application.dataPath 에서만 얻는다.
    /// </summary>
    public sealed class RanchModelRulesTests
    {
        private const string ScriptsFolder = "_Project/Scripts";
        private const string RuntimeFolderName = "Runtime";
        private const string GameplayFolderName = "Gameplay";
        private const string DayCycleFileName = "DayCycle.cs";
        private const string PlayerControllerFileName = "PlayerController.cs";

        private const string LockInputStatement = "_player.enabled = false";
        private const string BoardFlowWord = "Flow.Board";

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

        [Test]
        public void DayCycle_Source_LocksInOnePlaceAndKnowsTheBoardFlow()
        {
            string folder = Path.Combine(Application.dataPath, ScriptsFolder, RuntimeFolderName, GameplayFolderName);
            string source = ReadSource(Path.Combine(folder, DayCycleFileName));

            // 흐름이 하나 늘어도 입력을 잠그는 곳은 TryBeginFlow 하나다.
            Assert.AreEqual(1, CountOf(source, LockInputStatement), "입력을 잠그는 곳의 수: " + LockInputStatement);
            StringAssert.Contains(BoardFlowWord, source, "게시판 창이 흐름이 아니다");

            // 하루의 주인은 목장과 동물을 모른다 (의뢰의 주인에게 창을 띄워 달라고만 한다).
            string[] forbiddenWords = { "Ranch", "Animal" };
            foreach (string word in forbiddenWords)
            {
                Assert.IsFalse(source.Contains(word), DayCycleFileName + " 에 쓰지 않는 글자가 있다 (주석 포함): " + word);
            }
        }

        [Test]
        public void QuestAndRanchScripts_Sources_HaveNoPerFrameMessages()
        {
            // 의뢰와 목장의 것은 이벤트와 탭에만 움직인다. 프레임마다 도는 메시지를 두지 않는다.
            string[] fileNames =
            {
                "QuestController.cs",
                "RanchController.cs",
                "Animal.cs",
                "AnimalProduct.cs",
                "QuestBoard.cs",
            };
            string[] forbiddenWords =
            {
                "void Update",
                "void LateUpdate",
                "void FixedUpdate",
            };

            List<string> offenders = FindOffenders(fileNames, forbiddenWords);

            Assert.IsEmpty(offenders, "의뢰와 목장의 스크립트에 프레임마다 도는 메시지가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void PlayerController_Source_DoesNotKnowQuestsOrRanch()
        {
            // 게시판, 동물, 산출물은 전부 Interactable 의 길로 간다. 탭의 주인은 그것들이 무엇인지 모른다.
            string[] fileNames = { PlayerControllerFileName };
            string[] forbiddenWords = { "Quest", "Ranch", "Animal" };

            List<string> offenders = FindOffenders(fileNames, forbiddenWords);

            Assert.IsEmpty(offenders, PlayerControllerFileName + " 에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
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
