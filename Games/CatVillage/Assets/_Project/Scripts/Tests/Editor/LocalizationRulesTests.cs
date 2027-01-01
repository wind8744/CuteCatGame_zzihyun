using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using CatGames.Core.Settings;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>현지화의 구조 규칙을 소스 글자로 지킨다. 경로는 Application.dataPath 에서만 얻는다.</summary>
    public sealed class LocalizationRulesTests
    {
        private const string RuntimeFolder = "_Project/Scripts/Runtime";
        private const string PlayerPrefsWord = "PlayerPrefs";
        private const string SystemLanguageCall = "Application.systemLanguage";
        private const string SystemLanguageSourcePath = "Packages/com.catgames.core/Runtime/Settings/DeviceLanguageSource.cs";
        private const string SettingsPanelFileName = "SettingsPanel.cs";
        private const string TextKeysFileName = "TextKeys.cs";
        private const string GameServicesFileName = "GameServices.cs";
        private const string PersistentPathWord = "persistentDataPath";
        private const string RealDataRootCall =
            "EnsureRegistered(Services.IsRegistered<SaveSystem>() ? null : Application.persistentDataPath);";
        private const string UiFolder = "UI";
        private const string NoticeHudFileName = "NoticeHud.cs";
        private const string GameplayFolder = "Gameplay";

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
        public void Runtime_InSource_ReadsSystemLanguageOnlyThroughThePackage()
        {
            // 기기 언어는 공통 패키지의 DeviceLanguageSource 한 곳에서만 읽는다 (ISystemLanguageSource 로 갈아 끼운다). 게임의 소스는 읽지 않는다.
            var offenders = new List<string>();
            foreach (string file in RuntimeFiles())
            {
                if (File.ReadAllText(file).Contains(SystemLanguageCall))
                {
                    offenders.Add(file);
                }
            }

            Assert.IsTrue(File.ReadAllText(Path.GetFullPath(SystemLanguageSourcePath)).Contains(SystemLanguageCall), SystemLanguageSourcePath + " 가 기기 언어를 읽지 않는다");
            Assert.IsEmpty(offenders, "기기 언어는 " + SystemLanguageSourcePath + " 한 곳에서만 읽는다: " + string.Join(", ", offenders));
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

        [Test]
        public void UiRuntime_InSource_HasNoScreenTextLiterals()
        {
            // 화면에 보이는 글자는 표에서 온다. const string 의 값에 빈칸, 세 글자 이상의 영문 낱말, 한글이 없다.
            var constant = new Regex(@"const\s+string\s+(\w+)\s*=\s*""((?:[^""\\]|\\.)*)""");
            var latinWord = new Regex("[A-Za-z]{3,}");
            var hangul = new Regex("[\uAC00-\uD7A3\u1100-\u11FF\u3130-\u318F]");
            string[] exemptNames = UiLiteralExemptNames();

            var offenders = new List<string>();
            foreach (string file in UiFiles())
            {
                foreach (Match match in constant.Matches(File.ReadAllText(file)))
                {
                    string name = match.Groups[1].Value;
                    string value = match.Groups[2].Value;
                    bool isText = value.Contains(" ") || latinWord.IsMatch(value) || hangul.IsMatch(value);
                    if (isText && System.Array.IndexOf(exemptNames, name) < 0)
                    {
                        offenders.Add(Path.GetFileName(file) + ": " + name + " = \"" + value + "\"");
                    }
                }
            }

            Assert.IsEmpty(offenders, "UI 에 화면 글자가 상수로 남아 있다: " + string.Join(", ", offenders));
        }

        [Test]
        public void NoticeHud_InSource_DoesNotCompareLabelText()
        {
            // 어느 안내가 떠 있는지는 표의 키로 가른다. 화면의 글자는 언어마다 다르다.
            string path = Path.Combine(Application.dataPath, RuntimeFolder, UiFolder, NoticeHudFileName);
            Assert.IsTrue(File.Exists(path), "파일이 없다: " + path);

            var comparison = new Regex(@"\.text\s*[=!]=");
            Assert.IsFalse(comparison.IsMatch(File.ReadAllText(path)), NoticeHudFileName + " 가 라벨의 글자를 견준다");
        }

        [Test]
        public void Formatters_InSource_DoNotReadGlobalState()
        {
            // 포맷 도우미는 받은 표만 읽는 순수 함수다 (서비스도 언어 설정도 읽지 않는다).
            string[] fileNames = { "ClockTextFormatter.cs", "DaySummaryFormatter.cs", "DialogueFormatter.cs" };
            string[] forbiddenWords = { "Services.", "LocalizationSettings", "CurrentTable" };

            var offenders = new List<string>();
            foreach (string fileName in fileNames)
            {
                string path = Path.Combine(Application.dataPath, RuntimeFolder, UiFolder, fileName);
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

            Assert.IsEmpty(offenders, "포맷 도우미가 전역 상태를 읽는다: " + string.Join(", ", offenders));
        }

        [Test]
        public void GameplayRuntime_InSource_HasNoScreenTextLiterals()
        {
            // 컨트롤러가 패널에 넘기는 글자도 표에서 온다. const string 의 값에 빈칸, 세 글자 이상의 영문 낱말, 한글이 없다.
            var constant = new Regex(@"const\s+string\s+(\w+)\s*=\s*""((?:[^""\\]|\\.)*)""");
            var latinWord = new Regex("[A-Za-z]{3,}");
            var hangul = new Regex("[\uAC00-\uD7A3\u1100-\u11FF\u3130-\u318F]");
            string[] exemptNames = GameplayLiteralExemptNames();

            // 상수가 아니어도 패널·정산에 넘기는 호출의 첫 인자 자리에 글자 리터럴을 두지 않는다.
            var directLiteral = new Regex(@"\.(AddCount|SetCount|AddLine|SetTitle|SetHint|SetTab|SetColumn|SetResult|SetPrize)\(\s*(\w+,\s*)?""");

            var offenders = new List<string>();
            foreach (string file in GameplayFiles())
            {
                string source = File.ReadAllText(file);
                foreach (Match match in constant.Matches(source))
                {
                    string name = match.Groups[1].Value;
                    string value = match.Groups[2].Value;
                    bool isText = value.Contains(" ") || latinWord.IsMatch(value) || hangul.IsMatch(value);
                    if (isText && System.Array.IndexOf(exemptNames, name) < 0)
                    {
                        offenders.Add(Path.GetFileName(file) + ": " + name + " = \"" + value + "\"");
                    }
                }

                foreach (Match match in directLiteral.Matches(source))
                {
                    offenders.Add(Path.GetFileName(file) + ": " + match.Value);
                }
            }

            Assert.IsEmpty(offenders, "Gameplay 에 화면 글자가 리터럴로 남아 있다: " + string.Join(", ", offenders));
        }

        [Test]
        public void Runtime_InSource_DoesNotShowAssetTitlesOrLines()
        {
            // 에셋의 영어 견본(_title, _lines, _giftLines)은 런타임이 읽지 않는다. 제목·탭·대사는 표의 키로 꺼낸다.
            var assetTitle = new Regex(@"\.(SetTitle|SetTab)\([^;]*\.Title\)");
            string[] forbiddenCalls = { "GetLine(", "GetGiftLine(" };

            var offenders = new List<string>();
            foreach (string file in GameplayFiles().Concat(UiFiles()))
            {
                string source = File.ReadAllText(file);
                if (assetTitle.IsMatch(source))
                {
                    offenders.Add(Path.GetFileName(file) + ": .Title 를 패널에 넘긴다");
                }

                foreach (string call in forbiddenCalls)
                {
                    if (source.Contains(call))
                    {
                        offenders.Add(Path.GetFileName(file) + ": " + call);
                    }
                }
            }

            Assert.IsEmpty(offenders, "에셋의 영어 견본을 화면에 보인다: " + string.Join(", ", offenders));
        }

        [Test]
        public void Runtime_InSource_ShowsNamesThroughTable()
        {
            // 아이템·애완동물·주민의 이름은 표에서 꺼낸다. 영어 이름을 id 에서 만드는 FormatName 은 빌더와 테스트의 것이다.
            const string formatNameCall = "FormatName(";
            string noticeHudPath = Path.Combine(Application.dataPath, RuntimeFolder, UiFolder, NoticeHudFileName);
            Assert.IsTrue(File.Exists(noticeHudPath), "파일이 없다: " + noticeHudPath);

            var offenders = new List<string>();
            foreach (string file in GameplayFiles().Concat(new[] { noticeHudPath }))
            {
                if (File.ReadAllText(file).Contains(formatNameCall))
                {
                    offenders.Add(Path.GetFileName(file));
                }
            }

            Assert.IsEmpty(offenders, "이름을 id 에서 만들어 보인다: " + string.Join(", ", offenders));
        }

        // 표의 키를 가리키는 글자(접두 포함)는 TextKeys 에만 둔다. 호출마다 새 배열.
        private static string[] FamilyPrefixes()
        {
            return new[] { "name.item.", "name.pet.", "name.cat.", "almanac.tab.", "work.job.", "dialogue." };
        }

        // 화면 글자가 아닌 상수의 이름. 호출마다 새 배열.
        private static string[] UiLiteralExemptNames()
        {
            // ProgressSeparator: 퀘스트 판의 "낸 수 / 필요 수" 사이의 구분자다 (글자가 없는 수의 서식).
            // Night…Property·Moon…Property: 밤의 셰이더 (SH_NightBackdrop) 의 값 이름이다 (M10h S8c). 머티리얼에 값을 넣을 때만 쓰고 화면에 닿지 않는다.
            return new[]
            {
                "ProgressSeparator", "NightColorProperty", "MoonColorProperty", "MoonProperty", "MoonRadiiProperty", "MoonLightProperty",
            };
        }

        // 화면 글자가 아닌 상수의 이름: 세이브 섹션의 id 와 확인의 열쇠 (보이지 않는 식별자). 호출마다 새 배열.
        private static string[] GameplayLiteralExemptNames()
        {
            // RetiredHoeId·RetiredWateringCanId: 없앤 아이템의 저장 속 id 다 (M11 S7). 옛 저장을 읽을 때만 견주고 화면에 닿지 않는다.
            // FirstVersionTrophy…Id: 도감의 버전 1 의 저장이 적힌 때에 아이템의 칸이 있던 분류의 기념 가구의 id 다 (M11b S18).
            // 옛 저장을 읽을 때만 견주고 화면에 닿지 않는다.
            return new[]
            {
                "SaveSectionId", "ExpandConfirmKey", "RetiredHoeId", "RetiredWateringCanId", "FirstVersionTrophyCropsId",
                "FirstVersionTrophyFishId", "FirstVersionTrophyForageId", "FirstVersionTrophyRanchId", "FirstVersionTrophyDishesId",
                "FirstVersionTrophyFurnitureId",
            };
        }

        private static string[] GameplayFiles()
        {
            string folder = Path.Combine(Application.dataPath, RuntimeFolder, GameplayFolder);
            Assert.IsTrue(Directory.Exists(folder), "폴더가 없다: " + folder);
            return Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories);
        }

        private static string[] UiFiles()
        {
            string folder = Path.Combine(Application.dataPath, RuntimeFolder, UiFolder);
            Assert.IsTrue(Directory.Exists(folder), "폴더가 없다: " + folder);
            return Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories);
        }

        private static string[] RuntimeFiles()
        {
            string folder = Path.Combine(Application.dataPath, RuntimeFolder);
            Assert.IsTrue(Directory.Exists(folder), "폴더가 없다: " + folder);
            return Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories);
        }
    }
}
