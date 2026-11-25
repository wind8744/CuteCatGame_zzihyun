using System.Collections.Generic;
using System.IO;
using UnityEngine;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 경제의 순수 모델과 실제 시각이 지키는 경계를 소스 글자로 확인한다. 주석에 적은 것도 센다 (주석과 코드를 가르지 않아야 검사가 단순하다).
    /// 경로는 Application.dataPath 에서만 얻는다.
    /// </summary>
    public sealed class EconomyModelRulesTests
    {
        private const string ScriptsFolder = "_Project/Scripts";
        private const string RuntimeFolderName = "Runtime";
        private const string GameplayFolderName = "Gameplay";
        private const string CoreFolderName = "Core";
        private const string WallClockFileName = "WallClock.cs";

        // 실제 시각을 읽는 타입의 이름. 이 글자는 뒤에 붙는 것이 있는 타입 이름(시간대까지 담는 것)에도 들어 있다.
        private const string RealTimeWord = "DateTime";

        [Test]
        public void PureEconomyFiles_Source_DoesNotUseUnityObjects()
        {
            // 규칙과 복원 검증을 전부 가진 순수 파일들. EditMode 테스트만으로 닫히려면 엔진 오브젝트, 에셋, 서비스, 시간을 몰라야 한다.
            string[] fileNames =
            {
                "Wallet.cs",
                "Shipment.cs",
                "AwayTracker.cs",
                "EconomySaveCodec.cs",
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

            Assert.IsEmpty(offenders, "순수 모델과 코덱에 쓰지 않는 글자가 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        [Test]
        public void RealTime_Source_IsReadOnlyInWallClock()
        {
            string folder = Path.Combine(Application.dataPath, ScriptsFolder, RuntimeFolderName);
            Assert.IsTrue(Directory.Exists(folder), "폴더가 없다: " + folder);
            string[] files = Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories);
            Assert.IsNotEmpty(files, "런타임 소스를 하나도 찾지 못했다: " + folder);

            // 실제 시각을 읽는 곳은 서비스 하나다. 그래야 테스트가 시각을 주는 함수 하나만 바꿔 끼워도 모든 경로가 따라온다.
            string wallClockPath = Path.GetFullPath(Path.Combine(folder, CoreFolderName, WallClockFileName));
            bool wallClockUsesIt = false;
            var offenders = new List<string>();
            foreach (string file in files)
            {
                if (!File.ReadAllText(file).Contains(RealTimeWord))
                {
                    continue;
                }

                if (Path.GetFullPath(file) == wallClockPath)
                {
                    wallClockUsesIt = true;
                }
                else
                {
                    offenders.Add(Path.GetFileName(file));
                }
            }

            Assert.IsEmpty(
                offenders,
                RealTimeWord + " 이라는 글자는 " + WallClockFileName + " 에만 쓴다 (주석 포함). 실제 시각은 WallClock 서비스로 읽는다: "
                + string.Join(", ", offenders));
            Assert.IsTrue(wallClockUsesIt, WallClockFileName + " 이 없거나 기기의 시계를 읽지 않는다: " + wallClockPath);
        }
    }
}
