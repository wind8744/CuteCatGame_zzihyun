using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>현지화의 구조 규칙을 소스 글자로 지킨다. 경로는 Application.dataPath 에서만 얻는다.</summary>
    public sealed class LocalizationRulesTests
    {
        private const string RuntimeFolder = "_Project/Scripts/Runtime";
        private const string PlayerPrefsWord = "PlayerPrefs";
        private const string SystemLanguageCall = "Application.systemLanguage";
        private const string SystemLanguageFileName = "DeviceLanguageSource.cs";
        private const string SettingsPanelFileName = "SettingsPanel.cs";
        private const string TextKeysFileName = "TextKeys.cs";
        private const string GameServicesFileName = "GameServices.cs";
        private const string PersistentPathWord = "persistentDataPath";
        private const string RealDataRootCall =
            "EnsureRegistered(Services.IsRegistered<SaveSystem>() ? null : Application.persistentDataPath);";

        [Test]
        public void Runtime_InSource_DoesNotUsePlayerPrefs()
        {
            var offenders = new List<string>();
            foreach (string file in RuntimeFiles())
            {
                if (File.ReadAllText(file).Contains(PlayerPrefsWord))
                {
                    offenders.Add(file);
                }
            }

            Assert.IsEmpty(offenders, "설정은 core/Save 를 지난다. PlayerPrefs 를 쓰지 않는다: " + string.Join(", ", offenders));
        }

        [Test]
        public void Runtime_InSource_ReadsSystemLanguageInOneFile()
        {
            var offenders = new List<string>();
            bool isFound = false;
            foreach (string file in RuntimeFiles())
            {
                if (!File.ReadAllText(file).Contains(SystemLanguageCall))
                {
                    continue;
                }

                if (Path.GetFileName(file) == SystemLanguageFileName)
                {
                    isFound = true;
                }
                else
                {
                    offenders.Add(file);
                }
            }

            Assert.IsTrue(isFound, SystemLanguageFileName + " 가 기기 언어를 읽지 않는다");
            Assert.IsEmpty(offenders, "기기 언어는 " + SystemLanguageFileName + " 한 곳에서만 읽는다: " + string.Join(", ", offenders));
        }

        [Test]
        public void Runtime_InSource_AssignsSelectedLocaleOnlyInSettingsPanel()
        {
            // 언어 상태는 패키지의 SelectedLocale 하나다. 대입은 설정 창(S5)만 한다. 그 전에는 0곳이다.
            var assignment = new Regex(@"\bSelectedLocale\s*=(?![=>])");
            var offenders = new List<string>();
            foreach (string file in RuntimeFiles())
            {
                if (Path.GetFileName(file) != SettingsPanelFileName && assignment.IsMatch(File.ReadAllText(file)))
                {
                    offenders.Add(file);
                }
            }

            Assert.IsEmpty(offenders, "SelectedLocale 에 대입하는 곳은 " + SettingsPanelFileName + " 뿐이다: " + string.Join(", ", offenders));
        }

        [Test]
        public void KeyLiterals_InRuntimeSource_AreOnlyInTextKeys()
        {
            var literals = new List<string>();
            foreach (string key in TestStrings.Texts(TestStrings.EnglishCode).Keys)
            {
                literals.Add("\"" + key + "\"");
            }

            foreach (string prefix in FamilyPrefixes())
            {
                literals.Add("\"" + prefix + "\"");
            }

            var offenders = new List<string>();
            foreach (string file in RuntimeFiles())
            {
                if (Path.GetFileName(file) == TextKeysFileName)
                {
                    continue;
                }

                string text = File.ReadAllText(file);
                foreach (string literal in literals)
                {
                    if (text.Contains(literal))
                    {
                        offenders.Add(Path.GetFileName(file) + ": " + literal);
                    }
                }
            }

            Assert.IsEmpty(offenders, "표의 키 글자는 TextKeys 에만 쓴다: " + string.Join(", ", offenders));
        }

        [Test]
        public void GameServices_InSource_KeepsThePersistentPathLine()
        {
            string path = Path.Combine(Application.dataPath, RuntimeFolder, "Core", GameServicesFileName);
            Assert.IsTrue(File.Exists(path), "파일이 없다: " + path);

            // 주석을 뺀 코드 줄 가운데 persistentDataPath 가 있는 줄은 실제 저장 경로를 넘기는 그 한 줄뿐이다.
            var codeLines = new List<string>();
            foreach (string line in File.ReadAllLines(path))
            {
                string trimmed = line.TrimStart();
                if (!trimmed.StartsWith("//") && trimmed.Contains(PersistentPathWord))
                {
                    codeLines.Add(trimmed);
                }
            }

            Assert.AreEqual(1, codeLines.Count, "persistentDataPath 를 쓰는 코드 줄이 하나가 아니다");
            StringAssert.Contains(RealDataRootCall, codeLines[0]);
        }

        // 표의 키를 가리키는 글자(접두 포함)는 TextKeys 에만 둔다. 호출마다 새 배열.
        private static string[] FamilyPrefixes()
        {
            return new[] { "name.item.", "name.pet.", "name.cat.", "almanac.tab.", "work.job.", "dialogue." };
        }

        private static string[] RuntimeFiles()
        {
            string folder = Path.Combine(Application.dataPath, RuntimeFolder);
            Assert.IsTrue(Directory.Exists(folder), "폴더가 없다: " + folder);
            return Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories);
        }
    }
}
