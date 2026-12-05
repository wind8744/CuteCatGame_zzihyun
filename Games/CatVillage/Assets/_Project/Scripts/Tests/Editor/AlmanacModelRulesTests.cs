using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 도감의 순수 모델과 저장 DTO, 이벤트가 지키는 경계를 소스 글자로 확인한다. 주석에 적은 것도 센다 (주석과 코드를 가르지 않아야 검사가 단순하다).
    /// 경로는 Application.dataPath 에서만 얻는다.
    /// </summary>
    public sealed class AlmanacModelRulesTests
    {
        private const string ScriptsFolder = "_Project/Scripts";
        private const string RuntimeFolderName = "Runtime";
        private const string CoreFolderName = "Core";
        private const string GameplayFolderName = "Gameplay";

        private const string LedgerFileName = "AlmanacLedger.cs";
        private const string CodecFileName = "AlmanacSaveCodec.cs";
        private const string SaveDataFileName = "AlmanacSaveData.cs";
        private const string GiftSaveDataFileName = "AlmanacGiftSaveData.cs";

        private const string StaticWord = "static";
        private const string PublicWord = "public";
        private const string WrapperIdFieldWord = " _id";
        private const string ReadonlyStructPrefix = "public readonly struct ";
        private const string SourceExtension = ".cs";

        [Test]
        public void Ledger_AndCodec_DoNotUseUnity()
        {
            // 기록의 규칙과 복원 검증을 전부 가진 순수 파일들. EditMode 테스트만으로 닫히려면 엔진을 몰라야 한다.
            string[] fileNames = { LedgerFileName, CodecFileName };
            string[] forbiddenWords = { "UnityEngine", "MonoBehaviour" };

            List<string> offenders = FindWordsIn(GameplayFolderName, fileNames, forbiddenWords);

            Assert.IsEmpty(offenders, "순수 모델과 코덱에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void Ledger_HasNoRemoveOrClear()
        {
            // 도감이 저장한 기록은 줄지 않는다 (팔아도, 먹어도, 주어도). 지우는 길을 만들지 않는다.
            string[] fileNames = { LedgerFileName };
            string[] forbiddenWords = { "Remove(", "Clear(" };

            List<string> offenders = FindWordsIn(GameplayFolderName, fileNames, forbiddenWords);

            Assert.IsEmpty(offenders, LedgerFileName + " 에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void SaveDtos_HaveNoWrapperIdOrPublicField()
        {
            // 필드 이름 _id 는 쓰지 않는다: 섹션의 수를 세는 기존 테스트가 그 글자를 센다.
            // 필드는 전부 [SerializeField] private 이다. public 으로 시작하는 줄은 생성자(괄호), 타입 선언(다음 줄의 중괄호 앞이라 class 가 있다), 프로퍼티(=>)뿐이다.
            string[] fileNames = { SaveDataFileName, GiftSaveDataFileName };
            var offenders = new List<string>();

            foreach (string fileName in fileNames)
            {
                string[] lines = ReadLines(GameplayFolderName, fileName);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (line.Contains(WrapperIdFieldWord))
                    {
                        offenders.Add(fileName + ":" + (i + 1) + " 의" + WrapperIdFieldWord);
                    }

                    if (!line.TrimStart().StartsWith(PublicWord, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    bool isAllowed = line.Contains("(") || line.Contains("{") || line.Contains("=>") || line.Contains("class");
                    if (!isAllowed)
                    {
                        offenders.Add(fileName + ":" + (i + 1) + " 의 public 필드");
                    }
                }
            }

            Assert.IsEmpty(offenders, "저장 DTO 에 쓰지 않는 선언이 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void AlmanacFiles_HaveNoStatics()
        {
            // 이 마일스톤의 새 런타임 파일. 정적인 것은 메서드, 클래스, 상수뿐이다 (플레이 사이에 남는 상태가 없다).
            string[] relativePaths =
            {
                "Core/BookshelfRequested.cs",
                "Core/AlmanacTabRequested.cs",
                "Core/AlmanacClaimRequested.cs",
                "Core/AlmanacRewardClaimed.cs",
                "Core/GiftGiven.cs",
                "Core/AlmanacItemDiscovered.cs",
                "Core/AlmanacClaimState.cs",
                "Data/AlmanacCategoryKind.cs",
                "Data/AlmanacCategory.cs",
                "Data/AlmanacResident.cs",
                "Data/AlmanacSettings.cs",
                "Gameplay/AlmanacLedger.cs",
                "Gameplay/AlmanacSaveData.cs",
                "Gameplay/AlmanacGiftSaveData.cs",
                "Gameplay/AlmanacSaveCodec.cs",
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
        public void Events_AreReadonlyStructs()
        {
            // 버스의 값은 바뀌지 않는 구조체다 (발행에 할당이 없고, 듣는 쪽이 고칠 수 없다).
            string[] eventNames =
            {
                "BookshelfRequested",
                "AlmanacTabRequested",
                "AlmanacClaimRequested",
                "AlmanacRewardClaimed",
                "GiftGiven",
                "AlmanacItemDiscovered",
            };

            foreach (string eventName in eventNames)
            {
                string fileName = eventName + SourceExtension;
                string source = ReadSource(CoreFolderName, fileName);

                Assert.IsTrue(
                    source.Contains(ReadonlyStructPrefix + eventName), fileName + " 에 없다: " + ReadonlyStructPrefix + eventName);
                Assert.IsFalse(source.Contains("class "), fileName + " 에 클래스가 있다");
            }
        }

        // Runtime 아래 그 폴더의 파일을 읽는다. 파일이 없으면 실패한다.
        private static string ReadSource(string folderName, string fileName)
        {
            string path = Path.Combine(Application.dataPath, ScriptsFolder, RuntimeFolderName, folderName, fileName);
            Assert.IsTrue(File.Exists(path), "파일이 없다: " + path);
            return File.ReadAllText(path);
        }

        private static string[] ReadLines(string folderName, string fileName)
        {
            string path = Path.Combine(Application.dataPath, ScriptsFolder, RuntimeFolderName, folderName, fileName);
            Assert.IsTrue(File.Exists(path), "파일이 없다: " + path);
            return File.ReadAllLines(path);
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
