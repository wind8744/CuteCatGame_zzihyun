using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace CatGames.Core.Editor.Tests
{
    /// <summary>공통 패키지의 런타임 소스가 저장·언어 규칙을 지키는지 글자로 본다. 게임의 소스는 게임의 규칙 테스트가 본다.</summary>
    public sealed class PackageSourceRulesTests
    {
        private const string LanguageSourceFileName = "DeviceLanguageSource.cs";

        private static readonly string[] s_packages = { "com.catgames.core", "com.catgames.cats", "com.catgames.ui", "com.catgames.services" };

        [Test]
        public void Runtime_DoesNotUsePlayerPrefs()
        {
            AssertNoMatch(new Regex(@"\bPlayerPrefs\."), null, "설정은 core/Save 를 지난다");
        }

        [Test]
        public void Runtime_ReadsSystemLanguageInOnePlace()
        {
            AssertNoMatch(new Regex(@"=>?\s*Application\.systemLanguage"), LanguageSourceFileName, "기기 언어는 " + LanguageSourceFileName + " 에서만 읽는다");
        }

        [Test]
        public void Runtime_DoesNotAssignSelectedLocale()
        {
            AssertNoMatch(new Regex(@"\bSelectedLocale\s*=(?![=>])"), null, "언어를 바꾸는 것은 게임의 설정 창이다");
        }

        private static void AssertNoMatch(Regex pattern, string allowedFileName, string rule)
        {
            var offenders = new List<string>();
            int count = 0;
            foreach (string package in s_packages)
            {
                string folder = Path.GetFullPath("Packages/" + package + "/Runtime");
                if (!Directory.Exists(folder))
                {
                    continue;
                }

                foreach (string file in Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories))
                {
                    count++;
                    if (Path.GetFileName(file) != allowedFileName && pattern.IsMatch(File.ReadAllText(file)))
                    {
                        offenders.Add(file);
                    }
                }
            }

            Assert.Greater(count, 0, "전제: 훑을 소스가 있다");
            Assert.IsEmpty(offenders, rule + ": " + string.Join(", ", offenders));
        }
    }
}
