using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using CatGames.CatPool.Editor;
using CatGames.CatPool.UI;
using CatGames.UI.Editor;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>앱에 실리는 제3자의 것의 라이선스 전문이 크레딧에서 끝까지 읽힌다. 글꼴이나 패키지가 늘면 여기서 걸린다.</summary>
    public sealed class LicenseTests
    {
        // 에디터와 테스트에서만 쓴다: 플레이어의 어셈블리에 없다
        private static readonly string[] EditorOnly =
        {
            "com.unity.2d.psdimporter",
            "com.unity.ext.nunit",
            "com.unity.nuget.mono-cecil",
            "com.unity.pipeline",
            "com.unity.test-framework.performance",
        };

        private static readonly string[] OpenFontParts = { "Copyright", "PREAMBLE", "PERMISSION & CONDITIONS", "TERMINATION", "OTHER DEALINGS IN THE FONT SOFTWARE." };

        [Test]
        public void Split_EveryFile_KeepsEveryWordInOrder([ValueSource(typeof(PoolPaths), nameof(PoolPaths.Licenses))] string path)
        {
            string file = TextOf(path);
            CollectionAssert.AreEqual(WordsOf(file), WordsOf(string.Join("\n\n", LicenseText.Split(file))), path);
        }

        [Test]
        public void Split_EveryPage_FitsInOneMesh()
        {
            // 꼭짓점 65,535 개까지다. 글자 하나에 넷이고 여유를 둔다.
            const int MostLetters = 12000;
            foreach (string path in PoolPaths.Licenses)
            {
                foreach (string page in LicenseText.Split(TextOf(path))) Assert.That(page.Length, Is.InRange(1, MostLetters), path);
            }
        }

        [Test]
        public void Fonts_InTheApp_EachBringTheirWholeLicense()
        {
            string[] fonts = AssetDatabase.FindAssets("t:Font", new[] { "Assets", "Packages/com.catgames.ui" }).Select(AssetDatabase.GUIDToAssetPath).Where(path => path.EndsWith("tf")).ToArray();
            string[] licenses = PoolPaths.Licenses.Where(path => path.EndsWith("OFL.txt")).ToArray();
            Assert.IsNotEmpty(fonts);
            Assert.AreEqual(fonts.Length, licenses.Length, "글꼴 " + string.Join(", ", fonts));
            foreach (string font in fonts)
            {
                string folder = Path.GetDirectoryName(font);
                Assert.IsTrue(licenses.Any(path => Path.GetDirectoryName(path) == folder), font + " 곁에 라이선스가 없다");
            }

            foreach (string path in licenses)
            {
                string text = TextOf(path);
                foreach (string part in OpenFontParts) StringAssert.Contains(part, text, path);
            }
        }

        [Test]
        public void Packages_WithNotices_AreInTheAppOrEditorOnly()
        {
            var missing = new List<string>();
            foreach (UnityEditor.PackageManager.PackageInfo package in UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages())
            {
                bool hasNotice = Directory.GetFiles(package.resolvedPath).Any(file => Path.GetFileName(file).StartsWith("third party notices", StringComparison.OrdinalIgnoreCase) && !file.EndsWith(".meta"));
                bool isShown = PoolPaths.Licenses.Any(path => path.StartsWith("Packages/" + package.name + "/"));
                if (hasNotice && !isShown && !EditorOnly.Contains(package.name)) missing.Add(package.name);
            }

            CollectionAssert.IsEmpty(missing, "제3자 고지가 있는데 크레딧에 없다. 플레이어에 실리면 PoolPaths.Licenses 에, 아니면 이 테스트의 EditorOnly 에 적는다");
        }

        // 한글 글꼴로 보인다 (PoolSettingsBuilder). 빠진 글자는 네모로 보인다.
        [Test]
        public void Letters_OfEveryFile_AreInTheFontOrTheFallback()
        {
            string all = string.Concat(PoolPaths.Licenses.Select(TextOf)).Replace("\n", string.Empty).Replace("\r", string.Empty).Replace("\t", string.Empty);
            var fallback = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset");
            char[] missing = JuaFontBuilder.FindMissingGlyphs(new string(all.Distinct().ToArray())).Where(letter => fallback == null || !fallback.sourceFontFile.HasCharacter(letter)).ToArray();
            CollectionAssert.IsEmpty(missing, string.Join(" ", missing.Select(letter => ((int)letter).ToString("X4"))));
        }

        private static string TextOf(string path)
        {
            var file = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            Assert.IsNotNull(file, path);
            return file.text;
        }

        // 금으로 그은 줄과 굵은 글씨 표시는 낱말이 아니다
        private static List<string> WordsOf(string text)
        {
            return text.Replace("**", string.Empty).Split((char[])null, StringSplitOptions.RemoveEmptyEntries).Where(word => word.Trim('-').Length > 0).ToList();
        }
    }
}
