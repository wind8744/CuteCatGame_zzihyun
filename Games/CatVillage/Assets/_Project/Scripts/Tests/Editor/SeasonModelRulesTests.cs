using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 계절과 날씨가 지키는 경계를 소스 글자로 확인한다: 달력은 엔진과 난수를 모르고, 계절을 듣는 컴포넌트는 프레임마다 돌지 않고,
    /// 새 날은 날짜가 넘어간 바로 뒤에 시작되고, 저장 DTO 에는 계절과 날씨가 없다.
    /// 주석에 적은 것도 센다 (주석과 코드를 가르지 않아야 검사가 단순하다). 경로는 Application.dataPath 에서만 얻는다.
    /// </summary>
    public sealed class SeasonModelRulesTests
    {
        private const string ScriptsFolder = "_Project/Scripts";
        private const string RuntimeFolderName = "Runtime";
        private const string CoreFolderName = "Core";
        private const string GameplayFolderName = "Gameplay";
        private const string UiFolderName = "UI";
        private const string DayCycleFileName = "DayCycle.cs";
        private const string SaveDtoPattern = "*SaveData.cs";

        private const string NextDayCall = "_clock.StartNextDay();";
        private const string DayStartedWord = "new DayStarted(";
        private const string PublishCall = "_bus.Publish(";
        private const string SaveCall = "_saves.Save()";

        // 날이 넘어가는 길은 둘이다 (잠과 강제 취침, 여러 날을 한꺼번에 넘기기).
        private const int NextDayPathCount = 2;
        private const int NotFound = -1;

        [Test]
        public void PureCalendarFiles_Source_DoesNotUseEngineOrRandom()
        {
            // 달력과 날씨의 식. 날짜만으로 답하려면 엔진 오브젝트, 에셋, 서비스, 시간, 난수, 런타임마다 다른 해시를 몰라야 한다.
            string[] fileNames =
            {
                "GameCalendar.cs",
                "Season.cs",
                "Weather.cs",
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
                "UnityEngine",
                "Random",
                "GetHashCode",
            };
            string folder = Path.Combine(Application.dataPath, ScriptsFolder, RuntimeFolderName, CoreFolderName);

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

            Assert.IsEmpty(offenders, "달력의 순수 파일에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void SeasonScripts_Source_HaveNoPerFrameMessages()
        {
            // 계절과 날씨를 듣는 컴포넌트들. 날짜나 지역이 바뀔 때만 일한다 (프레임마다 도는 것은 무늬를 미는 WeatherHud 하나다).
            string[] relativePaths =
            {
                Path.Combine(GameplayFolderName, "SeasonScenery.cs"),
                Path.Combine(GameplayFolderName, "FarmController.cs"),
                Path.Combine(GameplayFolderName, "EconomyController.cs"),
                Path.Combine(UiFolderName, "ShopPanel.cs"),
                Path.Combine(UiFolderName, "ClockHud.cs"),
                Path.Combine(GameplayFolderName, "DayNightLight.cs"),
            };
            string[] perFrameMessages =
            {
                "void Update",
                "void LateUpdate",
                "void FixedUpdate",
            };
            string folder = Path.Combine(Application.dataPath, ScriptsFolder, RuntimeFolderName);

            var offenders = new List<string>();
            foreach (string relativePath in relativePaths)
            {
                string source = ReadSource(Path.Combine(folder, relativePath));
                foreach (string message in perFrameMessages)
                {
                    if (source.Contains(message))
                    {
                        offenders.Add(relativePath + " 의 " + message);
                    }
                }
            }

            Assert.IsEmpty(offenders, "프레임마다 도는 메시지가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void DayCycle_Source_StartsEveryNewDayRightAfterNextDay()
        {
            string source = ReadSource(Path.Combine(
                Application.dataPath, ScriptsFolder, RuntimeFolderName, GameplayFolderName, DayCycleFileName));

            List<int> nextDays = FindAll(source, NextDayCall);
            Assert.AreEqual(NextDayPathCount, nextDays.Count, "날짜를 넘기는 곳의 수: " + NextDayCall);
            Assert.AreEqual(NextDayPathCount, FindAll(source, DayStartedWord).Count, "새 날을 알리는 곳의 수: " + DayStartedWord);

            foreach (int nextDay in nextDays)
            {
                // 날짜가 넘어간 뒤 버스에 처음 나가는 것이 새 날이다. 그 사이에 다른 이벤트가 끼지 않는다.
                int publish = source.IndexOf(PublishCall, nextDay, StringComparison.Ordinal);
                Assert.AreNotEqual(NotFound, publish, "날짜를 넘긴 뒤에 버스에 내는 것이 없다");
                Assert.IsTrue(
                    LineAt(source, publish).Contains(DayStartedWord),
                    "날짜를 넘긴 뒤 처음 내는 이벤트가 새 날이 아니다: " + LineAt(source, publish).Trim());

                // 저장은 새 날의 일(밭 정리, 비)이 끝난 뒤다.
                int save = source.IndexOf(SaveCall, nextDay, StringComparison.Ordinal);
                Assert.AreNotEqual(NotFound, save, "날짜를 넘긴 뒤에 저장하지 않는다");
                Assert.Greater(save, publish, "새 날을 알리기 전에 저장한다");
            }
        }

        [Test]
        public void SaveDtos_Source_HoldNoSeasonOrWeather()
        {
            string[] forbiddenWords =
            {
                "Season",
                "Weather",
            };
            string folder = Path.Combine(Application.dataPath, ScriptsFolder, RuntimeFolderName, GameplayFolderName);
            Assert.IsTrue(Directory.Exists(folder), "폴더가 없다: " + folder);
            string[] files = Directory.GetFiles(folder, SaveDtoPattern, SearchOption.TopDirectoryOnly);
            Assert.IsNotEmpty(files, "저장 DTO 를 하나도 찾지 못했다: " + folder);

            // 계절과 날씨는 날짜에서 계산한다. 저장에 실리면 날짜와 어긋난 값이 생길 수 있다.
            var offenders = new List<string>();
            foreach (string file in files)
            {
                string source = File.ReadAllText(file);
                foreach (string word in forbiddenWords)
                {
                    if (source.Contains(word))
                    {
                        offenders.Add(Path.GetFileName(file) + " 의 " + word);
                    }
                }
            }

            Assert.IsEmpty(offenders, "저장 DTO 에 계절이나 날씨가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        private static string ReadSource(string path)
        {
            Assert.IsTrue(File.Exists(path), "파일이 없다: " + path);
            return File.ReadAllText(path);
        }

        private static List<int> FindAll(string source, string word)
        {
            var found = new List<int>();
            int index = source.IndexOf(word, StringComparison.Ordinal);
            while (index != NotFound)
            {
                found.Add(index);
                index = source.IndexOf(word, index + word.Length, StringComparison.Ordinal);
            }

            return found;
        }

        // index 가 든 줄 전체.
        private static string LineAt(string source, int index)
        {
            int start = source.LastIndexOf('\n', index) + 1;
            int end = source.IndexOf('\n', index);
            return end == NotFound ? source.Substring(start) : source.Substring(start, end - start);
        }
    }
}
