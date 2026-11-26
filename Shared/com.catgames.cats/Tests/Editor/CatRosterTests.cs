using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using NUnit.Framework;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace CatGames.Cats.Editor.Tests
{
    /// <summary>
    /// CatRosterBuilder 가 만든 실제 에셋이 로스터 문서(Docs/cat-roster.md)와 맞는지 확인한다.
    /// 에셋이 없으면 메뉴 CatGames/Cats/Rebuild Roster Definitions 를 먼저 실행한다.
    /// </summary>
    public sealed class CatRosterTests
    {
        private const string AssetNamePrefix = "SO_Cat_";
        private const string DefinitionFilter = "t:CatDefinition";
        private const int RosterCatCount = 3;

        // 패키지 폴더(Shared/com.catgames.cats)에서 본 로스터 문서의 자리. 모노레포의 폴더 구조에 기댄다.
        private const string RosterDocumentRelativePath = "../../Docs/cat-roster.md";
        private const string RuntimeFolderName = "Runtime";
        private const string EditorFolderName = "Editor";

        // 패키지 소스에 나오면 안 되는 게임 이름.
        private const string GameName = "CatVillage";

        private const float WhiteMinComponent = 0.9f;
        private const float BlackMaxComponent = 0.3f;
        private const int CalicoPatchCount = 2;

        [TestCase("Mochi")]
        [TestCase("Nabi")]
        [TestCase("Kkami")]
        public void Roster_Cat_HasAssetNamedAfterId(string id)
        {
            CatDefinition cat = LoadCat(id);

            Assert.AreEqual(AssetNamePrefix + id, cat.name);
            Assert.AreEqual(id, cat.Id);
        }

        [TestCase("Mochi")]
        [TestCase("Nabi")]
        [TestCase("Kkami")]
        public void Roster_Cat_DisplayNameMatchesRosterDocument(string id)
        {
            CatDefinition cat = LoadCat(id);

            Assert.AreEqual(ExpectedDisplayName(id), cat.DisplayName);
        }

        [Test]
        public void Roster_Appearance_MatchesRosterDocument()
        {
            // 로스터의 외형 낱말: Mochi 흰색, Nabi 삼색, Kkami 검은색. 수치가 아니라 낱말에 맞는 범위인지만 본다.
            CatDefinition mochi = LoadCat("Mochi");
            Color mochiCoat = mochi.CoatColor;
            Assert.GreaterOrEqual(Mathf.Min(mochiCoat.r, Mathf.Min(mochiCoat.g, mochiCoat.b)), WhiteMinComponent, "Mochi 의 털은 흰색이다");
            Assert.AreEqual(0, mochi.PatchColorCount, "Mochi 는 무늬가 없다");

            CatDefinition nabi = LoadCat("Nabi");
            Assert.AreEqual(CalicoPatchCount, nabi.PatchColorCount, "삼색은 바탕색과 무늬 색 둘이다");
            Color nabiCoat = nabi.CoatColor;
            Color nabiFirst = nabi.GetPatchColor(0);
            Color nabiSecond = nabi.GetPatchColor(1);
            Assert.IsTrue(nabiCoat != nabiFirst, "Nabi 의 털과 첫째 무늬가 같은 색이다");
            Assert.IsTrue(nabiCoat != nabiSecond, "Nabi 의 털과 둘째 무늬가 같은 색이다");
            Assert.IsTrue(nabiFirst != nabiSecond, "Nabi 의 두 무늬가 같은 색이다");

            CatDefinition kkami = LoadCat("Kkami");
            Color kkamiCoat = kkami.CoatColor;
            Assert.LessOrEqual(Mathf.Max(kkamiCoat.r, Mathf.Max(kkamiCoat.g, kkamiCoat.b)), BlackMaxComponent, "Kkami 의 털은 검은색이다");
            Assert.AreEqual(0, kkami.PatchColorCount, "Kkami 는 무늬가 없다");

            CatDefinition[] cats = { mochi, nabi, kkami };
            foreach (CatDefinition cat in cats)
            {
                Assert.AreEqual(1f, cat.CoatColor.a, cat.Id + " 의 털 색이 불투명하지 않다");
                for (int i = 0; i < cat.PatchColorCount; i++)
                {
                    Assert.AreEqual(1f, cat.GetPatchColor(i).a, cat.Id + " 의 무늬 색 " + i + " 이 불투명하지 않다");
                }
            }
        }

        [TestCase("Mochi")]
        [TestCase("Nabi")]
        [TestCase("Kkami")]
        public void Roster_Cat_PersonalityTagsMatchRosterDocument(string id)
        {
            CatDefinition cat = LoadCat(id);
            string[] expected = ExpectedPersonalityTags(id);

            Assert.AreEqual(expected.Length, cat.PersonalityTagCount);
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i], cat.GetPersonalityTag(i), id + " 의 성격 태그 " + i);
                Assert.IsTrue(cat.HasPersonalityTag(expected[i]), id + " 가 태그를 갖지 않는다: " + expected[i]);
            }
        }

        [Test]
        public void Roster_Folder_HoldsExactlyTheRosterCats()
        {
            string[] guids = AssetDatabase.FindAssets(DefinitionFilter, new[] { CatRosterBuilder.RosterFolder });

            Assert.AreEqual(RosterCatCount, guids.Length, "로스터 폴더의 고양이 정의 수가 로스터와 다르다");
        }

        [Test]
        public void Roster_Document_ListsEveryRosterAsset()
        {
            string documentPath = Path.GetFullPath(Path.Combine(FindPackageFolder(), RosterDocumentRelativePath));
            Assert.IsTrue(File.Exists(documentPath), "로스터 문서가 없다: " + documentPath);
            string[] lines = File.ReadAllLines(documentPath);

            string[] guids = AssetDatabase.FindAssets(DefinitionFilter, new[] { CatRosterBuilder.RosterFolder });
            Assert.IsNotEmpty(guids, "로스터 폴더에 고양이 정의가 없다: " + CatRosterBuilder.RosterFolder);

            // 새 고양이는 로스터 문서에 먼저 등록한다. 문서에 없는 에셋이 있으면 순서가 뒤집힌 것이다.
            var missing = new List<string>();
            foreach (string guid in guids)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                var cat = AssetDatabase.LoadAssetAtPath<CatDefinition>(assetPath);
                Assert.IsNotNull(cat, "고양이 정의를 불러올 수 없다: " + assetPath);
                Assert.IsFalse(string.IsNullOrEmpty(cat.Id), "id 가 빈 고양이 정의: " + assetPath);
                Assert.IsFalse(string.IsNullOrEmpty(cat.DisplayName), "표기가 빈 고양이 정의: " + assetPath);

                if (!HasRosterLine(lines, cat.Id, cat.DisplayName))
                {
                    missing.Add(cat.Id);
                }
            }

            Assert.IsEmpty(missing, "로스터 문서에 등록되지 않은 고양이 에셋이 있다: " + string.Join(", ", missing));
        }

        [Test]
        public void Package_Source_DoesNotMentionAnyGame()
        {
            string packageFolder = FindPackageFolder();
            string[] folderNames = { RuntimeFolderName, EditorFolderName };

            int fileCount = 0;
            var offenders = new List<string>();
            foreach (string folderName in folderNames)
            {
                string folder = Path.Combine(packageFolder, folderName);
                Assert.IsTrue(Directory.Exists(folder), "폴더가 없다: " + folder);

                foreach (string file in Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories))
                {
                    fileCount++;
                    if (File.ReadAllText(file).Contains(GameName))
                    {
                        offenders.Add(Path.GetFileName(file));
                    }
                }
            }

            Assert.Greater(fileCount, 0, "패키지 소스를 하나도 찾지 못했다: " + packageFolder);
            Assert.IsEmpty(offenders, "공통 패키지의 소스에 게임 이름이 있다 (주석 포함): " + string.Join(", ", offenders));
        }

        private static CatDefinition LoadCat(string id)
        {
            string path = CatRosterBuilder.GetAssetPath(id);
            var cat = AssetDatabase.LoadAssetAtPath<CatDefinition>(path);
            Assert.IsNotNull(cat, "고양이 정의가 없다 (먼저 CatGames/Cats/Rebuild Roster Definitions 를 실행한다): " + path);
            return cat;
        }

        // Docs/cat-roster.md 의 "표기" 열.
        private static string ExpectedDisplayName(string id)
        {
            switch (id)
            {
                case "Mochi":
                    return "모찌";
                case "Nabi":
                    return "나비";
                case "Kkami":
                    return "까미";
                default:
                    throw new ArgumentException("로스터에 없는 고양이다: " + id, nameof(id));
            }
        }

        // Docs/cat-roster.md 의 "성격" 열. 낱말과 순서 그대로다.
        private static string[] ExpectedPersonalityTags(string id)
        {
            switch (id)
            {
                case "Mochi":
                    return new[] { "느긋", "식탐" };
                case "Nabi":
                    return new[] { "호기심", "장난" };
                case "Kkami":
                    return new[] { "쿨함", "츤데레" };
                default:
                    throw new ArgumentException("로스터에 없는 고양이다: " + id, nameof(id));
            }
        }

        private static bool HasRosterLine(string[] lines, string id, string displayName)
        {
            string code = "`" + id + "`";
            foreach (string line in lines)
            {
                if (line.Contains(code) && line.Contains(displayName))
                {
                    return true;
                }
            }

            return false;
        }

        private static string FindPackageFolder()
        {
            PackageInfo package = PackageInfo.FindForAssembly(typeof(CatDefinition).Assembly);
            Assert.IsNotNull(package, "CatDefinition 의 어셈블리가 속한 패키지를 찾을 수 없다");
            Assert.IsFalse(string.IsNullOrEmpty(package.resolvedPath), "패키지의 실제 경로가 비어 있다");
            return package.resolvedPath;
        }
    }
}
